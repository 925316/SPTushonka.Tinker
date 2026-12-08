using System.Reflection;
using HarmonyLib;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Helpers.Commerce;
using SPTarkov.Server.Core.Models.Eft.Trade;
using SPTarkov.Server.Core.Models.Enums;

namespace PresetTrader;

/// <summary>
/// All purchase side effects for this trader live here because BuyItem is the
/// single point where a sale turns into items: the found-in-raid flag, the key
/// pack contents riding the vanilla delivery, and the rotation suppression.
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
    private static void PatchPrefix(ProcessBuyTradeRequestData buyRequestData, ref bool foundInRaid)
    {
        if (!IsOwnTraderPurchase(buyRequestData) || _refresher is null)
        {
            return;
        }

        foundInRaid = true;
        _refresher.TryAttachKeyPack(buyRequestData.ItemId);
    }

    [PatchFinalizer]
    private static void PatchFinalizer(ProcessBuyTradeRequestData buyRequestData)
    {
        if (!IsOwnTraderPurchase(buyRequestData) || _refresher is null)
        {
            return;
        }

        _refresher.DetachInjectedKeyPacks();
        _refresher.NotifyTrade();
    }

    private static bool IsOwnTraderPurchase(ProcessBuyTradeRequestData buyRequestData)
    {
        if (buyRequestData.Type != ItemEventActions.BUY_FROM_TRADER)
        {
            return false;
        }

        var traderId = _refresher?.GetTraderIdString();
        return !string.IsNullOrEmpty(traderId)
            && string.Equals(buyRequestData.TransactionId.ToString(), traderId, StringComparison.Ordinal);
    }
}
