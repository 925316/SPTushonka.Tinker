using HarmonyLib;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Services.Commerce;

namespace TarWallet;

// Every credit funnels through here, including the extraction deposit and the item conversion.
[HarmonyPatch(typeof(TarcoinStoreService), "CreditAsync")]
internal static class BalanceNoticePatch
{
    [HarmonyPostfix]
    private static void Postfix(MongoId sessionId, int amount)
    {
        if (amount > 0)
        {
            SettlementNotice.Queue(sessionId, amount);
        }
    }
}
