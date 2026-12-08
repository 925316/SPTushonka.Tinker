using System;
using System.Collections.Generic;
using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.Ragfair;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace QuickSell.Client;

/// <summary>
/// Lists the hovered item on the flea at the average market price. The tax is left to the
/// server: SPT charges its own calculation when no client offer fee was stored.
/// </summary>
internal static class FleaSale
{
    private sealed class Pending
    {
        internal RagFair RagFair = null!;
        internal Item Item = null!;
        internal int Price;
    }

    // The price callback arrives on the session's continuation thread, the listing has to run on
    // the ui thread, so completed lookups are only collected here and drained by Tick.
    private static readonly object QueueLock = new();
    private static readonly List<Pending> Queued = new();

    internal static void Start(Item item)
    {
        var ui = ItemUiContext.Instance;
        var ragFair = ui?.Session?.RagFair;
        if (ragFair == null || !ragFair.Available || ragFair.Disabled)
        {
            QuickSellClient.Notify("QuickSell: flea market is not available");
            return;
        }

        // MaxOffersCount is a client-side ui gate; the server accepts offers with no count limit.
        // The checks below stay because the server does enforce those, and a rejection drops the
        // client back to the main menu.
        if (!item.CanSellOnRagfair)
        {
            QuickSellClient.Notify("QuickSell: this item cannot be listed on the flea");
            return;
        }

        var controller = ui == null ? null : ui._itemController;
        if (controller != null)
        {
            string error;
            if (!ragFair.CanBeSelectedAtRagfair(item, controller, out error))
            {
                QuickSellClient.Notify(
                    string.IsNullOrEmpty(error) ? "QuickSell: this item cannot be listed on the flea" : error
                );
                return;
            }
        }

        // Reserved before the price request, not before AddOffer: two presses inside one round
        // trip would otherwise both fetch a price and both submit the same item id.
        string itemId = item.Id;
        if (!QuickSellClient.TryReserve(itemId))
        {
            QuickSellClient.Log($"QuickSell: {itemId} is already being listed, second press ignored");
            return;
        }

        string templateId = item.TemplateId;
        RagFair target = ragFair;

        try
        {
            ragFair.GetMarketPrices(
                templateId,
                (Il2CppSystem.Action<ItemMarketPrices>)(
                    prices => Enqueue(target, item, itemId, prices)
                )
            );
        }
        catch (Exception ex)
        {
            QuickSellClient.ReleaseReservation(itemId);
            QuickSellClient.Notify("QuickSell: price request failed, see log");
            QuickSellClient.LogWarning($"QuickSell: GetMarketPrices failed: {ex}");
        }
    }

    /// <summary>
    /// Runs on the session's continuation thread, so it only reads the price and the id captured on
    /// the ui thread; the item wrapper itself is not touched here.
    /// </summary>
    private static void Enqueue(RagFair ragFair, Item item, string itemId, ItemMarketPrices? prices)
    {
        if (prices == null)
        {
            QuickSellClient.ReleaseReservation(itemId);
            QuickSellClient.Notify("QuickSell: no flea price data");
            return;
        }

        int price = (int)Math.Round(prices.avg);
        if (price <= 0)
        {
            QuickSellClient.ReleaseReservation(itemId);
            QuickSellClient.Notify("QuickSell: no flea offers for this item");
            return;
        }

        lock (QueueLock)
        {
            Queued.Add(new Pending { RagFair = ragFair, Item = item, Price = price });
        }
    }

    internal static void Tick()
    {
        Pending[] batch;
        lock (QueueLock)
        {
            if (Queued.Count == 0)
            {
                return;
            }

            batch = Queued.ToArray();
            Queued.Clear();
        }

        foreach (var pending in batch)
        {
            Submit(pending);
        }
    }

    private static void Submit(Pending pending)
    {
        var item = pending.Item;
        int price = pending.Price;
        string itemId = item.Id;

        if (!QuickSellClient.TryMarkSubmitted(itemId))
        {
            QuickSellClient.Log($"QuickSell: {itemId} was already submitted, duplicate offer dropped");
            return;
        }

        // AddOffer reports failure only through the game itself, so the server response is not
        // visible here; the notification therefore claims submission, not a completed sale.
        try
        {
            var requirements = new Il2CppReferenceArray<BarterTemplate>(
                new[]
                {
                    new BarterTemplate
                    {
                        _tpl = QuickSellClient.RoubleTemplateId,
                        count = price,
                        onlyFunctional = true,
                    },
                }
            );
            var ids = new Il2CppStringArray(new[] { itemId });

            int stack = item.StackObjectsCount;
            Il2CppSystem.Action callback = (Action)(
                () =>
                {
                    QuickSellClient.Notify($"QuickSell: listed for {price:N0} \u20BD ({stack} pcs)", ENotificationIconType.RagFair);
                    QuickSellClient.Log($"QuickSell: listed item {itemId} for {price} roubles");
                }
            );

            pending.RagFair.AddOffer(false, ids, requirements, callback);
        }
        catch (Exception ex)
        {
            QuickSellClient.ReleaseReservation(itemId);
            QuickSellClient.Notify("QuickSell: listing failed, see log");
            QuickSellClient.LogWarning($"QuickSell: AddOffer failed: {ex}");
        }
    }
}
