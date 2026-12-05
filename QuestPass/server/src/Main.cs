using System.Threading;
using System.Threading.Tasks;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace QuestPass.Server;

/// <summary>
/// Server half of QuestPass. Nothing is hooked up yet: the skip button works purely on
/// the client. The project exists so a future server side part (bulk hand-in, condition
/// verification, etc.) has a place to live without touching the client plugin.
/// </summary>
[Injectable(TypePriority = int.MaxValue - 1000)]
public class Main(ISptLogger<Main> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        logger.Info("[QuestPass.Server]: loaded, no server tweaks enabled");
        return Task.CompletedTask;
    }
}
