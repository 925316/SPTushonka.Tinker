using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace BrighterInteriors;

[BepInPlugin(Guid, "Brighter Interiors", Version)]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "com.sp.bela.brighterinteriors";
    public const string Version = "1.0.0";

    public override void Load()
    {
        InteriorShadow.Enable(Config, Log);
        LightPath.Install(new Harmony(Guid), out int patched);
        Log.LogInfo($"BrighterInteriors {Version} loaded, {patched} interior shadow hook(s) installed");
    }
}
