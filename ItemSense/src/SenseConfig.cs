using BepInEx.Configuration;
using UnityEngine;

namespace ItemSense;

/// <summary>All tunables, surfaced in the BepInEx config manager (F12 in game).</summary>
internal sealed class SenseConfig
{
    internal ConfigEntry<KeyCode> ItemKey { get; private set; } = null!;

    internal ConfigEntry<KeyCode> ExfilKey { get; private set; } = null!;

    internal ConfigEntry<bool> RequireDoubleTap { get; private set; } = null!;

    internal ConfigEntry<float> DoubleTapWindow { get; private set; } = null!;

    internal ConfigEntry<float> Radius { get; private set; } = null!;

    internal ConfigEntry<float> Duration { get; private set; } = null!;

    internal ConfigEntry<int> FontSize { get; private set; } = null!;

    internal ConfigEntry<bool> ShowItems { get; private set; } = null!;

    internal ConfigEntry<bool> ShowExfils { get; private set; } = null!;

    internal ConfigEntry<bool> PriceColors { get; private set; } = null!;

    internal ConfigEntry<bool> HighlightQuests { get; private set; } = null!;

    internal ConfigEntry<bool> HighlightWishlist { get; private set; } = null!;

    internal ConfigEntry<bool> HighlightKappa { get; private set; } = null!;

    internal static SenseConfig Bind(ConfigFile config)
    {
        var cfg = new SenseConfig
        {
            ItemKey = config.Bind("Keys", "ItemKey", KeyCode.F, "Tap (or double-tap) to flash nearby loot."),
            ExfilKey = config.Bind("Keys", "ExfilKey", KeyCode.O, "Tap (or double-tap) to flash the exfiltration points."),
            RequireDoubleTap = config.Bind("Keys", "RequireDoubleTap", true, "Require two taps inside the window instead of a single press."),
            DoubleTapWindow = config.Bind(
                "Keys",
                "DoubleTapWindow",
                0.35f,
                new ConfigDescription("Seconds between the two taps to count as a double-tap.", new AcceptableValueRange<float>(0.1f, 1f))
            ),
            Radius = config.Bind(
                "Sense",
                "Radius",
                15f,
                new ConfigDescription("Loot scan radius in metres.", new AcceptableValueRange<float>(1f, 200f))
            ),
            Duration = config.Bind(
                "Sense",
                "Duration",
                8f,
                new ConfigDescription("How long a flash stays on screen, in seconds.", new AcceptableValueRange<float>(1f, 60f))
            ),
            FontSize = config.Bind(
                "Sense",
                "FontSize",
                13,
                new ConfigDescription("Label font size.", new AcceptableValueRange<int>(8, 32))
            ),
            ShowItems = config.Bind("Sense", "ShowItems", true, "Enable the loot flash (F)."),
            ShowExfils = config.Bind("Sense", "ShowExfils", true, "Enable the exfiltration flash (O)."),
            PriceColors = config.Bind("Sense", "PriceColors", true, "Colour loot labels by their flea price."),
            HighlightQuests = config.Bind("Sense", "HighlightQuests", true, "Give quest items a fixed highlight colour."),
            HighlightWishlist = config.Bind("Sense", "HighlightWishlist", true, "Give wishlisted items a fixed highlight colour."),
            HighlightKappa = config.Bind("Sense", "HighlightKappa", true, "Give kappa-required items a fixed highlight colour (needs kappa.txt next to the dll)."),
        };

        return cfg;
    }
}
