using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.TeaP4PerfectAlexanderFinalWordLpduAiTests;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The Final Word part hands the next part, Alpha, a fight as its end leaves it, read at 58.79, just before the part's
// timeline ends: Perfect Alexander targetable on the main tank's seat, nobody carrying a Final Word or an Ordained status,
// and every seat on the uptime layout. Alpha hands the fight on to beta, as the tests under "Alpha" say.
public class TeaP4PerfectAlexanderHandoverTests
{
    private const float TheRead = 58.79f;
    private const float OnTheUptimeLayoutWithin = 0.6f;
    private const float TheAlphaStartsRead = 0.05f;
    private const float TheAlphaEndsRead = 74.91f;
    // Ordained Punishment's 10 s from its landing at 66.83.
    private const float TheMainTanksVulnerabilityLeft = 1.92f;
    private const float Exactly = 0.05f;

    private static readonly ushort[] ThePlaintsStatuses =
    [
        TeaPlaintIds.AggravatedAssault, TeaPlaintIds.SharedSentence, TeaPlaintIds.HouseArrest, TeaPlaintIds.RestrainingOrder,
    ];

    private static readonly ushort[] TheFinalWordsStatuses =
    [
        P4StatusId.ContactProhibition, P4StatusId.ContactRegulation, P4StatusId.EscapeProhibition, P4StatusId.EscapeDetection,
        P4StatusId.ContactProhibitionOrdained, P4StatusId.ContactRegulationOrdained, P4StatusId.EscapeProhibitionOrdained,
        P4StatusId.EscapeDetectionOrdained,
    ];

    private static readonly (PartyRole First, PartyRole Second)[] MarkedPairs =
        PerRole.All.SelectMany(first => PerRole.All.Where(second => second > first).Select(second => (first, second))).ToArray();

    // Roll k: each first order with each first Optical Sight by turns, dealing k and a marked pair 5k apart.
    [Test]
    public void TheFinalWordPartEndsWithHimOnTheMainTankAndEveryoneOnTheUptimeLayout([Range(0, 7)] int k)
    {
        var stage = new Stage
        {
            Dealing = Stage.Rotation(k),
            FirstOrder = k % 2 == 0 ? TeaP4Order.Motion : TeaP4Order.Stillness,
            FirstOpticalSight = k / 2 % 2 == 0 ? TeaP4OpticalSightKind.Spread : TeaP4OpticalSightKind.Stack,
            StackMarked = MarkedPairs[5 * k % MarkedPairs.Length],
        };
        var seed = Random.Shared.Next();
        var problems = new List<string>();
        var read = false;
        var run = Play(stage, MainTank, seed, p =>
        {
            if (!p.Crossed(TheRead)) return;
            read = true;
            var alexander = Stage.Fight(p).Alexander;
            if (alexander.Enemy is not { Targetable: true }) problems.Add("he is not targetable");
            if (!ReferenceEquals(alexander.Target, p.Member(MainTank))) problems.Add("his target is not the main tank's seat");
            foreach (var seat in PerRole.All)
            {
                var member = p.Member(seat)!;
                foreach (var status in TheFinalWordsStatuses.Where(member.HasStatus)) problems.Add($"{seat} carries {status}");
                var off = Vector2.Distance(At(p, seat), Stage.UptimeLayout[seat]);
                if (off > OnTheUptimeLayoutWithin) problems.Add($"{seat} {F(off)} y off its uptime spot");
            }
        });

        var context = $"dealing {k}, {stage.FirstOrder} first, {stage.FirstOpticalSight} first, {stage.StackMarked} marked, seed {seed}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.That(read, "read at 58.79");
        Assert.That(problems, Is.Empty, context);
    }

    // A run plays what it played as the part was built. Each row was taken from that build, in a real run of the seed with
    // nothing pinned, read at 58.79: the fork's rolls, the run's own stream by its next draw, the jitter stream's next draw
    // and where five seats stand. Each jittered move draws from the jitter stream, and where the five stand shows a change
    // to any move. A change meant to alter the part has to retake the rows.
    [TestCase(1, "H2=LB,R2=L,R1=L,OT=L,MT=DB,H1=D,M2=D,M1=D Motion Stack H2,H1", 248668, 919706, "-0.121 -10.295; 7.964 -1.024; 0.537 3.774; 3.937 3.263; -3.240 7.301")]
    [TestCase(2, "OT=LB,M1=L,H2=L,M2=L,R2=DB,H1=D,MT=D,R1=D Stillness Spread H2,M2", 771093, 481910, "-0.077 -10.086; 8.185 -1.434; 0.650 4.072; 3.821 3.178; -3.233 7.283")]
    [TestCase(3, "H2=LB,M1=L,R1=L,OT=L,R2=DB,M2=D,MT=D,H1=D Stillness Spread OT,R2", 293519, 163014, "-0.190 -10.162; 8.165 -1.064; 0.612 4.135; 3.915 3.282; -3.517 7.072")]
    [TestCase(7, "MT=LB,R1=L,H1=L,H2=L,M2=DB,M1=D,R2=D,OT=D Motion Stack H2,R2", 383220, 357867, "-0.347 -10.254; 8.335 -1.101; 0.430 4.116; 4.041 3.166; -3.452 6.873")]
    [TestCase(1234567, "R1=LB,M2=L,OT=L,H2=L,R2=DB,MT=D,H1=D,M1=D Stillness Stack R2,H2", 779105, 451638, "-0.230 -10.076; 8.299 -1.432; 0.829 3.930; 3.590 3.167; -3.415 6.960")]
    public void ARunPlaysASeedAsItDidWhenThePartWasBuilt(int seed, string theRolls, int theStreamsNextDraw, int theJitterStreamsNextDraw, string fiveSeatsStand)
    {
        var (rolls, next, jitter, stand) = ("", -1, -1, "");
        var run = ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            StopAt = TheRead + 0.1f,
            Probe = p =>
            {
                if (!p.Crossed(TheRead)) return;
                rolls = Rolls(Stage.Scenario(p).State!, Stage.Fight(p));
                stand = string.Join("; ", new[] { MainTank, OffTank, RegenHealer, MeleeDpsB, CasterDps }.Select(seat => Stands(p, seat)));
                next = p.World.Rng.Next(1_000_000);
                jitter = p.World.Stream("ai-jitter").Next(1_000_000);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That((rolls, next, jitter, stand), Is.EqualTo((theRolls, theStreamsNextDraw, theJitterStreamsNextDraw, fiveSeatsStand)),
            $"[TestCase({seed}, \"{rolls}\", {next}, {jitter}, \"{stand}\")]");
    }

    // -- Alpha --

    // A run from the start hands Alpha, at 58.79, what a start at Alpha puts in place by 0.05: him in the middle, targetable
    // and listed, every seat on the uptime layout and Enigma Codex alone on everyone; and him on the main tank's seat, which
    // a start at Alpha gives him at 0.5 (read at 0.55). Run k plays the Final Word part's rolls as the test above does.
    [Test]
    public void ARunFromTheStartHandsAlphaWhatAStartAtAlphaPutsInPlace([Range(0, 9)] int k)
    {
        var seed = 7919 * k + 11;
        Stage Pinned(TeaP4PerfectAlexanderPart first) => new()
        {
            First = first,
            Last = TeaP4PerfectAlexanderPart.Alpha,
            Dealing = TeaP4PerfectAlexanderStage.Rotation(k % 8),
            FirstOrder = k % 2 == 0 ? TeaP4Order.Motion : TeaP4Order.Stillness,
            FirstOpticalSight = k / 2 % 2 == 0 ? TeaP4OpticalSightKind.Spread : TeaP4OpticalSightKind.Stack,
            StackMarked = MarkedPairs[5 * k % MarkedPairs.Length],
        };
        var handed = Handed(Pinned(TeaP4PerfectAlexanderPart.FinalWord), seed, TheRead, TheRead);
        var putInPlace = Handed(Pinned(TeaP4PerfectAlexanderPart.Alpha), seed, TheAlphaStartsRead, P4Duration.TakeTargetsAt + 0.05f);

        var context = $"run {k}, seed {seed}";
        Assert.Multiple(() =>
        {
            foreach (var (what, at) in new[] { ("a run from the start", handed), ("a start at Alpha", putInPlace) })
            {
                Assert.That(at.Passed, $"{what}: {at.Run}; {context}");
                Assert.That(at.Problems, Is.Empty, $"{what}; {context}");
            }
            Assert.That(handed.Statuses, Is.EqualTo(putInPlace.Statuses), $"the statuses each seat carries; {context}");
        });
    }

    private sealed record HandedOver(bool Passed, string Run, List<string> Problems, Dictionary<PartyRole, string> Statuses);

    private static HandedOver Handed(Stage stage, int seed, float read, float targetRead)
    {
        var problems = new List<string>();
        var statuses = new Dictionary<PartyRole, string>();
        var wasRead = false;
        var run = Play(stage, MainTank, seed, p =>
        {
            var alexander = Stage.Fight(p).Alexander;
            if (p.Crossed(targetRead) && !ReferenceEquals(alexander.Target, p.Member(MainTank))) problems.Add("his target is not the main tank's seat");
            if (!p.Crossed(read)) return;
            wasRead = true;
            HeStandsInTheMiddleOn(p, alexander, null, problems);
            foreach (var seat in PerRole.All)
            {
                var member = p.Member(seat)!;
                statuses[seat] = string.Join(",", member.ActiveStatusSnapshot.Select(status => status.StatusId).Order());
                if (!member.HasStatus(TeaConstants.StatusId.EnigmaCodex)) problems.Add($"{seat} without Enigma Codex");
                foreach (var status in member.ActiveStatusSnapshot.Where(status => status.StatusId != TeaConstants.StatusId.EnigmaCodex))
                    problems.Add($"{seat} carries {status.StatusId}");
                OnItsUptimeSpot(p, seat, problems);
            }
        }, stopAt: MathF.Max(read, targetRead) + 0.1f);
        if (!wasRead) problems.Add($"never read at {F(read)}");
        return new HandedOver(run.Passed, run.ToString(), problems, statuses);
    }

    // Alpha hands beta, at 74.91, just before its timeline ends: him in the middle, targetable and listed on the off
    // tank's seat, the main tank's Physical Vulnerability Up from Ordained Punishment with 1.92 s left, the four clones
    // hidden and standing on alpha's bearings, the arena's slots set back and his model state 0, no projection, tether or
    // Plaint, 18581 already cast, and every seat on the uptime layout. Run k, bots alone: each order pair by turns, each with
    // both safe clones, and the dealing k.
    [Test]
    public void AlphaEndsAsBetasStartWillPutItInPlace([Range(0, 11)] int k)
    {
        var stage = new Stage
        {
            First = TeaP4PerfectAlexanderPart.Alpha,
            Last = TeaP4PerfectAlexanderPart.Alpha,
            AlphaDealing = TeaP4PerfectAlexanderStage.AlphaRotation(k % 8),
            AlphaFirst = k % 4 / 2 == 0 ? TeaP4Order.Motion : TeaP4Order.Stillness,
            AlphaSecond = k % 2 == 0 ? TeaP4Order.Motion : TeaP4Order.Stillness,
            SafeClone = k / 4 % 2 == 0 ? TeaP4SafeClone.NorthNorthWest : TeaP4SafeClone.NorthNorthEast,
        };
        var seed = 104729 * k + 3;
        var problems = new List<string>();
        var read = false;
        var run = Play(stage, MainTank, seed, p =>
        {
            if (!p.Crossed(TheAlphaEndsRead)) return;
            read = true;
            var fight = Stage.Fight(p);
            HeStandsInTheMiddleOn(p, fight.Alexander, OffTank, problems);
            var vulnerability = p.Member(MainTank)!.ActiveStatusSnapshot.Where(status => status.StatusId == TeaPlaintIds.PhysicalVulnerabilityUp)
                .Select(status => (float?)status.RemainingTime).FirstOrDefault();
            if (vulnerability is not { } left || MathF.Abs(left - TheMainTanksVulnerabilityLeft) > 0.1f)
                problems.Add($"the main tank's Physical Vulnerability Up with {(vulnerability is { } l ? F(l) + " s" : "nothing")} left");
            foreach (var bearing in P4Geometry.AlphaCloneBearings)
            {
                if (fight.Clones.On(bearing) is not { IsActive: true } clone)
                {
                    problems.Add($"no clone on {bearing}");
                    continue;
                }
                if (clone.Proxy?.IsDrawObjectVisible ?? false) problems.Add($"the clone on {bearing} drawn");
                var onCompass = TeaConstants.Geometry.OnCompass(bearing, P4Geometry.CloneRadius);
                var off = Vector2.Distance(Stage.Flat(clone.Position), new Vector2(onCompass.X, onCompass.Z));
                if (off > Exactly) problems.Add($"the clone on {bearing} {F(off)} y off its spot");
            }
            foreach (var seat in PerRole.All)
            {
                if (fight.Projections.ProjectionOf(seat) is not null) problems.Add($"{seat}'s projection still there");
                var member = p.Member(seat)!;
                foreach (var plaint in ThePlaintsStatuses.Where(member.HasStatus)) problems.Add($"{seat} carries {plaint}");
                if (!member.HasStatus(TeaConstants.StatusId.EnigmaCodex)) problems.Add($"{seat} without Enigma Codex");
                OnItsUptimeSpot(p, seat, problems);
            }
            if (p.World.Children.OfType<SimTether>().Count(tether => tether.IsActive) is var tethers and > 0) problems.Add($"{tethers} tethers standing");
            if (fight.Plaints.Recorded.Count > 0) problems.Add($"{fight.Plaints.Recorded.Count} Plaints recorded");
            var rows = p.Fake.Timeline.Rows;
            var him = fight.Alexander.Enemy!.EntityId.ToString("X8");
            var slots = P4MapEffect.AfterACalibration.Select(effect => effect.Slot).ToHashSet();
            var lastOnEachSlot = rows.Where(row => row["kind"] == "map_effect" && slots.Contains(byte.Parse(row["id"], CultureInfo.InvariantCulture)))
                .GroupBy(row => byte.Parse(row["id"], CultureInfo.InvariantCulture))
                .ToDictionary(slot => slot.Key, slot => Convert.ToUInt32(slot.Last()["detail"].Split("flags=")[1], 16));
            foreach (var effect in P4MapEffect.AfterACalibration)
                if (lastOnEachSlot.GetValueOrDefault(effect.Slot) != effect.State) problems.Add($"slot {effect.Slot} not set back");
            var modelState = rows.LastOrDefault(row => row["kind"] is "ac" or "ac_self" && row["actor"] == him && row["id"] == "0x3F");
            if (modelState is null || (modelState["p"].Length > 0 && Convert.ToUInt32(modelState["p"].Split(',')[0], 16) != P4ModelState.Standing))
                problems.Add($"his model state {modelState?["p"] ?? "never set"}");
            if (!rows.Any(row => row["kind"] is "cast" or "ability" && row["actor"] == him && row["id"] == $"{P4ActionId.AheadOfAFateProjection}"))
                problems.Add($"{P4ActionId.AheadOfAFateProjection} not cast");
        }, stopAt: TheAlphaEndsRead + 0.1f);

        var context = $"dealing {k % 8}, {stage.AlphaFirst} then {stage.AlphaSecond}, safe clone {stage.SafeClone}, seed {seed}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.That(read, "read at 74.91");
        Assert.That(problems, Is.Empty, context);
    }

    // As the test above, for runs from Alpha with nothing pinned, read at 74.91: the fork's four rolls, the run's own
    // stream by its next draw, the jitter stream's next draw and where five seats stand.
    [TestCase(1, "M1,OT,H2,R2,M2,H1,MT,R1 Motion Stillness 337.5", 248668, 672011, "0.037 -10.276; 8.438 -1.062; 0.612 3.890; 3.641 3.294; -3.169 7.198")]
    [TestCase(2, "R2,M1,MT,M2,OT,H2,H1,R1 Stillness Stillness 22.5", 771093, 63061, "-0.157 -10.020; 8.280 -1.063; 0.576 4.156; 3.684 3.207; -3.337 6.906")]
    [TestCase(3, "M2,H2,OT,MT,R2,H1,R1,M1 Stillness Motion 337.5", 293519, 189722, "-0.127 -10.121; 8.342 -0.959; 0.673 3.717; 3.956 3.137; -3.499 6.824")]
    [TestCase(7, "H1,OT,H2,R1,M1,M2,R2,MT Motion Stillness 22.5", 383220, 804151, "-0.064 -10.444; 8.117 -1.379; 0.641 3.980; 3.806 3.094; -3.551 7.318")]
    [TestCase(1234567, "OT,R2,M1,H2,M2,H1,MT,R1 Motion Motion 22.5", 779105, 20533, "-0.179 -10.106; 8.299 -1.432; 0.523 3.813; 3.751 2.860; -3.600 7.150")]
    public void ARunFromAlphaPlaysASeedAsItDidWhenThePartWasBuilt(int seed, string theRolls, int theStreamsNextDraw, int theJitterStreamsNextDraw, string fiveSeatsStand)
    {
        var (rolls, next, jitter, stand) = ("", -1, -1, "");
        var run = ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            StopAt = TheAlphaEndsRead + 0.1f,
            Overrides = o => ((TeaP4PerfectAlexanderStateOverrides)o).Parts = (TeaP4PerfectAlexanderPart.Alpha, TeaP4PerfectAlexanderPart.Alpha),
            Probe = p =>
            {
                if (!p.Crossed(TheAlphaEndsRead)) return;
                var s = Stage.Scenario(p).State!;
                rolls = $"{string.Join(",", s.AlphaOrder.Select(Short))} {s.AlphaFirst} {s.AlphaSecond} {F(s.SafeClone)}";
                stand = string.Join("; ", new[] { MainTank, OffTank, RegenHealer, MeleeDpsB, CasterDps }.Select(seat => Stands(p, seat)));
                next = p.World.Rng.Next(1_000_000);
                jitter = p.World.Stream("ai-jitter").Next(1_000_000);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That((rolls, next, jitter, stand), Is.EqualTo((theRolls, theStreamsNextDraw, theJitterStreamsNextDraw, fiveSeatsStand)),
            $"[TestCase({seed}, \"{rolls}\", {next}, {jitter}, \"{stand}\")]");
    }

    private static void HeStandsInTheMiddleOn(ScenarioProbe p, TeaBoss alexander, PartyRole? seat, List<string> problems)
    {
        if (alexander.Enemy is not { Targetable: true, InEnemyList: true } enemy)
        {
            problems.Add("he is not targetable and listed");
            return;
        }
        if (seat is { } on && !ReferenceEquals(alexander.Target, p.Member(on))) problems.Add($"his target is not the {seat}'s seat");
        var off = Stage.Flat(enemy.Position).Length();
        if (off > Exactly) problems.Add($"he stands {F(off)} y off the middle");
    }

    private static void OnItsUptimeSpot(ScenarioProbe p, PartyRole seat, List<string> problems)
    {
        var off = Vector2.Distance(At(p, seat), Stage.UptimeLayout[seat]);
        if (off > OnTheUptimeLayoutWithin) problems.Add($"{seat} {F(off)} y off its uptime spot");
    }

    private static string Rolls(TeaP4PerfectAlexanderState s, TeaP4PerfectAlexander fight)
    {
        var dealing = string.Join(",", s.FinalWord.Select(role => $"{Short(role.Seat)}={(role.Colour == TeaP4Colour.Light ? "L" : "D")}{(role.Beacon ? "B" : "")}"));
        var marked = fight.OpticalSight.StackMarked is { } pair ? $"{Short(pair.First)},{Short(pair.Second)}" : "none";
        return string.Join(" ", dealing, s.FirstOrder, s.FirstOpticalSight, marked);
    }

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
