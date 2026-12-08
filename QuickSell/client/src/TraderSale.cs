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
    private static bool _raidSupplyRequested;
    private static long _deadline;
    private static long _lastRefresh;

    /// <summary>
    /// Fetches supply data for every sale trader once per session: without it a price lookup answers
    /// "no value". After a raid the game replaces its Trader objects while the session object stays
    /// the same, so the set is re-checked by identity.
    /// </summary>
    internal static void Preload(IEftSession session)
    {
        if (EFT.InGameStatus.InRaid)
        {
            // The menu-time set is the one whose _supplyData is still loaded, which is what the
            // tooltip and the Ctrl press read, so it is kept. A raid entered without any set gets
            // one collected, and asking for assortments is allowed once for the session that never
            // opened a trader screen.
            if (Traders.Count == 0)
            {
                CollectTraders(session);
                Version++;
            }

            if (!_raidSupplyRequested && AnyPriceMissing())
            {
                _raidSupplyRequested = true;
                RequestAssortments();
            }

            return;
        }

        _raidSupplyRequested = false;

        if (ReferenceEquals(_preloadedSession, session) && SameTraderSet(session))
        {
            return;
        }

        _preloadedSession = session;
        CollectTraders(session);
        Version++;
        RequestAssortments();
    }

    internal static int Count => Traders.Count;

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

        if (!BestPrice(item, out var best, out int amount, out _))
        {
            return false;
        }

        Confirm(best, item, amount);
        return true;
    }

    /// <summary>
    /// Compares in roubles; the amount stays in that trader's own currency, which is what
    /// ConfirmSell expects.
    /// </summary>
    internal static bool BestPrice(Item item, out Trader trader, out int amount, out double roubles)
    {
        trader = null!;
        amount = 0;
        roubles = 0;

        foreach (var candidate in Traders)
        {
            try
            {
                var price = candidate.GetUserItemPrice(item);
                if (price == null || !price.HasValue)
                {
                    continue;
                }

                int candidateAmount = price.Value.Amount;
                if (candidateAmount <= 0)
                {
                    continue;
                }

                double candidateRoubles = candidateAmount * CurrencyCourse(candidate);
                if (trader == null || candidateRoubles > roubles)
                {
                    trader = candidate;
                    amount = candidateAmount;
                    roubles = candidateRoubles;
                }
            }
            catch (Exception ex)
            {
                WarnOnce(candidate.Id, ex);
            }
        }

        return trader != null;
    }

    /// <summary>
    /// Changes whenever the trader objects are recollected, so a price computed against the previous
    /// set can be dropped instead of kept.
    /// </summary>
    internal static int Version { get; private set; }

    // A hovered item asks every trader, so one that throws would fill the log once per hover.
    private static readonly System.Collections.Generic.HashSet<string> Warned =
        new(StringComparer.Ordinal);

    private static void WarnOnce(string traderId, Exception ex)
    {
        if (Warned.Add(traderId))
        {
            QuickSellClient.LogWarning($"QuickSell: price lookup failed on {traderId}: {ex.Message}");
        }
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

    internal static bool AnyPriceMissing()
    {
        if (Traders.Count == 0)
        {
            return true;
        }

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
