using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using AnoMech.Scenarios.Fru.P4UsurperOracle;
using static AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Tests;

// Where LPDU's fast dragon guide has everybody, debuff by debuff, as each part of Crystallize Time lands.
public class FruP4CrystallizeTimeFastDragonTests
{
    private const int Lpdu = 0;
    // The run's clock when the cast starts.
    private const float Cast = 0.46f;
    private const float FirstHourglasses = Cast + 22.2f;
    private const float Knockback = Cast + 25.9f;
    private const float SecondHourglasses = Cast + 28.2f;
    private const float FirstHeadsPuddles = Cast + 33f;
    private const float ThirdStrip = Cast + 36.05f;
    private const float FourthStrip = Cast + 38.1f;

    private sealed record Snapshot(FruP4CrystallizeTimeState State, Dictionary<PartyRole, (Vector3 At, bool Cleansed)> Party)
    {
        public IEnumerable<Vector3> Holding(CrystallizeDebuff debuff) => State.Holders(debuff).Select(role => Party[role].At);
        public Vector3 One(CrystallizeDebuff debuff) => Holding(debuff).Single();
        public Vector3 West(CrystallizeDebuff debuff) => Holding(debuff).MinBy(at => at.X);
        public Vector3 East(CrystallizeDebuff debuff) => Holding(debuff).MaxBy(at => at.X);
        public bool IsCleansed(CrystallizeDebuff debuff) => Party[State.Holders(debuff).Single()].Cleansed;
    }

    [Test]
    public void StandsOnTheRimsSmallDiamonds([Values] bool slowNorthwest)
    {
        var at = Play(CrystallizeCorner.SE, slowNorthwest, FirstHourglasses, Knockback);
        var (before, after) = (at[FirstHourglasses], at[Knockback]);
        Assert.Multiple(() =>
        {
            Assert.That(Diamonds(before.One(CrystallizeDebuff.BlueEruption)), Is.EqualTo(1f).Within(0.1f), "Dark Eruption before the first hourglasses");
            Assert.That(Diamonds(after.One(CrystallizeDebuff.BlueEruption)), Is.EqualTo(2f).Within(0.1f), "Dark Eruption after them");
            Assert.That(after.One(CrystallizeDebuff.BlueEruption).X < 0f, Is.EqualTo(slowNorthwest), "Dark Eruption by the slowed hourglass");
            foreach (var aero in new[] { before.West(CrystallizeDebuff.RedAero), before.East(CrystallizeDebuff.RedAero) })
                Assert.That(Diamonds(aero), Is.EqualTo(1f).Within(0.1f), "Dark Aero before the first hourglasses");
            foreach (var aero in new[] { after.West(CrystallizeDebuff.RedAero), after.East(CrystallizeDebuff.RedAero) })
                Assert.That(Diamonds(aero), Is.EqualTo(3f).Within(0.1f), "Dark Aero after them");
            var behind = slowNorthwest ? after.East(CrystallizeDebuff.RedAero) : after.West(CrystallizeDebuff.RedAero);
            foreach (var blue in new[] { CrystallizeDebuff.BlueIce, CrystallizeDebuff.BlueWater, CrystallizeDebuff.BlueDarkness })
            {
                Assert.That(Diamonds(after.One(blue)), Is.EqualTo(3f).Within(0.3f), $"{blue} in front of the Aero");
                Assert.That(after.One(blue).Length(), Is.LessThan(behind.Length() - 1f), $"{blue} in front of the Aero");
            }
        });
    }

    [Test]
    public void OnlyThePartysAeroGoesForItsHeadAtOnce([Values] bool slowNorthwest)
    {
        var at = Play(CrystallizeCorner.SE, slowNorthwest, SecondHourglasses)[SecondHourglasses];
        var partys = slowNorthwest ? at.East(CrystallizeDebuff.RedAero) : at.West(CrystallizeDebuff.RedAero);
        var other = slowNorthwest ? at.West(CrystallizeDebuff.RedAero) : at.East(CrystallizeDebuff.RedAero);
        Assert.Multiple(() =>
        {
            Assert.That(partys.Z, Is.EqualTo(10f).Within(0.5f), "the party's Aero waits for its head");
            Assert.That(other.Z, Is.GreaterThan(17f), "the other waits out the hourglass in the south");
        });
    }

    [Test]
    public void TheBlueOnesStayWithThePartyUntilTheStripsBeforeTheirPuddlesAreBy([Values] CrystallizeCorner corner)
    {
        var at = Play(corner, slowNorthwest: true, FirstHeadsPuddles, ThirdStrip, FourthStrip);
        var east = corner is CrystallizeCorner.NE or CrystallizeCorner.SE;
        var (farSide, farSouth) = east ? (CrystallizeDebuff.BlueEruption, CrystallizeDebuff.BlueIce) : (CrystallizeDebuff.BlueDarkness, CrystallizeDebuff.BlueWater);
        Assert.Multiple(() =>
        {
            foreach (var blue in new[] { CrystallizeDebuff.BlueIce, CrystallizeDebuff.BlueWater, CrystallizeDebuff.BlueDarkness, CrystallizeDebuff.BlueEruption })
                Assert.That(Vector3.Distance(at[FirstHeadsPuddles].One(blue), at[FirstHeadsPuddles].West(CrystallizeDebuff.RedIce)), Is.LessThan(1f), $"{blue} north with the party");
            foreach (var far in new[] { farSide, farSouth })
            {
                Assert.That(Vector3.Distance(at[ThirdStrip].One(far), at[ThirdStrip].West(CrystallizeDebuff.RedIce)), Is.LessThan(1f), $"{far} still with the party as the third strip lands");
                Assert.That(at[ThirdStrip].One(far).X, east ? Is.GreaterThan(1f) : Is.LessThan(-1f), $"{far} clear of the third strip");
            }
            Assert.That(MathF.Abs(at[FourthStrip].One(farSide).X), Is.LessThan(9f), "the last one waits for the fourth strip beside its puddle");
            Assert.That(at[FourthStrip].IsCleansed(farSide), Is.False);
        });
    }

    // How many of the rim's small diamonds, 5 degrees apart, somebody stands from the nearest big one, away from east and west.
    private static float Diamonds(Vector3 at) => (45f - MathF.Atan2(MathF.Abs(at.X), MathF.Abs(at.Z)) * 180f / MathF.PI) / 5f;

    private static Dictionary<float, Snapshot> Play(CrystallizeCorner corner, bool slowNorthwest, params float[] moments)
    {
        var taken = new Dictionary<float, Snapshot>();
        var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), Lpdu, 800 + (int)corner, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            StopAt = moments.Max() + 0.5f,
            Overrides = o =>
            {
                var overrides = (FruP4UsurperOracleStateOverrides)o;
                overrides.StartFrom = FruP4UsurperOraclePart.CrystallizeTime;
                overrides.Corner = corner;
                overrides.SlowNorthwest = slowNorthwest;
            },
            Probe = p =>
            {
                foreach (var moment in moments.Where(p.Crossed))
                    taken[moment] = new Snapshot(((FruP4UsurperOracleScenario)p.Game.ActiveScenario!).State!.Crystallize,
                        PerRole.All.ToDictionary(role => role, role => (p.Member(role)!.Position, !p.Member(role)!.HasStatus(StatusId.Wyrmfang))));
            },
        });
        Assert.That(run.Failure, Is.Null);
        return taken;
    }
}
