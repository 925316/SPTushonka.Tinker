using System.Collections.Generic;
using HarmonyLib;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.Models.Eft.Common;

namespace MapAccess;

// A revealed map also has to be listed in the profile, because the client decides which buttons it
// shows from its own Profile.UnlockedLocations. GetCompleteProfile returns a clone for the client,
// so nothing written here reaches the save file.
[HarmonyPatch(typeof(ProfileController), nameof(ProfileController.GetCompleteProfile))]
internal static class ProfileUnlockPatch
{
    [HarmonyPostfix]
    private static void Postfix(List<PmcData> __result)
    {
        if (__result is null || __result.Count == 0 || MapVisibility.RevealedIds.Count == 0)
        {
            return;
        }

        var pmc = __result[0];
        pmc.UnlockedLocations ??= [];

        foreach (var id in MapVisibility.RevealedIds)
        {
            if (!pmc.UnlockedLocations.Contains(id))
            {
                pmc.UnlockedLocations.Add(id);
            }
        }
    }
}
