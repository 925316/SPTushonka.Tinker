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
    private T? ReadPresetFile<T>(string pathToMod, string relativePath)
    {
        if (!File.Exists(Path.Combine(pathToMod, relativePath)))
        {
            logger.Warning($"[PresetTrader]: {relativePath} not found, skipping");
            return default;
        }

        try
        {
            return modHelper.GetJsonDataFromFile<T>(pathToMod, relativePath);
        }
        catch (JsonException ex)
        {
            logger.Error($"[PresetTrader]: {relativePath} is not valid JSON, skipping ({ex.Message})");
            return default;
        }
        catch (Exception ex)
        {
            logger.Error($"[PresetTrader]: {relativePath} could not be read, skipping ({ex.Message})");
            return default;
        }
    }

    private int PopulatePresets(Trader traderData, string relativePath)
    {
        var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var sets = ReadPresetFile<List<PresetSet>>(pathToMod, relativePath);

        if (sets is null)
        {
            return 0;
        }

        var added = 0;
        var soldRootTpls = traderData.Assort.Items
            .Where(item => item.ParentId == TraderRootParentId && item.SlotId == TraderRootParentId)
            .Select(item => item.Template)
            .ToHashSet();

        foreach (var set in sets)
        {
            try
            {
                if (set is null)
                {
                    continue;
                }

                var rootTpl = set.RootTpl;
                if (string.IsNullOrWhiteSpace(rootTpl))
                {
                    continue;
                }

                if (!itemHelper.GetItem(rootTpl).Key)
                {
                    logger.Warning(
                        $"[PresetTrader]: Skipping preset '{rootTpl}' - tpl not found in item DB");
                    continue;
                }

                string? invalidAttachmentReason = null;
                if (set.Attachments is { Count: > 0 })
                {
                    foreach (var att in set.Attachments)
                    {
                        if (att is null ||
                            string.IsNullOrWhiteSpace(att.Tpl) ||
                            string.IsNullOrWhiteSpace(att.Slot))
                        {
                            invalidAttachmentReason = "malformed attachment entry";
                            break;
                        }

                        if (!itemHelper.GetItem(att.Tpl).Key)
                        {
                            invalidAttachmentReason = $"attachment tpl '{att.Tpl}' not found in item DB";
                            break;
                        }

                        if (!IsSlotDeclaredOnTemplate(rootTpl, att.Slot))
                        {
                            invalidAttachmentReason = $"slot '{att.Slot}' is not declared on root template '{rootTpl}'";
                            break;
                        }
                    }
                }

                if (invalidAttachmentReason is not null)
                {
                    logger.Warning(
                        $"[PresetTrader]: Skipping preset '{rootTpl}' - {invalidAttachmentReason}");
                    continue;
                }

                if (soldRootTpls.Contains(rootTpl))
                {
                    logger.Warning(
                        $"[PresetTrader]: Skipping preset '{rootTpl}' - already sold by another preset or weapon build");
                    continue;
                }

                var rootId = new MongoId();
                var items = new List<Item>
                {
                    new()
                    {
                        Id = rootId,
                        Template = rootTpl,
                        ParentId = TraderRootParentId,
                        SlotId = TraderRootParentId,
                        Upd = new Upd()
                    }
                };

                if (set.Attachments is { Count: > 0 })
                {
                    foreach (var att in set.Attachments)
                    {
                        items.Add(new Item
                        {
                            Id = new MongoId(),
                            Template = att.Tpl!,
                            ParentId = rootId,
                            SlotId = att.Slot,
                            Upd = new Upd()
                        });
                    }
                }

                foreach (var item in items)
                {
                    NormalizeItemForSale(item);
                }

                var price = ComputePrice(items, rootId, set.PriceOverride);
                if (price <= 0)
                {
                    logger.Warning(
                        $"[PresetTrader]: Skipping preset '{rootTpl}' - total price is 0");
                    continue;
                }

                ApplyShelfRootStock(items[0]);
                soldRootTpls.Add(rootTpl);
                traderData.Assort.Items.AddRange(items);

                traderData.Assort.BarterScheme[rootId] =
                [
                    [
                        new BarterScheme
                        {
                            Count = price,
                            Template = Money.ROUBLES
                        }
                    ]
                ];

                traderData.Assort.LoyalLevelItems[rootId] = 1;

                added++;
            }
            catch (Exception ex)
            {
                logger.Error(
                    $"[PresetTrader]: Failed to process preset '{set?.RootTpl}': {ex}");
            }
        }

        return added;
    }

    private int PopulateWeaponPresets(Trader traderData, string relativePath, HashSet<string>? onlyNames = null)
    {
        var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var presets = ReadPresetFile<Dictionary<string, List<Item>>>(pathToMod, relativePath);

        if (presets is null)
        {
            return 0;
        }

        var added = 0;

        foreach (var (name, presetItems) in presets)
        {
            try
            {
                if (onlyNames is not null && !onlyNames.Contains(name))
                {
                    continue;
                }

                if (presetItems is not { Count: > 0 })
                {
                    continue;
                }

                var items = ClonePresetTree(presetItems, out var rootId, out var invalidReason, validateSlots: true);
                if (items is null)
                {
                    logger.Warning(
                        $"[PresetTrader]: Skipping weapon preset '{name}' - {invalidReason}");
                    continue;
                }

                var root = items.First(item => item.Id == rootId);
                foreach (var part in items)
                {
                    NormalizeItemForSale(part);
                }

                var price = ComputePrice(items, rootId);
                if (price <= 0)
                {
                    logger.Warning(
                        $"[PresetTrader]: Skipping weapon preset '{name}' - total price is 0");
                    continue;
                }

                ApplyShelfRootStock(root);
                traderData.Assort.Items.AddRange(items);

                traderData.Assort.BarterScheme[rootId] =
                [
                    [
                        new BarterScheme
                        {
                            Count = price,
                            Template = Money.ROUBLES
                        }
                    ]
                ];

                traderData.Assort.LoyalLevelItems[rootId] = 1;

                added++;
            }
            catch (Exception ex)
            {
                logger.Error(
                    $"[PresetTrader]: Failed to process weapon preset '{name}': {ex}");
            }
        }

        return added;
    }

    private static Item? FindRootItem(IReadOnlyList<Item> items, Dictionary<string, Item> byId)
    {
        Item? root = null;
        foreach (var item in items)
        {
            if (item is null)
            {
                continue;
            }

            var hasInternalParent = !string.IsNullOrEmpty(item.ParentId) && byId.ContainsKey(item.ParentId);
            if (hasInternalParent)
            {
                continue;
            }

            if (root is not null)
            {
                return null;
            }

            root = item;
        }

        return root;
    }

    private List<Item>? ClonePresetTree(
        IReadOnlyList<Item> presetItems,
        out MongoId rootId,
        out string? invalidReason,
        bool validateSlots)
    {
        rootId = default;
        invalidReason = null;

        if (presetItems.Count == 0)
        {
            invalidReason = "preset contains no items";
            return null;
        }

        var byId = new Dictionary<string, Item>(StringComparer.Ordinal);
        foreach (var item in presetItems)
        {
            if (item is null)
            {
                invalidReason = "preset contains a null item";
                return null;
            }

            if (!byId.TryAdd(item.Id.ToString(), item))
            {
                invalidReason = $"duplicate item id '{item.Id}'";
                return null;
            }
        }

        var root = FindRootItem(presetItems, byId);
        if (root is null)
        {
            invalidReason = "root item not found";
            return null;
        }

        var childrenByParent = new Dictionary<string, List<Item>>(StringComparer.Ordinal);
        foreach (var item in presetItems)
        {
            if (ReferenceEquals(item, root))
            {
                continue;
            }

            if (string.IsNullOrEmpty(item.ParentId) || !byId.ContainsKey(item.ParentId))
            {
                invalidReason = $"parent '{item.ParentId}' not found in preset tree";
                return null;
            }

            if (!childrenByParent.TryGetValue(item.ParentId, out var siblings))
            {
                siblings = [];
                childrenByParent[item.ParentId] = siblings;
            }

            siblings.Add(item);
        }

        var visited = new HashSet<string>(StringComparer.Ordinal) { root.Id.ToString() };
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
                if (visited.Add(child.Id.ToString()))
                {
                    pending.Push(child);
                }
            }
        }

        if (visited.Count != presetItems.Count)
        {
            invalidReason = "preset tree is disconnected";
            return null;
        }

        if (!itemHelper.GetItem(root.Template).Key)
        {
            invalidReason = $"root tpl '{root.Template}' not found in item DB";
            return null;
        }

        foreach (var child in presetItems)
        {
            if (ReferenceEquals(child, root))
            {
                continue;
            }

            if (!itemHelper.GetItem(child.Template).Key)
            {
                invalidReason = $"attachment tpl '{child.Template}' not found in item DB";
                return null;
            }

            if (!validateSlots)
            {
                continue;
            }

            var parent = byId[child.ParentId!];
            if (!IsSlotDeclaredOnTemplate(parent.Template, child.SlotId))
            {
                invalidReason = $"slot '{child.SlotId}' is not declared on parent template '{parent.Template}'";
                return null;
            }
        }

        var idMap = new Dictionary<string, MongoId>(StringComparer.Ordinal);
        foreach (var item in presetItems)
        {
            idMap[item.Id.ToString()] = new MongoId();
        }

        var rootKey = root.Id.ToString();
        rootId = idMap[rootKey];

        var clones = new List<Item>(presetItems.Count);
        foreach (var item in presetItems)
        {
            var isRoot = ReferenceEquals(item, root);
            clones.Add(new Item
            {
                Id = idMap[item.Id.ToString()],
                Template = item.Template,
                ParentId = isRoot ? TraderRootParentId : idMap[item.ParentId!].ToString(),
                SlotId = isRoot ? TraderRootParentId : item.SlotId,
                Location = item.Location,
                Desc = item.Desc,
                Upd = item.Upd is null ? new Upd() : cloner.Clone(item.Upd) ?? new Upd()
            });
        }

        return clones;
    }

    private bool IsSlotDeclaredOnTemplate(MongoId templateId, string? slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId))
        {
            return false;
        }

        var props = itemHelper.GetItem(templateId).Value?.Properties;
        return props?.Slots?.Any(slot =>
                   string.Equals(slot.Name, slotId, StringComparison.OrdinalIgnoreCase)) == true
               || props?.Cartridges?.Any(slot =>
                   string.Equals(slot.Name, slotId, StringComparison.OrdinalIgnoreCase)) == true
               || props?.Grids?.Any(grid =>
                   string.Equals(grid.Name, slotId, StringComparison.OrdinalIgnoreCase)) == true;
    }

    private int ComputePrice(IEnumerable<Item> items, MongoId rootId, int? priceOverride = null)
    {
        if (priceOverride.HasValue)
        {
            return priceOverride.Value;
        }

        double total = 0;
        foreach (var item in items)
        {
            if (item is null)
            {
                continue;
            }

            double quantity = 1;
            if (item.Id != rootId)
            {
                var stackCount = item.Upd?.StackObjectsCount ?? 1;
                if (double.IsFinite(stackCount) && stackCount >= 1)
                {
                    quantity = stackCount;
                }
            }

            var unitPrice = itemHelper.GetItemMaxPrice(item.Template);
            if (!double.IsFinite(unitPrice) || unitPrice <= 0)
            {
                continue;
            }

            total += unitPrice * quantity;
            if (!double.IsFinite(total) || total >= int.MaxValue)
            {
                return int.MaxValue;
            }
        }

        if (total <= 0)
        {
            return 0;
        }

        return Math.Clamp((int)Math.Round(total, MidpointRounding.AwayFromZero), 1, int.MaxValue);
    }

    private void NormalizeItemForSale(Item item)
    {
        item.Upd ??= new Upd();
        item.Upd.SpawnedInSession = itemHelper.IsOfBaseclass(item.Template, BaseClasses.AMMO) ? null : true;

        var props = itemHelper.GetItem(item.Template).Value?.Properties;
        if (props is null)
        {
            return;
        }

        if (item.Upd.Repairable is null && props.MaxDurability is > 0)
        {
            item.Upd.Repairable = new UpdRepairable
            {
                Durability = props.MaxDurability,
                MaxDurability = props.MaxDurability
            };
        }

        NormalizeDurability(item);

        if (item.Upd.MedKit is null && props.MaxHpResource > 0)
        {
            item.Upd.MedKit = new UpdMedKit { HpResource = props.MaxHpResource };
        }

        if (item.Upd.Key is null && props.MaximumNumberOfUsage is not null)
        {
            item.Upd.Key = new UpdKey { NumberOfUsages = 0 };
        }

        if (item.Upd.FoodDrink is null && props.MaxResource > 1 && props.FoodUseTime is not null)
        {
            item.Upd.FoodDrink = new UpdFoodDrink { HpPercent = props.MaxResource };
        }

        if (item.Upd.RepairKit is null && props.MaxRepairResource is not null)
        {
            item.Upd.RepairKit = new UpdRepairKit { Resource = props.MaxRepairResource };
        }
    }

    private static void ApplyShelfRootStock(Item root)
    {
        root.ParentId = TraderRootParentId;
        root.SlotId = TraderRootParentId;
        root.Upd ??= new Upd();
        root.Upd.StackObjectsCount = UnlimitedStockCount;
        root.Upd.UnlimitedCount = true;
        root.Upd.BuyRestrictionCurrent = 0;
        root.Upd.BuyRestrictionMax = null;
    }
}
