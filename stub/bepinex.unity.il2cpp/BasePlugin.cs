namespace BepInEx.Unity.IL2CPP;

/// <summary>
/// Shape of BepInEx.Unity.IL2CPP.BasePlugin. BepInEx instantiates this type, supplies
/// <see cref="Log"/> and <see cref="Config"/>, then calls <see cref="Load"/>.
/// </summary>
public abstract class BasePlugin
{
    public BepInEx.Logging.ManualLogSource Log { get; } = new();

    public BepInEx.Configuration.ConfigFile Config { get; } = new();

    public abstract void Load();

    public virtual bool Unload()
    {
        return true;
    }
}
