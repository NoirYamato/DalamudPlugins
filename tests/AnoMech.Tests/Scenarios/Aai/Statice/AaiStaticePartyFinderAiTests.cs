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
        At(AaiStaticePart.Balloons, strat, 164f, o => o.SecondGunFirst = AaiTrap.Spread, (160.7f, p => from = Everyone(p)), (163.4f, p => to = Everyone(p)));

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

    [Test]
    public void TheBotsStackWithAPlayerAmongTheBombs()
        => Beside(PhysRangedDps, AaiStaticePart.Pull, 75.4f, o => (o.FirstGunFirst, o.FirstLit) = (AaiTrap.Spread, [1, 2, 3]), [(64f, _ => new(-12f, 6f))]);

    // Behind another of the lines between the bombs than the one they would take.
    [Test]
    public void TheBotsGatherOnTheLineAPlayerWaitsOn([Values] bool theMiddleOneBurns)
        => Beside(PhysRangedDps, AaiStaticePart.FirstDartboard, 126.5f, o =>
        {
            (o.SecondGunFirst, o.TurningLit) = (AaiTrap.Stack, theMiddleOneBurns ? [0, 1, 2] : [1, 2, 3]);
            o.FirstDarts[PhysRangedDps] = AaiDart.No;
        }, [(114f, p =>
        {
            var lit = State(p).TurningBombs.LitSpots(State(p).RingSteps);
            return Enumerable.Range(0, 12).Select(line => Geometry.At(30f * line, theMiddleOneBurns ? 14.5f : 12f)).Where(spot => lit.All(bomb => Vector2.Distance(bomb, spot) > 12.8f))
                .MaxBy(spot => Vector2.Distance(spot, At(p, MainTank)));
        })]);

    // Halfway between two arms on its way out. The other one of its chain runs the other way.
    [Test]
    public void AChainedPlayerMayTakeEitherSideOfTheArm([Values] AaiTurn turn, [Values(-1f, 1f)] float side)
        => Beside(MainTank, AaiStaticePart.LastDartboard, 242f, o =>
        {
            o.ArmsTurn = turn;
            o.LastFireworks[MainTank] = AaiFirework.Chain;
        }, [(236.4f, p => Off(p, (turn == AaiTurn.Clockwise ? 40f : -40f) + side * 60f, 9f)), (238.9f, p => Off(p, side * 95f, 18.3f))]);

    // So does the other one of the pair.
    [Test]
    public void AnUnchainedPlayerMayTakeEitherSideOfTheArm([Values] AaiTurn turn, [Values(-1f, 1f)] float side)
        => Beside(RegenHealer, AaiStaticePart.LastDartboard, 241.5f, o =>
        {
            o.ArmsTurn = turn;
            o.LastFireworks[RegenHealer] = AaiFirework.Pair;
        }, [(237.6f, p => Off(p, side * 5f, 14f))]);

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
