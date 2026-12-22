using System;
using System.Collections.Generic;
using System.Reflection;

namespace HarmonyLib;

public partial class Harmony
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
}

public partial class HarmonyMethod
{
    public HarmonyMethod(MethodInfo method)
    {
    }
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public partial class HarmonyPatch : Attribute
{
    public HarmonyPatch()
    {
    }

    public HarmonyPatch(Type declaringType, string methodName)
    {
    }
}

[AttributeUsage(AttributeTargets.Method)]
public partial class HarmonyPrefix : Attribute
{
}

[AttributeUsage(AttributeTargets.Method)]
public partial class HarmonyPostfix : Attribute
{
}

