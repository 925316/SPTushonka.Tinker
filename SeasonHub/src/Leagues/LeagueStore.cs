using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace SeasonHub.Leagues;

internal sealed record LeagueRecord
{
    [JsonPropertyName("week")]
    public long Week { get; set; } = -1;

    [JsonPropertyName("baselineXp")]
    public long BaselineXp { get; set; }

    [JsonPropertyName("lastXp")]
    public long LastXp { get; set; }

    [JsonPropertyName("pendingChange")]
    public int PendingChange { get; set; }

    [JsonPropertyName("pendingWeek")]
    public long PendingWeek { get; set; } = -1;

    [JsonPropertyName("pendingScore")]
    public int PendingScore { get; set; }

    [JsonPropertyName("ackWeek")]
    public long AckWeek { get; set; } = -1;
}

internal sealed class LeagueStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly Lock _lock = new();
    private readonly string _path;
    private Dictionary<string, LeagueRecord> _records = [];

    internal LeagueStore()
    {
        var folder = Path.GetDirectoryName(typeof(LeagueStore).Assembly.Location) ?? ".";
        _path = Path.Combine(folder, "state.json");
        Load();
    }

    internal LeagueRecord Get(string profileId)
    {
        lock (_lock)
        {
            if (!_records.TryGetValue(profileId, out var record))
            {
                record = new LeagueRecord();
                _records[profileId] = record;
            }

            return record;
        }
    }

    internal void Save()
    {
        lock (_lock)
        {
            try
            {
                File.WriteAllText(_path, JsonSerializer.Serialize(_records, Options));
            }
            catch (IOException)
            {
                // A failed write only loses this week's baseline, never the profile.
            }
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path))
            {
                return;
            }

            var json = File.ReadAllText(_path);
            _records = JsonSerializer.Deserialize<Dictionary<string, LeagueRecord>>(json, Options) ?? [];
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            _records = [];
        }
    }
}
