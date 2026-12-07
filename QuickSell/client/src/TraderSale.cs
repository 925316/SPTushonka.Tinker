using System;
using EFT;
using EFT.InventoryLogic;
using EFT.Trading;
using EFT.UI;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace QuickSell.Client;

/// <summary>
/// Picks the trader paying the most. GetUserItemPrice answers "no value" until that trader's
/// supply data has been fetched, which normally only happens when the trader screen is opened, so
/// supply data is preloaded as soon as the session is visible and re-fetched on demand.
/// </summary>
internal static class TraderSale
{
    private const long PendingTimeoutMs = 1500;
    private const long RefreshCooldownMs = 2000;

    private static readonly System.Collections.Generic.List<Trader> Traders = new();

    private static IEftSession? _preloadedSession;
    private static Trader? _firstTrader;
    private static IEftSession? _pendingSession;
    private static Item? _pendingItem;
    private static long _deadline;
    private static long _lastRefresh;

    /// <summary>
    /// Fetches supply data for every sale trader once per session: without it the first Ctrl press
    /// waits for a round trip. After a raid the game replaces its Trader objects while the session
    /// object stays the same, so the set is re-checked by identity.
    /// </summary>
    internal static void Preload(IEftSession session)
    {
        if (ReferenceEquals(_preloadedSession, session) && SameTraderSet(session))
        {
            return;
        }

        _preloadedSession = session;
        CollectTraders(session);
        RequestAssortments();
    }

    /// <summary>
    /// Containment, not a positional check: collecting skips raid-only traders, so the recorded
    /// object need not be the first element of <see cref="IEftSession.Traders"/>.
    /// </summary>
    private static bool SameTraderSet(IEftSession session)
    {
        if (_firstTrader == null)
        {
            return false;
        }

        try
        {
            foreach (var trader in session.Traders)
            {
                if (ReferenceEquals(trader, _firstTrader))
                {
                    return true;
                }
            }
        }
        catch
        {
            return false;
        }

        return false;
    }

    internal static void Start(Item item)
    {
        var session = ItemUiContext.Instance?.Session;
        if (session == null)
        {
            QuickSellClient.Notify("QuickSell: no session, sale aborted");
            return;
        }

        CollectTraders(session);
        if (Traders.Count == 0)
        {
            QuickSellClient.Notify("QuickSell: no traders available");
            return;
        }

        if (TrySell(item, session))
        {
            return;
        }

        if (!AnyPriceMissing())
        {
            QuickSellClient.Notify("QuickSell: no trader buys this item");
            return;
        }

        RequestAssortments();
        _pendingSession = session;
        _pendingItem = item;
        _deadline = Environment.TickCount64 + PendingTimeoutMs;
    }

    internal static void Tick()
    {
        var item = _pendingItem;
        if (item == null)
        {
            return;
        }

        if (TrySell(item, _pendingSession))
        {
            ClearPending();
            return;
        }

        if (Environment.TickCount64 >= _deadline)
        {
            ClearPending();
            QuickSellClient.Notify("QuickSell: no trader buys this item");
        }
    }

    private static void ClearPending()
    {
        _pendingItem = null;
        _pendingSession = null;
    }

    /// <summary>True once a trader was chosen; the callback reports whether the sale went through.</summary>
    private static bool TrySell(Item item, IEftSession? session)
    {
        if (session == null)
        {
            return false;
        }

        Trader? best = null;
        int bestAmount = 0;
        double bestRoubles = 0;

        foreach (var trader in Traders)
        {
            try
            {
                var price = trader.GetUserItemPrice(item);
                if (price == null || !price.HasValue)
                {
                    continue;
                }

                int amount = price.Value.Amount;
                if (amount <= 0)
                {
                    continue;
                }

                double roubles = amount * CurrencyCourse(trader);
                if (best == null || roubles > bestRoubles)
                {
                    best = trader;
                    bestAmount = amount;
                    bestRoubles = roubles;
                }
            }
            catch (Exception ex)
            {
                QuickSellClient.LogWarning($"QuickSell: price lookup failed on {trader.Id}: {ex.Message}");
            }
        }

        if (best == null)
        {
            return false;
        }

        Confirm(best, item, bestAmount);
        return true;
    }

    private static void Confirm(Trader trader, Item item, int amount)
    {
        string name = trader.LocalizedName;
        var currency = trader.Settings?.Currency ?? ECurrencyType.RUB;
        string symbol = QuickSellClient.CurrencySymbol(currency);
        string itemId = item.Id;
        int stack = item.StackObjectsCount > 0 ? item.StackObjectsCount : 1;

        var trading = trader._trading;
        if (trading == null)
        {
            QuickSellClient.Notify($"QuickSell: cannot trade with {name}");
            return;
        }

        // The item only leaves the inventory when the server answers, so two presses in quick
        // succession would both sell it. The second ConfirmSell for an already-sold id is what
        // makes the client drop back to the main menu.
        if (!QuickSellClient.TryReserve(itemId))
        {
            QuickSellClient.Log($"QuickSell: {itemId} already has a sale in flight, second press ignored");
            return;
        }

        Comfort.Common.Callback callback = (Action<Comfort.Common.IResult>)(
            result =>
            {
                if (result != null && result.Succeed)
                {
                    QuickSellClient.Notify($"QuickSell: sold to {name} for {amount:N0} {symbol}");
                }
                else
                {
                    QuickSellClient.ReleaseReservation(itemId);
                    QuickSellClient.Notify($"QuickSell: sale to {name} failed: {result?.Error}");
                }
            }
        );

        try
        {
            var references = new Il2CppReferenceArray<TradingItemReference>(
                new[] { new TradingItemReference { Item = item, Count = stack } }
            );

            trading.ConfirmSell(trader.Id, references, amount, callback);
            QuickSellClient.Log($"QuickSell: selling item {itemId} x{stack} to {name} for {amount} {symbol}");
        }
        catch (Exception ex)
        {
            QuickSellClient.ReleaseReservation(itemId);
            QuickSellClient.Notify($"QuickSell: sale to {name} failed: {ex.Message}");
            QuickSellClient.LogWarning($"QuickSell: ConfirmSell failed: {ex}");
        }
    }

    /// <summary>
    /// Rebuilt on every attempt rather than cached: the game replaces its Trader objects after a
    /// raid, and a stale set answers null for every price until the client is restarted.
    /// </summary>
    private static void CollectTraders(IEftSession session)
    {
        Traders.Clear();
        _firstTrader = null;

        try
        {
            foreach (var trader in session.Traders)
            {
                if (trader == null)
                {
                    continue;
                }

                var settings = trader.Settings;
                if (settings != null && settings.AvailableInRaid)
                {
                    continue;
                }

                _firstTrader ??= trader;
                Traders.Add(trader);
            }
        }
        catch (Exception ex)
        {
            QuickSellClient.LogWarning($"QuickSell: cannot enumerate traders: {ex.Message}");
        }
    }

    private static bool AnyPriceMissing()
    {
        foreach (var trader in Traders)
        {
            try
            {
                if (trader._supplyData == null)
                {
                    return true;
                }
            }
            catch
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// RefreshAssortment is also what fetches the supply data GetUserItemPrice needs. The
    /// returned task is deliberately ignored: the result is picked up by the tick instead, which
    /// keeps every inventory access on the ui thread.
    /// </summary>
    private static void RequestAssortments()
    {
        long now = Environment.TickCount64;
        if (now - _lastRefresh < RefreshCooldownMs)
        {
            return;
        }

        _lastRefresh = now;

        foreach (var trader in Traders)
        {
            try
            {
                trader.RefreshAssortment(false, true);
            }
            catch (Exception ex)
            {
                QuickSellClient.LogWarning($"QuickSell: assortment refresh failed on {trader.Id}: {ex.Message}");
            }
        }
    }

    private static double CurrencyCourse(Trader trader)
    {
        var currency = trader.Settings?.Currency ?? ECurrencyType.RUB;
        if (currency == ECurrencyType.RUB)
        {
            return 1d;
        }

        try
        {
            var courses = trader._supplyData?.CurrencyCourses;
            if (courses != null)
            {
                string id = EFT.InventoryLogic.CurrencyUtil.GetCurrencyId(currency);
                if (courses.TryGetValue(id, out double course) && course > 0)
                {
                    return course;
                }
            }
        }
        catch
        {
            // Fall through: the trader is then compared on its raw amount.
        }

        return 1d;
    }
}
