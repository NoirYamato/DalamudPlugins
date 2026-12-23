using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P1Kefka;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadP1Constants;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Umad.UmadConstants.ActionId;

namespace AnoMech.Tests;

// Every roll up to Tele-trouncing is pinned: Pulse Wave throws the supports; true Blizzards in the north-west and
// south-east quarters; a true spread fire (the DPS north-east, the supports south-west); Wave Cannon on MT, H1, M1 and
// R1 of the west to east line H2 H1 OT MT M1 M2 R1 R2; Double-Trouble Trap on MT and M1, then OT and M2; the first
// Vitrophyres on the supports, the second on the DPS; both cleaves west.
//
//   15.68 Revolting Ruin on MT, north           35.78 Pulse Wave          38.13 Blizzard   38.94 fire
//   43.16 Wave Cannon   46.5 its towers         50.41 the first Trap stacks, at x -12 and 12
//   88.25 Gravitas in the north, untouchable until 115.9    92.26 Vitrophyre   102.15 and 115.2 the west half
//  119.08 the second Trap stacks, on the east side
public class UmadP1KefkaScenarioTests
{
    private const uint Holmgang = 43;

    private static void Pin(UmadP1KefkaStateOverrides o)
    {
        o.PulseWave = UmadP1Roles.Supports;
        o.FirstIceOrb = o.SecondIceOrb = o.ThirdIceOrb = UmadOrb.True;
        o.IceQuarters = [true, true, true];
        o.FirstFire = UmadP1Fire.Spread;
        o.FirstFireOrb = UmadOrb.True;
        o.FirstFireStacks = (RegenHealer, PhysRangedDps);
        o.SecondThunderOrb = UmadOrb.True;
        o.SecondThunder = (false, 0);
        o.WaveCannon = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];
        o.Trap = (MainTank, MeleeDpsA);
        o.TrapPasses =
        [
            [OffTank, MeleeDpsB, RegenHealer, ShieldHealer, PhysRangedDps, CasterDps, MainTank, MeleeDpsA],
            [MainTank, MeleeDpsA, RegenHealer, ShieldHealer, PhysRangedDps, CasterDps, OffTank, MeleeDpsB],
        ];
        o.FirstMeteors = UmadP1Roles.Supports;
        o.SecondMeteors = UmadP1Roles.Dps;
        o.FirstCleave = o.SecondCleave = UmadP1Half.West;
    }

    private static NegativeRun<UmadP1KefkaScenario> Kefka(PartyRole player, Action<UmadP1KefkaStateOverrides>? set = null)
        => Negative<UmadP1KefkaScenario>(player)
            .Overrides<UmadP1KefkaStateOverrides>(o => { Pin(o); set?.Invoke(o); });

    // ---- the tank hits

    [Test]
    public void RevoltingRuinKillsWhoeverStandsInItsConeBesideTheTank()
        => Kefka(MeleeDpsA)
            .TeleportAt(15f, to: new(3f, -6f))
            .ShouldKill(P1ActionId.RevoltingRuinIII, MeleeDpsA);

    [Test]
    public void AHumanTankWithNothingUpDiesToRevoltingRuin()
        => Kefka(MainTank)
            .WithMitigationChecks()
            .FreezeAt(12f)
            .ShouldKill(P1ActionId.RevoltingRuinIII, MainTank);

    [Test]
    public void AHumanTankUnderItsInvulnerabilityLivesThroughBothRuins()
    {
        var run = ScenarioRun.Execute(typeof(UmadP1KefkaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 25f,
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = true,
            Probe = p => { if (p.Crossed(14f)) TopP6HumanMitigation.PressNow(p.World, [Holmgang]); },
            Takeovers = [new Takeover(12f, new(0f, -5.5f))],
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheSecondRuinTurnsAtTheTankTheFirstWasOnAfterTheSwap()
    {
        var played = UmadPlayed.Of<UmadP1KefkaScenario, UmadP1KefkaStateOverrides>(Random.Shared.Next(), Pin, stopAt: 25f);
        var first = played.Abilities(P1ActionId.RevoltingRuinIII).Single();
        var second = played.Abilities(P1ActionId.RevoltingRuinIIISecond).Single();

        Assert.That(second["target"], Is.EqualTo(first["target"]));
    }

    // ---- the first Graven Image

    // Off the floor from anywhere in the south, where the client has the player fall.
    [Test]
    public void PulseWaveThrowsATetheredPlayerStraightAwayFromTheNorthStatue()
    {
        var landed = Vector3.Zero;
        var run = ScenarioRun.Execute(typeof(UmadP1KefkaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 37.5f,
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((UmadP1KefkaStateOverrides)o),
            Probe = p => { if (p.Crossed(37.2f)) landed = p.World.Party.Get(MainTank)!.Position; },
            Takeovers = [new Takeover(35.5f, new(0f, -5f))],
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(Vector3.Distance(landed, new Vector3(0f, 0f, 8f)), Is.LessThan(0.2f), $"landed at {landed}");
    }

    [Test]
    public void ATrueBlizzardKillsInTheQuartersItShows()
        => Kefka(CasterDps)
            .TeleportAt(37.5f, to: new(8f, 8f))
            .ShouldKill(ActionId.BlizzardIIIBlowout_Real, CasterDps);

    [Test]
    public void AFakeBlizzardKillsInTheQuartersItLeavesDark()
        => Kefka(CasterDps, o => o.FirstIceOrb = UmadOrb.Fake)
            .TeleportAt(37.5f, to: new(8f, 8f))
            .ShouldKill(ActionId.BlizzardIIIBlowout_FakeAnim, CasterDps);

    [Test]
    public void TwoSpreadFiresOnEachOtherKillBoth()
        => Kefka(MeleeDpsB)
            .TeleportAt(38.5f, to: new(16.5f, -3.5f))
            .ShouldKill(ActionId.FlagrantFireSpread, MeleeDpsB, CasterDps);

    [Test]
    public void AFireStackTakenAloneKillsItsTarget()
        => Kefka(PhysRangedDps, o => o.FirstFire = UmadP1Fire.Stack)
            .TeleportAt(38.5f, to: new(17f, -6f))
            .ShouldKill(ActionId.FlagrantFireStack, PhysRangedDps);

    [Test]
    public void TwoWaveCannonsThroughTheSamePlayersKillThem()
        => Kefka(PhysRangedDps)
            .TeleportAt(42.9f, to: new(3.2f, 0f))
            .ShouldKill(P1ActionId.WaveCannon, MeleeDpsA, PhysRangedDps);

    [Test]
    public void AWaveCannonTowerLeftEmptyWipesTheParty()
        => Kefka(OffTank)
            .TeleportAt(45.5f, to: new(0f, 17f))
            .ShouldKill(P1ActionId.UnmitigatedExplosion, PerRole.All);

    [Test]
    public void AWaveCannonTargetInATowerDies()
        => Kefka(MainTank)
            .TeleportAt(45.5f, to: new(-2.65f, 0f))
            .ShouldKill(P1ActionId.Explosion, MainTank);

    [Test]
    public void ATrapStackTakenAloneIsLost()
        => Kefka(MainTank)
            .TeleportAt(49.8f, to: new(0f, -12f))
            .ShouldFail();

    [Test]
    public void ATrapStackShortABodyKillsThoseWhoShareIt()
        => Kefka(OffTank)
            .TeleportAt(49.8f, to: new(0f, -12f))
            .ShouldKill(ActionId.DoubleTroubleTrapStack, RegenHealer, ShieldHealer);

    // One sharer dies to the short stack; the Trap did hit somebody, so it isn't lost.
    [Test]
    public void ATrapStackOnePlayerSharesKillsThemAndIsNotLost()
    {
        var run = ScenarioRun.Execute(typeof(UmadP1KefkaScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            StopAt = 52f,
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((UmadP1KefkaStateOverrides)o),
            Takeovers = [new(49.8f, new(0f, -12f)), new(50.35f, new(0f, 0f), Bot: ShieldHealer)],
        });

        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), Is.EqualTo(new[] { (RegenHealer, (uint?)ActionId.DoubleTroubleTrapStack) }), run.ToString);
            Assert.That(run.MechanicFailures, Is.Empty);
        });
    }

    // ---- the second Graven Image

    [Test]
    public void TwoVitrophyresOnTheSamePlayersKillThem()
        => Kefka(OffTank)
            .TeleportAt(91.9f, to: new(6.1f, -0.2f))
            .ShouldKill(P1ActionId.Vitrophyre, MainTank, OffTank);

    [Test]
    public void SteppingInAPuddleTooEarlyWipesTheParty()
        => Kefka(PhysRangedDps)
            .TeleportAt(105f, to: new(0f, -9f))
            .ShouldKill(P1ActionId.GravitationalExplosionEarly, PerRole.All);

    [Test]
    public void TheHalfTheStatuesOrbIsOverKills()
        => Kefka(CasterDps)
            .TeleportAt(101.7f, to: new(-6f, 8f))
            .ShouldKill(P1ActionId.GravitationalWave, CasterDps);

    [Test]
    public void StandingInBothTrapStacksKills()
        => Kefka(RegenHealer)
            .TeleportAt(118.7f, to: new(5.5f, -0.5f))
            .ShouldKill(ActionId.DoubleTroubleTrapStack, RegenHealer);

    [Test]
    public void EveryPuddleGoesOffTakenAndNoneIsLeftToTheEnd()
    {
        var played = UmadPlayed.Of<UmadP1KefkaScenario, UmadP1KefkaStateOverrides>(Random.Shared.Next(), Pin, stopAt: 130f);

        Assert.Multiple(() =>
        {
            Assert.That(played.Abilities(P1ActionId.GravityIII), Has.Count.EqualTo(8));
            Assert.That(played.Abilities(P1ActionId.GravitationalExplosionEarly), Is.Empty);
            Assert.That(played.Abilities(P1ActionId.GravitationalExplosionLate), Is.Empty);
        });
    }

    // ---- the whole phase

    [Test]
    public void OneKefkaPlaysThePhaseThroughToTeleTrouncing()
    {
        var spawned = 0;
        var run = ScenarioRun.Execute(typeof(UmadP1KefkaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            StopAt = 155f,
            Probe = p =>
            {
                if (p.Crossed(150f)) spawned = p.World.Children.OfType<SimEnemy>().Count(enemy => enemy.BNpcBaseId == UmadConstants.BNpcBaseId.KefkaP3);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(spawned, Is.EqualTo(1));
    }

    [Test]
    public void ThePhasePlaysOutWithTheBotsInEverySeat([Values] PartyRole player)
        => UmadPlayed.Of<UmadP1KefkaScenario, UmadP1KefkaStateOverrides>(Random.Shared.Next(), player: player);

    [Test]
    public void ALaterStartPlaysAsAWholeRunDoes(
        [Values(UmadP1KefkaPart.GravenImageOne, UmadP1KefkaPart.GravenImageTwo, UmadP1KefkaPart.TeleTrouncing)] UmadP1KefkaPart part)
    {
        var seed = Random.Shared.Next();
        var whole = UmadPlayed.Of<UmadP1KefkaScenario, UmadP1KefkaStateOverrides>(seed, player: MainTank);
        var later = UmadPlayed.Of<UmadP1KefkaScenario, UmadP1KefkaStateOverrides>(seed, o => o.StartFrom = part, MainTank);

        UmadPlayed.SameFrom(whole, later, UmadP1KefkaParts.FightClock(part));
    }
}
