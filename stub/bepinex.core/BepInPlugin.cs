namespace BepInEx;

/// <summary>
/// Shape of BepInEx.BepInPlugin: BepInEx reads this attribute off the plugin type and
/// takes the three constructor arguments. Only the signature has to match.
/// </summary>
[System.AttributeUsage(System.AttributeTargets.Class)]
public class BepInPlugin : System.Attribute
{
    public string GUID { get; }
    public string Name { get; }
    public string Version { get; }

    public BepInPlugin(string GUID, string Name, string Version)
    {
        this.GUID = GUID;
        this.Name = Name;
        this.Version = Version;
    }
}
