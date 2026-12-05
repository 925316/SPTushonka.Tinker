using System.Threading;
using System.Threading.Tasks;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace QuestPass.Server;

/// <summary>Reserves the server half; the skip works purely on the client.</summary>
[Injectable(TypePriority = int.MaxValue - 1000)]
public class Main(ISptLogger<Main> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        logger.Info("[QuestPass.Server]: loaded, no server tweaks enabled");
        return Task.CompletedTask;
    }
}
