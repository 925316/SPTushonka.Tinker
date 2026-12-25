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

                var byId = new Dictionary<string, Item>(StringComparer.Ordinal);
                string? invalidReason = null;
                foreach (var item in packItems)
                {
                    if (item is null || !byId.TryAdd(item.Id.ToString(), item))
                    {
                        invalidReason = "duplicate or null item in pack";
                        break;
                    }
                }

                var templateRoot = invalidReason is null ? FindRootItem(packItems, byId) : null;
                if (templateRoot is null)
                {
                    logger.Warning(
                        $"[PresetTrader]: Skipping key pack '{name}' - {(invalidReason ?? "root item not found")}");
                    continue;
                }

                if (!itemHelper.GetItem(templateRoot.Template).Key)
                {
                    logger.Warning(
                        $"[PresetTrader]: Skipping key pack '{name}' - root tpl {templateRoot.Template} not found in item DB");
                    continue;
                }

                foreach (var child in packItems)
                {
                    if (ReferenceEquals(child, templateRoot))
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

                    if (!IsSlotDeclaredOnTemplate(templateRoot.Template, child.SlotId))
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

                var price = ComputePrice(packItems, templateRoot.Id);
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
                        SpawnedInSession = templateRoot.Upd?.SpawnedInSession,
                        Tag = templateRoot.Upd?.Tag is { } tag
                            ? new UpdTag { Color = tag.Color, Name = tag.Name }
                            : null
                    }
                };
                ApplyShelfRootStock(shelfRoot);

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
    /// path every preset weapon uses. A purchase finish, own-fetch decision or assort
    /// reset detaches them.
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

            var byId = new Dictionary<string, Item>(StringComparer.Ordinal);
            foreach (var item in template)
            {
                if (item is null || !byId.TryAdd(item.Id.ToString(), item))
                {
                    return false;
                }
            }

            var templateRoot = FindRootItem(template, byId);
            if (templateRoot is null)
            {
                return false;
            }

            var attached = new List<MongoId>();
            foreach (var child in template)
            {
                if (ReferenceEquals(child, templateRoot))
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
                    Desc = child.Desc,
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

    private void DetachInjectedKeyPacksLocked()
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
