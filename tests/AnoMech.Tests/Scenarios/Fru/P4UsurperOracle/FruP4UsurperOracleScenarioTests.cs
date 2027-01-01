using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using AnoMech.Scenarios.Fru.P4UsurperOracle;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P4UsurperOracle.FruP4Constants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Pinned: chained H1-R2-MT-R1 (H1 and MT north, R1 west and R2 east south), Dark Water on H1 and H2, the wing east,
// Spirit Taker on M1 in Darklit; in Crystallize Time red aero MT M1, red ice OT M2, blue eruption H1, water H2, ice R1,
// darkness R2, the northwest pair slowed, Tidal Light leaving NE last, Quietus on H1 H2 R1, Spirit Taker on R1. MT
// baits Somber Dance, OT takes the first Akh Morn alone and MT the second.
//
//    5.21 Materialization; the Fragment of Fate at (0,-16) and the visions by it at 8.20.
//   19.47 Akh Rhai under everyone stacked on the waymark by her (3 when she comes on C, 1 on A); they step in to 1.2. 22.37, 25.40, 28.43 and 63.21 the Usurper
//         swings at MT and her wyrm at OT.
//   34.77 chains; 41.77 curses (break under 9.5y). 45.07 towers: H1 (-1.2,-8.3) + MT (1.2,-8.3) north, R1 (-1.2,8.3)
//         + R2 (1.2,8.3) south. 45.92 Path of Light at OT (-5.6,-2.6), H2 (-5.6,2.6), M1 (5.6,-2.6), M2 (5.6,2.6).
//   48.14 Spirit Taker on M1 at (7,0). 52.87 Hallowed Wings over the east half; 53.02 Dark Water: H1 MT OT M1 at
//         (-4,-6), H2 R1 R2 M2 at (-4,7).
//   56.67 Somber Dance on MT at (-17,-6); 59.87 again on MT, the party at (1,-5) and (1,7).
//   70.62 Akh Morn: OT alone at (0,6.5) takes the Oracle's, everyone else the Usurper's at the centre. 80.79 Morn Afah
//         on MT at the centre.
//   Crystallize Time from 84.46 (upstream's clock + 84.46): 106.96 Maelstrom at (0,-11) (0,11); 110.36 Dark Eruption
//         on H1; 132.60 Spirit Taker; 137.26 rewind; 138.16 and 142.76 Hallowed Wings knockbacks.
//  153.31 Akh Morn: MT alone at (0,6.5). 163.51 Morn Afah. 165.77 both fall.
public class FruP4UsurperOracleScenarioTests
{
    private static NegativeRun<FruP4UsurperOracleScenario> P4(PartyRole player, Action<FruP4UsurperOracleStateOverrides>? tweak = null)
        => Negative<FruP4UsurperOracleScenario>(player)
            .Overrides<FruP4UsurperOracleStateOverrides>(o =>
            {
                Pin(o);
                tweak?.Invoke(o);
            });

    internal static void Pin(FruP4UsurperOracleStateOverrides o)
    {
        o.EastWing = true;
        o.ChainedTankPin = MainTank;
        o.ChainedHealerPin = RegenHealer;
        o.DpsOrderPin = [PhysRangedDps, CasterDps, MeleeDpsA, MeleeDpsB];
        o.ShapePin = 0;
        o.TetherWaterIndexPin = 0;
        o.FreeWaterIndexPin = 0;
        o.DarklitSpiritTaker = MeleeDpsA;
        o.DebuffsPin = new Dictionary<PartyRole, CrystallizeDebuff>
        {
            [MainTank] = CrystallizeDebuff.RedAero,
            [OffTank] = CrystallizeDebuff.RedIce,
            [RegenHealer] = CrystallizeDebuff.BlueEruption,
            [ShieldHealer] = CrystallizeDebuff.BlueWater,
            [MeleeDpsA] = CrystallizeDebuff.RedAero,
            [MeleeDpsB] = CrystallizeDebuff.RedIce,
            [PhysRangedDps] = CrystallizeDebuff.BlueIce,
            [CasterDps] = CrystallizeDebuff.BlueDarkness,
        };
        o.SlowNorthwest = true;
        o.Corner = CrystallizeCorner.NE;
        o.QuietusPin = [RegenHealer, ShieldHealer, PhysRangedDps];
        o.CrystallizeSpiritTaker = PhysRangedDps;
    }

    private static readonly float[] SwingsInTheClears = [22.37f, 25.40f, 28.43f, 63.21f];

    private static SimTimeline WholeRun()
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p => timeline ??= p.Fake.Timeline,
        });
        Assert.That(run.Passed, run.ToString);
        return timeline!;
    }

    private static float[] Times(SimTimeline timeline, string kind, uint id) => timeline.Rows
        .Where(r => r["kind"] == kind && r["id"] == $"{id}")
        .Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture))
        .Order()
        .ToArray();

    [Test]
    public void SheAndHerWyrmSwingWhereTheClearsDoAndNoMore()
    {
        var timeline = WholeRun();
        Assert.Multiple(() =>
        {
            foreach (var id in new[] { P4ActionId.UsurperAutoAttack, P4ActionId.WyrmAutoAttack })
                Assert.That(Times(timeline, "ability", id), Is.EqualTo(SwingsInTheClears).Within(0.1f), $"{id}");
        });
    }

    // Each bar as the clears start it, but Hallowed Wings's side and Morn Afah's, which every clear casts at once.
    // Akh Rhai's eight bars, one under each player, start together.
    private static readonly (uint Id, float[] At)[] BarsInTheClears =
    [
        (P4ActionId.Materialization, [5.21f]),
        (ActionId.AkhRhaiCast, [19.43f]),
        (ActionId.DarklitDragonsong, [28.97f]),
        (ActionId.PathOfLightCast, [37.12f]),
        (ActionId.SpiritTakerCast, [45.15f, 129.56f]),
        (ActionId.SomberDanceCast, [51.31f]),
        (ActionId.AkhMornUsurper, [65.74f, 148.47f]),
        (P4ActionId.MornAfahCast, [73.92f, 156.65f]),
        (ActionId.CrystallizeTimeUsurper, [85.46f]),
    ];

    [Test]
    public void TheBarsStartWhereTheClearsStartThem()
    {
        var timeline = WholeRun();
        Assert.Multiple(() =>
        {
            foreach (var (id, at) in BarsInTheClears)
                Assert.That(Times(timeline, "cast", id).Distinct(), Is.EqualTo(at).Within(0.1f), $"{id}");
        });
    }

    [Test]
    public void TheHitsLandWhereTheClearsLandThem()
    {
        var timeline = WholeRun();
        float[] akhMorns = [70.60f, 71.67f, 72.74f, 73.81f, 153.35f, 154.42f, 155.49f, 156.56f];
        Assert.Multiple(() =>
        {
            Assert.That(Times(timeline, "ability", ActionId.AkhMornUsurperHit), Is.EqualTo(akhMorns).Within(0.1f), "Akh Morn");
            Assert.That(Times(timeline, "ability", P4ActionId.MornAfah), Is.EqualTo(new[] { 80.79f, 163.51f }).Within(0.1f), "Morn Afah");
            Assert.That(Times(timeline, "ability", ActionId.SpiritTaker), Is.EqualTo(new[] { 48.14f, 132.60f }).Within(0.1f), "Spirit Taker");
        });
    }

    [Test]
    public void TheyAreTargetableAsTheClearsShow()
    {
        var seen = new List<(float At, bool Usurper, bool Oracle)>();
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            Probe = p =>
            {
                foreach (var at in new[] { 1f, 25.3f, 25.7f, 99.0f, 100.0f, 148.3f, 148.6f })
                    if (p.Crossed(at)) seen.Add((at, Boss(p.World, BNpcBaseId.UsurperP4)!.Targetable, Boss(p.World, BNpcBaseId.OracleP4)!.Targetable));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Is.EqualTo(new[]
        {
            (1f, true, false), (25.3f, true, false), (25.7f, true, true), (99.0f, false, true), (100.0f, false, false),
            (148.3f, false, false), (148.6f, true, true),
        }));
    }

    [Test]
    public void HerWyrmLeavesWithHerAndComesBackForAkhMorn()
    {
        var wyrms = new List<int>();
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            Probe = p =>
            {
                foreach (var at in new[] { 14.5f, 15f, 98.4f, 98.8f, 147.6f, 148f })
                    if (p.Crossed(at)) wyrms.Add(p.World.Children.OfType<SimEnemy>().Count(e => e.BNpcBaseId == BNpcBaseId.GreatWyrm));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(wyrms, Is.EqualTo(new[] { 0, 1, 1, 0, 0, 1 }));
    }

    // She comes on the far side of where the Oracle fell in P3, facing the middle, turns to the main tank as she wakes,
    // walks in after the party once Akh Rhai has its spots and stands in the middle with her wyrm for Darklit Dragonsong.
    [TestCase(true, 1f)]
    [TestCase(false, -1f)]
    public void SheComesOnTheFarSideOfWhereTheOracleFellAndEndsInTheMiddle(bool oracleFellOnA, float side)
    {
        var read = new Dictionary<float, (Vector2 Her, float Facing, Vector2? Wyrm)>();
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 30f,
            Overrides = o => ((FruP4UsurperOracleStateOverrides)o).OracleFellOnA = oracleFellOnA,
            Probe = p =>
            {
                foreach (var at in new[] { 0.5f, 11.0f, 13.0f, 22.5f, 27.5f, 28.35f })
                {
                    if (!p.Crossed(at)) continue;
                    var her = Boss(p.World, BNpcBaseId.UsurperP4)!;
                    var wyrm = Boss(p.World, BNpcBaseId.GreatWyrm);
                    read[at] = (new(her.Position.X, her.Position.Z), her.Rotation, wyrm is null ? null : new Vector2(wyrm.Position.X, wyrm.Position.Z));
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        var spawn = new Vector2(0f, 10f * side);
        var walkedIn = new Vector2(0f, 3.5f * side);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(read[0.5f].Her, spawn), Is.LessThan(0.1f), "where she comes");
            Assert.That(Turn(read[0.5f].Facing, side > 0 ? MathF.PI : 0f), Is.LessThan(0.05f), "facing the middle");
            Assert.That(Turn(read[11.0f].Facing, read[0.5f].Facing), Is.LessThan(0.05f), "before she wakes");
            Assert.That(Turn(read[13.0f].Facing, read[0.5f].Facing), Is.GreaterThan(0.1f), "turned to the main tank");
            Assert.That(Vector2.Distance(read[22.5f].Her, spawn), Is.LessThan(0.1f), "through Akh Rhai");
            Assert.That(Vector2.Distance(read[22.5f].Wyrm!.Value, spawn), Is.LessThan(0.1f), "her wyrm through Akh Rhai");
            Assert.That(Vector2.Distance(read[27.5f].Her, walkedIn), Is.LessThan(0.3f), "walked in");
            Assert.That(Vector2.Distance(read[27.5f].Wyrm!.Value, walkedIn), Is.LessThan(0.3f), "her wyrm walked in");
            Assert.That(read[28.35f].Her.Length(), Is.LessThan(0.1f), "in the middle");
            Assert.That(Turn(read[28.35f].Facing, MathF.PI), Is.LessThan(0.05f), "facing north");
            Assert.That(read[28.35f].Wyrm!.Value.Length(), Is.LessThan(0.1f), "her wyrm in the middle");
        });

        static float Turn(float a, float b) => MathF.Abs(MathF.IEEERemainder(a - b, MathF.Tau));
    }

    // Crystallize Time's two wing knockbacks spare whoever holds a knockback immunity (Arm's Length's status here), as
    // retail's do: a player who stands wrong for them may use one.
    [TestCase(137.3f, false, false)]
    [TestCase(141.5f, true, false)]
    public void KnockbackImmunityHoldsThePlayerThroughTheWings(float pressedAt, bool firstMoves, bool secondMoves)
    {
        const float crystallizeTime = 84.0f;
        var at = new Dictionary<float, Vector2>();
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            StopAt = 150f - crystallizeTime,
            Overrides = o => ((FruP4UsurperOracleStateOverrides)o).StartFrom = FruP4UsurperOraclePart.CrystallizeTime,
            Probe = p =>
            {
                var me = p.World.Party.Get(MeleeDpsA)!;
                if (p.Crossed(pressedAt - crystallizeTime)) me.AddStatus(1209, 6f);
                foreach (var t in new[] { 138.0f, 140.5f, 145.0f })
                    if (p.Crossed(t - crystallizeTime)) at[t] = new(me.Position.X, me.Position.Z);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(at[138.0f], at[140.5f]) > 10f, Is.EqualTo(firstMoves), "the first wing");
            Assert.That(Vector2.Distance(at[140.5f], at[145.0f]) > 10f, Is.EqualTo(secondMoves), "the second wing");
        });
    }

    [TestCase(FruP4UsurperOraclePart.DarklitDragonsong, 0f, 0f, 3.54f, 0f)]
    [TestCase(FruP4UsurperOraclePart.CrystallizeTime, -3.55f, 0f, 3.53f, 0f)]
    public void ALaterStartFindsBothUpWithTheWyrmAndTheFragment(FruP4UsurperOraclePart part, float usurperX, float usurperZ, float oracleX, float oracleZ)
    {
        var targetable = false;
        var transfigured = false;
        Vector2 usurperAt = default, oracleAt = default;
        var wyrms = 0;
        var fragments = 0;
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 0.6f,
            Overrides = o => ((FruP4UsurperOracleStateOverrides)o).StartFrom = part,
            Probe = p =>
            {
                if (!p.Crossed(0.1f)) return;
                var usurper = Boss(p.World, BNpcBaseId.UsurperP4)!;
                var oracle = Boss(p.World, BNpcBaseId.OracleP4)!;
                targetable = usurper.Targetable && oracle.Targetable;
                transfigured = usurper.HasStatus(TransfigurationStatus);
                usurperAt = new(usurper.Position.X, usurper.Position.Z);
                oracleAt = new(oracle.Position.X, oracle.Position.Z);
                wyrms = p.World.Children.OfType<SimEnemy>().Count(e => e.BNpcBaseId == BNpcBaseId.GreatWyrm);
                fragments = p.World.Children.OfType<SimEnemy>().Count(e => e.BNpcBaseId == BNpcBaseId.FragmentOfFate);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(targetable, Is.True);
            Assert.That(transfigured, Is.True);
            Assert.That(Vector2.Distance(usurperAt, new(usurperX, usurperZ)), Is.LessThan(0.1f));
            Assert.That(Vector2.Distance(oracleAt, new(oracleX, oracleZ)), Is.LessThan(0.1f));
            Assert.That((wyrms, fragments), Is.EqualTo((1, 1)));
        });
    }

    // A later start finds the Usurper in her dragon form. The client has her only some frames after her spawn, as in
    // game, and drops a form sent to her before.
    [TestCase(FruP4UsurperOraclePart.DarklitDragonsong)]
    [TestCase(FruP4UsurperOraclePart.CrystallizeTime)]
    public void ALaterStartShowsHerDragonFormOnceSheIsThere(FruP4UsurperOraclePart part)
    {
        var rows = new List<Dictionary<string, string>>();
        string? usurper = null;
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 1f,
            Overrides = o =>
            {
                ((FruP4UsurperOracleStateOverrides)o).StartFrom = part;
                ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = (2, 6);
            },
            Probe = p =>
            {
                if (!p.Crossed(0.9f)) return;
                usurper = Boss(p.World, BNpcBaseId.UsurperP4)?.EntityId.ToString("X8");
                rows.AddRange(p.Fake.Timeline.Rows);
            },
        });
        Assert.That(run.Passed, run.ToString);
        var forms = rows.Where(r => r["kind"] == "ac" && r["id"] == "0x5FB" && r["actor"] == usurper
                                    && r["p"] == $"0x{UsurperDragonBNpcState:X}");
        Assert.That(forms.Count(), Is.EqualTo(1));
    }

    private static SimEnemy? Boss(SimWorld world, uint bnpcBaseId)
        => world.Children.OfType<SimEnemy>().SingleOrDefault(e => e.BNpcBaseId == bnpcBaseId);

    [Test]
    public void StayingInAkhRhaiDies()
        => P4(MainTank)
            .FreezeAt(19.6f)
            .ShouldKill(ActionId.AkhRhai, MainTank);

    [Test]
    public void CurseTooShortWipes()
        => P4(RegenHealer)
            .TeleportAt(42.5f, to: new(0, 3))
            .ShouldKill(ActionId.RefulgentFate, PerRole.All);

    [Test]
    public void TowerSoakedAloneKillsSoaker()
        => P4(MainTank)
            .TeleportAt(44.9f, to: new(8, -12))
            .ShouldKill(ActionId.BrightHunger, RegenHealer)
            .ShouldKill(ActionId.RefulgentFate, AllBut(RegenHealer));

    [Test]
    public void PathOfLightOnFragmentFails()
        => P4(MeleeDpsB)
            .TeleportAt(45.8f, to: new(0, -4))
            .ShouldFail();

    [Test]
    public void SpiritTakerOnFragmentFails()
        => P4(MeleeDpsA)
            .TeleportAt(47.9f, to: new(0, -12))
            .ShouldFail();

    [Test]
    public void StandingOnWingSideDies()
        => P4(MeleeDpsA)
            .TeleportAt(52.7f, to: new(4, -6))
            .TeleportAt(52.95f, to: new(-4, -6))
            .ShouldKill(ActionId.HallowedWingsRight, MeleeDpsA);

    [Test]
    public void DarkWaterShortABodyKillsStackers()
        => P4(MeleeDpsA)
            .TeleportAt(52.95f, to: new(-12, -1))
            .ShouldKill(ActionId.DarkWater, RegenHealer, MainTank, OffTank);

    // LPDU's tank plan: the main tank's invulnerability takes Somber Dance, so the off tank takes the first Akh Morn
    // alone and the main tank the second.
    [Test]
    public void TheTanksTakeLpdusJobsUnlessToldOtherwise([Values] PartyRole player)
    {
        var state = new FruP4UsurperOracleState(new Rng(1), player, new FruP4UsurperOracleStateOverrides());
        Assert.That((state.SomberDanceTank, state.FirstAkhMornTank, state.SecondAkhMornTank), Is.EqualTo((MainTank, OffTank, MainTank)));
    }

    // A paladin's invulnerability wouldn't be back for P5, so a paladin main tank leaves Somber Dance to the other.
    [TestCase(JobId.Warrior, MainTank)]
    [TestCase(JobId.DarkKnight, MainTank)]
    [TestCase(JobId.Gunbreaker, MainTank)]
    [TestCase(JobId.Paladin, OffTank)]
    public void APaladinMainTankLeavesSomberDanceToTheOffTank(JobId job, PartyRole somberDance)
    {
        FruP4UsurperOracleState? state = null;
        ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 1f,
            Overrides = _ => ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job,
            Probe = p => state ??= ((FruP4UsurperOracleScenario)p.Game.ActiveScenario!).State,
        });
        var other = FruP4UsurperOracleState.OtherTank(somberDance);
        Assert.That((state!.SomberDanceTank, state.FirstAkhMornTank, state.SecondAkhMornTank), Is.EqualTo((somberDance, other, somberDance)));
    }

    [Test]
    public void SomberDanceAndTheAkhMornsLandOnLpdusTanks()
    {
        const float somberFar = 56.67f, somberNear = 59.87f, firstAkhMorn = 70.6f, secondAkhMorn = 153.3f;
        var somber = new List<PartyRole>();
        var alone = new List<PartyRole>();
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            Probe = p =>
            {
                if (p.Crossed(somberFar)) somber.Add(NearestToTheOracleFirst(p.World)[^1]);
                if (p.Crossed(somberNear)) somber.Add(NearestToTheOracleFirst(p.World)[0]);
                if (p.Crossed(firstAkhMorn) || p.Crossed(secondAkhMorn))
                    alone.Add(p.World.Party.FilledSlots().MaxBy(slot => slot.member.Position.Length()).role);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(somber, Is.EqualTo(new[] { MainTank, MainTank }), "Somber Dance");
            Assert.That(alone, Is.EqualTo(new[] { OffTank, MainTank }), "Akh Morn, alone");
        });

        static PartyRole[] NearestToTheOracleFirst(SimWorld world) => world.Party.FilledSlots()
            .OrderBy(slot => Vector3.Distance(slot.member.Position, Boss(world, BNpcBaseId.OracleP4)!.Position))
            .Select(slot => slot.role)
            .ToArray();
    }

    [Test]
    public void NonTankFarthestTakesSomberDance()
        => P4(CasterDps)
            .TeleportAt(56.5f, to: new(12, -15))
            .ShouldKill(ActionId.SomberDanceFar, CasterDps);

    [Test]
    public void NonTankNearestTakesSomberDance()
        => P4(MeleeDpsB)
            .TeleportAt(59.5f, to: new(-9, -1))
            .ShouldKill(ActionId.SomberDanceNear, MeleeDpsB);

    [Test]
    public void NonTankJoiningSoloAkhMornDies()
        => P4(MeleeDpsA)
            .TeleportAt(70.4f, to: new(0, 6.5f))
            .ShouldKill(ActionId.AkhMornOracleHit, MeleeDpsA);

    [Test]
    public void StandingInBothAkhMornsDies()
        => P4(MeleeDpsA)
            .TeleportAt(70.4f, to: new(0, 3.25f))
            .ShouldKill(ActionId.AkhMornOracleHit, MeleeDpsA);

    [Test]
    public void MornAfahShortOfTheWholePartyKillsEveryoneInIt()
        => P4(PhysRangedDps)
            .TeleportAt(80.5f, to: new(10, 10))
            .ShouldKill(P4ActionId.MornAfah, AllBut(PhysRangedDps));

    [Test]
    public void StandingInMaelstromDies()
        => P4(MainTank)
            .TeleportAt(106.96f, to: new(0, 8))
            .ShouldKill(ActionId.Maelstrom, MainTank);

    // Each head at a catch in the clears; the west one mirrors the east one.
    [Test]
    public void TheHeadsFlyWhereTheClearsCatchThem()
    {
        (float At, Vector2 East)[] catches = [(110.03f, new(12.18f, -2.14f)), (114.66f, new(7.94f, 9.74f))];
        var heads = HeadsAt(catches.Select(c => c.At).ToArray(), out _, out _, everyoneInTheMiddle: true);
        Assert.Multiple(() =>
        {
            foreach (var (at, east) in catches)
            {
                Assert.That(Vector2.Distance(heads[at].Single(h => h.X > 0f), east), Is.LessThan(0.3f), $"east at {at}");
                Assert.That(Vector2.Distance(heads[at].Single(h => h.X < 0f), east * new Vector2(-1f, 1f)), Is.LessThan(0.3f), $"west at {at}");
            }
        });
    }

    [Test]
    public void TheFirstCatchDoesntSlowAHead()
    {
        const float betweenTheCatches = 113.5f;
        var caught = HeadsAt([betweenTheCatches], out var run, out var timeline)[betweenTheCatches];
        var uncaught = HeadsAt([betweenTheCatches], out _, out _, everyoneInTheMiddle: true)[betweenTheCatches];
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Times(timeline, "ability", ActionId.LongingOfTheLost).Count(t => t < betweenTheCatches - CrystallizePartAt), Is.EqualTo(2), "both fed once");
            Assert.That(caught, Has.Count.EqualTo(2));
            Assert.That(caught.OrderBy(h => h.X).Zip(uncaught.OrderBy(h => h.X), Vector2.Distance), Is.All.LessThan(0.1f));
        });
    }

    // Nobody catches them: they pass each other in the south, vanish back in the north and wipe the party.
    [Test]
    public void HeadsNobodyCatchesFlyTheWholeLapAndWipeTheParty()
    {
        const float south = 117.66f, west = 124.65f, north = 131.06f;
        var heads = HeadsAt([south, west, north, 135.5f], out var run, out var timeline, everyoneInTheMiddle: true);
        Assert.Multiple(() =>
        {
            Assert.That(heads[south], Has.All.Matches<Vector2>(h => Vector2.Distance(h, new(0f, 13f)) < 0.6f), "in the south");
            Assert.That(heads[west].Select(h => h.X).Order(), Is.EqualTo(new[] { -12.64f, 12.64f }).Within(0.4f), "crossed over");
            Assert.That(heads[north], Has.Count.EqualTo(2).And.All.Matches<Vector2>(h => Vector2.Distance(h, new(0f, -13f)) < 0.4f), "back in the north");
            Assert.That(heads[135.5f], Is.Empty, "gone");
            Assert.That(Times(timeline, "ability", ActionId.JoylessDragonsong), Is.EqualTo(new[] { 135.23f - CrystallizePartAt }).Within(0.1f));
            Assert.That(run.Warnings.Count(w => w.Contains("a dragon head kept a catch")), Is.EqualTo(8), "killed");
        });
    }

    // An overlay that reads the debuffs looks for them then, however late the client has them.
    [Test]
    public void TheHourglassesStandAsTheDebuffsLand()
    {
        var standing = -1;
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 100f - CrystallizePartAt,
            SpawnFrames = (6, 6),
            SpawnsPerFrame = 3,
            Overrides = o => ((FruP4UsurperOracleStateOverrides)o).StartFrom = FruP4UsurperOraclePart.CrystallizeTime,
            Probe = p =>
            {
                if (standing >= 0 || !p.World.Party.ActiveMembers().Any(m => m.HasStatus(StatusId.Wyrmfang))) return;
                standing = p.World.Children.OfType<SimEnemy>().Count(e => e.BNpcBaseId == BNpcBaseId.SorrowsHourglassP4 && !e.PacketSpawnPending);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(standing, Is.EqualTo(6));
    }

    private const float CrystallizePartAt = 84f;

    private static Dictionary<float, List<Vector2>> HeadsAt(float[] times, out ScenarioRun run, out SimTimeline timeline, bool everyoneInTheMiddle = false)
    {
        var heads = new Dictionary<float, List<Vector2>>();
        SimTimeline? played = null;
        run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 137f - CrystallizePartAt,
            GodMode = everyoneInTheMiddle,
            WriteArtifactsOnFailure = !everyoneInTheMiddle,
            Overrides = o => ((FruP4UsurperOracleStateOverrides)o).StartFrom = FruP4UsurperOraclePart.CrystallizeTime,
            Probe = p =>
            {
                played ??= p.Fake.Timeline;
                foreach (var at in times)
                    if (p.Crossed(at - CrystallizePartAt))
                        heads[at] = p.World.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId == BNpcBaseId.DrachenWanderer)
                            .Select(e => new Vector2(e.Position.X, e.Position.Z)).ToList();
                if (!everyoneInTheMiddle || p.Time < 15f) return;
                foreach (var member in p.World.Party.ActiveMembers())
                {
                    member.StopMoving();
                    member.SetPosition(new Vector3(0f, 0f, 3f));
                }
            },
        });
        timeline = played!;
        return heads;
    }

    [Test]
    public void FireworkOnFragmentFails()
        => P4(RegenHealer)
            .TeleportAt(110.16f, to: new(0, -13))
            .ShouldFail();

    [Test]
    public void WyrmfangRunningOutKills()
        => P4(RegenHealer)
            .At(126f, p => p.Member(RegenHealer)!.AddStatus(StatusId.Wyrmfang, 136.28f - 126f))
            .ShouldDieOfStatus(StatusId.Wyrmfang, RegenHealer);

    [Test]
    public void SecondWingOnVulnDies()
        => P4(OffTank)
            .TeleportAt(142.76f, to: new(-10.44f, -11f))
            .ShouldKill(ActionId.HallowedWingsKnockback, OffTank);

    [Test]
    public void NonTankJoiningTheSecondSoloAkhMornDies()
        => P4(MeleeDpsA)
            .TeleportAt(153.1f, to: new(0, 6.5f))
            .ShouldKill(ActionId.AkhMornUsurperHit, MeleeDpsA);
}
