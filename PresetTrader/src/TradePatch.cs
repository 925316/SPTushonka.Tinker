using System.Reflection;
using HarmonyLib;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Helpers.Commerce;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Eft.Trade;
using SPTarkov.Server.Core.Models.Enums;

namespace PresetTrader;

/// <summary>
/// Purchase side effects for this trader: shelf checks, purchase tracking, the
/// found-in-raid flag, and key pack contents riding the vanilla delivery.
/// </summary>
[Injectable]
public class TradePatch : AbstractPatch
{
    private static Refresher? _refresher;

    public static void Attach(Refresher refresher)
    {
        _refresher = refresher;
    }

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(TradeHelper), nameof(TradeHelper.BuyItem));
    }

    [PatchPrefix]
    private static bool PatchPrefix(
        ProcessBuyTradeRequestData buyRequestData,
        MongoId sessionId,
        ref bool foundInRaid,
        ItemEventRouterResponse output,
        ref bool __state)
    {
        var refresher = _refresher;
        if (refresher is null || buyRequestData is null || !refresher.IsOwnTrader(buyRequestData.TransactionId))
        {
            return true;
        }

        refresher.EnterGate();
        __state = true;

        try
        {
            refresher.BeginOwnPurchase();

            var isDirectPurchase = string.Equals(
                buyRequestData.Type,
                ItemEventActions.BUY_FROM_TRADER,
                StringComparison.OrdinalIgnoreCase);

            if (!isDirectPurchase)
            {
                return true;
            }

            foundInRaid = true;

            if (!refresher.HasEffectiveShelfOffer(sessionId, buyRequestData.ItemId))
            {
                AppendStaleOfferWarning(output);
                return false;
            }

            if (refresher.IsKeyPackRoot(buyRequestData.ItemId)
                && !refresher.TryAttachKeyPack(buyRequestData.ItemId))
            {
                AppendStaleOfferWarning(output);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            refresher.LogPurchaseError(ex);
            AppendStaleOfferWarning(output);

            return false;
        }
    }

    [PatchFinalizer]
    private static void PatchFinalizer(bool __state)
    {
        var refresher = _refresher;
        if (refresher is null || !__state)
        {
            return;
        }

        try
        {
            refresher.FinishOwnPurchase();
        }
        catch (Exception ex)
        {
            refresher.LogPurchaseError(ex);
        }
        finally
        {
            refresher.ExitGate();
        }
    }

    private static void AppendStaleOfferWarning(ItemEventRouterResponse output)
    {
        if (output is null)
        {
            return;
        }

        output.Warnings ??= [];
        output.Warnings.Add(
            new Warning
            {
                Index = 0,
                ErrorMessage = "This offer is no longer available, reopen the trader to see the current stock",
                Code = BackendErrorCodes.ItemHasBeenSold
            }
        );
    }
}
