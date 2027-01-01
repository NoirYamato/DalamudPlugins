using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P3Oracle;
using AnoMech.Scenarios.Fru.P3UltimateRelativity;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class FruP3OracleLpduAiTests
{
    private const int Lpdu = 0;
    private const float ShellCrusherLandsFromRelativity = 61f;

    private static ScenarioRun Run(int seed, Action<FruP3OracleStateOverrides> set, FruP3OraclePart from, float? stopAt = null)
        => ScenarioRun.Execute(typeof(FruP3OracleScenario), Lpdu, seed, new ScenarioRunOptions
        {
            StopAt = stopAt,
            Overrides = o =>
            {
                var overrides = (FruP3OracleStateOverrides)o;
                overrides.StartFrom = from;
                set(overrides);
            },
        });

    private static void AllClear(IEnumerable<(string Case, ScenarioRun Run)> runs)
    {
        var failures = runs.Where(r => !r.Run.Passed).Select(r => $"{r.Case}: {r.Run}").ToList();
        Assert.That(failures, Is.Empty, string.Join(Environment.NewLine, failures));
    }

    private static readonly int[] Masks = [0, 255, 0b01010101, 0b00111100];

    [Test]
    public void ClearsRelativityWhereverItsNorthTurns([Values] bool dpsIce)
        => AllClear(
            from north in Enumerable.Range(0, 8)
            from mask in Masks
            select ($"north {north}, mask {mask}", Run(north * 4 + Array.IndexOf(Masks, mask) + 1, o =>
            {
                o.DpsIce = dpsIce;
                o.NorthPin = north;
                o.ClockwiseMaskPin = mask;
            }, FruP3OraclePart.UltimateRelativity, ShellCrusherLandsFromRelativity)));

    private static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];

    private static IEnumerable<(PartyRole Long, PartyRole Medium)> LongAndMedium(PartyRole[] seats)
        => from first in seats from second in seats where first != second select (first, second);

    [Test]
    public void ClearsRelativityWhoeverHoldsEachDpsDebuff([Values] bool dpsIce)
        => AllClear(LongAndMedium(Dps).Select((pick, i) => ($"long {pick.Long}, medium {pick.Medium}", Run(i + 40, o =>
        {
            o.DpsIce = dpsIce;
            o.DebuffsPin = Debuffs(pick.Long, pick.Medium, OffTank, MainTank);
            o.ShellCrusherTargetPin = (PartyRole)(i % 8);
        }, FruP3OraclePart.UltimateRelativity, ShellCrusherLandsFromRelativity))));

    [Test]
    public void ClearsRelativityWhoeverHoldsEachSupportDebuff([Values] bool dpsIce)
        => AllClear(LongAndMedium(Supports).Select((pick, i) => ($"short {pick.Long}, medium {pick.Medium}", Run(i + 60, o =>
        {
            o.DpsIce = dpsIce;
            o.DebuffsPin = Debuffs(CasterDps, PhysRangedDps, pick.Long, pick.Medium);
            o.ShellCrusherTargetPin = (PartyRole)(i % 8);
        }, FruP3OraclePart.UltimateRelativity, ShellCrusherLandsFromRelativity))));

    private static Dictionary<PartyRole, RelativityDebuff> Debuffs(PartyRole longDps, PartyRole mediumDps, PartyRole shortSupport, PartyRole mediumSupport)
    {
        var debuffs = new Dictionary<PartyRole, RelativityDebuff>();
        foreach (var role in Dps)
            debuffs[role] = role == longDps ? RelativityDebuff.LongDps : role == mediumDps ? RelativityDebuff.MediumDps : RelativityDebuff.ShortDps;
        foreach (var role in Supports)
            debuffs[role] = role == shortSupport ? RelativityDebuff.ShortSupport : role == mediumSupport ? RelativityDebuff.MediumSupport : RelativityDebuff.LongSupport;
        return debuffs;
    }

    [Test]
    public void ClearsApocalypseFromEveryFirstLightsWhoeverSpiritTakerJumps([Values] bool clockwise)
        => AllClear(
            from lights in Enumerable.Range(0, 4)
            from role in PerRole.All
            select ($"lights {lights}, Spirit Taker on {role}", Run(lights * 8 + (int)role + 1, o =>
            {
                o.FirstLights = lights;
                o.Clockwise = clockwise;
                o.SpiritTaker = role;
            }, FruP3OraclePart.Apocalypse)));

    // LPDU's spread keeps its sides whichever way the lights turn: facing her, MT, H1, M1 and R1 left of OT, H2, M2 and R2.
    [Test]
    public void TheFirstOfEachPairSpreadsLeftFacingHerWhicheverWayTheLightsTurn([Values(0, 1, 2, 3)] int lights, [Values] bool clockwise)
    {
        const float from = 101.0f;
        var at = FruP3OracleState.ApocalypseAt + AnoMech.Scenarios.Fru.P3Apocalypse.FruP3ApocalypseState.WaveAt(0);
        var clockwiseOfTheSecond = new Dictionary<PartyRole, float>();
        var run = ScenarioRun.Execute(typeof(FruP3OracleScenario), Lpdu, lights + 30, new ScenarioRunOptions
        {
            StopAt = at + 1f - from,
            Overrides = o =>
            {
                var overrides = (FruP3OracleStateOverrides)o;
                overrides.StartFrom = FruP3OraclePart.Apocalypse;
                overrides.FirstLights = lights;
                overrides.Clockwise = clockwise;
                overrides.WaterDurationsPin = [0, 1, 2, 3, 0, 1, 2, 3];
            },
            Probe = p =>
            {
                if (!p.Crossed(at - from)) return;
                foreach (var (first, second) in new[] { (MainTank, OffTank), (RegenHealer, ShieldHealer), (MeleeDpsA, MeleeDpsB), (PhysRangedDps, CasterDps) })
                    clockwiseOfTheSecond[first] = MathF.IEEERemainder(Bearing(p, first) - Bearing(p, second), 360f);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(clockwiseOfTheSecond.Values, Has.Count.EqualTo(4).And.All.InRange(15f, 50f), string.Join(", ", clockwiseOfTheSecond));

        static float Bearing(ScenarioProbe p, PartyRole seat)
        {
            var spot = p.Member(seat)!.Position;
            return MathF.Atan2(spot.X, -spot.Z) * 180f / MathF.PI;
        }
    }

    // The supports take each way their four can hold the waters (none, 1, 2 and 3, two of each at most); the DPS the rest.
    private static IEnumerable<int[]> SupportWaters()
        => from none in Enumerable.Range(0, 3)
           from first in Enumerable.Range(0, 3)
           from second in Enumerable.Range(0, 3)
           let third = 4 - none - first - second
           where third is >= 0 and <= 2
           select Enumerable.Repeat(0, none).Concat(Enumerable.Repeat(1, first)).Concat(Enumerable.Repeat(2, second)).Concat(Enumerable.Repeat(3, third)).ToArray();

    private static int[] Rest(int[] supports)
    {
        var left = new List<int> { 0, 0, 1, 1, 2, 2, 3, 3 };
        foreach (var water in supports) left.Remove(water);
        return [.. left];
    }

    [Test]
    public void ClearsApocalypseInEveryWaterLayout([Values] bool reversed)
        => AllClear(SupportWaters().Select((supports, i) =>
        {
            var dps = Rest(supports);
            if (reversed) (supports, dps) = (supports.Reverse().ToArray(), dps.Reverse().ToArray());
            var waters = new int[8];
            for (var k = 0; k < 4; k++)
            {
                waters[(int)Supports[k]] = supports[k];
                waters[(int)Dps[k]] = dps[k];
            }
            return ($"waters {string.Join("", waters)}", Run(i + 100, o =>
            {
                o.WaterDurationsPin = waters;
                o.FirstLights = i % 4;
                o.Clockwise = i % 2 == 0;
            }, FruP3OraclePart.Apocalypse));
        }));

    // Only Dark Water III's timer says who swaps: the stack markers come first and name no duration. MT and M2 hold the
    // supports' and the DPS' first short pair, so they trade places once the timers show, and no one else moves.
    [Test]
    public void SwapsForDarkWaterOnlyOnceTheTimersShow()
    {
        const float from = 101.0f;
        var shown = FruP3OracleState.ApocalypseAt + AnoMech.Scenarios.Fru.P3Apocalypse.FruP3ApocalypseState.WaterAppliedAt;
        var before = new Dictionary<PartyRole, System.Numerics.Vector3>();
        var after = new Dictionary<PartyRole, System.Numerics.Vector3>();
        var run = ScenarioRun.Execute(typeof(FruP3OracleScenario), Lpdu, 7, new ScenarioRunOptions
        {
            StopAt = shown + 5.5f - from,
            Overrides = o =>
            {
                var overrides = (FruP3OracleStateOverrides)o;
                overrides.StartFrom = FruP3OraclePart.Apocalypse;
                overrides.WaterDurationsPin = [1, 1, 2, 0, 2, 3, 3, 0];
            },
            Probe = p =>
            {
                if (p.Crossed(shown - 0.05f - from))
                    foreach (var seat in PerRole.All) before[seat] = p.Member(seat)!.Position;
                if (p.Crossed(shown + 5f - from))
                    foreach (var seat in PerRole.All) after[seat] = p.Member(seat)!.Position;
            },
        });
        Assert.That(run.Passed, run.ToString);
        var moved = PerRole.All.Where(seat => System.Numerics.Vector3.Distance(before[seat], after[seat]) > 5f).ToList();
        Assert.That(moved, Is.EquivalentTo(new[] { MainTank, MeleeDpsB }),
            string.Join(", ", PerRole.All.Select(seat => $"{seat} {System.Numerics.Vector3.Distance(before[seat], after[seat]):F1}")));
    }
}
