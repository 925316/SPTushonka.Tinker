namespace BepInEx.Configuration;

/// <summary>
/// Only here so the plugin can pass a range to ConfigFile.Bind: the configuration manager
/// renders a slider for a float entry only when its description carries an AcceptableValueRange.
/// </summary>
public partial class ConfigDescription
{
    public ConfigDescription(string description, AcceptableValueBase acceptableValues = null!, params object[] tags)
    {
    }
}

public abstract partial class AcceptableValueBase
{
}

public partial class AcceptableValueRange<T> : AcceptableValueBase
{
    public AcceptableValueRange(T minValue, T maxValue)
    {
    }
}

