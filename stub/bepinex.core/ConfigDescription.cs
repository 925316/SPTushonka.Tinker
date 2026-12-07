namespace BepInEx.Configuration;

/// <summary>
/// Only here so the plugin can pass a range to ConfigFile.Bind: the configuration manager
/// renders a slider for a float entry only when its description carries an AcceptableValueRange.
/// </summary>
public class ConfigDescription
{
    public ConfigDescription(string description, AcceptableValueBase acceptableValues = null!, params object[] tags)
    {
    }
}

public abstract class AcceptableValueBase
{
}

public class AcceptableValueRange<T> : AcceptableValueBase
{
    public AcceptableValueRange(T minValue, T maxValue)
    {
    }
}
