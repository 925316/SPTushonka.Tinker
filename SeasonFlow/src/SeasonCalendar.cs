using System;
using SPTarkov.Server.Core.Models.Enums;

namespace SeasonFlow;

internal static class SeasonCalendar
{
    // Floor division keeps dates before the epoch inside the year, and skipping whole years costs
    // nothing.
    internal static (Season Season, DateTime EndsAt) Resolve(DateTime now)
    {
        var yearDays = SeasonProfiles.YearDays;
        var elapsed = (long)Math.Floor((now - SeasonProfiles.Epoch).TotalDays);
        var cycles = (long)Math.Floor((double)elapsed / yearDays);
        var start = SeasonProfiles.Epoch.AddDays(cycles * yearDays);
        var cursor = start;

        foreach (var season in SeasonProfiles.Cycle)
        {
            cursor = cursor.AddDays(SeasonProfiles.Days[season]);

            if (now < cursor)
            {
                return (season, cursor);
            }
        }

        return (SeasonProfiles.Cycle[^1], start.AddDays(yearDays));
    }
}
