using System;
using System.Collections.Generic;
using System.Reflection;

namespace HarmonyLib;

/// <summary>
/// Shape of HarmonyLib.Harmony. Patching happens in the real library, so every method
/// here only has to bind and compile.
/// </summary>
public class Harmony : IDisposable
{
    public string Id { get; }

    public Harmony(string id)
    {
        Id = id;
    }

    public void PatchAll()
    {
    }

    public void PatchAll(Type type)
    {
    }

    public IEnumerable<MethodBase> GetPatchedMethods()
    {
        return Array.Empty<MethodBase>();
    }

    public void UnpatchSelf()
    {
    }

    public void Dispose()
    {
    }
}

/// <summary>
/// Shape of HarmonyLib.HarmonyPatch and its patch-kind attributes. Harmony reads them
/// via reflection; only the constructor signatures used by the plugin are needed.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class HarmonyPatch : Attribute
{
    public HarmonyPatch()
    {
    }

    public HarmonyPatch(Type declaringType, string methodName)
    {
    }

    public HarmonyPatch(string methodName)
    {
    }
}

[AttributeUsage(AttributeTargets.Method)]
public class HarmonyPrefix : Attribute
{
}

[AttributeUsage(AttributeTargets.Method)]
public class HarmonyPostfix : Attribute
{
}

[AttributeUsage(AttributeTargets.Method)]
public class HarmonyTranspiler : Attribute
{
}

[AttributeUsage(AttributeTargets.Method)]
public class HarmonyFinalizer : Attribute
{
}
