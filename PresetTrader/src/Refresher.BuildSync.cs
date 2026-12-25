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
    // Caller must hold _assortGate.
    private int RefreshCore(MongoId traderId)
    {
        if (!tradersTable.TryGetValue(traderId, out var traderData))
        {
            logger.Error($"[PresetTrader]: Trader {traderId} not found, cannot refresh weapon builds");
            return 0;
        }

        var syncedCount = 0;
        var currentBuildKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (profileId, profile) in profileHelper.GetProfiles())
        {
            var weaponBuilds = profile?.UserBuildData?.WeaponBuilds;
            if (weaponBuilds is null || weaponBuilds.Count == 0)
            {
                continue;
            }

            foreach (var build in weaponBuilds)
            {
                if (build?.Items is null || build.Items.Count == 0)
                {
                    continue;
                }

                var key = $"{profileId}:{build.Id}";
                if (!currentBuildKeys.Add(key))
                {
                    logger.Warning(
                        $"[PresetTrader]: Skipping duplicate build id '{build.Id}' in profile {profileId}");
                    continue;
                }

                try
                {
                    var signature = ComputeBuildSignature(build.Items);

                    if (_buildRootIds.TryGetValue(key, out var existingRootId)
                        && _buildSignatures.TryGetValue(key, out var existingSignature)
                        && existingSignature == signature
                        && traderData.Assort.Items.Any(item => item.Id == existingRootId))
                    {
                        continue;
                    }

                    var itemList = ClonePresetTree(build.Items, out var newRootId, out var invalidReason, validateSlots: false);
                    if (itemList is null)
                    {
                        logger.Warning(
                            $"[PresetTrader]: Skipping build '{build.Name}' ({build.Id}) - {invalidReason}");
                        continue;
                    }

                    var rootItem = itemList.First(item => item.Id == newRootId);
                    foreach (var part in itemList)
                    {
                        NormalizeItemForSale(part);
                    }

                    var price = ComputePrice(itemList, newRootId);
                    if (price <= 0)
                    {
                        logger.Warning(
                            $"[PresetTrader]: Skipping build '{build.Name}' ({build.Id}) - total price is 0");
                        continue;
                    }

                    ApplyShelfRootStock(rootItem);

                    if (_buildRootIds.TryGetValue(key, out var staleRootId))
                    {
                        RemoveBuildAssort(traderData, staleRootId);
                    }

                    traderData.Assort.Items.AddRange(itemList);

                    traderData.Assort.BarterScheme[newRootId] =
                    [
                        [
                            new BarterScheme
                            {
                                Count = price,
                                Template = Money.ROUBLES
                            }
                        ]
                    ];

                    traderData.Assort.LoyalLevelItems[newRootId] = 1;

                    _buildRootIds[key] = newRootId;
                    _buildSignatures[key] = signature;

                    syncedCount++;
                }
                catch (Exception ex)
                {
                    logger.Error(
                        $"[PresetTrader]: Failed to process build '{build.Name}' ({build.Id}): {ex}");
                }
            }
        }

        foreach (var kvp in _buildRootIds.ToList())
        {
            if (!currentBuildKeys.Contains(kvp.Key))
            {
                RemoveBuildAssort(traderData, kvp.Value);
                _buildRootIds.Remove(kvp.Key);
                _buildSignatures.Remove(kvp.Key);
            }
        }

        return syncedCount;
    }

    private void RemoveBuildAssort(Trader traderData, MongoId rootId)
    {
        var toRemove = new HashSet<MongoId> { rootId };
        var queue = new Queue<MongoId>();
        queue.Enqueue(rootId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var item in traderData.Assort.Items)
            {
                if (item.ParentId is not null && item.ParentId.Equals(current) && toRemove.Add(item.Id))
                {
                    queue.Enqueue(item.Id);
                }
            }
        }

        traderData.Assort.Items.RemoveAll(item => toRemove.Contains(item.Id));
        traderData.Assort.BarterScheme.Remove(rootId);
        traderData.Assort.LoyalLevelItems.Remove(rootId);
    }

    private string ComputeBuildSignature(List<Item> items)
    {
        var byId = new Dictionary<string, Item>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (item is not null)
            {
                byId[item.Id.ToString()] = item;
            }
        }

        var root = FindRootItem(items, byId);
        if (root is null)
        {
            return string.Join(
                ";",
                items.Where(item => item is not null)
                    .Select(ItemSignature)
                    .OrderBy(x => x, StringComparer.Ordinal));
        }

        var childrenByParent = new Dictionary<string, List<Item>>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (item is null || ReferenceEquals(item, root) || string.IsNullOrEmpty(item.ParentId))
            {
                continue;
            }

            if (!byId.ContainsKey(item.ParentId))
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

        var visited = new HashSet<string>(StringComparer.Ordinal) { root.Id.ToString() };
        var signature = BuildNodeSignature(root, childrenByParent, visited);

        if (visited.Count < byId.Count)
        {
            var extras = items
                .Where(item => item is not null && !visited.Contains(item.Id.ToString()))
                .Select(ItemSignature)
                .OrderBy(x => x, StringComparer.Ordinal);
            signature += "|" + string.Join(";", extras);
        }

        return signature;
    }

    private string BuildNodeSignature(
        Item item,
        Dictionary<string, List<Item>> childrenByParent,
        HashSet<string> visited)
    {
        var childSignatures = new List<string>();
        if (childrenByParent.TryGetValue(item.Id.ToString(), out var children))
        {
            foreach (var child in children)
            {
                if (!visited.Add(child.Id.ToString()))
                {
                    continue;
                }

                childSignatures.Add(BuildNodeSignature(child, childrenByParent, visited));
            }
        }

        childSignatures.Sort(StringComparer.Ordinal);

        return $"{ItemSignature(item)}[{string.Join(",", childSignatures)}]";
    }

    private string ItemSignature(Item item)
    {
        var upd = jsonUtil.Serialize(item.Upd ?? new Upd());
        var location = jsonUtil.Serialize(item.Location);

        return $"{item.Template}|{item.SlotId}|{upd}|{location}";
    }

    private void NormalizeDurability(Item item)
    {
        if (item.Upd?.Repairable is null)
        {
            return;
        }

        var maxDurability = itemHelper.GetItem(item.Template).Value?.Properties?.MaxDurability;
        if (maxDurability is null or <= 0)
        {
            return;
        }

        item.Upd.Repairable.MaxDurability = maxDurability;
        item.Upd.Repairable.Durability = maxDurability;
    }
}
