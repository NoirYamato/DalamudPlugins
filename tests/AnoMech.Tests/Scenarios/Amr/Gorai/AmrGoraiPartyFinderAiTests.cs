using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Amr.Gorai;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Where the party finder strats send their bots, beyond what a clean run shows.
public class AmrGoraiPartyFinderAiTests
{
    private const int Eu = 0, Na = 1;

    // Where each number ends up once he has thrown them, and where he jumps at it. A step off by the middle is yalms off after the throw.
    [TestCase(Eu, AmrNumber.First, 5f, 0f, 5f, 0f)]
    [TestCase(Eu, AmrNumber.Second, 18.1f, -18.1f, 18.1f, -18.1f)]
    [TestCase(Eu, AmrNumber.Third, -18.1f, -18.1f, -18.1f, -18.1f)]
    [TestCase(Eu, AmrNumber.Fourth, 18.1f, 18.1f, 18.1f, 18.1f)]
    [TestCase(Na, AmrNumber.First, 18.1f, -18.1f, 18.1f, -18.1f)]
    [TestCase(Na, AmrNumber.Second, 18.1f, 18.1f, 18.1f, 18.1f)]
    [TestCase(Na, AmrNumber.Third, -18.6f, -18.3f, -18.6f, -18.3f)]
    [TestCase(Na, AmrNumber.Fourth, -18.4f, 0f, -18f, 18f)]
    public void EachNumberIsThrownWhereItsPlanPutsIt(int strat, AmrNumber number, float x, float z, float jumpedAtX, float jumpedAtZ)
    {
        var starts = AmrGoraiParts.FightClock(AmrGoraiPart.FightingSpirits);
        var jump = 205.07f + 3.12f * (int)number;
        Vector2? landed = null, jumpedAt = null;
        AmrGoraiScenarioTests.Play(AmrGoraiPart.FightingSpirits, Random.Shared.Next(), strat: strat, stopAt: jump + 0.5f - starts, probe: p =>
        {
            var holder = State(p).Numbers.Single(held => held.Value == number).Key;
            if (p.Crossed(204.9f - starts)) landed = Spot(p, holder);
            if (p.Crossed(jump - 0.05f - starts)) jumpedAt = Spot(p, holder);
        });

        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(landed!.Value, new(x, z)), Is.LessThan(3.5f), $"thrown to {landed}");
            Assert.That(Vector2.Distance(jumpedAt!.Value, new(jumpedAtX, jumpedAtZ)), Is.LessThan(3.5f), $"jumped at on {jumpedAt}");
        });
    }

    // A player that goes to the other pair's corner has its partner beside it all the same, with one stack at either.
    [Test]
    public void ThePairsFollowAPlayerToTheOtherCorner([Values(MainTank, RegenHealer, MeleeDpsA, PhysRangedDps)] PartyRole player, [Values] AmrRocks rocks)
    {
        var starts = AmrGoraiParts.FightClock(AmrGoraiPart.LastSeal);
        Dictionary<PartyRole, Vector2> stood = [];
        IReadOnlyList<PartyRole> stacks = [];
        AmrGoraiScenarioTests.Play(AmrGoraiPart.LastSeal, Random.Shared.Next(), o => o.LastRocks = rocks, player, [new Takeover(303f - starts, null)], 309f - starts, p =>
        {
            if (p.Crossed(303.1f - starts))
            {
                var bots = AmrGoraiScenarioTests.All.Where(role => role != player).Select(role => p.Member(role)!.MoveDestination?.Flat() ?? Spot(p, role)).ToList();
                var theOthers = bots.Single(one => bots.Count(other => Vector2.Distance(one, other) < 3f) == 2 && one == bots.First(other => Vector2.Distance(one, other) < 3f));
                p.Member(player)!.SetPosition(new Placement(theOthers.OnTheFloor(), 0f));
            }
            if (!p.Crossed(308.9f - starts)) return;
            stood = AmrGoraiScenarioTests.All.ToDictionary(role => role, role => Spot(p, role));
            stacks = State(p).LastSeal.Stacks;
        });

        var beside = AmrGoraiScenarioTests.All.Where(role => Vector2.Distance(stood[role], stood[player]) < 3f).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(beside, Has.Count.EqualTo(2), string.Join(", ", stood));
            Assert.That(beside.Count(stacks.Contains), Is.EqualTo(1), $"stacks on {string.Join(", ", stacks)}");
        });
    }

    // Whichever side of him a player takes at Impure Purgation, the bots stand on the other three.
    [Test]
    public void EverySideOfHimHasSomeoneWhereverAPlayerStands([Values(MainTank, RegenHealer, MeleeDpsA, PhysRangedDps)] PartyRole player, [Values(0, 1, 2, 3)] int side)
    {
        float[] apart = [];
        AmrGoraiScenarioTests.Play(AmrGoraiPart.Pull, Random.Shared.Next(), null, player, [new Takeover(50f, null)], 55.7f, p =>
        {
            if (p.Crossed(50.1f)) p.Member(player)!.SetPosition(new Placement((new Vector2(MathF.Sin(side * MathF.PI / 2f), MathF.Cos(side * MathF.PI / 2f)) * 6f).OnTheFloor(), 0f));
            if (!p.Crossed(55.6f)) return;
            var bearings = AmrGoraiScenarioTests.All.Select(role => MathF.Atan2(Spot(p, role).X, Spot(p, role).Y)).Order().ToList();
            apart = [.. bearings.Select((bearing, i) => i == 3 ? bearings[0] + MathF.Tau - bearing : bearings[i + 1] - bearing)];
        });

        Assert.That(apart, Is.All.GreaterThan(MathF.PI / 4f + 0.1f), "four cones of a quarter of a half turn each");
    }

    private static AmrGoraiState State(ScenarioProbe p) => ((AmrGoraiScenario)p.Game.ActiveScenario!).LastState!;

    private static Vector2 Spot(ScenarioProbe p, PartyRole role) => p.Member(role)!.Position.Flat();
}
