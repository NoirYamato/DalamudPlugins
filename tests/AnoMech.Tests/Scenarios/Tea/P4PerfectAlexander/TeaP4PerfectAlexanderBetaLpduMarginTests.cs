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

// The sunny-day soak only proves nobody dies. These runs of Beta measure by how much, with each seat in turn the player's,
// driven as a bot: how close each light follower comes to its beacon in the march and how far each dark follower starts
// from its own; how far inside the rim the dark long's march ends; House Arrest, Restraining Order and the Shared
// Sentence as the Plaints are judged; how far ahead the farthest player is as each J Jump reads it and how far everyone
// else stands from each landing; the spreads' nearest two and each stack's members as Reprobation goes off; everyone's
// distance from the Radiant jumper as it casts; how far inside the rim, every frame; and when the last seat is back on
// the uptime layout.
//
// The floors come from the strat's spots, not from what these runs measure: each is the least the spots give with every
// bot anywhere in its jitter and less a frame's walk (0.108 y), which the debug-driven player's seat can stop short by,
// each rounded. A run that falls under one has a bot off its spot or late to it.
public class TeaP4PerfectAlexanderBetaLpduMarginTests
{
    private static int Seeds => Math.Max(1, TestContext.Parameters.Get("MarginSeeds", 1));

    private const float Rim = 20f;
    private const float SharedSentenceReach = 4f;
    private const float WithinItsUptimeJitter = 0.3f + 0.01f + 0.15f;

    private const float Ordain = 50.19f;
    private const float PushStarts = 51.19f;
    private const float PushEnds = 55.19f;
    private const float AfterThePush = 55.25f;
    private const float PlaintsJudged = 57.30f;
    private const float TheJJumpsRead = 58.2f;
    private const float TheJJumpsHaveLanded = 58.35f;
    private const float Reprobation = 64.41f;
    private const float RadiantSacrament = 69.31f;
    private const float TheUptimeMove = 69.81f;
    private const float TheTimelineEnds = 75.0f;

    private const string LightFollowersFromTheirBeacon = "The march: a light follower's closest approach to its beacon, the touch 1.0 (y)";
    private const string DarkFollowersStart = "The march: a dark follower's start from its beacon as the march is ordained, the reach 4.15 (y)";
    private const string TheDarkLongInsideTheRim = "The march: the dark long's end inside the rim (y)";
    private const string HouseArrest = "The Plaints: House Arrest's pair apart, 5.0 at most (y)";
    private const string RestrainingOrder = "The Plaints: Restraining Order's pair apart, the dark long on its bait, 30.0 at least (y)";
    private const string SharedSentencesThird = "The Plaints: the Shared Sentence's third member from its holder, 4.0 (y)";
    private const string InTheSharedSentence = "The Plaints: players in the Shared Sentence's 4 y, three at least (count)";
    private const string TheFarthestsLead = "The J Jumps: the farthest player's lead over the next from each jumper (y)";
    private const string FromALanding = "The J Jumps: every other player from each landing, 10.0 (y)";
    private const string TheNearestSpreads = "Reprobation: the nearest two spreads, 6.0 (y)";
    private const string AStackFromItsBeacon = "Reprobation: a stack member from its beacon (y)";
    private const string AStackFromTheOtherBeacon = "Reprobation: a stack member from the other beacon, 6.0 (y)";
    private const string FromTheRadiantJumper = "Radiant Sacrament: everyone from its clone, 8.0 at most (y)";
    private const string InsideTheRim = "Every seat inside the rim, every frame (y)";
    private const string BackOnTheUptimeLayout = "The last seat within its jitter of its uptime spot (t)";
    private const string HelpersBusy = "Helpers busy at once (count)";

    private static readonly (string Check, float AtLeast)[] Floors =
    [
        // 2.22 y from the light Shared Sentence's spot, 1.92 with the three's jitter; 1.81 beside the player's light beacon a frame
        // short, which the march carries on.
        (LightFollowersFromTheirBeacon, 1.78f),
        // 17.84 out from its unjittered spot; 1.83 inside beside the player's dark beacon a frame short of waymark 2, which turns
        // the march by about seven times that.
        (TheDarkLongInsideTheRim, 1.80f),
        (RestrainingOrder, 31.00f),
        (InTheSharedSentence, 5f),
        // From the clone on 292.5 the east wall's bait 5.62 y ahead of the south wall's, 5.02 with both anywhere in their
        // 0.3 y, 4.91 with the player's dark beacon a frame short of the east wall, west of it on its walk from waymark 2
        // (0.105 y nearer the clone); a south baiter a frame short stands nearer it, which lengthens the lead.
        (TheFarthestsLead, 4.90f),
        // The dot 18.76 y from the west landing, 18.355 less the bait's 0.3 and a frame, the least over every seat as the
        // player's: the light three march 20 y toward the dot from wherever their 0.3 y puts them, and the dark followers
        // away from waymark 2, turned by a frame of the player's on either, all farther.
        (FromALanding, 18.35f),
        // The dark short and the light Shared Sentence 6.752 y apart, less both 0.15 y and the player's frame toward it,
        // 6.344.
        (TheNearestSpreads, 6.34f),
        // The stacks 15.32 y apart, 14.61 less a member's 0.3, the other beacon's 0.3 and a frame.
        (AStackFromTheOtherBeacon, 14.50f),
        // The dark long's march end, as above; the Radiant point and its jitter keep 2.0.
        (InsideTheRim, 1.80f),
    ];

    private static readonly (string Check, float AtMost)[] Ceilings =
    [
        // The dark long 3.80 y from waymark 2, unjittered; 3.906 with the player's seat, it or the dark beacon, a frame short.
        (DarkFollowersStart, 3.92f),
        // 1.79 with the light short's jitter; 2.36 beside the player's dark beacon a frame short.
        (HouseArrest, 2.40f),
        (SharedSentencesThird, 1.30f),
        // A member's 0.3, its beacon's 0.3 and a frame, 0.71.
        (AStackFromItsBeacon, 0.75f),
        // A yalm in from the landing, or more on the west wall, where a bait jittered out to r 17.64 puts the point, held to
        // r 16.5, 1.14 y in; 1.5 y of jitter, 2.64; and the player's frame, sprinting there from across the arena, 2.78.
        (FromTheRadiantJumper, 2.80f),
        // The last walk back, from the Radiant point, ends by 74.12 (P 205.92).
        (BackOnTheUptimeLayout, 74.26f),
        // The spread Reprobation, one helper on each player; no other volley comes within a helper's 0.6 s of it.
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
    private sealed class Measure(Margins margins, Stage stage, string where)
    {
        private readonly Dictionary<PartyRole, float> backAt = [];
        private int helpersBusy;

        private PartyRole Seat(TeaP4BetaRole role) => stage.BetaSeat(role);

        public void See(ScenarioProbe p)
        {
            helpersBusy = Math.Max(helpersBusy, Stage.HelpersBusy(p));
            foreach (var seat in PerRole.All.Where(seat => p.Member(seat).IsAlive()))
                margins.AtLeast(InsideTheRim, Rim - At(p, seat).Length(), $"{seat} at {F(p.Time)}, {where}");

            if (p.Crossed(Ordain)) TheDarkFollowersStart(p);
            if (p.Time >= PushStarts && p.Time <= PushEnds + 0.05f) TheLightFollowersApproach(p);
            if (p.Crossed(AfterThePush))
                margins.AtLeast(TheDarkLongInsideTheRim, Rim - At(p, Seat(TeaP4BetaRole.DarkLong)).Length(), where);
            if (p.Crossed(PlaintsJudged)) ThePlaints(p);
            if (p.Crossed(TheJJumpsRead)) TheFarthest(p);
            if (p.Crossed(TheJJumpsHaveLanded)) TheLandings(p);
            if (p.Crossed(Reprobation)) TheReprobation(p);
            if (p.Crossed(RadiantSacrament)) TheRadiantSacrament(p);
            if (p.Time > TheUptimeMove)
                foreach (var seat in PerRole.All.Where(seat => !backAt.ContainsKey(seat)))
                    if (Vector2.Distance(At(p, seat), Stage.UptimeLayout[seat]) <= WithinItsUptimeJitter) backAt[seat] = p.Time;
            if (p.Crossed(TheTimelineEnds))
            {
                margins.AtMost(HelpersBusy, helpersBusy, where);
                if (backAt.Count < 8) margins.Problems.Add($"{8 - backAt.Count} seats not back on the uptime layout by the end ({where})");
                else margins.AtMost(BackOnTheUptimeLayout, backAt.Values.Max(), where);
            }
        }

        private void TheDarkFollowersStart(ScenarioProbe p)
        {
            var beacon = At(p, Seat(TeaP4BetaRole.DarkBeacon));
            foreach (var role in new[] { TeaP4BetaRole.DarkLong, TeaP4BetaRole.DarkShort, TeaP4BetaRole.DarkNothing })
                margins.AtMost(DarkFollowersStart, Vector2.Distance(At(p, Seat(role)), beacon), $"{Seat(role)} the {role}, {where}");
        }

        private void TheLightFollowersApproach(ScenarioProbe p)
        {
            var beacon = At(p, Seat(TeaP4BetaRole.LightBeacon));
            foreach (var role in new[] { TeaP4BetaRole.LightLong, TeaP4BetaRole.LightShort, TeaP4BetaRole.LightSharedSentence })
                margins.AtLeast(LightFollowersFromTheirBeacon, Vector2.Distance(At(p, Seat(role)), beacon), $"{Seat(role)} the {role} at {F(p.Time)}, {where}");
        }

        private void ThePlaints(ScenarioProbe p)
        {
            margins.AtMost(HouseArrest, Vector2.Distance(At(p, Seat(TeaP4BetaRole.LightShort)), At(p, Seat(TeaP4BetaRole.DarkShort))), where);
            margins.AtLeast(RestrainingOrder, Vector2.Distance(At(p, Seat(TeaP4BetaRole.LightLong)), At(p, Seat(TeaP4BetaRole.DarkLong))), where);
            var holder = Seat(TeaP4BetaRole.LightSharedSentence);
            var others = PerRole.All.Where(seat => seat != holder).Select(seat => Vector2.Distance(At(p, seat), At(p, holder))).Order().ToList();
            margins.AtMost(SharedSentencesThird, others[1], where);
            margins.AtLeast(InTheSharedSentence, 1 + others.Count(distance => distance <= SharedSentenceReach), where);
        }

        private void TheFarthest(ScenarioProbe p)
        {
            foreach (var bearing in TeaP4Clones.Jumpers(stage.NorthClone))
            {
                if (Stage.Fight(p).Clones.On(bearing) is not { } clone)
                {
                    margins.Problems.Add($"no clone on {F(bearing)} as the J Jumps are read ({where})");
                    continue;
                }
                var from = Stage.Flat(clone.Position);
                var apart = PerRole.All.Select(seat => Vector2.Distance(At(p, seat), from)).OrderDescending().ToList();
                margins.AtLeast(TheFarthestsLead, apart[0] - apart[1], $"the clone on {F(bearing)}, {where}");
            }
        }

        private void TheLandings(ScenarioProbe p)
        {
            foreach (var bearing in TeaP4Clones.Jumpers(stage.NorthClone))
            {
                if (Stage.Fight(p).Clones.LandedAt(bearing) is not { } landedAt) continue;
                var landing = Stage.Flat(landedAt);
                var target = PerRole.All.MinBy(seat => Vector2.Distance(At(p, seat), landing));
                foreach (var seat in PerRole.All.Where(seat => seat != target))
                    margins.AtLeast(FromALanding, Vector2.Distance(At(p, seat), landing), $"{seat} from the landing of the clone on {F(bearing)}, {where}");
            }
        }

        private void TheReprobation(ScenarioProbe p)
        {
            if (stage.BetaOpticalSight == TeaP4OpticalSightKind.Spread)
            {
                foreach (var a in PerRole.All)
                foreach (var b in PerRole.All.Where(b => b > a))
                    margins.AtLeast(TheNearestSpreads, Vector2.Distance(At(p, a), At(p, b)), $"{a} and {b}, {where}");
                return;
            }
            var light = At(p, Seat(TeaP4BetaRole.LightBeacon));
            var dark = At(p, Seat(TeaP4BetaRole.DarkBeacon));
            foreach (var seat in PerRole.All)
            {
                var role = stage.BetaRoles[seat];
                var (own, other) = role.IsLight() ? (light, dark) : (dark, light);
                if (role is not (TeaP4BetaRole.LightBeacon or TeaP4BetaRole.DarkBeacon))
                    margins.AtMost(AStackFromItsBeacon, Vector2.Distance(At(p, seat), own), $"{seat} the {role}, {where}");
                margins.AtLeast(AStackFromTheOtherBeacon, Vector2.Distance(At(p, seat), other), $"{seat} the {role}, {where}");
            }
        }

        private void TheRadiantSacrament(ScenarioProbe p)
        {
            if (Stage.Fight(p).Clones.On(stage.RadiantJumper) is not { } clone)
            {
                margins.Problems.Add($"no Radiant jumper as it casts ({where})");
                return;
            }
            foreach (var seat in PerRole.All)
                margins.AtMost(FromTheRadiantJumper, Vector2.Distance(At(p, seat), Stage.Flat(clone.Position)), $"{seat}, {where}");
        }
    }

    // The toolbox's deal with `seat` given `role`, traded with whoever had it.
    private static IReadOnlyList<PartyRole> Given(IReadOnlyList<PartyRole> deal, params (PartyRole Seat, int Slot)[] gifts)
    {
        var slots = deal.ToArray();
        foreach (var (seat, slot) in gifts)
        {
            var had = Array.IndexOf(slots, seat);
            (slots[had], slots[slot]) = (slots[slot], slots[had]);
        }
        return slots;
    }

    private const int LightLong = 0, DarkLong = 1, LightShort = 2, DarkShort = 3, LightSharedSentence = 4, DarkNothing = 5, LightBeacon = 6, DarkBeacon = 7;

    // The 96: every shift of the toolbox's deal on spread and stack, both north clones and every Radiant jumper. Then both
    // healers baiting, on each pair of baits and two jumpers, and a healer as the light beacon or the light Shared
    // Sentence, spread.
    private static IEnumerable<(Stage Stage, string Roll)> Rolls()
    {
        foreach (var northClone in new[] { 337.5f, 22.5f })
        foreach (var kind in new[] { TeaP4OpticalSightKind.Spread, TeaP4OpticalSightKind.Stack })
        for (var jumper = 0; jumper < 3; jumper++)
        for (var shift = 0; shift < 8; shift++)
            yield return (new Stage
            {
                First = Beta, Last = Beta, BetaDealing = TeaP4PerfectAlexanderBetaLpduAiTests.TheToolboxsDealShifted(shift), BetaOpticalSight = kind,
                NorthClone = northClone, RadiantJumper = TeaP4Clones.Jumpers(northClone)[jumper],
            }, $"shift {shift}, {kind}, north clone {F(northClone)}, jumper {jumper}");

        var toolbox = TeaP4PerfectAlexanderBetaLpduAiTests.TheToolboxsDealShifted(0);
        foreach (var (first, second) in new[] { (DarkLong, DarkNothing), (DarkLong, DarkBeacon), (DarkNothing, DarkBeacon) })
        for (var jumper = 0; jumper < 2; jumper++)
            yield return (new Stage
            {
                First = Beta, Last = Beta, BetaDealing = Given(toolbox, (RegenHealer, first), (ShieldHealer, second)), NorthClone = 337.5f,
                RadiantJumper = TeaP4Clones.Jumpers(337.5f)[jumper],
            }, $"both healers baiting, slots {first} and {second}, jumper {jumper}");

        var healers = new[]
        {
            Given(toolbox, (RegenHealer, LightBeacon)), Given(toolbox, (ShieldHealer, LightBeacon)),
            Given(toolbox, (RegenHealer, LightSharedSentence)), Given(toolbox, (ShieldHealer, LightSharedSentence)),
            Given(toolbox, (RegenHealer, LightBeacon), (ShieldHealer, LightSharedSentence)), Given(toolbox, (ShieldHealer, LightBeacon), (RegenHealer, LightSharedSentence)),
        };
        for (var i = 0; i < healers.Length; i++)
            yield return (new Stage
            {
                First = Beta, Last = Beta, BetaDealing = healers[i], NorthClone = 22.5f, RadiantJumper = TeaP4Clones.Jumpers(22.5f)[i % 3],
            }, $"a healer as the light beacon or Shared Sentence, deal {i}");
    }

    [Test]
    public void KeepsItsMarginsOnEveryRollWithEachSeatThePlayers()
    {
        var margins = new Margins();
        var rolls = Rolls().ToList();
        var runs = rolls.Count * Seeds;
        for (var i = 0; i < runs; i++)
        {
            var (stage, roll) = rolls[i % rolls.Count];
            var player = PerRole.All[(i + i / 8) % 8];
            var seed = Random.Shared.Next();
            var where = $"{roll}, player {player}, seed {seed}";
            var measure = new Measure(margins, stage, where);
            TraceLog? trace = null;
            var run = Play(stage, player, seed, p =>
            {
                trace ??= (TraceLog)(object)Plugin.Log;
                measure.See(p);
            });
            if (!run.Passed) margins.Problems.Add($"{run} ({where})");
            foreach (var problem in TeaP4PerfectAlexanderBetaLpduAiTests.OrdersInTheMarchsWindow(trace!)) margins.Problems.Add($"{problem} ({where})");
        }

        margins.Print($"{runs} runs:");
        margins.AssertHeld();
    }
}
