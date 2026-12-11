using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ucob;
using AnoMech.Scenarios.Ucob.P4TwintaniaNael;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Ucob.P4TwintaniaNael.UcobP4TwintaniaNaelScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned: the first quote Dynamo, Raven Dive, Beam (the dive on the physical ranged, the beam on the first
// melee), the second Chariot, Beam, Raven Dive; the first Generate marks both melee and the physical ranged, the second
// both melee and the caster; each twister set's four as below.
//
//    A     Bahamut Prime's favour          A+1.42 both targetable, Twintania on the main tank, Nael on the off tank
//    A+9.58 Plummet and the first Claw     A+12.81 Liquid Hell x5 on the physical ranged, along the south-west rim
//    A+18.40 Generate (hatches in A ~A+19.8, B ~A+20.2, C ~A+22.6)    A+25.80 the first twisters
//    A+28.56 quote 1, its moves at +5.12 / +8.20 / +11.35             A+42.93 the second twisters
//    A+58.11 Death Sentence on the main tank, A+58.22 Ravensbeak on the off tank; the tanks swap at A+63.4
//    A+66.22 Plummet, A+66.34 the Claws    A+91.31 quote 2             A+131.98 Twin Fury; Nael falls at A+133.90
public class UcobP4TwintaniaNaelScenarioTests
{
    private static void Pin(UcobP4TwintaniaNaelStateOverrides o)
    {
        o.Quote1 = UcobP4Quote.DynamoDiveBeam;
        o.Quote2 = UcobP4Quote.ChariotBeamDive;
        o.HatchesPin = [[MeleeDpsA, MeleeDpsB, PhysRangedDps], [MeleeDpsA, MeleeDpsB, CasterDps]];
        o.Twisters =
        [
            [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps], [OffTank, ShieldHealer, MeleeDpsB, CasterDps],
            [MainTank, OffTank, MeleeDpsB, CasterDps], [RegenHealer, ShieldHealer, MeleeDpsA, PhysRangedDps],
        ];
        o.RavenDives = [PhysRangedDps, RegenHealer];
        o.Beams = [MeleeDpsA, CasterDps];
    }

    private static NegativeRun<UcobP4TwintaniaNaelScenario> Both(PartyRole player, Action<UcobP4TwintaniaNaelStateOverrides>? set = null)
        => Negative<UcobP4TwintaniaNaelScenario>(player)
            .Overrides<UcobP4TwintaniaNaelStateOverrides>(o => { Pin(o); set?.Invoke(o); });

    private static Vector2 Mark(WaymarkSlot slot)
    {
        var at = NeurolinksAndDivesWaymarks.First(mark => mark.Slot == slot).Offset;
        return new Vector2(at.X, at.Z);
    }

    private static float TwisterDrop(int set) => TwisterBarsAt[set] + TwistersDropAfter;

    // ---- The busters

    // The off tank never provokes Twintania after Death Sentence: her Plummet lands on the main tank's vulnerability.
    [Test]
    public void PlummetOnTheDeathSentenceTankKillsIt()
        => Both(OffTank)
            .FreezeAt(DeathSentencesAt[0] + 2f)
            .ShouldKill(ActionId.Plummet, MainTank);

    // The main tank walks off to the middle without provoking Nael after Ravensbeak: her Claws land on the off tank's
    // vulnerability.
    [Test]
    public void TheClawsOnTheRavensbeakTankKillIt()
        => Both(MainTank)
            .TeleportAt(RavensbeaksAt[0] + 2f, to: new(0f, 5f))
            .ShouldKill(ActionId.BahamutsClaw, OffTank);

    // ---- Liquid Hell

    // The baiter stops on the rim: the puddle shows under it.
    [Test]
    public void TheBaiterStandingInItsOwnPuddleBurnsToDeath()
        => Both(PhysRangedDps)
            .TeleportAt(LiquidHellsAt[0] - 0.3f, to: new(-10.9f, 15.56f))
            .ShouldDieOfStatus(StatusId.Burns, PhysRangedDps);

    // ---- Generate

    // The first melee's oviform finds it far from any neurolink.
    [Test]
    public void AnOviformSetOffOutsideANeurolinkWipesTheParty()
        => Both(MeleeDpsA)
            .TeleportAt(GeneratesAt[0] + 1f, to: new(-12f, -10f))
            .ShouldKill(ActionId.DeepHatch, PerRole.All.ToArray());

    // Four yalms west of neurolink A as the first melee's hatch goes off in it.
    [Test]
    public void ABystanderCaughtByAHatchDies()
        => Both(RegenHealer)
            .TeleportAt(GeneratesAt[0] + 2f, to: Mark(WaymarkSlot.A) + new Vector2(-4f, 0f))
            .ShouldKill(ActionId.Hatch, RegenHealer)
            .ShouldKillNoOneElse();

    // ---- Twisters

    [Test]
    public void StayingOnYourTwisterSetsItOff()
        => Both(ShieldHealer)
            .FreezeAt(TwisterDrop(1) - 0.5f)
            .ShouldKill(ActionId.TwisterSetOff, ShieldHealer);

    // ---- Her quotes

    [Test]
    public void LunarDynamoCatchesWhoeverStandsAwayFromHer()
        => Both(MeleeDpsA)
            .TeleportAt(QuotesAt[0] + QuoteMovesAfter[0] - 1f, to: new(0f, 5f))
            .ShouldKill(ActionId.LunarDynamo, MeleeDpsA);

    // The player stands on the physical ranged as the first quote's Raven Dive lands on it.
    [Test]
    public void RavenDiveKillsWhoeverShares()
        => Both(MeleeDpsB)
            .FreezeAt(QuotesAt[0] + QuoteMovesAfter[1] - 0.6f)
            .At(QuotesAt[0] + QuoteMovesAfter[1] - 0.3f, p => Stand(p, MeleeDpsB, p.Member(PhysRangedDps)!.Position))
            .ShouldKill(ActionId.RavenDive, MeleeDpsB);

    // The player walks off the first quote's Beam: the seven left share it and die.
    [Test]
    public void OneShortOfTheThermionicBeamKillsTheStack()
        => Both(PhysRangedDps)
            .TeleportAt(QuotesAt[0] + QuoteMovesAfter[2] - 1f, to: new(0f, 10f))
            .ShouldKill(ActionId.ThermionicBeam, AllBut(PhysRangedDps));

    [Test]
    public void IronChariotCatchesWhoeverStandsUnderHer()
        => Both(MeleeDpsA)
            .TeleportAt(QuotesAt[1] + QuoteMovesAfter[0] - 1f, to: new(5.5f, -9f))
            .ShouldKill(ActionId.IronChariot, MeleeDpsA);

    // ---- The whole phase

    [TestCase(MainTank)]
    [TestCase(OffTank)]
    [TestCase(RegenHealer)]
    [TestCase(ShieldHealer)]
    [TestCase(MeleeDpsA)]
    [TestCase(MeleeDpsB)]
    [TestCase(PhysRangedDps)]
    [TestCase(CasterDps)]
    public void ThePhasePlaysOutWithTheBotsInEverySeat(PartyRole player)
    {
        for (var i = 0; i < 15; i++)
        {
            var seed = Random.Shared.Next();
            var run = ScenarioRun.Execute(typeof(UcobP4TwintaniaNaelScenario), 0, seed, new ScenarioRunOptions
            {
                PlayerRole = player,
                WriteArtifactsOnFailure = false,
            });
            Assert.That(run.Passed, $"seed {seed}: {run}");
            Assert.That(run.Elapsed, Is.GreaterThan(TwintaniaFalls), $"seed {seed}: {run}");
        }
    }

    [Test]
    public void ThePinnedRollsPlayOutWithTheBots()
    {
        var run = ScenarioRun.Execute(typeof(UcobP4TwintaniaNaelScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((UcobP4TwintaniaNaelStateOverrides)o),
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(TwintaniaFalls), run.ToString);
    }

    // Each swings at its target from the moment it turns targetable, never closer together than the sheet's delay, and on
    // through the phase.
    [Test]
    public void BothSwingTheirAutoAttacks()
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(typeof(UcobP4TwintaniaNaelScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((UcobP4TwintaniaNaelStateOverrides)o),
            Probe = p => timeline ??= p.Fake.Timeline,
        });
        Assert.That(run.Passed, run.ToString);
        foreach (var (action, first) in new[] { (ActionId.TwintaniaAutoAttack, Targetable), (ActionId.NaelAutoAttack, A + 2.44f) })
        {
            var swings = timeline!.Rows
                .Where(r => r["kind"] == "ability" && r["id"] == $"{action}")
                .Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture))
                .Order()
                .ToArray();
            Assert.That(swings, Has.Length.GreaterThan(25), $"{action}");
            Assert.That(swings[0], Is.EqualTo(first).Within(0.1f), $"{action}");
            Assert.That(swings.Zip(swings.Skip(1), (a, b) => b - a), Has.All.GreaterThanOrEqualTo(3.0f), $"{action}");
            Assert.That(swings[^1], Is.GreaterThan(A + 120f), $"{action}");
        }
    }

    private static void Stand(ScenarioProbe p, PartyRole role, Vector3 at)
    {
        var member = p.Member(role)!;
        member.StopMoving();
        member.SetPosition(new Placement(at with { Y = 0f }, member.Rotation));
    }
}
