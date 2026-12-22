namespace BepInEx.Configuration;

public partial class ConfigFile
{
    public ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string description)
    {
        return new ConfigEntry<T>();
    }

    public ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, ConfigDescription configDescription)
    {
        return new ConfigEntry<T>();
    }
}

public partial class ConfigEntry<T> : ConfigEntryBase
{
    public T Value { get; set; } = default!;
}

