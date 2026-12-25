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
using SPTarkov.Server.Core.Helpers.Traders;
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
[Injectable(InjectionType.Singleton, TypePriority = OnUpdateOrder.InsuranceCallbacks)]
public partial class Refresher(
    ISptLogger<Refresher> logger,
    ProfileHelper profileHelper,
    TemplateTable templateTable,
    TradersTable tradersTable,
    ItemHelper itemHelper,
    ICloner cloner,
    ModHelper modHelper,
    JsonUtil jsonUtil,
    TraderAssortHelper traderAssortHelper)
    : IOnUpdate
{
    private const string TraderRootParentId = "hideout";
    private const int RefreshIntervalSeconds = 30;
    private const int RotationDecisionDelayMs = 250;
    private const int CompanionWindowMs = 500;
    private const int PostPurchaseSuppressMs = 1500;
    private const int MinRotationIntervalMs = 500;

    private const int RotationBuilds = 0;
    private const int RotationKeyPacks = 1;
    private const int RotationGunsmith = 2;
    private const int RotationStateCount = 3;
    private const double UnlimitedStockCount = 1_000_000_000;

    private readonly object _assortGate = new();

    private MongoId? _traderId;
    private int _rotationState;
    private long _lastOtherTraderAssortFetchUnixMs;
    private long _lastPurchaseUnixMs;
    private long _lastRotationUnixMs;
    private readonly Dictionary<string, MongoId> _buildRootIds = new();
    private readonly Dictionary<string, string> _buildSignatures = new();
    private int _ownPurchaseDepth;

    private readonly Dictionary<MongoId, List<Item>> _keyPackByRootId = new();

    // Key pack contents attached to the live assort for one BuyItem call.
    private readonly Dictionary<MongoId, List<MongoId>> _attachedKeyIds = new();

    // Bound from db/config.jsonc (BuiltInWeaponPresets.Enabled); when false, weaponPresets.json is not sold on the builds round.
    private bool _builtInWeaponPresetsEnabled = false;

    // Bound from db/config.jsonc; a disabled round is skipped by the rotation entirely.
    private bool _gunsmithPresetsEnabled = true;
    private bool _keyPacksEnabled = false;

    public void SetTraderId(MongoId traderId)
    {
        _traderId = traderId;
    }

    public void ConfigureBuiltInWeaponPresets(bool enabled)
    {
        _builtInWeaponPresetsEnabled = enabled;
    }

    public void ConfigureRounds(bool gunsmithEnabled, bool keyPacksEnabled)
    {
        _gunsmithPresetsEnabled = gunsmithEnabled;
        _keyPacksEnabled = keyPacksEnabled;
    }

    public string GetTraderIdString()
    {
        return _traderId?.ToString() ?? string.Empty;
    }

    internal void EnterGate()
    {
        Monitor.Enter(_assortGate);
    }

    internal void ExitGate()
    {
        Monitor.Exit(_assortGate);
    }

    public bool IsOwnTrader(MongoId traderId)
    {
        return _traderId is not null && traderId == _traderId.Value;
    }

    internal bool IsKeyPackRoot(MongoId rootId)
    {
        return _keyPackByRootId.ContainsKey(rootId);
    }

    internal bool HasEffectiveShelfOffer(MongoId sessionId, MongoId itemId)
    {
        if (_traderId is null)
        {
            return false;
        }

        var assort = traderAssortHelper.GetAssort(sessionId, _traderId.Value);
        if (assort is null)
        {
            return false;
        }

        foreach (var item in assort.Items)
        {
            if (item.Id == itemId
                && item.ParentId == TraderRootParentId
                && item.SlotId == TraderRootParentId)
            {
                return true;
            }
        }

        return false;
    }

    internal void BeginOwnPurchase()
    {
        _ownPurchaseDepth++;
    }

    internal void FinishOwnPurchase()
    {
        try
        {
            try
            {
                RestoreUnlimitedStock();
            }
            finally
            {
                NotifyTrade();
            }
        }
        finally
        {
            if (_ownPurchaseDepth > 0)
            {
                _ownPurchaseDepth--;
            }

            if (_ownPurchaseDepth == 0)
            {
                DetachInjectedKeyPacksLocked();
            }
        }
    }

    internal void LogPurchaseError(Exception exception)
    {
        logger.Error($"[PresetTrader]: Purchase handling failed: {exception}");
    }

    internal void LogAssortReadError(Exception exception)
    {
        logger.Error($"[PresetTrader]: Could not restore assortment children: {exception}");
    }

    internal void RestoreUnlimitedStock()
    {
        if (_traderId is null || !tradersTable.TryGetValue(_traderId.Value, out var traderData))
        {
            return;
        }

        foreach (var item in traderData.Assort.Items)
        {
            if (item.Upd is { UnlimitedCount: true }
                && item.ParentId == TraderRootParentId
                && item.SlotId == TraderRootParentId)
            {
                item.Upd.StackObjectsCount = UnlimitedStockCount;
            }
        }
    }

    internal void RestoreMissingOwnChildren(TraderAssort assort, MongoId sessionId)
    {
        if (_traderId is null
            || !tradersTable.TryGetValue(_traderId.Value, out var traderData)
            || assort?.Items is null)
        {
            return;
        }

        var liveItems = traderData.Assort.Items;
        var liveRootIds = new HashSet<MongoId>();
        foreach (var item in liveItems)
        {
            if (item.ParentId == TraderRootParentId && item.SlotId == TraderRootParentId)
            {
                liveRootIds.Add(item.Id);
            }
        }

        var resultIds = new HashSet<MongoId>();
        var survivingRoots = new List<Item>();
        foreach (var item in assort.Items)
        {
            resultIds.Add(item.Id);
            if (liveRootIds.Contains(item.Id))
            {
                survivingRoots.Add(item);
            }
        }

        if (survivingRoots.Count == 0)
        {
            return;
        }

        var childrenByParent = new Dictionary<string, List<Item>>(StringComparer.Ordinal);
        foreach (var item in liveItems)
        {
            if (item.ParentId is null)
            {
                continue;
            }

            if (!childrenByParent.TryGetValue(item.ParentId, out var siblings))
            {
                siblings = [];
                childrenByParent[item.ParentId] = siblings;
            }

            siblings.Add(item);
        }

        var blacklist = profileHelper.GetFullProfile(sessionId)?.SptData?.BlacklistedItemTemplates;
        foreach (var root in survivingRoots)
        {
            var pending = new Stack<Item>();
            pending.Push(root);

            while (pending.Count > 0)
            {
                var current = pending.Pop();
                if (!childrenByParent.TryGetValue(current.Id.ToString(), out var children))
                {
                    continue;
                }

                foreach (var child in children)
                {
                    if (blacklist is not null && blacklist.Contains(child.Template))
                    {
                        continue;
                    }

                    var alreadyPresent = resultIds.Contains(child.Id);
                    if (!alreadyPresent)
                    {
                        var clone = cloner.Clone(child);
                        if (clone is null)
                        {
                            continue;
                        }

                        assort.Items.Add(clone);
                        resultIds.Add(child.Id);
                    }

                    pending.Push(child);
                }
            }
        }
    }

    private static long CurrentUnixMs()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    public Task<bool> OnUpdateAsync(long secondsSinceLastRun, CancellationToken cancellationToken)
    {
        if (_traderId is null)
        {
            return Task.FromResult(true);
        }

        if (_rotationState != RotationBuilds)
        {
            return Task.FromResult(false);
        }

        if (secondsSinceLastRun < RefreshIntervalSeconds)
        {
            return Task.FromResult(false);
        }

        Refresh();

        return Task.FromResult(true);
    }

    public int Refresh()
    {
        lock (_assortGate)
        {
            if (_traderId is null || _rotationState != RotationBuilds)
            {
                return 0;
            }

            return RefreshCore(_traderId.Value);
        }
    }

}
