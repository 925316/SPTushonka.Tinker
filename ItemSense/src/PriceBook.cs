using System;
using System.Globalization;

namespace ItemSense;

/// <summary>
/// The flea price table (template id -&gt; average unit price). Requested once from the client
/// session; a failed request is retried after a short delay, and once loaded it is never re-requested.
/// </summary>
internal static class PriceBook
{
    private const long RetryDelayMs = 5000;

    private static Il2CppSystem.Collections.Generic.Dictionary<string, float>? _table;
    private static bool _requested;
    private static long _retryAt;

    internal static bool Ready => _table != null;

    /// <summary>Call every frame with the current session; cheap once the table is loaded.</summary>
    internal static void Tick(EFT.IEftSession? session)
    {
        if (_table != null || _requested || session == null)
        {
            return;
        }

        if (Environment.TickCount64 < _retryAt)
        {
            return;
        }

        _requested = true;

        var callback = (Action<Comfort.Common.Result<Il2CppSystem.Collections.Generic.Dictionary<string, float>>>)(
            result =>
            {
                _requested = false;
                if (result != null && result.Succeed && result.Value != null)
                {
                    _table = result.Value;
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
        catch
        {
            _requested = false;
            _retryAt = Environment.TickCount64 + RetryDelayMs;
        }
    }

    internal static float UnitPrice(string templateId)
    {
        var table = _table;
        if (table == null || string.IsNullOrEmpty(templateId))
        {
            return 0f;
        }

        return table.TryGetValue(templateId, out float price) ? price : 0f;
    }
}

/// <summary>
/// A fixed colour curve for a rouble amount, so the same price always reads the same colour. One more
/// colour than bounds; anything above the last bound takes the final colour.
/// </summary>
internal static class PriceTier
{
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

internal static class Money
{
    internal static string Format(double value)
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
