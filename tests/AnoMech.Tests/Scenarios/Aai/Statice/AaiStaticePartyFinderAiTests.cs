using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Game;
using AnoMech.Scenarios.Aai.Statice;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Tests;

// Where the party finder strats send their bots, beyond what a clean run shows.
public class AaiStaticePartyFinderAiTests
{
    private const int Eu = 0, Na = 1;

    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];

    // EU goes from south of her to north of her together, NA from its own sides into the middle.
    [Test]
    public void EachStratMarchesIntoTheStackItsOwnWay([Values(Eu, Na)] int strat)
    {
        Dictionary<PartyRole, Vector2> from = [], to = [];
        At(AaiStaticePart.Balloons, strat, 164f, o => o.SecondGunFirst = AaiTrap.Spread, (160.8f, p => from = Everyone(p)), (163.5f, p => to = Everyone(p)));

        Assert.Multiple(() =>
        {
            foreach (var (seat, bearing) in new[] { (MainTank, 0f), (RegenHealer, 90f), (MeleeDpsA, 180f), (PhysRangedDps, 270f) })
            {
                Assert.That(Vector2.Distance(from[seat], strat == Eu ? new(0f, 5f) : Geometry.At(bearing, 12f)), Is.LessThan(1f), $"{seat} waits at {from[seat]}");
                Assert.That(Vector2.Distance(to[seat], strat == Eu ? new(0f, -7f) : Vector2.Zero), Is.LessThan(1f), $"{seat} ends at {to[seat]}");
            }
        });
    }

    // Clockwise of the arm between the allowed colours go EU's DPS and NA's supports.
    [Test]
    public void EachStratHasItsOwnSideOfTheArm([Values(Eu, Na)] int strat, [Values] AaiColour forbidden, [Values] AaiTurn turn)
    {
        Dictionary<PartyRole, Vector2> stand = [];
        var line = 0f;
        At(AaiStaticePart.LastDartboard, strat, 241.6f, o =>
        {
            (o.Forbidden, o.ArmsTurn) = (forbidden, turn);
            o.LastFireworks[MainTank] = o.LastFireworks[PhysRangedDps] = AaiFirework.Chain;
            o.LastDarts[MainTank] = o.LastDarts[MeleeDpsA] = AaiDart.Yes;
        }, (240.7f, p =>
        {
            stand = Everyone(p);
            line = State(p).Arms.BetweenTheAllowed(forbidden);
        }));

        foreach (var seat in Seats)
        {
            var isClockwise = MathF.Sin((Geometry.Bearing(stand[seat]) - line) * MathF.PI / 180f) > 0f;
            Assert.That(isClockwise, Is.EqualTo((strat == Eu) == AaiStaticeState.Dps.Contains(seat)), $"{seat}");
        }
    }

    // ---- beside a player with a mind of its own

    [Test]
    public void ABotLeavesItsSideToAPlayerWhoSpreadsThere()
    {
        Dictionary<PartyRole, Vector2> stand = [];
        Beside(RegenHealer, AaiStaticePart.Pull, 43.2f, o => o.FirstGunFirst = AaiTrap.Spread, [(37f, _ => new(0f, -7f))], (42.2f, p => stand = Everyone(p)));
        foreach (var bot in Seats.Where(seat => seat != RegenHealer)) Assert.That(Vector2.Distance(stand[bot], stand[RegenHealer]), Is.GreaterThan(6.4f), $"{bot}");
    }

    [Test]
    public void TheBotsStackWhereAPlayerWaits()
        => Beside(PhysRangedDps, AaiStaticePart.Pull, 43.2f, o => o.FirstGunFirst = AaiTrap.Stack, [(37f, _ => new(9f, -9f))]);

    // A step to and fro is still one place to stand.
    [Test]
    public void TheBotsStackWithAPlayerWhoShuffles([Values(MainTank, RegenHealer, MeleeDpsA, PhysRangedDps)] PartyRole player, [Values(0.25f, 0.4f)] float every)
        => Beside(player, AaiStaticePart.Pull, 43.2f, o => o.FirstGunFirst = AaiTrap.Stack,
            [.. Enumerable.Range(0, (int)(6.2f / every)).Select(step => (37f + step * every, (Func<ScenarioProbe, Vector2>)(_ => new(9f + step % 2 * 0.6f, -9f))))]);

    [Test]
    public void TheBotsStackWithAPlayerAmongTheBombs()
        => Beside(PhysRangedDps, AaiStaticePart.Pull, 75.4f, o => (o.FirstGunFirst, o.FirstLit) = (AaiTrap.Spread, [1, 2, 3]), [(64f, _ => new(-12f, 6f))]);

    // With the middle one not among those that go off there is no better place.
    [Test]
    public void TheBotsGatherInTheMiddleOfTheBoardWithNoBombThere()
    {
        Dictionary<PartyRole, Vector2> stand = [];
        At(AaiStaticePart.FirstDartboard, Eu, 126.5f, o => (o.SecondGunFirst, o.TurningLit) = (AaiTrap.Stack, [1, 2, 3]), (120f, p => stand = Everyone(p)));
        Assert.That(stand.Values.Select(at => at.Length()), Has.All.LessThan(3f));
    }

    // A player who waits in the middle, on a line between two slices or in the middle of one stays there, whichever colour that makes its dart's.
    [Test]
    public void TheBotsGatherWithAPlayerOnTheFirstDartboard([Values] bool theMiddleOneGoesOff, [Values(0f, 15f)] float offTheLines, [Values] AaiDart dart)
        => Beside(PhysRangedDps, AaiStaticePart.FirstDartboard, 126.5f, o =>
        {
            (o.SecondGunFirst, o.TurningLit) = (AaiTrap.Stack, theMiddleOneGoesOff ? [0, 1, 2] : [1, 2, 3]);
            o.FirstDarts[PhysRangedDps] = dart;
        }, [(114f, p =>
        {
            var lit = State(p).TurningBombs.LitSpots(State(p).RingSteps);
            return Enumerable.Range(0, 12).Select(line => Geometry.At(30f * line + offTheLines + 3f, theMiddleOneGoesOff ? 14.3f : 13.2f))
                .Where(spot => lit.All(bomb => Vector2.Distance(bomb, spot) > 12.4f)).MaxBy(spot => Vector2.Distance(spot, At(p, MainTank)));
        })]);

    [Test]
    public void TheBotsGatherWithAPlayerInTheMiddleOfTheBoard([Values(0.6f, 2.4f)] float reach, [Values] AaiDart dart)
        => Beside(PhysRangedDps, AaiStaticePart.FirstDartboard, 126.5f, o =>
        {
            (o.SecondGunFirst, o.TurningLit) = (AaiTrap.Stack, [1, 2, 3]);
            o.FirstDarts[PhysRangedDps] = dart;
        }, [(114f, _ => Geometry.At(165f, reach))]);

    // Halfway between two arms on its way out. The other one of its chain runs the other way.
    [Test]
    public void AChainedPlayerMayTakeEitherSideOfTheArm([Values] AaiTurn turn, [Values(-1f, 1f)] float side)
        => Beside(MainTank, AaiStaticePart.LastDartboard, 242f, o =>
        {
            o.ArmsTurn = turn;
            o.LastFireworks[MainTank] = AaiFirework.Chain;
        }, [(236.4f, p => Off(p, (turn == AaiTurn.Clockwise ? 40f : -40f) + side * 60f, 9f)), (238.9f, p => Off(p, side * 95f, 18.3f))]);

    // Its dart on the colour short of the one it would take, away from the arms, leaves the other colour to the other dart.
    [Test]
    public void AChainedPlayersDartMayBeOnTheNextColour([Values] AaiTurn turn, [Values(MeleeDpsA, RegenHealer)] PartyRole otherDart)
    {
        var side = turn == AaiTurn.Clockwise ? -1f : 1f;
        Beside(MainTank, AaiStaticePart.LastDartboard, 242.6f, o =>
        {
            o.ArmsTurn = turn;
            o.LastFireworks[MainTank] = o.LastFireworks[MeleeDpsA] = AaiFirework.Chain;
            o.LastDarts[MainTank] = o.LastDarts[otherDart] = AaiDart.Yes;
        }, [(236.4f, p => Off(p, side * 100f, 9f)), (238.9f, p => Off(p, side * 85f, 18.3f))]);
    }

    // So does the other one of the pair, which stands by the wall or nearer in, with the arm's line close by or well to one side.
    [Test]
    public void AnUnchainedPlayerMayTakeEitherSideOfTheArm([Values] AaiTurn turn, [Values(-1f, 1f)] float side, [Values(14f, 18.6f)] float reach, [Values(0.8f, 2.1f)] float aside)
        => Beside(RegenHealer, AaiStaticePart.LastDartboard, 242.6f, o =>
        {
            o.ArmsTurn = turn;
            o.LastFireworks[RegenHealer] = AaiFirework.Pair;
        }, [(237.6f, p => BesideTheArmsLine(p, reach, side * aside)), (241.6f, p => BesideTheArmsLine(p, 5f, side * 0.5f))]);

    // Two darts, one on the chain and one on the pair, and the player on either colour with or without the pair's.
    [Test]
    public void AnUnchainedPlayerMayTakeEitherSideWhoeverHasTheDarts([Values] AaiTurn turn, [Values(-1f, 1f)] float side, [Values] AaiDart mine, [Values(MainTank, MeleeDpsA)] PartyRole chainedDart,
        [Values(0.8f, 2.9f)] float aside)
        => Beside(RegenHealer, AaiStaticePart.LastDartboard, 242.6f, o =>
        {
            o.ArmsTurn = turn;
            o.LastFireworks[RegenHealer] = o.LastFireworks[PhysRangedDps] = AaiFirework.Pair;
            o.LastDarts[chainedDart] = o.LastDarts[mine == AaiDart.Yes ? RegenHealer : PhysRangedDps] = AaiDart.Yes;
        }, [(237.6f, p => BesideTheArmsLine(p, 18.6f, side * aside)), (241.6f, p => BesideTheArmsLine(p, 5f, side * 0.5f))]);

    private static Vector2 BesideTheArmsLine(ScenarioProbe p, float along, float aside)
    {
        var line = State(p).Arms.BetweenTheAllowed(State(p).Forbidden);
        return Geometry.At(line, along) + Geometry.At(line + 90f, aside);
    }

    // As far along the wall from where the bots would share the pair's stack as it is clear.
    [TestCase(new[] { 0, 2, 3 }, 302f)]
    [TestCase(new[] { 0, 1, 2 }, 212f)]
    [TestCase(new[] { 0, 1, 4 }, 59f)]
    public void TheOtherOneOfThePairClosesUpOnThePlayer(int[] lit, float bearing)
        => Beside(RegenHealer, AaiStaticePart.FirstPresents, 205f, o =>
        {
            (o.Presents, o.PresentsLit) = (new AaiBombs(lit).OuterTwoAreNeighbours ? AaiPattern.Neighbours : AaiPattern.Apart, lit);
            o.Chasers[RegenHealer] = AaiChaser.Claw;
        }, [(202.6f, _ => Geometry.At(bearing, 19.2f))]);

    // Though the middle is clear of the bombs.
    [Test]
    public void TheBotsStackAtTheEndWhereAPlayerWaits([Values] AaiTrap last)
        => Beside(PhysRangedDps, AaiStaticePart.LastPresents, 321f, o =>
        {
            (o.LastGunFirst, o.LastLit) = (last == AaiTrap.Stack ? AaiTrap.Spread : AaiTrap.Stack, [1, 2, 5]);
            o.LastTimers[PhysRangedDps] = AaiTimer.Short;
        }, [(311f, _ => new(-1.3f, 11.2f))]);

    private static Vector2 Off(ScenarioProbe p, float bearing, float reach) => Geometry.At(State(p).Arms.BetweenTheAllowed(State(p).Forbidden) + bearing, reach);

    // ---- helpers

    private static AaiStaticeState State(ScenarioProbe p) => AaiStaticeScenarioTests.State(p);

    private static Vector2 At(ScenarioProbe p, PartyRole role) => AaiStaticeScenarioTests.At(p, role);

    private static Dictionary<PartyRole, Vector2> Everyone(ScenarioProbe p) => Seats.ToDictionary(seat => seat, seat => At(p, seat));

    private static void At(AaiStaticePart part, int strat, float until, Action<AaiStaticeStateOverrides> pin, params (float At, Action<ScenarioProbe> Look)[] looks)
    {
        var starts = AaiStaticeParts.FightClock(part);
        AaiStaticeScenarioTests.Play(part, Random.Shared.Next(), pin, strat: strat, stopAt: until - starts, probe: p =>
        {
            foreach (var (at, look) in looks)
                if (p.Crossed(at - starts)) look(p);
        });
    }

    // Both strats on a few seeds each: the player stands where each step puts it, and nobody is lost.
    private static void Beside(PartyRole player, AaiStaticePart part, float until, Action<AaiStaticeStateOverrides> pin, (float At, Func<ScenarioProbe, Vector2> To)[] steps,
        params (float At, Action<ScenarioProbe> Look)[] looks)
    {
        var starts = AaiStaticeParts.FightClock(part);
        foreach (var strat in new[] { Eu, Na, Eu, Na })
            AaiStaticeScenarioTests.Play(part, Random.Shared.Next(), pin, player, [new Takeover(steps[0].At - 0.1f - starts, null)], until - starts, strat: strat, probe: p =>
            {
                foreach (var (at, to) in steps)
                    if (p.Crossed(at - starts)) p.Member(player)!.SetPosition(new Placement(to(p).OnTheFloor(), 0f));
                foreach (var (at, look) in looks)
                    if (p.Crossed(at - starts)) look(p);
            });
    }
}
