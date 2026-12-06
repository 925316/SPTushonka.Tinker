using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

// Replaces the flea prices SPT derives from the handbook with the live market average, and keeps
// them current while the server runs.
[Injectable(InjectionType.Singleton)]
public sealed class LiveFlea(ISptLogger<Entry> logger, TemplateTable templateTable) : IOnUpdate
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMilliseconds(PriceNumbers.AttemptTimeoutMs) };

    private readonly string _cachePath = Path.Combine(
        Path.GetDirectoryName(typeof(LiveFlea).Assembly.Location) ?? ".",
        PriceNumbers.CacheFile
    );

    private Dictionary<MongoId, double> _prices = new();
    private Task<Dictionary<MongoId, double>?>? _fetch;

    // The cached table is what the server starts from, so a restart without a working mirror still
    // shows live prices instead of SPT's handbook ones.
    internal void LoadCache()
    {
        if (!File.Exists(_cachePath))
        {
            return;
        }

        try
        {
            _prices = Parse(File.ReadAllText(_cachePath)) ?? new Dictionary<MongoId, double>();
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

        // Collected on a later tick: a slow mirror must not hold up the update loop, which also runs
        // the in-raid callbacks.
        _fetch = FetchAsync(cancellationToken);

        return false;
    }

    private async Task<Dictionary<MongoId, double>?> FetchAsync(CancellationToken cancellationToken)
    {
        foreach (var url in PriceNumbers.Sources)
        {
            try
            {
                var body = await Http.GetStringAsync(url, cancellationToken).ConfigureAwait(false);
                var parsed = Parse(body);

                if (parsed is { Count: >= PriceNumbers.MinimumEntries })
                {
                    logger.Info($"[PriceSync] fetched {parsed.Count} prices from {HostOf(url)}");

                    return parsed;
                }

                logger.Warning($"[PriceSync] {HostOf(url)} returned {parsed?.Count ?? 0} usable prices, trying the next source");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.Warning($"[PriceSync] {HostOf(url)} failed: {ex.Message}");
            }
        }

        logger.Warning("[PriceSync] every price source failed, keeping the prices already in use");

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

    private static Dictionary<MongoId, double>? Parse(string json)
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

    private static string HostOf(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host : url;
    }
}
