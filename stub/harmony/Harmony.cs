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

    public MethodInfo Patch(
        MethodBase original,
        HarmonyMethod prefix = null,
        HarmonyMethod postfix = null,
        HarmonyMethod transpiler = null,
        HarmonyMethod finalizer = null,
        HarmonyMethod ilmanipulator = null)
    {
        return null!;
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

public class HarmonyMethod
{
    public HarmonyMethod()
    {
    }

    public HarmonyMethod(MethodInfo method)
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
