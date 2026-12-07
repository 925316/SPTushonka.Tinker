using System;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace MapAccess;

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.PostLoad)]
public sealed class Entry(ISptLogger<Entry> logger, LocationTable locationTable) : IOnLoad
{
    private const string HarmonyId = "com.sp.bela.mapaccess";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        MapVisibility.Apply(locationTable);

        if (MapVisibility.RevealedIds.Count == 0)
        {
            logger.Warning("[MapAccess] no hidden map was found in the location table, nothing revealed");

            return Task.CompletedTask;
        }

        try
        {
            new Harmony(HarmonyId).PatchAll(typeof(Entry).Assembly);
        }
        catch (Exception ex)
        {
            // A throw during a startup callback leaves the server half initialised, so the pack gives
            // up quietly instead.
            logger.Error($"[MapAccess] could not apply its profile patch: {ex.Message}");

            return Task.CompletedTask;
        }

        logger.Info($"[MapAccess] loaded, revealed {string.Join(", ", MapVisibility.RevealedIds)}");

        return Task.CompletedTask;
    }
}
