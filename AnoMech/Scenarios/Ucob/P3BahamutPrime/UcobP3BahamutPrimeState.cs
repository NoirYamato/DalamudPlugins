using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

// One run's rolls, each part from a fork of its own, so pinning one leaves every other as the seed had it.
public sealed class UcobP3BahamutPrimeState
{
    public const int Tethers = 2;
    public const int QuickmarchTwisters = 4;
    public const int QuickmarchMarkedCount = 3;
    public const int QuickmarchSpreadCount = 4;
    public const int BlackfireMarkedCount = 4;
    public const int BlackfireHypernovaCount = 4;
    public const int FellruinMeteorCount = 4;
    public const int HeavensfallDiveCount = 2;
    public const int HeavensfallTwisterCount = 4;
    public const int HeavensfallPuddleCount = 4;
    public const int HeavensfallHypernovaCount = 3;
    public const int TenstrikeHatchCount = 3;
    public const int TenstrikeShakerCount = 4;
    public const int OctetTowerCount = 4;
    public const int OctetMarkedCount = 4;
    public const int OctetTwisterCount = 4;
    public const int OctetDragons = 5;

    // Heavensfall's towers stand on 16 slots 22.5 degrees apart, slot 0 under Nael and counting clockwise.
    public const int HeavensfallSlots = 16;

    public static readonly IReadOnlyList<PartyRole> Tanks = [PartyRole.MainTank, PartyRole.OffTank];
    public static readonly IReadOnlyList<PartyRole> Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    public static readonly IReadOnlyList<PartyRole> Dps =
        [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    // Quickmarch: Bahamut's rim spot; the four players the twisters drop under; the three DPS Megaflare marks, whose
    // stack lands on one of them; the four spread circles, on both healers and two of the marked; the two tethered.
    public UcobP3Compass QuickmarchSpot { get; }
    public IReadOnlyList<PartyRole> QuickmarchTwistersOn { get; }
    public IReadOnlyList<PartyRole> QuickmarchMarked { get; }
    public IReadOnlyList<PartyRole> QuickmarchSpreads { get; }
    public PartyRole QuickmarchStackOn { get; }
    public IReadOnlyList<PartyRole> QuickmarchTethers { get; }

    // The Earth Shakers go to both healers and the DPS Megaflare left unmarked.
    public IReadOnlyList<PartyRole> QuickmarchShakers => [.. Healers, QuickmarchUnmarked];
    public PartyRole QuickmarchUnmarked => Dps.First(seat => !QuickmarchMarked.Contains(seat));

    // Blackfire: Nael's rim spot; Bahamut's dive marker; the four Megaflare marks (a tank, a healer and two DPS), whose
    // stack lands on one of them; Hypernova's four targets and Thermionic Beam's.
    public UcobP3Compass BlackfireNaelSpot { get; }
    public PartyRole BlackfireDive { get; }
    public IReadOnlyList<PartyRole> BlackfireMarked { get; }
    public PartyRole BlackfireStackOn { get; }
    public IReadOnlyList<PartyRole> BlackfireHypernovas { get; }
    public PartyRole BlackfireBeam { get; }

    // Fellruin: the boss on neurolink A, B and C; the quote; Raven Dive's target; the two tethered; the four Meteor
    // Streams.
    public IReadOnlyList<UcobP3Boss> FellruinLinks { get; }
    public UcobP3FellruinQuote FellruinQuote { get; }
    public PartyRole FellruinRavenDive { get; }
    public IReadOnlyList<PartyRole> FellruinTethers { get; }
    public IReadOnlyList<PartyRole> FellruinMeteors { get; }

    // Heavensfall: the three on adjacent rim spots, clockwise, Nael's among them; the two dive markers (Bahamut's, then
    // Twintania's); the twisters' four players and the Megaflare puddles' four; the eight towers' slots; which way the
    // Thermionic Burst pairs turn; Hypernova's three targets and the Fireball's.
    public UcobP3Compass HeavensfallNaelSpot { get; }
    public IReadOnlyList<UcobP3Boss> HeavensfallOrder { get; }
    public IReadOnlyList<PartyRole> HeavensfallDives { get; }
    public IReadOnlyList<PartyRole> HeavensfallTwisters { get; }
    public IReadOnlyList<PartyRole> HeavensfallPuddles { get; }
    public IReadOnlyList<int> HeavensfallTowers { get; }
    public UcobP3Turn HeavensfallTurn { get; }
    public IReadOnlyList<PartyRole> HeavensfallHypernovas { get; }
    public PartyRole HeavensfallFireball { get; }

    // Tenstrike: the three hatch markers, the same three both times; the eight Meteor Streams in order, the DPS, then
    // the healers, then the tanks; the first four Earth Shakers, the second four going to the rest.
    public IReadOnlyList<PartyRole> TenstrikeHatches { get; }
    public IReadOnlyList<PartyRole> TenstrikeMeteors { get; }
    public IReadOnlyList<PartyRole> TenstrikeShakers { get; }
    public IReadOnlyList<PartyRole> TenstrikeSecondShakers => PerRole.All.Where(seat => !TenstrikeShakers.Contains(seat)).ToList();

    // Grand Octet: who stands on each rim spot, 0 north and clockwise; the eight dive markers in the order they come
    // (Nael's, the five dragons', Bahamut's, Twintania's), one each; the four towers; Megaflare's markers on a tank, a
    // healer and two DPS, its stack on one of them; the twisters' four; whether the main tank's limit break 3 covers it.
    public IReadOnlyList<UcobP3Flier> OctetRim { get; }
    public IReadOnlyList<PartyRole> OctetDives { get; }
    public IReadOnlyList<UcobP3Compass> OctetTowers { get; }
    public IReadOnlyList<PartyRole> OctetMarked { get; }
    public PartyRole OctetStackOn { get; }
    public IReadOnlyList<PartyRole> OctetTwisters { get; }
    public bool OctetTankLimitBreak3 { get; }

    // Where the run starts (Start from), and when that is on the phase's clock, which runs from 5 s before Seventh Umbral
    // Era.
    public UcobP3BahamutPrimePart StartsWith { get; }
    public float StartsAt => UcobP3BahamutPrimeParts.FightClock(StartsWith);

    // The run's bosses and what the strat reads of the arena; the scenario sets them.
    internal SimEnemy? Bahamut { get; set; }
    internal SimEnemy? Nael { get; set; }
    internal SimEnemy? Twintania { get; set; }
    internal UcobNeurolinks Neurolinks { get; } = new();
    internal UcobLiquidHell LiquidHell { get; } = new();
    internal UcobPuddles Hypernovas { get; set; } = new(UcobP3BahamutPrimeScenario.HypernovaPuddle);
    internal List<SimTether> TempestWings { get; } = [];
    internal List<(Vector3 At, float Since)> HypernovaAims { get; } = [];
    internal List<(Vector3 At, float Since)> MegaflarePuddleAims { get; } = [];
    internal UcobTwisters Twisters { get; set; } = new();
    internal Vector3? HeavensfallDiveAt { get; set; }

    public UcobP3BahamutPrimeState(Rng rng, UcobP3BahamutPrimeStateOverrides overrides, PartyRole player)
    {
        var quickmarch = rng.Fork("ucob-p3-quickmarch");
        var rolledSpot = (UcobP3Compass)quickmarch.Next(8);
        QuickmarchSpot = overrides.QuickmarchSpot ?? rolledSpot;
        var rolledTwisters = quickmarch.Shuffle(PerRole.All).Take(QuickmarchTwisters).ToList();
        QuickmarchTwistersOn = overrides.QuickmarchTwistersPin ?? rolledTwisters;
        var rolledMarked = Pick(quickmarch.Shuffle(Dps), QuickmarchMarkedCount, overrides.QuickmarchMegaflare.Resolve(player));
        QuickmarchMarked = overrides.QuickmarchMarkedPin ?? rolledMarked;
        var spared = quickmarch.Next(QuickmarchMarkedCount);
        var rolledSpreads = Healers.Concat(QuickmarchMarked.Where((_, index) => index != spared)).ToList();
        QuickmarchSpreads = overrides.QuickmarchSpreadsPin ?? rolledSpreads;
        var rolledStack = QuickmarchMarked[quickmarch.Next(QuickmarchMarked.Count)];
        QuickmarchStackOn = overrides.QuickmarchStackOnPin ?? rolledStack;
        var rolledTethers = Pick(quickmarch.Shuffle(PerRole.All), Tethers, overrides.QuickmarchTether.Resolve(player));
        QuickmarchTethers = overrides.QuickmarchTethersPin ?? rolledTethers;

        var blackfire = rng.Fork("ucob-p3-blackfire");
        var rolledNael = (UcobP3Compass)blackfire.Next(8);
        BlackfireNaelSpot = overrides.BlackfireNaelSpot ?? rolledNael;
        var rolledDive = Pick(blackfire.Shuffle(PerRole.All), 1, overrides.BlackfireDive.Resolve(player))[0];
        BlackfireDive = overrides.BlackfireDivePin ?? rolledDive;
        var megaflare = overrides.BlackfireMegaflare.Resolve(player);
        var rolledMarkedBlackfire = Pick(blackfire.Shuffle(Tanks), 1, megaflare)
            .Concat(Pick(blackfire.Shuffle(Healers), 1, megaflare))
            .Concat(Pick(blackfire.Shuffle(Dps), 2, megaflare))
            .ToList();
        BlackfireMarked = overrides.BlackfireMarkedPin ?? rolledMarkedBlackfire;
        var rolledStackBlackfire = BlackfireMarked[blackfire.Next(BlackfireMarked.Count)];
        BlackfireStackOn = overrides.BlackfireStackOnPin ?? rolledStackBlackfire;
        var rolledNovas = blackfire.Shuffle(PerRole.All).Take(BlackfireHypernovaCount).ToList();
        BlackfireHypernovas = overrides.BlackfireHypernovasPin ?? rolledNovas;
        var rolledBeam = blackfire.NextRole();
        BlackfireBeam = overrides.BlackfireBeamPin ?? rolledBeam;

        var fellruin = rng.Fork("ucob-p3-fellruin");
        var rolledLinks = fellruin.Shuffle(UcobP3Boss.Bahamut, UcobP3Boss.Nael, UcobP3Boss.Twintania).ToList();
        FellruinLinks = overrides.FellruinLinksPin ?? rolledLinks;
        var rolledQuote = (UcobP3FellruinQuote)fellruin.Next(2);
        FellruinQuote = overrides.FellruinQuote ?? rolledQuote;
        var rolledDiveFellruin = fellruin.NextRole();
        FellruinRavenDive = overrides.FellruinRavenDivePin ?? rolledDiveFellruin;
        var rolledTethersFellruin = Pick(fellruin.Shuffle(PerRole.All), Tethers, overrides.FellruinTether.Resolve(player));
        FellruinTethers = overrides.FellruinTethersPin ?? rolledTethersFellruin;
        var rolledMeteors = fellruin.Shuffle(PerRole.All).Take(FellruinMeteorCount).ToList();
        FellruinMeteors = overrides.FellruinMeteorsPin ?? rolledMeteors;

        var heavensfall = rng.Fork("ucob-p3-heavensfall");
        var rolledNaelHeavensfall = (UcobP3Compass)heavensfall.Next(8);
        HeavensfallNaelSpot = overrides.HeavensfallNaelSpot ?? rolledNaelHeavensfall;
        var rolledOrder = heavensfall.Shuffle(UcobP3Boss.Bahamut, UcobP3Boss.Nael, UcobP3Boss.Twintania).ToList();
        HeavensfallOrder = overrides.HeavensfallOrderPin ?? rolledOrder;
        var rolledDives = Pick(heavensfall.Shuffle(PerRole.All), HeavensfallDiveCount, overrides.HeavensfallDive.Resolve(player));
        HeavensfallDives = overrides.HeavensfallDivesPin ?? rolledDives;
        var rolledTwistersHeavensfall = heavensfall.Shuffle(PerRole.All).Take(HeavensfallTwisterCount).ToList();
        HeavensfallTwisters = overrides.HeavensfallTwistersPin ?? rolledTwistersHeavensfall;
        var rolledPuddles = heavensfall.Shuffle(PerRole.All).Take(HeavensfallPuddleCount).ToList();
        HeavensfallPuddles = overrides.HeavensfallPuddlesPin ?? rolledPuddles;
        var rolledTowers = HeavensfallTowerLayouts[heavensfall.Next(HeavensfallTowerLayouts.Count)];
        HeavensfallTowers = overrides.HeavensfallTowersPin ?? rolledTowers;
        var rolledTurn = (UcobP3Turn)heavensfall.Next(2);
        HeavensfallTurn = overrides.HeavensfallTurn ?? rolledTurn;
        var rolledNovasHeavensfall = heavensfall.Shuffle(PerRole.All).Take(HeavensfallHypernovaCount).ToList();
        HeavensfallHypernovas = overrides.HeavensfallHypernovasPin ?? rolledNovasHeavensfall;
        var rolledFireball = heavensfall.NextRole();
        HeavensfallFireball = overrides.HeavensfallFireballPin ?? rolledFireball;

        var tenstrike = rng.Fork("ucob-p3-tenstrike");
        var rolledHatches = Pick(tenstrike.Shuffle(PerRole.All), TenstrikeHatchCount, overrides.TenstrikeHatch.Resolve(player));
        TenstrikeHatches = overrides.TenstrikeHatchesPin ?? rolledHatches;
        var rolledMeteorsTenstrike = tenstrike.Shuffle(Dps).Concat(tenstrike.Shuffle(Healers)).Concat(tenstrike.Shuffle(Tanks)).ToList();
        TenstrikeMeteors = overrides.TenstrikeMeteorsPin ?? rolledMeteorsTenstrike;
        var rolledShakers = Pick(tenstrike.Shuffle(PerRole.All), TenstrikeShakerCount, overrides.TenstrikeShaker.Resolve(player));
        TenstrikeShakers = overrides.TenstrikeShakersPin ?? rolledShakers;

        var octet = rng.Fork("ucob-p3-octet");
        var rolledBahamut = octet.Next(8);
        var bahamutSpot = overrides.OctetBahamutSpot is { } pinnedSpot ? (int)pinnedSpot : rolledBahamut;
        var others = octet.Shuffle(Enumerable.Range(0, 8).Where(spot => spot != bahamutSpot)).ToList();
        var dragons = octet.Shuffle(UcobP3Flier.Firehorn, UcobP3Flier.Iceclaw, UcobP3Flier.Thunderwing, UcobP3Flier.TailOfDarkness, UcobP3Flier.FangOfLight).ToList();
        var rim = new UcobP3Flier[8];
        rim[bahamutSpot] = UcobP3Flier.Bahamut;
        rim[others[0]] = UcobP3Flier.Nael;
        rim[others[1]] = UcobP3Flier.Twintania;
        for (var dragon = 0; dragon < OctetDragons; dragon++) rim[others[2 + dragon]] = dragons[dragon];
        OctetRim = overrides.OctetRimPin ?? rim;
        var rolledDivesOctet = DealOctetDives(octet.Shuffle(PerRole.All), overrides.OctetDive.Resolve(player));
        OctetDives = overrides.OctetDivesPin ?? rolledDivesOctet;
        var rolledTowersOctet = octet.Shuffle(Enum.GetValues<UcobP3Compass>()).Take(OctetTowerCount).OrderBy(spot => spot).ToList();
        OctetTowers = overrides.OctetTowersPin ?? rolledTowersOctet;
        var megaflareOctet = overrides.OctetMegaflare.Resolve(player);
        var rolledMarkedOctet = Pick(octet.Shuffle(Tanks), 1, megaflareOctet)
            .Concat(Pick(octet.Shuffle(Healers), 1, megaflareOctet))
            .Concat(Pick(octet.Shuffle(Dps), 2, megaflareOctet))
            .ToList();
        OctetMarked = overrides.OctetMarkedPin ?? rolledMarkedOctet;
        var rolledStackOctet = OctetMarked[octet.Next(OctetMarked.Count)];
        OctetStackOn = overrides.OctetStackOnPin ?? rolledStackOctet;
        var rolledTwistersOctet = octet.Shuffle(PerRole.All).Take(OctetTwisterCount).ToList();
        OctetTwisters = overrides.OctetTwistersPin ?? rolledTwistersOctet;
        OctetTankLimitBreak3 = overrides.OctetTankLimitBreak3 ?? true;
        StartsWith = StartFromSetting.Of(overrides.StartFrom, UcobP3BahamutPrimeParts.All);
    }

    // The three's rim spots in Heavensfall, as bearings: adjacent, 45 degrees apart, clockwise in HeavensfallOrder.
    public float HeavensfallBearingOf(UcobP3Boss boss)
    {
        var first = 45f * (int)HeavensfallNaelSpot - 45f * HeavensfallOrder.ToList().IndexOf(UcobP3Boss.Nael);
        return Wrap360(first + 45f * HeavensfallOrder.ToList().IndexOf(boss));
    }

    // Each tower layout the sim plays: one under Nael and one at her +22.5, never one at her -22.5; one more adjacent
    // pair on her clockwise half and two on the other, as both logged pulls show. UNVERIFIED: the game's rule.
    public static readonly IReadOnlyList<IReadOnlyList<int>> HeavensfallTowerLayouts = TowerLayouts().ToList();

    private static IEnumerable<IReadOnlyList<int>> TowerLayouts()
    {
        for (var right = 2; right <= 6; right++)
            for (var first = 8; first <= 11; first++)
                for (var second = first + 2; second <= 13; second++)
                    yield return new[] { 0, 1, right, right + 1, first, first + 1, second, second + 1 };
    }

    // The Octet's spot of each boss or dragon, 0 north and clockwise.
    public int OctetSpotOf(UcobP3Flier flier) => OctetRim.ToList().IndexOf(flier);

    // The dragons in the order they dive: round the rim from Bahamut, skipping Nael and Twintania, clockwise when he
    // stands on an intercardinal and counter-clockwise on a cardinal. UNVERIFIED: the cardinal case (one logged Octet,
    // with him on an intercardinal).
    public IReadOnlyList<int> OctetDragonSpots
    {
        get
        {
            var his = OctetSpotOf(UcobP3Flier.Bahamut);
            var turn = OctetTurn;
            return Enumerable.Range(1, 7).Select(step => ((his + turn * step) % 8 + 8) % 8)
                .Where(spot => OctetRim[spot] is not (UcobP3Flier.Nael or UcobP3Flier.Twintania)).ToList();
        }
    }

    public int OctetTurn => OctetSpotOf(UcobP3Flier.Bahamut) % 2 == 1 ? 1 : -1;

    public PartyRole OctetDiveOf(UcobP3OctetDive dive) => OctetDives[(int)dive];

    // Each seat set to a marker takes it, the first seat set to one winning it; Bahamut's goes to the caster where no
    // seat is set to it and the caster is free, as in every logged Octet (UNVERIFIED as the game's rule); the rest go
    // round the rolled order.
    internal static IReadOnlyList<PartyRole> DealOctetDives(IReadOnlyList<PartyRole> order, IReadOnlyList<(PartyRole Role, UcobP3OctetDive Value)> forced)
    {
        var dealt = new PartyRole?[8];
        var taken = new HashSet<PartyRole>();
        foreach (var (seat, dive) in forced)
        {
            if (dealt[(int)dive] is not null || taken.Contains(seat)) continue;
            dealt[(int)dive] = seat;
            taken.Add(seat);
        }
        if (dealt[(int)UcobP3OctetDive.Bahamut] is null && !taken.Contains(PartyRole.CasterDps))
        {
            dealt[(int)UcobP3OctetDive.Bahamut] = PartyRole.CasterDps;
            taken.Add(PartyRole.CasterDps);
        }
        var free = new Queue<PartyRole>(order.Where(seat => !taken.Contains(seat)));
        for (var dive = 0; dive < dealt.Length; dive++) dealt[dive] ??= free.Dequeue();
        return dealt.Select(seat => seat!.Value).ToList();
    }

    private static float Wrap360(float bearing) => (bearing % 360f + 360f) % 360f;

    // The link a boss stands by in Fellruin.
    public WaymarkSlot FellruinLinkOf(UcobP3Boss boss) => (FellruinLinks.ToList().IndexOf(boss)) switch
    {
        0 => WaymarkSlot.A,
        1 => WaymarkSlot.B,
        _ => WaymarkSlot.C,
    };

    // The rolled order's first `count` among `order`, the seats set to take one first and those set to refuse one passed
    // over while others are left.
    internal static IReadOnlyList<PartyRole> Pick(IReadOnlyList<PartyRole> order, int count, IReadOnlyList<(PartyRole Role, UcobP3Mark Value)> forced)
    {
        var takes = forced.Where(pick => pick.Value == UcobP3Mark.Marked && order.Contains(pick.Role)).Select(pick => pick.Role);
        var refuses = forced.Where(pick => pick.Value == UcobP3Mark.NotMarked).Select(pick => pick.Role).ToHashSet();
        var picked = takes.Take(count).ToList();
        foreach (var seat in order.Where(seat => !refuses.Contains(seat) && !picked.Contains(seat)))
        {
            if (picked.Count == count) break;
            picked.Add(seat);
        }
        foreach (var seat in order.Where(seat => !picked.Contains(seat)))
        {
            if (picked.Count == count) break;
            picked.Add(seat);
        }
        return order.Where(picked.Contains).ToList();
    }
}
