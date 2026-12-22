namespace BepInEx.Logging;

/// <summary>
/// Only the object overloads exist in the real type; a string overload would compile and
/// then fail to bind.
/// </summary>
public partial class ManualLogSource
{
    public void LogInfo(object data) { }

    public void LogError(object data) { }

    public void LogWarning(object data) { }
}

