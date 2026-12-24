using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Dsr;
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

    // The first fire shows at 77.1 and burns 6 y round from 2.2 s later; the last shows at 81.9.
    [Test]
    public void AnAkhMornFireHurtsNobodyWhileItsNew()
    {
        var run = Broken(CasterDps, Part.WrothFlames, 76.5f, null, stopAt: 79.4f, probe: p =>
        {
            if (p.Crossed(79.2f - 60.9f)) Joins(p, CasterDps, MeleeDpsB);
        });
        Assert.That(run.Passed, run.ToString);
    }

    [TestCase(6.2f, false)]
    [TestCase(5.8f, true)]
    public void AnAkhMornFireReaches6Yalms(float away, bool burns)
    {
        var run = Broken(CasterDps, Part.WrothFlames, 84.6f, null, stopAt: 85.4f, probe: p =>
        {
            if (!p.Crossed(84.8f - 60.9f)) return;
            var last = p.World.Children.OfType<SimEventObject>().Last(fire => fire.EObjRowId == EObjId.AkhMornFire).Position;
            p.Member(CasterDps)!.SetPosition(new Placement(last + new Vector3(0f, 0f, -MathF.Sign(last.Z) * away), 0f));
        });
        Assert.That(run.Deaths.Select(death => (death.Role, death.StatusId)),
            Is.EqualTo(burns ? new[] { (CasterDps, (ushort?)StatusId.Bleeding) } : []), run.ToString);
    }

    [Test]
    public void GodModeCountsAFireOnce()
    {
        var run = Broken(CasterDps, Part.WrothFlames, 76.5f, null, stopAt: 83f, godMode: true);
        Assert.That(run.Warnings.Count(warning => warning.Contains($"Kill: {CasterDps}") && warning.Contains("Akh Morn fire")), Is.EqualTo(1), run.ToString);
    }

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

    // Hraesvelgr is 25 y up the lane: a melee's auto-attack doesn't reach him, a bard's does and swings once.
    [TestCase(MeleeDpsA, false)]
    [TestCase(PhysRangedDps, true)]
    public void AutoAttackLeftOnUnderPyreticCountsWhenItReachesADragon(PartyRole seat, bool swings)
    {
        FakePlayerPresses? presses = null;
        var run = Broken(seat, Part.SecondWyrmsbreath, 149.9f, null, stopAt: 151.4f, tweak: o =>
        {
            o.SecondTether[MeleeDpsB] = DsrP6Breath.Ice;
            o.SecondTether[PhysRangedDps] = DsrP6Breath.Fire;
        }, probe: p =>
        {
            presses ??= FakePlayerPresses.Install();
            presses.IsAutoAttacking = p.Time > 150f - DsrP6NidhoggHraesvelgrParts.FightClock(Part.SecondWyrmsbreath);
        });
        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(run.MechanicFailures.Any(failure => failure.Reason.Contains("Pyretic")), Is.EqualTo(swings), run.ToString);
    }

    // The strat sends the others under the dives at 145.9.
    [Test]
    public void ABotHoldsStillUnderPyretic()
    {
        var held = new List<Vector2>();
        Clears(Only(Part.SecondWyrmsbreath), stopAt: 148f - DsrP6NidhoggHraesvelgrParts.FightClock(Part.SecondWyrmsbreath), probe: p =>
        {
            var startsAt = Scenario(p).State!.StartsAt;
            if (p.Crossed(145f - startsAt)) p.Member(MeleeDpsB)!.AddStatus(P6StatusId.Pyretic, 10f);
            if (p.Time > 145f - startsAt) held.Add(Flat(p.Member(MeleeDpsB)!.Position));
        });
        Assert.That(held.Distinct().Count(), Is.EqualTo(1));
    }

    [Test]
    public void OnlyATankIsToldOfTheInvulnerabilityItLacked()
    {
        var causes = Broken(PhysRangedDps, Part.SecondWyrmsbreath, 149.7f, new Vector2(-9f, -21.5f), stopAt: 153f).Deaths.Select(death => death.Cause).ToList();
        Assert.That(causes, Is.Not.Empty);
        Assert.That(causes, Has.None.Contains("no Hallowed Ground"));
    }

    // With "Require tank mitigation" on, a human tank who presses nothing, and one on a healer's job who has nothing to press.
    [TestCase(MainTank, Part.Wyrmsbreath, 18.4f, -13.2f, -13.2f, P6ActionId.StaggeringBreath)]
    [TestCase(OffTank, Part.AkhAfahAndHallowedWings, 50.9f, 20.2f, 2.4f, P6ActionId.HallowedPlume)]
    [TestCase(MainTank, Part.SecondWyrmsbreath, 149.4f, -9f, -19.7f, P6ActionId.NidhoggCauterize)]
    public void StaggeringBreathAPlumeAndTheFrontOfADiveWantMitigationOfATanksJob(PartyRole seat, Part part, float at, float x, float z, uint buster)
    {
        new Mistake(seat, part).Stands(at, x, z).Run.WithMitigationChecks().ShouldKill(buster, seat).ShouldKillNoOneElse();
        new Mistake(seat, part).Stands(at, x, z).When(DsrP6NidhoggHraesvelgrParts.FightClock(part) + 0.1f, p => p.Fake.BattleCharas.Player.ClassJob = (byte)JobId.WhiteMage)
            .Run.WithMitigationChecks().ShouldKillNoOneElse();
    }

    // Nidhogg swings first of the two together, and Hraesvelgr alone.
    [TestCase(Part.AkhAfahAndHallowedWings, 56f, P6ActionId.NidhoggSwing, "Nidhogg's")]
    [TestCase(Part.WrothFlames, 61.9f, P6ActionId.HraesvelgrSwing, "Hraesvelgr's")]
    public void ADragonsSwingPastTheTanksIsPutDownToTheirDeaths(Part part, float tanksFall, uint swing, string whose)
    {
        var run = Broken(CasterDps, part, tanksFall, null, stopAt: tanksFall + 2f, probe: p =>
        {
            if (p.Crossed(tanksFall - DsrP6NidhoggHraesvelgrParts.FightClock(part))) p.DownWithBothTanks();
        });
        Assert.That(run.Deaths.Where(death => death.ActionId == swing).Select(death => death.Cause),
            Is.Not.Empty.And.All.Contains($"{whose} swing goes at whoever is left once both tanks are down"), run.ToString);
    }

    // Only a real one: with God Mode on nobody dies of it.
    [TestCase(false)]
    [TestCase(true)]
    public void AKillOfHraesvelgrsBreaksHisOath(bool godMode)
    {
        var before = new List<ushort>();
        var after = new List<ushort>();
        Broken(OffTank, Part.Wyrmsbreath, 18.4f, new Vector2(0f, 0f), stopAt: 20.5f, godMode: godMode, probe: p =>
        {
            var worn = Scenario(p).State!.Hraesvelgr!.ActiveStatuses.Select(status => status.StatusId);
            if (p.Crossed(18.0f + 3.5f)) before.AddRange(worn);
            if (p.Crossed(19.8f + 3.5f)) after.AddRange(worn);
        }, tweak: o => o.Parts = null);
        Assert.Multiple(() =>
        {
            Assert.That(before, Does.Contain(P6StatusId.SolemnVow).And.Not.Contain(StatusId.DamageUp));
            if (godMode) Assert.That(after, Does.Contain(P6StatusId.SolemnVow).And.Not.Contain(StatusId.DamageUp));
            else Assert.That(after, Is.SupersetOf(new[] { StatusId.DamageUp, StatusId.VulnerabilityDown }).And.Not.Contain(P6StatusId.SolemnVow));
        });
    }

    [Test]
    public void OnceItIsBrokenHisAkhAfahKillsItsWholeLightParty()
    {
        var run = Broken(MainTank, Part.AkhAfahAndHallowedWings, 38.4f, null, stopAt: 38.5f, probe: p =>
        {
            if (p.Crossed(1f)) Scenario(p).State!.Hraesvelgr!.AddStatus(StatusId.DamageUp);
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { OffTank, ShieldHealer, MeleeDpsB, CasterDps }), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Cause), Is.All.Contains("broke his oath"));
        });
    }

    // Two in one ice cone at 18.63, his Staggering Breath 0.02 s behind: nobody has died yet as it goes out.
    [Test]
    public void AHitAlreadyOnItsWayIsTheOneHeSworeToGive()
        => new Mistake(MeleeDpsB, Part.Wyrmsbreath, o => o.FirstGlow = DsrP6Glow.Nidhogg).When(18.4f, p => Joins(p, MeleeDpsB, ShieldHealer))
            .Run.ShouldKill(P6ActionId.IceBreath, RegenHealer, ShieldHealer, MeleeDpsB).ShouldKillNoOneElse();

    // Each and the one it faces, and the dragon with nobody to fight.
    private static readonly (uint Id, float X, float Z, int? Opposite)[] South =
    [
        (13563, 20.40f, 52.58f, 1), (13565, 17.20f, 47.39f, 0),
        (13564, 4.02f, 50.28f, 3), (DsrActors.Haurchefant.BNpcBaseId, -3.47f, 49.78f, 2),
        (13563, -12.05f, 51.37f, 5), (DsrActors.Ysayle.BNpcBaseId, -6.38f, 49.11f, 4),
        (13564, 14.75f, 78.86f, 7), (13567, 11.12f, 85.40f, 6),
        (13564, -10.25f, 94.12f, 9), (13566, -6.93f, 100.74f, 8),
        (13563, 14.27f, 38.27f, null),
    ];

    private const string Attack = "870", CastersAttack = "872", Blizzard = "29751";

    // From 1.96, or a later start's first frame, until both dragons are down, with Hraesvelgr not lying there.
    [Test]
    public void TheBattleToTheSouthIsFoughtTwoByTwoOutOfReachFromEveryStartToTheEnd([Values] Part part)
    {
        var (came, end) = (float.NaN, 0f);
        SimEnemy?[] fighters = [];
        string[] ids = [];
        var strayed = new HashSet<string>();
        var run = Clears(o =>
        {
            Pin(o);
            o.StartFrom = part;
        }, probe: p =>
        {
            end = p.Time + Scenario(p).State!.StartsAt;
            for (var i = 0; i < ids.Length; i++)
                if ((fighters[i]!.IsActive, fighters[i]!.Dead, fighters[i]!.Targetable, fighters[i]!.InEnemyList) != (true, false, false, false)
                    || Vector2.Distance(Flat(fighters[i]!.Position), new Vector2(South[i].X, South[i].Z)) > 0.01f) strayed.Add(ids[i]);
            if (ids.Length > 0) return;
            var there = p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.Position.Z > 35f).ToList();
            if (there.Count == 0) return;
            came = end;
            fighters = South.Select(one => there.SingleOrDefault(enemy
                => enemy.BNpcBaseId == one.Id && Vector2.Distance(Flat(enemy.Position), new Vector2(one.X, one.Z)) < 0.01f)).ToArray();
            Assert.That(there, Has.Count.EqualTo(South.Length));
            Assert.That(fighters, Has.All.Not.Null);
            ids = fighters.Select(fighter => $"{(ulong)fighter!.GameObjectId:X8}").ToArray();
        });

        Assert.Multiple(() =>
        {
            Assert.That(run.SouthernFighters(), Is.EquivalentTo(ids));
            Assert.That(strayed, Is.Empty, "they stay up where they are, neither targetable nor in the enemy list");
            Assert.That(came, Is.EqualTo(MathF.Max(1.96f, run.State.StartsAt)).Within(0.05f));
            Assert.That(run.Of("map_effect", 8), Is.Empty);
            for (var i = 0; i < South.Length; i++)
            {
                var one = South[i];
                // An id can have been a stand-in's of the phases before.
                var does = run.Rows.Where(row => row["kind"] is "cast" or "ability" && row["actor"] == ids[i] && run.At(row) >= came).ToList();
                if (one.Opposite is not { } opposite)
                {
                    Assert.That(does, Is.Empty);
                    continue;
                }
                Assert.That(does.Select(row => row["kind"] == "cast" ? row["target"] : row["targets"]).Distinct(), Is.EqualTo(new[] { ids[opposite] }), $"{i}");
                if (one.Id == DsrActors.Ysayle.BNpcBaseId)
                {
                    Assert.That(does.Select(row => row["id"]).Distinct(), Is.EquivalentTo(new[] { Blizzard, CastersAttack }));
                    Goes("cast", Blizzard, 3.08f, 0.04f);
                    Goes("ability", Blizzard, 3.08f, 0.04f);
                    Goes("ability", CastersAttack, 4.62f, 0.65f);
                    Assert.That(Bars().SelectMany(bar => At("ability", CastersAttack).Where(at => at > bar && at < bar + 1f)), Is.Empty, "no swing under a bar");
                }
                else
                {
                    Assert.That(does.Select(row => row["id"]).Distinct(), Is.EqualTo(new[] { Attack }), $"{i}");
                    Goes("ability", Attack, 3.03f, 0.04f);
                }

                float[] Bars() => At("cast", Blizzard);
                float[] At(string kind, string id) => does.Where(row => row["kind"] == kind && row["id"] == id).Select(run.At).ToArray();

                void Goes(string kind, string id, float every, float within)
                {
                    var at = At(kind, id);
                    Assert.That(at[0], Is.LessThan(came + every + 2f), $"{i}'s first {id}");
                    Assert.That(at[^1], Is.GreaterThan(end - every - 3f), $"{i}'s last {id}");
                    Assert.That(at.Zip(at.Skip(1), (from, to) => to - from), Is.All.EqualTo(every).Within(within), $"{i}'s {id}");
                }
            }
        });
    }

    private static void Joins(ScenarioProbe p, PartyRole role, PartyRole other)
        => p.Member(role)!.SetPosition(new Placement(p.Member(other)!.Position, 0f));

    private static ScenarioRun Broken(PartyRole player, Part part, float at, Vector2? to, float stopAt, Action<ScenarioProbe>? probe = null,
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
