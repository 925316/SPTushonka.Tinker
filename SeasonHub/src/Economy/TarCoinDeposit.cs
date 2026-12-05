using System;
using System.Threading;
using System.Threading.Tasks;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;

namespace SeasonHub.Economy;

// TarCoins cannot reach a balance in SPT: they only spawn in PvP, globals gives the item
// MaxInLobby 0 so it cannot be carried either, and the client converts them only on
// extraction. Without this the Expansion Hub balance stays at zero and nothing can be bought.
//
// Uses IOnUpdate rather than SaveLoadRouter: SaveServer takes every SaveLoadRouter in its
// constructor, so injecting TarcoinStoreService into one closes a ring and freezes startup.
[Injectable(InjectionType.Singleton)]
public sealed class TarCoinDeposit(
    SaveServer saveServer,
    TarcoinStoreService tarcoinStore,
    ISptLogger<TarCoinDeposit> logger
) : IOnUpdate
{
    private const long IntervalSeconds = 15;

    public async Task<bool> OnUpdateAsync(long secondsSinceLastRun, CancellationToken cancellationToken)
    {
        if (secondsSinceLastRun < IntervalSeconds)
        {
            return false;
        }

        foreach (var (sessionId, profile) in saveServer.GetProfiles())
        {
            cancellationToken.ThrowIfCancellationRequested();

            var pmc = profile.CharacterData?.PmcData;
            var items = pmc?.Inventory?.Items;
            if (pmc is null || items is null || !items.Exists(item => item.Template == ItemTpl.MONEY_TARCOIN))
            {
                continue;
            }

            try
            {
                // DepositCarriedTarcoinsAsync already scans the inventory tree, removes the stacks
                // and credits the balance, so this reuses the extraction path unchanged.
                var deposited = await tarcoinStore.DepositCarriedTarcoinsAsync(sessionId, pmc);
                if (deposited > 0)
                {
                    logger.Info($"[SeasonHub] converted {deposited} TarCoin into the balance of {sessionId}");
                }
            }
            catch (Exception ex)
            {
                logger.Warning($"[SeasonHub] TarCoin conversion failed for {sessionId}: {ex.Message}");
            }
        }

        return true;
    }
}
