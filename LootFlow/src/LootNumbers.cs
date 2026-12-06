using System.Collections.Generic;

namespace LootFlow;

// The pack ships no config on purpose, so a number changed here is a rebuild.
internal static class LootNumbers
{
    internal const double LooseLootMultiplier = 7.5;
    internal const double StaticLootMultiplier = 2;

    // The preset only names these maps; every other location keeps SPT's 1.0.
    internal static readonly string[] Maps =
    [
        "bigmap",
        "factory4_day",
        "factory4_night",
        "woods",
        "interchange",
        "laboratory",
        "rezervbase",
        "shoreline",
        "tarkovstreets",
        "lighthouse",
        "sandbox",
        "sandbox_high",
        "labyrinth",
    ];

    internal const double GraphicsCardBoost = 2;
    internal const string GraphicsCardTpl = "57347ca924597744596b4e71";

    internal const double WeaponPoolMultiplier = 0.2;
    internal const string WeaponGroupTpl = "5422acb9af1c889c16000029";

    internal const double JewelryPoolMultiplier = 0.1;
    internal const string JewelryGroupTpl = "57864a3d24597754843f8721";

    internal static readonly KeyValuePair<string, double>[] PriceCorrection =
    [
        new("5c0a840b86f7742ffa4f2482", 15_000_000),
        new("59fb023c86f7746d0d4b423c", 7_000_000),
        new("64d4b23dc1b37504b41ac2b6", 1_000_000),
    ];

    // Hideout keys kept out of spawned containers, or the Ref rooms stop being worth opening.
    internal static readonly HashSet<string> WithheldKeys =
    [
        "664d3db6db5dea2bad286955",
        "664d3dd590294949fe2d81b7",
        "664d3ddfdda2e85aca370d75",
        "664d3de85f2355673b09aed5",
    ];

    private static readonly Dictionary<string, (int? Keys, int? Keycards)> ContainerLimits = new()
    {
        ["60b0f6c058e0b0481a09ad11"] = (null, 0),
        ["5783c43d2459774bbe137486"] = (null, 0),
        ["619cbf9e0a7c3a1a2731940a"] = (null, 2),
        ["590c60fc86f77412b13fddcf"] = (3, 1),
        ["5d235bb686f77443f4331278"] = (3, 1),
        ["59fafd4b86f7745ca07e1232"] = (5, null),
        ["62a09d3bcf4a99369e262447"] = (2, null),
        ["67d3ed3271c17ff82e0a5b0b"] = (5, 2),
    };

    internal static (int? Keys, int? Keycards) LimitFor(string containerTpl)
    {
        return ContainerLimits.TryGetValue(containerTpl, out var limit) ? limit : (null, null);
    }

    // A case inside a case inside a case is as deep as this goes.
    internal const int MaxContainerDepth = 3;
    internal const int MaxFillAttempts = 128;
}
