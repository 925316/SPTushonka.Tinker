using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace SeasonHub.Leagues;

// The client's GlobalConfiguration carries SeasonsLeaguesData.IsLeaguesEnable and SPT's
// globals.json has no seasonsLeaguesData at all, so the league tab renders the "unavailable"
// string. GlobalConfig is [JsonExtensionData], so the object can be added without replacing
// the /client/globals route.
[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.PostLoad)]
public sealed class GlobalsInjector(GlobalTable globals, ISptLogger<GlobalsInjector> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var settings = LeagueSettings.Load();
        if (!settings.Enabled || !settings.ForceEnableInGlobals)
        {
            return Task.CompletedTask;
        }

        if (globals.Configuration is null)
        {
            logger.Warning("[SeasonHub] globals have no configuration object, leagues stay hidden");

            return Task.CompletedTask;
        }

        globals.Configuration.ExtensionData ??= [];
        globals.Configuration.ExtensionData["seasonsLeaguesData"] = new Dictionary<string, object>
        {
            ["isLeaguesEnable"] = true,
        };

        logger.Info("[SeasonHub] leagues enabled in globals");

        return Task.CompletedTask;
    }
}
