using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Margins = AnoMech.Tests.TeaP2BjccChakramsLpduMarginTests.Margins;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Verdict part's sunny day only proves nobody dies. These runs measure by how much, from a start at Verdict on every
// roll the part can give the strat (the Nisi on either group, the four axes and the ice on either tank, which put Brute
// Justice where Missile Command leaves him, the second water's carrier any of its three and the third's either of the
// other two; the first water's healer, the first lightning and the Final Judgments changing from one roll to the next),
// the player's seat by turns, driven as a bot: how near two who must not meet come (a touch hands a Nisi on), how the
// second and third stacks are shared, how far everyone keeps from the tornadoes while they check, Flarethrower's pick and
// burn, the shield's count, Cruise Chaser's park behind the gaol and the shadow, Gavel's colours, when the third pass and
// the line-up's joins are made, where everyone stands for Gavel, and how the planner orders the bots.
//
// The floors come from the strat's spots and the fight's rules, not from what these runs measure: each is the least the
// spots give with every bot anywhere in its jitter (0.15 y on the second lightning, the line, the drag and the bait, the
// melee beside Brute Justice, the third lightning's two and the line-up, 0.3 y on the waits and the other third stacks),
// less a frame's walk (0.11 y) and a little room; where a seat may be walking, the planner's own bound: two who must not
// meet are held to the touch and half a yalm, below the planner's 2 y, and a walk to the planner's 8.15 y round a
// tornado. A run that falls under one has a bot off its spot, late to it, or a walk the planner let through.
public class TeaP2BjccVerdictLpduMarginTests
{
    private static int Seeds => Math.Max(1, TestContext.Parameters.Get("MarginSeeds", 1));

    private const float Rim = 20f;
    private const float AStackReaches = 8f;
    private const float TornadoReach = 7.6f;
    private const float TornadoHitbox = 4f;
    private const float FlarethrowerHalfAngle = 45f;
    private const float ShieldFrontHalfAngle = 45f;
    private const float GelidGaolShadow = 2.88f;
    private static readonly Vector2 D = new(-13.8f, 0f);

    private const string MustNotMeetByTheSecondStacks = "Two who must not meet, 0 to 13.6 (y)";
    private const string MustNotMeetByTheShield = "Two who must not meet, 13.6 to 19.6 (y)";
    private const string MustNotMeetInTheThirdPass = "Two who must not meet, 19.6 to 26.8, a pair aside while it passes (y)";
    private const string MustNotMeetInTheThirdStacks = "Two who must not meet, 26.8 to 34.3 (y)";
    private const string MustNotMeetInTheLineUp = "Two who must not meet, 34.3 to 46.6, a pair aside while it joins (y)";
    private const string MustNotMeetToTheClearing = "Two who must not meet, 46.6 to 57.0, a pair aside while it joins (y)";
    private const string PairsApartFromTheGiversRunOut = "Each third-pass pair apart once its giver's own copy has run out (y)";
    private const string SecondWaterInside = "The second water: its farthest member inside its 8, 4.53 (y)";
    private const string SecondLightningInside = "The second lightning: the first water's healer inside its 8, 4.53 (y)";
    private const string SecondStacksOutsider = "The second stacks: the nearest other seat past either's 8, 4.53 (y)";
    private const string ThirdWaterInside = "The third water: its farthest member inside its 8, 34.26 (y)";
    private const string ThirdLightningInside = "The third lightning: the off tank inside its 8, 34.26 (y)";
    private const string ThirdStacksOutsider = "The third stacks: the nearest other seat past either's 8, 34.26 (y)";
    private const string ThirdWaterCount = "The third water: seats in it, 34.26 (count)";
    private const string PastTheSecondTornado = "Every seat past tornado 2's reach from its first check to its burn (y)";
    private const string PastTheThirdTornado = "Every seat past tornado 3's reach from its first check to its removal (y)";
    private const string TheBaitPastTheTornado = "The main tank's bait past tornado 2's reach, 9.3 or 11.0 (y)";
    private const string ThePick = "Flarethrower: the next closest past the main tank, 13.04 (y)";
    private const string TheBurn = "Flarethrower: tornado 2's hitbox inside the cone's reach, 13.70 (deg)";
    private const string ShieldInFront = "The shield: seats in front, 19.66 (count)";
    private const string ShieldThirdBest = "The shield: the third best inside its 45, 19.66 (deg)";
    private const string ParkedFromTheGaol = "Cruise Chaser from the gaol's centre as Propeller Wind's bar shows, 46.69 (y)";
    private const string PastTheGaolsCentre = "Every seat past the gaol's centre from Cruise Chaser, 52.39 (y)";
    private const string InsideTheRim = "Every seat inside the rim, every frame (y)";
    private const string ThirdPassCopy = "Each third-pass copy (s)";
    private const string LineUpCopy = "Each line-up copy (s)";
    private const string OffItsLineUpSpot = "Each seat off its line-up spot, 52.0 (y)";
    private const string LatestDeparture = "The planner's latest deferred departure (s)";
    private const string HelpersBusy = "Helpers busy at once (count)";

    private static readonly (string Check, float AtLeast)[] Floors =
    [
        (MustNotMeetByTheSecondStacks, 1.5f),
        (MustNotMeetByTheShield, 2.5f),
        (MustNotMeetInTheThirdPass, 1.5f),
        (MustNotMeetInTheThirdStacks, 3.9f),
        (MustNotMeetInTheLineUp, 1.5f),
        (MustNotMeetToTheClearing, 1.5f),
        (PairsApartFromTheGiversRunOut, 3.9f),
        (SecondWaterInside, 2.8f),
        (SecondLightningInside, 3.2f),
        (SecondStacksOutsider, 2.6f),
        (ThirdWaterInside, 1.3f),
        (ThirdLightningInside, 3.1f),
        (ThirdStacksOutsider, 6.2f),
        (ThirdWaterCount, 4f),
        (PastTheSecondTornado, 0.9f),
        (PastTheThirdTornado, 4.2f),
        (TheBaitPastTheTornado, 0.9f),
        (ThePick, 1.6f),
        (TheBurn, 54f),
        (ShieldInFront, 5f),
        (ShieldThirdBest, 17f),
        (PastTheGaolsCentre, 3.9f),
        (InsideTheRim, 1.0f),
        (ThirdPassCopy, 20.0f),
    ];

    private static readonly (string Check, float AtMost)[] Ceilings =
    [
        (ThirdWaterCount, 4f),
        (ParkedFromTheGaol, 2.6f),
        (ThirdPassCopy, 23.5f),
        (LineUpCopy, 49.5f),
        (OffItsLineUpSpot, 0.5f),
        (HelpersBusy, 2f),
    ];

    // Eight Final Judgments: the split strat board's first, and seven more that turn each group's colours round, the
    // damage dealers' by one more from the fifth on, so each seat is judged each colour twice and each support shares its
    // colour with each damage dealer.
    internal static readonly IReadOnlyList<IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)>> Judgments = TheJudgments();

    private static IReadOnlyList<IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)>> TheJudgments()
    {
        TeaP2NisiColour[] round = [TeaP2NisiColour.Alpha, TeaP2NisiColour.Delta, TeaP2NisiColour.Gamma, TeaP2NisiColour.Beta];
        int[] dealers = [1, 3, 2, 0];
        var judgments = new List<IReadOnlyList<(PartyRole, TeaP2NisiColour)>>();
        for (var k = 0; k < 8; k++)
        {
            var supports = TeaP2BjccState.Supports.Select((seat, i) => (seat, round[(i + k) % 4]));
            var damageDealers = TeaP2BjccState.DamageDealers.Select((seat, i) => (seat, round[(dealers[i] + k + k / 4) % 4]));
            judgments.Add([.. supports, .. damageDealers]);
        }
        return judgments;
    }

    public sealed record Roll(bool NisiOnSupports, TeaP2ChakramAxis Axis, PartyRole IceOn, PartyRole FirstWater, PartyRole Lightning, PartyRole SecondWater,
        PartyRole ThirdWater, int Judgment)
    {
        internal IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> Verdict => Judgments[Judgment];

        internal Stage Stage => StageTo(TeaP2BjccPart.Verdict);

        // The roll's pins for a run from Verdict on through `last`.
        internal Stage StageTo(TeaP2BjccPart last, bool godMode = false) => new()
        {
            First = TeaP2BjccPart.Verdict,
            Last = last,
            GodMode = godMode,
            Axis = Axis,
            Nisi = NisiOnSupports
                ? [(MainTank, TeaP2NisiColour.Alpha), (OffTank, TeaP2NisiColour.Beta), (RegenHealer, TeaP2NisiColour.Delta), (ShieldHealer, TeaP2NisiColour.Gamma)]
                : [(MeleeDpsA, TeaP2NisiColour.Alpha), (MeleeDpsB, TeaP2NisiColour.Beta), (PhysRangedDps, TeaP2NisiColour.Gamma), (CasterDps, TeaP2NisiColour.Delta)],
            Water = FirstWater,
            Lightning = Lightning,
            WaterMovesTo = Stage.Order(SecondWater),
            IceOn = IceOn,
            Verdict = Verdict,
            SecondWaterMovesTo = Stage.Order(ThirdWater),
        };

        public PartyRole OtherHealer => FirstWater == RegenHealer ? ShieldHealer : RegenHealer;

        // The second water's trio's seat that carries neither water.
        public PartyRole Fourth => new[] { OtherHealer, PhysRangedDps, CasterDps }.First(seat => seat != SecondWater && seat != ThirdWater);

        public IReadOnlyList<PartyRole> GroupA => NisiOnSupports ? TeaP2BjccState.Supports : TeaP2BjccState.DamageDealers;

        // Brute Justice stands within 12 y of where the second water's tornado rises on B: the main tank drags him away.
        public bool Drags => IceOn == OffTank && Axis is TeaP2ChakramAxis.NorthSouth or TeaP2ChakramAxis.SoutheastNorthwest;

        public TeaP2NisiColour JudgedOf(PartyRole seat) => Verdict.First(judged => judged.Seat == seat).Colour;

        public override string ToString()
            => $"Nisi on the {(NisiOnSupports ? "supports" : "damage dealers")}, {Axis}, the ice on {IceOn}, water {FirstWater}, lightning {Lightning}, "
               + $"second water {SecondWater}, third {ThirdWater}, judgment {Judgment}";
    }

    // Every roll the strat is given: each group, axis, ice tank, second water's carrier and third's, the first water's
    // healer, the first lightning and the Final Judgments changing from one to the next.
    internal static IReadOnlyList<Roll> Rolls()
    {
        var rolls = new List<Roll>();
        foreach (var onSupports in new[] { true, false })
        foreach (var axis in Enum.GetValues<TeaP2ChakramAxis>())
        foreach (var iceOn in new[] { MainTank, OffTank })
        for (var second = 0; second < 3; second++)
        for (var third = 0; third < 2; third++)
        {
            var i = rolls.Count;
            var firstWater = i / 6 % 2 == 0 ? RegenHealer : ShieldHealer;
            PartyRole[] trio = [firstWater == RegenHealer ? ShieldHealer : RegenHealer, PhysRangedDps, CasterDps];
            var secondWater = trio[second];
            var thirdWater = trio.Where(seat => seat != secondWater).ElementAt(third);
            var lightning = TeaP2BjccPlan.DamageDealers.Where(seat => seat != secondWater).ElementAt(i % 3);
            rolls.Add(new Roll(onSupports, axis, iceOn, firstWater, lightning, secondWater, thirdWater, i % 8));
        }
        return rolls;
    }

    // One run's measuring, called every frame.
    private sealed class Measure(Margins margins, Roll roll, string where)
    {
        private int helpersBusy;
        private readonly Dictionary<TeaP2Boss, (Vector3 At, float Facing, bool Held, bool Walking)> lastSeen = [];
        private readonly HashSet<PartyRole> sharedForTheThirdPass = [];
        private readonly HashSet<PartyRole> sharedForTheLineUp = [];
        private readonly Dictionary<PartyRole, Vector2> standsAfterTheStandDown = [];
        private Vector2? baitTornado;

        public void See(ScenarioProbe p)
        {
            var fight = Stage.Fight(p);
            var t = p.Time;
            helpersBusy = Math.Max(helpersBusy, Stage.HelpersBusy(p));
            var living = PerRole.All.Where(seat => p.Member(seat).IsAlive()).Select(seat => (Seat: seat, Member: p.Member(seat)!, At: Flat(p.Member(seat)!.Position))).ToList();
            foreach (var (seat, _, at) in living) margins.AtLeast(InsideTheRim, Rim - at.Length(), $"{seat} at {F(t)}, {where}");
            Holds(fight, t);
            NobodyMeetsWhomItMustNot(fight, living, t);
            TheTornadoes(fight, living, t);

            if (p.Crossed(4.5f)) TheSecondStacks(fight, living);
            if (p.Crossed(roll.Drags ? 11.0f : 9.3f)) TheBait(fight, living);
            if (p.Crossed(13.04f)) ThePickAndItsMargin(fight, living);
            if (p.Crossed(13.75f)) TheBurnAndItsMargin(fight);
            if (p.Crossed(19.66f)) TheShield(fight, living);
            if (p.Crossed(34.23f)) TheThirdStacks(fight, living);
            if (p.Crossed(46.69f)) ThePark(fight);
            if (p.Crossed(52.0f)) TheLineUp(living);
            if (p.Crossed(52.39f)) TheShadow(fight, living);
            if (p.Crossed(54.51f))
                foreach (var (seat, member, _) in living.Where(each => fight.Nisi.MissesItsJudgment(each.Member)))
                    margins.Problems.Add($"{seat} without {roll.JudgedOf(seat)} as Gavel ends ({where})");
            if (p.Crossed(57.15f))
                foreach (var (seat, _, at) in living) standsAfterTheStandDown[seat] = at;
            if (p.Crossed(59.25f))
            {
                foreach (var (seat, _, at) in living)
                    if (standsAfterTheStandDown.TryGetValue(seat, out var stood) && Vector2.Distance(stood, at) > 0.05f)
                        margins.Problems.Add($"{seat} moved {F(Vector2.Distance(stood, at))} y after the planner stood down ({where})");
                foreach (var (seat, member, _) in living)
                    if (fight.Nisi.Held(member) is { } colour) margins.Problems.Add($"{seat} still holds {colour} at 59.25 ({where})");
            }
        }

        // A third-pass pair may meet until it shares the colour its group B member is judged, and a line-up pair until it
        // shares that colour again.
        private void NobodyMeetsWhomItMustNot(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living, float t)
        {
            foreach (var (a, first, at) in living)
            foreach (var (b, second, other) in living.Where(each => each.Seat > a))
            {
                if (!fight.Nisi.MustNotMeet(first, second)) continue;
                var aLineUpPair = roll.JudgedOf(a) == roll.JudgedOf(b) && roll.GroupA.Contains(a) != roll.GroupA.Contains(b);
                if (t is >= 19.6f and < 26.8f && ThirdPassPair(a, b) && !sharedForTheThirdPass.Contains(DamageDealerOf(a, b))) continue;
                if (t >= 34.3f && aLineUpPair && !sharedForTheLineUp.Contains(roll.GroupA.Contains(a) ? a : b)) continue;
                var check = t < 13.6f ? MustNotMeetByTheSecondStacks : t < 19.6f ? MustNotMeetByTheShield : t < 26.8f ? MustNotMeetInTheThirdPass
                    : t < 34.3f ? MustNotMeetInTheThirdStacks : t < 46.6f ? MustNotMeetInTheLineUp : MustNotMeetToTheClearing;
                if (t >= 57.0f) continue;
                margins.AtLeast(check, Vector2.Distance(at, other), $"{a} and {b} at {F(t)}, {where}");
            }
            foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
            {
                if (Partner(damageDealer) is not { } support || living.All(each => each.Seat != damageDealer) || living.All(each => each.Seat != support)) continue;
                var (dealer, partner) = (living.First(each => each.Seat == damageDealer), living.First(each => each.Seat == support));
                var colour = roll.GroupA.Contains(damageDealer) ? roll.JudgedOf(support) : roll.JudgedOf(damageDealer);
                if (t >= 19.6f && fight.Nisi.Held(dealer.Member) == colour && fight.Nisi.Held(partner.Member) == colour && sharedForTheThirdPass.Add(damageDealer))
                    margins.Measured(ThirdPassCopy, t, $"{damageDealer} and {support}, {where}");
                var giver = roll.GroupA.Contains(damageDealer) ? dealer : partner;
                if (sharedForTheThirdPass.Contains(damageDealer) && t < 34.3f && fight.Nisi.Held(giver.Member) is null)
                    margins.AtLeast(PairsApartFromTheGiversRunOut, Vector2.Distance(dealer.At, partner.At), $"{damageDealer} and {support} at {F(t)}, {where}");
            }
            if (t < 34.3f) return;
            foreach (var (seat, member, _) in living.Where(each => roll.GroupA.Contains(each.Seat)))
                if (!sharedForTheLineUp.Contains(seat) && fight.Nisi.Held(member) == roll.JudgedOf(seat))
                {
                    sharedForTheLineUp.Add(seat);
                    margins.Measured(LineUpCopy, t, $"{seat}, {where}");
                }
            foreach (var (seat, _, _) in living.Where(each => !roll.GroupA.Contains(each.Seat)))
                if (Carried(seat) is { } partnerSeat && sharedForTheLineUp.Contains(partnerSeat)) sharedForTheLineUp.Add(seat);
        }

        // Whom group B's seat of `seat`'s colour pairs with, from the other group.
        private PartyRole? Carried(PartyRole carrier)
            => PerRole.All.Where(seat => seat != carrier && roll.GroupA.Contains(seat) && roll.JudgedOf(seat) == roll.JudgedOf(carrier))
                          .Select(seat => (PartyRole?)seat).FirstOrDefault();

        // The support a damage dealer passes with in the third pass: the one judged its own colour while it holds none (group
        // A the supports), the one judged the colour it holds (group A the damage dealers).
        private PartyRole? Partner(PartyRole damageDealer)
        {
            var colour = roll.GroupA.Contains(damageDealer) ? FirstColour(damageDealer) : roll.JudgedOf(damageDealer);
            return roll.GroupA.Contains(damageDealer)
                ? TeaP2BjccState.Supports.Where(support => roll.JudgedOf(support) == colour).Select(support => (PartyRole?)support).FirstOrDefault()
                : TeaP2BjccState.Supports.Where(support => FirstColour(support) == colour).Select(support => (PartyRole?)support).FirstOrDefault();
        }

        private TeaP2NisiColour? FirstColour(PartyRole seat) => roll.Stage.Nisi.Where(nisi => nisi.Seat == seat).Select(nisi => (TeaP2NisiColour?)nisi.Colour).FirstOrDefault();

        private bool ThirdPassPair(PartyRole a, PartyRole b)
            => TeaP2BjccPlan.DamageDealers.Contains(a) ? Partner(a) == b : TeaP2BjccPlan.DamageDealers.Contains(b) && Partner(b) == a;

        private static PartyRole DamageDealerOf(PartyRole a, PartyRole b) => TeaP2BjccPlan.DamageDealers.Contains(a) ? a : b;

        private void TheTornadoes(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living, float t)
        {
            foreach (var tornado in fight.Tornadoes)
            {
                if (tornado.Tethered is { } tethered) margins.Problems.Add($"a tornado tethered {Seat(tethered)} at {F(t)} ({where})");
                if (tornado.Gone || tornado.Frozen || t < tornado.FirstChecksAt) continue;
                var check = tornado.FirstChecksAt < 30f ? PastTheSecondTornado : PastTheThirdTornado;
                foreach (var (seat, _, at) in living) margins.AtLeast(check, Vector2.Distance(at, Flat(tornado.Centre)) - TornadoReach, $"{seat} at {F(t)}, {where}");
            }
        }

        private void TheSecondStacks(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living)
        {
            if (fight.Compressed.Carrier(TeaP2Element.Water) is not { } water || fight.Compressed.Carrier(TeaP2Element.Lightning) is not { } lightning)
            {
                margins.Problems.Add($"no carrier at 4.53 ({where})");
                return;
            }
            var (waterAt, lightningAt) = (Flat(water.Position), Flat(lightning.Position));
            var inTheWater = new[] { roll.OtherHealer, PhysRangedDps, CasterDps };
            foreach (var (seat, member, at) in living)
            {
                if (ReferenceEquals(member, water) || ReferenceEquals(member, lightning)) continue;
                if (inTheWater.Contains(seat)) margins.AtLeast(SecondWaterInside, AStackReaches - Vector2.Distance(at, waterAt), $"{seat}, {where}");
                else if (seat == roll.FirstWater) margins.AtLeast(SecondLightningInside, AStackReaches - Vector2.Distance(at, lightningAt), where);
                else margins.AtLeast(SecondStacksOutsider, MathF.Min(Vector2.Distance(at, waterAt), Vector2.Distance(at, lightningAt)) - AStackReaches, $"{seat}, {where}");
            }
        }

        private void TheBait(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living)
        {
            if (fight.Tornadoes.LastOrDefault(tornado => !tornado.Gone) is not { } tornado || living.All(each => each.Seat != MainTank))
            {
                margins.Problems.Add($"no tornado or main tank for the bait ({where})");
                return;
            }
            baitTornado = Flat(tornado.Centre);
            margins.AtLeast(TheBaitPastTheTornado, Vector2.Distance(living.First(each => each.Seat == MainTank).At, baitTornado.Value) - TornadoReach, where);
        }

        private void ThePickAndItsMargin(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living)
        {
            var bruteJustice = Flat(fight.BruteJustice.Position());
            var nearest = living.OrderBy(each => Vector2.Distance(each.At, bruteJustice)).ToList();
            if (nearest.Count < 2 || nearest[0].Seat != MainTank)
            {
                margins.Problems.Add($"the closest to Brute Justice at 13.04 is {(nearest.Count > 0 ? nearest[0].Seat.ToString() : "nobody")} ({where})");
                return;
            }
            margins.AtLeast(ThePick, Vector2.Distance(nearest[1].At, bruteJustice) - Vector2.Distance(nearest[0].At, bruteJustice), $"{nearest[1].Seat} next, {where}");
        }

        private void TheBurnAndItsMargin(TeaP2BruteJusticeAndCruiseChaser fight)
        {
            if (fight.FlarethrowerShot is not { } shot || fight.Tornadoes.LastOrDefault(each => !each.Gone) is not { } tornado)
            {
                margins.Problems.Add($"no cone or no tornado 2 at 13.75 ({where})");
                return;
            }
            if (!tornado.Frozen) margins.Problems.Add($"tornado 2 not burnt at 13.75 ({where})");
            var from = Flat(shot.From.Position);
            var centre = Flat(tornado.Centre);
            var apart = Vector2.Distance(from, centre);
            var off = MathF.Abs(Degrees(BearingOf(shot.From.Rotation), Bearing(from, centre)));
            margins.AtLeast(TheBurn, FlarethrowerHalfAngle + MathF.Asin(MathF.Min(1f, TornadoHitbox / apart)) * 180f / MathF.PI - off, where);
        }

        private void TheShield(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living)
        {
            if (fight.Shield.Shield is not { } shield)
            {
                margins.Problems.Add($"no shield at 19.66 ({where})");
                return;
            }
            var from = shield.Placement();
            var facing = BearingOf(from.Rotation);
            var inside = living.Where(each => Vector2.Distance(each.At, Flat(from.Position)) >= 0.5f)
                               .Select(each => ShieldFrontHalfAngle - MathF.Abs(Degrees(facing, Bearing(Flat(from.Position), each.At))))
                               .Where(margin => margin >= 0f).OrderByDescending(margin => margin).ToList();
            margins.Measured(ShieldInFront, inside.Count, where);
            margins.AtLeast(ShieldThirdBest, inside.Count >= 3 ? inside[2] : -1f, where);
        }

        private void TheThirdStacks(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living)
        {
            if (fight.Compressed.Carrier(TeaP2Element.Water) is not { } water || fight.Compressed.Carrier(TeaP2Element.Lightning) is not { } lightning)
            {
                margins.Problems.Add($"no carrier at 34.26 ({where})");
                return;
            }
            var (waterAt, lightningAt) = (Flat(water.Position), Flat(lightning.Position));
            var inTheWater = new[] { MeleeDpsA, MeleeDpsB, roll.Fourth };
            margins.Measured(ThirdWaterCount, living.Count(each => Vector2.Distance(each.At, waterAt) <= AStackReaches), where);
            foreach (var (seat, member, at) in living)
            {
                if (ReferenceEquals(member, water) || ReferenceEquals(member, lightning)) continue;
                if (inTheWater.Contains(seat)) margins.AtLeast(ThirdWaterInside, AStackReaches - Vector2.Distance(at, waterAt), $"{seat}, {where}");
                else if (seat == OffTank) margins.AtLeast(ThirdLightningInside, AStackReaches - Vector2.Distance(at, lightningAt), where);
                else margins.AtLeast(ThirdStacksOutsider, MathF.Min(Vector2.Distance(at, waterAt), Vector2.Distance(at, lightningAt)) - AStackReaches, $"{seat}, {where}");
            }
        }

        private void ThePark(TeaP2BruteJusticeAndCruiseChaser fight)
        {
            if (fight.Gaol.StandsOn is not { } gaol)
            {
                margins.Problems.Add($"no gaol at 46.69 ({where})");
                return;
            }
            var cruiseChaser = Flat(fight.CruiseChaser.Position());
            margins.AtMost(ParkedFromTheGaol, Vector2.Distance(cruiseChaser, Flat(gaol)), where);
            if (cruiseChaser.X > Flat(gaol).X) margins.Problems.Add($"Cruise Chaser parked east of the gaol's centre, on {cruiseChaser} ({where})");
        }

        private void TheShadow(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living)
        {
            if (fight.Gaol.StandsOn is not { } gaol) return;
            var cruiseChaser = fight.CruiseChaser.Position();
            var fromTheGaol = Vector2.Distance(Flat(cruiseChaser), Flat(gaol));
            foreach (var (seat, member, at) in living)
            {
                if (!fight.Gaol.HiddenFrom(cruiseChaser, member.Position)) margins.Problems.Add($"{seat} seen by Cruise Chaser at 52.39 ({where})");
                margins.AtLeast(PastTheGaolsCentre, Vector2.Distance(Flat(cruiseChaser), at) - fromTheGaol, $"{seat}, {where}");
            }
            if (fromTheGaol > GelidGaolShadow) margins.Problems.Add($"Cruise Chaser {F(fromTheGaol)} y from the gaol's centre at 52.39 ({where})");
        }

        // Each carrier on its colour's place, each partner half a yalm north or south of its carrier.
        private void TheLineUp(List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living)
        {
            foreach (var (seat, _, at) in living)
            {
                var place = Stage.PlaceOf(roll.JudgedOf(seat));
                var off = roll.GroupA.Contains(seat) ? MathF.Abs(Vector2.Distance(at, place) - 0.5f) + MathF.Abs(at.X - place.X) : Vector2.Distance(at, place);
                margins.AtMost(OffItsLineUpSpot, off, $"{seat}, {where}");
            }
        }

        // Neither boss walks as a bar of its own starts, nor moves or turns while its cast holds it, but for Brute Justice's
        // own turn to Flarethrower's pick.
        private void Holds(TeaP2BruteJusticeAndCruiseChaser fight, float t)
        {
            foreach (var which in new[] { TeaP2Boss.BruteJustice, TeaP2Boss.CruiseChaser })
            {
                if (fight[which].Enemy is not { IsActive: true } boss) continue;
                var held = boss.AnimationLock;
                if (held && lastSeen.TryGetValue(which, out var last))
                {
                    if (!last.Held && boss.Casting.IsCasting && last.Walking)
                        margins.Problems.Add($"{which} walking as a bar of his starts at {F(t)} ({where})");
                    var turnsToThePick = which == TeaP2Boss.BruteJustice && t is >= 13.55f and <= 13.8f;
                    if (last.Held && (Vector3.Distance(last.At, boss.Position) > 1e-3f || MathF.Abs(last.Facing - boss.Rotation) > 1e-3f && !turnsToThePick))
                        margins.Problems.Add($"{which} moved or turned inside a hold at {F(t)} ({where})");
                }
                lastSeen[which] = (boss.Position, boss.Rotation, held, boss.MoveDestination is not null);
            }
        }

        public void AtTheEnd(ContactTraffic? traffic)
        {
            margins.Measured(HelpersBusy, helpersBusy, where);
            if (traffic is null)
            {
                margins.Problems.Add($"no planner ({where})");
                return;
            }
            foreach (var move in traffic.Moves.Where(move => move.Kind == TrafficMoveKind.Order))
                margins.AtMost(LatestDeparture, move.Departs - move.At, $"{move.Seat} at {F(move.At)}, {where}");
            foreach (var seat in PerRole.All)
            {
                var given = traffic.Moves.Where(move => move.Seat == seat).ToList();
                for (var i = 1; i < given.Count; i++)
                {
                    var (before, next) = (given[i - 1], given[i]);
                    if (before.Kind is TrafficMoveKind.Follow || next.Kind is TrafficMoveKind.Follow or TrafficMoveKind.StepAside or TrafficMoveKind.StepBack) continue;
                    var theSameOrderPlannedAgain = before.Via.Count > 0 && next.Via.Count > 0 && Vector2.Distance(before.Via[^1], next.Via[^1]) < 0.01f;
                    if (next.At < before.Arrives - 0.02f && !theSameOrderPlannedAgain)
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
            },
        });
        measure.AtTheEnd(traffic);
        if (!run.Passed) margins.Problems.Add($"{run} ({where})");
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
        margins.AssertHeld(Floors, Ceilings);
    }
}
