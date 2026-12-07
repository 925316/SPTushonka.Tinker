using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using UnityEngine.EventSystems;

namespace QuickSell.Client;

internal static class QuickSellClient
{
    internal const string RoubleTemplateId = "5449016a4bdc2d6f028b456f";

    private const string StashTemplateId = "566abbb64bdc2d144c8b457d";
    private const string InventoryRootTemplateId = "55d7217a4bdc2d86028b456d";
    private const string TextFieldError = "quick sell skipped while a text field is focused";

    private static ManualLogSource _log = null!;

    internal static ConfigEntry<bool>? Enabled { get; private set; }

    internal static ConfigEntry<bool>? ShowTooltipPrices { get; private set; }

    internal static void Enable(Harmony harmony, ConfigFile config, ManualLogSource log)
    {
        _log = log;
        Enabled = config.Bind(
            "QuickSell",
            "Enabled",
            true,
            "Right Ctrl sells the hovered item to the trader paying the most, Right Shift lists it on the flea at the average price. The left-hand modifiers are ignored."
        );

        ShowTooltipPrices = config.Bind(
            "QuickSell",
            "ShowTooltipPrices",
            true,
            "Adds the best trader price and the flea average to the item tooltip, in the menu and in raid."
        );

        harmony.PatchAll(typeof(ItemUiContextUpdatePatch));

        // Kept separate from the hotkey patch: a tooltip target that fails to resolve must not take
        // selling down with it.
        try
        {
            harmony.PatchAll(typeof(SimpleTooltipShowPatch));
        }
        catch (Exception ex)
        {
            log.LogWarning($"QuickSell: tooltip price patch failed, prices are off: {ex.Message}");
        }

        log.LogInfo("QuickSell: Right Ctrl sells to the best trader, Right Shift lists on the flea");
    }

    internal static bool IsEnabled => Enabled?.Value == true;

    internal static bool IsTooltipEnabled => ShowTooltipPrices?.Value == true;

    internal static void Log(string message) => _log.LogInfo(message);

    internal static void LogWarning(string message) => _log.LogWarning(message);

    private const long ReservationTimeoutMs = 8000;

    private static readonly object ReservationLock = new();
    private static readonly Dictionary<string, long> Reservations = new(StringComparer.Ordinal);

    /// <summary>
    /// Ids already handed to the game. Apart from <see cref="Reservations"/> because a retried
    /// price lookup can complete the same callback twice, and neither resolution may become an
    /// offer of its own.
    /// </summary>
    private static readonly HashSet<string> Submitted = new(StringComparer.Ordinal);

    /// <summary>
    /// One outstanding request per item id. The server rejects a second one for an item it already
    /// took, and that rejection drops the client to the main menu, so an id stays held until its
    /// callback lands. The timeout only covers a callback that never arrives.
    /// </summary>
    internal static bool TryReserve(string itemId)
    {
        long now = Environment.TickCount64;
        lock (ReservationLock)
        {
            if (Reservations.TryGetValue(itemId, out long until) && until > now)
            {
                return false;
            }

            if (Reservations.Count > 256)
            {
                PruneExpired(now);
            }

            Reservations[itemId] = now + ReservationTimeoutMs;
            Submitted.Remove(itemId);
            return true;
        }
    }

    /// <summary>Keeps a long session from holding every id it ever sold.</summary>
    private static void PruneExpired(long now)
    {
        List<string>? expired = null;
        foreach (var pair in Reservations)
        {
            if (pair.Value <= now)
            {
                (expired ??= new List<string>()).Add(pair.Key);
            }
        }

        if (expired == null)
        {
            return;
        }

        foreach (string id in expired)
        {
            Reservations.Remove(id);
            Submitted.Remove(id);
        }
    }

    internal static bool TryMarkSubmitted(string itemId)
    {
        lock (ReservationLock)
        {
            return Submitted.Add(itemId);
        }
    }

    /// <summary>Only for a failed sale: a success keeps the id held against a stale context.</summary>
    internal static void ReleaseReservation(string itemId)
    {
        lock (ReservationLock)
        {
            Reservations.Remove(itemId);
            Submitted.Remove(itemId);
        }
    }

    internal static void Notify(string message, ENotificationIconType icon = ENotificationIconType.Note)
    {
        try
        {
            NotificationManager.DisplayMessageNotification(message, ENotificationDurationType.Default, icon);
        }
        catch (Exception ex)
        {
            LogWarning($"QuickSell: notification failed: {ex.Message}");
        }
    }

    /// <summary>
    /// The item under the cursor, or null when this press must be ignored. Refusals the player did
    /// not ask about stay silent.
    /// </summary>
    internal static Item? HoveredItem()
    {
        if (!IsEnabled || EFT.InGameStatus.InRaid || IsTextInputFocused())
        {
            return null;
        }

        var context = ItemUiContext.Instance?.CurrentItemContext;
        if (context == null || !IsInventoryView(context.ViewType))
        {
            return null;
        }

        var item = context.Item;
        if (item == null)
        {
            return null;
        }

        // Pinned and locked items are deliberate, never a sale target.
        if (item.PinLockState != EItemPinLockState.Free)
        {
            return null;
        }

        return IsSellableLocation(item) ? item : null;
    }

    /// <summary>
    /// The item the hovered tooltip describes. Prices are informational, so unlike
    /// <see cref="HoveredItem"/> a pinned or worn item still shows them.
    /// </summary>
    internal static Item? TooltipItem()
    {
        if (!IsTooltipEnabled)
        {
            return null;
        }

        var context = ItemUiContext.Instance?.CurrentItemContext;
        if (context == null || !IsPriceView(context.ViewType))
        {
            ReportPriceView(context?.ViewType);
            return null;
        }

        return context.Item;
    }

    // One line per refused view type, so a missing price line names the screen it appeared on.
    private static readonly System.Collections.Generic.HashSet<int> ReportedViews = new();

    private static void ReportPriceView(EItemViewType? viewType)
    {
        if (viewType != null && ReportedViews.Count < 8 && ReportedViews.Add((int)viewType.Value))
        {
            Log($"QuickSell: tooltip prices skipped on view {viewType}");
        }
    }

    private static bool IsPriceView(EItemViewType viewType)
    {
        return IsInventoryView(viewType)
            || viewType == EItemViewType.ScavInventory
            || viewType == EItemViewType.TradingPlayer
            || viewType == EItemViewType.TradingTrader
            || viewType == EItemViewType.TradingSell
            || viewType == EItemViewType.Ragfair
            || viewType == EItemViewType.Handbook
            || viewType == EItemViewType.Quest;
    }

    /// <summary>
    /// The stash is reachable from the inventory screen and from the hideout; the handbook and
    /// trader screens show the same item tree but are not selling locations.
    /// </summary>
    internal static bool IsInventoryView(EItemViewType viewType)
    {
        return viewType == EItemViewType.Inventory
            || viewType == EItemViewType.Hideout
            || viewType == EItemViewType.HideoutAreaStash
            || viewType == EItemViewType.InventoryWithoutDiscard
            || viewType == EItemViewType.InventoryDuringMatching;
    }

    /// <summary>
    /// Only items in the stash are sold. Walking to an equipment root means the item is worn or
    /// carried, and the secure container is under equipment too, so a stray press cannot reach it.
    /// </summary>
    private static bool IsSellableLocation(Item item)
    {
        string template = item.TemplateId;
        if (template == StashTemplateId)
        {
            return false;
        }

        var current = item;
        for (int guard = 0; current != null && guard < 64; guard++)
        {
            var address = current.Parent;
            if (address == null)
            {
                return false;
            }

            var parentItem = address.Container?.ParentItem;
            if (parentItem == null)
            {
                return false;
            }

            string parentTemplate = parentItem.TemplateId;
            if (parentTemplate == StashTemplateId || parentTemplate == InventoryRootTemplateId)
            {
                return true;
            }

            if (parentItem is InventoryEquipment)
            {
                return false;
            }

            if (ReferenceEquals(parentItem, current))
            {
                return false;
            }

            current = parentItem;
        }

        return false;
    }

    private static bool IsTextInputFocused()
    {
        var selected = EventSystem.current?.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy)
        {
            return false;
        }

        try
        {
            return selected.GetComponent<TMPro.TMP_InputField>() != null;
        }
        catch
        {
            LogWarning(TextFieldError);
            return true;
        }
    }

    internal static string CurrencySymbol(ECurrencyType currency)
    {
        switch (currency)
        {
            case ECurrencyType.USD:
                return "$";
            case ECurrencyType.EUR:
                return "EUR ";
            case ECurrencyType.GP:
                return "GP ";
            default:
                return "\u20BD";
        }
    }
}
