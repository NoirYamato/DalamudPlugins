using System.Numerics;
using AnoMech.Core.UserActions;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP6Constants;
using static AnoMech.Tests.ActLogLines;

namespace AnoMech.Tests;

// Alpha Omega's Cosmo Memory cast starts at 0 s; the arena's centre is (100, 100), north toward lower y.
public class TopP6GauntletPullLogsTests
{
    private const uint AlphaOmega = 0x40000010, Helper1 = 0x40000021, Helper2 = 0x40000022;
    private const uint Ninja = 0x10000001, Dancer = 0x10000002, Sage = 0x10000003, Warrior = 0x10000004;

    [TestCase(14.4, "Matches")]
    [TestCase(15.0, "Differs")]
    public void CosmoArrowsCastIsHeldAgainstItsPartsTimeFromCosmoMemory(double arrowAt, string verdict)
    {
        var findings = Findings([Cast(arrowAt, AlphaOmega, ActionId.CosmoArrow, 6.7f)]);

        Assert.That(Named(findings, "Timeline: Cosmo Arrow 1's cast").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // Two exaflares, from north and north-east 24 y out, each with seven explosions 8 y apart through the centre, the
    // second 1.1 s after the first and the rest the given step apart; the one at the centre belongs to neither lane, so
    // each lane gives its first step and four later ones, one of them across two.
    [TestCase(1.0, "Matches")]
    [TestCase(1.1, "Differs")]
    public void AnExaflaresStepsAreTimedPerLane(double step, string verdict)
    {
        var lines = new List<string> { Cast(48.6, AlphaOmega, ActionId.UnlimitedWaveCannon, 9.7f) };
        foreach (var (lane, bearing, start) in new[] { (Helper1, 0f, 60.6), (Helper2, 45f, 61.6) })
        {
            var from = At(bearing, P6Geometry.ExaflareStartRadius);
            var way = Vector2.Normalize(new Vector2(100f, 100f) - from);
            lines.Add(Cast(start - 8, lane, ActionId.WaveCannon_7BAD, 8f));
            lines.Add(CastAt(start - 8, lane, ActionId.WaveCannon_7BAD, from, 0f));
            for (var explosion = 0; explosion < P6Geometry.ExaflareExplosions; explosion++)
                lines.Add(Hit(start + (explosion == 0 ? 0 : 1.1 + (explosion - 1) * step), lane,
                              explosion == 0 ? ActionId.WaveCannon_7BAD : ActionId.WaveCannon_7BAE,
                              ActorIds.None, sourceAt: from + way * explosion * P6Geometry.ExaflareAdvance, aoe: true));
        }

        var findings = Findings(lines);
        var first = Named(findings, "An exaflare's first step");
        var steps = Named(findings, "An exaflare's later steps apart");

        Assert.Multiple(() =>
        {
            Assert.That(first.Measured, Does.Contain("(n=2,"));
            Assert.That(first.Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(steps.Measured, Does.Contain("(n=8,"));
            Assert.That(steps.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(Named(findings, "An exaflare's first explosion").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(Named(findings, "An exaflare's explosions apart").Verdict, Is.EqualTo(Verdict.Matches));
        });
    }

    // Three exaflares, from north, north-east and east, each second explosion 1.1 s after its first and the rest 1.0 s
    // apart; the east lane logs its second explosion 3.1 s after its first instead, as when another lane's explosion is
    // listed at its spot. The steps are judged by their median, which the stray does not move.
    [Test]
    public void AStrayFirstStepDoesNotTipTheVerdict()
    {
        var lines = new List<string> { Cast(48.6, AlphaOmega, ActionId.UnlimitedWaveCannon, 9.7f) };
        foreach (var (lane, bearing, start, second) in new[] { (Helper1, 0f, 60.6, 1.1), (Helper2, 45f, 61.6, 1.1), (0x40000023u, 90f, 62.6, 3.1) })
        {
            var from = At(bearing, P6Geometry.ExaflareStartRadius);
            var way = Vector2.Normalize(new Vector2(100f, 100f) - from);
            lines.Add(Cast(start - 8, lane, ActionId.WaveCannon_7BAD, 8f));
            lines.Add(CastAt(start - 8, lane, ActionId.WaveCannon_7BAD, from, 0f));
            lines.Add(Hit(start, lane, ActionId.WaveCannon_7BAD, ActorIds.None, sourceAt: from, aoe: true));
            lines.Add(Hit(start + second, lane, ActionId.WaveCannon_7BAE, ActorIds.None, sourceAt: from + way * P6Geometry.ExaflareAdvance, aoe: true));
        }

        var first = Named(Findings(lines), "An exaflare's first step");

        Assert.Multiple(() =>
        {
            Assert.That(first.Measured, Does.StartWith("median 1.10 s").And.Contain("(n=3,"));
            Assert.That(first.Verdict, Is.EqualTo(Verdict.Matches));
        });
    }

    // Two exaflares from opposite points share one line: neither lane can be told apart, so neither is timed.
    [Test]
    public void ExaflaresOnOneLineAreLeftOut()
    {
        var lines = new List<string> { Cast(48.6, AlphaOmega, ActionId.UnlimitedWaveCannon, 9.7f) };
        foreach (var (lane, bearing, start) in new[] { (Helper1, 0f, 60.6), (Helper2, 180f, 61.6) })
        {
            var from = At(bearing, P6Geometry.ExaflareStartRadius);
            lines.Add(Cast(start - 8, lane, ActionId.WaveCannon_7BAD, 8f));
            lines.Add(CastAt(start - 8, lane, ActionId.WaveCannon_7BAD, from, 0f));
            lines.Add(Hit(start, lane, ActionId.WaveCannon_7BAD, ActorIds.None, sourceAt: from, aoe: true));
        }

        var steps = Named(Findings(lines), "An exaflare's first step");

        Assert.Multiple(() =>
        {
            Assert.That(steps.Measured, Is.EqualTo("no samples"));
            Assert.That(steps.Details.Single(), Does.Contain("shares its line with another lane"));
        });
    }

    // The flare's target, the Ninja, is marked at 186.7 - 1.9 into the phase, 20 s into Cosmo Meteor; the flares land 8.1 s
    // later on the Dancer the given distance from it, and on the Sage 25 y from it, who both live unless said.
    [TestCase(10f, true, "Matches")]
    [TestCase(10f, false, "Differs")]
    [TestCase(22f, true, "Differs")]
    public void AFlareKillsWithinItsLethalReachOfItsTarget(float dancerFrom, bool dancerDies, string verdict)
    {
        const double meteor = 164.8;
        var ninja = new Vector2(100f, 82f);
        var lines = new List<string>
        {
            Cast(meteor, AlphaOmega, P6ActionId.CosmoMeteor, 5f), HeadMarker(meteor + 20, Ninja, 0x015A),
            Hit(meteor + 28.1, Helper1, P6ActionId.CosmoMeteorFlare, Ninja, targetAt: ninja, sequence: 1, aoe: true, damage: 60000),
            EffectResult(meteor + 28.5, Ninja, 1, 20000, ninja),
            Hit(meteor + 28.1, Helper1, P6ActionId.CosmoMeteorFlare, Dancer, targetAt: ninja + new Vector2(dancerFrom, 0f), sequence: 2, aoe: true,
                damage: 40000),
            EffectResult(meteor + 28.5, Dancer, 2, dancerDies ? 0 : 30000, ninja + new Vector2(dancerFrom, 0f)),
            Hit(meteor + 28.1, Helper1, P6ActionId.CosmoMeteorFlare, Sage, targetAt: ninja + new Vector2(0f, 25f), sequence: 3, aoe: true, damage: 9000),
            EffectResult(meteor + 28.5, Sage, 3, 50000, ninja + new Vector2(0f, 25f)),
        };

        var findings = Findings(lines);

        Assert.Multiple(() =>
        {
            Assert.That(Named(findings, "A flare kills everyone but its target").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(Named(findings, "A flare lands on its marked player, after the marker").Verdict, Is.EqualTo(Verdict.Matches));
        });
    }

    // The busters land on the Ninja and one other 2.4 s after the dive's 5.3 s bar. As the bar ends the Sage stood closer to
    // Alpha Omega than the Dancer; by the hit it had walked out past it.
    [TestCase(Dancer, "Matches")]
    [TestCase(Sage, "Differs")]
    public void CosmoDivesBustersAreHeldToTheTwoClosestAsTheyLandOrAsItsBarEnds(uint secondBuster, string verdict)
    {
        const double dive = 29.5;
        var centre = new Vector2(100f, 100f);
        var lines = new List<string>
        {
            Cast(dive, AlphaOmega, ActionId.CosmoDive, 5.3f),
            StatusList(dive + 5.3, Ninja, 50000, centre + new Vector2(0f, 3f)), StatusList(dive + 5.3, Dancer, 50000, centre + new Vector2(0f, 6f)),
            StatusList(dive + 5.3, Sage, 50000, centre + new Vector2(4f, 0f)), StatusList(dive + 5.3, Warrior, 50000, centre + new Vector2(0f, -15f)),
            StatusList(dive + 7.6, Sage, 50000, centre + new Vector2(12f, 0f)),
            Hit(dive + 7.7, Helper1, ActionId.CosmoDive_7BA7, Ninja, aoe: true),
            Hit(dive + 7.7, Helper2, ActionId.CosmoDive_7BA7, secondBuster, aoe: true),
        };

        Assert.That(Named(Findings(lines), "Cosmo Dive's busters take the two closest").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // Run: ****mi* cast at 231.2: its own hit as the bar ends kills nobody, and the party dies together the given time
    // after the cast.
    [TestCase(30.1, "Matches")]
    [TestCase(25.0, "Differs")]
    public void RunMisDamageIsThePartyDyingTogetherAfterItsBar(double wipesAfter, string verdict)
    {
        const double runMi = 231.2;
        var lines = new List<string> { Cast(runMi, AlphaOmega, P6ActionId.RunMi, 16f) };
        foreach (var (player, n) in new[] { Ninja, Dancer, Sage, Warrior }.Select((p, i) => (p, i)))
        {
            lines.Add(Hit(runMi + 15.96, AlphaOmega, P6ActionId.RunMi, player, aoe: true, index: n, count: 4));
            lines.Add(Death(runMi + wipesAfter + 0.05 * n, player, AlphaOmega));
        }

        var findings = Findings(lines);

        Assert.Multiple(() =>
        {
            Assert.That(Named(findings, "Run: ****mi*'s own hit").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(Named(findings, "Run: ****mi*'s damage").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
        });
    }

    [TestCase(13f, "Matches")]
    [TestCase(12f, "Differs")]
    public void CosmoMeteorsAddsAreHeldToTheirDistancesAndCompassPoints(float cometsOut, string verdict)
    {
        const double meteor = 164.8;
        var joins = meteor + P6Duration.CosmoMeteorAddsShow;
        var lines = new List<string> { Cast(meteor, AlphaOmega, P6ActionId.CosmoMeteor, 5f) };
        var actor = 0x40000100u;
        lines.AddRange(P6Geometry.CosmoMeteorBearings.Select(b => Enemy(joins, actor++, P6BNpcBaseId.CosmoMeteor, At(b, P6Geometry.CosmoMeteorDistance), 0f)));
        lines.AddRange(P6Geometry.CosmoCometBearings.Select(b => Enemy(joins, actor++, P6BNpcBaseId.CosmoComet, At(b, cometsOut), 0f)));

        var findings = Findings(lines);

        Assert.Multiple(() =>
        {
            Assert.That(Named(findings, "Cosmo Meteor's adds").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(Named(findings, "The adds join").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(Named(findings, "The adds turn targetable").Verdict, Is.EqualTo(Verdict.Matches));
        });
    }

    private static Vector2 At(float bearing, float distance)
        => new(100f + distance * MathF.Sin(bearing * MathF.PI / 180f), 100f - distance * MathF.Cos(bearing * MathF.PI / 180f));

    private static LogFinding Named(IEnumerable<LogFinding> findings, string start)
        => findings.Single(f => f.Name.StartsWith(start, StringComparison.Ordinal));

    private static List<LogFinding> Findings(IEnumerable<string> lines)
    {
        var pull = new ActPull
        {
            File = "Network_test.log", Number = 1, Start = Origin,
            Jobs = new() { [Ninja] = (uint)JobId.Ninja, [Dancer] = (uint)JobId.Dancer, [Sage] = (uint)JobId.Sage, [Warrior] = (uint)JobId.Warrior },
        };
        pull.Lines.AddRange(new[] { Cast(0, AlphaOmega, ActionId.CosmoMemory, 5.7f) }.Concat(lines).Select(l => ActLine.Parse(l)!));
        var measures = new TopP6GauntletPullLogs();
        measures.Observe(new TopPull(pull));
        return measures.Findings().ToList();
    }
}
