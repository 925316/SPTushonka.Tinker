using System;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace LootFlow;

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.PostLoad)]
public sealed class Entry(ISptLogger<Entry> logger, LootTables tables, ContainerLoot loot) : IOnLoad
{
    private const string HarmonyId = "com.sp.bela.lootflow";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            tables.Apply();
        }
        catch (Exception ex)
        {
            // A throw during a startup callback leaves the server half initialised, so this gives up
            // quietly instead.
            logger.Error($"[LootFlow] could not apply its loot tables: {ex.Message}");

            return Task.CompletedTask;
        }

        FillPatches.Install(loot, logger);

        try
        {
            new Harmony(HarmonyId).PatchAll(typeof(Entry).Assembly);
        }
        catch (Exception ex)
        {
            logger.Error($"[LootFlow] could not apply its patches: {ex.Message}");

            return Task.CompletedTask;
        }

        logger.Info($"[LootFlow] loaded, loose loot x{LootNumbers.LooseLootMultiplier} static x{LootNumbers.StaticLootMultiplier}, containers filled");

        return Task.CompletedTask;
    }
}
