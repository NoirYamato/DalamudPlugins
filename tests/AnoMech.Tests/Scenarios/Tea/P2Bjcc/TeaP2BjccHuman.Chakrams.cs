using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// When it comes back in from the edge: once the chakrams have gone off, as its chat line tells it; as Optical Sight's bar
// ends on screen, the guides' cue; to 6 y from the centre on its clock bearing by 28.5, ahead of Optical Sight; never.
public enum TeaP2HumanComesBack { OnceTheChakramsHaveGoneOff, AsOpticalSightsBarEnds, SixYalmsOutBeforeOpticalSightEnds, Never }

// How the north-south M2 crosses the main tank and M1: by the middle and round the north, as the strat does, or straight
// out through their clock spots, or straight back across them as the chakrams go off.
public enum TeaP2HumanM2Crosses { AsTheStratDoes, StraightOut, StraightBackIn }

// The off tank's step out of Spin Crusher: to his east side as the bar shows, a second and a half after it, never, or to
// his west side.
public enum TeaP2HumanStepsOut { AsTheBarShows, ASecondAndAHalfLate, Never, ToHisWestSide }

// How it leaves the water as it goes off: along its own bearing, as the strat does (the carrier once the tornado has
// risen under it), toward the middle, never, or, its carrier, at once along its exit or toward the middle; or, one of
// its members but the other healer, to stand 1.5 y short of the other healer's exit, on that healer's way there.
public enum TeaP2HumanLeavesTheWater { AlongItsBearing, TowardTheMiddle, Never, AtOnceAlongItsExit, AtOnceTowardTheMiddle, BesideTheOtherHealersExit }

internal sealed partial record TeaP2BjccHumanPlay
{
    // A tank that stays beside its boss as he lands and takes the clock with the others, so its boss stays off the centre.
    public bool StaysBesideItsBoss { get; init; }

    // It leaves the clock for its spot at the edge as the chakrams appear, 2 s before their bars; or this long after their
    // bars show, as a player finishing a cast does.
    public bool LeavesForTheEdgeAsTheChakramsAppear { get; init; }
    public float LeavesForTheEdgeAfterTheBarsBy { get; init; }

    // Once the chakrams have gone off, it comes back this long after their hit.
    public float ComesBackAfterTheChakramsHitBy { get; init; }

    // It goes out on its own clock bearing instead of to its spot at the edge.
    public bool GoesOutOnItsClockBearing { get; init; }

    // It stands this much inside its spot at the edge.
    public float StandsInsideItsSpotAtTheEdgeBy { get; init; }

    public TeaP2HumanComesBack ComesBack { get; init; }

    public TeaP2HumanM2Crosses M2Crosses { get; init; }

    // A damage dealer's pass: at this time on the run's clock instead of after Photon; onto this support instead of its
    // partner; from its spot for the split, gone to as every pair goes at the latest; never, going to that spot then.
    public float? PassesAt { get; init; }
    public PartyRole? PassesOnto { get; init; }
    public bool PassesFromItsSplitSpot { get; init; }
    public bool NeverPasses { get; init; }

    // A damage dealer that passes late comes at its partner from the side away from the lightning, and walks straight
    // back off to its own spot.
    public bool ComesAtItsPartnerFromAwayFromTheLightning { get; init; }

    // A support leaves for its spot for the split as the pass begins, before its partner has come; or stands this far
    // out from its clock spot for the pass, or in from it where negative.
    public bool LeavesForItsSplitSpotBeforeItsPass { get; init; }
    public float StandsOffItsClockSpotForThePassBy { get; init; }

    // A support walks into this seat, of another pair, at this time on the run's clock, after its pass and its split.
    public (PartyRole Seat, float At)? WalksInto { get; init; }

    // Where the main tank stands at the north wall; null: its spot.
    public Vector2? MainTankStandsAt { get; init; }

    // The off tank baits Spin Crusher from Cruise Chaser's bearing here, 5.5 y from him, in place of due south of him,
    // and steps to his south as the bar shows.
    public float? OffTankBaitsSpinCrusherOnBearing { get; init; }
    public TeaP2HumanStepsOut StepsOut { get; init; }
    public bool PressesArmsLengthForSpinCrusher { get; init; }

    // The lightning's carrier walks straight to its spot, through whoever stands, or stands this far from the main tank
    // along the edge instead of 5 y.
    public bool TakesTheLightningStraight { get; init; }
    public float? StandsFromTheMainTankWithTheLightningBy { get; init; }

    // A melee without the lightning stands 2 y inward of the main tank at the north wall, in the lightning.
    public bool StandsWithTheMainTankAndTheLightning { get; init; }

    // A melee without the lightning stands at the edge of Brute Justice's target circle where he will rest, by the compass
    // point its line names (M1 south-east of him and M2 south-west, or, where he rests just east of the main tank's walk
    // north, M1 south-south-east and M2 due east), in place of the strat's spot 5.3 y out; or on this bearing from him,
    // half a yalm outside that edge.
    public bool StandsWhereItsLineNamesIt { get; init; }
    public float? StandsOnBruteJusticesBearing { get; init; }

    // The other healer leaves the water a second before it goes off; the water's carrier takes it here instead of D.
    public bool LeavesTheWaterBeforeItGoesOff { get; init; }
    public Vector2? TakesTheWaterTo { get; init; }

    // A melee without the lightning takes its spot for the split in the first water, 4.3 y from D on 50, and leaves it 9 y
    // out along that bearing as it goes off.
    public bool StandsInTheFirstWater { get; init; }

    public TeaP2HumanLeavesTheWater LeavesTheWater { get; init; }
}

// The Chakrams part from its start, the human in the middle as Limit Cut leaves it. What it sees: J Kick land, its boss
// on the centre, the chakrams appear with the debuffs and the line naming its spot at the edge, their bars in the enemy
// list, Optical Sight's bar, the chakrams go off, Photon's hits, the colours in the party list, Spin Crusher's bar, the
// stacks go off and the tornado rise, and where everyone and both bosses stand. As J Kick lands a tank crosses the middle
// and takes the clock once its boss stands on the centre; the others take the clock 4 s after J Kick. As the bars show
// each goes to its spot at the edge (the north-south M2 by the middle), and once the chakrams have gone off back to the
// clock (that M2 round the north once the main tank and M1 stand on their clock spots, sprinting). A quarter second after
// Photon's hits a damage dealer walks onto its partner, the support counter-clockwise of it; a support stands. Once the
// two carry one colour each goes to its spot for the split; a ranged lightning carrier by the lane outside the melee. A
// tenth after Spin Crusher's bar shows the off tank steps to his east side. A tenth after the stacks go off the water's
// members leave it along their bearings, and its carrier once the tornado has risen under it, sprinting.
//
// A yalm toward a rule's edge: on the clock toward its clockwise neighbour, and coming back a support toward its other
// neighbour; at the edge a yalm inward and a yalm along the wall toward the nearer lane; the main tank toward Brute
// Justice at the north wall; the lightning's carrier away from the main tank, a melee toward the lightning, the water's
// members away from its carrier; the off tank's step toward his facing; out of the water 0.4 y short of its spot, the
// tornado's reach 1 y past it at its first check.
internal sealed partial class TeaP2BjccHuman
{
    private const string JKick = "J Kick", ChakramsAppear = "chakrams appear", ChakramBars = "chakram bars", OpticalSightBar = "optical sight bar",
        ChakramsHit = "chakrams hit", PhotonHits = "photon hits", SpinCrusherBar = "spin crusher bar", StacksGoOff = "stacks go off",
        TornadoRises = "tornado rises";
    private const string ItsBossOnTheCentre = "its boss on the centre", TheMainTankAndM1Back = "the main tank and M1 back",
        ItsPairCarriesOneColour = "its pair carries one colour";

    // The strat's beats from the cues: the clock 4 s after J Kick, the pass a quarter second after Photon's hits, the
    // off tank's step and the water's exits a tenth after theirs.
    private const float TakesTheClockAfterJKick = 4f, PassesAfterPhotonsHits = 0.24f, StepsOutAfterTheBar = 0.1f, LeavesTheWaterAfterIt = 0.1f;
    // Optical Sight's bar on screen: the sheet's 2 s less the 0.3 s by which it ends early.
    private const float OpticalSightsBarShows = 1.7f;
    private const float ComesSixYalmsOutAt = 28.5f, SixYalmsOut = 6f;
    private const float AnEveryPairGoesAt = 48f;
    private const float ASupportLeavesEarlyAt = 39f;
    private const float StepsOutASecondAndAHalfLate = 1.5f;
    private const float PressesArmsLengthAfterTheBar = 0.5f;
    private const float LeavesTheWaterBeforeItGoesOffBy = 1f;
    private const float BackOnItsClockSpotWithin = 1f, ItsBossOnTheCentreWithin = 1f;
    private const float ComesAtItsPartnerFromBy = 2f;
    private const float WithTheMainTankInwardBy = 2f;
    private const float OutOfTheWaterShortBy = 0.4f;

    private static readonly Vector2 TheNorthSouthM2GoesOutBy = new(1f, 1f);
    private static readonly Vector2 TheNorthSouthM2ComesBackBy = new(-3.5f, -7.5f);

    private bool theWaterIsOnIt, theLightningIsOnIt;
    private bool pressedForSpinCrusher;
    private PartyRole? passesWith;

    // Whether the run gave it the first water or lightning, as it saw the debuffs.
    public bool CarriedTheWater => theWaterIsOnIt;
    public bool CarriedTheLightning => theLightningIsOnIt;

    // The seat it passes its colour with, from the pass's start until the two carry one colour.
    private PartyRole? PassesWith => passesWith;

    private static IEnumerable<((string Kind, uint ActionId) Row, string Cue)> ChakramsCues() =>
    [
        (("ability", P2ActionId.JKick), JKick),
        (("spawn", P2BNpcBaseId.SteamChakram), ChakramsAppear),
        (("cast", P2ActionId.EyeOfTheChakram), ChakramBars),
        (("cast", P2ActionId.OpticalSight), OpticalSightBar),
        (("ability", P2ActionId.EyeOfTheChakram), ChakramsHit),
        (("ability", P2ActionId.PhotonHit), PhotonHits),
        (("cast", P2ActionId.SpinCrusher), SpinCrusherBar),
        (("ability", P2ActionId.CrashingWave), StacksGoOff),
        (("spawn", P1BNpcBaseId.LiquidRage), TornadoRises),
    ];

    private bool IsADamageDealer => TeaP2BjccPlan.DamageDealers.Contains(seat);

    private IEnumerable<Leg> ThroughTheChakrams()
    {
        if (seat.IsTank() && !play.StaysBesideItsBoss)
        {
            yield return new(JKick, 0f, _ => Stage.AcrossTheMiddle[seat]);
            yield return new(ItsBossOnTheCentre, 0f, _ => Stage.Clock[seat], TowardItsClockwiseNeighbour);
        }
        else yield return new(JKick, TakesTheClockAfterJKick, _ => Stage.Clock[seat], TowardItsClockwiseNeighbour);

        foreach (var leg in ToTheEdgeAndBack()) yield return leg;
        foreach (var leg in ThePassAndTheSplit()) yield return leg;
        foreach (var leg in OutOfTheWater()) yield return leg;
    }

    // -- The chakrams --

    private IEnumerable<Leg> ToTheEdgeAndBack()
    {
        var straightOut = seat == MeleeDpsB && play.M2Crosses == TeaP2HumanM2Crosses.StraightOut;
        yield return new(play.LeavesForTheEdgeAsTheChakramsAppear ? ChakramsAppear : ChakramBars, play.LeavesForTheEdgeAfterTheBarsBy, ItsSpotAtTheEdge,
            TowardItsEdgeAtTheEdge)
        {
            Via = p => !straightOut && IsTheNorthSouthM2(p) ? [TheNorthSouthM2GoesOutBy] : [],
            WalksThrough = straightOut,
        };
        var straightBack = seat == MeleeDpsB && play.M2Crosses == TeaP2HumanM2Crosses.StraightBackIn;
        Func<ScenarioProbe, Vector2?> backIn = p => !straightBack && IsTheNorthSouthM2(p) ? null : Stage.Clock[seat];
        switch (play.ComesBack)
        {
            case TeaP2HumanComesBack.OnceTheChakramsHaveGoneOff:
                yield return new(ChakramsHit, play.ComesBackAfterTheChakramsHitBy, backIn, TowardItsNeighbourComingBack) { WalksThrough = straightBack };
                break;
            case TeaP2HumanComesBack.AsOpticalSightsBarEnds:
                yield return new(OpticalSightBar, OpticalSightsBarShows, backIn, TowardItsNeighbourComingBack);
                break;
            case TeaP2HumanComesBack.SixYalmsOutBeforeOpticalSightEnds:
                yield return new(Start, ComesSixYalmsOutAt, _ => Off(Vector2.Zero, SixYalmsOut, Stage.ClockBearing[seat]));
                yield return new(ChakramsHit, 0f, _ => Stage.Clock[seat]);
                break;
        }
        if (seat == MeleeDpsB && play.ComesBack != TeaP2HumanComesBack.Never && !straightBack)
            yield return new(TheMainTankAndM1Back, 0f, p => IsTheNorthSouthM2(p) ? Stage.Clock[seat] : null, TowardItsNeighbourComingBack)
            {
                Via = _ => [TheNorthSouthM2ComesBackBy],
                Sprints = true,
            };
    }

    private bool IsTheNorthSouthM2(ScenarioProbe p) => seat == MeleeDpsB && Axis(p) == TeaP2ChakramAxis.NorthSouth;

    private static TeaP2ChakramAxis Axis(ScenarioProbe p) => Stage.Fight(p).ChakramAxis ?? Stage.Scenario(p).State!.Chakrams;

    private Vector2? ItsSpotAtTheEdge(ScenarioProbe p)
    {
        var bearing = play.GoesOutOnItsClockBearing ? Stage.ClockBearing[seat] : TeaP2BjccPlan.WallBearing(seat, Axis(p));
        return Off(Vector2.Zero, Stage.WallRadius - play.StandsInsideItsSpotAtTheEdgeBy, bearing);
    }

    // -- The pass and the split --

    private IEnumerable<Leg> ThePassAndTheSplit()
    {
        var partner = TeaP2BjccPlan.PassPartner(seat);
        if (IsADamageDealer)
        {
            var onto = play.PassesOnto ?? partner;
            if (!play.NeverPasses)
            {
                var (cue, beat) = play.PassesAt is { } at ? (Start, at) : (PhotonHits, PassesAfterPhotonsHits);
                yield return new(cue, beat, _ => null)
                {
                    Onto = onto,
                    Via = p => play.ComesAtItsPartnerFromAwayFromTheLightning ? [FromTheSideAwayFromTheLightning(p, onto)] : [],
                };
            }
            var goesFirst = play.NeverPasses || play.PassesFromItsSplitSpot;
            yield return new(goesFirst ? Start : ItsPairCarriesOneColour, goesFirst ? AnEveryPairGoesAt : 0f, ItsSplitSpot, TowardItsEdgeAtTheSplit)
            {
                Via = TheLightningsLane,
                WalksThrough = play.TakesTheLightningStraight || play.ComesAtItsPartnerFromAwayFromTheLightning,
            };
            yield break;
        }

        if (play.StandsOffItsClockSpotForThePassBy != 0f)
            yield return new(ChakramsHit, 0f, _ => Off(Vector2.Zero, Stage.ClockRadius + play.StandsOffItsClockSpotForThePassBy, Stage.ClockBearing[seat]));
        yield return new(play.LeavesForItsSplitSpotBeforeItsPass ? Start : ItsPairCarriesOneColour, play.LeavesForItsSplitSpotBeforeItsPass ? ASupportLeavesEarlyAt : 0f,
            ItsSplitSpot, TowardItsEdgeAtTheSplit);
        if (seat == OffTank && play.StepsOut != TeaP2HumanStepsOut.Never)
            yield return new(SpinCrusherBar, play.StepsOut == TeaP2HumanStepsOut.ASecondAndAHalfLate ? StepsOutASecondAndAHalfLate : StepsOutAfterTheBar, OffTanksStep,
                TowardHisFacing);
        if (play.WalksInto is { } into) yield return new(Start, into.At, _ => null) { Onto = into.Seat };
    }

    // Where the strat sends it for the split, read as it sets off.
    private Vector2? ItsSplitSpot(ScenarioProbe p)
    {
        var fight = Stage.Fight(p);
        switch (seat)
        {
            case MainTank:
                return play.MainTankStandsAt ?? Stage.NorthWall;
            case OffTank:
                return Flat(fight.CruiseChaser.Position()) + (play.OffTankBaitsSpinCrusherOnBearing is { } bearing
                    ? Off(Vector2.Zero, TheOffTankStandsFromHimForSpinCrusher, bearing)
                    : new Vector2(0f, TheOffTankStandsFromHimForSpinCrusher));
            case RegenHealer or ShieldHealer:
                return theWaterIsOnIt ? play.TakesTheWaterTo ?? Stage.D : Off(Stage.D, TheWaterIsStackedOutBy, 0f);
        }
        if (theLightningIsOnIt) return TheLightningsSpot(p);
        if (play.StandsInTheFirstWater) return Off(Stage.D, TheWaterIsStackedOutBy, TheWaterIsStoodInOnBearing);
        if (seat is PhysRangedDps or CasterDps) return Off(Stage.D, TheWaterIsStackedOutBy, seat == PhysRangedDps ? 180f : 130f);
        if (play.StandsWithTheMainTankAndTheLightning) return Stage.NorthWall + new Vector2(0f, WithTheMainTankInwardBy);
        var rest = WhereBruteJusticeWillRest(fight);
        var hisCircle = fight.BruteJustice.Enemy!.HitboxRadius;
        if (play.StandsOnBruteJusticesBearing is { } hisBearing) return Off(rest, hisCircle + 0.5f, hisBearing);
        if (play.StandsWhereItsLineNamesIt)
            return Off(rest, hisCircle, HeRestsJustEastOfTheMainTanksWalk(rest) ? seat == MeleeDpsA ? 157.5f : 90f : seat == MeleeDpsA ? 135f : 225f);
        var (m1, m2) = TheMelee(rest);
        return seat == MeleeDpsA ? m1 : m2;
    }

    private const float TheOffTankStandsFromHimForSpinCrusher = 5.5f;
    private const float TheWaterIsStackedOutBy = 4.3f;
    private const float TheWaterIsStoodInOnBearing = 50f;

    // A ranged lightning carrier goes up its side outside the melee.
    private IReadOnlyList<Vector2> TheLightningsLane(ScenarioProbe p)
    {
        if (!theLightningIsOnIt || seat is not (PhysRangedDps or CasterDps) || play.TakesTheLightningStraight) return [];
        var spot = TheLightningsSpot(p);
        return [WhereBruteJusticeWillRest(Stage.Fight(p)) + new Vector2(MathF.Sign(spot.X) * 9f, 3.7f)];
    }

    private Vector2 TheLightningsSpot(ScenarioProbe p) => TheLightningsSpotFor(p, seat, play.StandsFromTheMainTankWithTheLightningBy ?? 5f);

    // The strat's spot for the lightning on `carrier`: on the 18 y circle `apart` from the main tank's spot, on the side
    // whose nearest other seat's spot for the split is farther, within a yalm of a tie on the carrier's own start's side
    // (east for M1 and R2).
    private static Vector2 TheLightningsSpotFor(ScenarioProbe p, PartyRole carrier, float apart = 5f)
    {
        var fight = Stage.Fight(p);
        var sides = BesideTheMainTank(Stage.NorthWall, apart);
        if (sides.Length == 1) return sides[0];
        var (m1, m2) = TheMelee(WhereBruteJusticeWillRest(fight));
        var others = new List<Vector2>
        {
            Flat(fight.CruiseChaser.Position()) + new Vector2(0f, TheOffTankStandsFromHimForSpinCrusher), Stage.D, Off(Stage.D, TheWaterIsStackedOutBy, 0f),
        };
        if (carrier != PhysRangedDps) others.Add(Off(Stage.D, TheWaterIsStackedOutBy, 180f));
        if (carrier != CasterDps) others.Add(Off(Stage.D, TheWaterIsStackedOutBy, 130f));
        if (carrier != MeleeDpsA) others.Add(m1);
        if (carrier != MeleeDpsB) others.Add(m2);
        float Room(Vector2 spot) => others.Min(other => Vector2.Distance(spot, other));
        var (east, west) = (sides[0], sides[1]);
        if (MathF.Abs(Room(east) - Room(west)) <= 1f) return carrier is MeleeDpsA or CasterDps ? east : west;
        return Room(east) > Room(west) ? east : west;
    }

    // Both points `apart` from the main tank on the 18 y circle, east first; straight out from it, when it stands more than
    // that inside the circle.
    private static Vector2[] BesideTheMainTank(Vector2 mainTank, float apart)
    {
        var outward = Vector2.Normalize(mainTank);
        var r = mainTank.Length();
        if (r < 18f - apart) return [outward * 18f];
        var along = (18f * 18f - apart * apart + r * r) / (2f * r);
        var aside = MathF.Sqrt(MathF.Max(0f, 18f * 18f - along * along));
        var across = new Vector2(-outward.Y, outward.X);
        var (a, b) = (outward * along + across * aside, outward * along - across * aside);
        return a.X >= b.X ? [a, b] : [b, a];
    }

    // Where Brute Justice will rest once the main tank stands at the north wall: where he stands, if within his set-off of
    // it, else his stop short of it.
    private static Vector2 WhereBruteJusticeWillRest(TeaP2BruteJusticeAndCruiseChaser fight)
    {
        var stands = Flat(fight.BruteJustice.Position());
        var apart = Vector2.Distance(stands, Stage.NorthWall);
        return apart <= fight.BruteJustice.SetsOffBeyond ? stands : Stage.NorthWall + fight.BruteJustice.StopsFromItsTarget * Vector2.Normalize(stands - Stage.NorthWall);
    }

    // The melee 5.3 y from him, at his 135 and 225, or at his 150 and 90 where M2's spot would lie within 3.5 y of the
    // main tank's walk north.
    private static (Vector2 M1, Vector2 M2) TheMelee(Vector2 bruteJustice)
        => HeRestsJustEastOfTheMainTanksWalk(bruteJustice)
            ? (Off(bruteJustice, 5.3f, 150f), Off(bruteJustice, 5.3f, 90f))
            : (Off(bruteJustice, 5.3f, 135f), Off(bruteJustice, 5.3f, 225f));

    private static bool HeRestsJustEastOfTheMainTanksWalk(Vector2 bruteJustice)
    {
        var m2 = Off(bruteJustice, 5.3f, 225f);
        var (from, to) = (Stage.Clock[MainTank], Stage.NorthWall);
        var along = Math.Clamp(Vector2.Dot(m2 - from, to - from) / (to - from).LengthSquared(), 0f, 1f);
        return Vector2.Distance(m2, from + along * (to - from)) < 3.5f;
    }

    // 4 y from Cruise Chaser, 80 degrees counter-clockwise of his facing, or clockwise to his west side; one that baited
    // elsewhere steps due south of him.
    private Vector2? OffTanksStep(ScenarioProbe p)
    {
        var cruiseChaser = Stage.Fight(p).CruiseChaser.Enemy!;
        if (play.OffTankBaitsSpinCrusherOnBearing is not null) return Flat(cruiseChaser.Position) + new Vector2(0f, TheOffTankStandsFromHimForSpinCrusher);
        var facing = TeaP2BjccLpduAiTests.BearingOf(cruiseChaser.Rotation);
        return Off(Flat(cruiseChaser.Position), 4f, facing + (play.StepsOut == TeaP2HumanStepsOut.ToHisWestSide ? 80f : -80f));
    }

    // 2 y from where its partner stands, or is walking to, on the side away from the lightning.
    private Vector2 FromTheSideAwayFromTheLightning(ScenarioProbe p, PartyRole onto)
    {
        var partner = p.Member(onto)!;
        var there = partner.MoveDestination is { } going ? Flat(going) : Flat(partner.Position);
        var lightning = Stage.Fight(p).Compressed.Carrier(TeaP2Element.Lightning) is { } carrier ? Flat(carrier.Position) : Vector2.Zero;
        return there + Toward(lightning, there) * ComesAtItsPartnerFromBy;
    }

    // -- Out of the water --

    private IEnumerable<Leg> OutOfTheWater()
    {
        if (seat == PhysRangedDps && parts.Plays(TeaP2BjccPart.MissileCommand))
            yield return new(StacksGoOff, LeavesTheWaterAfterIt, _ => theLightningIsOnIt ? Stage.PhysicalRangedsBait : null);
        if (play.StandsInTheFirstWater)
        {
            yield return new(StacksGoOff, LeavesTheWaterAfterIt, _ => Off(Stage.D, LeavesTheWaterTo, TheWaterIsStoodInOnBearing));
            yield break;
        }
        if (seat is not (RegenHealer or ShieldHealer or PhysRangedDps or CasterDps)) yield break;
        if (play.LeavesTheWaterBeforeItGoesOff)
        {
            yield return new(Start, TheStacksGoOffAt - LeavesTheWaterBeforeItGoesOffBy, p => theWaterIsOnIt ? null : ItsExit(p, Stage.D));
            yield break;
        }
        switch (play.LeavesTheWater)
        {
            case TeaP2HumanLeavesTheWater.Never:
                yield break;
            case TeaP2HumanLeavesTheWater.AtOnceAlongItsExit or TeaP2HumanLeavesTheWater.AtOnceTowardTheMiddle:
                yield return new(StacksGoOff, 0f, p => theWaterIsOnIt ? TheCarriersExit(p) : null);
                yield break;
        }
        yield return new(StacksGoOff, LeavesTheWaterAfterIt, p => theWaterIsOnIt || theLightningIsOnIt ? null : ItsExit(p, WhereTheWaterWentOff(p)), ShortOfItsExit)
        {
            WalksThrough = play.LeavesTheWater == TeaP2HumanLeavesTheWater.TowardTheMiddle,
        };
        if (seat is RegenHealer or ShieldHealer)
            yield return new(TornadoRises, 0f, p => theWaterIsOnIt ? TheCarriersExit(p) : null) { Sprints = true };
    }

    private const float TheStacksGoOffAt = 53.2f;
    private const float LeavesTheWaterTo = 9f;
    private const float BesideTheOtherHealersExitBy = 1.5f;

    private static Vector2 WhereTheWaterWentOff(ScenarioProbe p) => Stage.Fight(p).Compressed.WaterLastWentOffAt is { } at ? Flat(at) : Stage.D;

    // 9 y from where it went off, along its own stack spot's bearing from D, or toward the middle, or 1.5 y short of the
    // other healer's, back toward where it went off.
    private Vector2 ItsExit(ScenarioProbe p, Vector2 from)
    {
        if (play.LeavesTheWater == TeaP2HumanLeavesTheWater.TowardTheMiddle) return from + Toward(from, Vector2.Zero) * LeavesTheWaterTo;
        if (play.LeavesTheWater == TeaP2HumanLeavesTheWater.BesideTheOtherHealersExit)
        {
            var theOtherHealers = Off(from, LeavesTheWaterTo, 0f);
            return theOtherHealers + Toward(theOtherHealers, from) * BesideTheOtherHealersExitBy;
        }
        var bearing = seat switch { PhysRangedDps => 180f, CasterDps => 130f, _ => 0f };
        return Off(from, LeavesTheWaterTo, bearing);
    }

    private Vector2 TheCarriersExit(ScenarioProbe p)
    {
        var from = WhereTheWaterWentOff(p);
        return play.LeavesTheWater == TeaP2HumanLeavesTheWater.AtOnceTowardTheMiddle ? from + Toward(from, Vector2.Zero) * LeavesTheWaterTo : Off(from, LeavesTheWaterTo, 80f);
    }

    // -- What it sees for itself --

    private void PlayChakrams(ScenarioProbe p, Vector2 at)
    {
        var fight = Stage.Fight(p);
        var me = p.Member(seat)!;
        if (!seen.ContainsKey(StacksGoOff))
        {
            if (fight.Compressed.Carrier(TeaP2Element.Water) is { } water) theWaterIsOnIt = ReferenceEquals(water, me);
            if (fight.Compressed.Carrier(TeaP2Element.Lightning) is { } lightning) theLightningIsOnIt = ReferenceEquals(lightning, me);
        }
        if (seen.ContainsKey(JKick) && seat.IsTank() && fight[seat == MainTank ? TeaP2Boss.BruteJustice : TeaP2Boss.CruiseChaser].Enemy is { } boss
            && boss.MoveDestination is null && Flat(boss.Position).Length() <= ItsBossOnTheCentreWithin)
            Saw(ItsBossOnTheCentre, p, at);
        if (seen.ContainsKey(ChakramsHit) && new[] { MainTank, MeleeDpsA }.All(each => BackOnItsClockSpot(p, each)))
            Saw(TheMainTankAndM1Back, p, at);
        ThePass(p, at, fight, me);
        PressForSpinCrusher(p);
    }

    private static bool BackOnItsClockSpot(ScenarioProbe p, PartyRole seat)
        => p.Member(seat) is not { } member || !member.IsAlive() || Vector2.Distance(Flat(member.Position), Stage.Clock[seat]) <= BackOnItsClockSpotWithin;

    // From the pass's start until the two carry one colour, it passes with its partner, or with the support it walks onto
    // instead, and the touch between them is no mistake.
    private void ThePass(ScenarioProbe p, Vector2 at, TeaP2BruteJusticeAndCruiseChaser fight, SimCharacter me)
    {
        var with = IsADamageDealer ? play.PassesOnto ?? TeaP2BjccPlan.PassPartner(seat) : TeaP2BjccPlan.PassPartner(seat);
        var begun = seen.ContainsKey(PhotonHits) || (IsADamageDealer && legs.Any(leg => leg.SetOff && leg.Onto == with));
        if (!begun || IsADamageDealer && play.NeverPasses)
        {
            passesWith = null;
            return;
        }
        var shared = p.Member(with) is { } other && fight.Nisi.Held(me) is { } colour && fight.Nisi.Held(other) == colour;
        passesWith = shared ? null : with;
        if (shared && seen.ContainsKey(PhotonHits)) Saw(ItsPairCarriesOneColour, p, at);
    }

    private void PressForSpinCrusher(ScenarioProbe p)
    {
        if (pressedForSpinCrusher || !play.PressesArmsLengthForSpinCrusher || !seen.TryGetValue(SpinCrusherBar, out var shown)) return;
        if (p.Time < shown + PressesArmsLengthAfterTheBar + late) return;
        pressedForSpinCrusher = true;
        p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, P1PlayerActionId.ArmsLength, 0));
    }

    // -- Its yalm toward a rule's edge --

    private Vector2 TowardItsClockwiseNeighbour(ScenarioProbe p, Vector2 spot) => Toward(spot, Off(Vector2.Zero, Stage.ClockRadius, Stage.ClockBearing[seat] + 45f));

    // Coming back in, a support goes toward its other neighbour, away from its partner, who comes to it.
    private Vector2 TowardItsNeighbourComingBack(ScenarioProbe p, Vector2 spot)
        => Toward(spot, Off(Vector2.Zero, Stage.ClockRadius, Stage.ClockBearing[seat] + (seat.IsTank() || seat is RegenHealer or ShieldHealer ? -45f : 45f)));

    // A yalm inward and a yalm along the wall toward the nearer lane.
    private static Vector2 TowardItsEdgeAtTheEdge(ScenarioProbe p, Vector2 spot)
    {
        var inward = Toward(spot, Vector2.Zero);
        var lanes = Stage.Fight(p).ChakramLanes;
        if (lanes.Count == 0) return inward;
        var along = new Vector2(-inward.Y, inward.X);
        float Nearest(Vector2 point) => lanes.Min(lane => lane.Distance(new Vector3(point.X, 0f, point.Y)));
        return inward + (Nearest(spot + along * 0.1f) < Nearest(spot - along * 0.1f) ? along : -along);
    }

    private Vector2 TowardItsEdgeAtTheSplit(ScenarioProbe p, Vector2 spot)
    {
        var fight = Stage.Fight(p);
        if (seat == MainTank) return Toward(spot, Flat(fight.BruteJustice.Position()));
        if (seat == OffTank) return Vector2.Zero;
        if (theLightningIsOnIt) return Toward(Stage.NorthWall, spot);
        if (seat is MeleeDpsA or MeleeDpsB)
            return fight.Compressed.Carrier(TeaP2Element.Lightning) is ISimPartyMember { Role: var carrier } && TeaP2BjccPlan.DamageDealers.Contains(carrier)
                ? Toward(spot, TheLightningsSpotFor(p, carrier))
                : Vector2.Zero;
        return theWaterIsOnIt ? Vector2.Zero : Toward(Stage.D, spot);
    }

    private static Vector2 TowardHisFacing(ScenarioProbe p, Vector2 spot)
    {
        var cruiseChaser = Stage.Fight(p).CruiseChaser.Enemy!;
        return new Vector2(MathF.Sin(cruiseChaser.Rotation), MathF.Cos(cruiseChaser.Rotation));
    }

    private Vector2 ShortOfItsExit(ScenarioProbe p, Vector2 spot) => Toward(spot, WhereTheWaterWentOff(p)) * OutOfTheWaterShortBy;

    private static Vector2 Off(Vector2 from, float distance, float bearingDegrees) => Stage.Off(from, distance, bearingDegrees);
}
