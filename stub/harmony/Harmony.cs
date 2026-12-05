using System;
using System.Collections.Generic;
using System.Reflection;

namespace HarmonyLib;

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
