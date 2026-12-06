using System.Collections.Generic;
using SPTarkov.Server.Core.Models.Eft.Common;

namespace LootFlow;

// The loot data has no marker for "this spawn point is inside the Dorms marked room", only a
// position, so the rooms are identified by where they are.
internal static class RoomBoost
{
    internal static readonly KeyValuePair<string, double>[] MarkedRoomExtras =
    [
        new("619cbf9e0a7c3a1a2731940a", 1),
        new("59fb023c86f7746d0d4b423c", 2),
        new("590c60fc86f77412b13fddcf", 4),
        new("60b0f6c058e0b0481a09ad11", 6),
        new("619cbf7d23893217ec30b689", 1),
        new("59fafd4b86f7745ca07e1232", 3),
        new("5d235bb686f77443f4331278", 3),
        new("59fb042886f7746c5005a7b2", 2),
        new("5c0a840b86f7742ffa4f2482", 1),
        new("5b6d9ce188a4501afc1b2b25", 1),
    ];

    internal static bool IsMarkedRoom(Spawnpoint spawnpoint, string location)
    {
        if (spawnpoint.Template is not { } template)
        {
            return false;
        }

        var (x, y, z) = (template.Position.X, template.Position.Y, template.Position.Z);

        return location switch
        {
            "bigmap" => Inside(x, 180, 190, y, 5, 8, z, 180, 185),
            "rezervbase" => Inside(x, -125, -120, y, -15, -13, z, 25, 31)
                || Inside(x, -157, -150, y, -10, -7, z, 70, 76)
                || Inside(x, 189, 195, y, -7, -5, z, -230, -224),
            "tarkovstreets" => Inside(x, -134, -128, y, 8.5f, 12, z, 264, 276)
                || Inside(x, 184, 192, y, -1f, 1.5f, z, 223, 230),
            "lighthouse" => Inside(x, 318, 331, y, 4, 7, z, 481, 490),
            _ => false,
        };
    }

    internal static bool IsRefRoom(Spawnpoint spawnpoint, string location)
    {
        if (spawnpoint.Template is not { } template)
        {
            return false;
        }

        var (x, y, z) = (template.Position.X, template.Position.Y, template.Position.Z);

        return location switch
        {
            "woods" => Inside(x, -513, -509, y, 14, 19, z, -396, -387),
            "interchange" => Inside(x, -199, -192, y, 20, 25, z, -348, -343),
            "shoreline" => Inside(x, -238, -236, y, -42, -36, z, 190, 1200),
            "lighthouse" => Inside(x, -80, -74, y, 9, 13, z, -298, -288),
            _ => false,
        };
    }

    private static bool Inside(float x, float xLow, float xHigh, float y, float yLow, float yHigh, float z, float zLow, float zHigh)
    {
        return x > xLow && x < xHigh && y > yLow && y < yHigh && z > zLow && z < zHigh;
    }
}
