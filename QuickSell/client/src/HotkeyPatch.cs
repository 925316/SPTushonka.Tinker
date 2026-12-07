using EFT.UI;
using HarmonyLib;

namespace QuickSell.Client;

[HarmonyPatch(typeof(ItemUiContext), nameof(ItemUiContext.Update))]
internal static class ItemUiContextUpdatePatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        Hotkeys.Tick();
    }
}

/// <summary>
/// One sale per physical key press: the postfix runs once per ItemUiContext and GetKeyDown stays
/// true for the whole frame, so a latch is needed, but a time window would add latency.
/// </summary>
internal sealed class ModifierLatch
{
    private readonly UnityEngine.KeyCode _key;
    private bool _latched;

    internal ModifierLatch(UnityEngine.KeyCode key)
    {
        _key = key;
    }

    internal bool Pressed()
    {
        if (!UnityEngine.Input.GetKey(_key))
        {
            _latched = false;
            return false;
        }

        if (_latched || !UnityEngine.Input.GetKeyDown(_key))
        {
            return false;
        }

        _latched = true;
        return true;
    }
}

internal static class Hotkeys
{
    private static readonly ModifierLatch TraderKey = new(UnityEngine.KeyCode.RightControl);

    private static readonly ModifierLatch FleaKey = new(UnityEngine.KeyCode.RightShift);

    internal static void Tick()
    {
        var session = ItemUiContext.Instance?.Session;
        if (session != null)
        {
            TraderSale.Preload(session);
            PriceTooltip.EnsurePrices(session);
        }

        FleaSale.Tick();
        TraderSale.Tick();

        if (TraderKey.Pressed())
        {
            var item = QuickSellClient.HoveredItem();
            if (item != null)
            {
                TraderSale.Start(item);
            }

            return;
        }

        if (FleaKey.Pressed())
        {
            var item = QuickSellClient.HoveredItem();
            if (item != null)
            {
                FleaSale.Start(item);
            }
        }
    }
}
