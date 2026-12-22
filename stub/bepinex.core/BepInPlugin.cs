namespace BepInEx;

[System.AttributeUsage(System.AttributeTargets.Class)]
public partial class BepInPlugin : System.Attribute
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

