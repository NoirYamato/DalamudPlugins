using AnoMech.Scenarios.Ucob;
using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Tests;

// P3's timeline, each part on its own clock as the scenario counts it: the transition's from Seventh Umbral Era's hit,
// T, and each trio's from its bar (Q, B, F, H, TS, GO). A bar is timed by its cast line, anything else by its ability
// line, a marker or a tether by its own line; the next trio's bar closes each part.
internal sealed class UcobP3TimelinePullLogs : UcobTimelinePullLogs
{
    private const string Dir = "AnoMech/Scenarios/Ucob/P3BahamutPrime/";
    private const string Main = Dir + "UcobP3BahamutPrimeScenario.cs";
    private const string Quick = Dir + "UcobP3BahamutPrimeScenario.Quickmarch.cs";
    private const string Black = Dir + "UcobP3BahamutPrimeScenario.Blackfire.cs";
    private const string Fell = Dir + "UcobP3BahamutPrimeScenario.Fellruin.cs";
    private const string Heavens = Dir + "UcobP3BahamutPrimeScenario.Heavensfall.cs";
    private const string Ten = Dir + "UcobP3BahamutPrimeScenario.Tenstrike.cs";
    private const string Octet = Dir + "UcobP3BahamutPrimeScenario.GrandOctet.cs";
    private const string Hatches = "AnoMech/Scenarios/Ucob/UcobHatches.cs";

    private static readonly UcobPart Transition = new("the transition", "T", p => First(p.Uses(ActionId.SeventhUmbralEra)), Q - T + 1);
    private static readonly UcobPart Quickmarch = Trio("Quickmarch", "Q", ActionId.QuickmarchTrio, B - Q);
    private static readonly UcobPart Blackfire = Trio("Blackfire", "B", ActionId.BlackfireTrio, F - B);
    private static readonly UcobPart Fellruin = Trio("Fellruin", "F", ActionId.FellruinTrio, H - F);
    private static readonly UcobPart Heavensfall = Trio("Heavensfall", "H", ActionId.HeavensfallTrio, TS - H);
    private static readonly UcobPart Tenstrike = Trio("Tenstrike", "TS", ActionId.TenstrikeTrio, GO - TS);
    private static readonly UcobPart GrandOctet = Trio("Grand Octet", "GO", ActionId.GrandOctet, OctetEndsAt - GO);

    protected override string Section => "P3 timeline";

    internal override IReadOnlyList<UcobTimelineRow> Rows { get; } = BuildRows();

    private static UcobPart Trio(string name, string clock, uint bar, double lasts)
        => new(name, clock, p => First(p.Bars(bar)), lasts + 1);

    private static DateTimeOffset? First(List<DateTimeOffset> times) => times.Count == 0 ? null : times[0];

    private static List<UcobTimelineRow> BuildRows()
    {
        var rows = new List<UcobTimelineRow>();
        void Add(string name, UcobPart part, float at, float start, string path, string constant, Func<UcobPull, List<DateTimeOffset>> events, int occurrence = 1)
            => rows.Add(new UcobTimelineRow(name, part, at - start, path, constant, events, occurrence));

        Add("Calamitous Flame 1", Transition, CalamitousFlamesAt[0], T, Main, "CalamitousFlamesAt =", p => p.Uses(ActionId.CalamitousFlame));
        Add("Calamitous Flame 2", Transition, CalamitousFlamesAt[1], T, Main, "CalamitousFlamesAt =", p => p.Uses(ActionId.CalamitousFlame), 2);
        Add("Calamitous Flame 3", Transition, CalamitousFlamesAt[2], T, Main, "CalamitousFlamesAt =", p => p.Uses(ActionId.CalamitousFlame), 3);
        Add("Calamitous Blaze", Transition, CalamitousBlazeAt, T, Main, "public const float CalamitousBlazeAt =", p => p.Uses(ActionId.CalamitousBlaze));
        Add("He turns targetable after the transition", Transition, TransitionTargetable, T, Main, "public const float TransitionTargetable =", Targetable);
        Add("The transition's Flare Breath", Transition, FlareBreathsAt[0], T, Main, "FlareBreathsAt =", p => p.Uses(ActionId.FlareBreath));
        Add("The transition's Flatten, bar", Transition, FlattensAt[0], T, Main, "FlattensAt =", p => p.Bars(ActionId.Flatten));
        Add("Quickmarch's bar", Transition, Q, T, Main, "public const float Q =", p => p.Bars(ActionId.QuickmarchTrio));

        Add("Quickmarch's dives, bars", Quickmarch, QuickmarchDiveBarsAt, Q, Quick, "public const float QuickmarchDiveBarsAt =", p => p.Bars(ActionId.MegaflareDive));
        Add("Quickmarch's Megaflare markers", Quickmarch, QuickmarchMarkersAt, Q, Quick, "public const float QuickmarchMarkersAt =", p => p.Markers(LockonId.MegaflareStack));
        Add("Quickmarch's Megaflare puddles, bars", Quickmarch, QuickmarchPuddleBarsAt, Q, Quick, "public const float QuickmarchPuddleBarsAt =", p => p.Bars(ActionId.MegaflarePuddle));
        Add("Quickmarch's Megaflare bursts", Quickmarch, QuickmarchSpreadsAt, Q, Quick, "public const float QuickmarchSpreadsAt =", p => p.Uses(ActionId.MegaflareSpread));
        Add("He turns targetable in Quickmarch", Quickmarch, QuickmarchTargetable, Q, Quick, "public const float QuickmarchTargetable =", Targetable);
        Add("Quickmarch's Earth Shaker markers", Quickmarch, QuickmarchShakerMarkersAt, Q, Quick, "public const float QuickmarchShakerMarkersAt =", p => p.Markers(LockonId.EarthShaker));
        Add("Quickmarch's Tempest Wing tethers", Quickmarch, QuickmarchTethersAt, Q, Quick, "public const float QuickmarchTethersAt =", p => p.TethersOf(TetherId.TempestWing));
        Add("Quickmarch's Megaflare stack", Quickmarch, QuickmarchStackAt, Q, Quick, "public const float QuickmarchStackAt =", p => p.Uses(ActionId.MegaflareStack));
        Add("Quickmarch's Earth Shakers", Quickmarch, QuickmarchShakersAt, Q, Quick, "public const float QuickmarchShakersAt =", p => p.Uses(ActionId.EarthShakerCone));
        Add("Quickmarch's Tempest Wing", Quickmarch, QuickmarchTempestWingAt, Q, Quick, "public const float QuickmarchTempestWingAt =", p => p.Uses(ActionId.TempestWing));
        Add("Quickmarch's Flare Breath", Quickmarch, FlareBreathsAt[1], Q, Main, "FlareBreathsAt =", p => p.Uses(ActionId.FlareBreath));
        Add("Quickmarch's Flatten, bar", Quickmarch, FlattensAt[1], Q, Main, "FlattensAt =", p => p.Bars(ActionId.Flatten));
        Add("Blackfire's bar", Quickmarch, B, Q, Main, "public const float B =", p => p.Bars(ActionId.BlackfireTrio));

        Add("Blackfire's dive marker", Blackfire, BlackfireDiveMarkerAt, B, Black, "public const float BlackfireDiveMarkerAt =", p => p.Markers(LockonId.MegaflareDive));
        Add("Blackfire's first Liquid Hell", Blackfire, BlackfireLiquidHellsAt, B, Black, "public const float BlackfireLiquidHellsAt =", p => p.Uses(ActionId.LiquidHell));
        Add("Blackfire's second Liquid Hell", Blackfire, BlackfireLiquidHellsAt + LiquidHellApart, B, Black, "public const float LiquidHellApart =", p => p.Uses(ActionId.LiquidHell), 2);
        Add("Blackfire's dive, bar", Blackfire, BlackfireDiveBarAt, B, Black, "public const float BlackfireDiveBarAt =", p => p.Bars(ActionId.MegaflareDive));
        Add("Thermionic Beam", Blackfire, BlackfireBeamAt, B, Black, "public const float BlackfireBeamAt =", p => p.Uses(ActionId.ThermionicBeam));
        Add("Blackfire's towers, bars", Blackfire, BlackfireTowerBarsAt, B, Black, "public const float BlackfireTowerBarsAt =", p => p.Bars(ActionId.MegaflareTower));
        Add("Blackfire's Megaflare markers", Blackfire, BlackfireMarkersAt, B, Black, "public const float BlackfireMarkersAt =", p => p.Markers(LockonId.MegaflareStack));
        for (var nova = 0; nova < BlackfireHypernovasAt.Count; nova++)
            Add($"Blackfire's Hypernova {nova + 1}", Blackfire, BlackfireHypernovasAt[nova], B, Black, "BlackfireHypernovasAt =", p => p.Uses(ActionId.Hypernova), nova + 1);
        Add("Blackfire's Megaflare stack", Blackfire, BlackfireStackAt, B, Black, "public const float BlackfireStackAt =", p => p.Uses(ActionId.MegaflareStack));
        Add("He turns targetable in Blackfire", Blackfire, BlackfireTargetable, B, Black, "public const float BlackfireTargetable =", Targetable);
        Add("Blackfire's Gigaflare, bar", Blackfire, GigaflaresAt[0], B, Main, "GigaflaresAt =", p => p.Bars(ActionId.Gigaflare));
        for (var breath = 2; breath <= 4; breath++)
            Add($"Blackfire's Flare Breath {breath - 1}", Blackfire, FlareBreathsAt[breath], B, Main, "FlareBreathsAt =", p => p.Uses(ActionId.FlareBreath), breath - 1);
        Add("Fellruin's bar", Blackfire, F, B, Main, "public const float F =", p => p.Bars(ActionId.FellruinTrio));

        Add("Fellruin's Tempest Wing tethers", Fellruin, FellruinTethersAt, F, Fell, "public const float FellruinTethersAt =", p => p.TethersOf(TetherId.TempestWing));
        Add("Nael's first move", Fellruin, FellruinMovesAt[0], F, Fell, "FellruinMovesAt =", p => p.Uses(ActionId.RavenDive, ActionId.LunarDynamo));
        Add("Nael's second move", Fellruin, FellruinMovesAt[1], F, Fell, "FellruinMovesAt =", p => p.Uses(ActionId.RavenDive, ActionId.LunarDynamo), 2);
        Add("Aetheric Profusion, bar", Fellruin, FellruinProfusionAt, F, Fell, "public const float FellruinProfusionAt =", p => p.Bars(ActionId.AethericProfusion));
        Add("Fellruin's Tempest Wing", Fellruin, FellruinTempestWingAt, F, Fell, "public const float FellruinTempestWingAt =", p => p.Uses(ActionId.TempestWing));
        Add("He turns targetable in Fellruin", Fellruin, FellruinTargetable, F, Fell, "public const float FellruinTargetable =", Targetable);
        Add("Fellruin's Gigaflare, bar", Fellruin, GigaflaresAt[1], F, Main, "GigaflaresAt =", p => p.Bars(ActionId.Gigaflare));
        for (var meteor = 0; meteor < FellruinMeteorsAt.Count; meteor++)
            Add($"Fellruin's Meteor Stream {meteor + 1}", Fellruin, FellruinMeteorsAt[meteor], F, Fell, "FellruinMeteorsAt =", p => p.UsesOneByOne(ActionId.MeteorStream), meteor + 1);
        Add("Fellruin's Flare Breath 1", Fellruin, FlareBreathsAt[5], F, Main, "FlareBreathsAt =", p => p.Uses(ActionId.FlareBreath));
        Add("Fellruin's Flatten, bar", Fellruin, FlattensAt[2], F, Main, "FlattensAt =", p => p.Bars(ActionId.Flatten));
        Add("Fellruin's Flare Breath 2", Fellruin, FlareBreathsAt[6], F, Main, "FlareBreathsAt =", p => p.Uses(ActionId.FlareBreath), 2);
        Add("Heavensfall's bar", Fellruin, H, F, Main, "public const float H =", p => p.Bars(ActionId.HeavensfallTrio));

        Add("Heavensfall's dive markers", Heavensfall, HeavensfallMarkersAt, H, Heavens, "public const float HeavensfallMarkersAt =", p => p.Markers(LockonId.MegaflareDive));
        Add("Heavensfall's dives, bars", Heavensfall, HeavensfallDiveBarsAt, H, Heavens, "public const float HeavensfallDiveBarsAt =", p => p.Bars(ActionId.MegaflareDive));
        Add("Heavensfall's towers, bars", Heavensfall, HeavensfallTowerBarsAt, H, Heavens, "public const float HeavensfallTowerBarsAt =", p => p.Bars(ActionId.MegaflareTower));
        Add("Nael's Heavensfall, bar", Heavensfall, HeavensfallBarAt, H, Heavens, "public const float HeavensfallBarAt =", p => p.Bars(ActionId.HeavensfallBar));
        Add("Heavensfall's Megaflare puddles, bars", Heavensfall, HeavensfallPuddleBarsAt, H, Heavens, "public const float HeavensfallPuddleBarsAt =", p => p.Bars(ActionId.MegaflarePuddle));
        Add("Ragnarok's knockback", Heavensfall, HeavensfallKnockbackAt, H, Heavens, "public const float HeavensfallKnockbackAt =", p => p.Uses(ActionId.Heavensfall));
        for (var pair = 0; pair < ThermionicBurstBarsAt.Count; pair++)
            Add($"Thermionic Burst pair {pair + 1}, bars", Heavensfall, ThermionicBurstBarsAt[pair], H, Heavens, "ThermionicBurstBarsAt =", p => p.Bars(ActionId.ThermionicBurst), pair + 1);
        for (var nova = 0; nova < HeavensfallHypernovasAt.Count; nova++)
            Add($"Heavensfall's Hypernova {nova + 1}", Heavensfall, HeavensfallHypernovasAt[nova], H, Heavens, "HeavensfallHypernovasAt =", p => p.Uses(ActionId.Hypernova), nova + 1);
        Add("Heavensfall's Fireball marker", Heavensfall, HeavensfallFireballMarkerAt, H, Heavens, "public const float HeavensfallFireballMarkerAt =", p => p.Markers(LockonId.Fireball));
        Add("He turns targetable in Heavensfall", Heavensfall, HeavensfallTargetable, H, Heavens, "public const float HeavensfallTargetable =", Targetable);
        Add("Heavensfall's Gigaflare, bar", Heavensfall, GigaflaresAt[2], H, Main, "GigaflaresAt =", p => p.Bars(ActionId.Gigaflare));
        Add("Heavensfall's Fireball", Heavensfall, HeavensfallFireballAt, H, Heavens, "public const float HeavensfallFireballAt =", p => p.Uses(ActionId.Fireball));
        for (var breath = 7; breath <= 9; breath++)
            Add($"Heavensfall's Flare Breath {breath - 6}", Heavensfall, FlareBreathsAt[breath], H, Main, "FlareBreathsAt =", p => p.Uses(ActionId.FlareBreath), breath - 6);
        Add("Tenstrike's bar", Heavensfall, TS, H, Main, "public const float TS =", p => p.Bars(ActionId.TenstrikeTrio));

        for (var set = 0; set < TenstrikeGeneratesAt.Count; set++)
        {
            Add($"Tenstrike's hatch markers {set + 1}", Tenstrike, TenstrikeGeneratesAt[set] + UcobHatches.MarkerAfter, TS, Ten, "TenstrikeGeneratesAt =",
                p => p.Markers(LockonId.Hatch), set + 1);
            Add($"Generate {set + 1}, bar", Tenstrike, TenstrikeGeneratesAt[set] + UcobHatches.GenerateAfter, TS, Hatches, "public const float GenerateAfter =",
                p => p.Bars(ActionId.Generate), set + 1);
        }
        for (var meteor = 0; meteor < TenstrikeMeteorsAt.Count; meteor++)
            Add($"Tenstrike's Meteor Stream {meteor + 1}", Tenstrike, TenstrikeMeteorsAt[meteor], TS, Ten, "TenstrikeMeteorsAt =", p => p.Uses(ActionId.MeteorStream), meteor + 1);
        for (var set = 0; set < TenstrikeShakersAt.Count; set++)
        {
            Add($"Tenstrike's Earth Shaker markers {set + 1}", Tenstrike, TenstrikeShakerMarkersAt[set], TS, Ten, "TenstrikeShakerMarkersAt =",
                p => p.Markers(LockonId.EarthShaker), set + 1);
            Add($"Tenstrike's Earth Shakers {set + 1}", Tenstrike, TenstrikeShakersAt[set], TS, Ten, "TenstrikeShakersAt =", p => p.Uses(ActionId.EarthShakerCone), set + 1);
        }
        Add("He turns targetable in Tenstrike", Tenstrike, TenstrikeTargetable, TS, Ten, "public const float TenstrikeTargetable =", Targetable);
        Add("Tenstrike's Gigaflare, bar", Tenstrike, GigaflaresAt[3], TS, Main, "GigaflaresAt =", p => p.Bars(ActionId.Gigaflare));
        Add("Tenstrike's Flatten, bar", Tenstrike, FlattensAt[3], TS, Main, "FlattensAt =", p => p.Bars(ActionId.Flatten));
        Add("Tenstrike's Flare Breath", Tenstrike, FlareBreathsAt[10], TS, Main, "FlareBreathsAt =", p => p.Uses(ActionId.FlareBreath));
        Add("Grand Octet's bar", Tenstrike, GO, TS, Main, "public const float GO =", p => p.Bars(ActionId.GrandOctet));

        Add("Nael's dive marker", GrandOctet, OctetNaelMarkerAt, GO, Octet, "public const float OctetNaelMarkerAt =", p => p.Markers(LockonId.LunarDive));
        Add("Nael's Lunar Dive, bar", GrandOctet, OctetNaelBarAt, GO, Octet, "public const float OctetNaelBarAt =", p => p.Bars(ActionId.LunarDive));
        for (var dragon = 0; dragon < OctetDragonMarkersAt.Count; dragon++)
        {
            Add($"Dragon {dragon + 1}'s dive marker", GrandOctet, OctetDragonMarkersAt[dragon], GO, Octet, "OctetDragonMarkersAt =", p => p.Markers(LockonId.Divebomb), dragon + 1);
            Add($"Dragon {dragon + 1}'s Cauterize, bar", GrandOctet, CauterizeBarsAt[dragon], GO, Octet, "CauterizeBarsAt =", Cauterizes, dragon + 1);
        }
        Add("His dive marker", GrandOctet, OctetBahamutMarkerAt, GO, Octet, "public const float OctetBahamutMarkerAt =", p => p.Markers(LockonId.MegaflareDive));
        Add("His Megaflare Dive, bar", GrandOctet, OctetBahamutBarAt, GO, Octet, "public const float OctetBahamutBarAt =", p => p.Bars(ActionId.MegaflareDive));
        Add("Grand Octet's towers, bars", GrandOctet, OctetTowerBarsAt, GO, Octet, "public const float OctetTowerBarsAt =", p => p.Bars(ActionId.MegaflareTower));
        Add("Grand Octet's Megaflare markers", GrandOctet, OctetMarkersAt, GO, Octet, "public const float OctetMarkersAt =", p => p.Markers(LockonId.MegaflareStack));
        Add("Twintania's dive marker", GrandOctet, OctetTwintaniaMarkerAt, GO, Octet, "public const float OctetTwintaniaMarkerAt =", p => p.Markers(LockonId.TwistingDive));
        Add("Twintania's Twisting Dive, bar", GrandOctet, OctetTwintaniaBarAt, GO, Octet, "public const float OctetTwintaniaBarAt =", p => p.Bars(ActionId.TwistingDive));
        Add("Grand Octet's Megaflare stack", GrandOctet, OctetStackAt, GO, Octet, "public const float OctetStackAt =", p => p.Uses(ActionId.MegaflareStack));
        return rows;
    }

    private static List<DateTimeOffset> Targetable(UcobPull pull) => pull.Turns(BNpcBaseId.BahamutPrime, targetable: true);

    private static List<DateTimeOffset> Cauterizes(UcobPull pull)
        => pull.Bars(Enumerable.Range(0, 5).Select(dragon => (uint)(ActionId.CauterizeFirst + dragon)).ToArray());
}
