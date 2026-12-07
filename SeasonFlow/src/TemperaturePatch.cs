using HarmonyLib;
using SPTarkov.Server.Core.Generators.Weather;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Eft.Weather;

namespace SeasonFlow;

// 5.0 keeps one temperature table per preset, so the season is applied to the generated node instead.
[HarmonyPatch(typeof(WeatherGenerator), nameof(WeatherGenerator.GenerateWeather))]
internal static class TemperaturePatch
{
    [HarmonyPostfix]
    private static void Postfix(Season __0, Weather __result)
    {
        if (__result?.Temperature is { } temperature)
        {
            __result.Temperature = temperature + SeasonProfiles.OffsetOf(__0);
        }
    }
}
