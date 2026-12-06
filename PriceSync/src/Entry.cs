using System;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace PriceSync;

// Preload is inside the startup window that runs after the database tables exist and before the
// flea is built.
[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.Preload)]
public sealed class Entry(ISptLogger<Entry> logger, LiveFlea live) : IOnLoad
{
    private const string HarmonyId = "com.sp.bela.pricesync";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        PricePatch.Updater = live;
        live.LoadCache();

        try
        {
            new Harmony(HarmonyId).PatchAll(typeof(Entry).Assembly);
        }
        catch (Exception ex)
        {
            logger.Error($"[PriceSync] could not apply its patches: {ex.Message}");

            return Task.CompletedTask;
        }

        logger.Info($"[PriceSync] loaded, flea prices refresh every {PriceNumbers.RefreshIntervalSeconds / 60} minutes");

        return Task.CompletedTask;
    }
}
