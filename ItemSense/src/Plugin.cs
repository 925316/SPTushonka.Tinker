using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace ItemSense;

[BepInPlugin(Guid, "Item Sense", Version)]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "com.sp.bela.itemsense";
    public const string Version = "0.1.0";

    public override void Load()
    {
        SenseConfig config = SenseConfig.Bind(Config);
        SenseRuntime.Initialize(config, Log);

        // A managed MonoBehaviour must be registered with the il2cpp domain before it can be
        // attached to a GameObject. The component itself is only a message forwarder.
        ClassInjector.RegisterTypeInIl2Cpp<SenseController>();

        var host = new GameObject("ItemSense");
        Object.DontDestroyOnLoad(host);
        host.AddComponent<SenseController>();

        Log.LogInfo($"ItemSense {Version} loaded - double-tap F: loot, double-tap O: exfils");
    }
}
