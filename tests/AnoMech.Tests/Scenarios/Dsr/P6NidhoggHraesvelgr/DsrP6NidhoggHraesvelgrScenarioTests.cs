using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using AnoMech.Scenarios.Dsr.P6WrothFlames;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;
using static AnoMech.Tests.DsrP6Runs;
using static AnoMech.Tests.NegativeRun;
using Part = AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6NidhoggHraesvelgrPart;

namespace AnoMech.Tests;

// One mistake at a time on the pinned roll (DsrP6Runs), each part played alone and every time on the phase's own clock.
public class DsrP6NidhoggHraesvelgrScenarioTests
{
    private sealed class Mistake(PartyRole player, Part part, Action<DsrP6NidhoggHraesvelgrStateOverrides>? tweak = null)
    {
        private readonly NegativeRun<DsrP6NidhoggHraesvelgrScenario> run =
            Negative<DsrP6NidhoggHraesvelgrScenario>(player).Overrides(Only(part, tweak));

        private readonly float startsAt = DsrP6NidhoggHraesvelgrParts.FightClock(part);

        public Mistake Stands(float at, float x, float z)
        {
            run.TeleportAt(at - startsAt, new Vector2(x, z));
            return this;
        }

        public Mistake StopsAt(float at)
        {
            run.FreezeAt(at - startsAt);
            return this;
        }

        public Mistake BotStands(float at, PartyRole bot, float x, float z)
        {
            run.MoveBotAt(at - startsAt, bot, new Vector2(x, z));
            return this;
        }

        public Mistake When(float at, Action<ScenarioProbe> setUp)
        {
            run.At(at - startsAt, setUp);
            return this;
        }

        public NegativeRun<DsrP6NidhoggHraesvelgrScenario> Run => run;
    }

    // The dragon's own place and a hit's reach, for the spots below: Nidhogg at x -22, Hraesvelgr at x 22.
    // First Wyrmsbreath, breaths 18.63: H1 and H2 south-west, R1 and R2 south-east, M1 and M2 south of the middle.

    [Test]
    public void OneBreathAloneBoilsOrFreezesAndFailsTheFirstTime()
        => new Mistake(RegenHealer, Part.Wyrmsbreath).Stands(18.4f, 14f, -7f)
            .Run.ShouldFail();

    [Test]
    public void TwoOfTheSameBreathKillEveryoneInBoth()
        => new Mistake(MeleeDpsA, Part.Wyrmsbreath).Stands(18.4f, -5.4f, 17.8f)
            .Run.ShouldKill(P6ActionId.FlameBreath, RegenHealer, ShieldHealer, MeleeDpsA);

    [Test]
    public void ATetherFarTooShortKillsItsHolder()
        => new Mistake(RegenHealer, Part.Wyrmsbreath).Stands(18.4f, -12f, 15f)
            .Run.ShouldKill(P6ActionId.FlameBreath, RegenHealer);

    [Test]
    public void SwirlingBlizzardLeavesTheInner20Yalms()
        => new Mistake(OffTank, Part.Wyrmsbreath).Stands(18.1f, 15.5f, -15.5f)
            .Run.ShouldKill(P6ActionId.SwirlingBlizzard, OffTank);

    [Test]
    public void TheGlowingMouthBreathesStraightAhead()
        => new Mistake(OffTank, Part.Wyrmsbreath).Stands(18.4f, 0f, 0f)
            .Run.ShouldKill(P6ActionId.HolyBreath, OffTank);

    [Test]
    public void StaggeringBreathKillsWhoeverStandsByTheOtherDragonsTank()
        => new Mistake(MeleeDpsB, Part.Wyrmsbreath).Stands(18.4f, -8f, -8f)
            .Run.ShouldKill(P6ActionId.StaggeringBreath, MeleeDpsB);

    [Test]
    public void WithBothMouthsGlowingTheTanksShareTheOrbs()
        => new Mistake(OffTank, Part.Wyrmsbreath, o => o.FirstGlow = DsrP6Glow.Both).Stands(18.4f, 12f, -13f)
            .Run.ShouldKill(P6ActionId.DarkOrb, MainTank).ShouldKill(P6ActionId.HolyOrb, OffTank);

    [Test]
    public void TheOrbsAreTheTanksAlone()
        => new Mistake(MeleeDpsB, Part.Wyrmsbreath, o => o.FirstGlow = DsrP6Glow.Both).Stands(18.4f, 0f, 0f)
            .Run.ShouldKill(P6ActionId.DarkOrb, MeleeDpsB);

    [Test]
    public void MortalVowIsForOneAlone()
        => new Mistake(PhysRangedDps, Part.Wyrmsbreath).Stands(25.6f, -6.5f, 4f)
            .Run.ShouldFail();

    // Akh Afah, hits 37.16: H1's light party north of the middle, H2's south.

    [Test]
    public void ThreeLiveThroughAnAkhAfah()
        => Survives(MeleeDpsA, Part.AkhAfahAndHallowedWings, 37.0f, new Vector2(15f, 0f), stopAt: 42f);

    [Test]
    public void TwoDoNot()
        => new Mistake(MeleeDpsA, Part.AkhAfahAndHallowedWings).Stands(37.0f, 15f, 0f).BotStands(37.0f, MainTank, -15f, 0f)
            .Run.ShouldKill(P6ActionId.NidhoggAkhAfahHit, RegenHealer, PhysRangedDps).ShouldKillNoOneElse();

    [Test]
    public void NobodyLivesInBothStacks()
        => new Mistake(RegenHealer, Part.AkhAfahAndHallowedWings).Stands(37.0f, 0f, 4.5f)
            .Run.ShouldKill(P6ActionId.NidhoggAkhAfahHit, RegenHealer, ShieldHealer, OffTank, MeleeDpsB, CasterDps);

    // The first Hallowed Wings, 51.07: the north half, and Nidhogg down the west one at 51.34. The tanks take the plumes
    // nearest Hraesvelgr, the party stands at (2.6, 11).

    [Test]
    public void TheHalfUnderTheRaisedWingKills()
        => new Mistake(PhysRangedDps, Part.AkhAfahAndHallowedWings).Stands(50.9f, 2f, -10f)
            .Run.ShouldKill(P6ActionId.RightWingHit, PhysRangedDps);

    [Test]
    public void NidhoggsHalfKills()
        => new Mistake(PhysRangedDps, Part.AkhAfahAndHallowedWings).Stands(50.9f, -8f, 12f)
            .Run.ShouldKill(P6ActionId.NidhoggCauterize, PhysRangedDps);

    [Test]
    public void APlumeOnADpsKills()
        => new Mistake(PhysRangedDps, Part.AkhAfahAndHallowedWings).Stands(50.9f, 9.9f, 2f)
            .Run.ShouldKill(P6ActionId.HallowedPlume, PhysRangedDps);

    [Test]
    public void TwoPlumesAtOnceKillBothTanks()
        => new Mistake(MainTank, Part.AkhAfahAndHallowedWings).Stands(50.9f, 20f, 5f).BotStands(50.9f, OffTank, 20f, 3f)
            .Run.ShouldKill(P6ActionId.HallowedPlume, MainTank, OffTank);

    // M1 passes the Vow to the main tank in the middle at 59.87.

    [Test]
    public void TheVowWithNobodyByItGoesBackToNidhogg()
    {
        var grown = new List<ushort>();
        new Mistake(MeleeDpsA, Part.AkhAfahAndHallowedWings).Stands(59.8f, 0f, -18f)
            .When(60.5f, p => grown.AddRange(Scenario(p).State!.Nidhogg!.ActiveStatuses.Select(status => status.StatusId)))
            .Run.ShouldFail();
        Assert.That(grown, Is.SupersetOf(new[] { StatusId.DamageUp, StatusId.VulnerabilityDown }));
    }

    [Test]
    public void TheVowIsPassedToOneAlone()
        => new Mistake(CasterDps, Part.AkhAfahAndHallowedWings).Stands(59.8f, 0f, 2f)
            .Run.ShouldFail();

    // Wroth Flames. The second orbs burst north-west at 81.2, Hraesvelgr dives the east lane at 76.2, the Akh Morn hits at
    // 76.13, 77.8, 79.4 and 80.9 each leave a fire a second later, and Hot Tail comes at 88.8, the flames at 89.95.

    [Test]
    public void AFlameBlastCostsADamageDownAndNoLife()
    {
        var held = new List<ushort>();
        var run = Broken(MainTank, Part.WrothFlames, 81.1f, new Vector2(-19f, -13f), stopAt: 82.5f, probe: p =>
        {
            if (p.Time > 81.9f - 60.9f && held.Count == 0) held.AddRange(p.Member(MainTank)!.ActiveStatuses.Select(status => status.StatusId));
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty);
            Assert.That(run.MechanicFailures, Is.Not.Empty);
            Assert.That(held, Does.Contain(StatusId.DamageDown));
        });
    }

    [Test]
    public void HraesvelgrsLaneKills()
        => new Mistake(CasterDps, Part.WrothFlames).Stands(75.92f, 11f, 0f)
            .Run.ShouldKill(ActionId.HraesvelgrCauterize, CasterDps);

    [Test]
    public void StandingOnInAnAkhMornFireKills()
        => new Mistake(CasterDps, Part.WrothFlames).StopsAt(76.5f)
            .Run.ShouldDieOfStatus(StatusId.Bleeding, CasterDps);

    [Test]
    public void AkhMornShortOfOneKills()
        => new Mistake(CasterDps, Part.WrothFlames).Stands(75.7f, -14f, 0f)
            .Run.ShouldKillSomeone(ActionId.AkhMorn);

    [Test]
    public void HotTailTakesTheMiddleBand()
        => new Mistake(OffTank, Part.WrothFlames).Stands(88.6f, 14f, 6f)
            .Run.ShouldKill(ActionId.HotTailHit, OffTank);

    [Test]
    public void HotWingLeavesOnlyTheMiddleBand()
        => new Mistake(OffTank, Part.WrothFlames, o => o.FirstBand = DsrP6Band.HotWing).Stands(88.6f, 14f, 6f)
            .Run.ShouldKill(ActionId.HotWingHit, OffTank);

    [Test]
    public void TwoSpreadsTooNearKillBoth()
        => new Mistake(PhysRangedDps, Part.WrothFlames).When(89.6f, p => Joins(p, PhysRangedDps, MeleeDpsA))
            .Run.ShouldKill(ActionId.SpreadingFlames, MeleeDpsA, PhysRangedDps);

    // UNVERIFIED in the fight too: everyone gets the Pyre's Damage Down, and the holder his own flames had burnt dies.
    [Test]
    public void EntangledFlamesAloneFailTheParty()
        => new Mistake(OffTank, Part.WrothFlames).Stands(89.5f, 10f, 10f)
            .Run.ShouldKillSomeone(ActionId.EntangledFlames);

    // The second pair: Akh Afah's hits 106.38, the south half and Hot Wing at 119.5, the plumes on the two farthest.

    [Test]
    public void TheSecondAkhAfahTakesALightPartyOnEachHealerToo()
        => new Mistake(MeleeDpsB, Part.SecondAkhAfah).Stands(106.2f, 15f, 0f).BotStands(106.2f, OffTank, -15f, 0f)
            .Run.ShouldKill(P6ActionId.NidhoggAkhAfahHit, ShieldHealer, CasterDps).ShouldKillNoOneElse();

    [Test]
    public void TheSouthHalfKillsTheSecondTime()
        => new Mistake(PhysRangedDps, Part.SecondAkhAfah).Stands(119.3f, 14f, 3f)
            .Run.ShouldKill(P6ActionId.LeftWingHit, PhysRangedDps);

    [Test]
    public void HotWingUnderTheSecondWingsLeavesTheMiddleBand()
        => new Mistake(PhysRangedDps, Part.SecondAkhAfah).Stands(118.9f, 14f, -8f)
            .Run.ShouldKill(ActionId.HotWingHit, PhysRangedDps);

    [Test]
    public void WithHisHeadUpThePlumesGoToTheTwoFarthest()
        => new Mistake(PhysRangedDps, Part.SecondAkhAfah).Stands(119.4f, -21f, -2f)
            .Run.ShouldKillSomeone(P6ActionId.HallowedPlume);

    // The second Wyrmsbreath, breaths 138.96: nobody may cleanse. The dives at 151.47 want Freezing in Nidhogg's lane,
    // west here, and Boiling in Hraesvelgr's.

    [Test]
    public void TheSecondTimeTheSameBreathTwiceStillKills()
        => new Mistake(MeleeDpsA, Part.SecondWyrmsbreath).When(138.8f, p => Joins(p, MeleeDpsA, MeleeDpsB))
            .Run.ShouldKill(P6ActionId.FlameBreath, MeleeDpsA, MeleeDpsB);

    [Test]
    public void BoilingUnderNidhoggsDiveKills()
        => new Mistake(MeleeDpsA, Part.SecondWyrmsbreath).Stands(149.7f, -7.3f, -8.7f)
            .Run.ShouldKill(P6ActionId.NidhoggCauterize, MeleeDpsA).ShouldKillNoOneElse();

    [Test]
    public void NoDebuffAtAllUnderADiveKillsToo()
        => new Mistake(MainTank, Part.SecondWyrmsbreath).When(145f, p => p.Member(PhysRangedDps)!.RemoveStatus(P6StatusId.Freezing))
            .Run.ShouldKillSomeone(P6ActionId.NidhoggCauterize).ShouldKillNoOneElse();

    [Test]
    public void ATankIsInFrontOfEachDive()
        => new Mistake(PhysRangedDps, Part.SecondWyrmsbreath).Stands(149.7f, -9f, -21.5f)
            .Run.ShouldKill(P6ActionId.NidhoggCauterize, PhysRangedDps, MainTank);

    [Test]
    public void TheFirstStepUnderPyreticFailsAndTheSecondKills()
    {
        new Mistake(MeleeDpsA, Part.SecondWyrmsbreath).StopsAt(149.7f).When(150.5f, p => Steps(p, MeleeDpsA))
            .Run.ShouldFail();
        new Mistake(MeleeDpsA, Part.SecondWyrmsbreath).StopsAt(149.4f).When(150.3f, p => Steps(p, MeleeDpsA)).When(151.4f, p => Steps(p, MeleeDpsA))
            .Run.ShouldDieOfStatus(P6StatusId.Pyretic, MeleeDpsA);

        static void Steps(ScenarioProbe p, PartyRole role)
        {
            var member = p.Member(role)!;
            member.SetPosition(new Placement(member.Position + new Vector3(0f, 0f, 0.5f), member.Rotation));
        }
    }

    [Test]
    public void ATouchdownKillsNearIt()
        => new Mistake(PhysRangedDps, Part.SecondWyrmsbreath).Stands(158.3f, 0f, -4f)
            .Run.ShouldKill(P6ActionId.TouchdownHit, PhysRangedDps).ShouldKillNoOneElse();

    // With "Require tank mitigation" on, a human tank who presses nothing.
    [Test]
    public void StaggeringBreathAPlumeAndTheFrontOfADiveWantMitigation()
    {
        new Mistake(MainTank, Part.Wyrmsbreath).Stands(18.4f, -13.2f, -13.2f).Run.WithMitigationChecks()
            .ShouldKill(P6ActionId.StaggeringBreath, MainTank);
        new Mistake(OffTank, Part.AkhAfahAndHallowedWings).Stands(50.9f, 20.2f, 2.4f).Run.WithMitigationChecks()
            .ShouldKill(P6ActionId.HallowedPlume, OffTank);
        new Mistake(MainTank, Part.SecondWyrmsbreath).Stands(149.4f, -9f, -19.7f).Run.WithMitigationChecks()
            .ShouldKill(P6ActionId.NidhoggCauterize, MainTank).ShouldKillNoOneElse();
    }

    // A kill of Hraesvelgr's own breaks his oath, and his Akh Afah then kills its whole light party. In god mode, since a
    // real death ends the run before that.
    [Test]
    public void AKillOfHraesvelgrsBreaksHisOath()
    {
        var before = new List<ushort>();
        var after = new List<ushort>();
        var run = Broken(OffTank, Part.Wyrmsbreath, 18.4f, new Vector2(0f, 0f), stopAt: 38.5f, godMode: true, probe: p =>
        {
            var worn = Scenario(p).State!.Hraesvelgr!.ActiveStatuses.Select(status => status.StatusId);
            if (p.Crossed(18.0f + 3.5f)) before.AddRange(worn);
            if (p.Crossed(19.8f + 3.5f)) after.AddRange(worn);
        }, tweak: o => o.Parts = null);
        Assert.Multiple(() =>
        {
            Assert.That(before, Does.Contain(P6StatusId.SolemnVow).And.Not.Contain(StatusId.DamageUp));
            Assert.That(after, Is.SupersetOf(new[] { StatusId.DamageUp, StatusId.VulnerabilityDown }).And.Not.Contain(P6StatusId.SolemnVow));
            Assert.That(run.Warnings.Where(warning => warning.Contains("broke his oath")).Select(warning => warning.Split("Kill: ")[1].Split(' ')[0]),
                Is.EquivalentTo(new[] { $"{ShieldHealer}", $"{MeleeDpsB}", $"{CasterDps}" }));
        });
    }

    private static void Joins(ScenarioProbe p, PartyRole role, PartyRole other)
        => p.Member(role)!.SetPosition(new Placement(p.Member(other)!.Position, 0f));

    private static ScenarioRun Broken(PartyRole player, Part part, float at, Vector2 to, float stopAt, Action<ScenarioProbe>? probe = null,
        Action<DsrP6NidhoggHraesvelgrStateOverrides>? tweak = null, bool godMode = false)
    {
        var startsAt = DsrP6NidhoggHraesvelgrParts.FightClock(part);
        return ScenarioRun.Execute(typeof(DsrP6NidhoggHraesvelgrScenario), 0, 9, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false, PlayerRole = player, StopAt = stopAt - startsAt, GodMode = godMode,
            Takeovers = [new Takeover(at - startsAt, to)],
            Overrides = o => Only(part, tweak)((DsrP6NidhoggHraesvelgrStateOverrides)o),
            Probe = probe,
        });
    }

    private static void Survives(PartyRole player, Part part, float at, Vector2 to, float stopAt)
    {
        var run = Broken(player, part, at, to, stopAt);
        Assert.That(run.Passed, run.ToString);
    }
}
