using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

public abstract partial class AaiStaticePartyFinderAi
{
    private const float FirstTrapAmongDarts = 123.91f;
    private const float BombsAreSpent = 121.6f;
    private const float WaitsOutsideTheMiddleBomb = 14.5f, WaitsInTheMiddle = 1f;
    private const float JustInsideTheColour = 0.6f, RoomInTheColour = 1.2f, RoomIsWorth = 2f;

    private static readonly ILookup<AaiColour, (Vector2 Spot, float Room)> TheBoard =
        (from x in Enumerable.Range(-37, 75) from z in Enumerable.Range(-37, 75) select new Vector2(x, z) / 2f).Where(spot => spot.Length() <= FarthestOut)
        .Select(spot => (Spot: spot, Room: MathF.Min(FromTheNextColour(spot), RoomInTheColour))).Where(cell => cell.Room >= JustInsideTheColour).ToLookup(cell => AaiDartboard.ColourAt(cell.Spot));

    private Vector2? gathersAt;

    private void TheFirstDartboard()
    {
        moves.Move(82.5f, AroundHer);
        if (state.Trap(2) == AaiTrap.Stack) StackOnThreeColours();
        else SpreadOnThreeColours();
        moves.Move(125.8f, AroundHer);
    }

    private IReadOnlyList<Vector2> TurnedBombs => state.TurningBombs.LitSpots(state.RingSteps);

    private void SpreadOnThreeColours()
    {
        moves.Move(111.6f, Spots);
        clock.Every(LooksEvery, 116f, FirstTrapAmongDarts - 1.2f, () => looks.Send(Spots()));

        IAiMove Spots() => Spread(TurnedBombs, FirstDartsColours());
    }

    private void StackOnThreeColours()
    {
        moves.Move(111.6f, () => Together(WhereTheyWait()));
        clock.Every(LooksEvery, 116f, BombsAreSpent - 0.4f, () => looks.Send(ClearOfTheTurnedBombs()));
        clock.Every(LooksEvery / 2f, BombsAreSpent, FirstTrapAmongDarts + 0.3f, () => looks.Send(OnTheirOwnCells()));
    }

    private IReadOnlyDictionary<PartyRole, AaiColour> FirstDartsColours()
    {
        var colours = new Dictionary<PartyRole, AaiColour>
        {
            [PartyRole.MainTank] = AaiColour.Blue, [PartyRole.RegenHealer] = AaiColour.Yellow, [PartyRole.MeleeDpsA] = AaiColour.Red, [PartyRole.PhysRangedDps] = AaiColour.Red,
        };
        if (AaiStaticeState.Dps.All(state.FirstDarts.Contains))
            colours[PartyRole.MeleeDpsA] = state.FirstDarts.Contains(PartyRole.MainTank) ? AaiColour.Yellow : AaiColour.Blue;
        return state.FirstDarts.ToDictionary(role => role, role => colours[role]);
    }

    private Vector2 WhereTheyWait()
    {
        var ring = TurnedBombs.Where(bomb => bomb != Vector2.Zero).ToList();
        if (!state.TurningBombs.Holds(AaiBombs.Middle)) return -Vector2.Normalize(ring.Aggregate((sum, bomb) => sum + bomb)) * WaitsInTheMiddle;
        return Enumerable.Range(0, 12).Select(line => Geometry.At(30f * line, WaitsOutsideTheMiddleBomb)).MaxBy(spot => MathF.Round(ring.Min(bomb => Vector2.Distance(spot, bomb)), 1));
    }

    private IAiMove ClearOfTheTurnedBombs()
    {
        gathersAt = WithTheHuman(gathersAt ?? WhereTheyWait(), TurnedBombs);
        return Together(gathersAt.Value);
    }

    private IAiMove OnTheirOwnCells()
    {
        var around = humanStandsAt ?? gathersAt ?? WhereTheyWait();
        gathersAt = around;
        if (around.Length() > WaitsOutsideTheMiddleBomb) around = Vector2.Normalize(around) * WaitsOutsideTheMiddleBomb;
        var darts = FirstDartsColours();
        if (world.Party.FirstHuman is { } human && darts.ContainsKey(human) && humanStandsAt is { } stands) darts = WithTheHumansColour(darts, human, AaiDartboard.ColourAt(stands));
        return Each(role => darts.TryGetValue(role, out var colour) ? NearestOf(colour, around) : around + new Vector2(BesideEachOther, 0f));
    }

    private static Vector2 NearestOf(AaiColour colour, Vector2 around) => TheBoard[colour].MinBy(cell => Vector2.Distance(cell.Spot, around) + RoomIsWorth * (RoomInTheColour - cell.Room)).Spot;

    private const float ChainsComeOn = 235.68f;
    private const float FireworksGoOff = 240.80f, DartsHaveLanded = 241.4f;
    private const float ToTheEnd = 95f, ShortOfTheEnd = 86f, PastTheEnd = 130f, PastTheArmAhead = 130f;
    private const float EndStandsOut = 18.3f, PairStandsOut = 18.5f, PassesAt = 10f, NotYetPast = 13.2f;
    private const float BesideTheArmsLine = 5f, OffTheArmsLine = 0.8f, CloseToTheArmsLine = 0.3f;
    private const float PairReachesWell = 2.6f, PairStandsWithin = 2f, TooFarAcross = 1.6f, FarthestAcross = 5f;
    private const float OutsideTheInnerRing = 12.8f;
    private const float DecidedOnceOut = 3f;
    private const float WaitsForTheHumanUntil = 236.8f;

    private void TheLastDartboard()
    {
        moves.Move(213.0f, AroundHer);
        moves.Move(225.3f, () => Together(Vector2.Zero));
        clock.Every(LooksEvery, 233f, ChainsComeOn - 0.3f, () => looks.Send(BesideItsPartner(state.LastChained)));
        clock.Every(LooksEvery / 2f, ChainsComeOn + 0.15f, FireworksGoOff - 0.1f, () => looks.Send(BehindTheArm()));
        clock.Every(LooksEvery / 2f, DartsHaveLanded, 245.2f, () => looks.Send(OutOfTheArmsWay()));
        moves.Move(245.6f, AroundHer);
    }

    private float TheArmsLine => state.Arms.BetweenTheAllowed(state.Forbidden);

    private IAiMove BesideItsPartner(IReadOnlyList<PartyRole> chained)
    {
        if (world.Party.FirstHuman is not { } human || !chained.Contains(human) || humanStandsAt is not { } stands || stands.Length() > DecidedOnceOut) return Each(_ => null);
        return AiMove.Single(chained.First(role => role != human), stands + new Vector2(BesideEachOther, 0f));
    }

    private float SideOf(PartyRole role) => state.LastChained.Contains(role) ? SideOnTheChain(role) : SideInThePair(role);

    private float OwnSide(PartyRole role) => GoClockwiseOfTheArm.Contains(role) ? 1f : -1f;

    private float SideOnTheChain(PartyRole role) => TheHumansSide(state.LastChained) is { } humans ? humans.Role == role ? humans.Side : -humans.Side : OwnSide(role);

    private float SideInThePair(PartyRole role)
    {
        var partner = Cardinals.Keys.Except(state.LastChained).First(one => one != role);
        var partners = TheHumansSide([partner])?.Side;
        if (state.LastDarts.Where(state.LastChained.Contains).ToList() is not [var chained]) return -partners ?? OwnSide(role);
        if (state.LastDarts.Contains(partner)) return -partners ?? -SideInThePair(partner);
        if (chained == world.Party.FirstHuman) return -SideOfTheHumansDart(chained);
        var across = -SideOnTheChain(chained);
        return partners is { } side && side != across && MathF.Abs(FromTheArmsLine(HumansSpot!.Value).Aside) > TooFarAcross ? side : across;
    }

    private float SideOfTheHumansDart(PartyRole human)
    {
        if (humanStandsAt is { } stands && stands.Length() >= DecidedOnceOut)
            foreach (var side in new[] { 1f, -1f })
                if (AaiDartboard.ColourAt(stands) == ColourOf(side)) return side;
        return SideOf(human);
    }

    private AaiColour ColourOf(float side) => AaiDartboard.ColourAt(BesideTheLine(PairStandsOut, side));

    private Vector2 BesideTheLine(float along, float aside) => Geometry.At(TheArmsLine, along) + Geometry.At(TheArmsLine + 90f, aside);

    private (float Along, float Aside) FromTheArmsLine(Vector2 spot) => (Vector2.Dot(spot, Geometry.At(TheArmsLine, 1f)), Vector2.Dot(spot, Geometry.At(TheArmsLine + 90f, 1f)));

    private Vector2 InThePair(PartyRole role)
    {
        var side = SideInThePair(role);
        var plan = BesideTheLine(PairStandsOut, side * OffTheArmsLine);
        if (world.Party.FirstHuman is not { } human || state.LastChained.Contains(human) || HumansSpot is not { } at || at.Length() < DecidedOnceOut) return plan;
        var (along, aside) = FromTheArmsLine(at);
        if (along < 0f || MathF.Abs(aside) > FarthestAcross || Vector2.Distance(at, plan) <= PairStandsWithin) return plan;
        if (!state.LastDarts.Contains(role)) return BesideTheLine(MathF.Min(along, PairStandsOut) - BesideEachOther, aside);
        var least = side * aside < 0f ? Math.Clamp(PairReachesWell - MathF.Abs(aside), CloseToTheArmsLine, OffTheArmsLine) : OffTheArmsLine;
        return BesideTheLine(Math.Clamp(along, OutsideTheInnerRing, PairStandsOut), side * MathF.Max(side * aside, least));
    }

    private float EndOf(PartyRole role)
    {
        if (!state.LastDarts.Contains(role)) return ToTheEnd;
        var other = state.LastDarts.First(one => one != role);
        var others = other == world.Party.FirstHuman ? SideOfTheHumansDart(other) : SideOf(other);
        return others == SideOnTheChain(role) ? ShortOfTheEnd : ToTheEnd;
    }

    private (PartyRole Role, float Side)? TheHumansSide(IReadOnlyList<PartyRole> among)
    {
        if (world.Party.FirstHuman is not { } human || !among.Contains(human) || HumansSpot is not { } at || at.Length() < DecidedOnceOut) return null;
        return (human, FromTheArmsLine(at).Aside < 0f ? -1f : 1f);
    }

    private bool RunsAheadOfTheArm(PartyRole role) => SideOf(role) == state.Arms.Way;

    private bool WaitsForTheHumanToChoose(PartyRole role) =>
        clock.Now < WaitsForTheHumanUntil && state.LastChained.Contains(role) && world.Party.FirstHuman is { } human && state.LastChained.Contains(human) && TheHumansSide(state.LastChained) is null;

    private IAiMove BehindTheArm() => Each(role =>
    {
        if (WaitsForTheHumanToChoose(role)) return null;
        var side = SideOf(role);
        if (!state.LastChained.Contains(role)) return InThePair(role);
        return RunsAheadOfTheArm(role) ? Geometry.At(TheArmsLine + side * EndOf(role), EndStandsOut) : RoundTheArmBehind(role, side);
    });

    private Vector2 RoundTheArmBehind(PartyRole role, float side)
    {
        var passes = Geometry.At(TheArmsLine + side * PastTheArmAhead, PassesAt);
        var at = world.Party.Living(role)?.Position.Flat() ?? Vector2.Zero;
        return clock.Now < 237.2f && at.Length() < NotYetPast ? passes : Geometry.At(TheArmsLine + side * EndOf(role), EndStandsOut);
    }

    private IAiMove OutOfTheArmsWay() => Each(role =>
    {
        var side = SideOf(role);
        if (!state.LastChained.Contains(role)) return Geometry.At(TheArmsLine + side * BesideTheArmsLine, InTheSlice);
        return Geometry.At(TheArmsLine + side * (RunsAheadOfTheArm(role) ? PastTheEnd : ToTheEnd), EndStandsOut);
    });
}
