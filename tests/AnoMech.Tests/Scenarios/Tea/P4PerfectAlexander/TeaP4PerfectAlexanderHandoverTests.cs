using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.TeaP4PerfectAlexanderFinalWordLpduAiTests;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The Final Word part hands the next part, Alpha, a fight as its end leaves it, read at 57.55, just before the part's
// timeline ends: Perfect Alexander targetable on the main tank's seat, nobody carrying a Final Word or an Ordained status,
// and every seat on the uptime layout.
public class TeaP4PerfectAlexanderHandoverTests
{
    private const float TheRead = 57.55f;
    private const float OnTheUptimeLayoutWithin = 0.6f;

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
        Assert.That(read, "read at 57.55");
        Assert.That(problems, Is.Empty, context);
    }

    // A run plays what it played as the part was built. Each row was taken from that build, in a real run of the seed with
    // nothing pinned, read at 57.55: the fork's rolls, the run's own stream by its next draw, the jitter stream's next draw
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
