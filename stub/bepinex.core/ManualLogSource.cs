namespace BepInEx.Logging;

/// <summary>
/// Shape of BepInEx.Logging.ManualLogSource. Only the <c>object</c> overloads are
/// declared: the real type has no <c>string</c> overload, so declaring one would compile
/// here and fail to bind at runtime. Interpolated strings therefore box through
/// <c>object</c>, which is slower but binds.
/// </summary>
public class ManualLogSource
{
    public void LogInfo(object data) { }

    public void LogError(object data) { }

    public void LogWarning(object data) { }

    public void LogMessage(object data) { }

    public void LogDebug(object data) { }
}
