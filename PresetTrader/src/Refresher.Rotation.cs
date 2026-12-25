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
    public void RecordOtherTraderAssortFetch()
    {
        Interlocked.Exchange(ref _lastOtherTraderAssortFetchUnixMs, CurrentUnixMs());
    }

    /// <summary>
    /// Rotates on a deliberate open/refresh: a lone assort fetch that is
    /// neither a bulk-refresh companion nor the post-purchase auto-refresh.
    /// </summary>
    public async Task OnOwnTraderAssortFetchedAsync(MongoId sessionId, CancellationToken cancellationToken)
    {
        if (_traderId is null)
        {
            return;
        }

        // Let companion fetches land before deciding.
        try
        {
            await Task.Delay(RotationDecisionDelayMs, cancellationToken);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        try
        {
            lock (_assortGate)
            {
                if (_traderId is null)
                {
                    return;
                }

                var decisionNow = CurrentUnixMs();
                DetachInjectedKeyPacksLocked();

                if (decisionNow - Interlocked.Read(ref _lastOtherTraderAssortFetchUnixMs) < CompanionWindowMs)
                {
                    return;
                }

                if (decisionNow - Interlocked.Read(ref _lastPurchaseUnixMs) < PostPurchaseSuppressMs)
                {
                    return;
                }

                if (decisionNow - Interlocked.Read(ref _lastRotationUnixMs) < MinRotationIntervalMs)
                {
                    return;
                }

                // An edit beats rotating: the player changed a file, not asked for the next round.
                if (TryApplyPresetChangeLocked(sessionId, decisionNow))
                {
                    return;
                }

                Interlocked.Exchange(ref _lastRotationUnixMs, decisionNow);
                RotateLocked(_traderId.Value, sessionId);
            }
        }
        catch (Exception ex)
        {
            logger.Error($"[PresetTrader]: Could not decide the next assortment: {ex}");
        }
    }

    public void NotifyTrade()
    {
        Interlocked.Exchange(ref _lastPurchaseUnixMs, CurrentUnixMs());
    }

    public void InitialLoad()
    {
        if (_traderId is null)
        {
            return;
        }

        var traderId = _traderId.Value;

        if (!tradersTable.TryGetValue(traderId, out var traderData))
        {
            logger.Error($"[PresetTrader]: Trader {traderId} not found, cannot load presets");
            return;
        }

        lock (_assortGate)
        {
            var snapshot = TakeSnapshot(traderData);

            try
            {
                _rotationState = RotationBuilds;

                if (_gunsmithPresetsEnabled)
                {
                    try
                    {
                        ValidateQuestPresetMapping();
                    }
                    catch (Exception ex)
                    {
                        logger.Warning(
                            $"[PresetTrader]: Could not validate the gunsmith preset mapping: {ex.Message}");
                    }
                }

                ClearAssort(traderData);
                ResetAssortTracking();

                var entryCount = PopulatePresets(traderData, "db/entryPresets.json");
                var buildCount = RefreshCore(traderId);
                var equipmentCount = PopulatePresets(traderData, "db/equipmentPresets.json");
                var consumableCount = PopulatePresets(traderData, "db/consumablePresets.json");
                var weaponCount = _builtInWeaponPresetsEnabled
                    ? PopulateWeaponPresets(traderData, "db/weaponPresets.json")
                    : 0;

                var rotationNote =
                    $"Entry presets on the builds round. Rotation: builds (player builds, equipment, consumables; built-in weapon presets {(_builtInWeaponPresetsEnabled ? "enabled" : "disabled")}); "
                    + $"key packs {(_keyPacksEnabled ? "enabled" : "disabled")}; "
                    + $"gunsmith round {(_gunsmithPresetsEnabled ? "enabled" : "disabled")} (db/config.jsonc).";

                logger.Success(
                    $"[PresetTrader]: Loaded {entryCount} entry preset(s), {buildCount} weapon build(s), {equipmentCount} equipment preset(s), {consumableCount} consumable preset(s) and {weaponCount} weapon preset(s) to trader {traderId}. {rotationNote}");
            }
            catch (Exception ex)
            {
                RestoreAssort(traderData, snapshot);
                logger.Error($"[PresetTrader]: Initial preset load failed, restored the previous assorts: {ex}");
            }
        }

        StartWatchingPresets();
    }

    private void RotateLocked(MongoId traderId, MongoId sessionId)
    {
        if (!tradersTable.TryGetValue(traderId, out var traderData))
        {
            logger.Error($"[PresetTrader]: Trader {traderId} not found, cannot rotate assorts");
            return;
        }

        var questSet = GetActiveQuestPresetSet(sessionId);
        var nextState = NextRotationState(_rotationState, questSet);
        var snapshot = TakeSnapshot(traderData);

        try
        {
            _rotationState = nextState;
            ClearAssort(traderData);
            ResetAssortTracking();

            PopulateRound(traderId, traderData, questSet);
        }
        catch (Exception ex)
        {
            RestoreAssort(traderData, snapshot);
            logger.Error($"[PresetTrader]: Failed to rotate to round {nextState}, kept the previous assorts: {ex}");
        }
    }

    // Walks forward to the next enabled round so disabled rounds are skipped instead of sold empty.
    private int NextRotationState(int current, HashSet<string>? questSet)
    {
        for (var i = 0; i < RotationStateCount; i++)
        {
            current = (current + 1) % RotationStateCount;
            if (IsRoundEnabled(current, questSet))
            {
                return current;
            }
        }

        return RotationBuilds;
    }

    private bool IsRoundEnabled(int round, HashSet<string>? questSet)
    {
        return round switch
        {
            RotationBuilds => true,
            RotationKeyPacks => _keyPacksEnabled,
            RotationGunsmith => _gunsmithPresetsEnabled && questSet is not null,
            _ => false,
        };
    }

    // A reload can land on the gunsmith round after the last quest was finished,
    // where rotating would already have dropped out of that state.
    private void PopulateRound(MongoId traderId, Trader traderData, HashSet<string>? questSet)
    {
        if (questSet is null && _rotationState == RotationGunsmith)
        {
            _rotationState = RotationBuilds;
        }

        switch (_rotationState)
        {
            case RotationBuilds:
                PopulatePresets(traderData, "db/entryPresets.json");
                RefreshCore(traderId);
                PopulatePresets(traderData, "db/equipmentPresets.json");
                PopulatePresets(traderData, "db/consumablePresets.json");
                if (_builtInWeaponPresetsEnabled)
                {
                    PopulateWeaponPresets(traderData, "db/weaponPresets.json");
                }

                break;
            case RotationKeyPacks:
                PopulateKeyPacks(traderData, "db/keyPresets.json");
                break;
            case RotationGunsmith:
                PopulateWeaponPresets(traderData, "db/gunsmithPresets.json", questSet);
                break;
        }
    }

    // Caller must hold _assortGate.
    private static void ClearAssort(Trader traderData)
    {
        traderData.Assort.Items.Clear();
        traderData.Assort.BarterScheme.Clear();
        traderData.Assort.LoyalLevelItems.Clear();
    }

    // Caller must hold _assortGate.
    private void ResetAssortTracking()
    {
        _attachedKeyIds.Clear();
        _buildRootIds.Clear();
        _buildSignatures.Clear();
        _keyPackByRootId.Clear();
    }
}
