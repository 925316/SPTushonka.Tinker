using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;

namespace ItemSense;

/// <summary>
/// Kappa-required template ids. The client has no Kappa list of its own, so this is read from an
/// optional <c>kappa.txt</c> sitting next to the dll (one template id per line, # comments allowed).
/// Missing file simply means the Kappa highlight is off.
/// </summary>
internal static class KappaBook
{
    private static readonly HashSet<string> Ids = new(StringComparer.Ordinal);

    internal static void Load(ManualLogSource log)
    {
        try
        {
            string? dir = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
            if (string.IsNullOrEmpty(dir))
            {
                return;
            }

            string file = Path.Combine(dir, "kappa.txt");
            if (!File.Exists(file))
            {
                return;
            }

            foreach (string raw in File.ReadAllLines(file))
            {
                string line = raw.Trim();
                if (line.Length > 0 && !line.StartsWith("#", StringComparison.Ordinal))
                {
                    Ids.Add(line);
                }
            }

            log.LogInfo($"ItemSense: loaded {Ids.Count} kappa template id(s)");
        }
        catch (Exception ex)
        {
            log.LogWarning($"ItemSense: kappa.txt failed to load: {ex.Message}");
        }
    }

    internal static bool Contains(string? templateId)
    {
        return templateId != null && Ids.Count > 0 && Ids.Contains(templateId);
    }
}
