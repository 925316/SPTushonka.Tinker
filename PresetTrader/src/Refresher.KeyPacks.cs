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
    /// <summary>
    /// Sells key packs as empty containers: the client buys a container only when
    /// its grids are empty (HandoverExtensions.IsExchangeable), so the shelf shows
    /// only the SICC root while the price covers the full pack. The template tree
    /// is registered in _keyPackByRootId and attached to the live assort right
    /// before TradeHelper.BuyItem delivers it.
    /// </summary>
    private int PopulateKeyPacks(Trader traderData, string relativePath)
    {
        var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var presets = ReadPresetFile<Dictionary<string, List<Item>>>(pathToMod, relativePath);

        _keyPackByRootId.Clear();
        _attachedKeyIds.Clear();

        if (presets is null)
        {
            return 0;
        }

        var added = 0;

        foreach (var (name, packItems) in presets)
        {
            try
            {
                if (packItems is not { Count: > 0 })
                {
                    continue;
                }

                var templateRoot = packItems.FirstOrDefault(item =>
                    item.ParentId == TraderRootParentId || item.ParentId is null);
                if (templateRoot is null)
                {
                    logger.Warning($"[PresetTrader]: Skipping key pack '{name}' - root item not found");
                    continue;
                }

                if (!itemHelper.GetItem(templateRoot.Template).Key)
                {
                    logger.Warning(
                        $"[PresetTrader]: Skipping key pack '{name}' - root tpl {templateRoot.Template} not found in item DB");
                    continue;
                }

                var rootProps = itemHelper.GetItem(templateRoot.Template).Value?.Properties;
                string? invalidReason = null;
                foreach (var child in packItems)
                {
                    if (child.Id == templateRoot.Id)
                    {
                        continue;
                    }

                    if (child.ParentId != templateRoot.Id.ToString())
                    {
                        invalidReason = $"child '{child.Id}' is not attached to the pack root";
                        break;
                    }

                    if (!itemHelper.GetItem(child.Template).Key)
                    {
                        invalidReason = $"child tpl '{child.Template}' not found in item DB";
                        break;
                    }

                    var slotDeclared = rootProps?.Slots?.Any(slot =>
                            string.Equals(slot.Name, child.SlotId, StringComparison.OrdinalIgnoreCase)) == true
                        || rootProps?.Cartridges?.Any(slot =>
                            string.Equals(slot.Name, child.SlotId, StringComparison.OrdinalIgnoreCase)) == true
                        || rootProps?.Grids?.Any(grid =>
                            string.Equals(grid.Name, child.SlotId, StringComparison.OrdinalIgnoreCase)) == true;
                    if (!slotDeclared)
                    {
                        invalidReason =
                            $"slot '{child.SlotId}' is not declared on root template '{templateRoot.Template}'";
                        break;
                    }
                }

                if (invalidReason is not null)
                {
                    logger.Warning($"[PresetTrader]: Skipping key pack '{name}' - {invalidReason}");
                    continue;
                }

                var price = (int)packItems.Select(item => item.Template).Sum(itemHelper.GetItemMaxPrice);
                if (price <= 0)
                {
                    logger.Warning($"[PresetTrader]: Skipping key pack '{name}' - total price is 0");
                    continue;
                }

                // Fresh root id: the seven packs share the same SICC template,
                // and template ids must never leak into the live assort.
                var rootId = new MongoId();
                var shelfRoot = new Item
                {
                    Id = rootId,
                    Template = templateRoot.Template,
                    ParentId = TraderRootParentId,
                    SlotId = TraderRootParentId,
                    Upd = new Upd
                    {
                        StackObjectsCount = 999,
                        UnlimitedCount = true,
                        BuyRestrictionCurrent = 0,
                        SpawnedInSession = templateRoot.Upd?.SpawnedInSession,
                        Tag = templateRoot.Upd?.Tag is { } tag
                            ? new UpdTag { Color = tag.Color, Name = tag.Name }
                            : null
                    }
                };

                traderData.Assort.Items.Add(shelfRoot);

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

                _keyPackByRootId[rootId] = packItems;
                added++;
            }
            catch (Exception ex)
            {
                logger.Error($"[PresetTrader]: Failed to process key pack '{name}': {ex}");
            }
        }

        return added;
    }

    /// <summary>
    /// Attaches a pack's keys to the live assort so TradeHelper.BuyItem picks them
    /// up with the container root and delivers the whole tree through the same
    /// path every preset weapon uses. Caller must pair this with DetachInjectedKeyPacks.
    /// </summary>
    public bool TryAttachKeyPack(MongoId assortRootId)
    {
        if (_traderId is null || !tradersTable.TryGetValue(_traderId.Value, out var traderData))
        {
            return false;
        }

        lock (_assortGate)
        {
            if (!_keyPackByRootId.TryGetValue(assortRootId, out var template))
            {
                return false;
            }

            if (_attachedKeyIds.ContainsKey(assortRootId))
            {
                return true;
            }

            var templateRoot = template.FirstOrDefault(item =>
                item.ParentId == TraderRootParentId || item.ParentId is null);
            if (templateRoot is null)
            {
                return false;
            }

            var attached = new List<MongoId>();
            foreach (var child in template)
            {
                if (child.Id == templateRoot.Id)
                {
                    continue;
                }

                var instance = new Item
                {
                    Id = new MongoId(),
                    Template = child.Template,
                    ParentId = assortRootId,
                    SlotId = child.SlotId,
                    Location = child.Location,
                    Upd = child.Upd is null ? new Upd() : cloner.Clone(child.Upd) ?? new Upd()
                };

                traderData.Assort.Items.Add(instance);
                attached.Add(instance.Id);
            }

            if (attached.Count == 0)
            {
                return false;
            }

            _attachedKeyIds[assortRootId] = attached;
            return true;
        }
    }

    public void DetachInjectedKeyPacks()
    {
        if (_attachedKeyIds.Count == 0)
        {
            return;
        }

        lock (_assortGate)
        {
            if (_attachedKeyIds.Count == 0)
            {
                return;
            }

            if (_traderId is not null && tradersTable.TryGetValue(_traderId.Value, out var traderData))
            {
                foreach (var ids in _attachedKeyIds.Values)
                {
                    traderData.Assort.Items.RemoveAll(item => ids.Contains(item.Id));
                }
            }

            _attachedKeyIds.Clear();
        }
    }
}
