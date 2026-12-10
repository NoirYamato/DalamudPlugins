using System.Numerics;
using AnoMech.Core.UserActions;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.ActLogLines;

namespace AnoMech.Tests;

// The arena's centre is (100, 100), north toward lower y.
public class TopP5PullLogsTests
{
    private const uint Omega = 0x40000010, Beetle = 0x40000011, Tower = 0x40000030;

    // Delta's cast at 2.0 and Peripheral Synthesis at 17.3 in the scenario: 15.3 s apart.
    [TestCase(15.3, "Matches")]
    [TestCase(16.0, "Differs")]
    public void DeltasStepsAreTimedFromItsCast(double after, string verdict)
    {
        var findings = Findings([Cast(10, Omega, ActionId.RunMiDeltaVersion, 6.7f), Hit(10 + after, Beetle, ActionId.PeripheralSynthesis, Beetle)]);

        Assert.That(Named(findings, "Delta: Peripheral Synthesis").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    [TestCase(3u, "Matches")]
    [TestCase(2u, "Differs")]
    public void TheDeltaEyesSlotIsOneOfTheFourCardinals(uint slot, string verdict)
    {
        var findings = Findings([Cast(10, Omega, ActionId.RunMiDeltaVersion, 6.7f), MapEffect(18, 0x00020001, slot)]);

        Assert.That(Named(findings, "Delta: the eye's map effect slot").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // A far set turned 45 degrees: the apex pair north-east, the others round from it, all the given distance out.
    [TestCase(17f, 0f, "Matches")]
    [TestCase(16f, 0f, "Differs")]
    [TestCase(17f, 10f, "Differs")]
    public void SigmasFarTowersAreHeldToTheirRingAndBearings(float out_, float turnedFurther, string verdict)
    {
        static Vector2 At(float bearing, float distance)
            => new(100f + distance * MathF.Sin(bearing * MathF.PI / 180f), 100f - distance * MathF.Cos(bearing * MathF.PI / 180f));
        var apex = 45f + turnedFurther;
        var lines = new List<string> { Cast(10, Omega, ActionId.RunMiSigmaVersion, 6.7f) };
        var tower = Tower;
        foreach (var (bearing, pair) in new[] { (0f, true), (135f, true), (225f, true), (90f, false), (270f, false) })
            lines.Add(AbilityAt(50, tower++, pair ? ActionId.StorageViolationPair : ActionId.StorageViolationSolo, At(apex + bearing, out_), 0f));

        Assert.That(Named(Findings(lines), "Sigma: the far towers").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    private static LogFinding Named(IEnumerable<LogFinding> findings, string start)
        => findings.Single(f => f.Name.StartsWith(start, StringComparison.Ordinal));

    private static List<LogFinding> Findings(IEnumerable<string> lines)
    {
        var pull = new ActPull { File = "Network_test.log", Number = 1, Start = Origin, Jobs = new() { [0x10000001] = (uint)JobId.Ninja } };
        pull.Lines.AddRange(lines.Select(l => ActLine.Parse(l)!));
        var measures = new TopP5PullLogs();
        measures.Observe(new TopPull(pull));
        return measures.Findings().ToList();
    }
}
