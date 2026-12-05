using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Tests.TeaP4PerfectAlexanderFinalWordLpduAiTests;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The sunny-day soak only proves nobody dies. These runs measure by how much, with each seat in turn the player's, driven
// as a bot, over every dealing, either first order and every marked pair with either Optical Sight first: when everyone
// is on the Final Word spots; that nobody moves under Stillness and every walk under Motion is still going as the order
// resolves; how far the light followers start past their 21 y and the dark followers within their 4.15 y as the push starts;
// how far inside the rim the march ends; how far each stack's members stand inside its 6 y and everyone else outside it,
// and each spread past every other's 6 y, as each Reprobation goes off; how near the uptime layout everyone stands.
//
// The floors come from the strat's spots, not from what these runs measure: each is the least the spots give with every
// bot anywhere in its jitter (none on a beacon or a dark follower, 0.3 y on a light follower, a stack and the uptime
// layout, 0.15 y on a spread, 1.5 y on the wait) and less a frame's walk (0.108 y, 0.138 y sprinting), which the
// debug-driven player's seat can stop short by. A run that falls under one has a bot off its spot or late to it.
public class TeaP4PerfectAlexanderFinalWordLpduMarginTests
{
    private static int Seeds => Math.Max(2, TestContext.Parameters.Get("MarginSeeds", 2));

    private const float Rim = 20f;
    private const float LightFollowerReach = 21f;
    private const float DarkFollowerReach = 4.15f;
    private const float DarkFollowersStandFromTheirBeacon = 3.3f;
    private const float ReprobationReach = 6f;
    private const float MotionsStep = 4.2f;

    private const float OnTheFinalWordSpotsBy = 20.9f;
    private const float StillnessHoldsFrom = 21.1f;
    private const float AfterThePush = 31.95f;
    private const float MotionSetsOff = 22.96f;
    private const float FirstOrderResolves = 23.27f;
    private const float SecondOrderResolves = 34.42f;
    private const float BeforeThePush = 27.8f;
    private const float FirstReprobation = 46.7f;
    private const float SecondReprobation = 52.87f;
    private const float OnTheUptimeLayout = 56.72f;

    private const string OffTheFinalWordSpots = "The Final Word spots at 20.9: every seat off its spot past its jitter (y)";
    private const string MovedUnderStillness = "Stillness: every seat's move from where it stood as the order began, to its resolve (y)";
    private const string LeftToWalkUnderMotion = "Motion: every seat's walk still ahead of it as the order resolves (y)";
    private const string LightPastItsReach = "The push: each light follower from its beacon past 21 y (y)";
    private const string DarkInsideItsReach = "The push: each dark follower from its beacon inside 4.15 y (y)";
    private const string DarkOff33AmongBots = "The push: each dark follower from its beacon off 3.3 y, the player's seat of the light (y)";
    private const string DarkOff33BesideThePlayer = "The push: each dark follower from its beacon off 3.3 y, the player's seat of the dark (y)";
    private const string MarchEndsInsideTheRim = "The march's end: every follower inside the rim (y)";
    private const string StackMembersInside = "Stack: each member inside its target's 6 y (y)";
    private const string OthersOutsideTheStacks = "Stack: every other seat outside a target's 6 y (y)";
    private const string SpreadsApart = "Spread: every pair past 6 y (y)";
    private const string OffTheUptimeLayout = "The uptime layout at 56.72: every seat off its spot (y)";
    private const string InsideTheRim = "Every seat inside the rim, every frame (y)";
    private const string HelpersBusy = "Helpers busy at once (count)";

    private static readonly (string Check, float AtLeast)[] Floors =
    [
        // 4.2 y at 6.5 y/s from 22.97 leaves 2.25 y at 23.27, and from 34.12 at 34.42; a frame late to set off and a frame read late, 2.03.
        (LeftToWalkUnderMotion, 2.0f),
        // 27.20 to 27.80 y apart among bots, 27.06 with the player's seat a sprinting frame short as the light beacon.
        (LightPastItsReach, 6.0f),
        // 0.85 among bots, 0.74 with the player's seat a frame short.
        (DarkInsideItsReach, 0.7f),
        // Every march ends within r 10.81.
        (MarchEndsInsideTheRim, 9.0f),
        // 1.74 among bots, 1.63 beside the player's seat a frame short.
        (StackMembersInside, 1.6f),
        // 3.71 among bots, 3.60 beside the player's seat.
        (OthersOutsideTheStacks, 3.55f),
        // H1 and R1, 7.09 y apart: 0.79 past 6 with both in their 0.15 y, 0.68 beside the player's seat.
        (SpreadsApart, 0.65f),
        // The light beacon stepped aside under Motion stands r 18.39 out, a frame more for the player's seat.
        (InsideTheRim, 1.4f),
    ];

    private static readonly (string Check, float AtMost)[] Ceilings =
    [
        (OffTheFinalWordSpots, 0.15f),
        (MovedUnderStillness, 0.005f),
        (DarkOff33AmongBots, 0.01f),
        (DarkOff33BesideThePlayer, 0.12f),
        (OffTheUptimeLayout, 0.6f),
        // The spread's eight Reprobations.
        (HelpersBusy, 8f),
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
    private sealed class Measure(Margins margins, Stage stage, PartyRole player, string where)
    {
        private readonly Dictionary<PartyRole, Vector2> stillFrom = [];
        private readonly Dictionary<PartyRole, Vector2> walksTo = [];
        private readonly Dictionary<PartyRole, Vector2> afterThePush = [];
        private int helpersBusy;

        public void See(ScenarioProbe p)
        {
            helpersBusy = Math.Max(helpersBusy, Stage.HelpersBusy(p));
            foreach (var seat in PerRole.All.Where(seat => p.Member(seat).IsAlive()))
                margins.AtLeast(InsideTheRim, Rim - At(p, seat).Length(), $"{seat} at {F(p.Time)}, {where}");

            if (p.Crossed(OnTheFinalWordSpotsBy)) OnTheFinalWordSpots(p);
            if (p.Crossed(BeforeThePush)) ThePush(p);
            if (p.Crossed(AfterThePush))
            {
                foreach (var seat in PerRole.All) afterThePush[seat] = At(p, seat);
                TheMarchsEnd();
            }
            Orders(p);
            if (p.Crossed(FirstReprobation - 0.05f)) Reprobation(p, stage.FirstOpticalSight);
            if (p.Crossed(SecondReprobation - 0.05f))
                Reprobation(p, stage.FirstOpticalSight == TeaP4OpticalSightKind.Spread ? TeaP4OpticalSightKind.Stack : TeaP4OpticalSightKind.Spread);
            if (p.Crossed(OnTheUptimeLayout))
                foreach (var seat in PerRole.All)
                    margins.AtMost(OffTheUptimeLayout, Vector2.Distance(At(p, seat), Stage.UptimeLayout[seat]), $"{seat}, {where}");
            if (p.Crossed(58.5f)) margins.AtMost(HelpersBusy, helpersBusy, where);
        }

        private void OnTheFinalWordSpots(ScenarioProbe p)
        {
            foreach (var seat in PerRole.All)
            {
                if (p.Member(seat)!.MoveDestination is not null) margins.Problems.Add($"{seat} still walking to its Final Word spot at 20.9 ({where})");
                var jitter = stage.RoleOf(seat) is { Beacon: false, Colour: TeaP4Colour.Light } ? 0.3f : 0f;
                margins.AtMost(OffTheFinalWordSpots, MathF.Max(0f, Vector2.Distance(At(p, seat), stage.FinalWordSpot(seat)) - jitter), $"{seat}, {where}");
            }
        }

        private void Orders(ScenarioProbe p)
        {
            var (first, second) = (stage.FirstOrder, stage.SecondOrder);
            if (first == TeaP4Order.Stillness) Stillness(p, StillnessHoldsFrom, FirstOrderResolves);
            if (second == TeaP4Order.Stillness) Stillness(p, AfterThePush, SecondOrderResolves);
            if (first == TeaP4Order.Motion && p.Crossed(MotionSetsOff))
                foreach (var seat in PerRole.All)
                    walksTo[seat] = At(p, seat) + new Vector2(Stage.NorthGroup.Contains(seat) ? -MotionsStep : MotionsStep, 0f);
            if (second == TeaP4Order.Motion && p.Crossed(AfterThePush))
                foreach (var seat in PerRole.All)
                    walksTo[seat] = stage.RoleOf(seat).Beacon ? Stage.TheWait : afterThePush[seat] + new Vector2(0f, MotionsStep);
            if ((first == TeaP4Order.Motion && p.Crossed(FirstOrderResolves)) || (second == TeaP4Order.Motion && p.Crossed(SecondOrderResolves)))
                foreach (var seat in PerRole.All)
                {
                    if (p.Member(seat)!.MoveDestination is null) margins.Problems.Add($"{seat} not walking as Motion resolves at {F(p.Time)} ({where})");
                    margins.AtLeast(LeftToWalkUnderMotion, Vector2.Distance(At(p, seat), walksTo[seat]), $"{seat} at {F(p.Time)}, {where}");
                }
        }

        private void Stillness(ScenarioProbe p, float from, float resolves)
        {
            if (p.Crossed(from))
                foreach (var seat in PerRole.All) stillFrom[seat] = At(p, seat);
            if (p.Time < from || p.Time > resolves + 0.05f) return;
            foreach (var seat in PerRole.All)
                margins.AtMost(MovedUnderStillness, Vector2.Distance(At(p, seat), stillFrom[seat]), $"{seat} at {F(p.Time)}, {where}");
        }

        private void ThePush(ScenarioProbe p)
        {
            var lightBeacon = At(p, stage.Seat(TeaP4Colour.Light, true));
            var darkBeacon = At(p, stage.Seat(TeaP4Colour.Dark, true));
            var besideThePlayer = stage.RoleOf(player).Colour == TeaP4Colour.Dark;
            foreach (var seat in PerRole.All.Where(seat => !stage.RoleOf(seat).Beacon))
            {
                if (stage.RoleOf(seat).Colour == TeaP4Colour.Light)
                {
                    margins.AtLeast(LightPastItsReach, Vector2.Distance(At(p, seat), lightBeacon) - LightFollowerReach, $"{seat}, {where}");
                    continue;
                }
                var apart = Vector2.Distance(At(p, seat), darkBeacon);
                margins.AtLeast(DarkInsideItsReach, DarkFollowerReach - apart, $"{seat}, {where}");
                margins.AtMost(besideThePlayer ? DarkOff33BesideThePlayer : DarkOff33AmongBots, MathF.Abs(apart - DarkFollowersStandFromTheirBeacon), $"{seat}, {where}");
            }
        }

        private void TheMarchsEnd()
        {
            foreach (var seat in PerRole.All.Where(seat => !stage.RoleOf(seat).Beacon))
                margins.AtLeast(MarchEndsInsideTheRim, Rim - afterThePush[seat].Length(), $"{seat}, {where}");
        }

        private void Reprobation(ScenarioProbe p, TeaP4OpticalSightKind kind)
        {
            var at = PerRole.All.ToDictionary(seat => seat, seat => At(p, seat));
            if (kind == TeaP4OpticalSightKind.Spread)
            {
                foreach (var a in PerRole.All)
                foreach (var b in PerRole.All.Where(b => b > a))
                    margins.AtLeast(SpreadsApart, Vector2.Distance(at[a], at[b]) - ReprobationReach, $"{a} and {b}, {where}");
                return;
            }
            var (first, second) = stage.StackMarked;
            var spots = Stage.OnTheStacks(first, second);
            bool North(PartyRole seat) => spots[seat].Y < 0f;
            foreach (var target in new[] { first, second })
            foreach (var seat in PerRole.All)
            {
                var apart = Vector2.Distance(at[seat], at[target]);
                if (North(seat) == North(target)) margins.AtLeast(StackMembersInside, ReprobationReach - apart, $"{seat} in {target}'s, {where}");
                else margins.AtLeast(OthersOutsideTheStacks, apart - ReprobationReach, $"{seat} off {target}'s, {where}");
            }
        }
    }

    private static readonly (PartyRole First, PartyRole Second)[] MarkedPairs =
        PerRole.All.SelectMany(first => PerRole.All.Where(second => second > first).Select(second => (first, second))).ToArray();

    // Run i plays dealing i mod 8, Motion or Stillness first by turns of 8, the player's seat by turns of 16, marked pair i
    // mod 28 and the spread or the stack first by turns of 28: every dealing with each order and each seat the player's, and
    // every marked pair with each Optical Sight first.
    [Test]
    public void KeepsItsMarginsOnEveryDealingAndMarkedPairWithEachSeatThePlayers()
    {
        var margins = new Margins();
        var runs = 64 * Seeds;
        for (var i = 0; i < runs; i++)
        {
            var stage = new Stage
            {
                Dealing = Stage.Rotation(i % 8),
                FirstOrder = i / 8 % 2 == 0 ? TeaP4Order.Motion : TeaP4Order.Stillness,
                StackMarked = MarkedPairs[i % MarkedPairs.Length],
                FirstOpticalSight = i / MarkedPairs.Length % 2 == 0 ? TeaP4OpticalSightKind.Spread : TeaP4OpticalSightKind.Stack,
            };
            var player = PerRole.All[i / 16 % 8];
            var seed = Random.Shared.Next();
            var where = $"dealing {i % 8}, {stage.FirstOrder} first, {stage.StackMarked} marked, {stage.FirstOpticalSight} first, player {player}, seed {seed}";
            var measure = new Measure(margins, stage, player, where);
            TraceLog? trace = null;
            var run = Play(stage, player, seed, p =>
            {
                trace ??= (TraceLog)(object)Plugin.Log;
                measure.See(p);
            });
            if (!run.Passed) margins.Problems.Add($"{run} ({where})");
            foreach (var move in Moves(trace!).Where(move => move.Deferred)) margins.Problems.Add($"{move.Seat}'s move at {F(move.At)} deferred ({where})");
        }

        margins.Print($"{runs} runs:");
        margins.AssertHeld();
    }
}
