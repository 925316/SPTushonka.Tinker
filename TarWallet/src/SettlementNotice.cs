using System.Collections.Concurrent;
using SPTarkov.Server.Core.Models.Common;

namespace TarWallet;

// The client drops websocket events while leaving a raid, so the amount waits for the next profile
// load. See ProfileLoadPatch.
internal static class SettlementNotice
{
    private static readonly ConcurrentDictionary<string, int> Pending = new();

    internal static void Queue(MongoId sessionId, int amount)
    {
        Pending.AddOrUpdate(sessionId.ToString(), amount, (_, existing) => existing + amount);
    }

    internal static bool TryTake(MongoId sessionId, out int amount)
    {
        return Pending.TryRemove(sessionId.ToString(), out amount);
    }

    internal static void Return(MongoId sessionId, int amount)
    {
        Pending.AddOrUpdate(sessionId.ToString(), amount, (_, existing) => existing + amount);
    }
}
