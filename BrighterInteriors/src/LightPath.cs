using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace BrighterInteriors;

/// <summary>
/// The fake interior shadow in EFT 1.3.5 is drawn by
/// <c>StencilShadowsRenderer.DrawStencilShadow</c>, which reads <c>StencilShadow.Ambient</c> once per
/// shadow per frame. The legacy <c>AmbientLight</c> that the upstream mod patches is uninitialised in
/// this build, so its draw method is never called - do not move this back there.
/// </summary>
/// <remarks>
/// The renderer is looked up by name at load time, so a namespace change surfaces as one log line
/// instead of a type-load failure.
/// </remarks>
internal static class LightPath
{
    private const string RendererFullName = "RenderStackStructure.StencilShadowsStructure.StencilShadowsRenderer";
    private const string RendererShortName = "StencilShadowsRenderer";

    private const string ShadowDraw = "DrawStencilShadow";

    private static readonly Dictionary<IntPtr, ShadowRecord> Shadows = new();

    private static PropertyInfo? _ambient;

    private static bool _ambientQueried;

    private static bool _ambientReported;

    private static bool _missingReported;

    internal static void Install(Harmony harmony, out int patched)
    {
        patched = 0;

        var renderer = FindRenderer();
        if (renderer == null)
        {
            InteriorShadow.LogError(
                $"InteriorShadow: {RendererFullName} not found in any loaded assembly, nothing patched"
            );
            return;
        }

        InteriorShadow.Log($"InteriorShadow: renderer {renderer.FullName} from {renderer.Assembly.GetName().Name}");

        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var installed = new List<string>();

        foreach (var method in Methods(renderer, flags))
        {
            if (method.Name != ShadowDraw)
            {
                continue;
            }

            var parameters = method.GetParameters();
            if (parameters.Length == 0)
            {
                continue;
            }

            var (prefix, style) = ChoosePrefix(parameters[0]);
            try
            {
                harmony.Patch(method, prefix: prefix);
                patched++;
                installed.Add($"{method.Name}({ParameterList(parameters)}) via {style}");
            }
            catch (Exception e)
            {
                InteriorShadow.LogError(
                    $"InteriorShadow: patch {method.Name} failed: {e.GetType().Name}: {e.Message}"
                );
            }
        }

        InteriorShadow.Log(
            patched > 0
                ? $"InteriorShadow: patched {string.Join("; ", installed)}"
                : "InteriorShadow: no draw method matched, nothing patched"
        );
    }

    /// <summary>
    /// Binds the first parameter by name. <c>__args</c> is the positional fallback for a future
    /// rename; which route won is logged, because a prefix that binds nothing fails silently.
    /// </summary>
    private static (HarmonyMethod Prefix, string Style) ChoosePrefix(ParameterInfo first)
    {
        if (first.Name == "ss")
        {
            return (PrefixOf(nameof(ShadowNamed)), "name:ss");
        }

        return (PrefixOf(nameof(ShadowArgs)), $"__args (first is '{first.Name}')");
    }

    private static IEnumerable<MethodInfo> Methods(Type type, BindingFlags flags)
    {
        try
        {
            return type.GetMethods(flags);
        }
        catch (Exception e)
        {
            InteriorShadow.LogError($"InteriorShadow: GetMethods failed: {e.GetType().Name}: {e.Message}");
            return Array.Empty<MethodInfo>();
        }
    }

    private static Type? FindRenderer()
    {
        // Cheap when the type is already loaded; the sweep below only runs when it is not.
        var direct = Type.GetType($"{RendererFullName}, RenderStack", throwOnError: false);
        if (direct != null)
        {
            return direct;
        }

        Type? byShortName = null;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            foreach (var type in TypesOf(assembly))
            {
                if (type.FullName == RendererFullName)
                {
                    return type;
                }

                if (byShortName == null && type.Name == RendererShortName)
                {
                    byShortName = type;
                }
            }
        }

        if (byShortName != null)
        {
            InteriorShadow.Log($"InteriorShadow: matched renderer by short name: {byShortName.FullName}");
        }

        return byShortName;
    }

    /// <summary>
    /// <c>Assembly.GetTypes</c> throws as soon as one type fails to load, which happens in the
    /// interop assemblies, so the partial list from the exception is used instead.
    /// </summary>
    private static List<Type> TypesOf(Assembly assembly)
    {
        try
        {
            return new List<Type>(assembly.GetTypes());
        }
        catch (ReflectionTypeLoadException e)
        {
            var partial = new List<Type>();
            if (e.Types != null)
            {
                foreach (var type in e.Types)
                {
                    if (type != null)
                    {
                        partial.Add(type);
                    }
                }
            }

            return partial;
        }
        catch
        {
            return new List<Type>();
        }
    }

    private static HarmonyMethod PrefixOf(string name)
    {
        var method = typeof(LightPath).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
        if (method == null)
        {
            throw new MissingMethodException(typeof(LightPath).FullName, name);
        }

        return new HarmonyMethod(method);
    }

    private static string ParameterList(ParameterInfo[] parameters)
    {
        var parts = new string[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
        {
            parts[i] = parameters[i].ParameterType.Name;
        }

        return string.Join(", ", parts);
    }

    private static void ShadowNamed(object ss) => ApplyShadow(ss);

    private static void ShadowArgs(object[] __args) => ApplyShadow(First(__args));

    /// <summary>Runs immediately before the renderer reads <c>ss.Ambient</c>.</summary>
    private static void ApplyShadow(object? shadow)
    {
        if (shadow == null)
        {
            return;
        }

        var opacity = InteriorShadow.OpacityValue;

        var property = AmbientOf(shadow);
        if (property == null)
        {
            return;
        }

        try
        {
            var key = Key(shadow);
            var current = (Color)property.GetValue(shadow)!;

            if (!Shadows.TryGetValue(key, out var record))
            {
                record = new ShadowRecord(current);
                Shadows[key] = record;

                if (!_ambientReported)
                {
                    _ambientReported = true;
                    InteriorShadow.Log($"InteriorShadow: first shadow ambient={Format(current)}");
                }
            }
            else if (!Same(current, record.Written))
            {
                // Not the value this hook left behind, so the game re-derived it (or the pointer was
                // recycled by another instance). That value becomes the new baseline.
                record = new ShadowRecord(current);
                Shadows[key] = record;
            }

            // Multiplied from the baseline rather than from the current value: scaling what is
            // already there would compound every frame.
            var target = record.Original * opacity;
            if (Same(current, target))
            {
                return;
            }

            property.SetValue(shadow, target);
            record.Written = target;
        }
        catch (Exception e)
        {
            InteriorShadow.LogError($"InteriorShadow: shadow write failed: {e.GetType().Name}: {e.Message}");
        }
    }

    private static object? First(object[]? args)
    {
        if (args != null && args.Length > 0)
        {
            return args[0];
        }

        if (!_missingReported)
        {
            _missingReported = true;
            InteriorShadow.LogError("InteriorShadow: draw hook received no arguments");
        }

        return null;
    }

    private static IntPtr Key(object instance)
    {
        return instance is Il2CppObjectBase il2cpp ? il2cpp.Pointer : IntPtr.Zero;
    }

    private static PropertyInfo? AmbientOf(object shadow)
    {
        if (_ambientQueried)
        {
            return _ambient;
        }

        _ambientQueried = true;
        _ambient = shadow.GetType().GetProperty("Ambient", BindingFlags.Instance | BindingFlags.Public);
        if (_ambient == null)
        {
            InteriorShadow.LogError($"InteriorShadow: {shadow.GetType().FullName} has no Ambient property");
        }

        return _ambient;
    }

    private static bool Same(Color a, Color b)
    {
        return a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
    }

    private static string Format(Color color)
    {
        return $"{color.r:0.###},{color.g:0.###},{color.b:0.###},{color.a:0.###}";
    }

    private sealed class ShadowRecord
    {
        internal ShadowRecord(Color original)
        {
            Original = original;
            Written = original;
        }

        internal Color Original { get; }

        /// <summary>What this hook left on the object, so a foreign write is detectable.</summary>
        internal Color Written { get; set; }
    }
}
