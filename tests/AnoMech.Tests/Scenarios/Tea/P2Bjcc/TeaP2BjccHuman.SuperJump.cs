using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// When a seat that baits Super Jump leaves the line-up for its bait.
public enum TeaP2HumanCrosses { WithTheFirstMove, AfterThePunch, AsSuperJumpsBarShows, Never }

// What a seat Brute Justice has landed on does: steps 6.6 y along the rim as the strat does, the other way round, as
// the strat does but 5 y, or stays where he landed.
public enum TeaP2HumanSteps { AsTheStratDoes, CounterClockwise, FiveYalms, Stays }

// When one of the five walks west, out of the ray's reach.
public enum TeaP2HumanWalksWest { AsSuperJumpsBarShows, OnceHeHasLanded, Never }

// A tank's cooldown for Double Rocket Punch: half a second after the bar shows, or never.
public enum TeaP2HumanPresses { OnTime, Never }

internal sealed partial record TeaP2BjccHumanPlay
{
    public TeaP2HumanPresses Presses { get; init; }

    // The main tank holds Brute Justice here for the punch, and stays; null: the strat's spot at the west wall.
    public Vector2? HoldsBruteJusticeAt { get; init; }

    // A tank waits on the line-up until the punch's bar shows, and only then walks to its spot for it.
    public bool LeavesTheLineUpAsThePunchsBarShows { get; init; }

    // The off tank stands this far from the main tank's spot, toward the middle; null: on its own spot.
    public float? StandsOffTheMainTankBy { get; init; }

    // A tank walks here once the punch has landed; null: it stays at the wall.
    public Vector2? LeavesTheWallAfterThePunchFor { get; init; }

    // One of the five stands here for the punch, and goes on from there; null: on its spot.
    public Vector2? StandsForThePunchAt { get; init; }

    // Where it baits Super Jump. Null: R1 the strat's spot at the east wall, any other seat nowhere: a seat that baits
    // goes there in place of its own spots.
    public Vector2? BaitsSuperJumpAt { get; init; }

    public TeaP2HumanCrosses Crosses { get; init; }

    public TeaP2HumanSteps Steps { get; init; }

    public TeaP2HumanWalksWest WalksWest { get; init; }

    // One of the five walks to the middle once it sees the ray's second hit.
    public bool WalksIntoTheRayAfterItsSecondHit { get; init; }

    // In a run from an earlier part, when it leaves the Gavel line-up for its first spot of the part, ahead of the bots;
    // null: as the part sends the bots off it, half a second in.
    public float? LeavesTheGavelLineUpAt { get; init; }
}

// The Super Jump part from a start there, on the Gavel line-up. It sees Double Rocket Punch's bar and its hit, Super
// Jump's bar, Brute Justice land, the ray's hits, and where everyone and both bosses stand. Half a second into the
// part, or when its play has it leave the line-up, the tanks walk to the west wall, the five to their spots south of the
// bosses, R1 to the east wall; half a second after Super Jump's bar shows the five walk west; a tenth after he lands on
// it R1 steps along the rim, 6.6 y from him, 75 degrees clockwise of the line from him to his target, or the other way
// when that spot lies past r 19, or toward the middle when that one does too. A tank on a tank's job presses Rampart
// half a second after the punch's bar shows, or its job's own long cooldown while Rampart still recasts from the mines.
//
// A yalm toward a rule's edge: the main tank toward Brute Justice and the off tank away from the main tank, for the
// punch; the five toward the main tank's spot for the punch, and toward the east wall once west; R1 toward Brute
// Justice on its bait, and toward the ray's line once beside him.
internal sealed partial class TeaP2BjccHuman
{
    private const string ItsFirstMove = "its first move";
    private const string PunchBar = "punch bar", PunchLands = "punch lands", JumpBar = "jump bar", Landing = "landing", RayHit = "ray hit";
    private const float TheBotsLeaveTheLineUpAfter = 0.5f;
    private const float PressesAfterTheBarShows = 0.5f;
    private const float StepsAlongTheRimBy = 6.6f, StepsShortBy = 5f, StepsOffTheRaysLineBy = 75f, StepsNoFurtherOutThan = 19f;
    private const float LandedOnItWithin = 1f;

    private bool pressedForThePunch;

    // Brute Justice came down where it stood as he landed; null until he has.
    public bool? HeLandedOnIt { get; private set; }

    private static IEnumerable<((string Kind, uint ActionId) Row, string Cue)> SuperJumpsCues() =>
    [
        (("cast", P2ActionId.DoubleRocketPunch), PunchBar),
        (("ability", P2ActionId.DoubleRocketPunch), PunchLands),
        (("cast", P2ActionId.SuperJump), JumpBar),
        (("ability", P2ActionId.SuperJumpLanding), Landing),
        (("ability", P2ActionId.ApocalypticRayHit), RayHit),
    ];

    private IEnumerable<Leg> ThroughSuperJump()
    {
        seen[ItsFirstMove] = play.LeavesTheGavelLineUpAt ?? parts.Start(TeaP2BjccPart.SuperJump) + TheBotsLeaveTheLineUpAfter;
        if (!seat.IsTank()) return ItsBait is { } bait ? ToItsBaitAndAside(bait) : WithTheFive();
        var (cue, beat) = play.LeavesTheLineUpAsThePunchsBarShows ? (PunchBar, 0f) : (ItsFirstMove, 0f);
        Leg toTheWall = seat == MainTank ? new(cue, beat, _ => play.HoldsBruteJusticeAt ?? Stage.ForThePunch[MainTank], TowardBruteJustice)
            : new(cue, beat, _ => OffTanksSpot, AwayFromTheMainTank);
        return play.LeavesTheWallAfterThePunchFor is { } leavesFor ? [toTheWall, new(PunchLands, 0f, _ => leavesFor)] : [toTheWall];
    }

    private Vector2? ItsBait => play.BaitsSuperJumpAt ?? (seat == PhysRangedDps ? Stage.ForThePunch[PhysRangedDps] : null);

    private Vector2 OffTanksSpot
    {
        get
        {
            if (play.StandsOffTheMainTankBy is not { } apart) return Stage.ForThePunch[OffTank];
            var mainTank = Stage.ForThePunch[MainTank];
            return mainTank - Vector2.Normalize(mainTank) * apart;
        }
    }

    private IEnumerable<Leg> ToItsBaitAndAside(Vector2 bait)
    {
        var leaves = play.Crosses switch
        {
            TeaP2HumanCrosses.WithTheFirstMove => (Cue: ItsFirstMove, Beat: 0f),
            TeaP2HumanCrosses.AfterThePunch => (PunchLands, 0f),
            TeaP2HumanCrosses.AsSuperJumpsBarShows => (JumpBar, 0f),
            _ => ((string Cue, float Beat)?)null,
        };
        if (leaves is { } crossing) yield return new(crossing.Cue, crossing.Beat, _ => bait, TowardBruteJustice);
        yield return new(Landing, 0.1f, Aside, TowardTheRaysLine);
    }

    private IEnumerable<Leg> WithTheFive()
    {
        yield return new(ItsFirstMove, 0f, _ => play.StandsForThePunchAt ?? Stage.ForThePunch[seat], TowardTheMainTanksSpot);
        var leaves = play.WalksWest switch
        {
            TeaP2HumanWalksWest.AsSuperJumpsBarShows => (Cue: JumpBar, Beat: 0.5f),
            TeaP2HumanWalksWest.OnceHeHasLanded => (Landing, 0.1f),
            _ => ((string Cue, float Beat)?)null,
        };
        if (leaves is { } west) yield return new(west.Cue, west.Beat, _ => Stage.PastTheRay[seat], TowardTheEastWall);
        if (play.WalksIntoTheRayAfterItsSecondHit) yield return new($"{RayHit} 2", 0f, _ => Vector2.Zero);
    }

    // Once he has landed on it: the strat's rule, unless it steps the other way round whatever the rim.
    private Vector2? Aside(ScenarioProbe p)
    {
        if (HeLandedOnIt != true || play.Steps == TeaP2HumanSteps.Stays) return null;
        var landed = Flat(Stage.Fight(p).BruteJustice.Position());
        var towardTheRay = TeaP2BjccLpduAiTests.Bearing(landed, TheRaysWay(p, landed));
        var by = play.Steps == TeaP2HumanSteps.FiveYalms ? StepsShortBy : StepsAlongTheRimBy;
        var clockwise = TeaP2BjccLpduAiTests.Off(landed, by, towardTheRay + StepsOffTheRaysLineBy);
        var counterClockwise = TeaP2BjccLpduAiTests.Off(landed, by, towardTheRay - StepsOffTheRaysLineBy);
        if (play.Steps == TeaP2HumanSteps.CounterClockwise) return counterClockwise;
        var towardTheMiddle = TeaP2BjccLpduAiTests.Off(landed, by, TeaP2BjccLpduAiTests.Bearing(landed, Vector2.Zero));
        return clockwise.Length() <= StepsNoFurtherOutThan ? clockwise : counterClockwise.Length() <= StepsNoFurtherOutThan ? counterClockwise : towardTheMiddle;
    }

    // A point the ray's line runs through from where he landed: his target, or with none alive the way he faces.
    private static Vector2 TheRaysWay(ScenarioProbe p, Vector2 landed)
    {
        var bruteJustice = Stage.Fight(p).BruteJustice;
        if (bruteJustice.Target is { } target && target.IsAlive()) return Flat(target.Position);
        var faces = bruteJustice.Enemy!.Rotation;
        return landed + new Vector2(MathF.Sin(faces), MathF.Cos(faces));
    }

    // -- Its yalm toward a rule's edge --

    private static Vector2 TowardBruteJustice(ScenarioProbe p, Vector2 spot) => Toward(spot, Flat(Stage.Fight(p).BruteJustice.Position()));

    private static Vector2 AwayFromTheMainTank(ScenarioProbe p, Vector2 spot) => Toward(Stage.ForThePunch[MainTank], spot);

    private static Vector2 TowardTheMainTanksSpot(ScenarioProbe p, Vector2 spot) => Toward(spot, Stage.ForThePunch[MainTank]);

    private static Vector2 TowardTheEastWall(ScenarioProbe p, Vector2 spot)
        => Toward(spot, p.Member(PhysRangedDps) is { } r1 && r1.IsAlive() ? Flat(r1.Position) : Stage.ForThePunch[PhysRangedDps]);

    // Round where he landed, toward the ray's line.
    private static Vector2 TowardTheRaysLine(ScenarioProbe p, Vector2 spot)
    {
        var landed = Flat(Stage.Fight(p).BruteJustice.Position());
        var along = Toward(landed, TheRaysWay(p, landed));
        var across = Toward(Vector2.Zero, new Vector2(landed.Y - spot.Y, spot.X - landed.X));
        return Vector2.Dot(across, along) >= 0f ? across : -across;
    }

    private void PlaySuperJump(ScenarioProbe p)
    {
        if (HeLandedOnIt is null && stoodAsItSaw.TryGetValue(Landing, out var stood))
            HeLandedOnIt = Vector2.Distance(Flat(Stage.Fight(p).BruteJustice.Position()), stood) < LandedOnItWithin;
        PressForThePunch(p);
    }

    // -- Its button --

    private void PressForThePunch(ScenarioProbe p)
    {
        if (pressedForThePunch || !seat.IsTank() || play.Presses == TeaP2HumanPresses.Never || !seen.TryGetValue(PunchBar, out var shown)) return;
        if (!Stage.Scenario(p).State!.Plan.HumanTanks) return;
        if (p.Time < shown + PressesAfterTheBarShows + late) return;
        pressedForThePunch = true;
        PressATanksCooldown(p);
    }
}
