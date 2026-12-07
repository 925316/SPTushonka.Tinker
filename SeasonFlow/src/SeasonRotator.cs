using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Eft.Weather;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Services.InRaid;

namespace SeasonFlow;

[Injectable(InjectionType.Singleton)]
public sealed class SeasonRotator(
    ISptLogger<SeasonRotator> logger,
    WeatherConfig weatherConfig,
    RaidWeatherService raidWeather
) : IOnUpdate
{
    private bool _running;
    private Season _season;
    private DateTime _endsAt;

    internal void Initialize()
    {
        try
        {
            ApplyPresetMixes();
            InstallTemperaturePatch();

            (_season, _endsAt) = SeasonCalendar.Resolve(DateTime.UtcNow);
            weatherConfig.OverrideSeason = _season;
            _running = true;

            logger.Info($"[SeasonFlow] loaded, {_season} until {_endsAt:yyyy-MM-dd} UTC, {SeasonProfiles.YearDays}-day year");
        }
        catch (Exception ex)
        {
            logger.Error($"[SeasonFlow] could not start: {ex.Message}");
        }
    }

    public Task<bool> OnUpdateAsync(long secondsSinceLastRun, CancellationToken cancellationToken)
    {
        if (!_running)
        {
            return Task.FromResult(false);
        }

        var now = DateTime.UtcNow;

        if (now < _endsAt)
        {
            // SPT's own chat commands write this field, so an outside change is reverted on purpose.
            if (weatherConfig.OverrideSeason != _season)
            {
                logger.Warning($"[SeasonFlow] overrideSeason became {weatherConfig.OverrideSeason?.ToString() ?? "none"}, back to {_season}");
                weatherConfig.OverrideSeason = _season;
            }

            return Task.FromResult(true);
        }

        var previous = _season;
        (_season, _endsAt) = SeasonCalendar.Resolve(now);
        weatherConfig.OverrideSeason = _season;
        ClearForecast();

        logger.Info($"[SeasonFlow] {previous} ended, {_season} until {_endsAt:yyyy-MM-dd} UTC");

        return Task.FromResult(true);
    }

    // All six rows in one go, while no request thread exists yet.
    private void ApplyPresetMixes()
    {
        if (weatherConfig.Weather.WeatherPresetWeight is not { } mixes)
        {
            return;
        }

        foreach (var season in SeasonProfiles.Cycle)
        {
            var (sunny, rainy, cloudy) = SeasonProfiles.MixOf(season);

            mixes[season.ToString()] = new Dictionary<WeatherPreset, double>
            {
                [WeatherPreset.SUNNY] = sunny,
                [WeatherPreset.RAINY] = rainy,
                [WeatherPreset.CLOUDY] = cloudy,
            };
        }
    }

    private void InstallTemperaturePatch()
    {
        try
        {
            new Harmony("com.sp.bela.seasonflow").PatchAll(typeof(Entry).Assembly);
        }
        catch (Exception ex)
        {
            logger.Warning($"[SeasonFlow] temperature patch failed: {ex.Message}");
        }
    }

    // No public invalidation exists, and the cache holds a day of the old season.
    private void ClearForecast()
    {
        try
        {
            var field = typeof(RaidWeatherService).GetField("WeatherForecast", BindingFlags.Instance | BindingFlags.NonPublic);

            if (field?.GetValue(raidWeather) is List<Weather> forecast)
            {
                forecast.Clear();
            }
        }
        catch (Exception ex)
        {
            logger.Warning($"[SeasonFlow] forecast reset failed: {ex.Message}");
        }
    }
}
