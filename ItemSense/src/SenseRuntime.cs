using System;
using System.Collections.Generic;
using BepInEx.Logging;
using Comfort.Common;
using CommonAssets.Scripts.Game;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using EFT.UI;
using UnityEngine;

namespace ItemSense;

/// <summary>
/// All runtime state and drawing. Kept off the injected MonoBehaviour (which only forwards Update and
/// OnGUI into here) so il2cpp class injection never has to marshal a managed-only field or type.
/// </summary>
internal static class SenseRuntime
{
    private sealed class Mark
    {
        internal float X;
        internal float Y;
        internal string Markup = string.Empty;
    }

    private static SenseConfig _cfg = null!;
    private static ManualLogSource _log = null!;
    private static DoubleTap _itemTap = null!;
    private static DoubleTap _exfilTap = null!;

    private static float _itemUntil;
    private static float _exfilUntil;
    private static bool _inRaid;

    private static readonly List<Mark> ItemMarks = new();
    private static readonly List<Mark> ExfilMarks = new();

    private static GUIStyle? _style;
    private static int _styleFont = -1;

    internal static void Initialize(SenseConfig cfg, ManualLogSource log)
    {
        _cfg = cfg;
        _log = log;
        _itemTap = new DoubleTap(cfg.ItemKey, cfg.RequireDoubleTap, cfg.DoubleTapWindow);
        _exfilTap = new DoubleTap(cfg.ExfilKey, cfg.RequireDoubleTap, cfg.DoubleTapWindow);
        KappaBook.Load(log);
    }

    internal static void Tick()
    {
        try
        {
            Sample();
        }
        catch (Exception ex)
        {
            Warn("update", ex);
        }
    }

    internal static void Draw()
    {
        try
        {
            Render();
        }
        catch (Exception ex)
        {
            Warn("draw", ex);
        }
    }

    // A per-frame fault would otherwise flood the log; report each distinct message at most every 5s.
    private static string _lastWarn = string.Empty;
    private static float _lastWarnAt = -999f;

    private static void Warn(string where, Exception ex)
    {
        string msg = where + ": " + ex.Message;
        float now = Time.unscaledTime;
        if (msg == _lastWarn && now - _lastWarnAt < 5f)
        {
            return;
        }

        _lastWarn = msg;
        _lastWarnAt = now;
        _log?.LogWarning("ItemSense " + msg);
    }

    // Leaving the raid (menu/hideout) must drop the last raid's labels, or they linger on screen.
    private static void Reset()
    {
        _inRaid = false;
        ItemMarks.Clear();
        ExfilMarks.Clear();
    }

    private static void Sample()
    {
        if (!Singleton<GameWorld>.Instantiated)
        {
            Reset();
            return;
        }

        GameWorld world = Singleton<GameWorld>.Instance;
        if (world == null)
        {
            Reset();
            return;
        }

        Player me = world.MainPlayer;
        if (me == null)
        {
            Reset();
            return;
        }

        _inRaid = true;

        // Keep the price table warm (cheap once loaded).
        try
        {
            PriceBook.Tick(ItemUiContext.Instance?.Session);
        }
        catch
        {
            // Session not available yet; the next frame retries.
        }

        float now = Time.time;
        if (_cfg.ShowItems.Value && _itemTap.Poll())
        {
            _itemUntil = now + _cfg.Duration.Value;
        }

        if (_cfg.ShowExfils.Value && _exfilTap.Poll())
        {
            _exfilUntil = now + _cfg.Duration.Value;
        }

        ItemMarks.Clear();
        ExfilMarks.Clear();

        Camera cam = Camera.main;
        if (cam == null)
        {
            return;
        }

        if (now < _itemUntil)
        {
            try
            {
                CollectLoot(world, me, cam);
            }
            catch (Exception ex)
            {
                Warn("loot", ex);
            }
        }

        if (now < _exfilUntil)
        {
            try
            {
                CollectExfils(me, cam);
            }
            catch (Exception ex)
            {
                Warn("exfil", ex);
            }
        }
    }

    private static void CollectLoot(GameWorld world, Player me, Camera cam)
    {
        var loot = world.LootList;
        if (loot == null)
        {
            return;
        }

        Vector3 origin = me.Position;
        float radius = _cfg.Radius.Value;
        float radiusSqr = radius * radius;
        int count = loot.Count;

        for (int i = 0; i < count; i++)
        {
            IKillable entry = loot[i];
            if (entry == null || entry is Corpse)
            {
                continue;
            }

            if (!(entry is LootItem lootItem))
            {
                continue;
            }

            Item item = lootItem.Item;
            if (item == null)
            {
                continue;
            }

            Vector3 pos;
            try
            {
                pos = lootItem.transform.position;
            }
            catch
            {
                continue;
            }

            float dx = pos.x - origin.x;
            float dy = pos.y - origin.y;
            float dz = pos.z - origin.z;
            float sqr = (dx * dx) + (dy * dy) + (dz * dz);
            if (sqr > radiusSqr)
            {
                continue;
            }

            Vector3 screen = cam.WorldToScreenPoint(pos);
            if (screen.z <= 0f)
            {
                continue;
            }

            float distance = Mathf.Sqrt(sqr);
            string templateId = item.TemplateId;
            float price = PriceBook.UnitPrice(templateId) * (item.StackObjectsCount > 0 ? item.StackObjectsCount : 1);

            bool quest = _cfg.HighlightQuests.Value && item.QuestItem;
            bool wishlist = _cfg.HighlightWishlist.Value && IsWishlisted(me, item);
            bool kappa = _cfg.HighlightKappa.Value && KappaBook.Contains(templateId);

            string name = DisplayName(item, lootItem);
            string color = ColorFor(price, quest, wishlist, kappa);
            string text = ItemText(name, price, distance, quest, wishlist, kappa);

            ItemMarks.Add(new Mark
            {
                X = screen.x,
                Y = Screen.height - screen.y,
                Markup = $"<color=#{color}>{text}</color>",
            });
        }
    }

    private static void CollectExfils(Player me, Camera cam)
    {
        ExfiltrationController? controller = ExfiltrationController.Instance;
        if (controller == null)
        {
            return;
        }

        var points = controller.ExfiltrationPoints;
        if (points == null)
        {
            return;
        }

        Vector3 origin = me.Position;
        int count = points.Length;

        for (int i = 0; i < count; i++)
        {
            ExfiltrationPoint point = points[i];
            if (point == null)
            {
                continue;
            }

            ExitTriggerSettings settings;
            Vector3 pos;
            EExfiltrationStatus status;
            try
            {
                settings = point.Settings;
                status = point.Status;
                pos = point.transform.position;
            }
            catch
            {
                continue;
            }

            // Only show exits you can actually use; hide not-present / hidden / unmet / pending / manual.
            if (settings == null || !IsExfilUsable(status))
            {
                continue;
            }

            string name = Localize(settings.Name) ?? settings.Name;
            if (string.IsNullOrEmpty(name))
            {
                continue;
            }

            Vector3 screen = cam.WorldToScreenPoint(pos);
            if (screen.z <= 0f)
            {
                continue;
            }

            float distance = Vector3.Distance(origin, pos);
            string color = ExfilColor(status);
            string text = $"{name}  {distance:0}m";

            ExfilMarks.Add(new Mark
            {
                X = screen.x,
                Y = Screen.height - screen.y,
                Markup = $"<color=#{color}>{text}</color>",
            });
        }
    }

    private static void Render()
    {
        if (!_inRaid || !Singleton<GameWorld>.Instantiated)
        {
            return;
        }

        if (ItemMarks.Count == 0 && ExfilMarks.Count == 0)
        {
            return;
        }

        GUIStyle style = EnsureStyle();
        for (int i = 0; i < ExfilMarks.Count; i++)
        {
            Mark mark = ExfilMarks[i];
            GUI.Label(new Rect(mark.X - 160f, mark.Y - 10f, 320f, 22f), mark.Markup, style);
        }

        for (int i = 0; i < ItemMarks.Count; i++)
        {
            Mark mark = ItemMarks[i];
            GUI.Label(new Rect(mark.X - 140f, mark.Y - 10f, 280f, 20f), mark.Markup, style);
        }
    }

    private static GUIStyle EnsureStyle()
    {
        int font = _cfg.FontSize.Value;
        if (_style == null || _styleFont != font)
        {
            _style = new GUIStyle
            {
                fontSize = font,
                richText = true,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
            };
            _style.normal.textColor = Color.white;
            _styleFont = font;
        }

        return _style;
    }

    private static bool IsWishlisted(Player me, Item item)
    {
        try
        {
            WishlistManager? wishlist = me.Profile?.WishlistManager;
            if (wishlist == null)
            {
                return false;
            }

            EWishlistGroup group = default;
            return wishlist.IsInWishlist(item.TemplateId, true, ref group);
        }
        catch
        {
            return false;
        }
    }

    private static string ColorFor(float price, bool quest, bool wishlist, bool kappa)
    {
        if (kappa)
        {
            return "FF4D4D"; // red
        }

        if (quest)
        {
            return "FFC24A"; // amber
        }

        if (wishlist)
        {
            return "4AB3FF"; // blue
        }

        if (_cfg.PriceColors.Value && price > 0f)
        {
            return PriceTier.ColorOf(price);
        }

        return "FFFFFF";
    }

    private static string ItemText(string name, float price, float distance, bool quest, bool wishlist, bool kappa)
    {
        string tag = kappa ? "[K] " : quest ? "[Q] " : wishlist ? "[W] " : string.Empty;
        if (price > 0f)
        {
            return $"{tag}{name}  {distance:0}m  {Money.Format(price)}";
        }

        return $"{tag}{name}  {distance:0}m";
    }

    private static string DisplayName(Item item, LootItem lootItem)
    {
        ItemTemplate? template = item.Template;
        string? name = Localize(template?.ShortNameLocalizationKey);
        name ??= Localize(template?.NameLocalizationKey);
        name ??= Localize(item.ShortName);
        name ??= Localize(item.Name);
        name ??= string.IsNullOrEmpty(lootItem.Name) ? null : lootItem.Name;
        return string.IsNullOrEmpty(name) ? "?" : name!;
    }

    // Resolve a locale key to the current language; null when nothing usable comes back.
    private static string? Localize(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }

        try
        {
            string value = key!.Localized(EStringCase.None);
            return string.IsNullOrEmpty(value) ? null : value;
        }
        catch
        {
            return null;
        }
    }

    private static string ExfilColor(EExfiltrationStatus status)
    {
        switch (status)
        {
            case EExfiltrationStatus.RegularMode:
            case EExfiltrationStatus.Countdown:
                return "6FCF97"; // green: usable / counting down
            case EExfiltrationStatus.AwaitsManualActivation:
                return "E9A93D"; // amber: needs a manual press
            case EExfiltrationStatus.Pending:
                return "B98BEA"; // violet: pending
            default:
                return "9AA3AD"; // grey: not present / hidden / unmet
        }
    }

    private static bool IsExfilUsable(EExfiltrationStatus status)
    {
        return status == EExfiltrationStatus.RegularMode || status == EExfiltrationStatus.Countdown;
    }
}
