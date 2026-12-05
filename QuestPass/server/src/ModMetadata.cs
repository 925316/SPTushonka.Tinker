using System.Collections.Generic;
using SemanticVersioning;
using SPTarkov.Server.Core.Models.Spt.Mod;

namespace QuestPass.Server;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.sp.bela.questpass";
    public string Name { get; init; } = "QuestPass";
    public string Author { get; init; } = "Bela";
    public List<string>? Contributors { get; init; }
    public Version Version { get; init; } = new("0.1.0");
    public Range SptVersion { get; init; } = new("~5.0.0");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, Range>? ModDependencies { get; init; }
    public string? Url { get; init; } = "https://github.com/925316/SPTushonka.Tinker";
    public string License { get; init; } = "AGPL-3.0";
    public bool HasPrepatcher { get; init; } = false;
}
