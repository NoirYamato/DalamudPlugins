using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ucob;
using AnoMech.Scenarios.Ucob.P3BahamutPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned. Quickmarch: he lines up north, (0, -22), Nael east of him and Twintania west; twisters under the
// main tank, the shield healer, the second melee and the caster; Megaflare's markers on both melee and the physical
// ranged, its bursts on both healers, the first melee and the physical ranged, its stack on the second melee; the shakers
// on both healers and the caster; the tethers on the first melee and the caster.
// Blackfire: Nael north, (0, -24), Twintania east and he south-west; the dive on the physical ranged; Megaflare's markers
// on the main tank, the regen healer, the first melee and the physical ranged, the stack on the first melee, so the off
// tank (45), the shield healer (135), the second melee (225) and the caster (315) take the towers; the Hypernovas on the
// off tank, the shield healer, the second melee and the caster in turn; the Beam on the second melee.
// Fellruin: he by neurolink A, Nael by B and Twintania by C; Raven Dive first, on the physical ranged; the tethers on the
// regen healer and the caster; the Meteor Streams on the main tank, the regen healer, the first melee and the caster.
public class UcobP3BahamutPrimeScenarioTests
{
    private static void Pin(UcobP3BahamutPrimeStateOverrides o)
    {
        o.QuickmarchSpot = UcobP3Compass.N;
        o.QuickmarchTwistersPin = [MainTank, ShieldHealer, MeleeDpsB, CasterDps];
        o.QuickmarchMarkedPin = [MeleeDpsA, MeleeDpsB, PhysRangedDps];
        o.QuickmarchSpreadsPin = [RegenHealer, ShieldHealer, MeleeDpsA, PhysRangedDps];
        o.QuickmarchStackOnPin = MeleeDpsB;
        o.QuickmarchTethersPin = [MeleeDpsA, CasterDps];
        o.BlackfireNaelSpot = UcobP3Compass.N;
        o.BlackfireDivePin = PhysRangedDps;
        o.BlackfireMarkedPin = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];
        o.BlackfireStackOnPin = MeleeDpsA;
        o.BlackfireHypernovasPin = [OffTank, ShieldHealer, MeleeDpsB, CasterDps];
        o.BlackfireBeamPin = MeleeDpsB;
        o.FellruinLinksPin = [UcobP3Boss.Bahamut, UcobP3Boss.Nael, UcobP3Boss.Twintania];
        o.FellruinQuote = UcobP3FellruinQuote.RavenDiveFirst;
        o.FellruinRavenDivePin = PhysRangedDps;
        o.FellruinTethersPin = [RegenHealer, CasterDps];
        o.FellruinMeteorsPin = [MainTank, RegenHealer, MeleeDpsA, CasterDps];
    }

    private static NegativeRun<UcobP3BahamutPrimeScenario> Prime(PartyRole player, Action<UcobP3BahamutPrimeStateOverrides>? set = null)
        => Negative<UcobP3BahamutPrimeScenario>(player)
            .Overrides<UcobP3BahamutPrimeStateOverrides>(o => { Pin(o); set?.Invoke(o); });

    private static UcobP3BahamutPrimeState State(ScenarioProbe p) => ((UcobP3BahamutPrimeScenario)p.Game.ActiveScenario!).State!;

    private static void Stand(ScenarioProbe p, PartyRole role, Vector3 at)
    {
        var member = p.Member(role)!;
        member.StopMoving();
        member.SetPosition(new Placement(at with { Y = 0f }, member.Rotation));
    }

    // ---- The transition

    // Ten yalms out from the middle as Seventh Umbral Era throws the party 11 y further.
    [Test]
    public void SeventhUmbralEraThrowsWhoeverStandsTooFarOutIntoTheWall()
        => Prime(MeleeDpsA)
            .TeleportAt(T - 1f, to: new(0f, 13f))
            .ShouldKill(TheEnvironment, MeleeDpsA);

    // A human the check reads, behind him with the party, the gauge emptied so the main tank has nothing to press.
    [Test]
    public void CalamitousBlazeKillsAHumanNoLimitBreakCovers()
        => Prime(RegenHealer)
            .WithMitigationChecks()
            .At(T - 3f, p => p.World.Party.LimitBreak.Set(0))
            .TeleportAt(T + 5f, to: BehindHim)
            .ShouldKill(ActionId.CalamitousBlaze, RegenHealer);

    [Test]
    public void TheMainTanksLimitBreak3CarriesAHumanThroughCalamitousBlaze()
    {
        var covered = false;
        var run = Run(RegenHealer, stopAt: T + 10f, mitigationChecks: true,
                      probe: p => { if (p.Crossed(CalamitousBlazeAt + 0.5f)) covered = TankPresses.LimitBreak3Up(p.World.Party.Get(RegenHealer)!); },
                      takeovers: [new Takeover(T + 5f, BehindHim)]);

        Assert.That(run.Passed, run.ToString);
        Assert.That(covered, Is.True, "the main tank's limit break 3 on the regen healer as Calamitous Blaze lands");
    }

    // ---- Between the trios

    // Beside the main tank, inside his breath.
    [Test]
    public void FlareBreathKillsANonTankInFrontOfHim()
        => Prime(MeleeDpsA)
            .TeleportAt(FlareBreathsAt[0] - 1f, to: new(7f, 1.5f))
            .ShouldKill(ActionId.FlareBreath, MeleeDpsA);

    // ---- Quickmarch

    [Test]
    public void MegaflareDiveCatchesWhoeverStaysInItsLine()
        => Prime(CasterDps)
            .TeleportAt(QuickmarchDiveBarsAt + 1f, to: new(0f, 5f))
            .ShouldKill(ActionId.MegaflareDive, CasterDps);

    [Test]
    public void LunarDiveCatchesWhoeverStaysInItsLine()
        => Prime(CasterDps)
            .TeleportAt(QuickmarchDiveBarsAt + 1f, to: new(10f, 5f))
            .ShouldKill(ActionId.LunarDive, CasterDps);

    [Test]
    public void StayingOnYourTwisterSetsItOff()
        => Prime(ShieldHealer)
            .FreezeAt(QuickmarchTwistersAt - 0.5f)
            .ShouldKill(ActionId.TwisterSetOff, ShieldHealer);

    // The caster, marked for nothing, stands on the first melee as its burst goes off.
    [Test]
    public void AMegaflareBurstKillsAnyoneElseInIt()
        => Prime(CasterDps)
            .FreezeAt(QuickmarchSpreadsAt - 0.6f)
            .At(QuickmarchSpreadsAt - 0.4f, p => Stand(p, CasterDps, p.Member(MeleeDpsA)!.Position))
            .ShouldKill(ActionId.MegaflareSpread, CasterDps);

    [Test]
    public void AMegaflarePuddleLandsWhereItsPlayerStood()
        => Prime(RegenHealer)
            .FreezeAt(QuickmarchPuddleBarsAt - 0.2f)
            .ShouldKill(ActionId.MegaflarePuddle, RegenHealer);

    [Test]
    public void MegaflaresStackTakenAloneKillsItsPlayer()
        => Prime(MeleeDpsB)
            .TeleportAt(QuickmarchStackAt - 1f, to: new(12f, 12f))
            .ShouldKill(ActionId.MegaflareStack, MeleeDpsB);

    // The regen healer stands on the shield healer: both are in both cones.
    [Test]
    public void TwoEarthShakersOnOnePlayerKillIt()
        => Prime(RegenHealer)
            .FreezeAt(QuickmarchShakersAt - 1.2f)
            .At(QuickmarchShakersAt - 1f, p => Stand(p, RegenHealer, p.Member(ShieldHealer)!.Position))
            .ShouldKill(ActionId.EarthShakerCone, RegenHealer, ShieldHealer);

    // The main tank stands still from the tethers on: the off tank takes one, and the other stays on its non-tank.
    [Test]
    public void TempestWingKillsANonTankStillHoldingItsTether()
        => Prime(MainTank)
            .FreezeAt(QuickmarchTethersAt + 0.1f)
            .ShouldKillSomeone(ActionId.TempestWing);

    [Test]
    public void TempestWingsBlastKillsWhoeverStandsByItsHolder()
        => Prime(PhysRangedDps)
            .FreezeAt(QuickmarchTempestWingAt)
            .At(QuickmarchTempestWingAt + 0.2f, p => Stand(p, PhysRangedDps, p.Member(OffTank)!.Position))
            .ShouldKill(ActionId.TempestWingBlast, PhysRangedDps);

    // ---- Blackfire

    // The physical ranged stands off to one side as its marker comes and is back with the party by the bar: he faces
    // the spot it left.
    [Test]
    public void MegaflareDiveAimsWhereItsPlayerStoodAsItsMarkerCame()
    {
        var aside = new Vector3(10f, 0f, 8f);
        float? facing = null, toAside = null;
        var run = Run(CasterDps, stopAt: BlackfireDiveBarAt + 0.5f, probe: p =>
        {
            if (p.Crossed(BlackfireDiveMarkerAt - 0.1f)) Stand(p, PhysRangedDps, aside);
            if (p.Crossed(BlackfireDiveMarkerAt + 0.05f)) Stand(p, PhysRangedDps, Vector3.Zero);
            if (!p.Crossed(BlackfireDiveBarAt + 0.2f) || State(p).Bahamut is not { } him) return;
            facing = BearingOf(him.Rotation);
            toAside = MathF.Atan2(aside.X - him.Position.X, -(aside.Z - him.Position.Z)) * 180f / MathF.PI;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(facing, Is.Not.Null);
        Assert.That(Math.Abs(((facing!.Value - toAside!.Value) % 360f + 540f) % 360f - 180f), Is.LessThan(1f), $"he faces {facing}, the spot is at {toAside}");
    }

    // The first Liquid Hell fell on the party in the middle; the first melee is put back in it once the Beam is shared.
    [Test]
    public void LiquidHellsPuddleBurnsWhoeverStandsInIt()
        => Prime(MeleeDpsA)
            .TeleportAt(BlackfireBeamAt + 0.8f, to: new(0f, 0.5f))
            .ShouldDieOfStatus(StatusId.Burns, MeleeDpsA);

    [Test]
    public void OneShortOfTheThermionicBeamKillsTheRest()
        => Prime(CasterDps)
            .TeleportAt(BlackfireBeamAt - 1f, to: new(15f, 0f))
            .ShouldKill(ActionId.ThermionicBeam, AllBut(CasterDps));

    // The shield healer never walks to its tower, the Hypernovas left to others so none lands on it.
    [Test]
    public void AnEmptyTowerBringsMegaflareStrike()
        => Prime(ShieldHealer, o => o.BlackfireHypernovasPin = [MeleeDpsA, PhysRangedDps, MeleeDpsB, CasterDps])
            .FreezeAt(BlackfireMarkersAt)
            .ShouldKill(ActionId.MegaflareStrike, PerRole.All.ToArray());

    [Test]
    public void MegaflaresStackTakenAloneKillsItsPlayerInBlackfireToo()
        => Prime(MeleeDpsA)
            .TeleportAt(BlackfireStackAt - 1f, to: new(0f, 16f))
            .ShouldKill(ActionId.MegaflareStack, MeleeDpsA);

    // The off tank stands still beside its tower as the first Hypernova lands on it.
    [Test]
    public void AHypernovasPuddleBleedsWhoeverStaysInIt()
        => Prime(OffTank)
            .FreezeAt(BlackfireHypernovasAt[0] - 0.5f)
            .ShouldDieOfStatus(StatusId.Bleeding, OffTank);

    // ---- Fellruin

    [Test]
    public void AethericProfusionKillsWhoeverStandsOutsideANeurolink()
        => Prime(CasterDps)
            .TeleportAt(FellruinProfusionAt + 2f, to: new(0f, 0f))
            .ShouldKill(ActionId.AethericProfusion, CasterDps);

    [Test]
    public void RavenDiveKillsWhoeverSharesIt()
        => Prime(MeleeDpsB)
            .FreezeAt(FellruinMovesAt[0] - 0.6f)
            .At(FellruinMovesAt[0] - 0.3f, p => Stand(p, MeleeDpsB, p.Member(PhysRangedDps)!.Position))
            .ShouldKill(ActionId.RavenDive, MeleeDpsB);

    // Seven yalms off Nael, to her side as seen from the middle, wherever Raven Dive took her.
    [Test]
    public void LunarDynamoCatchesWhoeverStandsAwayFromHer()
        => Prime(MeleeDpsA)
            .FreezeAt(FellruinMovesAt[1] - 0.8f)
            .At(FellruinMovesAt[1] - 0.6f, p =>
            {
                var her = State(p).Nael!.Position with { Y = 0f };
                var outward = Vector3.Normalize(her);
                Stand(p, MeleeDpsA, her + 7f * new Vector3(-outward.Z, 0f, outward.X));
            })
            .ShouldKill(ActionId.LunarDynamo, MeleeDpsA);

    [Test]
    public void AMeteorStreamKillsAnyoneElseInIt()
        => Prime(MeleeDpsB)
            .FreezeAt(FellruinMeteorsAt[0] - 0.4f)
            .At(FellruinMeteorsAt[0] - 0.2f, p => Stand(p, MeleeDpsB, p.Member(MeleeDpsA)!.Position))
            .ShouldKill(ActionId.MeteorStream, MeleeDpsB);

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
            var run = ScenarioRun.Execute(typeof(UcobP3BahamutPrimeScenario), 0, seed, new ScenarioRunOptions
            {
                PlayerRole = player,
                WriteArtifactsOnFailure = false,
            });
            Assert.That(run.Passed, $"seed {seed}: {run}");
            Assert.That(run.Elapsed, Is.GreaterThan(H), $"seed {seed}: {run}");
        }
    }

    [Test]
    public void ThePinnedRollsPlayOutWithTheBots()
    {
        var run = Run(CasterDps);
        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(H), run.ToString);
    }

    // His logged swings, each part counted from its own start: from the moment he turns targetable after the
    // transition, Flatten's bar holding one back; Quickmarch's three and the one Flatten held into Blackfire; Blackfire's
    // first, at once on the off tank in its tower; and Fellruin's, as its Gigaflare lands and across its Flatten.
    private static readonly (float From, float[] Swings)[] LoggedSwings =
    [
        (T, [11.04f, 14.08f, 17.11f, 20.14f, 27.20f]),
        (Q, [26.77f, 29.80f, 32.82f]),
        (B, [-1.24f, 22.62f]),
        (F, [28.56f, 31.59f, 34.62f, 37.65f, 44.69f, 47.71f, 50.74f]),
    ];

    [Test]
    public void HeSwingsHisAutoAttacksWhenThePullsShowThem()
    {
        SimTimeline? timeline = null;
        var run = Run(CasterDps, probe: p => timeline ??= p.Fake.Timeline);
        Assert.That(run.Passed, run.ToString);
        var swings = timeline!.Rows
            .Where(r => r["kind"] == "ability" && r["id"] == $"{ActionId.AutoAttack}")
            .Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture))
            .Order()
            .ToArray();
        foreach (var (from, logged) in LoggedSwings)
            foreach (var at in logged.Select(t => from + t))
                Assert.That(swings.Any(t => Math.Abs(t - at) <= 0.1f), $"a swing at {at:0.00} s; his swings: {string.Join(", ", swings.Select(t => t.ToString("0.00", CultureInfo.InvariantCulture)))}");
        Assert.That(swings.Zip(swings.Skip(1), (a, b) => b - a), Has.All.GreaterThanOrEqualTo(3.0f));
        foreach (var (start, resume) in new[] { (Q, SwingsResumeAt[1]), (B, SwingsResumeAt[2]), (F, SwingsResumeAt[3]) })
            Assert.That(swings.Where(t => t > start + 0.1f && t < resume - 0.1f), Is.Empty, $"between {start} and {resume}");
    }

    private static readonly Vector2 BehindHim = new(-5f, 0.7f);

    private static ScenarioRun Run(PartyRole player, float? stopAt = null, bool mitigationChecks = false, Action<ScenarioProbe>? probe = null,
        Takeover[]? takeovers = null)
        => ScenarioRun.Execute(typeof(UcobP3BahamutPrimeScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            StopAt = stopAt,
            Probe = probe,
            Overrides = o => Pin((UcobP3BahamutPrimeStateOverrides)o),
            UserActionsEnabled = mitigationChecks,
            Takeovers = takeovers ?? [],
        });
}
