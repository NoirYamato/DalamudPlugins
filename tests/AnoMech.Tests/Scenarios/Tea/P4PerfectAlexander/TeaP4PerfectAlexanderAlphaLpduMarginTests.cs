using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Tests.TeaP4PerfectAlexanderFinalWordLpduAiTests;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The sunny-day soak only proves nobody dies. These runs of Alpha measure by how much, with each seat in turn the player's,
// driven as a bot, over every slot of the dealing, both safe clones and every pair of orders: how far everyone stands
// outside each firing cross as it fires; how far each Assault stands past the Shared Sentence holder's 4 y, everyone but
// the defamation past its 30 y, and the Shared Sentence's four inside its 4 y as each plaint is judged; how far inside
// the rim; that every walk under Motion is still going as the order resolves and nobody moves under Stillness; how far the
// off tank stands inside the main tank's 4 y and everyone else outside it at each Capital Punishment hit, and everyone
// but the main tank outside its Punishment's 5 y as it is decided.
//
// The floors come from the strat's spots, not from what these runs measure: each is the least the spots give with every
// bot anywhere in its 0.3 y jitter (none on a Motion walk in) and less a frame's walk (0.108 y), which the debug-driven
// player's seat can stop short by, each rounded down. A run that falls under one has a bot off its spot or late to it.
public class TeaP4PerfectAlexanderAlphaLpduMarginTests
{
    private static int Seeds => Math.Max(1, TestContext.Parameters.Get("MarginSeeds", 1));

    private const float Rim = 20f;
    private const float CrossHalfWidth = 8f;
    private const float SharedSentenceReach = 4f;
    private const float DefamationReach = 30f;
    private const float CapitalPunishmentReach = 4f;
    private const float PunishmentReach = 5f;

    private const float FirstMotionSetsOff = 38.95f;
    private const float FirstOrderResolves = 39.25f;
    private const float FirstStillnessHoldsFrom = 37.25f;
    private const float TheDefamationIsJudged = 42.28f;
    private const float TheSharedSentenceIsJudged = 42.82f;
    private const float SecondMotionSetsOff = 43.06f;
    private const float SecondOrderResolves = 43.36f;
    private const float SecondStillnessHoldsFrom = 41.36f;
    private static readonly float[] TheCrossesFire = [43.36f, 43.90f, 44.43f];
    private static readonly float[] CapitalPunishmentHits = [60.76f, 61.83f, 62.90f];
    private const float HisTargetTheOffTank = 64.8f;
    private const float PunishmentDecides = 66.53f;
    private const float TheTimelineEnds = 74.96f;

    private const string OutsideTheCrosses = "The crosses: every seat outside each as it fires, but a defamation walking in (y)";
    private const string TheDefamationWalkingInOutsideTheCrosses = "The crosses: the defamation walking in under the second Motion outside each (y)";
    private const string AssaultsPastTheSharedSentence = "The plaints: each Assault past the Shared Sentence holder's 4 y (y)";
    private const string PastTheDefamation = "The plaints: everyone but the defamation past its 30 y (y)";
    private const string InsideTheSharedSentence = "The plaints: each of the Shared Sentence's four inside its 4 y (y)";
    private const string InsideTheRim = "Every seat inside the rim, every frame (y)";
    private const string MotionWalksLong = "Motion: every seat's walk as it sets off (y)";
    private const string MovedUnderStillness = "Stillness: every seat's move from 2 s before the resolve to it (y)";
    private const string TheOffTankInsideTheMainTanks = "Capital Punishment: the off tank inside the main tank's 4 y at each hit (y)";
    private const string OthersOutsideTheMainTanks = "Capital Punishment: every non-tank outside the main tank's 4 y at each hit (y)";
    private const string OthersOutsidePunishment = "Punishment: everyone but the main tank outside its 5 y as it is decided (y)";
    private const string HelpersBusy = "Helpers busy at once (count)";

    private static readonly (string Check, float AtLeast)[] Floors =
    [
        // Each clump 2.707 y outside its nearer cross, and on the trade's chord, less its 0.3 y and the player's frame.
        (OutsideTheCrosses, 2.29f),
        // 4.2 y in from anywhere in its 0.3 y, at the least 0.927 y outside a cross on its way, less the player's frame.
        (TheDefamationWalkingInOutsideTheCrosses, 0.81f),
        // The clumps 5.32 y apart, each seat anywhere in its 0.3 y, less the player's frame: 0.72, 4.50 and 3.40 among bots.
        (AssaultsPastTheSharedSentence, 0.61f),
        (PastTheDefamation, 4.39f),
        (InsideTheSharedSentence, 3.29f),
        // The clumps 18 y out and the player's seat short of its spot only toward where it walked from, inside.
        (InsideTheRim, 1.69f),
        // 4.2 y in, or 5.32 y across between the clumps less both jitters; 3.9 with a frame's walk.
        (MotionWalksLong, 3.9f),
        // The off tank 2 y from the main tank, M1 13.71 y from it and the off tank home 12.38 y (less Punishment's 5 y), less
        // both jitters and the player's frame: 1.40, 9.11 and 6.78 among bots.
        (TheOffTankInsideTheMainTanks, 1.29f),
        (OthersOutsideTheMainTanks, 9.00f),
        (OthersOutsidePunishment, 6.67f),
    ];

    private static readonly (string Check, float AtMost)[] Ceilings =
    [
        (MovedUnderStillness, 0.005f),
        // Eight as the first order shows at every projection, with the cross omens or without.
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

    // A firing clone faces the middle from 23.5 y out; how far a point stands outside its cross, two 16 y strips along
    // and across its facing (negative inside).
    private static float PastTheCross(Vector2 at, float cloneBearing)
    {
        var clone = Stage.OnBearing(23.5f, cloneBearing);
        var forward = -Vector2.Normalize(clone);
        var right = new Vector2(-forward.Y, forward.X);
        var along = MathF.Abs(Vector2.Dot(at - clone, forward));
        var side = MathF.Abs(Vector2.Dot(at - clone, right));
        return MathF.Min(along, side) - CrossHalfWidth;
    }

    private static IReadOnlyList<float> FiringOrder(Stage stage)
        => TeaP4Constants.P4Geometry.AlphaCloneBearings.Where(bearing => bearing != stage.SafeCloneBearing)
            .OrderBy(bearing => MathF.Sin(float.DegreesToRadians(bearing))).ToList();

    // One run's measuring, called every frame.
    private sealed class Measure(Margins margins, Stage stage, string where)
    {
        private readonly Dictionary<PartyRole, Vector2> stillFrom = [];
        private int helpersBusy;

        public void See(ScenarioProbe p)
        {
            helpersBusy = Math.Max(helpersBusy, Stage.HelpersBusy(p));
            foreach (var seat in PerRole.All.Where(seat => p.Member(seat).IsAlive()))
                margins.AtLeast(InsideTheRim, Rim - At(p, seat).Length(), $"{seat} at {F(p.Time)}, {where}");

            Orders(p);
            if (p.Crossed(TheDefamationIsJudged)) TheDefamation(p);
            if (p.Crossed(TheSharedSentenceIsJudged)) TheSharedSentence(p);
            var order = FiringOrder(stage);
            for (var nth = 0; nth < order.Count; nth++)
                if (p.Crossed(TheCrossesFire[nth])) TheCross(p, order[nth]);
            if (CapitalPunishmentHits.Any(p.Crossed)) CapitalPunishment(p);
            if (p.Crossed(HisTargetTheOffTank) && !ReferenceEquals(Stage.Fight(p).Alexander.Target, p.Member(OffTank)))
                margins.Problems.Add($"his target not the off tank's seat at {F(HisTargetTheOffTank)} ({where})");
            if (p.Crossed(PunishmentDecides))
                foreach (var seat in PerRole.All.Where(seat => seat != MainTank))
                    margins.AtLeast(OthersOutsidePunishment, Vector2.Distance(At(p, seat), At(p, MainTank)) - PunishmentReach, $"{seat}, {where}");
            if (p.Crossed(TheTimelineEnds)) margins.AtMost(HelpersBusy, helpersBusy, where);
        }

        private void Orders(ScenarioProbe p)
        {
            Order(p, stage.AlphaFirst, FirstStillnessHoldsFrom, FirstMotionSetsOff, FirstOrderResolves);
            Order(p, stage.AlphaSecond, SecondStillnessHoldsFrom, SecondMotionSetsOff, SecondOrderResolves);
        }

        private void Order(ScenarioProbe p, TeaP4Order order, float stillFromAt, float setsOff, float resolves)
        {
            if (order == TeaP4Order.Stillness)
            {
                if (p.Crossed(stillFromAt))
                    foreach (var seat in PerRole.All) stillFrom[seat] = At(p, seat);
                if (p.Time < stillFromAt || p.Time > resolves + 0.05f) return;
                foreach (var seat in PerRole.All)
                    margins.AtMost(MovedUnderStillness, Vector2.Distance(At(p, seat), stillFrom[seat]), $"{seat} at {F(p.Time)}, {where}");
                return;
            }
            if (p.Crossed(setsOff))
                foreach (var seat in PerRole.All) stillFrom[seat] = At(p, seat);
            if (p.Crossed(setsOff + 0.1f))
                foreach (var seat in PerRole.All)
                {
                    if (p.Member(seat)!.MoveDestination is not { } to) continue;
                    margins.AtLeast(MotionWalksLong, Vector2.Distance(stillFrom.GetValueOrDefault(seat, At(p, seat)), new Vector2(to.X, to.Z)), $"{seat} at {F(p.Time)}, {where}");
                }
            if (p.Crossed(resolves))
                foreach (var seat in PerRole.All.Where(seat => p.Member(seat)!.MoveDestination is null))
                    margins.Problems.Add($"{seat} not walking as Motion resolves at {F(p.Time)} ({where})");
        }

        private void TheDefamation(ScenarioProbe p)
        {
            var defamation = stage.AlphaSeat(TeaP4AlphaRole.Defamation);
            foreach (var seat in PerRole.All.Where(seat => seat != defamation))
                margins.AtLeast(PastTheDefamation, Vector2.Distance(At(p, seat), At(p, defamation)) - DefamationReach, $"{seat}, {where}");
        }

        private void TheSharedSentence(ScenarioProbe p)
        {
            var holder = stage.AlphaSeat(TeaP4AlphaRole.SharedSentence);
            foreach (var seat in PerRole.All)
            {
                var role = stage.AlphaRoleOf(seat);
                if (role == TeaP4AlphaRole.AggravatedAssault)
                    margins.AtLeast(AssaultsPastTheSharedSentence, Vector2.Distance(At(p, seat), At(p, holder)) - SharedSentenceReach, $"{seat}, {where}");
                if (role is TeaP4AlphaRole.SharedSentence or TeaP4AlphaRole.Nothing)
                    margins.AtLeast(InsideTheSharedSentence, SharedSentenceReach - Vector2.Distance(At(p, seat), At(p, holder)), $"{seat}, {where}");
            }
        }

        private void TheCross(ScenarioProbe p, float clone)
        {
            var defamationWalksIn = stage.AlphaSecond == TeaP4Order.Motion ? stage.AlphaSeat(TeaP4AlphaRole.Defamation) : (PartyRole?)null;
            foreach (var seat in PerRole.All)
                margins.AtLeast(seat == defamationWalksIn ? TheDefamationWalkingInOutsideTheCrosses : OutsideTheCrosses, PastTheCross(At(p, seat), clone),
                    $"{seat} under the clone on {F(clone)} at {F(p.Time)}, {where}");
        }

        private void CapitalPunishment(ScenarioProbe p)
        {
            var mainTank = At(p, MainTank);
            margins.AtLeast(TheOffTankInsideTheMainTanks, CapitalPunishmentReach - Vector2.Distance(At(p, OffTank), mainTank), $"at {F(p.Time)}, {where}");
            foreach (var seat in PerRole.All.Where(seat => !seat.IsTank()))
                margins.AtLeast(OthersOutsideTheMainTanks, Vector2.Distance(At(p, seat), mainTank) - CapitalPunishmentReach, $"{seat} at {F(p.Time)}, {where}");
        }
    }

    // Run i plays dealing i mod 8, either safe clone by turns of 8, the first order by turns of 16 and the second by turns
    // of 32, the player's seat (i + i / 8) mod 8: every slot of the dealing on both safe clones and every pair of orders,
    // with each seat the player's on each.
    [Test]
    public void KeepsItsMarginsOnEveryDealingSafeCloneAndOrderWithEachSeatThePlayers()
    {
        var margins = new Margins();
        var runs = 64 * Seeds;
        for (var i = 0; i < runs; i++)
        {
            var stage = new Stage
            {
                First = Alpha,
                Last = Alpha,
                AlphaDealing = Stage.AlphaRotation(i % 8),
                SafeClone = i / 8 % 2 == 0 ? TeaP4SafeClone.NorthNorthWest : TeaP4SafeClone.NorthNorthEast,
                AlphaFirst = i / 16 % 2 == 0 ? TeaP4Order.Motion : TeaP4Order.Stillness,
                AlphaSecond = i / 32 % 2 == 0 ? TeaP4Order.Motion : TeaP4Order.Stillness,
            };
            var player = PerRole.All[(i + i / 8) % 8];
            var seed = Random.Shared.Next();
            var where = $"dealing {i % 8}, {stage.SafeClone} safe, {stage.AlphaFirst} then {stage.AlphaSecond}, player {player}, seed {seed}";
            var measure = new Measure(margins, stage, where);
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
