using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;

namespace QuickSell.Client;

/// <summary>
/// Adds the price lines by rewriting the tooltip text on its way in. A postfix that wrote the label
/// afterwards would depend on <see cref="SimpleTooltip.SetText"/>, which this build inlines into its
/// callers - BepInEx reports exactly that - so the patch installs and never runs.
/// </summary>
[HarmonyPatch]
internal static class SimpleTooltipShowPatch
{
    /// <summary>
    /// The overload that takes the tooltip text first. Several <c>Show</c> methods exist across the
    /// hierarchy, so the first parameter type is what picks the right one out.
    /// </summary>
    private static MethodBase? TargetMethod()
    {
        foreach (var method in typeof(SimpleTooltip).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
        {
            var parameters = method.GetParameters();
            if (method.Name == "Show" && parameters.Length > 0 && parameters[0].ParameterType == typeof(string))
            {
                return method;
            }
        }

        QuickSellClient.LogWarning("QuickSell: SimpleTooltip.Show(string, ...) not found, prices are off");
        return null;
    }

    [HarmonyPrefix]
    private static void Prefix(ref string text)
    {
        try
        {
            PriceTooltip.AppendTo(ref text);
        }
        catch (Exception ex)
        {
            QuickSellClient.LogWarning($"QuickSell: tooltip prices failed: {ex.Message}");
        }
    }
}

internal static class PriceTooltip
{
    private const int CacheLimit = 512;
    private const long RetryDelayMs = 5000;
    private const long RefreshIntervalMs = 5 * 60 * 1000;
    private const long PartialHoldMs = 300;
    private const string FleaColor = "6FCF97";

    private struct Entry
    {
        internal string Lines;
        internal long ExpiresAt;
    }

    private static readonly Dictionary<string, Entry> Cache = new(StringComparer.Ordinal);

    // One colour per trader, so the name is recognisable without reading it. The ids are the ones the
    // client uses for the traders in the database.
    private static readonly Dictionary<string, string> Colors = new(StringComparer.Ordinal)
    {
        ["54cb50c76803fa8b248b4571"] = "E5705C",
        ["54cb57776803fa99248b456e"] = "5BC8DE",
        ["579dc571d53a0658a154fbec"] = "C9A46C",
        ["58330581ace78e27b8b10cee"] = "77B4F5",
        ["5935c25fb3acc3127c3d8cd9"] = "7DC97D",
        ["5a7c2eca46aef81a7ca2145d"] = "E9A93D",
        ["5ac3b934156ae10c4430e83c"] = "B98BEA",
        ["5c0647fdd443bc2504c2d371"] = "A8CE45",
        ["638f541a29ffd1183d187f57"] = "E7D350",
        ["6617beeaa9cfa777ca915b7c"] = "FF8A5C",
    };

    private static bool _tableRequested;
    private static bool _logged;
    private static bool _warnedFetch;
    private static bool _reportedEmpty;
    private static long _retryAt;
    private static long _fetchedAt;
    private static Il2CppSystem.Collections.Generic.Dictionary<string, float>? _fleaTable;
    private static int _fleaGeneration;
    private static int _traderVersion = -1;
    private static int _cachedGeneration = -1;

    /// <summary>
    /// No tooltip-type or view-type filter on purpose. The stash hover card is a plain
    /// <see cref="SimpleTooltip"/> - <c>EFT.UI.ItemTooltip</c> carries an Offer and a
    /// RagfairOfferItemView, so it is only the trade-offer card - and an allow-list of item views
    /// dropped every screen missing from it without a word, this path having nothing to log.
    /// </summary>
    internal static void AppendTo(ref string text)
    {
        var item = ContextItem();
        if (item == null)
        {
            return;
        }

        string lines = LinesFor(item);
        if (lines.Length > 0)
        {
            text += lines;
        }
    }

    private static Item? ContextItem()
    {
        try
        {
            return ItemUiContext.Instance?.CurrentItemContext?.Item;
        }
        catch
        {
            return null;
        }
    }

    private static string LinesFor(Item item)
    {
        var session = GetSession();
        if (session != null)
        {
            TraderSale.Preload(session);
            EnsurePrices(session);
        }

        // A recollect replaces the Trader objects, so every price computed against the old set goes
        // with them.
        if (TraderSale.Version != _traderVersion || _fleaGeneration != _cachedGeneration)
        {
            Cache.Clear();
            _traderVersion = TraderSale.Version;
            _cachedGeneration = _fleaGeneration;
        }

        string itemId = item.Id;
        long now = Environment.TickCount64;
        if (Cache.TryGetValue(itemId, out var entry) && entry.ExpiresAt > now)
        {
            return entry.Lines;
        }

        string lines = Build(item, out bool complete);
        if (lines.Length == 0)
        {
            ReportEmpty(item);
        }

        if (Cache.Count >= CacheLimit)
        {
            Cache.Clear();
        }

        // A partial answer is held only briefly. Supply data and the price table arrive a round trip
        // after the first hover, so recomputing immediately would walk every trader on every hover
        // while it lands.
        Cache[itemId] = new Entry
        {
            Lines = lines,
            ExpiresAt = complete ? long.MaxValue : now + PartialHoldMs,
        };

        if (!_logged && lines.Length > 0)
        {
            _logged = true;
            QuickSellClient.Log(
                $"QuickSell: tooltip prices active for {itemId}, raid={EFT.InGameStatus.InRaid}"
            );
        }

        return lines;
    }

    /// <summary>
    /// Fetched from the menu and refreshed while the session lasts, so a raid normally only reads
    /// memory. A raid that starts without a table asks for it once instead of showing nothing.
    /// </summary>
    internal static void EnsurePrices(IEftSession session)
    {
        if (_tableRequested || !QuickSellClient.IsTooltipEnabled)
        {
            return;
        }

        long now = Environment.TickCount64;
        if (_fleaTable == null)
        {
            // A dead route must not be hammered for the whole session.
            if (now < _retryAt)
            {
                return;
            }
        }
        else if (EFT.InGameStatus.InRaid || now - _fetchedAt < RefreshIntervalMs)
        {
            return;
        }

        _tableRequested = true;

        var callback = (Action<Comfort.Common.Result<Il2CppSystem.Collections.Generic.Dictionary<string, float>>>)(
            result =>
            {
                _tableRequested = false;

                if (result != null && result.Succeed && result.Value != null)
                {
                    _fleaTable = result.Value;
                    _fetchedAt = Environment.TickCount64;
                    _fleaGeneration++;
                }
                else
                {
                    _retryAt = Environment.TickCount64 + RetryDelayMs;
                }
            }
        );

        try
        {
            session.RagfairGetPrices(callback);
        }
        catch (Exception ex)
        {
            _tableRequested = false;
            _retryAt = Environment.TickCount64 + RetryDelayMs;

            if (!_warnedFetch)
            {
                _warnedFetch = true;
                QuickSellClient.LogWarning($"QuickSell: flea price table request failed: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Written once per session, so "no line appeared" is attributable: a missing table and an item
    /// nobody buys look the same in the tooltip itself.
    /// </summary>
    private static void ReportEmpty(Item item)
    {
        if (_reportedEmpty)
        {
            return;
        }

        _reportedEmpty = true;
        QuickSellClient.Log(
            $"QuickSell: tooltip prices empty for {item.Id}, raid={EFT.InGameStatus.InRaid}, "
                + $"table={(_fleaTable == null ? "missing" : "loaded")}, traders={TraderSale.Count}, "
                + $"supply={(!TraderSale.AnyPriceMissing() ? "loaded" : "missing")}, "
                + $"fleaAllowed={item.CanSellOnRagfair}"
        );
    }

    private static IEftSession? GetSession()
    {
        try
        {
            return ItemUiContext.Instance?.Session;
        }
        catch
        {
            return null;
        }
    }

    private static string Build(Item item, out bool complete)
    {
        complete = true;

        var text = new StringBuilder(96);
        const string Symbol = "\u20BD";

        if (TraderSale.BestPrice(item, out var trader, out _, out double roubles))
        {
            text.Append("<br><color=#").Append(ColorOf(trader.Id)).Append('>')
                .Append(trader.LocalizedName).Append("</color>: ")
                .Append(Price(roubles)).Append(Symbol);
        }
        else if (TraderSale.AnyPriceMissing())
        {
            complete = false;
        }

        if (item.CanSellOnRagfair)
        {
            string template = item.TemplateId;
            var table = _fleaTable;
            if (table == null)
            {
                complete = false;
            }
            else if (table.TryGetValue(template, out float unit) && unit > 0f)
            {
                int stack = item.StackObjectsCount > 0 ? item.StackObjectsCount : 1;
                double total = unit * stack;
                text.Append("<br><color=#").Append(FleaColor).Append(">Flea</color>: ")
                    .Append(Price(total)).Append(Symbol);
            }
            else
            {
                // Sellable on the flea but absent from the table: that is a table still arriving,
                // not an item with no market. Treating it as complete would cache the empty answer
                // and leave the item without a line for the rest of the session.
                complete = false;
            }
        }

        return text.ToString();
    }

    /// <summary>Money in the colour for its value; the label keeps the trader's own colour.</summary>
    private static string Price(double roubles)
    {
        return "<color=#" + PriceTier.ColorOf(roubles) + ">" + Money(roubles) + "</color>";
    }

    private static string ColorOf(string traderId)
    {
        return Colors.TryGetValue(traderId, out string? color) ? color : "FFFFFF";
    }

    private static string Money(double value)
    {
        value = Math.Round(value);
        if (value >= 1_000_000)
        {
            return (value / 1_000_000d).ToString("0.##", CultureInfo.InvariantCulture) + "M";
        }

        if (value >= 10_000)
        {
            return (value / 1_000d).ToString("0.#", CultureInfo.InvariantCulture) + "k";
        }

        return value.ToString("#,0", CultureInfo.InvariantCulture);
    }
}

/// <summary>
/// A fixed colour curve for the amount, so the same price always reads the same colour and the scale
/// can be learned by looking. Only the number is graded; the labels keep their own colours.
/// </summary>
internal static class PriceTier
{
    // Ascending upper bounds in roubles, with one more colour than bounds: anything above the last
    // bound takes the final colour.
    private static readonly double[] UpperBounds =
    {
        10_000,
        50_000,
        150_000,
        400_000,
        1_000_000,
        3_000_000,
    };

    private static readonly string[] Hexes =
    {
        "9AA3AD",
        "D6DEE6",
        "6FCF97",
        "5BC8DE",
        "77B4F5",
        "B98BEA",
        "E9A93D",
    };

    internal static string ColorOf(double roubles)
    {
        for (int i = 0; i < UpperBounds.Length; i++)
        {
            if (roubles < UpperBounds[i])
            {
                return Hexes[i];
            }
        }

        return Hexes[Hexes.Length - 1];
    }
}
