using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace BrighterInteriors;

/// <summary>
/// The plugin's whole configuration surface. The range is what makes ConfigurationManager draw a
/// slider rather than a text box; the value is read per draw call, so it applies immediately.
/// </summary>
internal static class InteriorShadow
{
    private static ManualLogSource _log = null!;

    /// <summary>1 keeps the game's own interior shadow, 0 removes it entirely.</summary>
    internal static ConfigEntry<float>? Opacity { get; private set; }

    internal static void Enable(ConfigFile config, ManualLogSource log)
    {
        _log = log;
        Opacity = config.Bind(
            "InteriorShadow",
            "Opacity",
            0.35f,
            new ConfigDescription(
                "Interior shadow strength. 1 is the game's own value, 0 removes interior shadows entirely.",
                new AcceptableValueRange<float>(0f, 1f)
            )
        );
    }

    internal static void Log(string message) => _log.LogInfo(message);

    internal static void LogError(string message) => _log.LogError(message);

    internal static float OpacityValue => Math.Clamp(Opacity?.Value ?? 1f, 0f, 1f);
}
