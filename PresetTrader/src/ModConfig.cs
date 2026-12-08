namespace PresetTrader;

public class ModConfig
{
    public WeaponPresetsConfig BuiltInWeaponPresets { get; set; } = new();

    public KeyPacksConfig KeyPacks { get; set; } = new();

    public GunsmithPresetsConfig GunsmithPresets { get; set; } = new();
}

public class WeaponPresetsConfig
{
    public bool Enabled { get; set; } = false;
}

public class KeyPacksConfig
{
    public bool Enabled { get; set; } = false;
}

public class GunsmithPresetsConfig
{
    public bool Enabled { get; set; } = true;
}
