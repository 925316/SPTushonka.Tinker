using System.Threading;
using System.Threading.Tasks;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace SeasonFlow;

// Preload is before GameCallbacks, where PostDbLoadService builds the first forecast.
[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.Preload)]
public sealed class Entry(SeasonRotator rotator) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        rotator.Initialize();

        return Task.CompletedTask;
    }
}
