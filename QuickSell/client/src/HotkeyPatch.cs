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
    private readonly UnityEngine.KeyCode _left;
    private readonly UnityEngine.KeyCode _right;
    private bool _latched;

    internal ModifierLatch(UnityEngine.KeyCode left, UnityEngine.KeyCode right)
    {
        _left = left;
        _right = right;
    }

    internal bool Pressed()
    {
        bool held = UnityEngine.Input.GetKey(_left) || UnityEngine.Input.GetKey(_right);
        if (!held)
        {
            _latched = false;
            return false;
        }

        if (_latched)
        {
            return false;
        }

        if (!UnityEngine.Input.GetKeyDown(_left) && !UnityEngine.Input.GetKeyDown(_right))
        {
            return false;
        }

        _latched = true;
        return true;
    }
}

internal static class Hotkeys
{
    private static readonly ModifierLatch TraderKey =
        new(UnityEngine.KeyCode.LeftControl, UnityEngine.KeyCode.RightControl);

    private static readonly ModifierLatch FleaKey =
        new(UnityEngine.KeyCode.LeftShift, UnityEngine.KeyCode.RightShift);

    internal static void Tick()
    {
        var session = ItemUiContext.Instance?.Session;
        if (session != null)
        {
            TraderSale.Preload(session);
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
