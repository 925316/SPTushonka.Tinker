namespace PriceSync;

// A number changed here is a rebuild, the pack ships no config.
internal static class PriceNumbers
{
    internal const string Source = "https://json.tarkov.dev/regular/items";

    internal const int RefreshIntervalSeconds = 3600;
    internal const int AttemptTimeoutMs = 60_000;

    // A truncated or error payload still parses as JSON, so a download has to look like the item
    // dump before it is trusted.
    internal const int MinimumEntries = 1000;

    internal const string CacheFile = "prices-regular.json";
}
