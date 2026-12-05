using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SeasonHub.Leagues;

public sealed record LeagueSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; init; } = true;

    [JsonPropertyName("cohortSize")]
    public int CohortSize { get; init; } = 50;

    [JsonPropertyName("promotePercent")]
    public int PromotePercent { get; init; } = 10;

    [JsonPropertyName("demotePercent")]
    public int DemotePercent { get; init; } = 10;

    [JsonPropertyName("forceEnableInGlobals")]
    public bool ForceEnableInGlobals { get; init; } = true;

    // The cohort is synthetic, so its scores are anchored here instead of being scaled off the
    // player; a week above a regular player's experience is what earns a promotion.
    [JsonPropertyName("referenceWeeklyXp")]
    public int ReferenceWeeklyXp { get; init; } = 150000;

    // Testing aid: a non-zero value is reported by /client/leagues/state as a pending change
    // until it is acknowledged, so the promotion flow can be seen without waiting a week.
    // Acknowledging applies it to the real rank. 0 disables it.
    [JsonPropertyName("debugPendingChange")]
    public int DebugPendingChange { get; init; }

    internal static LeagueSettings Load()
    {
        var folder = Path.GetDirectoryName(typeof(LeagueSettings).Assembly.Location) ?? ".";
        var path = Path.Combine(folder, "config.json");
        try
        {
            if (!File.Exists(path))
            {
                return new LeagueSettings();
            }

            var settings = JsonSerializer.Deserialize<LeagueSettings>(File.ReadAllText(path));

            return settings ?? new LeagueSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            return new LeagueSettings();
        }
    }
}
