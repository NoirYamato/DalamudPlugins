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

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a roll to the run.
public sealed class UcobP3BahamutPrimeStateOverrides
{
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
        return conflicts;
    }

    private static void Exactly(SettingsConflicts conflicts, PerRoleSetting<UcobP3Mark> setting, int count, IReadOnlyCollection<PartyRole> among, string what)
    {
        conflicts.AtMost(count, Seats(setting, UcobP3Mark.Marked).Where(among.Contains).ToList(), what);
        conflicts.AtLeast(count, Seats(setting, UcobP3Mark.NotMarked).Where(among.Contains).ToList(), among.Count, what);
    }

    private static List<PartyRole> Seats(PerRoleSetting<UcobP3Mark> setting, UcobP3Mark value)
        => PerRole.All.Where(seat => setting[seat] == value).ToList();
}
