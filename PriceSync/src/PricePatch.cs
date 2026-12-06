using HarmonyLib;
using SPTarkov.Server.Core.Services.Ragfair;

namespace PriceSync;

internal static class PricePatch
{
    internal static LiveFlea? Updater;

    // Runs once the server has rebuilt the price table from the handbook, and before the flea offers
    // are generated from it, so both use the same numbers.
    [HarmonyPatch(typeof(RagfairPriceService), "Load")]
    private static class Postfix
    {
        [HarmonyPostfix]
        private static void Apply()
        {
            Updater?.ApplyCached();
        }
    }
}
