using System;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Ws;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;

namespace TarWallet;

// Before the client receives its profile, so both the conversion and the replay happen unseen.
[HarmonyPatch(typeof(ProfileController), "GetCompleteProfile")]
internal static class ProfileLoadPatch
{
    private static PayoutSettings? _settings;
    private static SaveServer? _saveServer;
    private static TarcoinStoreService? _store;
    private static NotificationSendHelper? _notifier;
    private static ISptLogger<Entry>? _logger;

    internal static void Install(
        PayoutSettings settings,
        SaveServer saveServer,
        TarcoinStoreService store,
        NotificationSendHelper notifier,
        ISptLogger<Entry> logger
    )
    {
        _settings = settings;
        _saveServer = saveServer;
        _store = store;
        _notifier = notifier;
        _logger = logger;
    }

    [HarmonyPrefix]
    private static void Prefix(MongoId sessionId)
    {
        ConvertCarriedTarCoins(sessionId);
        SendSettlementNotice(sessionId);
    }

    private static void ConvertCarriedTarCoins(MongoId sessionId)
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

    private static void SendSettlementNotice(MongoId sessionId)
    {
        if (_notifier is null || _store is null || !SettlementNotice.TryTake(sessionId, out var amount))
        {
            return;
        }

        try
        {
            _notifier
                .SendMessageAsync(
                    sessionId,
                    new WsExpansionsBalanceIncreased
                    {
                        EventType = NotificationEventType.UpdateAccountTarcoinBalanceIncreased,
                        Amount = amount,
                    }
                )
                .GetAwaiter()
                .GetResult();
            _notifier
                .SendMessageAsync(
                    sessionId,
                    new WsExpansionsBalance { EventType = NotificationEventType.UpdateAccountTarcoinBalance, Balance = _store.GetBalance(sessionId) }
                )
                .GetAwaiter()
                .GetResult();
            _logger?.Info($"[TarWallet] announced {amount} TarCoin to {sessionId}");
        }
        catch (Exception ex)
        {
            SettlementNotice.Return(sessionId, amount);
            _logger?.Warning($"[TarWallet] settlement notice failed for {sessionId}: {ex.Message}");
        }
    }
}
