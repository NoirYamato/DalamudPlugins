using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Chakrams part's sunny day only proves nobody dies. These runs measure by how much, on every roll the part can give
// the strat (the chakrams' four axes, the Nisi on either group, the water on either healer, the lightning on any damage
// dealer), with the player's seat by turns, driven as a bot, and the chakrams aimed at two seats the roll picks: how near
// two who must not meet come (a touch hands a Nisi on), how far everyone keeps from the lanes, the blasts, Spin Crusher's
// cone and the tornado, how the stacks are shared, where the bosses stand and that they hold still in their holds, when
// the Nisi pass, and how the planner orders the bots.
//
// The floors come from the strat's spots, not from what these runs measure: each is the least the spots give with every
// bot anywhere in its jitter (0.15 y on the clock, the main tank's and the off tank's spots and the lightning's, 0.3 y at
// the wall, in the water and on Brute Justice's flanks) and each boss anywhere its tank's jitter rests it (a spot read
// off a boss, the melee's and the off tank's, carries his spread), less a frame's walk (0.11 y) and a little room. Two who
// must not meet are held to the touch and half a yalm, below the planner's 2 y. A run that falls under one has a bot off
// its spot, late to it, or a walk the planner let through.
public class TeaP2BjccChakramsLpduMarginTests
{
    private static int Seeds => Math.Max(1, TestContext.Parameters.Get("MarginSeeds", 1));

    private const float LaneHalfWidth = 3f;
    private const float BlastRadius = 10f;
    private const float ConeReach = 10f;
    private const float ConeHalfAngleDegrees = 45f;
    private const float StackRadius = 8f;
    private const float TornadoReach = 7.6f;
    private const float Rim = 20f;

    private const string NoTwoWhoMustNotMeet = "Two who must not meet, every frame from 18.0 (y)";
    private const string ApartAsTheFirstNisiRunOut = "Any two seats as the first Nisi run out, 54.0 (y)";
    private const string OffTheLanesAtTheWall = "Every seat past both lanes' edges at the wall, 29.7 (y)";
    private const string OffTheLanesAsDecided = "Every seat past both lanes' edges as they are decided, 31.9 (y)";
    private const string BlastsLaidOut = "Each blast laid out from the centre, 31.3 (y)";
    private const string PastTheBlasts = "Every seat past the nearest blast as they are decided, 36.2 (y)";
    private const string BossesOnTheCentre = "Both bosses from the centre at 10.2 and 13.2 (y)";
    private const string PassedFrom = "Each copy of the first pass, from (s)";
    private const string PassedBy = "Each copy of the first pass, by (s)";
    private const string OutsideTheCone = "Every seat within 10.5 y of Cruise Chaser outside Spin Crusher's edge, 48.3 (deg)";
    private const string WaterMembers = "The water: seats in it (count)";
    private const string WaterFarthest = "The water: its farthest member by the roll from its carrier (y)";
    private const string WaterNearestOutsider = "The water: its nearest other seat by the roll from its carrier, in it or not (y)";
    private const string LightningMainTank = "The lightning: the main tank from its carrier (y)";
    private const string LightningNearestThird = "The lightning: the nearest third seat from its carrier (y)";
    private const string TornadoOnTheWave = "The tornado from where the water went off (y)";
    private const string PastTheTornado = "Every seat past the tornado's reach at the part's end, 55.4 (y)";
    private const string InsideTheRim = "Every seat inside the rim, every frame (y)";
    private const string LatestDeparture = "The planner's latest deferred departure, bar the north-south M2's way back (s)";
    private const string HelpersBusy = "Helpers busy at once (count)";

    private static readonly (string Check, float AtLeast)[] Floors =
    [
        (NoTwoWhoMustNotMeet, 1.5f),
        (ApartAsTheFirstNisiRunOut, 2.1f),
        (OffTheLanesAtTheWall, 2.5f),
        (OffTheLanesAsDecided, 2.0f),
        (BlastsLaidOut, 16.9f),
        (PastTheBlasts, 2.0f),
        (PassedFrom, 39.0f),
        (OutsideTheCone, 25f),
        (WaterMembers, 3f),
        (WaterNearestOutsider, 8.05f),
        (LightningNearestThird, 9.0f),
        (PastTheTornado, 0.4f),
        (InsideTheRim, 1.5f),
    ];

    private static readonly (string Check, float AtMost)[] Ceilings =
    [
        (BossesOnTheCentre, 0.5f),
        (PassedBy, 39.5f),
        (WaterMembers, 4f),
        (WaterFarthest, 5.5f),
        (LightningMainTank, 5.5f),
        (TornadoOnTheWave, 0.35f),
        (LatestDeparture, 0.45f),
        (HelpersBusy, 8f),
    ];

    public sealed record Roll(TeaP2ChakramAxis Axis, bool NisiOnSupports, PartyRole Water, PartyRole Lightning, PartyRole FirstAim, PartyRole SecondAim)
    {
        internal Stage Stage => new()
        {
            First = Chakrams,
            Last = Chakrams,
            Axis = Axis,
            Aims = [Stage.Order(FirstAim), Stage.Order(SecondAim)],
            Nisi = NisiOnSupports
                ? [(MainTank, TeaP2NisiColour.Alpha), (OffTank, TeaP2NisiColour.Beta), (RegenHealer, TeaP2NisiColour.Delta), (ShieldHealer, TeaP2NisiColour.Gamma)]
                : [(MeleeDpsA, TeaP2NisiColour.Alpha), (MeleeDpsB, TeaP2NisiColour.Beta), (PhysRangedDps, TeaP2NisiColour.Gamma), (CasterDps, TeaP2NisiColour.Delta)],
            Water = Water,
            Lightning = Lightning,
        };

        public override string ToString()
            => $"{Axis}, Nisi on the {(NisiOnSupports ? "supports" : "damage dealers")}, water {Water}, lightning {Lightning}, aimed at {FirstAim} and {SecondAim}";
    }

    // Every roll the strat is given, the chakrams aimed at seats that change from one to the next.
    internal static IReadOnlyList<Roll> Rolls()
    {
        var rolls = new List<Roll>();
        foreach (var axis in Enum.GetValues<TeaP2ChakramAxis>())
        foreach (var onSupports in new[] { true, false })
        foreach (var water in new[] { RegenHealer, ShieldHealer })
        foreach (var lightning in TeaP2BjccPlan.DamageDealers)
        {
            var i = rolls.Count;
            rolls.Add(new Roll(axis, onSupports, water, lightning, PerRole.All[i % 8], PerRole.All[(3 * i + 5) % 8]));
        }
        return rolls;
    }

    internal sealed class Margins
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
            foreach (var problem in Problems.Distinct().Take(40)) TestContext.Out.WriteLine($"  problem: {problem}");
        }

        public void AssertHeld() => AssertHeld(Floors, Ceilings);

        public void AssertHeld(IEnumerable<(string Check, float AtLeast)> floors, IEnumerable<(string Check, float AtMost)> ceilings)
        {
            Assert.Multiple(() =>
            {
                Assert.That(Problems.Distinct().Take(15), Is.Empty);
                foreach (var (check, atLeast) in floors)
                {
                    Assert.That(Least.TryGetValue(check, out var least), $"{check} was measured");
                    Assert.That(least.Value, Is.GreaterThanOrEqualTo(atLeast), $"{check} [{least.Where}]");
                }
                foreach (var (check, atMost) in ceilings)
                {
                    Assert.That(Most.TryGetValue(check, out var most), $"{check} was measured");
                    Assert.That(most.Value, Is.LessThanOrEqualTo(atMost), $"{check} [{most.Where}]");
                }
            });
        }
    }

    // One run's measuring, called every frame.
    private sealed class Measure(Margins margins, Roll roll, string where)
    {
        private int helpersBusy;
        private readonly Dictionary<TeaP2Boss, (Vector3 At, float Facing, bool Held, bool Walking)> lastSeen = [];
        private readonly HashSet<PartyRole> sharedTheirColour = [];
        private Vector3? waterWentOffAt;

        public void See(ScenarioProbe p)
        {
            var fight = Stage.Fight(p);
            var t = p.Time;
            helpersBusy = Math.Max(helpersBusy, Stage.HelpersBusy(p));
            var living = PerRole.All.Where(seat => p.Member(seat).IsAlive()).Select(seat => (Seat: seat, Member: p.Member(seat)!, At: Flat(p.Member(seat)!.Position))).ToList();
            foreach (var (seat, _, at) in living) margins.AtLeast(InsideTheRim, Rim - at.Length(), $"{seat} at {F(t)}, {where}");
            Holds(p, fight);
            if (t >= 18f) NobodyMeetsWhomItMustNot(fight, living, t);
            foreach (var tornado in fight.Tornadoes)
                if (tornado.Tethered is { } tethered && t < 55.5f) margins.Problems.Add($"a tornado tethered {Seat(tethered)} at {F(t)} ({where})");

            if (p.Crossed(10.2f) || p.Crossed(13.2f))
                foreach (var boss in new[] { fight.BruteJustice, fight.CruiseChaser })
                    margins.Measured(BossesOnTheCentre, Flat(boss.Position()).Length(), $"at {F(t)}, {where}");
            if (p.Crossed(29.7f)) OffTheLanes(fight, living, OffTheLanesAtTheWall);
            if (p.Crossed(31.9f)) OffTheLanes(fight, living, OffTheLanesAsDecided);
            if (p.Crossed(31.35f))
                foreach (var spot in fight.HawkBlasterSpots) margins.AtLeast(BlastsLaidOut, Flat(spot).Length(), where);
            if (p.Crossed(36.2f))
                foreach (var (seat, _, at) in living)
                    margins.AtLeast(PastTheBlasts, fight.HawkBlasterSpots.Min(spot => Vector2.Distance(at, Flat(spot))) - BlastRadius, $"{seat}, {where}");
            if (p.Crossed(48.3f)) OutsideSpinCrusher(fight, living);
            if (p.Crossed(53.15f)) TheStacks(fight, living);
            if (p.Crossed(53.25f)) waterWentOffAt = fight.Compressed.WaterLastWentOffAt;
            if (p.Crossed(54.0f))
                foreach (var (a, _, at) in living)
                foreach (var (b, _, other) in living.Where(other => other.Seat > a))
                    margins.AtLeast(ApartAsTheFirstNisiRunOut, Vector2.Distance(at, other), $"{a} and {b}, {where}");
            if (p.Crossed(54.3f))
            {
                if (fight.Tornadoes.Count != 1 || waterWentOffAt is not { } wave) margins.Problems.Add($"{fight.Tornadoes.Count} tornadoes at 54.3 ({where})");
                else margins.Measured(TornadoOnTheWave, Vector2.Distance(Flat(fight.Tornadoes[0].Centre), Flat(wave)), where);
            }
            if (p.Crossed(55.4f) && fight.Tornadoes.Count == 1)
                foreach (var (seat, _, at) in living)
                    margins.AtLeast(PastTheTornado, Vector2.Distance(at, Flat(fight.Tornadoes[0].Centre)) - TornadoReach, $"{seat}, {where}");
        }

        // Pass partners may meet while they pass, until they carry one colour.
        private void NobodyMeetsWhomItMustNot(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living, float t)
        {
            foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
                if (Member(living, damageDealer) is { } dealer && Member(living, TeaP2BjccPlan.PassPartner(damageDealer)) is { } partner
                    && fight.Nisi.Held(dealer) is { } colour && fight.Nisi.Held(partner) == colour)
                    sharedTheirColour.Add(damageDealer);
            foreach (var (a, first, at) in living)
            foreach (var (b, second, other) in living.Where(other => other.Seat > a))
            {
                if (!fight.Nisi.MustNotMeet(first, second)) continue;
                var pair = TeaP2BjccPlan.DamageDealers.Contains(a) ? a : b;
                if (t >= 39f && TeaP2BjccPlan.PassPartner(pair) == (pair == a ? b : a) && !sharedTheirColour.Contains(pair)) continue;
                margins.AtLeast(NoTwoWhoMustNotMeet, Vector2.Distance(at, other), $"{a} and {b} at {F(t)}, {where}");
            }
        }

        private static SimCharacter? Member(List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living, PartyRole seat)
            => living.Where(each => each.Seat == seat).Select(each => each.Member).FirstOrDefault();

        private void OffTheLanes(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living, string check)
        {
            if (fight.ChakramLanes.Count != 2) margins.Problems.Add($"{fight.ChakramLanes.Count} lanes for {check} ({where})");
            foreach (var (seat, member, _) in living)
            foreach (var lane in fight.ChakramLanes)
                margins.AtLeast(check, lane.Distance(member.Position) - LaneHalfWidth, $"{seat}, {where}");
        }

        private void OutsideSpinCrusher(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living)
        {
            if (fight.SpinCrusherFiresFrom is not { } from)
            {
                margins.Problems.Add($"no Spin Crusher ({where})");
                return;
            }
            var apex = Flat(from.Position);
            var along = BearingOf(from.Rotation);
            foreach (var (seat, _, at) in living.Where(member => Vector2.Distance(member.At, apex) <= ConeReach + 0.5f))
                margins.AtLeast(OutsideTheCone, MathF.Abs(Degrees(Bearing(apex, at), along)) - ConeHalfAngleDegrees, $"{seat}, {where}");
        }

        private void TheStacks(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living)
        {
            var water = fight.Compressed.Carrier(TeaP2Element.Water);
            var lightning = fight.Compressed.Carrier(TeaP2Element.Lightning);
            if (water is null || lightning is null)
            {
                margins.Problems.Add($"no carrier at 53.15 ({where})");
                return;
            }
            var waterAt = Flat(water.Position);
            margins.Measured(WaterMembers, living.Count(member => Vector2.Distance(member.At, waterAt) <= StackRadius), where);
            var members = TheWatersMembers();
            foreach (var (seat, _, at) in living)
            {
                var apart = Vector2.Distance(at, waterAt);
                if (members.Contains(seat)) margins.AtMost(WaterFarthest, apart, $"{seat}, {where}");
                else margins.AtLeast(WaterNearestOutsider, apart, $"{seat}, {where}");
            }
            var lightningAt = Flat(lightning.Position);
            foreach (var (seat, _, at) in living.Where(member => !ReferenceEquals(member.Member, lightning)))
            {
                var apart = Vector2.Distance(at, lightningAt);
                if (seat == MainTank) margins.AtMost(LightningMainTank, apart, where);
                else margins.AtLeast(LightningNearestThird, apart, $"{seat}, {where}");
            }
        }

        // The water's members as the roll makes them: its carrier, the other healer, and each ranged without the lightning.
        // Everyone else is held outside it, whether or not a seat strays in.
        private HashSet<PartyRole> TheWatersMembers()
        {
            var members = new HashSet<PartyRole> { RegenHealer, ShieldHealer };
            foreach (var ranged in new[] { PhysRangedDps, CasterDps })
                if (ranged != roll.Lightning) members.Add(ranged);
            return members;
        }

        // Neither boss walks as a bar of its own starts, nor moves or turns while its cast holds it.
        private void Holds(ScenarioProbe p, TeaP2BruteJusticeAndCruiseChaser fight)
        {
            foreach (var which in new[] { TeaP2Boss.BruteJustice, TeaP2Boss.CruiseChaser })
            {
                if (fight[which].Enemy is not { IsActive: true } boss) continue;
                var held = boss.AnimationLock;
                if (held && lastSeen.TryGetValue(which, out var last))
                {
                    if (!last.Held && boss.Casting.IsCasting && last.Walking)
                        margins.Problems.Add($"{which} walking as a bar of his starts at {F(p.Time)} ({where})");
                    if (last.Held && (Vector3.Distance(last.At, boss.Position) > 1e-3f || MathF.Abs(last.Facing - boss.Rotation) > 1e-3f))
                        margins.Problems.Add($"{which} moved or turned inside a hold at {F(p.Time)} ({where})");
                }
                lastSeen[which] = (boss.Position, boss.Rotation, held, boss.MoveDestination is not null);
            }
        }

        public void AtTheEnd(ScenarioProbe p, ContactTraffic? traffic)
        {
            var fight = Stage.Fight(p);
            margins.Measured(HelpersBusy, helpersBusy, where);
            if (fight.Nisi.Passes.Count != 4) margins.Problems.Add($"{fight.Nisi.Passes.Count} copies in the first pass ({where})");
            foreach (var pass in fight.Nisi.Passes)
            {
                margins.AtLeast(PassedFrom, pass.At, where);
                margins.AtMost(PassedBy, pass.At, where);
                var (a, b) = (Seat(pass.From)!.Value, Seat(pass.To)!.Value);
                if (TeaP2BjccPlan.PassPartner(a) != b) margins.Problems.Add($"{a} copied to {b}, not its partner ({where})");
            }
            if (p.Fake.Timeline.Rows.Any(row => row["kind"] == "ac_target" && row["id"] == "0x1F6"))
                margins.Problems.Add($"a sign was placed ({where})");
            if (traffic is null)
            {
                margins.Problems.Add($"no planner ({where})");
                return;
            }
            foreach (var move in traffic.Moves.Where(move => move.Kind == TrafficMoveKind.Order))
            {
                var waitsForTheMainTankAndM1 = move.Seat == MeleeDpsB && roll.Axis == TeaP2ChakramAxis.NorthSouth && move.At > 31f && move.At < 37f;
                if (!waitsForTheMainTankAndM1) margins.AtMost(LatestDeparture, move.Departs - move.At, $"{move.Seat} at {F(move.At)}, {where}");
                if (move.Shortfall > 0f) margins.Problems.Add($"{move.Seat}'s order at {F(move.At)} fell {F(move.Shortfall)} y short ({where})");
            }
            foreach (var seat in PerRole.All)
            {
                var given = traffic.Moves.Where(move => move.Seat == seat).ToList();
                for (var i = 1; i < given.Count; i++)
                {
                    var (before, next) = (given[i - 1], given[i]);
                    if (before.Kind is TrafficMoveKind.Follow || next.Kind is TrafficMoveKind.StepAside or TrafficMoveKind.StepBack) continue;
                    if (next.At < before.Arrives - 0.02f)
                        margins.Problems.Add($"{seat} given an order at {F(next.At)} while due at {F(before.Arrives)} from its order at {F(before.At)} ({where})");
                }
            }
        }
    }

    private static void Play(Roll roll, PartyRole player, int seed, Margins margins)
    {
        var where = $"{roll}, player {player}, seed {seed}";
        var measure = new Measure(margins, roll, where);
        ContactTraffic? traffic = null;
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o => roll.Stage.Pin((TeaP2BjccStateOverrides)o),
            Probe = p =>
            {
                measure.See(p);
                traffic ??= ((TeaP2BjccLpduAi)Stage.Scenario(p).AiStrats[LpduStrat]).Traffic;
                if (p.Crossed(55.45f)) measure.AtTheEnd(p, traffic);
            },
        });
        if (!run.Passed) margins.Problems.Add($"{run} ({where})");
        foreach (var warning in run.Warnings.Where(warning => warning.Contains("[P2 Chakrams]")).Distinct())
            margins.Problems.Add($"{warning} ({where})");
    }

    [Test]
    public void KeepsItsMarginsOnEveryRollWithEachSeatThePlayers()
    {
        var margins = new Margins();
        var rolls = Rolls();
        for (var i = 0; i < rolls.Count; i++)
            for (var s = 0; s < Seeds; s++)
                Play(rolls[i], PerRole.All[(i + s) % 8], Random.Shared.Next(), margins);

        margins.Print($"Every roll, {Seeds} run(s) each, the player's seat by turns:");
        margins.AssertHeld();
    }
}
