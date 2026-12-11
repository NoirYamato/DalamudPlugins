using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using static AnoMech.Scenarios.Tea.TeaP3Constants;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;

namespace AnoMech.Tests;

// The sunny-day soak only proves nobody dies. These runs of Inception measure by how much, bots alone with each seat in
// turn the player's, driven as a bot, over every four seats the orbs can go to, on both of his sides and every Sacrament
// spot: how far everyone else stands from each orb as it goes off and the blasts from each other; how far everyone else
// stands from each crystal as it drops and the crystals from each other; how much of its hit points each seat takes from
// the shatters; how far everyone else stands outside the first two Flarethrowers, the tanks they burnt outside the third,
// which the six share, and everyone else outside each Alpha Sword as it goes out; the Restraining
// Order's pair past its 30 y, the Shared Sentence's three inside its 4 y and everyone else outside it; everyone outside
// Sacrament's cross; the off tank farther from Brute Justice than anyone else as Super Jump picks, and everyone else past
// its 10 y as it lands; everyone but the off tank outside the second Heat and its spears; and how far inside the rim.
//
// The floors are the least these runs measured, rounded down, a little under what the spots give with every bot anywhere
// in its 0.15 y jitter and the debug-driven player's seat a frame's walk (0.108 y) short. A run that falls under one has a
// bot off its spot or late to it.
public class TeaP3AlexanderPrimeInceptionLpduMarginTests
{
    private static int Seeds => Math.Max(1, TestContext.Parameters.Get("MarginSeeds", 1));

    private const float Rim = 20f;
    private const float OrbBlast = 6f;
    private const float CrystalCircle = 5f;
    private const float ConeHalfAngle = 45f;
    private const float RestrainingOrderBeyond = 30f;
    private const float SharedSentenceReach = 4f;
    private const float SacramentHalfWidth = 8f;
    private const float SuperJumpReach = 10f;
    private const float ChasteningHeatReach = 5f;

    private const float TheCrystalsDrop = 26.23f;
    private const float TheCrystalsLie = 27.5f;
    private const float TheShattersAreOver = 36.0f;
    private const float ThePlaintsAreJudged = 57.15f;
    private const float SacramentGoesOff = 57.45f;
    private const float TheSecondHeatLands = 78.85f;
    private static readonly float[] TheSpearsGoOut = [84.05f, 86.15f, 88.25f];

    private const string OthersPastAnOrbsBlast = "Orbs: everyone else past each blast's 6 y as it goes off (y)";
    private const string BlastsApart = "Orbs: each blast past 12 y from every earlier one (y)";
    private const string OthersPastADroppingCrystal = "Crystals: everyone else past each crystal's 5 y as it drops (y)";
    private const string CrystalsApart = "Crystals: each crystal's zone clear of every other's (y)";
    private const string ShattersTaken = "Crystals: the shatters each seat takes, of its hit points";
    private const string OutsideTheFirstTwoFlames = "Flarethrower: everyone else outside the first two as they go out (degrees)";
    private const string TheBurntOutsideTheThird = "Flarethrower: the tanks it burnt outside the third, which the six share (degrees)";
    private const string OutsideAnAlphaSword = "Alpha Sword: everyone else outside each as it goes out (degrees)";
    private const string RestrainingOrderApart = "Plaints: the Restraining Order's pair past its 30 y (y)";
    private const string InsideTheSharedSentence = "Plaints: the Shared Sentence's three inside its 4 y (y)";
    private const string OthersPastTheSharedSentence = "Plaints: everyone else past the Shared Sentence's 4 y (y)";
    private const string OutsideSacrament = "Sacrament: everyone outside the cross (y)";
    private const string TheOffTankFarthest = "Super Jump: the off tank farther from Brute Justice than the next as it picks (y)";
    private const string OthersPastTheLanding = "Super Jump: everyone else past its 10 y as it lands (y)";
    private const string OthersPastTheHeat = "The second Heat: everyone but the off tank past its 5 y (y)";
    private const string OutsideASpear = "The spears: everyone but the off tank outside each (degrees)";
    private const string InsideTheRim = "Every seat inside the rim, every frame (y)";

    private static readonly (string Check, float AtLeast)[] Floors =
    [
        (OthersPastAnOrbsBlast, 1.5f),
        (BlastsApart, 1.5f),
        (OthersPastADroppingCrystal, 4.0f),
        (CrystalsApart, 0.2f),
        (OutsideTheFirstTwoFlames, 6.5f),
        (TheBurntOutsideTheThird, 8f),
        (OutsideAnAlphaSword, 30f),
        (RestrainingOrderApart, 2.5f),
        (InsideTheSharedSentence, 2.5f),
        (OthersPastTheSharedSentence, 20f),
        (OutsideSacrament, 8f),
        (TheOffTankFarthest, 9f),
        (OthersPastTheLanding, 1.5f),
        (OthersPastTheHeat, 6f),
        (OutsideASpear, 30f),
        (InsideTheRim, 1.0f),
    ];

    private static readonly (string Check, float AtMost)[] Ceilings =
    [
        (ShattersTaken, 0.9f),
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
            foreach (var (check, (value, where)) in Least.OrderBy(m => m.Key)) TestContext.Out.WriteLine($"  least  {check}: {value:F2}   [{where}]");
            foreach (var (check, (value, where)) in Most.OrderBy(m => m.Key)) TestContext.Out.WriteLine($"  most   {check}: {value:F2}   [{where}]");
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
        private int blasts;
        private readonly List<SimCharacter> burnt = [];
        private readonly List<SimCharacter> slashed = [];
        private bool picked;
        private bool landed;

        public void See(ScenarioProbe p)
        {
            var fight = Stage.Fight(p);
            var state = Stage.Scenario(p).State!;
            foreach (var seat in PerRole.All.Where(seat => p.Member(seat).IsAlive()))
                margins.AtLeast(InsideTheRim, Rim - At(p, seat).Length(), $"{seat} at {p.Time:F2}, {where}");

            while (fight.Plasmaspheres.Blasts.Count > blasts) Blast(p, fight.Plasmaspheres.Blasts, blasts++);
            if (p.Crossed(TheCrystalsDrop)) Drop(p, fight.TrueHeart.Marked);
            if (p.Crossed(TheCrystalsLie)) Lie(fight.TrueHeart.CrystalsLying);
            if (p.Crossed(TheShattersAreOver))
                foreach (var seat in PerRole.All)
                    margins.AtMost(ShattersTaken, fight.TrueHeart.Taken(p.Member(seat)!) / P3Rules.HitPoints(seat), $"{seat}, {where}");
            if (fight.Inception.Burnt.FirstOrDefault(member => !burnt.Contains(member)) is { } baitedFlame)
            {
                var earlier = burnt.ToList();
                burnt.Add(baitedFlame);
                if (burnt.Count <= 2) Cone(p, fight.BruteJustice, OutsideTheFirstTwoFlames, member => !ReferenceEquals(member, baitedFlame));
                else Cone(p, fight.BruteJustice, TheBurntOutsideTheThird, earlier.Contains);
            }
            if (fight.Inception.Slashed.FirstOrDefault(member => !slashed.Contains(member)) is { } baitedSword)
            {
                slashed.Add(baitedSword);
                Cone(p, fight.CruiseChaser, OutsideAnAlphaSword, member => !ReferenceEquals(member, baitedSword));
            }
            if (p.Crossed(ThePlaintsAreJudged)) Plaints(p, state);
            if (p.Crossed(SacramentGoesOff)) Sacrament(p, fight);
            if (!picked && fight.Inception.SuperJumpsTarget is { } target)
            {
                picked = true;
                Pick(p, fight, target);
            }
            if (!landed && fight.Inception.BruteJusticeLandedOn is { } landing)
            {
                landed = true;
                foreach (var seat in PerRole.All.Where(seat => seat != OffTank))
                    margins.AtLeast(OthersPastTheLanding, Vector2.Distance(At(p, seat), Stage.Flat(landing)) - SuperJumpReach, $"{seat}, {where}");
            }
            if (p.Crossed(TheSecondHeatLands))
                foreach (var seat in PerRole.All.Where(seat => seat != OffTank))
                    margins.AtLeast(OthersPastTheHeat, Vector2.Distance(At(p, seat), At(p, OffTank)) - ChasteningHeatReach, $"{seat}, {where}");
            if (TheSpearsGoOut.Any(p.Crossed))
                foreach (var seat in PerRole.All.Where(seat => seat != OffTank))
                    margins.AtLeast(OutsideASpear, OffTheLine(Vector2.Zero, At(p, OffTank), At(p, seat)) - ConeHalfAngle, $"{seat} at {p.Time:F2}, {where}");
        }

        private void Blast(ScenarioProbe p, IReadOnlyList<(Vector3 At, SimCharacter SetOffBy)> all, int nth)
        {
            var (at, by) = all[nth];
            foreach (var seat in PerRole.All.Where(seat => !ReferenceEquals(p.Member(seat), by) && p.Member(seat).IsAlive()))
                margins.AtLeast(OthersPastAnOrbsBlast, Vector2.Distance(At(p, seat), Stage.Flat(at)) - OrbBlast, $"{seat} by blast {nth} at {p.Time:F2}, {where}");
            for (var earlier = 0; earlier < nth; earlier++)
                margins.AtLeast(BlastsApart, Vector2.Distance(Stage.Flat(all[earlier].At), Stage.Flat(at)) - P3Geometry.OrbBlastsOverlapWithin, $"blasts {earlier} and {nth}, {where}");
        }

        private void Drop(ScenarioProbe p, IReadOnlyList<SimCharacter> marked)
        {
            foreach (var dropper in marked)
                foreach (var seat in PerRole.All.Where(seat => !ReferenceEquals(p.Member(seat), dropper)))
                    margins.AtLeast(OthersPastADroppingCrystal, Vector2.Distance(At(p, seat), Stage.Flat(dropper.Position)) - CrystalCircle, $"{seat}, {where}");
        }

        private void Lie(IReadOnlyList<Vector3> crystals)
        {
            for (var a = 0; a < crystals.Count; a++)
                for (var b = a + 1; b < crystals.Count; b++)
                    margins.AtLeast(CrystalsApart, Vector2.Distance(Stage.Flat(crystals[a]), Stage.Flat(crystals[b])) - 2f * P3Geometry.CrystalZoneRadius, $"crystals {a} and {b}, {where}");
        }

        // The boss has just turned to the cone's bait and fired along its facing.
        private void Cone(ScenarioProbe p, TeaBoss boss, string check, Func<SimCharacter, bool> measured)
        {
            if (boss.Enemy is not { } enemy) return;
            var from = Stage.Flat(enemy.Position);
            var facing = new Vector2(MathF.Sin(enemy.Rotation), MathF.Cos(enemy.Rotation));
            foreach (var seat in PerRole.All.Where(seat => p.Member(seat) is { } member && member.IsAlive() && measured(member)))
                margins.AtLeast(check, OffTheLine(from, from + facing, At(p, seat)) - ConeHalfAngle, $"{seat} at {p.Time:F2}, {where}");
        }

        private void Plaints(ScenarioProbe p, TeaP3AlexanderPrimeState state)
        {
            margins.AtLeast(RestrainingOrderApart, Vector2.Distance(At(p, state.RestrainingOrderTank), At(p, state.RestrainingOrderDps)) - RestrainingOrderBeyond, where);
            var sentence = At(p, state.SharedSentence);
            foreach (var seat in PerRole.All)
            {
                var apart = Vector2.Distance(At(p, seat), sentence);
                if (seat.IsTank() || seat == state.SharedSentence) margins.AtLeast(InsideTheSharedSentence, SharedSentenceReach - apart, $"{seat}, {where}");
                else margins.AtLeast(OthersPastTheSharedSentence, apart - SharedSentenceReach, $"{seat}, {where}");
            }
        }

        private void Sacrament(ScenarioProbe p, TeaP3AlexanderPrime fight)
        {
            if (fight.Alexander.Enemy is not { } alexander) return;
            var from = Stage.Flat(alexander.Position);
            var forward = new Vector2(MathF.Sin(alexander.Rotation), MathF.Cos(alexander.Rotation));
            var right = new Vector2(-forward.Y, forward.X);
            foreach (var seat in PerRole.All)
            {
                var offset = At(p, seat) - from;
                margins.AtLeast(OutsideSacrament, MathF.Min(MathF.Abs(Vector2.Dot(offset, forward)), MathF.Abs(Vector2.Dot(offset, right))) - SacramentHalfWidth,
                    $"{seat}, {where}");
            }
        }

        private void Pick(ScenarioProbe p, TeaP3AlexanderPrime fight, SimCharacter target)
        {
            if (!ReferenceEquals(target, p.Member(OffTank))) margins.Problems.Add($"Super Jump picked another seat than the off tank ({where})");
            var bruteJustice = Stage.Flat(fight.BruteJustice.Position());
            var next = PerRole.All.Where(seat => seat != OffTank).Max(seat => Vector2.Distance(At(p, seat), bruteJustice));
            margins.AtLeast(TheOffTankFarthest, Vector2.Distance(At(p, OffTank), bruteJustice) - next, where);
        }
    }

    // Degrees between the line from `from` through `toward` and `from` to `at`.
    private static float OffTheLine(Vector2 from, Vector2 toward, Vector2 at)
    {
        var a = Vector2.Normalize(toward - from);
        var b = at - from;
        if (b.LengthSquared() < 1e-6f) return 0f;
        return float.RadiansToDegrees(MathF.Acos(Math.Clamp(Vector2.Dot(a, Vector2.Normalize(b)), -1f, 1f)));
    }

    private static Vector2 At(ScenarioProbe p, PartyRole seat) => Stage.Flat(p.Member(seat)!.Position);

    // Run i puts the orbs on the (i mod 70)-th four seats, its order turned by i / 70, on his north side for the first 70
    // and his south for the next, Sacrament on spot i mod 8 and the player's seat (i + i / 8) mod 8.
    [Test]
    public void KeepsItsMarginsOnEveryFourOrbHoldersBothSidesAndEverySacramentSpotWithEachSeatThePlayers()
    {
        var fours = Fours().ToList();
        var margins = new Margins();
        var runs = 2 * fours.Count * Seeds;
        for (var i = 0; i < runs; i++)
        {
            var four = fours[i % fours.Count];
            var turn = i / fours.Count % 4;
            var holders = four.Skip(turn).Concat(four.Take(turn)).ToList();
            var north = i / fours.Count % 2 == 0;
            var spot = i % 8;
            var player = PerRole.All[(i + i / 8) % 8];
            var seed = Random.Shared.Next();
            var where = $"orbs {string.Join(" ", holders)}, {(north ? "north" : "south")}, Sacrament {spot}, player {player}, seed {seed}";
            var measure = new Measure(margins, where);
            var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), 0, seed, new ScenarioRunOptions
            {
                PlayerRole = player,
                WriteArtifactsOnFailure = false,
                Overrides = o =>
                {
                    var overrides = (TeaP3AlexanderPrimeStateOverrides)o;
                    overrides.Parts = (Inception, Inception);
                    overrides.AlexanderPrimeForInception = north ? TeaP3InceptionSide.North : TeaP3InceptionSide.South;
                    overrides.OrbHoldersPin = holders;
                    overrides.SacramentSpotPin = spot;
                },
                Probe = measure.See,
            });
            if (!run.Passed) margins.Problems.Add($"{run} ({where})");
        }

        margins.Print($"{runs} runs:");
        margins.AssertHeld();
    }

    private static IEnumerable<PartyRole[]> Fours()
    {
        var all = PerRole.All;
        for (var a = 0; a < 8; a++)
            for (var b = a + 1; b < 8; b++)
                for (var c = b + 1; c < 8; c++)
                    for (var d = c + 1; d < 8; d++)
                        yield return [all[a], all[b], all[c], all[d]];
    }
}
