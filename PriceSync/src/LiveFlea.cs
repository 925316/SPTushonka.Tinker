using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace PriceSync;

// SPT's handbook prices are only a fallback; the live market average is what the flea should charge,
// and it has to be refreshed while the server stays up.
[Injectable(InjectionType.Singleton)]
public sealed class LiveFlea(ISptLogger<Entry> logger, TemplateTable templateTable) : IOnUpdate
{
    private static readonly HttpClient Http = new(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All })
    {
        Timeout = TimeSpan.FromMilliseconds(PriceNumbers.AttemptTimeoutMs),
    };

    private readonly string _cachePath = Path.Combine(
        Path.GetDirectoryName(typeof(LiveFlea).Assembly.Location) ?? ".",
        PriceNumbers.CacheFile
    );

    private Dictionary<MongoId, double> _prices = new();
    private Task<Dictionary<MongoId, double>?>? _fetch;

    // The cached table is what the server starts from, so a restart without a working download still
    // shows live prices instead of SPT's handbook ones.
    internal void LoadCache()
    {
        if (!File.Exists(_cachePath))
        {
            return;
        }

        try
        {
            _prices = ParseCache(File.ReadAllText(_cachePath)) ?? new Dictionary<MongoId, double>();
        }
        catch (Exception ex)
        {
            logger.Warning($"[PriceSync] could not read {PriceNumbers.CacheFile}: {ex.Message}");
        }
    }

    // Called before the flea is built, so an empty cache is normal on the first start and not worth
    // a line of its own.
    internal void ApplyCached()
    {
        if (_prices.Count == 0)
        {
            return;
        }

        Apply();
    }

    // Only items the server already prices are touched: writing a key that is not in the table would
    // resize it while request threads are reading, and a missing entry falls back to the handbook
    // price anyway.
    internal void Apply()
    {
        var applied = 0;

        foreach (var (tpl, price) in _prices)
        {
            if (!templateTable.Prices.ContainsKey(tpl))
            {
                continue;
            }

            templateTable.Prices[tpl] = price;
            applied++;
        }

        logger.Info($"[PriceSync] {applied} flea prices come from the live market");
    }

    public async Task<bool> OnUpdateAsync(long secondsSinceLastRun, CancellationToken cancellationToken)
    {
        if (_fetch is not null)
        {
            if (!_fetch.IsCompleted)
            {
                return false;
            }

            var fetched = await _fetch.ConfigureAwait(false);
            _fetch = null;

            if (fetched is null)
            {
                return true;
            }

            _prices = fetched;
            Apply();
            await SaveCacheAsync(cancellationToken).ConfigureAwait(false);

            return true;
        }

        if (secondsSinceLastRun < PriceNumbers.RefreshIntervalSeconds)
        {
            return false;
        }

        // Collected on a later tick: a slow download must not hold up the update loop, which also runs
        // the in-raid callbacks.
        _fetch = FetchAsync(cancellationToken);

        return false;
    }

    private async Task<Dictionary<MongoId, double>?> FetchAsync(CancellationToken cancellationToken)
    {
        var timer = Stopwatch.StartNew();

        try
        {
            using var response = await Http
                .GetAsync(PriceNumbers.Source, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);

            var parsed = ParseDump(document);

            if (parsed is { Count: >= PriceNumbers.MinimumEntries })
            {
                logger.Info($"[PriceSync] fetched {parsed.Count} prices from {PriceNumbers.Source} in {timer.ElapsedMilliseconds}ms");

                return parsed;
            }

            logger.Warning($"[PriceSync] {PriceNumbers.Source} returned only {parsed?.Count ?? 0} usable prices, keeping the ones in use");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.Warning($"[PriceSync] {PriceNumbers.Source} failed: {ex.Message}");
        }

        return null;
    }

    private async Task SaveCacheAsync(CancellationToken cancellationToken)
    {
        try
        {
            var json = JsonSerializer.Serialize(_prices.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value));
            await File.WriteAllTextAsync(_cachePath, json, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.Warning($"[PriceSync] could not write {PriceNumbers.CacheFile}: {ex.Message}");
        }
    }

    // The dump nests every item under data.items, keyed by its tpl, and only reports an average for
    // items that were actually listed in the last 24 hours.
    private static Dictionary<MongoId, double>? ParseDump(JsonDocument document)
    {
        if (
            !document.RootElement.TryGetProperty("data", out var data)
            || !data.TryGetProperty("items", out var items)
            || items.ValueKind is not JsonValueKind.Object
        )
        {
            return null;
        }

        var prices = new Dictionary<MongoId, double>();

        foreach (var item in items.EnumerateObject())
        {
            if (
                item.Value.ValueKind is not JsonValueKind.Object
                || !item.Value.TryGetProperty("avg24hPrice", out var price)
                || price.ValueKind is not JsonValueKind.Number
                || !MongoId.IsValidMongoId(item.Name)
            )
            {
                continue;
            }

            var value = price.GetDouble();
            if (value > 0)
            {
                prices[item.Name] = value;
            }
        }

        return prices;
    }

    private static Dictionary<MongoId, double>? ParseCache(string json)
    {
        var raw = JsonSerializer.Deserialize<Dictionary<string, double>>(json);
        if (raw is null)
        {
            return null;
        }

        var prices = new Dictionary<MongoId, double>(raw.Count);

        foreach (var (tpl, price) in raw)
        {
            if (price > 0 && MongoId.IsValidMongoId(tpl))
            {
                prices[tpl] = price;
            }
        }

        return prices;
    }
}
