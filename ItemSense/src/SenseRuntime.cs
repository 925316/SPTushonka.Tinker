using System;
using System.Collections.Generic;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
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

    private sealed class ItemHit
    {
        internal UnityEngine.Object Source = null!;
        internal Vector3 World;
        internal float X;
        internal float Y;
        internal float WorldRadius;
        internal string Color = "FFFFFF";
        internal string Text = string.Empty;
        internal GlowQuad? Glow;
    }

    private sealed class GlowQuad
    {
        internal GameObject Go = null!;
        internal Light Light = null!;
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
    private static readonly List<ItemHit> Hits = new();
    private static readonly List<ItemHit> Snapshot = new();

    // Ambient highlight: a real point Light on each sensed object lights it up in the world. No icon/sprite
    // and no glowing sphere — just illumination, like the reference mod's light.
    private static readonly List<GlowQuad> _glows = new();
    private const int MaxHalos = 64;
    private const float GlowLightIntensity = 2.0f;
    private const float GlowLightRange = 3.5f;

    // Containers and corpses get their own fixed colours so they stand apart from priced items.
    private const string ContainerColor = "5C2EFF";
    private const string CorpseColor = "9FE7FF";
    private const float GlowWorldRadius = 0.35f;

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
        Hits.Clear();
        Snapshot.Clear();
        ClearGlows();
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
        // Only a fresh press while nothing is highlighted starts a new sense. While a highlight is active
        // the set and its brightness stay locked for the whole duration — repeat taps do nothing.
        if (_cfg.ShowItems.Value && _itemTap.Poll() && now >= _itemUntil)
        {
            // Snapshot the loot around the player right now; this exact set stays lit for the duration.
            try
            {
                CaptureSnapshot(me);
            }
            catch (Exception ex)
            {
                Warn("loot", ex);
            }

            _itemUntil = now + _cfg.Duration.Value;
        }

        if (_cfg.ShowExfils.Value && _exfilTap.Poll())
        {
            _exfilUntil = now + _cfg.Duration.Value;
        }

        if (now >= _itemUntil)
        {
            Snapshot.Clear();
            ClearGlows();
        }

        ItemMarks.Clear();
        ExfilMarks.Clear();
        Hits.Clear();

        Camera cam = Camera.main;
        if (cam == null)
        {
            return;
        }

        if (now < _itemUntil)
        {
            BuildHitsFromSnapshot(cam);

            try
            {
                UpdateGlows(cam);
            }
            catch (Exception ex)
            {
                Warn("glow", ex);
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

        LayoutItemMarks();
    }

    // Overlap the player with physics colliders, like Amands: only real, physical world objects are
    // sensed (logical items with no body never appear). Each collider is classified as corpse /
    // container / loose item, then the resulting set and world positions are frozen for the duration.
    private static void CaptureSnapshot(Player me)
    {
        Snapshot.Clear();
        Vector3 origin = me.Position;
        float radius = _cfg.Radius.Value;
        var seen = new HashSet<int>();

        try
        {
            int interactiveMask = LayerMask.GetMask("Interactive");
            CollectInteractive(origin, radius, interactiveMask, seen, me);
        }
        catch (Exception ex)
        {
            Warn("scan-interactive", ex);
        }

        try
        {
            int deadbodyMask = LayerMask.GetMask("Deadbody");
            CollectDeadbodies(origin, radius, deadbodyMask, seen);
        }
        catch (Exception ex)
        {
            Warn("scan-deadbody", ex);
        }

        BuildGlows();
    }

    private static void CollectInteractive(Vector3 origin, float radius, int mask, HashSet<int> seen, Player me)
    {
        if (mask == 0)
        {
            return;
        }

        Il2CppReferenceArray<Collider> cols = Physics.OverlapSphere(origin, radius, mask, QueryTriggerInteraction.Collide);
        if (cols == null)
        {
            return;
        }

        for (int i = 0; i < cols.Length && Snapshot.Count < 512; i++)
        {
            Collider col = cols[i];
            if (col == null)
            {
                continue;
            }

            GameObject go = col.gameObject;
            if (go == null)
            {
                continue;
            }

            // Anchor the glow on the object's own bound, not an arbitrary offset above it.
            Bounds bounds = col.bounds;
            Vector3 pos = bounds.center;
            float worldRadius = Mathf.Clamp(
                Mathf.Max(Mathf.Max(bounds.extents.x, bounds.extents.z), bounds.extents.y),
                GlowWorldRadius,
                2.0f
            );

            // Climb to the owning component: a collider can sit on a child of the item/container/corpse.
            Corpse corpse = go.GetComponentInParent<Corpse>();
            if (corpse != null)
            {
                GameObject root = corpse.gameObject;
                if (root != null && root.activeInHierarchy && seen.Add(root.GetInstanceID()))
                {
                    AddCorpse(root, pos, worldRadius);
                }

                continue;
            }

            LootableContainer container = go.GetComponentInParent<LootableContainer>();
            if (container != null)
            {
                GameObject root = container.gameObject;
                if (root != null && root.activeInHierarchy && seen.Add(root.GetInstanceID()))
                {
                    AddContainer(container, root, pos, worldRadius);
                }

                continue;
            }

            LootItem lootItem = go.GetComponentInParent<LootItem>();
            if (lootItem != null)
            {
                GameObject root = lootItem.gameObject;
                if (root != null && root.activeInHierarchy && seen.Add(root.GetInstanceID()))
                {
                    AddItem(lootItem, pos, worldRadius, me);
                }
            }
        }
    }

    private static void CollectDeadbodies(Vector3 origin, float radius, int mask, HashSet<int> seen)
    {
        if (mask == 0)
        {
            return;
        }

        Il2CppReferenceArray<Collider> cols = Physics.OverlapSphere(origin, radius, mask, QueryTriggerInteraction.Collide);
        if (cols == null)
        {
            return;
        }

        for (int i = 0; i < cols.Length && Snapshot.Count < 512; i++)
        {
            Collider col = cols[i];
            if (col == null)
            {
                continue;
            }

            Corpse corpse = col.GetComponentInParent<Corpse>();
            if (corpse == null)
            {
                continue;
            }

            GameObject go = corpse.gameObject;
            if (go == null || !go.activeInHierarchy)
            {
                continue;
            }

            if (!seen.Add(go.GetInstanceID()))
            {
                continue;
            }

            Bounds bounds = col.bounds;
            Vector3 pos = bounds.center;
            float worldRadius = Mathf.Clamp(
                Mathf.Max(Mathf.Max(bounds.extents.x, bounds.extents.z), bounds.extents.y),
                GlowWorldRadius,
                2.0f
            );
            AddCorpse(go, pos, worldRadius);
        }
    }

    private static void AddItem(LootItem lootItem, Vector3 pos, float worldRadius, Player me)
    {
        Item? item = lootItem.Item;
        if (item == null)
        {
            return;
        }

        string templateId = item.TemplateId;
        float price = PriceBook.UnitPrice(templateId) * (item.StackObjectsCount > 0 ? item.StackObjectsCount : 1);

        bool quest = _cfg.HighlightQuests.Value && item.QuestItem;
        bool wishlist = _cfg.HighlightWishlist.Value && IsWishlisted(me, item);
        bool kappa = _cfg.HighlightKappa.Value && KappaBook.Contains(templateId);

        Snapshot.Add(new ItemHit
        {
            Source = lootItem,
            World = pos,
            WorldRadius = worldRadius,
            Color = ColorFor(price, quest, wishlist, kappa),
            Text = ItemText(DisplayName(item, lootItem), price),
        });
    }

    private static void AddContainer(LootableContainer container, GameObject go, Vector3 pos, float worldRadius)
    {
        Snapshot.Add(new ItemHit
        {
            Source = go,
            World = pos,
            WorldRadius = worldRadius,
            Color = ContainerColor,
            Text = ContainerName(container),
        });
    }

    private static void AddCorpse(GameObject go, Vector3 pos, float worldRadius)
    {
        Snapshot.Add(new ItemHit
        {
            Source = go,
            World = pos,
            WorldRadius = worldRadius,
            Color = CorpseColor,
            Text = "尸体",
        });
    }

    private static string ContainerName(LootableContainer container)
    {
        try
        {
            Item? root = container.ItemOwner?.RootItem;
            if (root != null)
            {
                string name = Localize(root.Name) ?? string.Empty;
                if (name.Length == 0)
                {
                    name = Localize(root.Template?.ShortNameLocalizationKey) ?? root.Name;
                }

                if (!string.IsNullOrEmpty(name))
                {
                    return name;
                }
            }
        }
        catch
        {
            // Fall back to a generic label if the owner/item chain is not ready.
        }

        return "容器";
    }

    // Project the frozen snapshot to screen every frame so the labels track the world as the camera moves.
    private static void BuildHitsFromSnapshot(Camera cam)
    {
        for (int i = 0; i < Snapshot.Count; i++)
        {
            ItemHit hit = Snapshot[i];
            if (hit.Source == null)
            {
                continue;
            }

            Vector3 screen;
            try
            {
                screen = cam.WorldToScreenPoint(hit.World);
            }
            catch
            {
                continue;
            }

            if (screen.z <= 0f)
            {
                continue;
            }

            hit.X = screen.x;
            hit.Y = Screen.height - screen.y;

            Hits.Add(hit);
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

    // Labels are pushed apart so they never stack.
    private static void LayoutItemMarks()
    {
        if (Hits.Count == 0)
        {
            return;
        }

        var ordered = new List<ItemHit>(Hits);
        ordered.Sort((a, b) =>
        {
            int byY = a.Y.CompareTo(b.Y);
            return byY != 0 ? byY : a.X.CompareTo(b.X);
        });

        float lineHeight = _cfg.FontSize.Value + 4f;
        var occupied = new List<(float X0, float Y0, float X1, float Y1)>();

        for (int i = 0; i < ordered.Count; i++)
        {
            ItemHit hit = ordered[i];
            float halfWidth = EstimateHalfWidth(hit.Text);
            float left = hit.X - halfWidth;
            float right = hit.X + halfWidth;
            float top = hit.Y - (lineHeight * 0.5f);

            for (int guard = 0; guard < 512; guard++)
            {
                bool moved = false;
                for (int j = 0; j < occupied.Count; j++)
                {
                    var r = occupied[j];
                    if (right > r.X0 && left < r.X1 && (top + lineHeight) > r.Y0 && top < r.Y1)
                    {
                        top = r.Y1 + 1f;
                        moved = true;
                    }
                }

                if (!moved)
                {
                    break;
                }
            }

            occupied.Add((left, top, right, top + lineHeight));
            ItemMarks.Add(new Mark
            {
                X = hit.X,
                Y = top + (lineHeight * 0.5f),
                Markup = $"<color=#{hit.Color}>{hit.Text}</color>",
            });
        }
    }

    private static float EstimateHalfWidth(string text)
    {
        float perGlyph = _cfg.FontSize.Value * 0.6f;
        float width = (text.Length * perGlyph) + 18f;
        return Mathf.Max(width * 0.5f, 36f);
    }

    private static Color HexToColor(string hex)
    {
        if (string.IsNullOrEmpty(hex) || hex.Length < 6)
        {
            return Color.white;
        }

        return new Color(HexByte(hex, 0), HexByte(hex, 2), HexByte(hex, 4), 1f);
    }

    private static float HexByte(string hex, int index)
    {
        return ((HexVal(hex[index]) * 16) + HexVal(hex[index + 1])) / 255f;
    }

    private static int HexVal(char c)
    {
        if (c >= '0' && c <= '9')
        {
            return c - '0';
        }

        if (c >= 'a' && c <= 'f')
        {
            return c - 'a' + 10;
        }

        if (c >= 'A' && c <= 'F')
        {
            return c - 'A' + 10;
        }

        return 0;
    }

    // ---- Ambient highlight: a point Light is attached to each sensed object and simply lights it up. ----

    private static GlowQuad? CreateGlow(Color color)
    {
        try
        {
            GameObject go = new GameObject("ItemSenseGlow");
            go.hideFlags = HideFlags.HideAndDontSave;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(color.r, color.g, color.b, 1f);
            light.range = GlowLightRange;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.enabled = false;
            return new GlowQuad { Go = go, Light = light };
        }
        catch
        {
            return null;
        }
    }

    // Build one light per frozen snapshot entry (capped). Called once per capture.
    private static void BuildGlows()
    {
        ClearGlows();
        int count = Math.Min(Snapshot.Count, MaxHalos);
        for (int i = 0; i < count; i++)
        {
            GlowQuad? glow = CreateGlow(HexToColor(Snapshot[i].Color));
            if (glow == null)
            {
                continue;
            }

            Snapshot[i].Glow = glow;
            _glows.Add(glow);
        }
    }

    private static void ClearGlows()
    {
        for (int i = 0; i < _glows.Count; i++)
        {
            GlowQuad glow = _glows[i];
            if (glow.Go != null)
            {
                UnityEngine.Object.Destroy(glow.Go);
            }
        }

        _glows.Clear();
    }

    // Keep each light on its object's frozen world point at constant brightness for the whole duration:
    // no fade, no per-press re-highlight. Off-screen lights are disabled to stay cheap.
    private static void UpdateGlows(Camera cam)
    {
        if (_glows.Count == 0)
        {
            return;
        }

        for (int i = 0; i < Snapshot.Count; i++)
        {
            ItemHit hit = Snapshot[i];
            GlowQuad? glow = hit.Glow;
            if (glow == null)
            {
                continue;
            }

            Vector3 screen;
            try
            {
                screen = cam.WorldToScreenPoint(hit.World);
            }
            catch
            {
                glow.Go.SetActive(false);
                continue;
            }

            if (screen.z <= 0f)
            {
                glow.Go.SetActive(false);
                continue;
            }

            glow.Go.SetActive(true);
            glow.Go.transform.position = hit.World;
            glow.Light.enabled = true;
            glow.Light.intensity = GlowLightIntensity;
            glow.Light.range = GlowLightRange;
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

    private static string ItemText(string name, float price)
    {
        return price > 0f ? $"{name}  {Money.Format(price)}" : name;
    }

    private static string DisplayName(Item item, LootItem lootItem)
    {
        // Match Amands: full localized name, but fall back to the short name when it is long.
        string name = Localize(item.Name) ?? string.Empty;
        if (name.Length > 16)
        {
            string shortName = Localize(item.ShortName) ?? string.Empty;
            if (shortName.Length > 0)
            {
                name = shortName;
            }
        }

        if (name.Length == 0)
        {
            ItemTemplate? template = item.Template;
            name = Localize(template?.ShortNameLocalizationKey) ?? Localize(template?.NameLocalizationKey) ?? string.Empty;
        }

        if (name.Length == 0)
        {
            name = Localize(lootItem.Name) ?? lootItem.Name;
        }

        return string.IsNullOrEmpty(name) ? "?" : name;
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
