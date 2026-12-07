using System;
using System.Collections.Generic;
using SPTarkov.Server.Core.Models.Enums;

namespace SeasonFlow;

internal static class SeasonProfiles
{
    // Fixed epoch instead of a saved state file: the season has to survive restarts and long downtime
    // with nothing to write or corrupt.
    internal static readonly DateTime Epoch = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    internal static readonly Season[] Cycle =
    [
        Season.SUMMER,
        Season.AUTUMN,
        Season.AUTUMN_LATE,
        Season.WINTER,
        Season.SPRING_EARLY,
        Season.SPRING,
    ];

    // A six-week year, split roughly like the vanilla seasonDates ranges. STORM is missing because the
    // client's ESeason stops at 5.
    internal static readonly Dictionary<Season, int> Days = new()
    {
        [Season.SUMMER] = 14,
        [Season.AUTUMN] = 6,
        [Season.AUTUMN_LATE] = 2,
        [Season.WINTER] = 3,
        [Season.SPRING_EARLY] = 7,
        [Season.SPRING] = 10,
    };

    internal static readonly Dictionary<Season, (double Sunny, double Rainy, double Cloudy)> PresetMix = new()
    {
        [Season.SUMMER] = (8, 1, 3),
        [Season.AUTUMN] = (4, 3, 4),
        [Season.AUTUMN_LATE] = (2, 4, 5),
        [Season.WINTER] = (2, 4, 4),
        [Season.SPRING_EARLY] = (3, 3, 4),
        [Season.SPRING] = (5, 3, 4),
    };

    // Vanilla's table spans 5..41 C; without a shift this large winter never reaches freezing.
    internal static readonly Dictionary<Season, double> TemperatureOffset = new()
    {
        [Season.SUMMER] = 0,
        [Season.AUTUMN] = -8,
        [Season.AUTUMN_LATE] = -13,
        [Season.WINTER] = -20,
        [Season.SPRING_EARLY] = -13,
        [Season.SPRING] = -8,
    };

    internal static int YearDays
    {
        get
        {
            var days = 0;

            foreach (var season in Cycle)
            {
                days += Days[season];
            }

            return days;
        }
    }

    internal static double OffsetOf(Season season)
    {
        return TemperatureOffset.TryGetValue(season, out var offset) ? offset : 0;
    }

    internal static (double Sunny, double Rainy, double Cloudy) MixOf(Season season)
    {
        return PresetMix.TryGetValue(season, out var mix) ? mix : (1, 1, 1);
    }
}
