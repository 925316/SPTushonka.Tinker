using System.Linq;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace QuestPass.Client;

[BepInPlugin(Guid, "QuestPass Client", Version)]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "com.sp.bela.questpass.client";
    public const string Version = "0.1.0";

    private Harmony? _harmony;

    public override void Load()
    {
        _harmony = new Harmony(Guid);
        RegisterPatches(_harmony);
        Log.LogInfo($"QuestPass {Version} loaded, {_harmony.GetPatchedMethods().Count()} patch target(s)");
    }

    public override bool Unload()
    {
        _harmony?.UnpatchSelf();
        return true;
    }

    /// <summary>
    /// Applies every feature. Each feature owns its config section, so one can be turned
    /// off in the BepInEx config without rebuilding.
    /// </summary>
    private void RegisterPatches(Harmony harmony)
    {
        QuestSkip.Enable(harmony, Config, Log);
    }}
