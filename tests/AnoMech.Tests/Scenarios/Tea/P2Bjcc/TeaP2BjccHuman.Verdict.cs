using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Fight = AnoMech.Scenarios.Tea.TeaP2BruteJusticeAndCruiseChaser;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// How the off tank takes Cruise Chaser behind the gaol for Propeller Wind: along the west wall to north of D, as the
// strat does; the same way on to r 18.85 at 289, as a group was seen to; straight to the strat's spot; along the wall
// only to ParksOnTheWallAt; or never, staying on its spot in the third lightning.
public enum TeaP2HumanParks { AlongTheWall, AsTheGroupDid, Straight, ShortOnTheWall, Never }

internal sealed partial record TeaP2BjccHumanPlay
{
    // As the part begins it walks here, out of whatever stack it stood in.
    public Vector2? WalksAtTheVerdictsStartTo { get; init; }

    // The main tank's Flarethrower: its bait this far from Brute Justice's centre toward the tornado, or this far from the
    // tornado toward him; none, staying at the north wall; with him east of A, no walk toward D first, or one that stops
    // this far from him.
    public float? BaitsFromBruteJusticesCentreBy { get; init; }
    public float? BaitsFromTheTornadoBy { get; init; }
    public bool NeverBaitsFlarethrower { get; init; }
    public bool NeverDragsBruteJustice { get; init; }
    public float? StopsFromBruteJusticeOnItsWalkTowardDBy { get; init; }

    // The off tank: its drag at this time on the part's clock, or none; Cruise Chaser turned to face this bearing; how it
    // parks him; its walk back from him for the line-up at a walk, not sprinting.
    public float? DragsCruiseChaserAt { get; init; }
    public bool NeverDragsCruiseChaser { get; init; }
    public float? TurnsCruiseChaserToFace { get; init; }
    public TeaP2HumanParks Parks { get; init; }
    public float ParksOnTheWallAt { get; init; } = 250f;
    public bool WalksBackFromCruiseChaser { get; init; }

    // A melee goes beside Brute Justice only as Flarethrower's bar begins, not as the second stacks go off.
    public bool GoesBesideBruteJusticeOnlyAsFlarethrowersBarBegins { get; init; }

    // A support stands this far off its place in the line for the third pass; one leaves for its third stack once its
    // partner has come within this, before it has reached it.
    public Vector2 StandsOffItsPlaceInTheLineBy { get; init; }
    public float? LeavesForItsThirdStackAsItsPartnerComesWithin { get; init; }

    // A damage dealer's third pass: at this time on the part's clock, not once the shield is down; onto this support, not
    // the one the Final Judgments name; from the other side of the line; or down the line from its north end, through
    // whoever stands on it.
    public float? ThirdPassAt { get; init; }
    public PartyRole? ThirdPassOnto { get; init; }
    public bool ComesAtItsSupportFromTheOtherSide { get; init; }
    public bool WalksDownTheLineToItsSupport { get; init; }

    // A water's carrier leaves it as it goes off, not once its tornado has risen under it.
    public bool LeavesItsWaterAsItGoesOff { get; init; }

    // Where it takes its third stack in place of its own spot, and how long it stays there.
    public Vector2? TakesItsThirdStackAt { get; init; }
    public float? StaysOnItsThirdStackUntil { get; init; }

    // A seat of the same set whose spot it takes in place of its own: the healers' places in the line, the ranged's waits,
    // the melee's spots beside Brute Justice, the third water's three, the third lightning's two.
    public PartyRole? TakesTheSpotOf { get; init; }

    // The line-up: a carrier sets off at this time on the part's clock, onto this colour's place, straight in rather than
    // by its lane, or along the line from the east, through whoever stands on it; a partner from the other side of the
    // line, along it from the east, through whoever stands on it, or never.
    public float? LinesUpAt { get; init; }
    public TeaP2NisiColour? LinesUpOn { get; init; }
    public bool WalksStraightOntoItsPlace { get; init; }
    public bool ComesAlongTheLineFromTheEast { get; init; }
    public bool JoinsFromTheOtherSide { get; init; }
    public bool NeverJoinsItsCarrier { get; init; }
    public float? JoinsAt { get; init; }

    // Where a partner waits for its carrier in the line-up in place of the strat's spot.
    public Vector2? WaitsForTheLineUpAt { get; init; }

    // At this time on the part's clock it walks onto this colour's place from 3 y south of it, or onto this seat, through
    // whoever stands in its way.
    public (TeaP2NisiColour Colour, float At)? WalksOntoTheColoursPlaceAt { get; init; }
    public (PartyRole Seat, float At)? WalksOntoTheSeatAt { get; init; }
}

// The Verdict part, from a start there, as Missile Command leaves everyone, or on from an earlier part. What it sees:
// the second and third stacks go off and the tornadoes rise, the large ice puddle fade, Limit Cut's and Flarethrower's
// bars and the cone, both bosses walk and stop, the shield break, Propeller Wind's bar, its Final Judgment and the
// colours in the party list, its own debuffs, and where everyone stands. At the strat's beats:
// - as the part begins the off tank drags Cruise Chaser south-west (once its ice has faded), then turns him to the middle
//   from 5.8 y once he has stopped, and as Limit Cut's bar shows stands 4.85 y in front of him on the line's south end;
// - as the second stacks go off the healers take their places in the line and the ranged their waits, the second water's
//   carrier once its tornado has risen under it, and the melee their spots west of Brute Justice, which they take again
//   as Flarethrower's bar begins; once the tornado has risen the main tank baits Flarethrower 3 y from his centre toward
//   it, walking first to halfway between A and D where he stands east of A and coming back once he has stopped; after the
//   cone it takes the line's north end;
// - once the shield is down each damage dealer walks onto the support the Final Judgments name, from the west for a
//   melee and the east for a ranged, straight in by a point 2.5 y off it; a support stands; once its colour is on both
//   each takes its third stack;
// - as the third stacks go off each carrier comes to its colour's place along its side of the line, 4 y off it, the
//   third water's carrier once its tornado has risen; a partner from the third water waits 7.5 y north of its carrier's
//   place, and every partner joins its carrier from its own side once the carrier stands on its place; the main tank
//   first walks beside its colour's place; the off tank runs the west wall to north of D and leaves Cruise Chaser as
//   Propeller Wind's bar shows.
//
// It walks round a tornado's reach and a quarter yalm while the tornado checks. A yalm toward a rule's edge: a stack's
// member away from its carrier; the main tank's bait out from Brute Justice's centre; a melee toward his centre; the off
// tank's turn round him, clockwise; a place in the line toward the next support; a pass and a join stopped 0.9 y off the
// seat, a tenth inside the touch; a carrier on the line-up toward the next colour; the off tank's park a yalm inside the
// wall.
internal sealed partial class TeaP2BjccHuman
{
    private const string VerdictBegins = "verdict begins", TheLargeIceFades = "the large ice fades", TheSecondStacksGoOff = "the second stacks go off",
        TheSecondTornadoRises = "the second tornado rises", LimitCutBar = "limit cut bar", FlarethrowerBar = "flarethrower bar",
        TheConeGoesOut = "the cone goes out", CruiseChaserComesToRest = "cruise chaser comes to rest", BruteJusticeComesToRest = "brute justice comes to rest",
        TheShieldBreaks = "the shield breaks", ItsPartnerComes = "its partner comes", ItsThirdPassIsDone = "its third pass is done",
        TheThirdStacksGoOff = "the third stacks go off", TheThirdTornadoRises = "the third tornado rises", ItStandsBesideItsPlace = "it stands beside its place",
        ItsCarrierStandsOnItsPlace = "its carrier stands on its place", PropellerWindBar = "propeller wind bar";

    // The strat's beats from the cues: the off tank's drag a tenth after the start or just after its ice fades; the break
    // from the second stacks, the second water's carrier just after its tornado, the main tank's bait after it, the off
    // tank's step after Limit Cut's bar, the melee's after Flarethrower's, the main tank's line after the cone; the third
    // pass's first look after the shield breaks; the last third stacks at 26.1; the line-up after the third stacks, the
    // third water's carrier after its tornado, the off tank after Propeller Wind's bar.
    private const float DragsAfterTheStart = 0.1f, DragsAfterItsIceFades = 0.05f, BreaksUpAfterTheSecondStacks = 0.07f, LeavesAfterItsTornadoRises = 0.02f,
        BaitsAfterTheTornadoRises = 0.07f, StepsOntoTheLineAfterLimitCut = 0.08f, TakesItsSpotAfterFlarethrower = 0.06f, TakesTheLineAfterTheCone = 0.1f,
        PassesAfterTheShieldBreaks = 0.24f, EveryoneLeftTakesItsThirdStackAt = 26.1f, LinesUpAfterTheThirdStacks = 0.09f, LeavesAfterItsThirdTornadoRises = 0.04f,
        LeavesCruiseChaserAfterPropellerWind = 0.06f;
    // The second stacks' go-off and tornado lie before this on the part's clock, the third's after it.
    private const float TheSecondStacksBelongBefore = 20f;
    private const float BruteJusticeIsHeldUntil = 8.4f, BruteJusticeSetsOffBy = 9.4f, HasWalkedBeyond = 0.5f, CruiseChaserHasBeenDraggedBeyond = 1f;
    private const float EastOfABeyond = 0.5f;
    private const float TheMainTankBaitsFromHisCentreBy = 3f;
    private const float TheOffTankOvershootsHisRestBy = 7.5f, TheOffTankTurnsHimFrom = 5.8f, TheOffTankTurnsHimOnBearing = 54f, TheOffTankStandsInFrontOfHimBy = 4.85f,
        TheOffTankStandsRightOfHisFacingBy = 0.3f;
    private const float MeleeOneFromBruteJustice = 5.11f, MeleeOneOnBearing = 240.3f, MeleeTwoFromBruteJustice = 8.30f, MeleeTwoOnBearing = 233.0f;
    private const float APassComesInFromOffItsSupportBy = 2.5f, AJoinComesInFromOffTheLineBy = 2.5f, ACarriersLaneRunsOffTheLineBy = 4f;
    private const float AWaterPartnerWaitsNorthOfItsPlaceBy = 7.5f, TheThirdWatersPartnersLeaveItWithin = 9.5f;
    private const float ACarrierStandsOnItsPlaceWithin = 0.6f, ItStandsBesideItsPlaceWithin = 0.6f;
    private const float StopsAYalmTowardTheTouch = 0.9f;
    private const float TheParkRunsAlongTheWallAt = 18.8f, TheGroupParkedOn = 289f, TheGroupParkedAt = 18.85f;
    private static readonly float[] TheParkRunsByBearings = [215f, 235f, 255f, 275f];
    private static readonly Vector2 WhereTheOffTankDragsCruiseChaser = new(-8.39f, 7.26f);
    private static readonly Vector2 HalfwayBetweenAAndD = new(-6.9f, -6.65f);
    private static readonly Vector2 TheLinesNorthEnd = new(-0.56f, -7.6f);
    private static readonly Vector2 EastOfTheLineUp = new(3f, 0f);
    private const float ThreeYalmsSouth = 3f;

    private bool carriedTheSecondWater;
    private Vector2 cruiseChaserAsTheDragSetOff;
    private float? theDragSetOffAt;
    private bool mainTankWalkedTowardD;
    private Vector2 bruteJusticeAsTheMainTankWalkedOff;
    private PartyRole? thirdPassWith;
    private bool thirdStackTaken;
    private TeaP2BjccThirdStacks? theThirdStacks;

    private static IEnumerable<((string Kind, uint ActionId) Row, string Cue)> VerdictsCues() =>
    [
        (("cast", P2ActionId.LimitCut), LimitCutBar),
        (("cast", P2ActionId.Flarethrower), FlarethrowerBar),
        (("cast", P2ActionId.PropellerWind), PropellerWindBar),
    ];

    private float VerdictStarts => parts.Start(TeaP2BjccPart.Verdict);

    private IEnumerable<Leg> ThroughTheVerdict()
    {
        foreach (var leg in TheSecondStacksAndFlarethrower()) yield return leg;
        foreach (var leg in TheThirdPassAndStacks()) yield return leg;
        foreach (var leg in TheLineUp()) yield return leg;
        if (play.WalksOntoTheColoursPlaceAt is { } place)
            yield return new(VerdictBegins, place.At, _ => Stage.PlaceOf(place.Colour)) { Via = _ => [Stage.PlaceOf(place.Colour) + new Vector2(0f, ThreeYalmsSouth)], WalksThrough = true };
        if (play.WalksOntoTheSeatAt is { } onto) yield return new(VerdictBegins, onto.At, _ => null) { Onto = onto.Seat, WalksThrough = true };
    }

    // -- The second stacks, Flarethrower and the shield --

    private IEnumerable<Leg> TheSecondStacksAndFlarethrower()
    {
        if (play.WalksAtTheVerdictsStartTo is { } away) yield return new(VerdictBegins, DragsAfterTheStart, _ => away);
        else if (seat != OffTank) yield return new(VerdictBegins, 0f, ItsSpotForTheSecondStacks, AwayFromItsSecondStacksCarrier);
        switch (seat)
        {
            case MainTank:
                if (play.NeverBaitsFlarethrower) break;
                yield return new(TheSecondTornadoRises, BaitsAfterTheTornadoRises, TheMainTanksWalkTowardD);
                yield return new(TheSecondTornadoRises, BaitsAfterTheTornadoRises, p => mainTankWalkedTowardD ? null : TheMainTanksBait(p), OutFromBruteJusticesCentre);
                yield return new(BruteJusticeComesToRest, 0f, p => mainTankWalkedTowardD ? TheMainTanksBait(p) : null, OutFromBruteJusticesCentre);
                break;
            case OffTank:
                if (play.NeverDragsCruiseChaser) break;
                if (play.DragsCruiseChaserAt is { } at) yield return new(VerdictBegins, at, TheOffTanksOvershoot);
                else
                {
                    yield return new(VerdictBegins, DragsAfterTheStart, p => TheIceIsTheOffTanks(p) ? null : TheOffTanksOvershoot(p));
                    yield return new(TheLargeIceFades, DragsAfterItsIceFades, p => TheIceIsTheOffTanks(p) ? TheOffTanksOvershoot(p) : null);
                }
                yield return new(CruiseChaserComesToRest, 0f, TheOffTanksTurn, RoundCruiseChaserClockwise);
                break;
            case MeleeDpsA or MeleeDpsB:
                if (!play.GoesBesideBruteJusticeOnlyAsFlarethrowersBarBegins)
                {
                    yield return new(TheSecondStacksGoOff, BreaksUpAfterTheSecondStacks, p => WaitsForItsTornado ? null : ItsSpotBesideBruteJustice(p),
                        TowardBruteJusticesCentre);
                    yield return new(TheSecondTornadoRises, LeavesAfterItsTornadoRises, p => WaitsForItsTornado ? ItsSpotBesideBruteJustice(p) : null,
                        TowardBruteJusticesCentre)
                    {
                        Sprints = true,
                    };
                }
                yield return new(FlarethrowerBar, TakesItsSpotAfterFlarethrower, ItsSpotBesideBruteJustice, TowardBruteJusticesCentre);
                break;
            default:
                yield return new(TheSecondStacksGoOff, BreaksUpAfterTheSecondStacks, p => WaitsForItsTornado ? null : ItsSpotAfterTheSecondStacks(), TowardTheNextSupport);
                yield return new(TheSecondTornadoRises, LeavesAfterItsTornadoRises, p => WaitsForItsTornado ? ItsSpotAfterTheSecondStacks() : null, TowardTheNextSupport)
                {
                    Sprints = true,
                };
                break;
        }
        if (seat == MainTank) yield return new(TheConeGoesOut, TakesTheLineAfterTheCone, _ => Stage.TheLine[MainTank] + play.StandsOffItsPlaceInTheLineBy, TowardTheNextSupport);
        if (seat == OffTank) yield return new(LimitCutBar, StepsOntoTheLineAfterLimitCut, TheOffTanksSpotInTheLine, TowardTheNextSupport);
    }

    private bool WaitsForItsTornado => carriedTheSecondWater && !play.LeavesItsWaterAsItGoesOff;

    // Where Missile Command left it, or, on from that part, where its end left it to stand.
    private Vector2? ItsSpotForTheSecondStacks(ScenarioProbe p) => PlaysAsAHuman(TeaP2BjccPart.MissileCommand) ? ItsEndSpot(p) : stoodAsItSaw.GetValueOrDefault(VerdictBegins);

    private Vector2 AwayFromItsSecondStacksCarrier(ScenarioProbe p, Vector2 spot)
    {
        var compressed = Stage.Fight(p).Compressed;
        var me = p.Member(seat)!;
        foreach (var element in new[] { TeaP2Element.Water, TeaP2Element.Lightning })
            if (compressed.Carrier(element) is { } carrier && !ReferenceEquals(carrier, me) && Vector2.Distance(Flat(carrier.Position), spot) <= AStackReaches)
                return Toward(Flat(carrier.Position), spot);
        return Vector2.Zero;
    }

    private const float AStackReaches = 8f;
    private static readonly Vector2 TheOffTanksPlaceInTheLineAsTheStratTurnsHim = Stage.Off(Stage.Off(WhereTheOffTankDragsCruiseChaser, TheOffTankStandsInFrontOfHimBy, TheOffTankTurnsHimOnBearing),
        TheOffTankStandsRightOfHisFacingBy, TheOffTankTurnsHimOnBearing + 90f);

    private static Vector2? TheVerdictsTornado(ScenarioProbe p) => Stage.Fight(p).Tornadoes.LastOrDefault(each => !each.Gone) is { } risen ? Flat(risen.Centre) : null;

    // With Brute Justice east of A, as its line says, it walks to halfway between A and D, or stops on its way there this
    // far from him; he follows it once his hold ends.
    private Vector2? TheMainTanksWalkTowardD(ScenarioProbe p)
    {
        var bruteJustice = Flat(Stage.Fight(p).BruteJustice.Position());
        if (bruteJustice.X <= EastOfABeyond || play.NeverDragsBruteJustice || p.Member(MainTank) is not { } me) return null;
        mainTankWalkedTowardD = true;
        bruteJusticeAsTheMainTankWalkedOff = bruteJustice;
        if (play.StopsFromBruteJusticeOnItsWalkTowardDBy is not { } stops) return HalfwayBetweenAAndD;
        var from = Flat(me.Position);
        var along = HalfwayBetweenAAndD - from;
        var (a, b, c) = (along.LengthSquared(), 2f * Vector2.Dot(from - bruteJustice, along), (from - bruteJustice).LengthSquared() - stops * stops);
        var t = (-b + MathF.Sqrt(MathF.Max(0f, b * b - 4f * a * c))) / (2f * a);
        return from + along * Math.Clamp(t, 0f, 1f);
    }

    private Vector2 TheMainTanksBait(ScenarioProbe p)
    {
        var bruteJustice = Flat(Stage.Fight(p).BruteJustice.Position());
        var tornado = TheVerdictsTornado(p) ?? Stage.B;
        if (play.BaitsFromTheTornadoBy is { } fromTheTornado) return tornado + Toward(tornado, bruteJustice) * fromTheTornado;
        return bruteJustice + Toward(bruteJustice, tornado) * (play.BaitsFromBruteJusticesCentreBy ?? TheMainTankBaitsFromHisCentreBy);
    }

    private static Vector2 OutFromBruteJusticesCentre(ScenarioProbe p, Vector2 spot) => Toward(Flat(Stage.Fight(p).BruteJustice.Position()), spot);

    private static bool TheIceIsTheOffTanks(ScenarioProbe p) => Stage.Scenario(p).State!.IceOn == OffTank;

    // 7.5 y past where the drag rests him, on the line from where he stands through it.
    private Vector2? TheOffTanksOvershoot(ScenarioProbe p)
    {
        var from = Flat(Stage.Fight(p).CruiseChaser.Position());
        cruiseChaserAsTheDragSetOff = from;
        theDragSetOffAt = p.Time;
        return WhereTheOffTankDragsCruiseChaser + Toward(from, WhereTheOffTankDragsCruiseChaser) * TheOffTankOvershootsHisRestBy;
    }

    private Vector2? TheOffTanksTurn(ScenarioProbe p)
        => Off(Flat(Stage.Fight(p).CruiseChaser.Position()), TheOffTankTurnsHimFrom, play.TurnsCruiseChaserToFace ?? TheOffTankTurnsHimOnBearing);

    private static Vector2 RoundCruiseChaserClockwise(ScenarioProbe p, Vector2 spot)
    {
        var bearing = TeaP2BjccLpduAiTests.Bearing(Flat(Stage.Fight(p).CruiseChaser.Position()), spot) * MathF.PI / 180f;
        return new Vector2(MathF.Cos(bearing), MathF.Sin(bearing));
    }

    private static Vector2 TheOffTanksPlaceInTheLine(ScenarioProbe p)
    {
        var fight = Stage.Fight(p);
        var facing = fight.Shield.LimitCutFacing ?? fight.CruiseChaser.Enemy!.Placement();
        return Flat(facing.MoveForward(TheOffTankStandsInFrontOfHimBy).MoveRight(TheOffTankStandsRightOfHisFacingBy).Position);
    }

    private Vector2? TheOffTanksSpotInTheLine(ScenarioProbe p) => TheOffTanksPlaceInTheLine(p) + play.StandsOffItsPlaceInTheLineBy;

    private Vector2? ItsSpotBesideBruteJustice(ScenarioProbe p)
    {
        var bruteJustice = Flat(Stage.Fight(p).BruteJustice.Position());
        var whose = play.TakesTheSpotOf is MeleeDpsA or MeleeDpsB ? play.TakesTheSpotOf.Value : seat;
        return whose == MeleeDpsA ? Off(bruteJustice, MeleeOneFromBruteJustice, MeleeOneOnBearing) : Off(bruteJustice, MeleeTwoFromBruteJustice, MeleeTwoOnBearing);
    }

    private static Vector2 TowardBruteJusticesCentre(ScenarioProbe p, Vector2 spot) => Toward(spot, Flat(Stage.Fight(p).BruteJustice.Position()));

    // A healer's place in the line, H2 north of the middle and H1 south, or a ranged's wait.
    private Vector2 ItsSpotAfterTheSecondStacks()
    {
        var whose = play.TakesTheSpotOf is { } other && (seat is RegenHealer or ShieldHealer) == (other is RegenHealer or ShieldHealer) ? other : seat;
        return Stage.TheLine.TryGetValue(whose, out var place) ? place + play.StandsOffItsPlaceInTheLineBy : Stage.TheRangedWaits[whose];
    }

    // A place in the line a yalm toward the next support down it, the off tank's up it; a ranged's wait has none.
    private Vector2 TowardTheNextSupport(ScenarioProbe p, Vector2 spot) => seat switch
    {
        MainTank => Toward(spot, Stage.TheLine[ShieldHealer]),
        ShieldHealer when spot == Stage.TheLine[ShieldHealer] => Toward(spot, Stage.TheLine[RegenHealer]),
        RegenHealer when spot == Stage.TheLine[RegenHealer] => Toward(spot, TheOffTanksPlaceInTheLineAsTheStratTurnsHim),
        OffTank => Toward(spot, Stage.TheLine[RegenHealer]),
        _ => Vector2.Zero,
    };

    // -- The third pass and the third stacks --

    private IEnumerable<Leg> TheThirdPassAndStacks()
    {
        if (IsADamageDealer)
        {
            var (cue, beat) = play.ThirdPassAt is { } at ? (VerdictBegins, at) : (TheShieldBreaks, PassesAfterTheShieldBreaks);
            yield return new(cue, beat, _ => null)
            {
                OntoWhom = _ => thirdPassWith,
                Via = TheWayOntoItsSupport,
                StopsFrom = play.Stance == TeaP2HumanStance.AYalmTowardTheEdge ? StopsAYalmTowardTheTouch : null,
                WalksThrough = play.WalksDownTheLineToItsSupport,
            };
        }
        else if (play.LeavesForItsThirdStackAsItsPartnerComesWithin is not null)
            yield return new(ItsPartnerComes, 0f, ItsThirdStackOnce, AwayFromItsThirdStacksCarrier);
        yield return new(ItsThirdPassIsDone, 0f, ItsThirdStackOnce, AwayFromItsThirdStacksCarrier);
        yield return new(VerdictBegins, EveryoneLeftTakesItsThirdStackAt, ItsThirdStackOnce, AwayFromItsThirdStacksCarrier);
    }

    // Straight in at the support's z by a point 2.5 y west of it for a melee and east for a ranged, or down the line from
    // its north end.
    private IReadOnlyList<Vector2> TheWayOntoItsSupport(ScenarioProbe p)
    {
        if (play.WalksDownTheLineToItsSupport) return [TheLinesNorthEnd];
        if (thirdPassWith is not { } support || p.Member(support) is not { } partner) return [];
        var west = seat is MeleeDpsA or MeleeDpsB;
        if (play.ComesAtItsSupportFromTheOtherSide) west = !west;
        return [Flat(partner.Position) + new Vector2(west ? -APassComesInFromOffItsSupportBy : APassComesInFromOffItsSupportBy, 0f)];
    }

    private Vector2? ItsThirdStackOnce(ScenarioProbe p)
    {
        if (thirdStackTaken) return null;
        thirdStackTaken = true;
        return play.TakesItsThirdStackAt ?? (TheThirdStackSpots(p).TryGetValue(seat, out var spot) ? spot : null);
    }

    // Each seat's spot for the third stacks, as the strat gives them: the lightning's next carrier and the off tank in the
    // south-west, the third water's carrier just west of B with M1, M2 and the trio's other seat round it, the second
    // water's carrier alone on marker 4, the main tank out of both; none for a seat of none of them, which stays. The spots
    // of a set are traded where the play takes another's.
    private Dictionary<PartyRole, Vector2> TheThirdStackSpots(ScenarioProbe p)
    {
        var stacks = TheThirdStacksAsTheyStand(p);
        var spots = new Dictionary<PartyRole, Vector2> { [MainTank] = Stage.TheMainTankInTheThirdStacks };
        if (stacks.SecondWater is { } secondWater) spots[secondWater] = Stage.MarkerFour;
        if (stacks.ThirdWater is { } thirdWater) spots[thirdWater] = Stage.TheThirdWatersCarrier;
        var left = new List<Vector2> { Stage.TheFourthInTheThirdWater };
        foreach (var melee in new[] { MeleeDpsA, MeleeDpsB })
            if (melee != stacks.ThirdWater && melee != stacks.SecondWater) spots[melee] = Stage.TheMeleeInTheThirdWater[melee];
            else left.Add(Stage.TheMeleeInTheThirdWater[melee]);
        var firstWater = Stage.Scenario(p).State!.FirstWater[0];
        foreach (var other in new[] { firstWater == RegenHealer ? ShieldHealer : RegenHealer, PhysRangedDps, CasterDps }
                     .Where(other => other != stacks.SecondWater && other != stacks.ThirdWater && other != stacks.Lightning && left.Count > 0))
        {
            spots[other] = left[0];
            left.RemoveAt(0);
        }
        if (stacks.Lightning is { } healer) spots[healer] = Stage.TheThirdLightningsHealer;
        spots[OffTank] = Stage.TheOffTankInTheThirdLightning;
        if (play.TakesTheSpotOf is { } swap && InOneThirdStacksSet(stacks, seat, swap) && spots.ContainsKey(seat) && spots.ContainsKey(swap))
            (spots[seat], spots[swap]) = (spots[swap], spots[seat]);
        return spots;
    }

    // Two seats of the third water but its carrier, or both of the third lightning.
    private static bool InOneThirdStacksSet(TeaP2BjccThirdStacks stacks, PartyRole a, PartyRole b)
    {
        bool Water(PartyRole seat) => seat != stacks.ThirdWater && seat != stacks.SecondWater && seat != stacks.Lightning && !seat.IsTank();
        bool Lightning(PartyRole seat) => seat == OffTank || seat == stacks.Lightning;
        return Water(a) && Water(b) || Lightning(a) && Lightning(b);
    }

    private Vector2 AwayFromItsThirdStacksCarrier(ScenarioProbe p, Vector2 spot)
    {
        var stacks = TheThirdStacksAsTheyStand(p);
        if (seat == OffTank) return Toward(Stage.TheThirdLightningsHealer, spot);
        if (seat == stacks.Lightning || seat == stacks.SecondWater || seat == stacks.ThirdWater || seat == MainTank) return Vector2.Zero;
        return Toward(Stage.TheThirdWatersCarrier, spot);
    }

    // As the second stacks have moved on: the lightning on the first water's healer, the second water's carrier under its
    // Resistance Down, the water on the third's carrier.
    private TeaP2BjccThirdStacks TheThirdStacksAsTheyStand(ScenarioProbe p)
    {
        if (theThirdStacks is { } known) return known;
        var compressed = Stage.Fight(p).Compressed;
        var lightning = Seat(compressed.Carrier(TeaP2Element.Lightning));
        PartyRole? secondWater = PerRole.All.Where(other => other != lightning && !other.IsTank() && p.Member(other) is { } member && member.IsAlive()
                                                             && compressed.HasResistanceDown(member, TeaP2Element.Water))
            .Select(other => (PartyRole?)other).FirstOrDefault();
        var stacks = new TeaP2BjccThirdStacks(lightning, secondWater, Seat(compressed.Carrier(TeaP2Element.Water)));
        if (p.Time > VerdictStarts + TheSecondStacksBelongBefore / 2f) theThirdStacks = stacks;
        return stacks;
    }

    // -- The line-up --

    private IEnumerable<Leg> TheLineUp()
    {
        var (cue, beat) = play.LinesUpAt is { } at ? (VerdictBegins, at)
            : play.StaysOnItsThirdStackUntil is { } until ? (VerdictBegins, until)
            : (TheThirdStacksGoOff, LinesUpAfterTheThirdStacks);
        var stopsFrom = play.Stance == TeaP2HumanStance.AYalmTowardTheEdge ? StopsAYalmTowardTheTouch : (float?)null;
        switch (seat)
        {
            case MainTank:
                yield return new(cue, beat, p => TheColoursPlace(p) + Stage.TheMainTankBesideItsPlace);
                yield return new(ItStandsBesideItsPlace, 0f, p => IsACarrier(p) ? TheColoursPlace(p) : null, AlongTheLineTowardTheNextColour);
                break;
            case OffTank:
                if (play.Parks != TeaP2HumanParks.Never) yield return new(cue, beat, TheParkSpot) { Via = TheParksWay, Sprints = true };
                yield return new(PropellerWindBar, LeavesCruiseChaserAfterPropellerWind, p => IsACarrier(p) ? TheColoursPlace(p) : null, AlongTheLineTowardTheNextColour)
                {
                    OntoWhom = p => IsACarrier(p) || play.NeverJoinsItsCarrier ? null : TheLineUpRole(p).JoinsCarrier,
                    Via = p => [new Vector2(TheColoursPlace(p).X, -AJoinComesInFromOffTheLineBy)],
                    Sprints = !play.WalksBackFromCruiseChaser,
                    StopsFrom = stopsFrom,
                };
                yield break;
            default:
                yield return new(cue, beat, p => LeavesWithItsTornado(p) ? null : ItsLineUpWait(p), AlongTheLineTowardTheNextColour)
                {
                    Via = TheCarriersLane,
                    WalksThrough = play.ComesAlongTheLineFromTheEast || play.LinesUpOn is not null,
                };
                yield return new(TheThirdTornadoRises, LeavesAfterItsThirdTornadoRises, p => LeavesWithItsTornado(p) ? ItsLineUpWait(p) : null,
                    AlongTheLineTowardTheNextColour)
                {
                    Via = TheCarriersLane,
                    Sprints = true,
                };
                break;
        }
        var (joinsOn, joinsAfter) = play.JoinsAt is { } joinsAt ? (VerdictBegins, joinsAt) : (ItsCarrierStandsOnItsPlace, 0f);
        yield return new(joinsOn, joinsAfter, _ => null)
        {
            OntoWhom = p => IsACarrier(p) || play.NeverJoinsItsCarrier ? null : TheLineUpRole(p).JoinsCarrier,
            Via = TheJoinsWay,
            StopsFrom = stopsFrom,
            WalksThrough = play.ComesAlongTheLineFromTheEast,
        };
    }

    private TeaP2BjccLineUp TheLineUpRole(ScenarioProbe p) => TeaP2BjccPlan.LineUpRole(seat, Stage.Scenario(p).State!, TheThirdStacksAsTheyStand(p));

    private bool IsACarrier(ScenarioProbe p) => TheLineUpRole(p).JoinsCarrier is null;

    private bool IsTheThirdWatersCarrier(ScenarioProbe p) => TheThirdStacksAsTheyStand(p).ThirdWater == seat;

    private bool LeavesWithItsTornado(ScenarioProbe p)
        => IsTheThirdWatersCarrier(p) && !play.LeavesItsWaterAsItGoesOff && play.StaysOnItsThirdStackUntil is null && play.LinesUpAt is null;

    private Vector2 TheColoursPlace(ScenarioProbe p) => Stage.PlaceOf(play.LinesUpOn ?? TheLineUpRole(p).Colour);

    // A carrier's place; a partner from the third water 7.5 y north of its carrier's place, and one that joins from the other
    // side 7.5 y off it on that side, crossing before the line has formed; any other partner stays.
    private Vector2? ItsLineUpWait(ScenarioProbe p)
    {
        if (IsACarrier(p)) return TheColoursPlace(p);
        if (play.WaitsForTheLineUpAt is { } there) return there;
        if (play.JoinsFromTheOtherSide)
            return TheColoursPlace(p) + new Vector2(0f, TheLineUpRole(p).FromTheNorth ? AWaterPartnerWaitsNorthOfItsPlaceBy : -AWaterPartnerWaitsNorthOfItsPlaceBy);
        if (p.Member(seat) is not { } me || Vector2.Distance(Flat(me.Position), Stage.B) > TheThirdWatersPartnersLeaveItWithin) return null;
        return TheColoursPlace(p) - new Vector2(0f, AWaterPartnerWaitsNorthOfItsPlaceBy);
    }

    // A carrier comes to its place along its side of the line, 4 y off it, or along the line from the east of it.
    private IReadOnlyList<Vector2> TheCarriersLane(ScenarioProbe p)
    {
        if (!IsACarrier(p) || play.WalksStraightOntoItsPlace || p.Member(seat) is not { } me) return [];
        if (play.ComesAlongTheLineFromTheEast) return [EastOfTheLineUp];
        var place = TheColoursPlace(p);
        return [place + new Vector2(0f, Flat(me.Position).Y < 0f ? -ACarriersLaneRunsOffTheLineBy : ACarriersLaneRunsOffTheLineBy)];
    }

    // A partner joins from its own side of the line, 2.5 y off it at its carrier's x, or along the line from the east.
    private IReadOnlyList<Vector2> TheJoinsWay(ScenarioProbe p)
    {
        if (TheLineUpRole(p) is not { JoinsCarrier: { } carrier } role || p.Member(carrier) is not { } member) return [];
        if (play.ComesAlongTheLineFromTheEast) return [EastOfTheLineUp];
        var fromTheNorth = role.FromTheNorth != play.JoinsFromTheOtherSide;
        return [Flat(member.Position) + new Vector2(0f, fromTheNorth ? -AJoinComesInFromOffTheLineBy : AJoinComesInFromOffTheLineBy)];
    }

    // Blue, purple and orange a yalm east toward the next colour, green a yalm west.
    private Vector2 AlongTheLineTowardTheNextColour(ScenarioProbe p, Vector2 spot)
        => !IsACarrier(p) || spot.Y != 0f ? Vector2.Zero : new Vector2(TheLineUpRole(p).Colour == TeaP2NisiColour.Delta ? -1f : 1f, 0f);

    private Vector2? TheParkSpot(ScenarioProbe p)
    {
        var inside = play.Stance == TeaP2HumanStance.AYalmTowardTheEdge ? AYalm : 0f;
        return play.Parks switch
        {
            TeaP2HumanParks.AsTheGroupDid => Off(Vector2.Zero, TheGroupParkedAt - inside, TheGroupParkedOn),
            TeaP2HumanParks.ShortOnTheWall => Off(Vector2.Zero, TheParkRunsAlongTheWallAt - inside, play.ParksOnTheWallAt),
            _ => Stage.TheOffTanksPark - Toward(Vector2.Zero, Stage.TheOffTanksPark) * inside,
        };
    }

    private IReadOnlyList<Vector2> TheParksWay(ScenarioProbe p)
    {
        if (play.Parks == TeaP2HumanParks.Straight) return [];
        var inside = play.Stance == TeaP2HumanStance.AYalmTowardTheEdge ? AYalm : 0f;
        var upTo = play.Parks == TeaP2HumanParks.ShortOnTheWall ? play.ParksOnTheWallAt : float.MaxValue;
        return [.. TheParkRunsByBearings.Where(bearing => bearing < upTo).Select(bearing => Off(Vector2.Zero, TheParkRunsAlongTheWallAt - inside, bearing))];
    }

    // -- What it sees for itself --

    private void PlayVerdict(ScenarioProbe p, Vector2 at)
    {
        if (!PlaysNow(p, TeaP2BjccPart.Verdict)) return;
        var fight = Stage.Fight(p);
        var me = p.Member(seat)!;
        if (seen.TryAdd(VerdictBegins, VerdictStarts))
        {
            stoodAsItSaw[VerdictBegins] = at;
            carriedTheSecondWater = ReferenceEquals(fight.Compressed.Carrier(TeaP2Element.Water), me);
        }
        if (p.Time - VerdictStarts > DragsAfterTheStart && !fight.Ice.GrownStands) Saw(TheLargeIceFades, p, at);
        SeeTheSecondAndThirdOf(StacksGoOff, TheSecondStacksGoOff, TheThirdStacksGoOff, at);
        SeeTheSecondAndThirdOf(TornadoRises, TheSecondTornadoRises, TheThirdTornadoRises, at);
        if (fight.FlarethrowerShot is not null) Saw(TheConeGoesOut, p, at);
        if (fight.Shield.Broke) Saw(TheShieldBreaks, p, at);
        WatchCruiseChaser(p, fight, at);
        WatchBruteJustice(p, fight, at);
        passesWith = null;
        TheThirdPassOfItsJudgment(p, fight, at);
        TheLineUpOfItsJudgment(p, fight, at);
    }

    // The part's stacks and tornadoes by when they come: the second before 20 s into it, the third after.
    private void SeeTheSecondAndThirdOf(string cue, string second, string third, Vector2 at)
    {
        if (!counted.TryGetValue(cue, out var last) || last.Last < VerdictStarts) return;
        var name = last.Last < VerdictStarts + TheSecondStacksBelongBefore ? second : third;
        if (seen.TryAdd(name, last.Last)) stoodAsItSaw.TryAdd(name, at);
    }

    // Once it has stopped at the end of its drag and he has stopped behind it.
    private void WatchCruiseChaser(ScenarioProbe p, Fight fight, Vector2 at)
    {
        if (seat != OffTank || theDragSetOffAt is not { } setOff || p.Time < setOff + DragsAfterTheStart || goal is not null || theRestOfTheWay.Count > 0) return;
        if (fight.CruiseChaser.Enemy is not { } cruiseChaser || cruiseChaser.MoveDestination is not null) return;
        if (Vector2.Distance(Flat(cruiseChaser.Position), cruiseChaserAsTheDragSetOff) > CruiseChaserHasBeenDraggedBeyond) Saw(CruiseChaserComesToRest, p, at);
    }

    // Once he has walked after it and stopped, or has not set off by the time he would have; on a roll it did not walk
    // toward D, as Flarethrower's bar shows.
    private void WatchBruteJustice(ScenarioProbe p, Fight fight, Vector2 at)
    {
        if (seat != MainTank) return;
        if (!mainTankWalkedTowardD)
        {
            if (seen.ContainsKey(FlarethrowerBar)) Saw(BruteJusticeComesToRest, p, at);
            return;
        }
        var now = p.Time - VerdictStarts;
        if (now < BruteJusticeIsHeldUntil || goal is not null || fight.BruteJustice.Enemy is not { } bruteJustice || bruteJustice.MoveDestination is not null) return;
        if (Vector2.Distance(Flat(bruteJustice.Position), bruteJusticeAsTheMainTankWalkedOff) > HasWalkedBeyond || now >= BruteJusticeSetsOffBy)
            Saw(BruteJusticeComesToRest, p, at);
    }

    // From the third pass's start until its colour is on both it and the seat it passes with, that seat is no mistake to
    // touch; once it is, it walks onto that seat no more. The seat is read off the table as the pass begins.
    private void TheThirdPassOfItsJudgment(ScenarioProbe p, Fight fight, Vector2 at)
    {
        var begun = seen.ContainsKey(TheShieldBreaks) || play.ThirdPassAt is { } passesAt && p.Time >= VerdictStarts + passesAt;
        if (!begun || seen.ContainsKey(ItsThirdPassIsDone)) return;
        var state = Stage.Scenario(p).State!;
        thirdPassWith ??= IsADamageDealer && play.ThirdPassOnto is { } onto ? onto : TeaP2BjccPlan.ThirdPassPartner(seat, state.Verdict, Holds(p));
        if (thirdPassWith is not { } with || p.Member(with) is not { } partner || !partner.IsAlive()) return;
        var me = p.Member(seat)!;
        if (fight.Nisi.Held(me) is { } colour && fight.Nisi.Held(partner) == colour)
        {
            Saw(ItsThirdPassIsDone, p, at);
            if (walksOnto == with || thenOnto == with)
            {
                (walksOnto, thenOnto, goal) = (null, null, null);
                theRestOfTheWay.Clear();
            }
            return;
        }
        passesWith = with;
        if (play.LeavesForItsThirdStackAsItsPartnerComesWithin is { } within && Vector2.Distance(at, Flat(partner.Position)) <= within) Saw(ItsPartnerComes, p, at);
    }

    // From the line-up's start until its colour is on both it and its pair, its pair is no mistake to touch; once it is, it
    // walks onto its carrier no more. A partner sees its carrier stand on its place once it stands still itself, and one
    // that stays on its third stack sees nothing of the line-up until it leaves.
    private void TheLineUpOfItsJudgment(ScenarioProbe p, Fight fight, Vector2 at)
    {
        if (!seen.ContainsKey(TheThirdStacksGoOff) || play.StaysOnItsThirdStackUntil is { } stays && p.Time < VerdictStarts + stays) return;
        var role = TheLineUpRole(p);
        var me = p.Member(seat)!;
        if (seat == MainTank && goal is null && theRestOfTheWay.Count == 0 && Vector2.Distance(at, TheColoursPlace(p) + Stage.TheMainTankBesideItsPlace) <= ItStandsBesideItsPlaceWithin)
            Saw(ItStandsBesideItsPlace, p, at);
        var pair = role.JoinsCarrier ?? PerRole.All.Where(other => other != seat && TeaP2BjccPlan.LineUpRole(other, Stage.Scenario(p).State!, TheThirdStacksAsTheyStand(p)).JoinsCarrier == seat)
            .Select(other => (PartyRole?)other).FirstOrDefault();
        if (role.JoinsCarrier is null) Saw(ItsCarrierStandsOnItsPlace, p, at);
        else if (p.Member(role.JoinsCarrier.Value) is { } carrier && carrier.IsAlive() && walks.GetValueOrDefault(role.JoinsCarrier.Value) == Vector2.Zero
                 && Vector2.Distance(Flat(carrier.Position), Stage.PlaceOf(role.Colour)) <= ACarrierStandsOnItsPlaceWithin && goal is null && theRestOfTheWay.Count == 0
                 && walksOnto is null && thenOnto is null && (seat != MainTank || seen.ContainsKey(ItStandsBesideItsPlace)))
            Saw(ItsCarrierStandsOnItsPlace, p, at);
        if (pair is not { } with || p.Member(with) is not { } partner || !partner.IsAlive()) return;
        if (fight.Nisi.Held(me) is { } colour && fight.Nisi.Held(partner) == colour)
        {
            if (walksOnto == with || thenOnto == with)
            {
                (walksOnto, thenOnto, goal) = (null, null, null);
                theRestOfTheWay.Clear();
            }
            return;
        }
        passesWith = with;
    }

    private static Func<PartyRole, TeaP2NisiColour?> Holds(ScenarioProbe p)
        => role => p.Member(role) is { } member && member.IsAlive() ? Stage.Fight(p).Nisi.Held(member) : null;

    // The circles it walks round: each tornado's reach and a quarter yalm while it checks.
    private IEnumerable<(Vector2 Centre, float Radius)> TheCirclesOfTheVerdict(ScenarioProbe p)
    {
        if (p.Time < VerdictStarts || play.ComesWithinTheTornadosReach) yield break;
        foreach (var tornado in Stage.Fight(p).Tornadoes.Where(each => !each.Gone && !each.Frozen && p.Time >= each.FirstChecksAt))
            yield return (Flat(tornado.Centre), P2Geometry.TornadoReach + KeepsOutOfTheTornadosReachBy);
    }
}
