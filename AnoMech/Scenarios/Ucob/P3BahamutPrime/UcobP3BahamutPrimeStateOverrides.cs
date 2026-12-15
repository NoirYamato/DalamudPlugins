using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

// A rim spot, 0 north and clockwise by 45 degrees.
public enum UcobP3Compass { N, NE, E, SE, S, SW, W, NW }

// Whether a seat takes a marker, a tether or a mechanic's part.
public enum UcobP3Mark { Marked, NotMarked }

// Nael's Fellruin quote: which of Raven Dive and Lunar Dynamo comes first.
public enum UcobP3FellruinQuote { RavenDiveFirst, DynamoFirst }

public enum UcobP3Boss { Bahamut, Nael, Twintania }

// Which way Heavensfall's Thermionic Burst pairs turn.
public enum UcobP3Turn { Clockwise, CounterClockwise }

// Who stands on a Grand Octet rim spot.
public enum UcobP3Flier { Bahamut, Nael, Twintania, Firehorn, Iceclaw, Thunderwing, TailOfDarkness, FangOfLight }

// A Grand Octet dive marker, in the order they come.
public enum UcobP3OctetDive { Nael, FirstDragon, SecondDragon, ThirdDragon, FourthDragon, FifthDragon, Bahamut, Twintania }

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a roll to the run.
public sealed class UcobP3BahamutPrimeStateOverrides
{
    // Where the run starts; null plays the whole phase from Seventh Umbral Era.
    public UcobP3BahamutPrimePart? StartFrom { get; set; }

    // Quickmarch: where Bahamut lines up; who of the DPS takes a Megaflare marker (three of the four), and who a Tempest
    // Wing tether (two of the eight).
    public UcobP3Compass? QuickmarchSpot { get; set; }
    public PerRoleSetting<UcobP3Mark> QuickmarchMegaflare { get; set; } = new();
    public PerRoleSetting<UcobP3Mark> QuickmarchTether { get; set; } = new();

    // Blackfire: where Nael stands; who takes Bahamut's dive marker (one of the eight), and who a Megaflare marker (a tank,
    // a healer and two DPS; the other four take the towers).
    public UcobP3Compass? BlackfireNaelSpot { get; set; }
    public PerRoleSetting<UcobP3Mark> BlackfireDive { get; set; } = new();
    public PerRoleSetting<UcobP3Mark> BlackfireMegaflare { get; set; } = new();

    // Fellruin: the quote, and who takes a Tempest Wing tether.
    public UcobP3FellruinQuote? FellruinQuote { get; set; }
    public PerRoleSetting<UcobP3Mark> FellruinTether { get; set; } = new();

    // Heavensfall: where Nael stands, which way the cones turn, and who takes one of the two dive markers.
    public UcobP3Compass? HeavensfallNaelSpot { get; set; }
    public UcobP3Turn? HeavensfallTurn { get; set; }
    public PerRoleSetting<UcobP3Mark> HeavensfallDive { get; set; } = new();

    // Tenstrike: who takes a hatch marker (three of the eight), and who the first four Earth Shakers.
    public PerRoleSetting<UcobP3Mark> TenstrikeHatch { get; set; } = new();
    public PerRoleSetting<UcobP3Mark> TenstrikeShaker { get; set; } = new();

    // Grand Octet: Bahamut's rim spot, which sets the way the dragons dive; each seat's dive marker; who takes a
    // Megaflare marker (a tank, a healer and two DPS); whether the main tank's limit break 3 covers the towers.
    public UcobP3Compass? OctetBahamutSpot { get; set; }
    public PerRoleSetting<UcobP3OctetDive> OctetDive { get; set; } = new();
    public PerRoleSetting<UcobP3Mark> OctetMegaflare { get; set; } = new();
    public bool? OctetTankLimitBreak3 { get; set; }

    internal IReadOnlyList<PartyRole>? QuickmarchTwistersPin { get; set; }
    internal IReadOnlyList<PartyRole>? QuickmarchMarkedPin { get; set; }
    internal IReadOnlyList<PartyRole>? QuickmarchSpreadsPin { get; set; }
    internal PartyRole? QuickmarchStackOnPin { get; set; }
    internal IReadOnlyList<PartyRole>? QuickmarchTethersPin { get; set; }

    internal PartyRole? BlackfireDivePin { get; set; }
    internal IReadOnlyList<PartyRole>? BlackfireMarkedPin { get; set; }
    internal PartyRole? BlackfireStackOnPin { get; set; }
    internal IReadOnlyList<PartyRole>? BlackfireHypernovasPin { get; set; }
    internal PartyRole? BlackfireBeamPin { get; set; }

    internal IReadOnlyList<UcobP3Boss>? FellruinLinksPin { get; set; }
    internal PartyRole? FellruinRavenDivePin { get; set; }
    internal IReadOnlyList<PartyRole>? FellruinTethersPin { get; set; }
    internal IReadOnlyList<PartyRole>? FellruinMeteorsPin { get; set; }

    internal IReadOnlyList<UcobP3Boss>? HeavensfallOrderPin { get; set; }
    internal IReadOnlyList<PartyRole>? HeavensfallDivesPin { get; set; }
    internal IReadOnlyList<PartyRole>? HeavensfallTwistersPin { get; set; }
    internal IReadOnlyList<PartyRole>? HeavensfallPuddlesPin { get; set; }
    internal IReadOnlyList<int>? HeavensfallTowersPin { get; set; }
    internal IReadOnlyList<PartyRole>? HeavensfallHypernovasPin { get; set; }
    internal PartyRole? HeavensfallFireballPin { get; set; }

    internal IReadOnlyList<PartyRole>? TenstrikeHatchesPin { get; set; }
    internal IReadOnlyList<PartyRole>? TenstrikeMeteorsPin { get; set; }
    internal IReadOnlyList<PartyRole>? TenstrikeShakersPin { get; set; }

    internal IReadOnlyList<UcobP3Flier>? OctetRimPin { get; set; }
    internal IReadOnlyList<PartyRole>? OctetDivesPin { get; set; }
    internal IReadOnlyList<UcobP3Compass>? OctetTowersPin { get; set; }
    internal IReadOnlyList<PartyRole>? OctetMarkedPin { get; set; }
    internal PartyRole? OctetStackOnPin { get; set; }
    internal IReadOnlyList<PartyRole>? OctetTwistersPin { get; set; }

    // The per-seat rows clash only with several seats set.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;

        var dps = UcobP3BahamutPrimeState.Dps;
        var quickmarch = Seats(QuickmarchMegaflare, UcobP3Mark.Marked);
        conflicts.Forbidden(quickmarch.Where(seat => !dps.Contains(seat)).ToList(),
            "take a Megaflare marker in Quickmarch: it marks three of the four DPS");
        conflicts.AtMost(UcobP3BahamutPrimeState.QuickmarchMarkedCount, quickmarch.Where(dps.Contains).ToList(), "a Megaflare marker in Quickmarch");
        conflicts.AtLeast(UcobP3BahamutPrimeState.QuickmarchMarkedCount,
            Seats(QuickmarchMegaflare, UcobP3Mark.NotMarked).Where(dps.Contains).ToList(), dps.Count, "a Megaflare marker in Quickmarch");

        Exactly(conflicts, QuickmarchTether, UcobP3BahamutPrimeState.Tethers, PerRole.All, "a Tempest Wing tether in Quickmarch");
        Exactly(conflicts, FellruinTether, UcobP3BahamutPrimeState.Tethers, PerRole.All, "a Tempest Wing tether in Fellruin");
        Exactly(conflicts, BlackfireDive, 1, PerRole.All, "Bahamut's dive marker in Blackfire");
        Exactly(conflicts, BlackfireMegaflare, 1, UcobP3BahamutPrimeState.Tanks, "a tank's Megaflare marker in Blackfire");
        Exactly(conflicts, BlackfireMegaflare, 1, UcobP3BahamutPrimeState.Healers, "a healer's Megaflare marker in Blackfire");
        Exactly(conflicts, BlackfireMegaflare, 2, dps, "a DPS's Megaflare marker in Blackfire");
        Exactly(conflicts, HeavensfallDive, UcobP3BahamutPrimeState.HeavensfallDiveCount, PerRole.All, "a dive marker in Heavensfall");
        Exactly(conflicts, TenstrikeHatch, UcobP3BahamutPrimeState.TenstrikeHatchCount, PerRole.All, "a hatch marker in Tenstrike");
        Exactly(conflicts, TenstrikeShaker, UcobP3BahamutPrimeState.TenstrikeShakerCount, PerRole.All, "one of Tenstrike's first Earth Shakers");
        Exactly(conflicts, OctetMegaflare, 1, UcobP3BahamutPrimeState.Tanks, "a tank's Megaflare marker in Grand Octet");
        Exactly(conflicts, OctetMegaflare, 1, UcobP3BahamutPrimeState.Healers, "a healer's Megaflare marker in Grand Octet");
        Exactly(conflicts, OctetMegaflare, 2, dps, "a DPS's Megaflare marker in Grand Octet");
        foreach (var dive in System.Enum.GetValues<UcobP3OctetDive>())
            conflicts.AtMost(1, PerRole.All.Where(seat => OctetDive[seat] == dive).ToList(), $"Grand Octet's {OctetDiveName(dive)}");
        return conflicts;
    }

    public static string OctetDiveName(UcobP3OctetDive dive) => dive switch
    {
        UcobP3OctetDive.Nael => "Nael's dive marker",
        UcobP3OctetDive.FirstDragon => "first dragon's dive marker",
        UcobP3OctetDive.SecondDragon => "second dragon's dive marker",
        UcobP3OctetDive.ThirdDragon => "third dragon's dive marker",
        UcobP3OctetDive.FourthDragon => "fourth dragon's dive marker",
        UcobP3OctetDive.FifthDragon => "fifth dragon's dive marker",
        UcobP3OctetDive.Bahamut => "Bahamut's dive marker",
        _ => "Twintania's dive marker",
    };

    private static void Exactly(SettingsConflicts conflicts, PerRoleSetting<UcobP3Mark> setting, int count, IReadOnlyCollection<PartyRole> among, string what)
    {
        conflicts.AtMost(count, Seats(setting, UcobP3Mark.Marked).Where(among.Contains).ToList(), what);
        conflicts.AtLeast(count, Seats(setting, UcobP3Mark.NotMarked).Where(among.Contains).ToList(), among.Count, what);
    }

    private static List<PartyRole> Seats(PerRoleSetting<UcobP3Mark> setting, UcobP3Mark value)
        => PerRole.All.Where(seat => setting[seat] == value).ToList();
}
