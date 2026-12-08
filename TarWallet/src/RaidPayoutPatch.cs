using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Services.InRaid;

namespace TarWallet;

// Must run before the raid-end save so the credit is persisted.
[HarmonyPatch(typeof(LocationLifecycleService), "HandlePostRaidPmc")]
internal static class RaidPayoutPatch
{
    private static readonly ConcurrentDictionary<string, HashSet<string>> PreRaidVictims = new();

    private static PayoutSettings? _settings;
    private static TarcoinStoreService? _store;
    private static ISptLogger<Entry>? _logger;

    internal static void Install(PayoutSettings settings, TarcoinStoreService store, ISptLogger<Entry> logger)
    {
        _settings = settings;
        _store = store;
        _logger = logger;
    }

    [HarmonyPrefix]
    private static void Prefix(MongoId sessionId, SptProfile fullServerProfile)
    {
        if (_settings is null || !_settings.Enabled)
        {
            return;
        }

        // The client merges its victim list over the stored one, so the kills are a diff against
        // this snapshot.
        PreRaidVictims[sessionId.ToString()] = Keys(fullServerProfile).ToHashSet(StringComparer.Ordinal);
    }

    [HarmonyPostfix]
    private static void Postfix(MongoId sessionId, SptProfile fullServerProfile)
    {
        if (_settings is null || _store is null || !_settings.Enabled || _settings.RewardPerKill <= 0)
        {
            return;
        }

        if (!PreRaidVictims.TryRemove(sessionId.ToString(), out var before))
        {
            before = [];
        }

        var victims = fullServerProfile.CharacterData?.PmcData?.Stats?.Eft?.Victims?.ToList() ?? [];

        if (victims.Count == 0)
        {
            return;
        }

        var roles = (_settings.BlackDivisionRoles ?? [])
            .Select(role => role.ToLowerInvariant())
            .ToHashSet(StringComparer.Ordinal);

        if (_settings.LogVictims)
        {
            _logger?.Info($"[TarWallet] raid victims: [{string.Join(", ", victims.Select(v => v.Role ?? "null"))}]");
        }

        var kills = victims.Count(victim =>
            !before.Contains(Key(victim)) && roles.Contains((victim.Role ?? string.Empty).ToLowerInvariant())
        );

        if (kills == 0)
        {
            return;
        }

        var amount = kills * _settings.RewardPerKill;
        if (_settings.MaxRewardPerRaid > 0)
        {
            amount = Math.Min(amount, _settings.MaxRewardPerRaid);
        }

        try
        {
            _store.CreditAsync(sessionId, amount).GetAwaiter().GetResult();
            _logger?.Info($"[TarWallet] {kills} Black Division kill(s) paid {amount} TarCoin to {sessionId}");
        }
        catch (Exception ex)
        {
            _logger?.Warning($"[TarWallet] payout of {amount} TarCoin failed for {sessionId}: {ex.Message}");
        }
    }

    private static IEnumerable<string> Keys(SptProfile profile)
    {
        var victims = profile.CharacterData?.PmcData?.Stats?.Eft?.Victims;

        return victims?.Select(Key) ?? [];
    }

    private static string Key(Victim victim)
    {
        return $"{victim.Role}|{victim.Name}|{victim.Time}";
    }
}
