using System;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;

namespace TarWallet;

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.PostLoad)]
public sealed class Entry(
    ISptLogger<Entry> logger,
    SaveServer saveServer,
    TarcoinStoreService store,
    NotificationSendHelper notifier
) : IOnLoad
{
    private const string HarmonyId = "com.sp.bela.tarwallet";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var settings = PayoutSettings.Load();
        if (!settings.Enabled)
        {
            logger.Info("[TarWallet] disabled by config.json");

            return Task.CompletedTask;
        }

        RaidPayoutPatch.Install(settings, store, logger);
        ProfileLoadPatch.Install(settings, saveServer, store, notifier, logger);

        try
        {
            new Harmony(HarmonyId).PatchAll(typeof(Entry).Assembly);
        }
        catch (Exception ex)
        {
            logger.Error($"[TarWallet] could not apply its patches: {ex.Message}");

            return Task.CompletedTask;
        }

        logger.Info($"[TarWallet] loaded, {settings.RewardPerKill} TarCoin per Black Division kill");

        return Task.CompletedTask;
    }
}
