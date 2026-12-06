using System;
using System.Collections.Generic;
using System.Linq;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Items;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Cloners;

namespace LootFlow;

// Fills a bag or case that spawned as loot. Doing it here means SPT's own generation pipeline stays
// intact: the contents are appended once the item itself has been built.
[Injectable(InjectionType.Singleton)]
public sealed class ContainerLoot(
    TemplateTable templateTable,
    ItemHelper itemHelper,
    ItemFilterService itemFilterService,
    PresetHelper presetHelper,
    LocationConfig locationConfig,
    RandomUtil randomUtil,
    ICloner cloner,
    ISptLogger<ContainerLoot> logger
)
{
    private readonly Dictionary<string, List<WeightedTpl>> _candidates = [];
    private readonly Dictionary<MongoId, List<MongoId>> _descendants = [];
    private Dictionary<MongoId, List<MongoId>>? _childrenByParent;

    internal bool IsFillable(MongoId tpl)
    {
        // Dogtag cases hold only dogtags, filling them is wasted work.
        if (tpl == "5c093e3486f77430cb02e593")
        {
            return false;
        }

        return itemHelper.IsOfBaseclass(tpl, BaseClasses.BACKPACK) || itemHelper.IsOfBaseclass(tpl, BaseClasses.SIMPLE_CONTAINER);
    }

    internal List<Item> Fill(MongoId containerTpl, string parentId, int depth)
    {
        if (depth > LootNumbers.MaxContainerDepth || containerTpl.IsEmpty)
        {
            return [];
        }

        var template = itemHelper.GetItem(containerTpl).Value;
        var grid = template?.Properties?.Grids?.FirstOrDefault();
        if (template is null || grid?.Properties is null)
        {
            return [];
        }

        var cells = (grid.Properties.CellsH ?? 0) * (grid.Properties.CellsV ?? 0);
        if (cells <= 0)
        {
            return [];
        }

        var available = Candidates(containerTpl, grid).ToList();
        if (available.Count == 0)
        {
            return [];
        }

        var budget = randomUtil.GetInt(1, cells);
        var (maxKeys, maxKeycards) = LootNumbers.LimitFor(containerTpl);
        var pickedKeys = 0;
        var pickedKeycards = 0;

        var result = new List<Item>();
        var filledCells = 0;
        var attempts = 0;

        while (filledCells <= budget && attempts++ < LootNumbers.MaxFillAttempts && available.Count > 0)
        {
            var drawnTpl = Draw(available);
            if (drawnTpl.IsEmpty)
            {
                break;
            }

            if (maxKeys is { } keyLimit && itemHelper.IsOfBaseclass(drawnTpl, BaseClasses.KEY_MECHANICAL))
            {
                if (pickedKeys >= keyLimit)
                {
                    available.RemoveAll(entry => itemHelper.IsOfBaseclass(entry.Tpl, BaseClasses.KEY_MECHANICAL));
                    continue;
                }

                pickedKeys++;
            }

            if (maxKeycards is { } keycardLimit && itemHelper.IsOfBaseclass(drawnTpl, BaseClasses.KEYCARD))
            {
                if (pickedKeycards >= keycardLimit)
                {
                    available.RemoveAll(entry => itemHelper.IsOfBaseclass(entry.Tpl, BaseClasses.KEYCARD));
                    continue;
                }

                pickedKeycards++;
            }

            var item = BuildItem(drawnTpl, parentId, depth);
            if (item.Count == 0)
            {
                available.RemoveAll(entry => entry.Tpl == drawnTpl);
                continue;
            }

            var size = itemHelper.GetItemSize(item, item[0].Id);
            var width = size?.Width ?? 1;
            var height = size?.Height ?? 1;

            filledCells += width * height;
            if (filledCells > budget)
            {
                break;
            }

            item[0].SlotId = "main";
            result.AddRange(item);
        }

        return result;
    }

    private List<WeightedTpl> Candidates(MongoId containerTpl, Grid grid)
    {
        if (_candidates.TryGetValue(containerTpl, out var cached))
        {
            return cached;
        }

        var filter = grid.Properties?.Filters?.FirstOrDefault();
        var whitelist = filter?.Filter ?? [BaseClasses.ITEM];
        var blacklist = filter?.ExcludedFilter ?? [];

        var denied = new HashSet<MongoId>(blacklist.SelectMany(Expand))
            .Concat(blacklist)
            .Concat(LootNumbers.WithheldKeys.Select(key => (MongoId)key))
            .ToHashSet();

        var candidates = new List<WeightedTpl>();
        var seen = new HashSet<MongoId>();

        foreach (var entry in whitelist.SelectMany(Expand))
        {
            if (!seen.Add(entry) || denied.Contains(entry))
            {
                continue;
            }

            var template = itemHelper.GetItem(entry).Value;
            if (template is null || !itemHelper.IsValidItem(template))
            {
                continue;
            }

            if (string.IsNullOrEmpty(template.Properties?.Prefab?.Path))
            {
                continue;
            }

            if (itemHelper.IsOfBaseclass(entry, BaseClasses.BUILT_IN_INSERTS))
            {
                continue;
            }

            if (itemFilterService.IsItemBlacklisted(entry) || itemFilterService.IsLootableItemBlacklisted(entry) || itemFilterService.IsItemRewardBlacklisted(entry))
            {
                continue;
            }

            candidates.Add(new WeightedTpl(entry, entry == LootNumbers.GraphicsCardTpl ? LootNumbers.GraphicsCardBoost : 1));
        }

        if (candidates.Count == 0)
        {
            logger.Warning($"[LootFlow] no loot left in the pool of {containerTpl}, leaving it empty");
        }

        _candidates[containerTpl] = candidates;

        return candidates;
    }

    private List<MongoId> Expand(MongoId tpl)
    {
        if (_descendants.TryGetValue(tpl, out var cached))
        {
            return cached;
        }

        if (_childrenByParent is null)
        {
            var byParent = new Dictionary<MongoId, List<MongoId>>();
            foreach (var (id, item) in templateTable.Items)
            {
                if (item.Parent.IsEmpty)
                {
                    continue;
                }

                if (!byParent.TryGetValue(item.Parent, out var list))
                {
                    byParent[item.Parent] = list = [];
                }

                list.Add(id);
            }

            _childrenByParent = byParent;
        }

        var children = _childrenByParent;

        var leaves = new List<MongoId>();
        var stack = new Stack<MongoId>();
        stack.Push(tpl);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (!children.TryGetValue(current, out var next) || next.Count == 0)
            {
                leaves.Add(current);
                continue;
            }

            foreach (var child in next)
            {
                stack.Push(child);
            }
        }

        _descendants[tpl] = leaves;

        return leaves;
    }

    private List<Item> BuildItem(MongoId tpl, string parentId, int depth)
    {
        var template = itemHelper.GetItem(tpl).Value;
        if (template?.Properties is null)
        {
            return [];
        }

        var root = new Item
        {
            Id = new MongoId(),
            Template = tpl,
            ParentId = parentId,
        };

        if (IsFillable(tpl))
        {
            var contents = Fill(tpl, root.Id.ToString(), depth + 1);

            return contents.Count == 0 ? [root] : [root, .. contents];
        }

        if (itemHelper.IsOfBaseclasses(tpl, [BaseClasses.MONEY, BaseClasses.AMMO]))
        {
            var count = template.Properties.StackMaxSize == 1
                ? 1
                : randomUtil.GetInt(template.Properties.StackMinRandom ?? 1, template.Properties.StackMaxRandom ?? 1);

            root.Upd = new Upd { StackObjectsCount = count };

            return [root];
        }

        if (itemHelper.IsOfBaseclass(tpl, BaseClasses.AMMO_BOX))
        {
            List<Item> box = [root];
            itemHelper.AddCartridgesToAmmoBox(box, template);

            return box;
        }

        if (itemHelper.IsOfBaseclass(tpl, BaseClasses.MAGAZINE))
        {
            return [root];
        }

        var preset = cloner.Clone(presetHelper.GetDefaultPreset(tpl));
        if (preset?.Items is { Count: > 0 })
        {
            var built = itemHelper.ReparentItemAndChildren(root, preset.Items);

            return built.Count == 0 ? [root] : built;
        }

        if (itemHelper.ArmorItemCanHoldMods(tpl) && template.Properties.Slots?.Any() == true)
        {
            return itemHelper.AddChildSlotItems([root], template, locationConfig.EquipmentLootSettings.ModSpawnChancePercent);
        }

        return [root];
    }

    private MongoId Draw(List<WeightedTpl> pool)
    {
        var total = pool.Sum(entry => entry.Weight);
        if (total <= 0)
        {
            return default;
        }

        var target = randomUtil.GetDouble(0, total);

        foreach (var entry in pool)
        {
            target -= entry.Weight;
            if (target <= 0)
            {
                return entry.Tpl;
            }
        }

        return pool[^1].Tpl;
    }

    private readonly record struct WeightedTpl(MongoId Tpl, double Weight);
}
