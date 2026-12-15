using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ucob.P2Nael;

public enum UcobP2Thunder { First, Second, Third, Fourth }

// A Doom's round and timer, the shortest first in each round.
public enum UcobP2Doom { FirstSix, FirstTen, SecondSix, SecondTen, SecondSixteen, ThirdSix, ThirdTen, ThirdSixteen }

public enum UcobP2Fire { First, Second, Third, Fourth, None }

public enum UcobP2DiveMarker { First, Second, Third, None }

// Each quote's line: A its first, B its second (UcobQuotes pairs them).
public enum UcobP2QuoteLine { A, B }

// The rim spots the dragons take, clockwise from north; none set leaves the pattern to the run.
[System.Flags]
public enum UcobP2RimSpots { Random = 0, N = 1, NE = 2, E = 4, SE = 8, S = 16, SW = 32, W = 64, NW = 128 }

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a roll to the run.
public sealed class UcobP2NaelStateOverrides
{
    public UcobP2QuoteLine? Quote1 { get; set; }
    public UcobP2QuoteLine? Quote2 { get; set; }
    public UcobP2QuoteLine? Quote3 { get; set; }
    public UcobP2QuoteLine? Quote4 { get; set; }

    // Where the run starts; null plays the whole phase from Heavensfall.
    public UcobP2NaelPart? StartFrom { get; set; }

    // Five spots, or none for a random pattern.
    public UcobP2RimSpots Dragons { get; set; }

    public PerRoleSetting<UcobP2Thunder> Thunder { get; set; } = new();
    public PerRoleSetting<UcobP2Doom> Doom { get; set; } = new();
    public PerRoleSetting<UcobP2Fire> Fire { get; set; } = new();
    public PerRoleSetting<UcobP2DiveMarker> DiveMarker { get; set; } = new();

    // Which rim spot (0 north, clockwise by 45°) each dragon flies to.
    internal IReadOnlyDictionary<UcobDragon, int>? DragonsPin { get; set; }

    internal IReadOnlyList<IReadOnlyList<PartyRole>>? MeteorStreams { get; set; }
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? Thunders { get; set; }

    // Each round's Dooms, the shortest timer first.
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? Dooms { get; set; }

    // Four different players, in the order the Fires land.
    internal IReadOnlyList<PartyRole>? Fires { get; set; }

    // Each sequence's Iceballs, in the order they land.
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? Ices { get; set; }

    internal IReadOnlyList<PartyRole>? Wings { get; set; }
    internal IReadOnlyList<PartyRole>? Beams { get; set; }
    internal PartyRole? RavenDive { get; set; }
    internal IReadOnlyList<PartyRole>? DiveMarkers { get; set; }
    internal IReadOnlyList<bool>? ConesOffset { get; set; }

    internal UcobP2QuoteLine? Quote(int quote) => quote switch { 0 => Quote1, 1 => Quote2, 2 => Quote3, _ => Quote4 };

    internal void SetQuote(int quote, UcobP2QuoteLine? line)
    {
        switch (quote)
        {
            case 0: Quote1 = line; break;
            case 1: Quote2 = line; break;
            case 2: Quote3 = line; break;
            default: Quote4 = line; break;
        }
    }

    internal static bool Ticked(UcobP2RimSpots spots, int spot) => spots.HasFlag((UcobP2RimSpots)(1 << spot));

    internal IReadOnlyList<int> TickedDragonSpots()
        => Enumerable.Range(0, UcobP2NaelState.RimSpots).Where(spot => Ticked(Dragons, spot)).ToList();

    internal IReadOnlyList<int>? PickedDragonSpots() => TickedDragonSpots() is { Count: UcobP2NaelState.Dragons } picked ? picked : null;

    // Five dragons fly, so a pattern needs five spots. The per-seat rows can only clash with several seats set.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        var ticked = TickedDragonSpots().Count;
        if (ticked != 0 && ticked != UcobP2NaelState.Dragons)
            conflicts.Add($"{ticked} dragon spots are ticked, but five dragons fly: tick five, or none for a random pattern.");
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var thunder in System.Enum.GetValues<UcobP2Thunder>())
            conflicts.AtMost(2, Seats(Thunder, thunder), $"the {Ordinal((int)thunder)} Thunder");
        foreach (var doom in System.Enum.GetValues<UcobP2Doom>())
            conflicts.AtMost(1, Seats(Doom, doom), $"the {DoomLabel(doom)} Doom");
        foreach (var fire in System.Enum.GetValues<UcobP2Fire>().Where(fire => fire != UcobP2Fire.None))
            conflicts.AtMost(1, Seats(Fire, fire), $"the {Ordinal((int)fire)} Fire");
        conflicts.AtLeast(UcobP2NaelState.Fireballs, Seats(Fire, UcobP2Fire.None), PerRole.All.Length, "a Fire");
        foreach (var marker in System.Enum.GetValues<UcobP2DiveMarker>().Where(marker => marker != UcobP2DiveMarker.None))
            conflicts.AtMost(1, Seats(DiveMarker, marker), $"the {Ordinal((int)marker)} dive marker");
        return conflicts;
    }

    private static List<PartyRole> Seats<T>(PerRoleSetting<T> setting, T value) where T : struct
        => PerRole.All.Where(seat => setting[seat] is { } picked && EqualityComparer<T>.Default.Equals(picked, value)).ToList();

    private static string Ordinal(int index) => index switch { 0 => "first", 1 => "second", 2 => "third", _ => "fourth" };

    public static string DoomLabel(UcobP2Doom doom) => doom switch
    {
        UcobP2Doom.FirstSix => "first round's 6 s", UcobP2Doom.FirstTen => "first round's 10 s",
        UcobP2Doom.SecondSix => "second round's 6 s", UcobP2Doom.SecondTen => "second round's 10 s", UcobP2Doom.SecondSixteen => "second round's 16 s",
        UcobP2Doom.ThirdSix => "third round's 6 s", UcobP2Doom.ThirdTen => "third round's 10 s", _ => "third round's 16 s",
    };
}
