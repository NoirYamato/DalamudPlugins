using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using AnoMech.Scenarios.Fru.P4UsurperOracle;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Tests;

public class FruP4UsurperOracleLpduAiTests
{
    private const int Lpdu = 0;
    private const float AfterTheFirstMornAfah = 82f;

    private static ScenarioRun Run(int seed, Action<FruP4UsurperOracleStateOverrides> set, FruP4UsurperOraclePart from, float? stopAt = null)
        => ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), Lpdu, seed, new ScenarioRunOptions
        {
            StopAt = stopAt,
            Overrides = o =>
            {
                var overrides = (FruP4UsurperOracleStateOverrides)o;
                overrides.StartFrom = from;
                set(overrides);
            },
        });

    private static void AllClear(IEnumerable<(string Case, ScenarioRun Run)> runs)
    {
        var failures = runs.Where(r => !r.Run.Passed).Select(r => $"{r.Case}: {r.Run}").ToList();
        Assert.That(failures, Is.Empty, string.Join(Environment.NewLine, failures));
    }

    private static readonly PartyRole[] Dps = [PhysRangedDps, CasterDps, MeleeDpsA, MeleeDpsB];

    private static IEnumerable<PartyRole[]> ChainedDpsPairs()
        => from first in Dps
           from second in Dps
           where Array.IndexOf(Dps, first) < Array.IndexOf(Dps, second)
           select new[] { first, second }.Concat(Dps.Where(d => d != first && d != second)).ToArray();

    // The party stacks on 3 when she comes on C and on 1 when she comes on A, and leaves Akh Rhai's spot as it is taken.
    [Test]
    public void StacksOnTheWaymarkByHerForAkhRhaiAndLeavesIt([Values] bool oracleFellOnA, [Values] PartyRole player)
    {
        var stack = oracleFellOnA ? new Vector2(7f, 7f) : new Vector2(-7f, -7f);
        var at19 = new List<float>();
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), Lpdu, (int)player * 2 + (oracleFellOnA ? 1 : 0) + 300, new ScenarioRunOptions
        {
            StopAt = 27f,
            PlayerRole = player,
            Overrides = o => ((FruP4UsurperOracleStateOverrides)o).OracleFellOnA = oracleFellOnA,
            Probe = p =>
            {
                if (!p.Crossed(19.4f)) return;
                at19.AddRange(p.World.Party.ActiveMembers().Select(m => Vector2.Distance(new Vector2(m.Position.X, m.Position.Z), stack)));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(at19, Has.Count.EqualTo(8).And.All.LessThan(1.5f));
    }

    [Test]
    public void ClearsDarklitWhoeverTheChainsBind()
    {
        var chains =
            from shape in Enumerable.Range(0, 3)
            from tank in new[] { MainTank, OffTank }
            from healer in new[] { RegenHealer, ShieldHealer }
            from dps in ChainedDpsPairs()
            select (Shape: shape, Tank: tank, Healer: healer, Dps: dps);
        AllClear(chains.Select((chain, i) => ($"shape {chain.Shape}, {chain.Tank}, {chain.Healer}, {chain.Dps[0]}+{chain.Dps[1]}", Run(i + 1, o =>
        {
            o.ShapePin = chain.Shape;
            o.ChainedTankPin = chain.Tank;
            o.ChainedHealerPin = chain.Healer;
            o.DpsOrderPin = chain.Dps;
            o.TetherWaterIndexPin = i % 4;
            o.FreeWaterIndexPin = i / 4 % 4;
            o.EastWing = i % 2 == 0;
            o.DarklitSpiritTaker = (PartyRole)(i % 8);
            o.SomberDanceTank = i % 3 == 0 ? MainTank : OffTank;
        }, FruP4UsurperOraclePart.DarklitDragonsong, AfterTheFirstMornAfah))));
    }

    [Test]
    public void ClearsDarklitWhereverTheWatersFall([Values] bool eastWing)
        => AllClear(
            from tether in Enumerable.Range(0, 4)
            from free in Enumerable.Range(0, 4)
            select ($"tether water {tether}, free water {free}", Run(tether * 4 + free + 100, o =>
            {
                o.TetherWaterIndexPin = tether;
                o.FreeWaterIndexPin = free;
                o.EastWing = eastWing;
            }, FruP4UsurperOraclePart.DarklitDragonsong, AfterTheFirstMornAfah)));

    [Test]
    public void ClearsDarklitWhoeverSpiritTakerJumpsOn([Values] bool eastWing)
        => AllClear(PerRole.All.Select(role => ($"Spirit Taker on {role}", Run((int)role + 200, o =>
        {
            o.DarklitSpiritTaker = role;
            o.EastWing = eastWing;
        }, FruP4UsurperOraclePart.DarklitDragonsong, AfterTheFirstMornAfah))));

    [Test]
    public void ClearsWhicheverTanksTakeSomberDanceAndTheAkhMorns()
        => AllClear(
            from somber in new[] { MainTank, OffTank }
            from first in new[] { MainTank, OffTank }
            from second in new[] { MainTank, OffTank }
            select ($"Somber Dance {somber}, Akh Morns {first} then {second}", Run(300 + (int)somber * 4 + (int)first * 2 + (int)second, o =>
            {
                o.SomberDanceTank = somber;
                o.FirstAkhMornTank = first;
                o.SecondAkhMornTank = second;
            }, FruP4UsurperOraclePart.Pull)));

    [Test]
    public void ClearsCrystallizeTimeWhereverItsLastCornerIs([Values] bool slowNorthwest)
        => AllClear(
            from corner in Enum.GetValues<CrystallizeCorner>()
            from spirit in PerRole.All
            select ($"{corner}, Spirit Taker on {spirit}", Run(400 + (int)corner * 8 + (int)spirit + (slowNorthwest ? 50 : 0), o =>
            {
                o.Corner = corner;
                o.SlowNorthwest = slowNorthwest;
                o.CrystallizeSpiritTaker = spirit;
            }, FruP4UsurperOraclePart.CrystallizeTime)));

    [Test]
    public void ClearsCrystallizeTimeWhateverDebuffsThePlayerHolds()
        => AllClear(
            from debuffs in new[]
            {
                new[] { CrystallizeDebuff.RedIce }, [CrystallizeDebuff.RedAero], [CrystallizeDebuff.BlueDarkness],
                [CrystallizeDebuff.BlueIce, CrystallizeDebuff.BlueWater, CrystallizeDebuff.BlueEruption],
            }
            from seed in Enumerable.Range(0, 8)
            select ($"{debuffs[0]}, seed {seed}", Run(500 + seed * 4 + (int)debuffs[0], o => o.PlayerDebuffs = debuffs,
                FruP4UsurperOraclePart.CrystallizeTime)));

    // A player with Wyrmfang who waits in the middle finds a puddle still there for them once every bot has had its own.
    [Test]
    public void TheBotsLeaveALatePlayerTheirPuddle(
        [Values(CrystallizeDebuff.BlueEruption, CrystallizeDebuff.BlueIce, CrystallizeDebuff.BlueDarkness, CrystallizeDebuff.BlueWater)] CrystallizeDebuff debuff,
        [Values] CrystallizeCorner corner)
    {
        const float botsAreCleansed = 43f;
        var left = 0;
        var cleansed = false;
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), Lpdu, 600 + (int)debuff * 4 + (int)corner, new ScenarioRunOptions
        {
            GodMode = true,
            WriteArtifactsOnFailure = false,
            StopAt = botsAreCleansed + 0.5f,
            Takeovers = [new Takeover(34f, new Vector2(0f, 0f))],
            Overrides = o =>
            {
                var overrides = (FruP4UsurperOracleStateOverrides)o;
                overrides.StartFrom = FruP4UsurperOraclePart.CrystallizeTime;
                overrides.PlayerDebuffs = [debuff];
                overrides.Corner = corner;
            },
            Probe = p =>
            {
                var me = p.World.Party.Player!;
                if (p.Crossed(botsAreCleansed))
                {
                    var puddles = p.World.Children.OfType<SimEventObject>().Where(e => e.EObjRowId == EObjId.DragonPuddle && e.IsAlive).ToList();
                    left = puddles.Count;
                    if (left > 0) me.SetPosition(puddles[0].Position);
                }
                cleansed = !me.HasStatus(StatusId.Wyrmfang);
            },
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That((left, cleansed), Is.EqualTo((1, true)));
    }
}
