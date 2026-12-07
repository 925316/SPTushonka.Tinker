using System.Collections.Generic;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace MapAccess;

internal static class MapVisibility
{
    // Suburbs, Town, Private Area (no scene, no spawns, no exits), Lighthouse2 and Laboratory_dark
    // (level variants of maps that already have a button), Develop (Arena) and Factory_event /
    // Laboratory_event (duplicates of live maps) stay out: revealing them gives a button that leads
    // nowhere.
    private static readonly Reveal[] Hidden =
    [
        // The keycard and the 900s main exit timer are left alone.
        new("labyrinth", false),

        // The entry key is left alone.
        new("icebreaker", false),
    ];

    internal static IReadOnlyList<string> RevealedIds { get; private set; } = [];

    internal static void Apply(LocationTable table)
    {
        var ids = new List<string>(Hidden.Length);

        foreach (var reveal in Hidden)
        {
            var location = table.GetLocation(reveal.Key)?.Base;
            if (location is null)
            {
                continue;
            }

            RevealLocation(location);

            if (reveal.OpenExits)
            {
                OpenExits(location);
            }

            ids.Add(location.Id);
        }

        if (EnableTerminal(table))
        {
            ids.Add(table.GetLocation("terminal_ui")!.Base.Id);
        }

        RevealedIds = ids;
    }

    // The map screen cannot tell the two Terminal entries apart: both are named Terminal at
    // IconX/IconY 280/160, and the enabled one is the locked stub, so the player only ever gets a
    // "port" button with a lock icon. The fix is to make the stub the playable entry and keep the
    // real one disabled.
    private static bool EnableTerminal(LocationTable table)
    {
        var terminal = table.GetLocation("terminal");
        var terminalUi = table.GetLocation("terminal_ui");
        if (terminal is null || terminalUi is null)
        {
            return false;
        }

        terminal.Base.Enabled = false;

        var entry = terminalUi.Base;
        entry.Enabled = true;
        entry.Locked = false;
        entry.Id = terminal.Base.Id;
        entry.ForceOnlineRaidInPVE = false;

        // The stub ships base.json only, so raid start would throw on the null loot pools.
        terminalUi.LooseLoot = terminal.LooseLoot;
        terminalUi.StaticLoot = terminal.StaticLoot;
        terminalUi.StaticContainers = terminal.StaticContainers;
        terminalUi.StaticAmmo = terminal.StaticAmmo;
        terminalUi.Statics = terminal.Statics;

        OpenExits(entry);
        return true;
    }

    private static void RevealLocation(LocationBase location)
    {
        location.Enabled = true;
        location.Locked = false;
        location.LockedByQuest = false;
        location.HiddenWhenLockedByQuest = false;

        // This flag makes the client refuse an offline raid. SPT clears it for every map during post
        // db load; repeating it here keeps the pack independent of that pass running first.
        location.ForceOnlineRaidInPVE = false;
    }

    private static void OpenExits(LocationBase location)
    {
        if (location.Exits is null)
        {
            return;
        }

        foreach (var exit in location.Exits)
        {
            exit.Chance = 100;
            exit.ChancePVE = 100;
        }
    }

    private sealed record Reveal(string Key, bool OpenExits);
}
