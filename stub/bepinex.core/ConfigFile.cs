namespace BepInEx.Configuration;

/// <summary>
/// Shape of BepInEx.Configuration.ConfigFile, limited to <see cref="Bind{T}"/>.
/// </summary>
public class ConfigFile
{
    public ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string description)
    {
        return new ConfigEntry<T>();
    }
}

/// <summary>
/// Shape of BepInEx.Configuration.ConfigEntry&lt;T&gt;: BepInEx fills the real value at
/// load time, the plugin only reads <see cref="Value"/>.
/// </summary>
public class ConfigEntry<T>
{
    public T Value { get; set; } = default!;
}
