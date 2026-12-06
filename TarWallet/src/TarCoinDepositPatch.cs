using System;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;

namespace TarWallet;

// TarCoin items only become balance on extraction in the live game, but globals forbids carrying
// them into a raid, so a stack mailed by `spt give` would otherwise stay inert forever.
//
// This runs as a prefix on the profile-list call, which is the point where the client is about to
// receive the whole inventory. Removing the stacks here means the client never sees them, which is
// what keeps a conversion from leaving ghost items behind.
[HarmonyPatch(typeof(ProfileController), "GetCompleteProfile")]
internal static class TarCoinDepositPatch
{
    private static PayoutSettings? _settings;
    private static SaveServer? _saveServer;
    private static TarcoinStoreService? _store;
    private static ISptLogger<Entry>? _logger;

    internal static void Install(PayoutSettings settings, SaveServer saveServer, TarcoinStoreService store, ISptLogger<Entry> logger)
    {
        _settings = settings;
        _saveServer = saveServer;
        _store = store;
        _logger = logger;
    }

    [HarmonyPrefix]
    private static void Prefix(MongoId sessionId)
    {
        if (_settings is null || !_settings.Enabled || !_settings.ConvertCarriedTarCoins || _store is null || _saveServer is null)
        {
            return;
        }

        var pmc = _saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
        var items = pmc?.Inventory?.Items;
        if (pmc is null || items is null || !items.Exists(item => item.Template == ItemTpl.MONEY_TARCOIN))
        {
            return;
        }

        try
        {
            var deposited = _store.DepositCarriedTarcoinsAsync(sessionId, pmc).GetAwaiter().GetResult();
            if (deposited > 0)
            {
                _logger?.Info($"[TarWallet] converted {deposited} carried TarCoin for {sessionId}");
            }
        }
        catch (Exception ex)
        {
            _logger?.Warning($"[TarWallet] TarCoin conversion failed for {sessionId}: {ex.Message}");
        }
    }
}
