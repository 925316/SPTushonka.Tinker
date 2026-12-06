using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Generators.Loot;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace LootFlow;

internal static class FillPatches
{
    private static ContainerLoot? _loot;
    private static ISptLogger<Entry>? _logger;
    private static long _filled;
    private static long _lastReported;

    internal static void Install(ContainerLoot loot, ISptLogger<Entry> logger)
    {
        _loot = loot;
        _logger = logger;
    }

    // One line per raid, so an empty or stalled generation is visible without other tooling.
    [HarmonyPatch(typeof(LocationLootGenerator), "GenerateLocationLoot")]
    private static class ReportPostfix
    {
        [HarmonyPostfix]
        private static void Postfix(string locationId, List<SpawnpointTemplate> __result)
        {
            var filled = Interlocked.Read(ref _filled);

            _logger?.Info($"[LootFlow] {locationId}: {__result.Count} spawn points, {filled - _lastReported} containers filled");

            _lastReported = filled;
        }
    }

    // Static loot: a weapon crate or cache drew a bag or a case from its own pool.
    [HarmonyPatch(typeof(LocationLootGenerator), "CreateStaticLootItem")]
    private static class StaticLootPostfix
    {
        [HarmonyPostfix]
        private static void Postfix(ref ContainerItem? __result)
        {
            Fill(__result);
        }
    }

    // Loose loot: the bag itself was drawn for a point on the map. SPT 5.0's spawn point data has no
    // parentId on authored container children, so vanilla returns a single item and filling it is safe.
    [HarmonyPatch(typeof(LocationLootGenerator), "CreateDynamicLootItem")]
    private static class DynamicLootPostfix
    {
        [HarmonyPostfix]
        private static void Postfix(ref ContainerItem __result)
        {
            Fill(__result);
        }
    }

    private static void Fill(ContainerItem? result)
    {
        if (_loot is null || result?.Items is null)
        {
            return;
        }

        var items = result.Items.ToList();
        if (items.Count != 1 || !_loot.IsFillable(items[0].Template))
        {
            return;
        }

        var root = items[0];

        List<Item> contents;
        try
        {
            contents = _loot.Fill(root.Template, root.Id.ToString(), 0);
        }
        catch (Exception ex)
        {
            // A throw here would abort the whole raid's loot generation.
            _logger?.Warning($"[LootFlow] could not fill {root.Template}: {ex.Message}");

            return;
        }

        if (contents.Count == 0)
        {
            return;
        }

        items.AddRange(contents);
        result.Items = items;
        Interlocked.Increment(ref _filled);
    }
}
