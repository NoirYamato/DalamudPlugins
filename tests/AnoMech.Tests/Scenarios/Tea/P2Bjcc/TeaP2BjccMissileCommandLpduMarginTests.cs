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
using Margins = AnoMech.Tests.TeaP2BjccChakramsLpduMarginTests.Margins;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Missile Command part's sunny day only proves nobody dies. These runs measure by how much, from a start at Missile
// Command on every roll the part can give the strat (the four axes the first water left the bosses by, the Nisi on either
// group, the ice on either tank, the Enumeration markers on any two damage dealers; the first water's healer, the first
// lightning and whom the first water moved to changing from one roll to the next), the player's seat by turns, driven as
// a bot: how near two who must not meet come (a touch hands a Nisi on), how far everyone keeps from the missiles, the
// minefield, the sludge, the mines and their blasts, the Ice Missile, the ice and the tornado, how the Enumerations are
// held, when the second pass is made and the mines go off, where everyone stands for the second water and lightning, and
// how the planner orders the bots.
//
// The floors come from the strat's spots and the fight's rules, not from what these runs measure: each is the least the
// spots give with every bot anywhere in its jitter (0.15 y on the baits, the trios, the tanks' spots and beside the main
// tank, 0.3 y on the waits and the end spots), less a frame's walk (0.11 y) and a little room; where a seat may be
// walking, the planner's own bound: two who must not meet are held to the touch and half a yalm, below the planner's
// 2 y, and a walk to the planner's margins round a hazard (the tornado's 8.15 y, a live mine's 8.5). A run that falls
// under one has a bot off its spot, late to it, or a walk the planner let through.
public class TeaP2BjccMissileCommandLpduMarginTests
{
    private static int Seeds => Math.Max(1, TestContext.Parameters.Get("MarginSeeds", 1));

    private const float Rim = 20f;
    private const float AMissileReaches = 5f;
    private const float TheIceMissileReaches = 6f;
    private const float AnEnumerationReaches = 5f;
    private const float TornadoReach = 7.6f;
    private const float AMineGoesOffWithin = 5f;
    private const float AMinesBlastReaches = 8f;
    private const float TheSludgeHolds = 5f;
    private const float TheSmallPuddleFreezesWithin = 10f;
    private const float AStackReaches = 8f;
    private const float TheOffTanksHoldPointIsOut = 5.5f;

    private const string NoTwoWhoMustNotMeet = "Two who must not meet, every frame, a pair aside while it passes (y)";
    private const string PairsApart = "Each pair apart once its first-pass copy has run out, every frame from 19.7 (y)";
    private const string LeadAtTheMissiles = "The farthest two from Brute Justice over the third as the missiles are read, 6.115 (y)";
    private const string LeadAtTheMinefield = "The farthest two from Brute Justice over the third as the minefield is read, 8.08 (y)";
    private const string PastAMissile = "Every seat past a missile's 5 as decided, 8.86 (y)";
    private const string PastAMinefield = "Every seat past a minefield's 5 as decided, 10.87 (y)";
    private const string EnumerationCount = "Each Enumeration's count, 13.2";
    private const string EnumerationInside = "Each Enumeration's farthest member inside its 5 (y)";
    private const string EnumerationOutsider = "Each Enumeration's nearest outsider past its 5 (y)";
    private const string PastTheIceMissile = "Every other seat past the Ice Missile's 6, 13.2 (y)";
    private const string TheDropPastTheTornado = "The ice drop past the tornado's reach, 13.2 (y)";
    private const string TheDropWithinItsFreeze = "The tornado's centre inside the small puddle's freeze reach, 13.2 (y)";
    private const string PastTheTornado = "Every seat past the tornado's reach, every frame from its first check less 0.3 s until frozen (y)";
    private const string PastABlast = "Every other seat past a mine's 8 as it goes off (y)";
    private const string ThePhysicalRangedPastABlast = "R1 past a live mine's 8, every frame from 11.17 (y)";
    private const string PastALiveMine = "Every seat but the off tank past a live mine's 5, every frame from 11.17 (y)";
    private const string IntoAMineFromItsHoldPoint = "The off tank into a mine's 5 after reaching 5.6 y of it (s)";
    private const string PastTheSludge = "Every seat past a standing sludge's 5, every frame (y)";
    private const string PastTheIce = "Every seat past the standing ice's radius, every frame, the ice tank aside to 16.0 (y)";
    private const string InsideTheRim = "Every seat inside the rim, every frame (y)";
    private const string TheLatestCopy = "The second pass's latest copy (s)";
    private const string TheLatestMine = "The later mine going off (s)";
    private const string OffItsEndSpot = "Each seat off its spot for the second water and lightning, 22.8 (y)";
    private const string WaterMembers = "The second water: seats within 8 y of its carrier, 22.8 (count)";
    private const string WaterFarthest = "The second water: its farthest member from its carrier, 22.8 (y)";
    private const string WaterNearestOutsider = "The second water: its nearest other seat from its carrier, 22.8 (y)";
    private const string LightningBeside = "The second lightning: the first water's healer from the main tank, 22.8 (y)";
    private const string LightningNearestThird = "The second lightning: the nearest third seat from the main tank, 22.8 (y)";
    private const string LatestDeparture = "The planner's latest deferred departure (s)";
    private const string HelpersBusy = "Helpers busy at once (count)";

    private static readonly (string Check, float AtLeast)[] Floors =
    [
        (NoTwoWhoMustNotMeet, 1.5f),
        (PairsApart, 2.0f),
        (LeadAtTheMissiles, 11.4f),
        (LeadAtTheMinefield, 4.9f),
        (PastAMissile, 1.3f),
        (PastAMinefield, 1.2f),
        (EnumerationCount, 3f),
        (EnumerationInside, 1.3f),
        (EnumerationOutsider, 1.5f),
        (PastTheIceMissile, 2.0f),
        (TheDropPastTheTornado, 1.1f),
        (TheDropWithinItsFreeze, 1.1f),
        (PastTheTornado, 0.35f),
        (PastABlast, 0.65f),
        (ThePhysicalRangedPastABlast, 0.65f),
        (PastALiveMine, 3.3f),
        (PastTheSludge, 0.9f),
        (PastTheIce, 1.0f),
        (InsideTheRim, 1.8f),
        (WaterMembers, 3f),
        (WaterNearestOutsider, 10.4f),
        (LightningNearestThird, 10.6f),
    ];

    private static readonly (string Check, float AtMost)[] Ceilings =
    [
        (EnumerationCount, 3f),
        (IntoAMineFromItsHoldPoint, 0.4f),
        (TheLatestCopy, 17.8f),
        (TheLatestMine, 15.9f),
        (OffItsEndSpot, 0.5f),
        (WaterMembers, 3f),
        (WaterFarthest, 5.35f),
        (LightningBeside, 4.85f),
        (HelpersBusy, 4f),
    ];

    private static readonly (PartyRole First, PartyRole Second)[] Pairs =
        [(MeleeDpsA, MeleeDpsB), (MeleeDpsA, PhysRangedDps), (MeleeDpsA, CasterDps), (MeleeDpsB, PhysRangedDps), (MeleeDpsB, CasterDps), (PhysRangedDps, CasterDps)];

    public sealed record Roll(TeaP2ChakramAxis Axis, bool NisiOnSupports, PartyRole IceOn, (PartyRole First, PartyRole Second) Pair, PartyRole Water,
        PartyRole Lightning, PartyRole WaterMovesTo)
    {
        internal Stage Stage => new()
        {
            First = MissileCommand,
            Last = MissileCommand,
            Axis = Axis,
            Nisi = NisiOnSupports
                ? [(MainTank, TeaP2NisiColour.Alpha), (OffTank, TeaP2NisiColour.Beta), (RegenHealer, TeaP2NisiColour.Delta), (ShieldHealer, TeaP2NisiColour.Gamma)]
                : [(MeleeDpsA, TeaP2NisiColour.Alpha), (MeleeDpsB, TeaP2NisiColour.Beta), (PhysRangedDps, TeaP2NisiColour.Gamma), (CasterDps, TeaP2NisiColour.Delta)],
            Water = Water,
            Lightning = Lightning,
            WaterMovesTo = Stage.Order(WaterMovesTo),
            IceOn = IceOn,
            Enumeration = Pair,
        };

        public override string ToString()
            => $"{Axis}, Nisi on the {(NisiOnSupports ? "supports" : "damage dealers")}, the ice on {IceOn}, Enumeration on {Pair.First} and {Pair.Second}, "
               + $"water {Water} moving to {WaterMovesTo}, lightning {Lightning}";
    }

    // Every roll the strat is given: each axis, group, ice tank and pair, the first water's and lightning's seats and
    // whom the water moved to changing from one to the next.
    internal static IReadOnlyList<Roll> Rolls()
    {
        var rolls = new List<Roll>();
        foreach (var axis in Enum.GetValues<TeaP2ChakramAxis>())
        foreach (var onSupports in new[] { true, false })
        foreach (var iceOn in new[] { MainTank, OffTank })
        foreach (var pair in Pairs)
        {
            var i = rolls.Count;
            rolls.Add(new Roll(axis, onSupports, iceOn, pair, i % 2 == 0 ? RegenHealer : ShieldHealer, TeaP2BjccPlan.DamageDealers[i / 2 % 4], PerRole.All[(3 * i + 1) % 8]));
        }
        return rolls;
    }

    // One run's measuring, called every frame.
    private sealed class Measure(Margins margins, Roll roll, string where)
    {
        private int helpersBusy;
        private readonly Dictionary<TeaP2Boss, (Vector3 At, float Facing, bool Held, bool Walking)> lastSeen = [];
        private readonly HashSet<PartyRole> carryTheirColour = [];
        private readonly HashSet<int> wentOff = [];
        private readonly Dictionary<int, float> theOffTankReachedItsHoldPoint = [];

        public void See(ScenarioProbe p)
        {
            var fight = Stage.Fight(p);
            var t = p.Time;
            helpersBusy = Math.Max(helpersBusy, Stage.HelpersBusy(p));
            var living = PerRole.All.Where(seat => p.Member(seat).IsAlive()).Select(seat => (Seat: seat, Member: p.Member(seat)!, At: Flat(p.Member(seat)!.Position))).ToList();
            foreach (var (seat, _, at) in living) margins.AtLeast(InsideTheRim, Rim - at.Length(), $"{seat} at {F(t)}, {where}");
            Holds(p, fight);
            NobodyMeetsWhomItMustNot(fight, living, t);
            if (t >= 19.7f)
                foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
                    if (Member(living, damageDealer) is { } dealer && Member(living, TeaP2BjccPlan.PassPartner(damageDealer)) is { } partner)
                        margins.AtLeast(PairsApart, Vector2.Distance(Flat(dealer.Position), Flat(partner.Position)), $"{damageDealer} at {F(t)}, {where}");

            foreach (var tornado in fight.Tornadoes)
            {
                if (tornado.Tethered is { } tethered) margins.Problems.Add($"the tornado tethered {Seat(tethered)} at {F(t)} ({where})");
                if (tornado.Gone || tornado.Frozen || t < tornado.FirstChecksAt - 0.3f) continue;
                foreach (var (seat, _, at) in living)
                    margins.AtLeast(PastTheTornado, Vector2.Distance(at, Flat(tornado.Centre)) - TornadoReach, $"{seat} at {F(t)}, {where}");
            }

            if (p.Crossed(6.12f)) TheFarthestTwo(fight, living, LeadAtTheMissiles);
            if (p.Crossed(8.09f)) TheFarthestTwo(fight, living, LeadAtTheMinefield);
            if (p.Crossed(8.86f)) PastTheCircles(fight.EarthMissileSpots, living, PastAMissile);
            if (p.Crossed(10.87f)) PastTheCircles(fight.MinefieldSpots, living, PastAMinefield);
            if (p.Crossed(13.2f)) TheEnumerationsAndTheIceMissile(fight, living);
            if (p.Crossed(15.55f) && (fight.Tornadoes.Count != 1 || !fight.Tornadoes[0].Frozen || fight.Gaol.StandsOn is null))
                margins.Problems.Add($"the tornado not frozen by the small puddle at 15.55 ({where})");
            if (p.Crossed(16.55f) && fight.Tornadoes.Any(tornado => !tornado.Gone)) margins.Problems.Add($"the tornado still standing at 16.55 ({where})");

            TheMines(fight, living, t);
            foreach (var sludge in fight.Sludge.Standing)
                foreach (var (seat, _, at) in living)
                    margins.AtLeast(PastTheSludge, Vector2.Distance(at, Flat(sludge)) - TheSludgeHolds, $"{seat} at {F(t)}, {where}");
            if (fight.Ice.LandedOn is { } ice && fight.Ice.Radius > 0f)
                foreach (var (seat, member, at) in living)
                {
                    if (ReferenceEquals(member, fight.IceTank) && t < 16.0f) continue;
                    margins.AtLeast(PastTheIce, Vector2.Distance(at, Flat(ice)) - fight.Ice.Radius, $"{seat} at {F(t)}, {where}");
                }
            if (p.Crossed(22.8f)) TheSecondStacks(p, fight, living);
        }

        // Pass partners may meet while they pass, from Enumeration until they carry one colour.
        private void NobodyMeetsWhomItMustNot(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living, float t)
        {
            foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
                if (Member(living, damageDealer) is { } dealer && Member(living, TeaP2BjccPlan.PassPartner(damageDealer)) is { } partner
                    && fight.Nisi.Held(dealer) is { } colour && fight.Nisi.Held(partner) == colour)
                    carryTheirColour.Add(damageDealer);
            foreach (var (a, first, at) in living)
            foreach (var (b, second, other) in living.Where(other => other.Seat > a))
            {
                if (!fight.Nisi.MustNotMeet(first, second)) continue;
                var pair = TeaP2BjccPlan.DamageDealers.Contains(a) ? a : b;
                if (t >= 13.2f && TeaP2BjccPlan.PassPartner(pair) == (pair == a ? b : a) && !carryTheirColour.Contains(pair)) continue;
                margins.AtLeast(NoTwoWhoMustNotMeet, Vector2.Distance(at, other), $"{a} and {b} at {F(t)}, {where}");
            }
        }

        private void TheFarthestTwo(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living, string check)
        {
            var bruteJustice = Flat(fight.BruteJustice.Position());
            var farthest = living.OrderByDescending(each => Vector2.Distance(each.At, bruteJustice)).ToList();
            if (farthest.Count < 3 || farthest.Take(2).Any(each => each.Seat is not (OffTank or PhysRangedDps)))
            {
                margins.Problems.Add($"the farthest two from Brute Justice are {string.Join(" and ", farthest.Take(2).Select(each => each.Seat))} ({check}, {where})");
                return;
            }
            margins.AtLeast(check, Vector2.Distance(farthest[1].At, bruteJustice) - Vector2.Distance(farthest[2].At, bruteJustice), $"{farthest[2].Seat} third, {where}");
        }

        private void PastTheCircles(IReadOnlyList<Vector3> spots, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living, string check)
        {
            if (spots.Count != 2) margins.Problems.Add($"{spots.Count} circles for {check} ({where})");
            foreach (var spot in spots)
                foreach (var (seat, _, at) in living)
                    margins.AtLeast(check, Vector2.Distance(at, Flat(spot)) - AMissileReaches, $"{seat}, {where}");
        }

        private void TheEnumerationsAndTheIceMissile(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living)
        {
            if (fight.Enumerations.Marked.Count != 2) margins.Problems.Add($"{fight.Enumerations.Marked.Count} marked at 13.2 ({where})");
            foreach (var marked in fight.Enumerations.Marked)
            {
                var centre = Flat(marked.Position);
                var inIt = living.Where(each => Vector2.Distance(each.At, centre) <= AnEnumerationReaches).ToList();
                margins.Measured(EnumerationCount, inIt.Count, $"{Seat(marked)}'s, {where}");
                foreach (var (seat, member, at) in living)
                {
                    var apart = Vector2.Distance(at, centre);
                    if (apart <= AnEnumerationReaches) margins.AtLeast(EnumerationInside, AnEnumerationReaches - apart, $"{seat} in {Seat(marked)}'s, {where}");
                    else margins.AtLeast(EnumerationOutsider, apart - AnEnumerationReaches, $"{seat} out of {Seat(marked)}'s, {where}");
                }
            }
            if (fight.IceTank is not { } iceTank || fight.Tornadoes.Count != 1)
            {
                margins.Problems.Add($"no ice tank or tornado at 13.2 ({where})");
                return;
            }
            var drop = Flat(iceTank.Position);
            foreach (var (seat, member, at) in living.Where(each => !ReferenceEquals(each.Member, iceTank)))
                margins.AtLeast(PastTheIceMissile, Vector2.Distance(at, drop) - TheIceMissileReaches, $"{seat}, {where}");
            var fromTheTornado = Vector2.Distance(drop, Flat(fight.Tornadoes[0].Centre));
            margins.AtLeast(TheDropPastTheTornado, fromTheTornado - TornadoReach, where);
            margins.AtLeast(TheDropWithinItsFreeze, TheSmallPuddleFreezesWithin - fromTheTornado, where);
        }

        private void TheMines(TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living, float t)
        {
            var offTank = Member(living, OffTank);
            for (var index = 0; index < fight.Mines.Laid.Count; index++)
            {
                var mine = fight.Mines.Laid[index];
                var at = Flat(mine.At);
                if (mine.WentOffAt is null)
                {
                    foreach (var (seat, _, stands) in living.Where(each => each.Seat != OffTank))
                    {
                        margins.AtLeast(PastALiveMine, Vector2.Distance(stands, at) - AMineGoesOffWithin, $"{seat} at {F(t)}, {where}");
                        if (seat == PhysRangedDps) margins.AtLeast(ThePhysicalRangedPastABlast, Vector2.Distance(stands, at) - AMinesBlastReaches, $"at {F(t)}, {where}");
                    }
                    if (offTank is not null && !theOffTankReachedItsHoldPoint.ContainsKey(index) && Vector2.Distance(Flat(offTank.Position), at) <= TheOffTanksHoldPointIsOut + 0.1f)
                        theOffTankReachedItsHoldPoint[index] = t;
                    continue;
                }
                if (!wentOff.Add(index)) continue;
                foreach (var (seat, _, stands) in living.Where(each => each.Seat != OffTank))
                    margins.AtLeast(PastABlast, Vector2.Distance(stands, at) - AMinesBlastReaches, $"{seat} as the mine on ({at.X:F1},{at.Y:F1}) went off, {where}");
                margins.AtMost(TheLatestMine, mine.WentOffAt.Value, where);
                if (theOffTankReachedItsHoldPoint.TryGetValue(index, out var reached)) margins.AtMost(IntoAMineFromItsHoldPoint, mine.WentOffAt.Value - reached, where);
                else margins.Problems.Add($"the mine on ({at.X:F1},{at.Y:F1}) went off with the off tank never near it ({where})");
            }
        }

        // As the part ends: the second water on its carrier, on B, with its two others on their slots by side; the second
        // lightning on the main tank, at home, with the first water's healer 4.3 y beside it; the melee out of both.
        private void TheSecondStacks(ScenarioProbe p, TeaP2BruteJusticeAndCruiseChaser fight, List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living)
        {
            if (fight.Compressed.Carrier(TeaP2Element.Water) is not { } water || fight.Compressed.Carrier(TeaP2Element.Lightning) is not { } lightning)
            {
                margins.Problems.Add($"no carrier at 22.8 ({where})");
                return;
            }
            var mainTank = Flat(p.Member(MainTank)!.Position);
            var firstWater = roll.Water;
            var otherHealer = firstWater == RegenHealer ? ShieldHealer : RegenHealer;
            var carrier = Seat(water)!.Value;
            var spots = new Dictionary<PartyRole, Vector2>
            {
                [MainTank] = Stage.NorthWall, [OffTank] = Stage.OffTanksPassSpot, [MeleeDpsA] = Stage.MeleeOnesEnd, [MeleeDpsB] = Stage.MeleeTwosEnd,
                [firstWater] = BesideTheMainTank(mainTank), [carrier] = Stage.B,
            };
            if (otherHealer != carrier) spots[otherHealer] = Stage.WestSlot;
            if (carrier != PhysRangedDps) spots[PhysRangedDps] = Stage.EastSlot;
            if (carrier != CasterDps) spots[CasterDps] = carrier == otherHealer ? Stage.WestSlot : Stage.EastSlot;
            foreach (var (seat, _, at) in living)
                if (spots.TryGetValue(seat, out var spot)) margins.AtMost(OffItsEndSpot, Vector2.Distance(at, spot), $"{seat}, {where}");

            var waterAt = Flat(water.Position);
            var inTheWater = new[] { otherHealer, PhysRangedDps, CasterDps };
            margins.Measured(WaterMembers, living.Count(each => Vector2.Distance(each.At, waterAt) <= AStackReaches), where);
            foreach (var (seat, _, at) in living.Where(each => each.Seat != carrier))
                if (inTheWater.Contains(seat)) margins.AtMost(WaterFarthest, Vector2.Distance(at, waterAt), $"{seat}, {where}");
                else margins.AtLeast(WaterNearestOutsider, Vector2.Distance(at, waterAt), $"{seat}, {where}");
            var lightningAt = Flat(lightning.Position);
            foreach (var (seat, _, at) in living.Where(each => !ReferenceEquals(each.Member, lightning)))
                if (seat == firstWater) margins.AtMost(LightningBeside, Vector2.Distance(at, lightningAt), where);
                else margins.AtLeast(LightningNearestThird, Vector2.Distance(at, lightningAt), $"{seat}, {where}");
        }

        // 4.3 y east of the main tank, or west where that lies within 9 y of B or past r 18, pulled in to r 18.
        private static Vector2 BesideTheMainTank(Vector2 mainTank)
        {
            var east = mainTank + new Vector2(4.3f, 0f);
            var spot = Vector2.Distance(east, Stage.B) < 9f || east.Length() > 18f ? mainTank - new Vector2(4.3f, 0f) : east;
            return spot.Length() > 18f ? spot / spot.Length() * 18f : spot;
        }

        private static SimCharacter? Member(List<(PartyRole Seat, SimCharacter Member, Vector2 At)> living, PartyRole seat)
            => living.Where(each => each.Seat == seat).Select(each => each.Member).FirstOrDefault();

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
            if (fight.Mines.Laid.Count != 2 || fight.Mines.AnyLive) margins.Problems.Add($"{fight.Mines.Laid.Count} mines laid, live ones left ({where})");
            if (fight.Nisi.Passes.Count != 4) margins.Problems.Add($"{fight.Nisi.Passes.Count} copies in the second pass ({where})");
            foreach (var pass in fight.Nisi.Passes)
            {
                margins.AtMost(TheLatestCopy, pass.At, where);
                if (pass.At < 13.2f) margins.Problems.Add($"a copy at {F(pass.At)}, before Enumeration ({where})");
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
                margins.AtMost(LatestDeparture, move.Departs - move.At, $"{move.Seat} at {F(move.At)}, {where}");
                if (move.Shortfall > 0f) margins.Problems.Add($"{move.Seat}'s order at {F(move.At)} fell {F(move.Shortfall)} y short ({where})");
            }
            foreach (var seat in PerRole.All)
            {
                var given = traffic.Moves.Where(move => move.Seat == seat).ToList();
                for (var i = 1; i < given.Count; i++)
                {
                    var (before, next) = (given[i - 1], given[i]);
                    if (before.Kind is TrafficMoveKind.Follow || next.Kind is TrafficMoveKind.Follow or TrafficMoveKind.StepAside or TrafficMoveKind.StepBack) continue;
                    if (seat == PhysRangedDps && Vector2.Distance(before.Via[^1], Stage.PhysicalRangedsWait) <= 0.35f) continue;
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
                if (p.Crossed(22.85f)) measure.AtTheEnd(p, traffic);
            },
        });
        if (!run.Passed) margins.Problems.Add($"{run} ({where})");
        foreach (var warning in run.Warnings.Where(warning => warning.Contains("[P2 Missile Command]")).Distinct())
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
        margins.AssertHeld(Floors, Ceilings);
    }
}
