namespace BepInEx.Unity.IL2CPP;

public abstract partial class BasePlugin
{
    public BepInEx.Logging.ManualLogSource Log { get; } = new();

    public BepInEx.Configuration.ConfigFile Config { get; } = new();

    public abstract void Load();

    public virtual bool Unload()
    {
        return true;
    }
}

