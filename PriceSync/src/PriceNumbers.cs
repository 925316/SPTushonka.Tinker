namespace PriceSync;

// A number changed here is a rebuild, the pack ships no config.
internal static class PriceNumbers
{
    // Mirrors first: the raw host is frequently unreachable without one.
    internal static readonly string[] Sources =
    [
        "https://gh-proxy.com/https://raw.githubusercontent.com/DrakiaXYZ/SPT-LiveFleaPriceDB/main/prices-regular.json",
        "https://ghfast.top/https://raw.githubusercontent.com/DrakiaXYZ/SPT-LiveFleaPriceDB/main/prices-regular.json",
        "https://raw.githubusercontent.com/DrakiaXYZ/SPT-LiveFleaPriceDB/main/prices-regular.json",
        "https://cdn.jsdelivr.net/gh/DrakiaXYZ/SPT-LiveFleaPriceDB@main/prices-regular.json",
    ];

    internal const int RefreshIntervalSeconds = 3600;
    internal const int AttemptTimeoutMs = 20_000;

    // A mirror that answers with an error page still parses as JSON sometimes, so a download has to
    // look like a price table before it is trusted.
    internal const int MinimumEntries = 1000;

    internal const string CacheFile = "prices-regular.json";
}
