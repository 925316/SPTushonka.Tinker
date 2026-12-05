using System;
using System.Collections.Generic;
using System.Linq;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;

namespace SeasonHub.Leagues;

[Injectable(InjectionType.Singleton)]
public sealed class LeagueService
{
    private const long WeekSeconds = 604800;

    private static readonly string[] CohortNames =
    [
        "Vasily", "Kolya", "Zhora", "Petrovich", "Sanya", "Misha", "Grisha", "Lyokha",
        "Dima", "Vitya", "Seryoga", "Tolya", "Yura", "Borya", "Kostya", "Ignat",
        "Rustam", "Timur", "Artyom", "Gleb", "Ilya", "Kirill", "Maxim", "Nikita",
        "Oleg", "Pavel", "Roman", "Stepan", "Vadim", "Zakhar", "Danila", "Egor",
        "Fyodor", "Igor", "Lev", "Matvey", "Nazar", "Orest", "Platon", "Ruslan",
        "Semyon", "Taras", "Ustin", "Vlas", "Yakov", "Zinovy", "Boris", "Grigory",
        "Anatoly", "Valery",
    ];

    private readonly SaveServer _saveServer;
    private readonly SeasonTable _seasonTable;
    private readonly TemplateTable _templateTable;
    private readonly TimeUtil _timeUtil;
    private readonly ISptLogger<LeagueService> _logger;
    private readonly LeagueStore _store = new();
    private bool _debugAcknowledged;

    public LeagueSettings Settings { get; } = LeagueSettings.Load();

    public LeagueService(
        SaveServer saveServer,
        SeasonTable seasonTable,
        TemplateTable templateTable,
        TimeUtil timeUtil,
        ISptLogger<LeagueService> logger
    )
    {
        _saveServer = saveServer;
        _seasonTable = seasonTable;
        _templateTable = templateTable;
        _timeUtil = timeUtil;
        _logger = logger;
    }

    private int RankCount => Math.Max(_templateTable.LeagueRanks?.Count ?? 7, 1);

    public LeaguePlayerState GetState(MongoId sessionId)
    {
        var pmc = GetPmc(sessionId);
        if (pmc is null)
        {
            return new LeaguePlayerState { Rank = 1, MaxRank = 1 };
        }

        var week = CurrentWeek();
        var record = RollWeek(sessionId.ToString(), week, pmc.Info?.Experience ?? 0);
        var rank = Clamp(pmc.LeagueRank ?? 1);
        var notified = IsNotified(record, week);

        if (Settings.DebugPendingChange != 0 && !_debugAcknowledged)
        {
            return new LeaguePlayerState
            {
                Rank = rank,
                RankChange = Settings.DebugPendingChange,
                MaxRank = Clamp(Math.Max(pmc.LeagueMaxRank ?? rank, rank)),
                PlayerNotified = false,
                HasRewards = Settings.DebugPendingChange > 0,
                RoundEndTime = (int)WeekEnd(week),
            };
        }

        return new LeaguePlayerState
        {
            Rank = rank,
            RankChange = notified ? 0 : record.PendingChange,
            MaxRank = Clamp(Math.Max(pmc.LeagueMaxRank ?? rank, rank)),
            PlayerNotified = notified,
            HasRewards = !notified && record.PendingChange > 0,
            RoundEndTime = (int)WeekEnd(week),
        };
    }

    public LeagueLeaderboard GetLeaderboard(MongoId sessionId)
    {
        var pmc = GetPmc(sessionId);
        var week = CurrentWeek();
        var profileId = sessionId.ToString();
        var record = RollWeek(profileId, week, pmc?.Info?.Experience ?? 0);
        var notified = IsNotified(record, week);

        // Until the player acknowledges, the board has to keep showing the week that produced
        // the pending change, otherwise the places and the change would disagree.
        var boardWeek = notified ? week : record.PendingWeek;
        var boardScore = notified ? (int)Math.Max(record.LastXp - record.BaselineXp, 0) : record.PendingScore;
        var board = BuildCohort(profileId, boardWeek, boardScore);

        var promote = board.Count * Settings.PromotePercent / 100;
        var demote = board.Count * Settings.DemotePercent / 100;
        var players = new List<LeagueLeaderboardPlayer>(board.Count);

        foreach (var entry in board)
        {
            players.Add(
                new LeagueLeaderboardPlayer
                {
                    Place = entry.Place,
                    Aid = entry.IsPlayer ? (pmc?.Aid?.ToString() ?? profileId) : entry.Aid,
                    Nickname = entry.IsPlayer ? (pmc?.Info?.Nickname ?? "PMC") : entry.Nickname,
                    MemberCategory = entry.IsPlayer ? (int)(pmc?.Info?.MemberCategory ?? 0) : 0,
                    PrestigeLevel = entry.IsPlayer ? (pmc?.Info?.PrestigeLevel ?? 0) : 0,
                    PrestigeGameMode = 1,
                    Score = entry.Score,
                }
            );
        }

        return new LeagueLeaderboard
        {
            RoundEndTime = (int)WeekEnd(week),
            PromoteCount = promote,
            DemoteCount = demote,
            NotChangedCount = Math.Max(board.Count - promote - demote, 0),
            CohortSize = board.Count,
            Players = players,
        };
    }

    public void Acknowledge(MongoId sessionId)
    {
        var pmc = GetPmc(sessionId);
        if (pmc is null)
        {
            return;
        }

        var record = _store.Get(sessionId.ToString());

        if (Settings.DebugPendingChange != 0 && !_debugAcknowledged)
        {
            _debugAcknowledged = true;
            ApplyRankDelta(pmc, Settings.DebugPendingChange);
            _logger.Warning($"[SeasonHub] debug pending change {Settings.DebugPendingChange} acknowledged for {sessionId}");

            return;
        }

        if (record.PendingChange == 0 || record.PendingWeek < 0)
        {
            return;
        }

        ApplyRankDelta(pmc, record.PendingChange);
        record.AckWeek = record.PendingWeek;
        record.PendingChange = 0;
        _store.Save();
    }

    private void ApplyRankDelta(PmcData pmc, int delta)
    {
        var rank = Clamp((pmc.LeagueRank ?? 1) + delta);
        pmc.LeagueRank = rank;
        pmc.LeagueMaxRank = Clamp(Math.Max(pmc.LeagueMaxRank ?? rank, rank));

        _logger.Info($"[SeasonHub] league rank is now {rank}");
    }

    private static bool IsNotified(LeagueRecord record, long week)
    {
        if (record.PendingChange == 0 || record.PendingWeek != week - 1)
        {
            return true;
        }

        return record.AckWeek >= record.PendingWeek;
    }

    private LeagueRecord RollWeek(string profileId, long week, long experience)
    {
        var record = _store.Get(profileId);

        if (record.Week == week)
        {
            record.LastXp = Math.Max(record.LastXp, experience);

            return record;
        }

        if (record.Week >= 0)
        {
            var score = (int)Math.Max(record.LastXp - record.BaselineXp, 0);
            var board = BuildCohort(profileId, record.Week, score);
            var place = board.First(entry => entry.IsPlayer).Place;
            var change = ChangeForPlace(place, board.Count, score);

            record.PendingChange = change;
            record.PendingWeek = record.Week;
            record.PendingScore = score;
        }

        record.Week = week;
        record.BaselineXp = experience;
        record.LastXp = experience;
        _store.Save();

        return record;
    }

    private int ChangeForPlace(int place, int cohortSize, int playerScore)
    {
        // A week with no experience must not move the rank, otherwise an idle player would be
        // promoted by landing first on an all-zero board.
        if (playerScore <= 0)
        {
            return 0;
        }

        var promote = cohortSize * Settings.PromotePercent / 100;
        var demote = cohortSize * Settings.DemotePercent / 100;

        if (place <= promote)
        {
            return 1;
        }

        return place > cohortSize - demote ? -1 : 0;
    }

    private List<CohortEntry> BuildCohort(string profileId, long week, int playerScore)
    {
        var size = Math.Max(Settings.CohortSize, 2);
        var seed = Mix(Hash(profileId) ^ (ulong)week);
        var entries = new List<CohortEntry>(size)
        {
            // The player gets an odd tie key and the AI get even ones, so equal scores always
            // resolve to a unique order without depending on the sort being stable.
            new(string.Empty, string.Empty, true, playerScore, (int)(Mix(seed ^ 0xC0FFEEUL) % (ulong)size) * 2 + 1),
        };

        for (var i = 1; i < size; i++)
        {
            seed = Mix(seed + 0x9E3779B97F4A7C15UL);
            var roll = (seed >> 11) % 1000 / 1000d;
            var score = Math.Max((int)(Settings.ReferenceWeeklyXp * (0.3 + roll * 1.6)), 0);

            entries.Add(
                new CohortEntry(
                    (90000000 + (int)(seed % 9999999)).ToString(),
                    CohortNames[(int)((seed >> 20) % (ulong)CohortNames.Length)],
                    false,
                    score,
                    i * 2
                )
            );
        }

        // List.Sort is unstable, so ties fall back to the per-entry key instead of the order the
        // implementation happens to leave them in.
        entries.Sort((left, right) =>
        {
            var byScore = right.Score.CompareTo(left.Score);

            return byScore != 0 ? byScore : left.TieBreak.CompareTo(right.TieBreak);
        });

        for (var i = 0; i < entries.Count; i++)
        {
            entries[i] = entries[i] with { Place = i + 1 };
        }

        return entries;
    }

    private PmcData? GetPmc(MongoId sessionId)
    {
        try
        {
            return _saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
        }
        catch (Exception ex)
        {
            _logger.Warning($"[SeasonHub] cannot read profile {sessionId}: {ex.Message}");

            return null;
        }
    }

    private long CurrentWeek()
    {
        var start = _seasonTable.Active?.Season?.StartTs ?? 0;

        return Math.Max((_timeUtil.GetTimeStamp() - start) / WeekSeconds, 0);
    }

    private long WeekEnd(long week)
    {
        var start = _seasonTable.Active?.Season?.StartTs ?? 0;

        return start + (week + 1) * WeekSeconds;
    }

    private int Clamp(int rank)
    {
        return Math.Clamp(rank, 1, RankCount);
    }

    private static ulong Hash(string value)
    {
        ulong hash = 1469598103934665603UL;
        foreach (var c in value)
        {
            hash ^= c;
            hash *= 1099511628211UL;
        }

        return hash;
    }

    private static ulong Mix(ulong value)
    {
        value ^= value >> 30;
        value *= 0xBF58476D1CE4E5B9UL;
        value ^= value >> 27;
        value *= 0x94D049BB133111EBUL;
        value ^= value >> 31;

        return value;
    }

    private sealed record CohortEntry(string Aid, string Nickname, bool IsPlayer, int Score, int TieBreak)
    {
        public int Place { get; init; }
    }
}
