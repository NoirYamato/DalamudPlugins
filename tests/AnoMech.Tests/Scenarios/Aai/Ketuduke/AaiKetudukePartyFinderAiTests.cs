using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Aai.Ketuduke;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Where the party finder strats send their bots, beyond what a clean run shows.
public class AaiKetudukePartyFinderAiTests
{
    private const int Eu = 0, Na = 1;

    // The snakes in bubbles and the seats in one, and who takes north, east, south and west.
    [TestCase(Eu, "NE", new[] { MainTank, RegenHealer }, new[] { MeleeDpsA, PhysRangedDps, MainTank, RegenHealer })]
    [TestCase(Eu, "NE", new[] { MainTank, PhysRangedDps }, new[] { RegenHealer, MeleeDpsA, MainTank, PhysRangedDps })]
    [TestCase(Eu, "ES", new[] { RegenHealer, MeleeDpsA }, new[] { RegenHealer, MainTank, PhysRangedDps, MeleeDpsA })]
    [TestCase(Eu, "NS", new[] { MeleeDpsA, PhysRangedDps }, new[] { MainTank, MeleeDpsA, RegenHealer, PhysRangedDps })]
    [TestCase(Na, "NE", new[] { MainTank, RegenHealer }, new[] { PhysRangedDps, MeleeDpsA, MainTank, RegenHealer })]
    [TestCase(Na, "NE", new[] { MainTank, PhysRangedDps }, new[] { MeleeDpsA, RegenHealer, PhysRangedDps, MainTank })]
    [TestCase(Na, "ES", new[] { RegenHealer, MeleeDpsA }, new[] { MeleeDpsA, PhysRangedDps, MainTank, RegenHealer })]
    [TestCase(Na, "NS", new[] { MeleeDpsA, PhysRangedDps }, new[] { MainTank, PhysRangedDps, RegenHealer, MeleeDpsA })]
    public void EachSnakeHasTheSeatItsPlanSends(int strat, string snakesInBubbles, PartyRole[] inABubble, PartyRole[] clockwise)
    {
        var starts = AaiKetudukeParts.FightClock(AaiKetudukePart.Snakes);
        PartyRole[] took = [];
        AaiKetudukeScenarioTests.Play(AaiKetudukePart.Snakes, Random.Shared.Next(), o =>
        {
            o.BubbledSnakes = [.. AaiSnakes.Clockwise.Where(cardinal => snakesInBubbles.Contains($"{cardinal}"[0]))];
            foreach (var role in inABubble) o.SnakeNets[role] = AaiNet.Bubble;
        }, strat: strat, stopAt: 182.6f - starts, probe: p =>
        {
            if (p.Crossed(182.5f - starts))
                took = [.. AaiSnakes.Clockwise.Select(cardinal => PartySeats.Light.Roles.MinBy(role => Vector2.Distance(AaiKetudukeScenarioTests.At(p, role), AaiSnakes.Way(cardinal) * 12f)))];
        });
        Assert.That(took, Is.EqualTo(clockwise));
    }

    // Each spreads clockwise of its snake, and counter-clockwise where the player does.
    [Test]
    public void TheySpreadOnTheSideOfTheSnakesThePlayerTakes([Values(Eu, Na)] int strat, [Values] AaiSnakeCrystals crystals, [Values(null, 169.5f, 172.5f)] float? wentCounterClockwiseAt)
    {
        var starts = AaiKetudukeParts.FightClock(AaiKetudukePart.Snakes);
        Dictionary<PartyRole, Vector2> spread = [], took = [];
        void Pin(AaiKetudukeStateOverrides o) => (o.SnakeCrystals, o.BubbledSnakes, o.SnakeNets[MainTank], o.SnakeNets[RegenHealer]) =
            (crystals, [AaiCardinal.North, AaiCardinal.East], AaiNet.Bubble, AaiNet.Bubble);
        AaiKetudukeScenarioTests.Play(AaiKetudukePart.Snakes, Random.Shared.Next(), Pin, strat: strat, stopAt: 182.6f - starts, probe: p =>
        {
            if (p.Crossed(182.5f - starts)) took = Where(p);
        });
        // The tank has the south snake under either plan.
        AaiKetudukeScenarioTests.Play(AaiKetudukePart.Snakes, Random.Shared.Next(), Pin, MainTank,
            wentCounterClockwiseAt is { } at ? [new Takeover(at - starts, new(12f, 12f))] : null, 177.5f - starts, p =>
            {
                if (p.Crossed(177.2f - starts)) spread = Where(p);
            }, strat: strat);

        Assert.Multiple(() =>
        {
            foreach (var (role, spot) in spread)
            {
                var snake = Vector2.Normalize(took[role]);
                var clockwise = Vector2.Dot(spot, new Vector2(-snake.Y, snake.X));
                Assert.That(wentCounterClockwiseAt is null ? clockwise : -clockwise, Is.GreaterThan(7.5f), $"{role} at {spot} for the snake at {took[role]}");
                Assert.That(Vector2.Dot(spot, snake), Is.GreaterThan(7.5f), $"{role} at {spot} for the snake at {took[role]}");
            }
        });
    }

    // A DPS and a support at each stack, and the four spreads clear of each other, whichever comes first.
    [Test]
    public void AmongTheBubblesTheStacksPairUpAndTheSpreadsPart([Values(Eu, Na)] int strat, [Values] AaiHydro first, [Values] AaiBlowers blowers)
    {
        var starts = AaiKetudukeParts.FightClock(AaiKetudukePart.BlowingBubbles);
        var (stacks, spreads) = first == AaiHydro.Stacks ? (96.4f, 102.5f) : (102.5f, 96.4f);
        Dictionary<PartyRole, Vector2> stacked = [], spread = [];
        AaiKetudukeScenarioTests.Play(AaiKetudukePart.BlowingBubbles, Random.Shared.Next(), o => (o.BlowingBubblesFirst, o.Blowers) = (first, blowers), strat: strat, stopAt: 103f - starts, probe: p =>
        {
            if (p.Crossed(stacks - starts)) stacked = Where(p);
            if (p.Crossed(spreads - starts)) spread = Where(p);
        });

        Assert.Multiple(() =>
        {
            var partners = AaiKetudukeState.Dps.Select(dps => AaiKetudukeState.Supports.Where(support => Vector2.Distance(stacked[dps], stacked[support]) < 5f).ToList()).ToList();
            Assert.That(partners.Select(with => with.Count), Has.All.EqualTo(1), string.Join(", ", stacked));
            Assert.That(partners[0], Is.Not.EqualTo(partners[1]));
            foreach (var one in PartySeats.Light.Roles)
                foreach (var other in PartySeats.Light.Roles.Where(other => other > one))
                    Assert.That(Vector2.Distance(spread[one], spread[other]), Is.GreaterThan(15.5f), $"{one} and {other}");
        });
    }

    // Tank and healer keep across from each other in Europe, and the two DPS; tank and melee in America, and healer and ranged.
    [Test]
    public void EachPairKeepsAcrossFromTheOther([Values(Eu, Na)] int strat)
    {
        var starts = AaiKetudukeParts.FightClock(AaiKetudukePart.BlowingBubbles);
        AaiKetudukeScenarioTests.Play(AaiKetudukePart.BlowingBubbles, Random.Shared.Next(), strat: strat, stopAt: 107f - starts, probe: p =>
        {
            if (!new[] { 92.3f, 96.4f, 102.5f }.Any(at => p.Crossed(at - starts))) return;
            var stands = Where(p);
            foreach (var (one, other) in strat == Eu ? new[] { (MainTank, RegenHealer), (MeleeDpsA, PhysRangedDps) } : [(MainTank, MeleeDpsA), (RegenHealer, PhysRangedDps)])
                Assert.That((stands[one] + stands[other]).Length(), Is.LessThan(2f), $"{one} at {stands[one]}, {other} at {stands[other]}, {p.Time + starts}");
        });
    }

    private static Dictionary<PartyRole, Vector2> Where(ScenarioProbe p) => PartySeats.Light.Roles.ToDictionary(role => role, role => AaiKetudukeScenarioTests.At(p, role));
}
