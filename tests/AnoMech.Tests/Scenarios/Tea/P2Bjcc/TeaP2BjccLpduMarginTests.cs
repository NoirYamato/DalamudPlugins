using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The sunny-day soak only proves nobody dies. These runs measure by how much, with each seat in turn the player's,
// driven as a bot: how far the tanks are inside Double Rocket Punch and everyone else outside it as it is decided; how
// much farther from Brute Justice R1 stands than anyone else as Super Jump picks; how far everyone else is from where
// he lands, and from the ray's reach or edge at each of its hits; where both bosses come to rest; how far everyone keeps
// inside the rim.
//
// The floors come from the strat's spots, not from what these runs measure: each is the least the spots give with every
// bot anywhere in its jitter (0.3 y, or 0.15 y on the tanks' stack and R1's bait and step) and less a frame's walk
// (0.15 y), which the debug-driven player's seat can stop short by. A run that falls under one has a bot off its spot
// or late to it.
public class TeaP2BjccLpduMarginTests
{
    private static int Seeds => Math.Max(2, TestContext.Parameters.Get("MarginSeeds", 2));

    private const float PunchReach = 3f;
    private const float LandingReach = 10f;
    private const float RayReach = 25.5f;
    private const float RayHalfAngle = 45f;
    private const float Rim = 20f;

    private const float PunchDecidedAt = 12.7f;
    private const float BossesReadAt = 8.9f;
    private const float PickReadAt = 19.6f;
    private const float LandingReadAt = 20.35f;
    private const float StepReadAt = 22.0f;
    private static readonly float[] RayHitsAt = [23.2f, 24.3f, 25.4f, 26.5f, 27.6f];

    private const string TanksInThePunch = "Double Rocket Punch: its 3 y less the tanks apart (y)";
    private const string OthersOffThePunch = "Double Rocket Punch: the nearest other seat to its target, past its 3 y (y)";
    private const string ThePick = "Super Jump's pick: R1 from Brute Justice less the next farthest (y)";
    private const string OffTheLanding = "Super Jump's landing: the nearest other seat past its 10 y (y)";
    private const string PastTheRay = "Apocalyptic Ray: every seat but R1 past its 25.5 y, at each hit (y)";
    private const string R1OutsideTheRay = "Apocalyptic Ray: R1 outside its edge, at each hit (deg)";
    private const string R1OffItsSideSpot = "R1 off its clockwise side spot at 22.0 (y)";
    private const string BruteJusticeAtRest = "Brute Justice at rest at 8.9: past his stop distance from the main tank (y)";
    private const string CruiseChaserAtRest = "Cruise Chaser at rest at 8.9: past his stop distance from the off tank (y)";
    private const string InsideTheRim = "Every seat inside the rim, every frame (y)";
    private const string HelpersBusy = "Helpers busy at once (count)";

    private static readonly (string Check, float AtLeast)[] Floors =
    [
        // The tanks' spots are 0.63 y apart, 1.08 y with both jitters and a frame.
        (TanksInThePunch, 1.9f),
        // H2, the nearest, is 9.69 y from the main tank's spot, 9.09 y with both jitters and a frame.
        (OthersOffThePunch, 6.0f),
        // On the five's west spots H1 is the next farthest. Where the walk rule rests Brute Justice, 7.90 to 7.95 y east
        // of the main tank, R1 less H1 is 15.2 y at the least with every seat at its jitter's worst and a frame on both;
        // anywhere 60 to 120 degrees round the main tank at his stop distance, 14.1 y.
        (ThePick, 14.0f),
        // M1, the nearest on the five's west spots, is 31.61 y from R1's bait, where he lands and the ray goes out from;
        // 31.01 y with both jitters and a frame.
        (OffTheLanding, 21.0f),
        (PastTheRay, 5.5f),
        // 75 degrees off the ray's line, 30 outside its 45-degree edge; R1's jitter and a frame, 0.3 y at 6.6 y, take 2.6.
        (R1OutsideTheRay, 27.0f),
        // R1's side spot reaches r 18.50 over both jitters, 18.64 on its own.
        (InsideTheRim, 1.3f),
        // A boss walking after its tank stops once within its stop distance and 0.05 y more; a frame's order may leave it
        // that much again.
        (BruteJusticeAtRest, -0.01f),
        (CruiseChaserAtRest, -0.01f),
    ];

    private static readonly (string Check, float AtMost)[] Ceilings =
    [
        // Its 0.15 y jitter and a frame.
        (R1OffItsSideSpot, 0.3f),
        (BruteJusticeAtRest, 0.1f),
        (CruiseChaserAtRest, 0.1f),
        // Photon's hits on both tanks; each ray hit holds one.
        (HelpersBusy, 2f),
    ];

    private sealed class Margins
    {
        public readonly Dictionary<string, (float Value, string Where)> Least = [];
        public readonly Dictionary<string, (float Value, string Where)> Most = [];
        public readonly List<string> Problems = [];

        public void AtLeast(string check, float value, string where)
        {
            if (!Least.TryGetValue(check, out var least) || value < least.Value) Least[check] = (value, where);
        }

        public void AtMost(string check, float value, string where)
        {
            if (!Most.TryGetValue(check, out var most) || value > most.Value) Most[check] = (value, where);
        }

        public void Measured(string check, float value, string where)
        {
            AtLeast(check, value, where);
            AtMost(check, value, where);
        }

        public void Print(string title)
        {
            TestContext.Out.WriteLine(title);
            foreach (var (check, (value, where)) in Least.OrderBy(m => m.Key)) TestContext.Out.WriteLine($"  least  {check}: {F(value)}   [{where}]");
            foreach (var (check, (value, where)) in Most.OrderBy(m => m.Key)) TestContext.Out.WriteLine($"  most   {check}: {F(value)}   [{where}]");
        }

        public void AssertHeld()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Problems.Distinct().Take(15), Is.Empty);
                foreach (var (check, atLeast) in Floors)
                {
                    Assert.That(Least.TryGetValue(check, out var least), $"{check} was measured");
                    Assert.That(least.Value, Is.GreaterThanOrEqualTo(atLeast), $"{check} [{least.Where}]");
                }
                foreach (var (check, atMost) in Ceilings)
                {
                    Assert.That(Most.TryGetValue(check, out var most), $"{check} was measured");
                    Assert.That(most.Value, Is.LessThanOrEqualTo(atMost), $"{check} [{most.Where}]");
                }
            });
        }
    }

    // One run's measuring, called every frame.
    private sealed class Measure(Margins margins, string where)
    {
        private int helpersBusy;

        public void See(ScenarioProbe p)
        {
            var fight = Stage.Fight(p);
            helpersBusy = Math.Max(helpersBusy, Stage.HelpersBusy(p));
            var living = PerRole.All.Where(seat => p.Member(seat).IsAlive()).Select(seat => (Seat: seat, At: Flat(p.Member(seat)!.Position))).ToList();
            foreach (var (seat, at) in living) margins.AtLeast(InsideTheRim, Rim - at.Length(), $"{seat} at {F(p.Time)}, {where}");

            if (p.Crossed(BossesReadAt))
            {
                Rests(p, fight.BruteJustice, MainTank, BruteJusticeAtRest);
                Rests(p, fight.CruiseChaser, OffTank, CruiseChaserAtRest);
            }
            if (p.Crossed(PunchDecidedAt)) ThePunch(fight, living);
            if (p.Crossed(PickReadAt)) Pick(fight, living);
            if (p.Crossed(LandingReadAt)) Landing(fight, living);
            if (p.Crossed(StepReadAt)) Step(p, fight);
            foreach (var hit in RayHitsAt)
                if (p.Crossed(hit + 0.05f)) Ray(fight, living, hit);
            if (p.Crossed(28.2f)) margins.Measured(HelpersBusy, helpersBusy, where);
        }

        private void Rests(ScenarioProbe p, TeaBoss boss, PartyRole tank, string check)
        {
            if (boss.Enemy is not { } enemy || p.Member(tank) is not { } itsTank) return;
            if (enemy.MoveDestination is not null) margins.Problems.Add($"{check}: still walking ({where})");
            margins.Measured(check, TeaParty.Apart(enemy.Position, itsTank.Position) - boss.StopsFromItsTarget, where);
        }

        private void ThePunch(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, Vector2 At)> living)
        {
            if (Seat(fight.BruteJustice.Target) is not { } target || living.Where(member => member.Seat == target).Select(member => (Vector2?)member.At).FirstOrDefault() is not { } on)
                return;
            var tanks = living.Where(member => member.Seat.IsTank()).ToList();
            if (tanks.Count == 2) margins.AtLeast(TanksInThePunch, PunchReach - Vector2.Distance(tanks[0].At, tanks[1].At), where);
            foreach (var (seat, at) in living.Where(member => !member.Seat.IsTank()))
                margins.AtLeast(OthersOffThePunch, Vector2.Distance(at, on) - PunchReach, $"{seat}, {where}");
        }

        private void Pick(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, Vector2 At)> living)
        {
            var bruteJustice = Flat(fight.BruteJustice.Position());
            var byDistance = living.OrderByDescending(member => Vector2.Distance(member.At, bruteJustice)).ToList();
            if (byDistance[0].Seat != PhysRangedDps) margins.Problems.Add($"{ThePick}: the farthest is {byDistance[0].Seat} ({where})");
            margins.AtLeast(ThePick, Vector2.Distance(byDistance[0].At, bruteJustice) - Vector2.Distance(byDistance[1].At, bruteJustice),
                $"{byDistance[1].Seat} against {byDistance[0].Seat}, {where}");
        }

        private void Landing(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, Vector2 At)> living)
        {
            if (fight.BruteJusticeLandedOn is not { } landedOn || Seat(fight.SuperJumpsTarget) != PhysRangedDps)
            {
                margins.Problems.Add($"{OffTheLanding}: he landed on {Seat(fight.SuperJumpsTarget)} at {fight.BruteJusticeLandedOn} ({where})");
                return;
            }
            foreach (var (seat, at) in living.Where(member => member.Seat != PhysRangedDps))
                margins.AtLeast(OffTheLanding, Vector2.Distance(at, Flat(landedOn)) - LandingReach, $"{seat}, {where}");
        }

        private void Step(ScenarioProbe p, TeaP2BruteJusticeAndCruiseChaser fight)
        {
            if (fight.BruteJusticeLandedOn is not { } landedOn || p.Member(PhysRangedDps) is not { } r1 || p.Member(MainTank) is not { } mainTank) return;
            var landed = Flat(landedOn);
            var (side, way) = SideSpot(landed, Bearing(landed, Flat(mainTank.Position)));
            if (way != R1Steps.Clockwise) margins.Problems.Add($"{R1OffItsSideSpot}: its clockwise spot lies past r 19 ({where})");
            if (r1.MoveDestination is not null) margins.Problems.Add($"{R1OffItsSideSpot}: R1 still walking ({where})");
            margins.Measured(R1OffItsSideSpot, Vector2.Distance(Flat(r1.Position), side), where);
        }

        private void Ray(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, Vector2 At)> living, float hit)
        {
            if (fight.RayFiresFrom is not { } from) return;
            var apex = from.Position2;
            var along = Bearing(apex, apex + new Vector2(MathF.Sin(from.Rotation), MathF.Cos(from.Rotation)));
            foreach (var (seat, at) in living)
            {
                if (seat == PhysRangedDps)
                    margins.AtLeast(R1OutsideTheRay, MathF.Abs(Degrees(Bearing(apex, at), along)) - RayHalfAngle, $"at {F(hit)}, {where}");
                else
                    margins.AtLeast(PastTheRay, Vector2.Distance(at, apex) - RayReach, $"{seat} at {F(hit)}, {where}");
            }
        }
    }

    private static void Play(PartyRole player, Margins margins)
    {
        var seed = Random.Shared.Next();
        var where = $"player {player}, seed {seed}";
        var measure = new Measure(margins, where);
        var run = TeaP2BjccLpduAiTests.Play(player, seed, measure.See);
        if (!run.Passed) margins.Problems.Add($"{run} ({where})");
    }

    [Test]
    public void KeepsItsMarginsWithEachSeatThePlayers()
    {
        var margins = new Margins();
        foreach (var player in PerRole.All)
            for (var i = 0; i < Seeds; i++)
                Play(player, margins);

        margins.Print($"Each seat the player's, {Seeds} runs each:");
        margins.AssertHeld();
    }
}
