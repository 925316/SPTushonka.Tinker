using System.Linq;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace QuickSell.Client;

[BepInPlugin(Guid, "QuickSell Client", Version)]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "com.sp.bela.quicksell.client";
    public const string Version = "0.2.1";

    private Harmony? _harmony;

    public override void Load()
    {
        _harmony = new Harmony(Guid);
        QuickSellClient.Enable(_harmony, Config, Log);
        Log.LogInfo($"QuickSell {Version} loaded, {_harmony.GetPatchedMethods().Count()} patch target(s)");
    }

    public override bool Unload()
    {
        _harmony?.UnpatchSelf();
        return true;
    }
}
