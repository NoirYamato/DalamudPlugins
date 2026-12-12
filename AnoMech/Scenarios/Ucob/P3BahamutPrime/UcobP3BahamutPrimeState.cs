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

    // The run's bosses and what the strat reads of the arena; the scenario sets them.
    internal SimEnemy? Bahamut { get; set; }
    internal SimEnemy? Nael { get; set; }
    internal SimEnemy? Twintania { get; set; }
    internal UcobNeurolinks Neurolinks { get; } = new();
    internal UcobLiquidHell LiquidHell { get; } = new();
    internal UcobPuddles Hypernovas { get; set; } = new(UcobP3BahamutPrimeScenario.HypernovaPuddle);
    internal List<SimTether> TempestWings { get; } = [];
    internal List<(Vector3 At, float Since)> HypernovaAims { get; } = [];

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
    }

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
