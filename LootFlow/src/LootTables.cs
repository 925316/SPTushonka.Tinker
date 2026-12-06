using System;
using System.Collections.Generic;
using System.Linq;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace LootFlow;

// The part of the preset that rewrites the loot tables rather than building items: multipliers, the
// marked and Ref room pools, bag grid filters and the three corrected prices.
[Injectable(InjectionType.Singleton)]
public sealed class LootTables(LocationTable locationTable, LocationConfig locationConfig, TemplateTable templateTable, ItemHelper itemHelper)
{
    internal void Apply()
    {
        foreach (var map in LootNumbers.Maps)
        {
            locationConfig.LooseLootMultiplier[map] = LootNumbers.LooseLootMultiplier;
            locationConfig.StaticLootMultiplier[map] = LootNumbers.StaticLootMultiplier;
        }

        locationConfig.ContainerRandomisationSettings.Enabled = true;

        foreach (var (name, location) in locationTable.GetDictionary())
        {
            // The transformers are registered once per location, and every read of the loot data
            // deserialises it again, so they run on a fresh object each time.
            location?.LooseLoot?.AddTransformer(loot => Tune(name.ToLowerInvariant(), loot));
        }

        CleanBagFilters();
        CorrectPrices();
    }

    private LooseLoot? Tune(string location, LooseLoot? loot)
    {
        if (loot?.Spawnpoints is null)
        {
            return loot;
        }

        foreach (var spawnpoint in loot.Spawnpoints)
        {
            if (spawnpoint.Template is not { } template)
            {
                continue;
            }

            var items = template.Items.ToList();
            var distribution = (spawnpoint.ItemDistribution ?? []).ToList();

            BoostItem(items, distribution, LootNumbers.GraphicsCardTpl, LootNumbers.GraphicsCardBoost);

            if (RoomBoost.IsMarkedRoom(spawnpoint, location))
            {
                AddExtras(items, distribution, RoomBoost.MarkedRoomExtras);
                ScaleGroup(items, distribution, LootNumbers.WeaponGroupTpl, LootNumbers.WeaponPoolMultiplier);
            }

            if (RoomBoost.IsRefRoom(spawnpoint, location))
            {
                ScaleGroup(items, distribution, LootNumbers.JewelryGroupTpl, LootNumbers.JewelryPoolMultiplier);
            }

            template.Items = items;
            spawnpoint.ItemDistribution = distribution;
        }

        return loot;
    }

    private static void BoostItem(List<SptLootItem> items, List<LooseLootItemDistribution> distribution, string tpl, double multiplier)
    {
        foreach (var item in items)
        {
            if (item.Template != tpl)
            {
                continue;
            }

            Scale(item.ComposedKey, distribution, multiplier);
        }
    }

    private void ScaleGroup(List<SptLootItem> items, List<LooseLootItemDistribution> distribution, string group, double multiplier)
    {
        foreach (var item in items)
        {
            if (itemHelper.IsOfBaseclass(item.Template, group))
            {
                Scale(item.ComposedKey, distribution, multiplier);
            }
        }
    }

    private static void Scale(string? composedKey, List<LooseLootItemDistribution> distribution, double multiplier)
    {
        if (composedKey is null)
        {
            return;
        }

        var entry = distribution.FirstOrDefault(candidate => candidate.ComposedKey?.Key == composedKey);
        if (entry?.RelativeProbability is { } probability)
        {
            entry.RelativeProbability = probability * multiplier;
        }
    }

    private static void AddExtras(List<SptLootItem> items, List<LooseLootItemDistribution> distribution, IEnumerable<KeyValuePair<string, double>> extras)
    {
        foreach (var (tpl, weight) in extras)
        {
            if (weight <= 0)
            {
                continue;
            }

            var existing = items.FirstOrDefault(item => item.Template == tpl && item.ComposedKey is not null);

            if (existing?.ComposedKey is { } composedKey)
            {
                var entry = distribution.FirstOrDefault(candidate => candidate.ComposedKey?.Key == composedKey);
                if (entry is not null)
                {
                    entry.RelativeProbability = (entry.RelativeProbability ?? 0) + weight;
                }

                continue;
            }

            var key = new MongoId().ToString();

            items.Add(
                new SptLootItem
                {
                    Id = new MongoId(),
                    Template = tpl,
                    ComposedKey = key,
                }
            );

            distribution.Add(
                new LooseLootItemDistribution
                {
                    ComposedKey = new ComposedKey { Key = key },
                    RelativeProbability = weight,
                }
            );
        }
    }

    // Backpacks filter what they accept, which is what stops a case found in raid from going into
    // one. The field med pack is the one bag that is supposed to stay medical-only.
    private void CleanBagFilters()
    {
        foreach (var (_, item) in templateTable.Items)
        {
            if (item.Parent != BaseClasses.BACKPACK || item.Properties?.Grids is null)
            {
                continue;
            }

            if (item.Id == "5e4abc6786f77406812bd572")
            {
                continue;
            }

            foreach (var grid in item.Properties.Grids)
            {
                if (grid.Properties?.Filters is not null)
                {
                    grid.Properties.Filters = [];
                }
            }
        }
    }

    private void CorrectPrices()
    {
        foreach (var (tpl, price) in LootNumbers.PriceCorrection)
        {
            templateTable.Prices[tpl] = price;
        }
    }
}
