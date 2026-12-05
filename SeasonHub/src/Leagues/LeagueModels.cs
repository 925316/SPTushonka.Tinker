using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SeasonHub.Leagues;

// These names are the client's own field names; a wrong one binds to nothing and silently keeps
// its default instead of failing, so every JsonPropertyName here has to stay lowercase.
public sealed record LeaguePlayerState
{
    [JsonPropertyName("rank")]
    public int Rank { get; init; }

    [JsonPropertyName("rankChange")]
    public int RankChange { get; init; }

    [JsonPropertyName("maxRank")]
    public int MaxRank { get; init; }

    [JsonPropertyName("playerNotified")]
    public bool PlayerNotified { get; init; }

    [JsonPropertyName("hasRewards")]
    public bool HasRewards { get; init; }

    [JsonPropertyName("roundEndTime")]
    public int? RoundEndTime { get; init; }
}

public sealed record LeagueLeaderboard
{
    [JsonPropertyName("roundEndTime")]
    public int RoundEndTime { get; init; }

    [JsonPropertyName("promoteCount")]
    public int PromoteCount { get; init; }

    [JsonPropertyName("demoteCount")]
    public int DemoteCount { get; init; }

    [JsonPropertyName("notChangedCount")]
    public int NotChangedCount { get; init; }

    [JsonPropertyName("cohortSize")]
    public int CohortSize { get; init; }

    [JsonPropertyName("players")]
    public List<LeagueLeaderboardPlayer> Players { get; init; } = [];
}

public sealed record LeagueLeaderboardPlayer
{
    [JsonPropertyName("place")]
    public int Place { get; init; }

    [JsonPropertyName("aid")]
    public string Aid { get; init; } = string.Empty;

    [JsonPropertyName("nickname")]
    public string Nickname { get; init; } = string.Empty;

    // The client's EGameMode and EMemberCategory have no counterpart on this side, so they
    // travel as plain integers.
    [JsonPropertyName("memberCategory")]
    public int MemberCategory { get; init; }

    [JsonPropertyName("prestigeLevel")]
    public int PrestigeLevel { get; init; }

    [JsonPropertyName("prestigeGameMode")]
    public int PrestigeGameMode { get; init; }

    [JsonPropertyName("score")]
    public int Score { get; init; }
}
