using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned: arrows on the Firsts only (H1 High, M1 up, R2 down), MT and H2 Second,
// OT M2 R1 Third, all High; Lashing first then Gnashing, then Gnashing then Lashing; 2-2-2-2
// counted towers with NE tethered; Drachenlance on M2; Nidhogg's Soul Tether starting on H1 and the
// clone's on R2. Westhogg strat.
//
//   33.33  Firsts jump: H1 (0,7.6), M1 (7.5,0.2) facing west, R2 (-7.6,0.3); the rest stack at
//          (0,-8.4). Eye of the Tyrant snapshots on the stack at 33.48.
//   36.94  Lashing Wheel; towers at (0,7.6) (-6.5,0.2) (6.4,0.3), soaked by M2 OT R1 at 39.65.
//   39.98  Gnashing Wheel. The round-1 lines are last aimed at 41.93 at OT (-7.4,0.3), M2 (0.2,8.6),
//          R1 (7.6,0.5), who leave at 42.0; the lines go off at 46.75.
//   43.33  Seconds jump: MT (-7.7,-7.8), H2 (7.8,-7.9). Their towers go off at 49.65, soaked by
//          R2 and M1.
//   54.33  Thirds jump: OT (-7.2,0), M2 (-0.2,7.6), R1 (7.3,0.1). Eye at 55.00 on the stack at
//          (0,-8.6).
//   58.46  Gnashing Wheel; 60.65 towers soaked by MT H1 H2; 61.47 Lashing Wheel. The round-3 lines
//          are last aimed at 62.94 at MT (-8.1,-0.1), H1 (0,8.6), H2 (8.1,0.1), who leave at 63.0.
//   69.88  Nidhogg faces M2 in the north stack; Drachenlance snapshots at 73.38.
//   79.82  Counted towers: NE (8,-8) R1 MT, SE (8,8) H2 M2, SW (-8,8) R2 OT, NW (-8,-8) M1 H1.
//          Lines are last aimed at 82.12 at H1 (-9,-8.8), H2 (8.6,8.6), R2 (-8.4,8.7), who leave at 82.2.
//   87.18  Soul Tether snapshots on MT (0.2,2.6), under Nidhogg, and OT (8,-8), under the clone.
//   92.30  Five swings at MT (0,5.4); the second Drachenlance snapshots at 111.36, due south.
//
// A run pauses 5s after its first death.
public class DsrP3NidhoggScenarioTests
{
    private static readonly float[] WheelAt = [36.94f, 39.98f, 58.46f, 61.47f];
    private const float FacingEast = MathF.PI / 2f;
    private const int LpduStrat = 0;
    private const int NaStrat = 1;

    internal static void Pin(DsrP3NidhoggStateOverrides o)
    {
        o.ArrowPattern = 3;
        o.FirstOutFirst = false;
        o.SecondOutFirst = true;
        o.CounterTowerShape = 0;
        o.TetherTower = 0;
        o.FirstDrachenlanceTarget = MeleeDpsB;
        o.NidhoggsTetherOn = RegenHealer;
        o.ClonesTetherOn = CasterDps;
        (PartyRole Role, int Order, JumpKind Jump)[] deal =
        [
            (RegenHealer, 1, JumpKind.High), (MeleeDpsA, 1, JumpKind.Forward), (CasterDps, 1, JumpKind.Backward),
            (MainTank, 2, JumpKind.High), (ShieldHealer, 2, JumpKind.High),
            (OffTank, 3, JumpKind.High), (MeleeDpsB, 3, JumpKind.High), (PhysRangedDps, 3, JumpKind.High),
        ];
        foreach (var (role, order, jump) in deal)
        {
            o.Order[role] = order;
            o.Jump[role] = jump;
        }
    }

    private static NegativeRun<DsrP3NidhoggScenario> Nidhogg(PartyRole player, Action<DsrP3NidhoggStateOverrides>? tweak = null)
        => Negative<DsrP3NidhoggScenario>(player, NaStrat)
            .Overrides<DsrP3NidhoggStateOverrides>(o =>
            {
                Pin(o);
                tweak?.Invoke(o);
            });

    private static Action<DsrP3NidhoggStateOverrides> WheelIs(int wheel, bool gnashing) => o =>
    {
        var outFirst = (wheel % 2 == 0) == gnashing;
        if (wheel < 2) o.FirstOutFirst = outFirst;
        else o.SecondOutFirst = outFirst;
    };

    [Test]
    public void AWheelPushesWhoeverItCatchesAndCostsADamageDown([Values(0, 1, 2, 3)] int wheel, [Values] bool gnashing)
    {
        var stand = new Vector2(0f, gnashing ? -2f : -10f);
        float pushed = 0f, lasts = 0f;
        Nidhogg(ShieldHealer, WheelIs(wheel, gnashing))
            .TeleportAt(WheelAt[wheel] - 0.3f, to: stand)
            .At(WheelAt[wheel] + 2f, p =>
            {
                var healer = p.Member(ShieldHealer)!;
                pushed = Vector2.Distance(stand, At(healer));
                lasts = healer.FindStatus(StatusId.DamageDown)?.RemainingTime ?? 0f;
            })
            .ShouldFail();

        Assert.Multiple(() =>
        {
            Assert.That(pushed, Is.EqualTo(10f).Within(0.3f));
            Assert.That(lasts, Is.EqualTo(180f).Within(2.5f));
        });
    }

    // Its hit and its Damage Down stay.
    [TestCase(true, 0f, -2f)]
    [TestCase(false, 0f, -10f)]
    public void ArmsLengthHoldsAPlayerAgainstAWheel(bool gnashing, float x, float z)
    {
        var stand = new Vector2(x, z);
        var pushed = 99f;
        Nidhogg(ShieldHealer, WheelIs(0, gnashing))
            .At(WheelAt[0] - 1f, p => p.Member(ShieldHealer)!.AddStatus(1209, 6f))
            .TeleportAt(WheelAt[0] - 0.3f, to: stand)
            .At(WheelAt[0] + 2f, p => pushed = Vector2.Distance(stand, At(p.Member(ShieldHealer)!)))
            .ShouldFail();
        Assert.That(pushed, Is.LessThan(0.1f));
    }

    // Whoever Eye picks, the stack is one short: the four left in it die, or the player alone.
    [TestCase(33.40f)]
    [TestCase(54.90f)]
    public void LeavingEyeOfTheTyrantStackKillsSomeone(float leave)
        => Nidhogg(ShieldHealer)
            .TeleportAt(leave, to: new(0, 0))
            .ShouldKillSomeone(ActionId.EyeOfTheTyrant);

    // Round 3's spot is inside: its Lashing Wheel goes off before the fail lands.
    [TestCase(39.50f, PhysRangedDps, 0f, -12f, new[] { RegenHealer, MeleeDpsA, CasterDps, OffTank, MeleeDpsB })]
    [TestCase(49.50f, CasterDps, 0f, -12f, new[] { MainTank, ShieldHealer, OffTank, MeleeDpsB, PhysRangedDps, MeleeDpsA })]
    [TestCase(60.50f, ShieldHealer, 0f, -4f, new[] { OffTank, MeleeDpsB, PhysRangedDps, MainTank, RegenHealer })]
    public void AnUnsoakedDiveTowerKillsWhoeverIsBurningAndTheRestTakeADamageDown(float leave, PartyRole soaker, float x, float z, PartyRole[] burning)
        => CostsTheRestADamageDown(soaker, leave, new(x, z), leave + 4f, burning);

    private static void CostsTheRestADamageDown(PartyRole soaker, float leave, Vector2 to, float after, params PartyRole[] burning)
    {
        PartyRole[] marked = [];
        Nidhogg(soaker)
            .TeleportAt(leave, to)
            .At(after, p => marked = PerRole.All.Where(role => p.Member(role) is { } m && m.IsAlive() && m.HasStatus(StatusId.DamageDown)).ToArray())
            .ShouldKill(ActionId.DarkdragonDiveFail, burning)
            .ShouldFail();
        Assert.That(marked, Is.EquivalentTo(AllBut(burning)));
    }

    // R1 leaves the first round's east tower, and R2 its counted tower to the off tank alone.
    [TestCase(39.50f, PhysRangedDps, 0f, -12f, "the east tower needed 1 and had nobody in it")]
    [TestCase(79.60f, CasterDps, 0f, 0f, "the south-west tower needed 2 and had 1 in it")]
    public void AShortTowerIsNamedWithWhatItNeeded(float leave, PartyRole soaker, float x, float z, string told)
    {
        var run = Play(soaker, _ => { }, takeovers: [new Takeover(leave, new(x, z))], stopAt: leave + 5f);
        Assert.That(run.MechanicFailures.Select(failure => failure.Reason).Where(reason => reason.Contains("tower needed")), Is.EqualTo(new[] { told }));
    }

    // Each jumper stays on the tower their own jump leaves, clear of the wheel before it.
    [TestCase(34.0f, RegenHealer, 0f, 6f)]
    [TestCase(43.4f, ShieldHealer, 7.8f, -7.9f)]
    [TestCase(54.4f, OffTank, -11f, 0f)]
    public void SoakingOwnJumpsTowerWhileBurningDies(float stay, PartyRole jumper, float x, float z)
        => Nidhogg(jumper)
            .TeleportAt(stay, to: new(x, z))
            .ShouldKill(ActionId.DarkdragonDive, jumper);

    [Test]
    public void SecondTowerWhileBurningDies()
        => Nidhogg(MeleeDpsB)
            .TeleportAt(49.4f, to: new(6.5f, -6.5f))
            .ShouldKill(ActionId.DarkdragonDive, MeleeDpsB);

    [Test]
    public void StandingInSecondRoundJumpWhileBurningDies()
        => Nidhogg(MeleeDpsB)
            .TeleportAt(43.2f, to: new(7f, -7f))
            .ShouldKill(ActionId.DarkHighJump, MeleeDpsB);

    // H1 is the one bystander no longer burning by round 3. The stack it leaves is short for Eye,
    // but those deaths land after the wall.
    [Test]
    public void ClippedByJumpIsThrownIntoTheWallAndToldOfTheJump()
        => Assert.That(ToTheWall(RegenHealer, new Takeover(54.2f, new(-7.2f, -1.5f))), Does.Contain("clipped by someone else's jump"));

    [Test]
    public void CaughtFarOutByLashingWheelIsPushedIntoTheWallAndToldOfIt()
        => Assert.That(ToTheWall(ShieldHealer, new Takeover(36.6f, new(0f, -15f))), Does.Contain("pushed into the wall by Lashing Wheel"));

    [Test]
    public void AWalkOverTheEdgeIsNotPutDownToAJump()
        => Assert.That(ToTheWall(RegenHealer, new Takeover(54.2f, new(-25f, 0f))), Does.Contain("Went past the arena's edge").And.Not.Contain("jump"));

    private static string ToTheWall(PartyRole who, Takeover takeover)
    {
        var run = Play(who, _ => { }, takeovers: [takeover]);
        var first = run.Deaths.FirstOrDefault() ?? throw new InvalidOperationException($"nobody died: {run}");
        Assert.That((first.Role, first.ActionId), Is.EqualTo((who, (uint?)TheEnvironment)), run.ToString);
        return first.Cause;
    }

    // The player's knockback starts as the jump resolves, so the wall takes them before either hit
    // lands; H1 takes the second jump on the first one's vuln.
    [Test]
    public void TwoJumpersTogetherBothDie()
        => Nidhogg(CasterDps)
            .TeleportAt(33.0f, to: new(-1.5f, 7.6f))
            .ShouldKill(TheEnvironment, CasterDps)
            .ShouldKill(ActionId.DarkElusiveJump, RegenHealer);

    // The up arrow's tower lands 14y east, past the arena's edge, where nobody goes. M1 then keeps
    // out of the other towers and the wheels until the fail lands. MT and H2 have not burned yet.
    [Test]
    public void AnArrowJumperFacingTheWrongWayLeavesATowerNobodyReaches()
        => Nidhogg(MeleeDpsA)
            .TeleportAt(33.0f, to: new(7.5f, 0f), facing: FacingEast)
            .TeleportAt(34.0f, to: new(0, -4))
            .TeleportAt(39.8f, to: new(0, -12))
            .ShouldKill(ActionId.DarkdragonDiveFail, AllBut(MainTank, ShieldHealer));

    // Round 2 has no case: its baiters are Firsts who must be back in the stack for round 3's Eye.
    [TestCase(41.95f, MeleeDpsB)]
    [TestCase(62.95f, ShieldHealer)]
    [TestCase(82.15f, CasterDps)]
    public void GeirskogulBaiterStayingPutDies(float freeze, PartyRole baiter)
        => Nidhogg(baiter)
            .FreezeAt(freeze)
            .ShouldKill(ActionId.Geirskogul, baiter);

    [Test]
    public void ATankLivesThroughAGeirskogulWithADamageDown()
    {
        var (alive, marked) = (false, false);
        Nidhogg(MainTank)
            .FreezeAt(62.95f)
            .At(69.5f, p => (alive, marked) = (p.Member(MainTank)!.IsAlive(), p.Member(MainTank)!.HasStatus(StatusId.DamageDown)))
            .ShouldFail();
        Assert.That((alive, marked), Is.EqualTo((true, true)));
    }

    // The clone west of the middle turns to its nearest player until 0.6 s before its bar, and no more.
    [TestCase(41.80f, false)]
    [TestCase(42.00f, true)]
    public void ALineKeepsTheAimItTookJustBeforeItsBar(float leaves, bool atTheOneWhoLeft)
    {
        var west = new Vector2(-7.4f, 0f);
        var aim = 0f;
        Play(OffTank, p =>
        {
            if (!p.Crossed(42.6f)) return;
            var clone = Clones(p).MinBy(c => Vector2.Distance(At(c), west))!;
            aim = MathF.Abs(MathF.IEEERemainder(clone.Rotation + MathF.PI / 2f, MathF.Tau));
        }, takeovers: [new Takeover(41f, west - new Vector2(3f, 0f)), new Takeover(leaves, new(0f, 14f))], stopAt: 43f);
        Assert.That(aim, atTheOneWhoLeft ? Is.LessThan(0.35f) : Is.GreaterThan(0.6f), "how far off due west its line goes");
    }

    // An auto-attack is a line at the main tank, not a buster.
    [Test]
    public void StandingBehindTheMainTankInASwingIsLived()
    {
        var swung = false;
        var run = Play(ShieldHealer, p =>
        {
            if (p.Crossed(10.1f)) p.Member(ShieldHealer)!.SetPosition(new Vector3(0f, 0f, -10f));
            if (p.Crossed(11.5f)) swung = p.Fake.Timeline.Rows.Any(r => r["kind"] == "ability" && r["id"] == $"{ActionId.NidhoggAutoAttack}" && r["detail"].StartsWith("hits=2", StringComparison.Ordinal));
        }, stopAt: 12f);
        Assert.That(run.Passed, run.ToString);
        Assert.That(swung, Is.True, "the swing hit two");
    }

    [Test]
    public void StandingInFrontForDrachenlanceDies()
        => Nidhogg(MeleeDpsB)
            .FreezeAt(69.5f)
            .ShouldKill(ActionId.DrachenlanceCleave, MeleeDpsB);

    // North from the third jumps' Eye on, then on the main tank from before his fourth swing until the cone's bar.
    [Test]
    public void HeTurnsToTheMainTankAfterTheDivesAndToTheConesTargetAtItsBar()
    {
        var off = new Dictionary<float, (float Tank, float Target)>();
        Play(ShieldHealer, p =>
        {
            foreach (var at in new[] { 64.5f, 64.8f, 69.8f, 70f })
                if (p.Crossed(at)) off[at] = (OffHeading(p, MainTank), OffHeading(p, MeleeDpsB));
        }, stopAt: 70.1f);
        Assert.Multiple(() =>
        {
            Assert.That(off[64.5f].Tank, Is.GreaterThan(0.5f), "before he turns");
            Assert.That(off[64.8f].Tank, Is.LessThan(0.05f), "once he has");
            Assert.That(off[69.8f].Tank, Is.LessThan(0.05f), "until the cone");
            Assert.That(off[70f].Target, Is.LessThan(0.05f), "at the cone's bar");
        });
    }

    private static float OffHeading(ScenarioProbe p, PartyRole role)
    {
        var to = At(p.Member(role)!) - At(Nidhogg(p)!);
        return MathF.Abs(MathF.IEEERemainder(MathF.Atan2(to.X, to.Y) - Nidhogg(p)!.Rotation, MathF.Tau));
    }

    // Everyone who soaked burns; the one who left lives with the Damage Down.
    [Test]
    public void AnUnderSoakedCountedTowerKillsEverySoaker()
        => CostsTheRestADamageDown(CasterDps, 79.6f, new(0, 0), 83f, AllBut(CasterDps));

    // Off the line from Nidhogg, so the tether stays with the MT.
    [Test]
    public void StandingNextToSoulTetherTankDies()
        => Nidhogg(CasterDps)
            .TeleportAt(87.0f, to: new(0.2f, 6f))
            .ShouldKill(ActionId.SoulTether, CasterDps);

    // Between Nidhogg and the MT after the tanks' last step, so the tether stays on the player.
    [Test]
    public void HoldingSoulTetherAsDpsDies()
        => Nidhogg(CasterDps)
            .TeleportAt(86.5f, to: new(0.1f, 1.2f))
            .ShouldKill(ActionId.SoulTether, CasterDps);

    [Test]
    public void ATankInBothSoulTetherCirclesDies()
        => Nidhogg(OffTank)
            .TeleportAt(87.1f, to: new(1f, 4f))
            .ShouldKill(ActionId.SoulTether, MainTank, OffTank);

    // The off tank has the clone's tether from its strat, then crosses the other in front of the main tank, who would have
    // it back given the time.
    [TestCase(false)]
    [TestCase(true)]
    public void ATankHoldingBothSoulTethersLivesOnlyUnderItsInvulnerability(bool invulnerable)
    {
        var holds = 0;
        var run = Play(OffTank, p =>
        {
            var tank = p.Member(OffTank)!;
            if (invulnerable && p.Crossed(84.5f)) Press(p, HallowedGround);
            if (p.Crossed(invulnerable ? 86.1f : 87.05f)) tank.SetPosition(new Vector3(0.1f, 0f, 1f));
            if (p.Crossed(87.13f)) holds = Tethers(p).Count(tether => tether.B == tank);
            if (p.Crossed(88f)) tank.SetPosition(NorthOfHim);
        }, takeovers: [new Takeover(84.4f, null)]);

        Assert.That(holds, Is.EqualTo(2), "tethers the off tank holds as they go off");
        if (invulnerable) Assert.That(run.Passed, run.ToString);
        else Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), Does.Contain((OffTank, (uint?)ActionId.SoulTether)), run.ToString);
    }

    // With "Require tank mitigation", which only holds a human tank to it.
    [TestCase(false, new uint[0])]
    [TestCase(false, new[] { Rampart })]
    [TestCase(false, new[] { Rampart, Sentinel })]
    [TestCase(true, new[] { Rampart, Sentinel, HolySheltron })]
    [TestCase(true, new[] { HallowedGround })]
    [TestCase(true, new uint[0], JobId.WhiteMage)]
    public void AHumanTankNeedsHalfOfASoulTetherMitigatedOnATanksJob(bool lives, uint[] pressed, JobId? job = null)
    {
        var run = Play(OffTank, p =>
        {
            if (job is { } other) p.Fake.BattleCharas.Player.ClassJob = (byte)other;
            if (p.Crossed(86f)) TopP6HumanMitigation.PressNow(p.World, pressed);
            if (p.Crossed(88f)) p.Member(OffTank)!.SetPosition(NorthOfHim);
        }, takeovers: [new Takeover(84.4f, null)], mitigationChecks: true);

        Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), lives ? Is.Empty : Is.EqualTo(new[] { (OffTank, (uint?)ActionId.SoulTether) }), run.ToString);
    }

    // A bot stays off both while the human tank keeps them under its invulnerability, wherever in the middle it stands.
    [TestCase(MainTank)]
    [TestCase(OffTank)]
    public void TheBotTankLeavesBothSoulTethersToAnInvulnerableHuman(PartyRole tankSeat)
    {
        var run = Play(tankSeat, p =>
        {
            var tank = p.Member(tankSeat)!;
            if (p.Crossed(81f)) Press(p, tankSeat == MainTank ? Holmgang : HallowedGround);
            if (p.Time is < 81f or > 87.3f) return;
            foreach (var (tether, at) in Tethers(p).Zip([new Vector2(0.1f, 1f), new Vector2(7f, -7f)]))
                if (tether.B != tank && p.Time < 82f) tank.SetPosition(new Vector3(at.X, 0f, at.Y));
            if (p.Crossed(82f)) tank.SetPosition(new Vector3(0.1f, 0f, 1f));
            if (p.Crossed(87.25f)) tank.SetPosition(tankSeat == MainTank ? new Vector3(9f, 0f, -1f) : NorthOfHim);
        }, takeovers: [new Takeover(80.4f, null)]);

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheSoulTethersStartOnTheTwoRolledAndNeverOnATank([Values(1, 2, 3, 4, 5, 6)] int seed)
    {
        // Each source's first tether as it is sent; one that somebody stands in passes to them in the same frame.
        string[] first = [], rolled = [];
        PartyRole[] seats = [];
        ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            StopAt = 13f,
            Overrides = o => ((DsrP3NidhoggStateOverrides)o).StartFrom = DsrP3NidhoggPart.Drachenlance,
            Probe = p =>
            {
                if (Tethers(p).Count < 2 || first.Length > 0) return;
                first = p.Fake.Timeline.Rows.Where(r => r["kind"] == "ac" && r["id"] == "0x23").GroupBy(r => r["actor"]).Select(from => from.First()["p"].Split(',')[2]).ToArray();
                seats = [State(p).NidhoggsTetherOn, State(p).ClonesTetherOn];
                rolled = seats.Select(seat => $"0x{p.Member(seat)!.GameObjectId.ObjectId:X}").ToArray();
            },
        });

        Assert.That(first, Is.EqualTo(rolled));
        Assert.That(seats.Distinct().Count(), Is.EqualTo(2));
        Assert.That(seats.Select(seat => seat.IsTank()), Is.All.False);
    }

    // Nobody soaks where a tether's line would run, whichever tower it comes from and whoever it is on, so it stays there
    // until somebody crosses it.
    [Test]
    public void ASoulTetherComesUpOnTheOneRolledWithNobodyInItsWay([Values(LpduStrat, NaStrat)] int strat, [Range(0, 3)] int shape)
    {
        var lost = new List<string>();
        foreach (var seed in Enumerable.Range(1, 12))
            ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), strat, seed, new ScenarioRunOptions
            {
                StopAt = 13f,
                Overrides = o =>
                {
                    ((DsrP3NidhoggStateOverrides)o).StartFrom = DsrP3NidhoggPart.Drachenlance;
                    ((DsrP3NidhoggStateOverrides)o).CounterTowerShape = shape;
                },
                Probe = p =>
                {
                    if (!p.Crossed(80.2f - DsrP3NidhoggParts.FightClock(DsrP3NidhoggPart.Drachenlance))) return;
                    foreach (var (tether, rolled) in Tethers(p).Zip([State(p).NidhoggsTetherOn, State(p).ClonesTetherOn]))
                        if (tether.B != p.Member(rolled)) lost.Add($"seed {seed}: {rolled}'s, tower {State(p).TetherTower}, {string.Join("-", State(p).CounterTowerSoakers)}");
                },
            });
        Assert.That(lost, Is.Empty, () => string.Join(Environment.NewLine, lost));
    }

    [Test]
    public void TheSecondDrachenlanceKillsAMainTankWhoStaysSouth()
        => Nidhogg(MainTank)
            .FreezeAt(107.9f)
            .ShouldKill(ActionId.DrachenlanceCleave, MainTank);

    [TestCase(MeleeDpsB, 69.5f, "in front of Nidhogg for Drachenlance")]
    [TestCase(MainTank, 107.9f, "it always goes due south")]
    public void EachDrachenlanceSaysWhereItGoes(PartyRole caught, float freeze, string told)
    {
        var run = Play(caught, _ => { }, takeovers: [new Takeover(freeze, null)]);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { caught }), run.ToString);
        Assert.That(run.Deaths[0].Cause, Does.Contain(told));
    }

    // A main tank who holds him north turns him north, but not for the second Drachenlance.
    [Test]
    public void TheSecondDrachenlanceGoesSouthWhereverTheMainTankStands()
    {
        float before = 0f, cone = 1f;
        var run = Play(MainTank, p =>
        {
            if (p.Crossed(88f)) p.Member(MainTank)!.SetPosition(new Vector3(0f, 0f, -5.4f));
            if (p.Crossed(107f)) before = Nidhogg(p)!.Rotation;
            if (p.Crossed(109f)) cone = Rotation(p.Fake.Timeline.Rows.Last(r => r["kind"] == "cast" && r["id"] == $"{ActionId.DrachenlanceCleave}"));
        }, takeovers: [new Takeover(87.9f, null)]);

        Assert.That(run.Passed, run.ToString);
        Assert.That(MathF.Abs(before), Is.EqualTo(MathF.PI).Within(0.1f), "north for the swings");
        Assert.That(cone, Is.Zero.Within(0.01f), "the cone's heading");
    }

    [Test]
    public void WalkingOffTheArenaDies()
        => Nidhogg(MainTank)
            .TeleportAt(20f, to: new(0, 25))
            .ShouldKill(TheEnvironment, MainTank);

    private static readonly (uint Id, float[] At)[] BarsAt =
    [
        (ActionId.DiveFromGrace, [18.51f]),
        (ActionId.LashAndGnash, [25.65f]),
        (ActionId.GnashAndLash, [47.15f]),
        (ActionId.DarkdragonDive, [37.42f, 47.43f, 58.42f]),
        (ActionId.Geirskogul, [42.53f, 52.54f, 63.54f, 82.72f]),
        (ActionId.Drachenlance, [70.08f, 108.09f]),
        (ActionId.DrachenlanceCleave, [70.17f, 108.16f]),
        (ActionId.DarkdragonDiveForSoakers[1], [75.11f]),
        (ActionId.RevengeOfTheHorde, [113.10f]),
    ];

    private static readonly (uint Id, float[] At)[] HitsAt =
    [
        (ActionId.FinalChorus, [3.00f]),
        (ActionId.FinalChorusRaidwide, [5.32f]),
        (ActionId.NidhoggAutoAttack, [10.13f, 13.25f, 16.37f, 65.68f, 68.80f, 92.30f, 95.43f, 98.56f, 101.68f, 104.80f]),
        (ActionId.DarkHighJump, [33.32f, 43.33f, 54.33f]),
        (ActionId.DarkSpineshatterDive, [33.32f]),
        (ActionId.DarkElusiveJump, [33.32f]),
        (ActionId.EyeOfTheTyrant, [33.48f, 54.99f]),
        (ActionId.LashingWheel, [36.94f, 61.47f]),
        (ActionId.GnashingWheel, [39.98f, 58.46f]),
        (ActionId.DarkdragonDive, [39.90f, 49.91f, 60.91f]),
        (ActionId.Geirskogul, [47.01f, 57.01f, 68.01f, 87.20f]),
        (ActionId.Drachenlance, [72.97f, 110.97f]),
        (ActionId.DrachenlanceCleave, [73.64f, 111.64f]),
        (ActionId.DarkdragonDiveForSoakers[1], [80.09f]),
        (ActionId.SoulTether, [87.18f]),
    ];

    [Test]
    public void EveryBarAndHitComesAtItsTime([Values(LpduStrat, NaStrat)] int strat)
    {
        SimTimeline timeline = null!;
        var run = Play(ShieldHealer, p => timeline = p.Fake.Timeline, strat: strat);
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var (id, at) in BarsAt) Assert.That(Times(timeline, "cast", id), Is.EqualTo(at).Within(0.06f), $"the bars of {id:X}");
            foreach (var (id, at) in HitsAt) Assert.That(Times(timeline, "ability", id), Is.EqualTo(at).Within(0.06f), $"the hits of {id:X}");
            Assert.That(Times(timeline, "ability", ActionId.DarkdragonDiveFail, ActionId.RevengeOfTheHorde), Is.Empty);
        });
    }

    // His bar shows for the two seconds before he falls, and his music stops with it.
    [Test]
    public void HeFallsTwoSecondsIntoHisEnrage()
    {
        var up = new List<bool>();
        var showing = 0u;
        SimTimeline timeline = null!;
        var run = Play(ShieldHealer, p =>
        {
            timeline = p.Fake.Timeline;
            if (p.Crossed(115f)) showing = Nidhogg(p)!.CastActionId;
            if (p.Crossed(115f) || p.Crossed(115.3f)) up.Add(Nidhogg(p) is { Dead: false });
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(showing, Is.EqualTo(ActionId.RevengeOfTheHorde));
            Assert.That(up, Is.EqualTo(new[] { true, false }));
            Assert.That(timeline.Rows.Where(r => r["kind"] == "bgm").Select(r => (r["id"], r["detail"])),
                Is.EqualTo(new[] { ("922", "seconds_in=0.84"), ("1", "switch") }));
            Assert.That(Times(timeline, "bgm", 1), Is.EqualTo(new[] { 115.15f }).Within(0.06f));
        });
    }

    // The map effect that shows Hraesvelgr comes with Nidhogg and is not taken off.
    [Test]
    public void HraesvelgrShowsInTheBackgroundFromNidhoggsArrival()
    {
        SimTimeline timeline = null!;
        Play(ShieldHealer, p => timeline = p.Fake.Timeline, stopAt: 4f);
        var effects = timeline.Rows.Where(r => r["kind"] == "map_effect").ToList();
        Assert.That(effects.Select(r => r["id"]), Is.EqualTo(new[] { "8" }));
        Assert.That(effects[0]["detail"], Does.EndWith("flags=0x20001"));
        Assert.That(Times(timeline, "map_effect", 8), Is.EqualTo(new[] { 1.13f }).Within(0.05f));
    }

    [TestCase(DsrP3NidhoggPart.DiveFromGrace)]
    [TestCase(DsrP3NidhoggPart.LastStand)]
    public void SixPairsStandToTheSouthOutOfReachAndAllButTheNearestFight(DsrP3NidhoggPart part)
    {
        List<SimEnemy> fighters = [];
        HashSet<string> swung = [];
        var run = Play(CasterDps, p =>
        {
            if (p.Crossed(9f)) fighters = p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId is >= 13563 and <= 13570).ToList();
            if (p.Crossed(9f)) swung = p.Fake.Timeline.Rows.Where(r => r["kind"] == "ability" && r["id"] == "870").Select(r => r["actor"]).ToHashSet();
        }, o => o.StartFrom = part);

        Assert.That(run.Passed, run.ToString);
        Assert.That(fighters.Select(fighter => fighter.BNpcBaseId).Order(),
            Is.EqualTo(new uint[] { 13563, 13563, 13563, 13564, 13564, 13564, 13565, 13566, 13567, 13568, 13569, 13570 }));
        Assert.That(fighters.Select(fighter => fighter.Targetable || fighter.InEnemyList), Is.All.False);
        Assert.That(fighters.Select(fighter => fighter.Position.Z), Is.All.GreaterThan(35f));
        Assert.That(swung, Has.Count.EqualTo(10));
    }

    private sealed record Standing(Vector2[] Spots, float[] Burns, float Rotation, bool Targetable, (Vector2 At, float Facing)[] Clones);

    private static Standing AsItStands(ScenarioProbe p) => new(
        PerRole.All.Select(role => At(p.Member(role)!)).ToArray(),
        PerRole.All.Select(role => p.Member(role)!.ActiveStatusSnapshot.Where(s => s.StatusId == StatusId.FireResistanceDownII).Select(s => s.RemainingTime).FirstOrDefault()).ToArray(),
        Nidhogg(p)!.Rotation, Nidhogg(p)!.Targetable,
        Clones(p).Where(clone => clone.InEnemyList).OrderBy(clone => At(clone).X).Select(clone => (At(clone), clone.Rotation)).ToArray());

    [Test]
    public void ALaterStartStandsAsAWholeRunDoesThen([Values(DsrP3NidhoggPart.Drachenlance, DsrP3NidhoggPart.LastStand)] DsrP3NidhoggPart part,
        [Values(LpduStrat, NaStrat)] int strat)
    {
        const float into = 0.5f;
        Standing whole = null!, later = null!;
        Play(ShieldHealer, p => { if (p.Crossed(DsrP3NidhoggParts.FightClock(part) + into)) whole = AsItStands(p); }, strat: strat,
            stopAt: DsrP3NidhoggParts.FightClock(part) + into + 0.1f);
        Play(ShieldHealer, p => { if (p.Crossed(into)) later = AsItStands(p); }, strat: strat, tweak: o => o.StartFrom = part, stopAt: into + 0.1f);

        Assert.Multiple(() =>
        {
            for (var slot = 0; slot < 8; slot++)
            {
                Assert.That(Vector2.Distance(later.Spots[slot], whole.Spots[slot]), Is.LessThan(1f), $"where {(PartyRole)slot} stands");
                Assert.That(later.Burns[slot], Is.EqualTo(whole.Burns[slot]).Within(0.1f), $"how long {(PartyRole)slot} burns yet");
            }
            Assert.That(MathF.IEEERemainder(later.Rotation - whole.Rotation, MathF.Tau), Is.Zero.Within(0.1f), "Nidhogg's heading");
            Assert.That((later.Targetable, whole.Targetable), Is.EqualTo((true, true)));
            Assert.That(later.Clones, Has.Length.EqualTo(whole.Clones.Length), "clones standing");
            foreach (var (mine, theirs) in later.Clones.Zip(whole.Clones))
            {
                Assert.That(Vector2.Distance(mine.At, theirs.At), Is.LessThan(0.5f), "where a clone stands");
                Assert.That(MathF.IEEERemainder(mine.Facing - theirs.Facing, MathF.Tau), Is.Zero.Within(0.35f), "a clone's heading");
            }
        });
    }

    // The third dive's, seen at its towers until they leave as Drachenlance begins.
    [Test]
    public void TheDrachenlanceStartShowsTheThreeClonesYetToLeaveTheirTowers()
    {
        var (shown, listed) = (0, -1);
        Play(ShieldHealer, p =>
        {
            if (p.Crossed(1.9f)) shown = Clones(p).Count(clone => clone.InEnemyList && clone.Proxy is { IsDrawObjectVisible: true });
            if (p.Crossed(2.1f)) listed = Clones(p).Count(clone => clone.InEnemyList);
        }, o => o.StartFrom = DsrP3NidhoggPart.Drachenlance, stopAt: 2.2f);
        Assert.That((shown, listed), Is.EqualTo((3, 0)));
    }

    private static ScenarioRun Play(PartyRole player, Action<ScenarioProbe> probe, Action<DsrP3NidhoggStateOverrides>? tweak = null, int strat = NaStrat,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, bool mitigationChecks = false)
        => ScenarioRun.Execute(typeof(DsrP3NidhoggScenario), strat, 7, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o =>
            {
                Pin((DsrP3NidhoggStateOverrides)o);
                tweak?.Invoke((DsrP3NidhoggStateOverrides)o);
            },
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            Probe = probe,
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = mitigationChecks,
        });

    private const uint HallowedGround = 30, Holmgang = 43, Rampart = 7531, Sentinel = 17, HolySheltron = 25746;
    private static readonly Vector3 NorthOfHim = new(4f, 0f, -10f);

    private static void Press(ScenarioProbe p, uint actionId)
        => p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, actionId, p.World.Party.Player!.GameObjectId));

    private static DsrP3NidhoggState State(ScenarioProbe p) => ((DsrP3NidhoggScenario)p.Game.ActiveScenario!).LastState!;

    private static IReadOnlyList<SimTether> Tethers(ScenarioProbe p) => State(p).SoulTethers.Select(tether => tether.Tether).ToList();

    private static SimEnemy? Nidhogg(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>().FirstOrDefault(enemy => enemy.BNpcBaseId == DsrActors.Nidhogg.BNpcBaseId);

    private static IEnumerable<SimEnemy> Clones(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == DsrActors.NidhoggClone.BNpcBaseId);

    private static Vector2 At(SimCharacter who) => new(who.Position.X, who.Position.Z);

    private static float Rotation(Dictionary<string, string> row) => float.Parse(row["rot"], CultureInfo.InvariantCulture);

    private static float[] Times(SimTimeline timeline, string kind, params uint[] ids) => timeline.Rows
        .Where(r => r["kind"] == kind && ids.Any(id => r["id"] == $"{id}"))
        .Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture))
        .Distinct().Order().ToArray();
}
