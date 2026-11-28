using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// Which of its walks of Missile Command it takes straight through whoever stands in its way.
[Flags]
public enum TeaP2HumanWalksStraight
{
    Never = 0,
    ByTheStacks = 1,
    ToItsStackSpot = 2,
    AfterEnumeration = 4,
    ToItsEndSpot = 8,
}

internal sealed partial record TeaP2BjccHumanPlay
{
    // Where the main tank holds Brute Justice at the north wall, from the part's start, and comes back to with the ice;
    // or only comes back to with the ice; null: its spot, (0, -15.9).
    public Vector2? MainTankHoldsBruteJusticeAt { get; init; }
    public Vector2? MainTankComesBackWithTheIceTo { get; init; }

    // Where the ice tank takes the ice: this far from the tornado's centre, on this bearing from it; null: the strat's
    // 8.8 y, on 22 for the main tank and 173 for the off tank. It may stay there once the ice has landed.
    public float? DropsTheIceFromTheTornadoBy { get; init; }
    public float? DropsTheIceOnBearing { get; init; }
    public bool StaysOnTheIce { get; init; }

    // A baiter baits this far short of its spot at the south wall, toward the middle, and steps this far north out of its
    // missile.
    public float BaitsShortOfTheWallBy { get; init; }
    public float StepsNorthBy { get; init; } = 6.5f;

    // The off tank sets off for the mines this long after Enumeration has gone off; or as soon as they lie; or never; or,
    // once its own has gone off, walks to 6.5 y north of the other's, past it.
    public float SetsOffForTheMinesLateBy { get; init; }
    public bool SetsOffForTheMinesAsTheyLie { get; init; }
    public bool NeverSetsOffTheMines { get; init; }
    public bool WalksPastTheOtherMine { get; init; }

    // R1 walks onto the off tank as Enumeration goes off, before the mines have gone off, keeping out of a live mine's
    // 5.5 y but not its 8.5; or walks onto its own mine.
    public bool ComesOntoTheOffTankBeforeTheMines { get; init; }
    public bool WalksOntoItsOwnMine { get; init; }

    // Where it stands for Enumeration in place of its stack spot: from the markers, or from the part's start.
    public Vector2? StandsForEnumerationAt { get; init; }
    public bool StandsThereFromTheStart { get; init; }

    // A support wanders 4 y toward the middle once Enumeration has gone off, before its partner has come.
    public bool WandersOnceEnumerationHasGoneOff { get; init; }

    // A damage dealer's second pass: at this time on the part's clock, rather than once Enumeration has gone off; with this
    // support rather than its partner; to this spot, waiting there, rather than onto the support; M1 straight onto its
    // partner, not waiting by A for a main tank away with the ice.
    public float? SecondPassAt { get; init; }
    public PartyRole? SecondPassOnto { get; init; }
    public Vector2? SecondPassTo { get; init; }
    public bool DoesNotWaitForAnIcedMainTank { get; init; }

    // It stays where it passed; or there this long before it goes to its spot for the second water and lightning.
    public bool StaysWhereItPassed { get; init; }
    public float StaysWhereItPassedFor { get; init; }

    // The other healer walks straight past the tornado to its spot by the stacks as the part begins, not round it; it may
    // come within the tornado's reach.
    public bool WalksStraightPastTheTornado { get; init; }
    public bool ComesWithinTheTornadosReach { get; init; }

    public TeaP2HumanWalksStraight WalksStraight { get; init; }
}

// The Missile Command part from a start there, as the first water left everyone (a human R1 with the first lightning on
// its way to the south wall). What it sees: Earth Missile and Hidden Minefield cast under it, the markers, the minefield
// land, Enumeration and the Ice Missile go off, each mine go off, the colours in the party list, its own debuffs, the
// tornado and the ice, and where everyone and both bosses stand. A tenth after the start the off tank and R1 go to their
// baits at the south wall and the others to their spots by the stacks, the other healer round the tornado; four
// hundredths after a missile is cast under it a baiter steps 6.5 y north of it; 0.12 s after the markers each stack's
// seat takes its spot for the roll and an iced main tank its drop; three hundredths after the minefield is cast under it
// R1 takes its stack spot and the off tank walks 6.5 y west of it or takes its drop. A tenth after Enumeration has gone off
// an iced main tank walks back to the wall; the off tank walks toward its own mine and, as each goes off, toward the next,
// then to its spot for the pass, pressing Rampart on a tank's job half a second before it comes within 5 y of the first;
// each damage dealer walks onto its support, M1 waiting by A for an iced main tank to stand still at the wall and R1 on
// its wait for both mines to go off; a support stands. Once its colour is on both of them each goes to its spot for the
// second water and lightning.
//
// It walks round the missiles' and the minefield's circles while they show, a live mine's 5.5 y and its blast's 8.5 y
// but the off tank, and, but the ice tank, the tornado's reach and a quarter yalm while it checks; where it is going lies
// inside one, it waits at its edge.
//
// A yalm toward a rule's edge: a baiter a yalm north on its bait and a yalm short on its step; the off tank a yalm short of
// its wait west; the ice tank a yalm toward the tornado; a stack's seat straight out from its centre; R1 toward the nearer
// mine on its wait; the first water's healer toward the main tank, and every other seat on its end spot toward the end
// spot of the nearest seat of another colour.
internal sealed partial class TeaP2BjccHuman
{
    private const string MissileCommandBegins = "missile command begins", EarthMissilesCast = "earth missiles cast", AMissileUnderIt = "a missile under it",
        MinefieldCast = "minefield cast", TheMinefieldUnderIt = "the minefield under it", TheMarkers = "the markers", TheMinesLie = "the mines lie",
        EnumerationGoesOff = "enumeration goes off", AMineHasGoneOff = "a mine has gone off", BothMinesHaveGoneOff = "both mines have gone off",
        TheMainTankStandsAtTheWall = "the main tank stands at the wall", ItsColourIsOnBoth = "its colour is on both";

    // The strat's beats from the cues: the baits a tenth after the start, the step north a beat after the missiles' read,
    // the stacks after the markers, the stack's walk from the minefield after its read, and the looks after Enumeration.
    private const float TakesItsSpotAfterTheStart = 0.1f, StepsNorthAfterItsMissile = 0.04f, TakesItsStackSpotAfterTheMarkers = 0.12f,
        LeavesItsMinefieldAfterIt = 0.03f, MovesAfterEnumeration = 0.1f;
    private const float UnderItWithin = 1f;
    private const float AMainTankStandsStillFor = 0.5f, StandsStillWithin = 0.02f;
    private const float PressesRampartBeforeItsFirstMineBy = 0.5f;
    private const float WandersBy = 4f;
    private const float ShortOfTheWaterBy = 9f, BesideTheMainTankBy = 4.3f, NoFurtherOutThan = 18f, MeleeTwoKeepsFromALiveMineBy = 9f;
    private const float OffTankWaitsWestOfItsMineBy = 6.5f;
    private const float GoesRoundTheTornadoAt = 8.4f, RoundTheTornadoInStepsOf = 20f;
    private const float KeepsOutOfTheTornadosReachBy = 0.25f, KeepsOutOfACircleBy = 0.5f, KeepsOutOfABlastBy = 0.5f;
    private const float AMissileReaches = 5f, AMinesBlastReaches = 8f;
    private const float TheMissilesAreCastAt = 6.16f, TheMissilesAreDecidedAt = 8.86f, TheMinefieldIsCastAt = 8.17f, TheMinefieldIsDecidedAt = 10.87f;

    private Vector2? missileUnderIt, minefieldUnderIt;
    private Vector2 mainTankLastAt;
    private float mainTankStillSince = float.NaN;
    private bool pressedForTheMines;
    private Leg? toTheMines;
    private Vector2? itsEndSpotClearOfAMine;

    private static IEnumerable<((string Kind, uint ActionId) Row, string Cue)> MissileCommandsCues() =>
    [
        (("cast", P2ActionId.EarthMissile), EarthMissilesCast),
        (("cast", P2ActionId.HiddenMinefield), MinefieldCast),
        (("ability", P2ActionId.HiddenMinefield), TheMinesLie),
        (("ability", P2ActionId.Enumeration), EnumerationGoesOff),
        (("ability", P2ActionId.EarthMissileIce), EnumerationGoesOff),
    ];

    private float MissileCommandStarts => parts.Start(MissileCommand);

    private IEnumerable<Leg> ThroughMissileCommand()
    {
        foreach (var leg in TheBaitsAndTheStacks()) yield return leg;
        foreach (var leg in AfterEnumeration()) yield return leg;
        foreach (var leg in ToTheSecondWaterAndLightning()) yield return leg;
    }

    private bool Straight(TeaP2HumanWalksStraight walk) => (play.WalksStraight & walk) != 0;

    // -- The baits and the stacks --

    private IEnumerable<Leg> TheBaitsAndTheStacks()
    {
        if (seat == MainTank)
        {
            if (play.MainTankHoldsBruteJusticeAt is { } wall) yield return new(MissileCommandBegins, TakesItsSpotAfterTheStart, _ => wall);
            yield return new(TheMarkers, TakesItsStackSpotAfterTheMarkers, p => IsTheIceTank(p) ? ItsIceDrop(p) : null, TowardTheTornado);
            yield break;
        }
        yield return new(MissileCommandBegins, TakesItsSpotAfterTheStart, ItsSpotAsTheBaitsAreTaken, TowardItsEdgeAsTheBaitsAreTaken)
        {
            Via = RoundTheTornadoFromWhereItStands,
            WalksThrough = Straight(TeaP2HumanWalksStraight.ByTheStacks),
        };
        if (seat is OffTank or PhysRangedDps)
            yield return new(AMissileUnderIt, StepsNorthAfterItsMissile, _ => missileUnderIt is { } missile ? missile - new Vector2(0f, play.StepsNorthBy) : null,
                (_, _) => new Vector2(0f, 1f));
        if (seat == OffTank)
        {
            yield return new(TheMinefieldUnderIt, LeavesItsMinefieldAfterIt, p => IsTheIceTank(p) ? ItsIceDrop(p) : minefieldUnderIt - new Vector2(OffTankWaitsWestOfItsMineBy, 0f),
                (p, _) => IsTheIceTank(p) ? Toward(ItsIceDrop(p), Stage.Tornado(p)) : new Vector2(1f, 0f));
            yield break;
        }
        var (cue, beat) = seat == PhysRangedDps ? (TheMinefieldUnderIt, LeavesItsMinefieldAfterIt) : (TheMarkers, TakesItsStackSpotAfterTheMarkers);
        yield return new(cue, beat, ItsStackSpot, StraightOutFromItsStacksCentre) { WalksThrough = Straight(TeaP2HumanWalksStraight.ToItsStackSpot) };
    }

    private Vector2? ItsSpotAsTheBaitsAreTaken(ScenarioProbe p) => play.StandsThereFromTheStart && play.StandsForEnumerationAt is { } there ? there : seat switch
    {
        OffTank => Stage.OffTanksBait + new Vector2(0f, -play.BaitsShortOfTheWallBy),
        PhysRangedDps => Stage.PhysicalRangedsBait + new Vector2(0f, -play.BaitsShortOfTheWallBy),
        RegenHealer => Stage.LeftHealer,
        ShieldHealer => Stage.RightHealer,
        MeleeDpsA => Stage.LeftInner,
        MeleeDpsB => Stage.LeftPartner,
        _ => Stage.RightPartner,
    };

    private Vector2 TowardItsEdgeAsTheBaitsAreTaken(ScenarioProbe p, Vector2 spot) => seat is OffTank or PhysRangedDps ? new Vector2(0f, -1f) : Vector2.Zero;

    // Round the tornado on its shorter side, when its straight walk would pass within its reach.
    private IReadOnlyList<Vector2> RoundTheTornadoFromWhereItStands(ScenarioProbe p)
    {
        if (play.WalksStraightPastTheTornado || p.Member(seat) is not { } me || ItsSpotAsTheBaitsAreTaken(p) is not { } to) return [];
        var tornado = Stage.Fight(p).Tornadoes.FirstOrDefault(each => !each.Gone);
        return tornado is null ? [] : RoundACircle(Flat(me.Position), to, Flat(tornado.Centre), P2Geometry.TornadoReach + KeepsOutOfTheTornadosReachBy, GoesRoundTheTornadoAt);
    }

    // Points `at` from `centre` by which a walk from `from` to `to` goes round its circle of `radius`, on the shorter side,
    // none when the straight walk keeps outside it.
    private static IReadOnlyList<Vector2> RoundACircle(Vector2 from, Vector2 to, Vector2 centre, float radius, float at)
    {
        var along = to - from;
        var t = along.LengthSquared() < 1e-6f ? 0f : Math.Clamp(Vector2.Dot(centre - from, along) / along.LengthSquared(), 0f, 1f);
        if (Vector2.Distance(from + t * along, centre) >= radius) return [];
        var (first, last) = (TeaP2BjccLpduAiTests.Bearing(centre, from), TeaP2BjccLpduAiTests.Bearing(centre, to));
        var sweep = TeaP2BjccLpduAiTests.Degrees(last, first);
        var steps = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(sweep) / RoundTheTornadoInStepsOf));
        return Enumerable.Range(1, steps - 1).Select(i => Off(centre, at, first + sweep * i / steps)).ToList();
    }

    private Vector2? ItsStackSpot(ScenarioProbe p)
    {
        if (play.StandsForEnumerationAt is { } spot) return spot;
        return TheMarked(p) is { } marked && Stage.Stacks(marked).TryGetValue(seat, out var its) ? its : null;
    }

    private static (PartyRole, PartyRole)? TheMarked(ScenarioProbe p)
        => Stage.Scenario(p).State!.EnumerationOn is [var first, var second] ? (first, second) : null;

    private Vector2 StraightOutFromItsStacksCentre(ScenarioProbe p, Vector2 spot)
    {
        if (TheMarked(p) is not { } marked || TeaP2BjccPlan.TrioOf(seat, [marked.Item1, marked.Item2]) is not { } stack) return Vector2.Zero;
        return Toward(stack == TeaP2BjccPlan.Stack.Left ? Stage.LeftCentre : Stage.RightCentre, spot);
    }

    private bool IsTheIceTank(ScenarioProbe p) => Seat(Stage.Fight(p).IceTank) == seat;

    private Vector2 ItsIceDrop(ScenarioProbe p)
    {
        var bearing = play.DropsTheIceOnBearing ?? (seat == MainTank ? 22f : 173f);
        return Off(Stage.Tornado(p), play.DropsTheIceFromTheTornadoBy ?? Stage.IceDropFromTheTornado, bearing);
    }

    private Vector2 TowardTheTornado(ScenarioProbe p, Vector2 spot) => Toward(spot, Stage.Tornado(p));

    // -- After Enumeration --

    private IEnumerable<Leg> AfterEnumeration()
    {
        var through = Straight(TeaP2HumanWalksStraight.AfterEnumeration);
        switch (seat)
        {
            case MainTank:
                if (!play.StaysOnTheIce)
                    yield return new(EnumerationGoesOff, MovesAfterEnumeration, p => IsTheIceTank(p) ? (Vector2?)MainTanksSpot : null) { WalksThrough = through };
                break;
            case OffTank:
                foreach (var leg in ThroughTheMines()) yield return leg;
                break;
            case PhysRangedDps when play.WalksOntoItsOwnMine:
                yield return new(EnumerationGoesOff, MovesAfterEnumeration, _ => minefieldUnderIt) { WalksThrough = through };
                yield break;
            case PhysRangedDps when play.ComesOntoTheOffTankBeforeTheMines:
                yield return new(EnumerationGoesOff, MovesAfterEnumeration, _ => null) { Onto = OffTank, WalksThrough = through };
                yield break;
        }
        if (seat == PhysRangedDps && play.SecondPassAt is null)
        {
            yield return new(EnumerationGoesOff, MovesAfterEnumeration, _ => Stage.PhysicalRangedsWait, TowardTheNearerLiveMine) { WalksThrough = through };
            yield return new(BothMinesHaveGoneOff, 0f, _ => null) { Onto = play.SecondPassOnto ?? OffTank, WalksThrough = through };
            yield break;
        }
        if (IsADamageDealer)
        {
            foreach (var leg in TheSecondPass(through)) yield return leg;
            yield break;
        }
        if (play.WandersOnceEnumerationHasGoneOff && seat != OffTank)
            yield return new(EnumerationGoesOff, MovesAfterEnumeration, TowardTheMiddleUnlessItTookTheIce);
    }

    private Vector2? TowardTheMiddleUnlessItTookTheIce(ScenarioProbe p)
        => seat == MainTank && IsTheIceTank(p) || p.Member(seat) is not { } me ? null : Flat(me.Position) + Toward(Flat(me.Position), Vector2.Zero) * WandersBy;

    private Vector2 MainTanksSpot => play.MainTankComesBackWithTheIceTo ?? play.MainTankHoldsBruteJusticeAt ?? Stage.NorthWall;

    // Its own mine first, the one cast under it, then whichever is still live, then its spot for the pass.
    private IEnumerable<Leg> ThroughTheMines()
    {
        if (play.NeverSetsOffTheMines) yield break;
        var (cue, beat) = play.SetsOffForTheMinesAsTheyLie ? (TheMinesLie, 0f) : (EnumerationGoesOff, MovesAfterEnumeration);
        toTheMines = new(cue, beat + play.SetsOffForTheMinesLateBy, _ => minefieldUnderIt);
        yield return toTheMines;
        yield return new($"{AMineHasGoneOff} 1", 0f, p => play.WalksPastTheOtherMine ? TheOtherMine(p) - new Vector2(0f, Stage.StepNorth) : TheNearestLiveMine(p) ?? Stage.OffTanksPassSpot);
        if (!play.WalksPastTheOtherMine) yield return new(BothMinesHaveGoneOff, 0f, _ => Stage.OffTanksPassSpot);
    }

    private Vector2 TheOtherMine(ScenarioProbe p)
        => Stage.Fight(p).MinefieldSpots.Select(Flat).MaxBy(spot => minefieldUnderIt is { } own ? Vector2.Distance(spot, own) : 0f);

    private static Vector2? TheNearestLiveMineTo(ScenarioProbe p, Vector2 from)
        => Stage.Fight(p).Mines.Laid.Where(mine => mine.WentOffAt is null).Select(mine => (Vector2?)Flat(mine.At)).MinBy(mine => Vector2.Distance(mine!.Value, from));

    private Vector2? TheNearestLiveMine(ScenarioProbe p) => p.Member(seat) is { } me ? TheNearestLiveMineTo(p, Flat(me.Position)) : null;

    private static Vector2 TowardTheNearerLiveMine(ScenarioProbe p, Vector2 spot) => TheNearestLiveMineTo(p, spot) is { } mine ? Toward(spot, mine) : Vector2.Zero;

    // M1 waits by A for a main tank away with the ice to stand still at the wall, M2 and R2 walk onto their healers; at the
    // play's own time or onto another support where it says.
    private IEnumerable<Leg> TheSecondPass(bool through)
    {
        var onto = play.SecondPassOnto ?? TeaP2BjccPlan.PassPartner(seat);
        if (play.SecondPassAt is { } at)
        {
            yield return SecondPassLeg(MissileCommandBegins, at, onto, through);
            yield break;
        }
        if (seat == MeleeDpsA && !play.DoesNotWaitForAnIcedMainTank)
        {
            yield return new(EnumerationGoesOff, MovesAfterEnumeration, p => Seat(Stage.Fight(p).IceTank) == MainTank ? Stage.MeleeOnesWait : null) { WalksThrough = through };
            yield return SecondPassLeg(TheMainTankStandsAtTheWall, MovesAfterEnumeration, onto, through);
            yield break;
        }
        yield return SecondPassLeg(EnumerationGoesOff, MovesAfterEnumeration, onto, through);
    }

    private Leg SecondPassLeg(string cue, float beat, PartyRole onto, bool through)
        => play.SecondPassTo is { } spot ? new(cue, beat, _ => spot) { WalksThrough = through } : new(cue, beat, _ => null) { Onto = onto, WalksThrough = through };

    // -- The second water and lightning --

    private IEnumerable<Leg> ToTheSecondWaterAndLightning()
    {
        if (seat.IsTank() || play.StaysWhereItPassed) yield break;
        yield return new(ItsColourIsOnBoth, play.StaysWhereItPassedFor, ItsEndSpot, TowardItsEdgeOnItsEndSpot) { WalksThrough = Straight(TeaP2HumanWalksStraight.ToItsEndSpot) };
        if (seat == MeleeDpsB) yield return new(BothMinesHaveGoneOff, 0f, _ => itsEndSpotClearOfAMine is not null ? Stage.MeleeTwosEnd : null);
    }

    private Vector2? ItsEndSpot(ScenarioProbe p)
    {
        var spot = TheEndSpots(p).GetValueOrDefault(seat);
        if (seat != MeleeDpsB || spot == Stage.B) return spot;
        foreach (var mine in Stage.Fight(p).Mines.Laid.Where(mine => mine.WentOffAt is null).Select(mine => Flat(mine.At)))
            if (Vector2.Distance(spot, mine) < MeleeTwoKeepsFromALiveMineBy)
                spot = mine + Toward(mine, spot) * MeleeTwoKeepsFromALiveMineBy;
        if (spot != Stage.MeleeTwosEnd) itsEndSpotClearOfAMine = spot;
        return spot;
    }

    // Each seat's spot for the second water and lightning, as its chat line names it: the tanks where they stand (an iced
    // main tank on its spot at the wall until it has stood still there), the first water's healer 4.3 y beside the main
    // tank (east of it, but west where that lies within 9 y of B or past r 18), the water's carrier on B, the other healer
    // on its west slot and R1 on its east slot, R2 on the one its carrier leaves, or, with neither left, back on its wait
    // by H2, and M1 and M2 on their spots out of both.
    private Dictionary<PartyRole, Vector2> TheEndSpots(ScenarioProbe p)
    {
        var fight = Stage.Fight(p);
        var settled = Seat(fight.IceTank) != MainTank || seen.ContainsKey(TheMainTankStandsAtTheWall);
        var mainTank = settled && p.Member(MainTank) is { } tank && tank.IsAlive() ? Flat(tank.Position) : MainTanksSpot;
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = mainTank, [OffTank] = Stage.OffTanksPassSpot, [MeleeDpsA] = Stage.MeleeOnesEnd, [MeleeDpsB] = Stage.MeleeTwosEnd,
        };
        var firstWater = new[] { RegenHealer, ShieldHealer }.FirstOrDefault(healer => p.Member(healer) is { } member && fight.Compressed.HasResistanceDown(member, TeaP2Element.Water),
            Stage.Scenario(p).State!.FirstWater[0]);
        var otherHealer = firstWater == RegenHealer ? ShieldHealer : RegenHealer;
        var carrier = Seat(fight.Compressed.Carrier(TeaP2Element.Water));
        spots[firstWater] = BesideTheMainTank(mainTank);
        spots[otherHealer] = carrier == otherHealer ? Stage.B : Stage.WestSlot;
        spots[PhysRangedDps] = carrier == PhysRangedDps ? Stage.B : Stage.EastSlot;
        spots[CasterDps] = carrier == CasterDps ? Stage.B : carrier == otherHealer ? Stage.WestSlot : carrier == PhysRangedDps ? Stage.EastSlot : Stage.RightPartner;
        if (carrier is MeleeDpsA or MeleeDpsB) spots[carrier.Value] = Stage.B;
        return spots;
    }

    private static Vector2 BesideTheMainTank(Vector2 mainTank)
    {
        var east = mainTank + new Vector2(BesideTheMainTankBy, 0f);
        var spot = Vector2.Distance(east, Stage.B) < ShortOfTheWaterBy || east.Length() > NoFurtherOutThan ? mainTank - new Vector2(BesideTheMainTankBy, 0f) : east;
        return spot.Length() > NoFurtherOutThan ? spot / spot.Length() * NoFurtherOutThan : spot;
    }

    private Vector2 TowardItsEdgeOnItsEndSpot(ScenarioProbe p, Vector2 spot)
    {
        var fight = Stage.Fight(p);
        var spots = TheEndSpots(p);
        if (p.Member(seat) is not { } me) return Vector2.Zero;
        if (fight.Compressed.HasResistanceDown(me, TeaP2Element.Water)) return Toward(spot, spots[MainTank]);
        var mine = fight.Nisi.Held(me);
        var others = PerRole.All.Where(other => other != seat && p.Member(other) is { } member && member.IsAlive() && fight.Nisi.Held(member) != mine).ToList();
        return others.Count == 0 ? Vector2.Zero : Toward(spot, others.Select(other => spots[other]).MinBy(other => Vector2.Distance(other, spot)));
    }

    // -- What it sees for itself --

    private void PlayMissileCommand(ScenarioProbe p, Vector2 at)
    {
        if (p.Time < MissileCommandStarts) return;
        seen.TryAdd(MissileCommandBegins, MissileCommandStarts);
        stoodAsItSaw.TryAdd(MissileCommandBegins, at);
        var fight = Stage.Fight(p);
        if (missileUnderIt is null && seen.ContainsKey(EarthMissilesCast) && UnderIt(fight.EarthMissileSpots, at) is { } missile)
        {
            missileUnderIt = missile;
            Saw(AMissileUnderIt, p, at);
        }
        if (minefieldUnderIt is null && seen.ContainsKey(MinefieldCast) && UnderIt(fight.MinefieldSpots, at) is { } minefield)
        {
            minefieldUnderIt = minefield;
            Saw(TheMinefieldUnderIt, p, at);
        }
        if (fight.Enumerations.Marked.Count > 0 || fight.IceTank is not null) Saw(TheMarkers, p, at);
        var spent = fight.Mines.Laid.Count(mine => mine.WentOffAt is not null);
        for (var i = 1; i <= spent; i++) Saw($"{AMineHasGoneOff} {i}", p, at);
        if (fight.Mines.Laid.Count > 0 && spent == fight.Mines.Laid.Count) Saw(BothMinesHaveGoneOff, p, at);
        WatchTheMainTank(p, fight, at);
        TheSecondPassOfItsColour(p, fight, at);
        PressForTheMines(p, fight, at);
    }

    private static Vector2? UnderIt(IEnumerable<Vector3> spots, Vector2 at)
    {
        foreach (var spot in spots.Select(Flat))
            if (Vector2.Distance(spot, at) <= UnderItWithin) return spot;
        return null;
    }

    // Once Enumeration has gone off: at once, unless the main tank took the ice, then once it has stood still at the wall
    // out of the ice.
    private void WatchTheMainTank(ScenarioProbe p, TeaP2BruteJusticeAndCruiseChaser fight, Vector2 at)
    {
        if (p.Member(MainTank) is not { } mainTank) return;
        var there = Flat(mainTank.Position);
        if (Vector2.Distance(there, mainTankLastAt) > StandsStillWithin || float.IsNaN(mainTankStillSince)) mainTankStillSince = p.Time;
        mainTankLastAt = there;
        if (!seen.ContainsKey(EnumerationGoesOff) || seen.ContainsKey(TheMainTankStandsAtTheWall) || !mainTank.IsAlive()) return;
        if (Seat(fight.IceTank) == MainTank)
        {
            var inTheIce = fight.Ice.LandedOn is { } ice && Vector2.Distance(there, Flat(ice)) <= P2Geometry.SmallIceRadius;
            if (inTheIce || p.Time - mainTankStillSince < AMainTankStandsStillFor) return;
        }
        Saw(TheMainTankStandsAtTheWall, p, at);
    }

    // From the pass's start until its colour is on both it and a seat of the other group, the seat it passes with is no
    // mistake to touch; once it is, it walks onto that seat no more.
    private void TheSecondPassOfItsColour(ScenarioProbe p, TeaP2BruteJusticeAndCruiseChaser fight, Vector2 at)
    {
        var me = p.Member(seat)!;
        var onBoth = fight.Nisi.Held(me) is { } colour && PerRole.All.Any(other => IsADamageDealer != TeaP2BjccPlan.DamageDealers.Contains(other)
                                                                                  && p.Member(other) is { } member && member.IsAlive() && fight.Nisi.Held(member) == colour);
        if (onBoth && seen.ContainsKey(EnumerationGoesOff)) Saw(ItsColourIsOnBoth, p, at);
        var with = IsADamageDealer ? play.SecondPassOnto ?? TeaP2BjccPlan.PassPartner(seat) : TeaP2BjccPlan.PassPartner(seat);
        var begun = seen.ContainsKey(EnumerationGoesOff) || (play.SecondPassAt is { } passesAt && p.Time >= MissileCommandStarts + passesAt);
        if (onBoth && begun && (walksOnto == with || thenOnto == with))
        {
            (walksOnto, thenOnto, goal) = (null, null, null);
            theRestOfTheWay.Clear();
        }
        passesWith = begun && !onBoth ? with : null;
    }

    private void PressForTheMines(ScenarioProbe p, TeaP2BruteJusticeAndCruiseChaser fight, Vector2 at)
    {
        if (pressedForTheMines || toTheMines is not { SetOff: true } || play.Presses == TeaP2HumanPresses.Never || !Stage.Scenario(p).State!.Plan.HumanTanks) return;
        var reach = P2Geometry.MineStep + PressesRampartBeforeItsFirstMineBy * speed;
        if (!fight.Mines.Laid.Any(mine => mine.WentOffAt is null && Vector2.Distance(Flat(mine.At), at) <= reach)) return;
        pressedForTheMines = true;
        TopP6HumanMitigation.PressNow(p.World, [TopP6HumanMitigation.Rampart]);
    }

    // The circles it walks round: the missiles' and the minefield's while they show, a live mine's and its blast's but for
    // the off tank, and the tornado's reach while it checks but for the ice tank.
    private IEnumerable<(Vector2 Centre, float Radius)> TheCirclesOfMissileCommand(ScenarioProbe p)
    {
        if (p.Time < MissileCommandStarts) yield break;
        var fight = Stage.Fight(p);
        var now = p.Time - MissileCommandStarts;
        if (fight.Tornadoes.FirstOrDefault(each => !each.Gone) is { Frozen: false } tornado && p.Time >= tornado.FirstChecksAt && !IsTheIceTank(p) && !play.ComesWithinTheTornadosReach)
            yield return (Flat(tornado.Centre), P2Geometry.TornadoReach + KeepsOutOfTheTornadosReachBy);
        if (now is >= TheMissilesAreCastAt and < TheMissilesAreDecidedAt)
            foreach (var spot in fight.EarthMissileSpots) yield return (Flat(spot), AMissileReaches + KeepsOutOfACircleBy);
        if (now is >= TheMinefieldIsCastAt and < TheMinefieldIsDecidedAt)
            foreach (var spot in fight.MinefieldSpots) yield return (Flat(spot), AMissileReaches + KeepsOutOfACircleBy);
        if (seat == OffTank || play.WalksOntoItsOwnMine) yield break;
        foreach (var mine in fight.Mines.Laid.Where(mine => mine.WentOffAt is null))
            yield return (Flat(mine.At), play.ComesOntoTheOffTankBeforeTheMines ? P2Geometry.MineStep + KeepsOutOfACircleBy : AMinesBlastReaches + KeepsOutOfABlastBy);
    }
}
