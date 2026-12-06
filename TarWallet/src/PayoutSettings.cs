using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TarWallet;

public sealed record PayoutSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; init; } = true;

    [JsonPropertyName("rewardPerKill")]
    public int RewardPerKill { get; init; } = 100;

    [JsonPropertyName("convertCarriedTarCoins")]
    public bool ConvertCarriedTarCoins { get; init; } = true;

    [JsonPropertyName("blackDivisionRoles")]
    public List<string> BlackDivisionRoles { get; init; } =
    [
        "pmcbotblackdiv",
        "bossbullyblackdiv",
        "followerbullyblackdiv",
        "blackdivision",
        "bosswedge",
        "bosswedgelab",
        "followerwedgelab",
    ];

    [JsonPropertyName("maxRewardPerRaid")]
    public int MaxRewardPerRaid { get; init; }

    [JsonPropertyName("logVictims")]
    public bool LogVictims { get; init; }

    internal static PayoutSettings Load()
    {
        var folder = Path.GetDirectoryName(typeof(PayoutSettings).Assembly.Location) ?? ".";
        var path = Path.Combine(folder, "config.json");
        try
        {
            if (!File.Exists(path))
            {
                return new PayoutSettings();
            }

            var settings = JsonSerializer.Deserialize<PayoutSettings>(File.ReadAllText(path));

            return settings ?? new PayoutSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            return new PayoutSettings();
        }
    }
}
