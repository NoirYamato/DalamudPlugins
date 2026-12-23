using System.Collections.Generic;

namespace AnoMech.Scenarios;

// Menu entries whose FullName has changed, so that what a player kept under the old name follows the entry. A renamed
// entry is the same scenario, so its kept setup moves with it; an entry folded into a whole-phase one takes only the last
// pick there, since its settings are another scenario's.
internal static class ScenarioRenames
{
    private const string Top = "The Omega Protocol — ";
    private const string Umad = "Dancing Mad — ";
    private const string Dsr = "Dragonsong's Reprise — ";

    internal static readonly IReadOnlyDictionary<string, string> Renamed = new Dictionary<string, string>
    {
        [Top + "P6 Gauntlet"] = Top + "P6 Alpha Omega",
    };

    internal static readonly IReadOnlyDictionary<string, string> FoldedInto = new Dictionary<string, string>
    {
        [Top + "P2 Party Synergy"] = Top + "P2 Omega-M and Omega-F",
        [Top + "P3 Intermission"] = Top + "P3 Omega Reconfigured",
        [Top + "P3 Hello World"] = Top + "P3 Omega Reconfigured",
        [Top + "P3 Monitors"] = Top + "P3 Omega Reconfigured",
        [Top + "P5 Delta"] = Top + "P5 Run: Dynamis",
        [Top + "P5 Sigma"] = Top + "P5 Run: Dynamis",
        [Top + "P5 Omega"] = Top + "P5 Run: Dynamis",
        [Umad + "P1 Tele-trouncing"] = Umad + "P1 Kefka",
        [Umad + "P2 Forsaken"] = Umad + "P2 Forsaken Kefka",
        [Umad + "P3 Limit Cut"] = Umad + "P3 Exdeath and Chaos",
        [Umad + "P3 Black Hole"] = Umad + "P3 Exdeath and Chaos",
        [Umad + "P5 Flood"] = Umad + "P5 Ultima Kefka",
        [Umad + "P5 Celestriad"] = Umad + "P5 Ultima Kefka",
        [Umad + "P5 Exaflares"] = Umad + "P5 Ultima Kefka",
        [Umad + "P5 Forsaken Null"] = Umad + "P5 Ultima Kefka",
        [Dsr + "P5 Wrath of the Heavens"] = Dsr + "P5 King Thordan II",
        [Dsr + "P5 Death of the Heavens"] = Dsr + "P5 King Thordan II",
        [Dsr + "P6 Wroth Flames"] = Dsr + "P6 Nidhogg and Hraesvelgr",
        [Dsr + "P7 Exaflare's Edge"] = Dsr + "P7 Dragon-king Thordan",
    };

    // The entry a last pick saved under `fullName` now names.
    public static string Pick(string fullName)
        => fullName is null ? fullName! : Renamed.GetValueOrDefault(fullName) ?? FoldedInto.GetValueOrDefault(fullName) ?? fullName;

    // Moves each setup kept under an old name to the new one, unless one is kept there already. True when any moved.
    public static bool MoveKeptSetups<T>(Dictionary<string, T> kept)
    {
        var moved = false;
        foreach (var (from, to) in Renamed)
        {
            if (!kept.Remove(from, out var setup)) continue;
            kept.TryAdd(to, setup);
            moved = true;
        }
        return moved;
    }
}
