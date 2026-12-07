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

[HarmonyPatch]
internal static class SimpleTooltipShowPatch
{
    /// <summary>
    /// Resolved by signature, not by name: the base <c>Tooltip</c> declares its own <c>Show</c>, so a
    /// name-only target is ambiguous and could silently patch the wrong overload.
    /// </summary>
    private static MethodBase? TargetMethod()
    {
        return typeof(SimpleTooltip).GetMethod(
            "Show",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[]
            {
                typeof(string),
                typeof(Il2CppSystem.Nullable<UnityEngine.Vector2>),
                typeof(float),
                typeof(Il2CppSystem.Nullable<float>),
                typeof(bool),
            },
            null
        );
    }

    // The base class declares both Show overloads, so the concrete tooltip is what has to be
    // checked; a text tooltip that is not the item card must not gain a price line.
    [HarmonyPostfix]
    private static void Postfix(SimpleTooltip __instance, string text)
    {
        if (__instance.TryCast<ItemTooltip>() == null)
        {
            return;
        }

        PriceTooltip.Append(__instance, text);
    }
}

internal static class PriceTooltip
{
    private const int CacheLimit = 512;
    private const long RetryDelayMs = 5000;
    private const string FleaColor = "6FCF97";

    private static readonly Dictionary<string, string> CachedLines = new(StringComparer.Ordinal);

    // One colour per trader so the name is recognisable without reading it. Ids are the ones the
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
    private static long _retryAt;
    private static Il2CppSystem.Collections.Generic.Dictionary<string, float>? _fleaTable;
    private static int _fleaGeneration;
    private static int _traderVersion = -1;
    private static int _cachedGeneration;

    /// <summary>
    /// Fetched once, from the menu, so a raid never has to ask the server for it: the raid inventory
    /// is then a dictionary lookup plus local price arithmetic.
    /// </summary>
    internal static void EnsurePrices(IEftSession session)
    {
        if (_tableRequested || EFT.InGameStatus.InRaid || !QuickSellClient.IsTooltipEnabled)
        {
            return;
        }

        // A dead route must not be hammered once per frame for the whole session.
        if (Environment.TickCount64 < _retryAt)
        {
            return;
        }

        _tableRequested = true;

        var callback = (Action<Comfort.Common.Result<Il2CppSystem.Collections.Generic.Dictionary<string, float>>>)(
            result =>
            {
                if (result != null && result.Succeed && result.Value != null)
                {
                    _fleaTable = result.Value;
                    _fleaGeneration++;
                }
                else
                {
                    _tableRequested = false;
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
            QuickSellClient.LogWarning($"QuickSell: flea price table request failed: {ex.Message}");
        }
    }

    internal static void Append(SimpleTooltip tooltip, string? text)
    {
        try
        {
            if (text == null || !QuickSellClient.IsTooltipEnabled)
            {
                return;
            }

            var item = QuickSellClient.TooltipItem();
            if (item == null)
            {
                return;
            }

            if (TraderSale.Version != _traderVersion || _fleaGeneration != _cachedGeneration)
            {
                CachedLines.Clear();
                _traderVersion = TraderSale.Version;
                _cachedGeneration = _fleaGeneration;
            }

            string itemId = item.Id;
            if (!CachedLines.TryGetValue(itemId, out string? lines))
            {
                long started = Environment.TickCount64;
                lines = Build(item, out bool complete);
                if (lines.Length == 0)
                {
                    return;
                }

                if (!_logged)
                {
                    _logged = true;
                    QuickSellClient.Log(
                        $"QuickSell: tooltip prices active, first item {itemId} in {Environment.TickCount64 - started} ms"
                    );
                }

                // An incomplete answer is left uncached so a later hover picks up the supply data
                // or the price table once they land, instead of freezing the item without a line.
                if (complete)
                {
                    if (CachedLines.Count >= CacheLimit)
                    {
                        CachedLines.Clear();
                    }

                    CachedLines[itemId] = lines;
                }
            }

            tooltip.SetText(text + lines);
        }
        catch (Exception ex)
        {
            QuickSellClient.LogWarning($"QuickSell: tooltip prices failed: {ex.Message}");
        }
    }

    private static string Build(Item item, out bool complete)
    {
        complete = true;

        var text = new StringBuilder(96);
        const string Symbol = "\u20BD";

        if (TraderSale.BestPrice(item, out var trader, out _, out double roubles))
        {
            string color = ColorOf(trader.Id);
            text.Append("<br><color=#").Append(color).Append('>')
                .Append(trader.LocalizedName).Append(": ")
                .Append(Money(roubles)).Append(Symbol).Append("</color>");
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
                text.Append("<br><color=#").Append(FleaColor).Append(">Flea: ")
                    .Append(Money(unit * stack)).Append(Symbol).Append("</color>");
            }
        }

        return text.ToString();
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
