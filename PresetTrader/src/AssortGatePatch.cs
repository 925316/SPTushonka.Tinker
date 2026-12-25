using System.Reflection;
using HarmonyLib;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Helpers.Traders;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace PresetTrader;

[Injectable]
public class AssortReadGatePatch : AbstractPatch
{
    private static Refresher? _refresher;

    public static void Attach(Refresher refresher)
    {
        _refresher = refresher;
    }

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(TraderAssortHelper), nameof(TraderAssortHelper.GetAssort));
    }

    [PatchPrefix]
    private static void PatchPrefix(MongoId traderId, ref bool __state)
    {
        var refresher = _refresher;
        if (refresher is null || !refresher.IsOwnTrader(traderId))
        {
            return;
        }

        refresher.EnterGate();
        __state = true;
    }

    [PatchPostfix]
    private static void PatchPostfix(TraderAssort? __result, MongoId sessionId, MongoId traderId)
    {
        var refresher = _refresher;
        if (refresher is null || __result is null || !refresher.IsOwnTrader(traderId))
        {
            return;
        }

        try
        {
            refresher.RestoreMissingOwnChildren(__result, sessionId);
        }
        catch (Exception ex)
        {
            refresher.LogAssortReadError(ex);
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

        refresher.ExitGate();
    }
}

[Injectable]
public class AssortResetGatePatch : AbstractPatch
{
    private static Refresher? _refresher;

    public static void Attach(Refresher refresher)
    {
        _refresher = refresher;
    }

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(TraderAssortHelper), nameof(TraderAssortHelper.ResetExpiredTrader));
    }

    [PatchPrefix]
    private static void PatchPrefix(Trader trader, ref bool __state)
    {
        var refresher = _refresher;
        if (refresher is null || trader?.Base is null || !refresher.IsOwnTrader(trader.Base.Id))
        {
            return;
        }

        refresher.EnterGate();
        __state = true;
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
            refresher.RestoreUnlimitedStock();
        }
        catch (Exception ex)
        {
            refresher.LogAssortReadError(ex);
        }
        finally
        {
            refresher.ExitGate();
        }
    }
}
