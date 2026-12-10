using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;

namespace AnoMech.Tests;

// Each part's end against the next part's start, with the strat's bots alone: a run from Temporal Stasis, read 0.55 s
// into Inception, holds what a start at Inception puts in place by then, a run from Inception what a start at Wormhole
// does, and a run from Wormhole, read 9.0 s into Judgment, what a start at Judgment does.
public class TeaP3AlexanderPrimeHandoverTests
{
    private const int Lpdu = 0;
    private const float TheRead = 0.55f;
    private const float JudgmentsRead = 9.0f;
    private const float HeStandsWithin = 0.1f;
    private const float HisFacingWithin = 0.18f;
    private const float EverySeatWithin = 0.6f;

    [Test]
    public void ARunFromTheStasisHandsInceptionWhatAStartAtInceptionPutsInPlace([Range(0, 9)] int k)
    {
        var seed = 9_100 + k;
        var handed = Read((Stasis, Inception), seed, TeaP3AlexanderPrimeParts.FightClock(Inception) - TeaP3AlexanderPrimeParts.FightClock(Stasis) + TheRead);
        var putInPlace = Read((Inception, Inception), seed, TheRead);

        Assert.That(Differences(handed, putInPlace, "Inception", MainTank), Is.Empty, $"seed {seed}");
    }

    // A run from Inception, read 0.55 s into Wormhole, holds what a start at Wormhole puts in place by then: him on his
    // spot and facing, on the off tank, the robots unseen, everyone on the second uptime layout and the same statuses.
    [Test]
    public void ARunFromInceptionHandsWormholeWhatAStartAtWormholePutsInPlace([Range(0, 9)] int k)
    {
        var seed = 9_200 + k;
        var handed = Read((Inception, Wormhole), seed, new TeaP3AlexanderPrimeParts(Inception, Wormhole).Start(Wormhole) + TheRead, WormholeRolls);
        var putInPlace = Read((Wormhole, Wormhole), seed, TheRead, WormholeRolls);

        Assert.That(Differences(handed, putInPlace, "Wormhole", OffTank), Is.Empty, $"seed {seed}");
    }

    // A run from Wormhole, read 9.0 s into Judgment, holds what a start at Judgment puts in place by then: him on his spot,
    // on the main tank after its Provoke and facing it, the robots unseen, everyone on the uptime layout, nothing on anyone
    // and the gauge full. Read then, since the Enumerations' vulnerabilities have run out, and the first Mega Holy's bar and
    // hold have let him turn to the main tank: an auto-attack's lock as the Provoke takes hold leaves him facing the off
    // tank until then, and when his auto-attacks go is the run's own.
    [Test]
    public void ARunFromWormholeHandsJudgmentWhatAStartAtJudgmentPutsInPlace([Range(0, 9)] int k)
    {
        var seed = 9_300 + k;
        var handed = Read((Wormhole, Judgment), seed, new TeaP3AlexanderPrimeParts(Wormhole, Judgment).Start(Judgment) + JudgmentsRead, NoRolls);
        var putInPlace = Read((Judgment, Judgment), seed, JudgmentsRead, NoRolls);

        Assert.That(Differences(handed, putInPlace, "Judgment", MainTank), Is.Empty, $"seed {seed}");
        Assert.That((handed.LimitBreakBars, putInPlace.LimitBreakBars), Is.EqualTo((3, 3)), "the gauge");
    }

    private static List<string> Differences(Seen handed, Seen putInPlace, string part, PartyRole hisTarget)
    {
        var problems = new List<string>();
        if (handed.Rolls != putInPlace.Rolls) problems.Add($"{part}'s rolls {handed.Rolls}, a start at {part}'s {putInPlace.Rolls}");
        if (Vector2.Distance(handed.Him, putInPlace.Him) > HeStandsWithin) problems.Add($"he stands on {handed.Him}, a start at {part}'s {putInPlace.Him}");
        if (MathF.Abs(MathF.IEEERemainder(handed.HisFacing - putInPlace.HisFacing, 2f * MathF.PI)) > HisFacingWithin)
            problems.Add($"he faces {handed.HisFacing:F2}, a start at {part}'s {putInPlace.HisFacing:F2}");
        if (handed.HisTarget != hisTarget || putInPlace.HisTarget != hisTarget) problems.Add($"his target {handed.HisTarget}, a start at {part}'s {putInPlace.HisTarget}");
        if (!handed.Targetable || !putInPlace.Targetable) problems.Add("he is not targetable and listed in both");
        if (handed.RobotsUp || putInPlace.RobotsUp) problems.Add($"a robot targetable or listed: {handed.RobotsUp}, {putInPlace.RobotsUp}");
        foreach (var seat in PerRole.All)
            if (Vector2.Distance(handed.Seats[seat], putInPlace.Seats[seat]) is var off and > EverySeatWithin)
                problems.Add($"{seat} {off:F2} y from where a start at {part} puts it");
        if (!handed.Statuses.SequenceEqual(putInPlace.Statuses))
            problems.Add($"statuses {string.Join(",", handed.Statuses)}, a start at {part}'s {string.Join(",", putInPlace.Statuses)}");
        if (handed.Tethers + putInPlace.Tethers > 0) problems.Add($"tethers standing: {handed.Tethers}, {putInPlace.Tethers}");
        return problems;
    }

    // A run plays what it played as the part was built. Each row was taken from that build, in a real run of the seed with
    // nothing pinned, read 92.0 s into Inception: the rolls, the run's own stream by its next draw, the jitter stream's next
    // draw and where five seats stand. Each jittered move draws from the jitter stream, and where the five stand shows a
    // change to any move. A change meant to alter a part has to retake the rows.
    [TestCase(Stasis, 1, "MT=2,OT=0,H1=3,H2=1,M1=0,M2=3,R1=1,R2=2 E S R1,MT,H2,M1 OT M2 R2 3", 248668, 985700, "8.308 -1.318; -0.468 -10.350; 0.743 3.977; 3.897 3.050; -3.332 6.949")]
    [TestCase(Stasis, 2, "MT=1,OT=3,H1=2,H2=0,M1=0,M2=1,R1=3,R2=2 W N MT,R2,H2,H1 MT R1 R2 0", 771093, 693744, "8.371 -1.067; -0.182 -10.035; 0.715 3.961; 3.949 3.026; -3.292 6.935")]
    [TestCase(Stasis, 3, "MT=2,OT=0,H1=1,H2=3,M1=1,M2=2,R1=3,R2=0 E S H2,MT,M2,R1 MT R1 R2 6", 293519, 133200, "8.344 -1.125; -0.447 -10.217; 0.611 3.904; 3.908 3.123; -3.488 7.305")]
    [TestCase(Stasis, 7, "MT=2,OT=1,H1=0,H2=3,M1=0,M2=1,R1=2,R2=3 W N OT,H2,M1,H1 MT M1 M2 3", 383220, 50352, "8.408 -1.151; -0.353 -10.157; 0.431 4.096; 3.864 3.381; -3.677 7.110")]
    [TestCase(Stasis, 1234567, "MT=3,OT=1,H1=0,H2=2,M1=3,M2=1,R1=2,R2=0 W S M1,H1,H2,R2 MT M2 R2 2", 779105, 691004, "8.151 -1.349; -0.190 -10.176; 0.598 4.134; 3.694 3.065; -3.512 7.295")]
    [TestCase(Inception, 1, "S R1,MT,H2,M1 OT M2 R2 3", 248668, 724840, "8.192 -1.253; -0.313 -10.025; 0.679 3.905; 3.528 3.033; -3.263 7.263")]
    [TestCase(Inception, 2, "N MT,R2,H2,H1 MT R1 R2 0", 771093, 708601, "8.451 -1.036; -0.033 -10.117; 0.583 3.902; 3.659 3.100; -3.451 7.017")]
    [TestCase(Inception, 3, "S H2,MT,M2,R1 MT R1 R2 6", 293519, 595616, "8.435 -1.159; -0.317 -10.328; 0.653 3.987; 3.936 3.119; -3.631 7.123")]
    [TestCase(Inception, 7, "N OT,H2,M1,H1 MT M1 M2 3", 383220, 131606, "8.367 -1.307; -0.099 -10.206; 0.399 3.886; 3.692 2.931; -3.159 7.166")]
    [TestCase(Inception, 1234567, "S M1,H1,H2,R2 MT M2 R2 2", 779105, 206590, "8.050 -1.420; -0.203 -10.398; 0.383 3.968; 3.936 3.223; -3.245 6.986")]
    public void ARunPlaysASeedAsItDidWhenThePartWasBuilt(TeaP3AlexanderPrimePart first, int seed, string theRolls, int theStreamsNextDraw,
        int theJitterStreamsNextDraw, string fiveSeatsStand)
    {
        var at = new TeaP3AlexanderPrimeParts(first, Inception).Start(Inception) + 92.0f;
        var (rolls, next, jitter, stand) = ("", -1, -1, "");
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), Lpdu, seed, new ScenarioRunOptions
        {
            StopAt = at + 0.1f,
            Overrides = o => ((TeaP3AlexanderPrimeStateOverrides)o).Parts = (first, Inception),
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                rolls = Rolls(Stage.Scenario(p).State!, first == Stasis);
                stand = string.Join("; ", new[] { MainTank, OffTank, RegenHealer, MeleeDpsB, CasterDps }.Select(seat => Stands(p, seat)));
                next = p.World.Rng.Next(1_000_000);
                jitter = p.World.Stream("ai-jitter").Next(1_000_000);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That((rolls, next, jitter, stand), Is.EqualTo((theRolls, theStreamsNextDraw, theJitterStreamsNextDraw, fiveSeatsStand)),
            $"[TestCase({first}, {seed}, \"{rolls}\", {next}, {jitter}, \"{stand}\")]");
    }

    // The same for Wormhole, read 52.0 s into it, in a run from the Stasis, from Inception and from Wormhole.
    [TestCase(Stasis, 1, "NE WNW M2,H2,H1,R1,M1,MT,R2,OT R1,M1 M2;M1 R1 H1", 248668, 521856, "5.200 0.500; 5.200 -1.100; -6.000 0.500; 0.000 -6.000; -0.800 -7.400")]
    [TestCase(Stasis, 2, "NE WSW H1,MT,M2,OT,R2,R1,H2,M1 M1,R2 R2;R1 MT R2", 771093, 353984, "5.200 0.500; 5.200 -1.100; -6.000 0.500; 0.000 -6.000; -5.200 -0.300")]
    [TestCase(Inception, 3, "NE WSW OT,R2,M1,H2,M2,H1,R1,MT R1,M1 OT;MT H1 R1", 293519, 304799, "5.200 0.500; 5.200 -1.100; -6.000 0.500; 0.000 -6.000; -0.800 -7.400")]
    [TestCase(Inception, 7, "NE WNW R2,OT,H1,M2,MT,M1,R1,H2 M2,R1 OT;R1 MT OT", 383220, 640539, "5.150 0.497; 5.200 -1.100; -6.000 0.500; -5.200 -0.300; -0.800 -7.400")]
    [TestCase(Wormhole, 1, "NE WNW M2,H2,H1,R1,M1,MT,R2,OT R1,M1 M2;M1 R1 H1", 248668, 348736, "5.200 0.500; 5.200 -1.100; -6.000 0.500; 0.000 -6.000; -0.800 -7.400")]
    [TestCase(Wormhole, 1234567, "NW WNW H2,M2,H1,R2,OT,MT,M1,R1 M1,M2 MT;OT R1 OT", 779105, 867237, "5.200 0.500; 5.200 -1.100; -6.000 0.500; -5.200 -0.300; -0.799 -7.384")]
    public void ARunPlaysASeedAsItDidWhenWormholeWasBuilt(TeaP3AlexanderPrimePart first, int seed, string theRolls, int theStreamsNextDraw,
        int theJitterStreamsNextDraw, string fiveSeatsStand)
    {
        var at = new TeaP3AlexanderPrimeParts(first, Wormhole).Start(Wormhole) + 52.0f;
        var (rolls, next, jitter, stand) = ("", -1, -1, "");
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), Lpdu, seed, new ScenarioRunOptions
        {
            StopAt = at + 0.1f,
            Overrides = o => ((TeaP3AlexanderPrimeStateOverrides)o).Parts = (first, Wormhole),
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                rolls = WormholeRolls(Stage.Scenario(p).State!);
                stand = string.Join("; ", new[] { MainTank, OffTank, RegenHealer, MeleeDpsB, CasterDps }.Select(seat => Stands(p, seat)));
                next = p.World.Rng.Next(1_000_000);
                jitter = p.World.Stream("ai-jitter").Next(1_000_000);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That((rolls, next, jitter, stand), Is.EqualTo((theRolls, theStreamsNextDraw, theJitterStreamsNextDraw, fiveSeatsStand)),
            $"[TestCase({first}, {seed}, \"{rolls}\", {next}, {jitter}, \"{stand}\")]");
    }

    // The same for Judgment, read 118.0 s into it, under him before the last blow, in a run from the Stasis, from Wormhole
    // and from Judgment. Judgment rolls nothing.
    [TestCase(Stasis, 1, 248668, 478232, "-0.019 -3.637; 0.598 -3.648; 0.829 -3.239; -0.840 -2.408; -0.933 -3.639")]
    [TestCase(Stasis, 1234567, 779105, 533060, "-0.225 -3.726; 0.686 -3.695; 0.764 -3.265; -0.520 -2.429; -0.653 -3.800")]
    [TestCase(Wormhole, 2, 771093, 795880, "0.213 -3.863; 0.575 -3.344; 0.675 -2.964; -0.637 -2.199; -0.667 -3.576")]
    [TestCase(Wormhole, 7, 383220, 260058, "-0.094 -3.698; 0.614 -3.726; 1.148 -2.879; -0.506 -2.433; -0.885 -3.471")]
    [TestCase(Judgment, 1, 248668, 15908, "-0.204 -3.935; 0.824 -3.742; 0.936 -2.919; -0.605 -2.614; -0.510 -3.583")]
    [TestCase(Judgment, 3, 293519, 447520, "0.073 -3.721; 0.660 -3.543; 0.973 -3.183; -0.480 -2.327; -0.736 -3.912")]
    public void ARunPlaysASeedAsItDidWhenJudgmentWasBuilt(TeaP3AlexanderPrimePart first, int seed, int theStreamsNextDraw, int theJitterStreamsNextDraw,
        string fiveSeatsStand)
    {
        var at = new TeaP3AlexanderPrimeParts(first, Judgment).Start(Judgment) + 118.0f;
        var (next, jitter, stand) = (-1, -1, "");
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), Lpdu, seed, new ScenarioRunOptions
        {
            StopAt = at + 0.1f,
            Overrides = o => ((TeaP3AlexanderPrimeStateOverrides)o).Parts = (first, Judgment),
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                stand = string.Join("; ", new[] { MainTank, OffTank, RegenHealer, MeleeDpsB, CasterDps }.Select(seat => Stands(p, seat)));
                next = p.World.Rng.Next(1_000_000);
                jitter = p.World.Stream("ai-jitter").Next(1_000_000);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That((next, jitter, stand), Is.EqualTo((theStreamsNextDraw, theJitterStreamsNextDraw, fiveSeatsStand)),
            $"[TestCase({first}, {seed}, {next}, {jitter}, \"{stand}\")]");
    }

    private sealed record Seen(string Rolls, Vector2 Him, float HisFacing, PartyRole? HisTarget, bool Targetable, bool RobotsUp,
        IReadOnlyDictionary<PartyRole, Vector2> Seats, IReadOnlyList<string> Statuses, int Tethers, int LimitBreakBars);

    private static Seen Read((TeaP3AlexanderPrimePart First, TeaP3AlexanderPrimePart Last) parts, int seed, float at,
        Func<TeaP3AlexanderPrimeState, string>? rollsOf = null)
    {
        rollsOf ??= state => Rolls(state, false);
        Seen? seen = null;
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), Lpdu, seed, new ScenarioRunOptions
        {
            PlayerRole = (PartyRole)(seed % 8),
            StopAt = at + 0.1f,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((TeaP3AlexanderPrimeStateOverrides)o).Parts = parts,
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                var fight = Stage.Fight(p);
                var him = fight.Alexander.Enemy!;
                seen = new Seen(
                    rollsOf(Stage.Scenario(p).State!),
                    Stage.Flat(him.Position),
                    him.Rotation,
                    PerRole.All.Cast<PartyRole?>().FirstOrDefault(seat => ReferenceEquals(fight.Alexander.Target, p.Member(seat!.Value))),
                    him is { Targetable: true, InEnemyList: true },
                    new[] { fight.BruteJustice.Enemy, fight.CruiseChaser.Enemy }.Any(robot => robot is { IsActive: true } && (robot.Targetable || robot.InEnemyList)),
                    PerRole.All.ToDictionary(seat => seat, seat => Stage.Flat(p.Member(seat)!.Position)),
                    PerRole.All.SelectMany(seat => p.Member(seat)!.ActiveStatuses.Select(status => $"{seat}:{status.StatusId}")).Order().ToList(),
                    p.World.Children.OfType<SimTether>().Count(tether => tether.IsActive),
                    p.World.Party.LimitBreak.FilledBars);
            },
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(seen, Is.Not.Null, $"read at {at}");
        return seen!;
    }

    private static string Rolls(TeaP3AlexanderPrimeState s, bool withTheStasis)
    {
        var inception = string.Join(" ",
            s.HeStandsNorthForInception ? "N" : "S",
            string.Join(",", s.OrbHolders.Select(Short)),
            Short(s.RestrainingOrderTank), Short(s.RestrainingOrderDps), Short(s.SharedSentence), s.SacramentSpot);
        if (!withTheStasis) return inception;
        var stasis = string.Join(",", PerRole.All.Select(seat => $"{Short(seat)}={(int)s.StasisDebuffs[seat]}"));
        return string.Join(" ", stasis, s.BruteJusticeWest ? "W" : "E", inception);
    }

    private static string NoRolls(TeaP3AlexanderPrimeState s) => "";

    private static string WormholeRolls(TeaP3AlexanderPrimeState s)
        => string.Join(" ", s.BruteJusticeNorthWest ? "NW" : "NE", s.WormholesMirrored ? "WSW" : "WNW", string.Join(",", s.LimitCutNumbers.Select(Short)),
            string.Join(",", s.Enumerations.Select(Short)), string.Join(";", s.ChakramAims.Select(aim => Short(aim[0]))), Short(s.IncineratingHeatOrder[0]),
            Short(s.DeadNumbersHitsGoTo[0]));

    private static string Short(PartyRole seat) => seat switch
    {
        MainTank => "MT", OffTank => "OT", RegenHealer => "H1", ShieldHealer => "H2", MeleeDpsA => "M1", MeleeDpsB => "M2", PhysRangedDps => "R1", _ => "R2",
    };

    private static string Stands(ScenarioProbe p, PartyRole seat)
    {
        var at = p.Member(seat)!.Position;
        return string.Create(CultureInfo.InvariantCulture, $"{at.X:F3} {at.Z:F3}");
    }
}
