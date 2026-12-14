using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Routers;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Cloners;
using Path = System.IO.Path;

namespace PresetTrader;
public partial class Refresher
{
    // Editors save in several steps; reading inside this window gets a partial file.
    private const int PresetReloadQuietMs = 300;

    private const int PresetReloadWarnThrottleMs = 5000;

    private static readonly (string RelativePath, PresetFileShape Shape, int Round)[] WatchedPresets =
    [
        ("db/equipmentPresets.json", PresetFileShape.PresetSetList, RotationBuilds),
        ("db/consumablePresets.json", PresetFileShape.PresetSetList, RotationBuilds),
        ("db/keyPresets.json", PresetFileShape.NamedItemList, RotationKeyPacks),
        ("db/gunsmithPresets.json", PresetFileShape.NamedItemList, RotationGunsmith),
        ("db/weaponPresets.json", PresetFileShape.NamedItemList, RotationBuilds)
    ];

    private FileSystemWatcher? _presetWatcher;
    private long _lastPresetChangeUnixMs;
    private long _lastPresetWarnUnixMs;
    private int _baseJsonRestartWarned;
    private volatile bool _presetsDirty;

    private readonly object _presetChangeGate = new();
    private string? _lastChangedPresetFile;

    /// <summary>
    /// Starts watching the db folder. An edit only sets a dirty flag and is applied
    /// on the next assort fetch, so no purchase can race a half-rebuilt assort.
    /// </summary>
    public void StartWatchingPresets()
    {
        if (_presetWatcher is not null)
        {
            return;
        }

        var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var presetDirectory = Path.Combine(pathToMod, "db");
        if (!Directory.Exists(presetDirectory))
        {
            logger.Warning($"[PresetTrader]: {presetDirectory} not found, live preset reload disabled");
            return;
        }

        var watcher = new FileSystemWatcher(presetDirectory, "*.json")
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
            IncludeSubdirectories = false
        };

        watcher.Changed += (_, args) => OnPresetPathTouched(args.FullPath);
        watcher.Created += (_, args) => OnPresetPathTouched(args.FullPath);
        watcher.Deleted += (_, args) => OnPresetPathTouched(args.FullPath);
        watcher.Renamed += (_, args) => OnPresetPathTouched(args.FullPath);
        watcher.Error += (_, args) => OnPresetWatcherError(args.GetException());

        watcher.EnableRaisingEvents = true;

        // Keep the instance referenced or the GC collects it and events stop silent.
        _presetWatcher = watcher;

        logger.Debug($"[PresetTrader]: watching {presetDirectory} for preset edits");
    }

    /// <summary>
    /// Rebuilds the round the edited file feeds and returns true so the caller skips
    /// rotating, making the edit visible on the open that triggered it.
    /// </summary>
    public bool TryApplyPresetChange(MongoId sessionId)
    {
        if (!_presetsDirty || _traderId is null)
        {
            return false;
        }

        if (CurrentUnixMs() - Interlocked.Read(ref _lastPresetChangeUnixMs) < PresetReloadQuietMs)
        {
            return true;
        }

        var traderId = _traderId.Value;
        if (!tradersTable.TryGetValue(traderId, out var traderData))
        {
            return false;
        }

        string? changedFile;
        lock (_presetChangeGate)
        {
            changedFile = _lastChangedPresetFile;
        }

        var questSet = GetActiveQuestPresetSet(sessionId);
        var round = ResolveRoundForEdit(changedFile, questSet);

        switch (InspectPresetFiles(round))
        {
            case PresetFileState.Unreadable:
                return true;
            case PresetFileState.Invalid:
                _presetsDirty = false;
                WarnThrottled("preset edit ignored, keeping the current assorts");

                return true;
        }

        if (TryRebuildRound(traderId, traderData, round, questSet))
        {
            _presetsDirty = false;

            lock (_presetChangeGate)
            {
                _lastChangedPresetFile = null;
            }

            logger.Debug("[PresetTrader]: presets reloaded from disk");
        }

        return true;
    }

    private void OnPresetPathTouched(string fullPath)
    {
        Interlocked.Exchange(ref _lastPresetChangeUnixMs, CurrentUnixMs());

        var fileName = Path.GetFileName(fullPath);

        if (string.Equals(fileName, "base.json", StringComparison.OrdinalIgnoreCase))
        {
            if (Interlocked.Exchange(ref _baseJsonRestartWarned, 1) == 0)
            {
                logger.Warning(
                    "[PresetTrader]: db/base.json is only read at startup; restart the server to apply it");
            }

            return;
        }

        if (!_gunsmithPresetsEnabled
            && string.Equals(fileName, "gunsmithPresets.json", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!_builtInWeaponPresetsEnabled
            && string.Equals(fileName, "weaponPresets.json", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!_keyPacksEnabled
            && string.Equals(fileName, "keyPresets.json", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        lock (_presetChangeGate)
        {
            _lastChangedPresetFile = fileName;
        }

        _presetsDirty = true;
    }

    private void OnPresetWatcherError(Exception? exception)
    {
        // A buffer overflow drops events; force a reload instead of serving stale presets.
        _presetsDirty = true;

        logger.Warning($"[PresetTrader]: preset watcher failed, forcing a reload: {exception?.Message}");
    }

    private PresetFileState InspectPresetFiles(int round)
    {
        var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var state = PresetFileState.Valid;

        foreach (var (relativePath, shape, fileRound) in WatchedPresets)
        {
            // Only the files this round reads can break it.
            if (fileRound != round)
            {
                continue;
            }

            try
            {
                var raw = File.ReadAllText(Path.Combine(pathToMod, relativePath));

                if (shape == PresetFileShape.PresetSetList)
                {
                    jsonUtil.Deserialize<List<PresetSet>>(raw);
                }
                else
                {
                    jsonUtil.Deserialize<Dictionary<string, List<Item>>>(raw);
                }
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                // Legal state: the populate step warns and sells nothing.
            }
            catch (JsonException ex)
            {
                WarnThrottled($"{relativePath} is not valid JSON ({ex.Message})");

                return PresetFileState.Invalid;
            }
            catch (IOException)
            {
                return PresetFileState.Unreadable;
            }
            catch (Exception ex)
            {
                WarnThrottled($"{relativePath} could not be read ({ex.Message})");

                state = PresetFileState.Unreadable;
            }
        }

        return state;
    }

    /// <summary>
    /// Jumps to the round the edited file feeds, so an edit is never hidden behind
    /// an unrelated round. The gunsmith round needs active quests.
    /// </summary>
    private int ResolveRoundForEdit(string? changedFile, HashSet<string>? questSet)
    {
        if (string.IsNullOrEmpty(changedFile))
        {
            return -1;
        }

        // entryPresets.json is sold on every round, so an edit must keep the current round.
        if (string.Equals(changedFile, "entryPresets.json", StringComparison.OrdinalIgnoreCase))
        {
            return -1;
        }

        foreach (var (relativePath, _, round) in WatchedPresets)
        {
            if (!string.Equals(Path.GetFileName(relativePath), changedFile, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return IsRoundEnabled(round, questSet) ? round : RotationBuilds;
        }

        return -1;
    }

    private AssortSnapshot TakeSnapshot(Trader traderData)
    {
        return new AssortSnapshot(
            [.. traderData.Assort.Items],
            new Dictionary<MongoId, List<List<BarterScheme>>>(traderData.Assort.BarterScheme),
            new Dictionary<MongoId, int>(traderData.Assort.LoyalLevelItems),
            new Dictionary<MongoId, MongoId>(_buildRootIds),
            new Dictionary<MongoId, string>(_buildSignatures),
            new Dictionary<MongoId, List<Item>>(_keyPackByRootId));
    }

    // Returns true when the round was rebuilt, false when it was rolled back.
    private bool TryRebuildRound(MongoId traderId, Trader traderData, int round, HashSet<string>? questSet)
    {
        var snapshot = TakeSnapshot(traderData);

        try
        {
            lock (_assortGate)
            {
                if (round >= 0)
                {
                    _rotationState = round;
                }

                ClearAssort(traderData);
                ResetAssortTracking();
                PopulateRound(traderId, traderData, questSet);
            }

            return true;
        }
        catch (Exception ex)
        {
            lock (_assortGate)
            {
                RestoreAssort(traderData, snapshot);
            }

            WarnThrottled($"reload failed, keeping the current assorts ({ex.Message})");

            return false;
        }
    }

    private void RestoreAssort(Trader traderData, AssortSnapshot snapshot)
    {
        ClearAssort(traderData);

        traderData.Assort.Items.AddRange(snapshot.Items);

        foreach (var (key, value) in snapshot.BarterScheme)
        {
            traderData.Assort.BarterScheme[key] = value;
        }

        foreach (var (key, value) in snapshot.LoyalLevelItems)
        {
            traderData.Assort.LoyalLevelItems[key] = value;
        }

        _buildRootIds.Clear();
        foreach (var (key, value) in snapshot.BuildRootIds)
        {
            _buildRootIds[key] = value;
        }

        _buildSignatures.Clear();
        foreach (var (key, value) in snapshot.BuildSignatures)
        {
            _buildSignatures[key] = value;
        }

        _keyPackByRootId.Clear();
        foreach (var (key, value) in snapshot.KeyPacks)
        {
            _keyPackByRootId[key] = value;
        }
    }

    private void WarnThrottled(string message)
    {
        var now = CurrentUnixMs();
        if (now - Interlocked.Read(ref _lastPresetWarnUnixMs) < PresetReloadWarnThrottleMs)
        {
            return;
        }

        Interlocked.Exchange(ref _lastPresetWarnUnixMs, now);

        logger.Warning($"[PresetTrader]: {message}");
    }

    private sealed record AssortSnapshot(
        List<Item> Items,
        Dictionary<MongoId, List<List<BarterScheme>>> BarterScheme,
        Dictionary<MongoId, int> LoyalLevelItems,
        Dictionary<MongoId, MongoId> BuildRootIds,
        Dictionary<MongoId, string> BuildSignatures,
        Dictionary<MongoId, List<Item>> KeyPacks);

    private enum PresetFileShape
    {
        PresetSetList,
        NamedItemList
    }

    private enum PresetFileState
    {
        Valid,
        Invalid,
        Unreadable
    }
}
