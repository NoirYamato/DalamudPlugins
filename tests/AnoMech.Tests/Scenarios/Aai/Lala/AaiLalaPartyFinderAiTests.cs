using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Aai.Lala;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Where the party finder strats send their bots, beyond what a clean run shows.
public class AaiLalaPartyFinderAiTests
{
    private const int Eu = 0, Na = 1;

    // The tank and the melee have the half by the bright corner in both strats. By the golems stand the melee and the healer in EU,
    // the tank and the ranged in NA.
    [Test]
    public void EachSeatHasItsOwnTileAtSymmetricSurge([Values(Eu, Na)] int strat, [Values] AaiLalaCorner corner, [Values] AaiLalaGolemRows rows)
    {
        Dictionary<PartyRole, AaiLalaTile> stood = [];
        AaiLalaScenarioTests.Play(AaiLalaPart.SymmetricSurge, Random.Shared.Next(), o => (o.BrightCorner, o.GolemRows) = (corner, rows), strat: strat, stopAt: PowerfulLight, probe: p =>
        {
            if (p.Crossed(PowerfulLight - 0.05f)) stood = WithTheBrightCornerInTheNorthEast(p);
        });

        Assert.Multiple(() =>
        {
            Assert.That(stood.Where(held => held.Value.East == 0).Select(held => held.Key), Is.EquivalentTo(strat == Eu ? new[] { MeleeDpsA, RegenHealer } : new[] { MainTank, PhysRangedDps }));
            Assert.That(stood.Where(held => held.Value.South <= 0).Select(held => held.Key), Is.EquivalentTo(new[] { MainTank, MeleeDpsA }));
            Assert.That(stood.Values.Distinct().Count(), Is.EqualTo(4));
        });
    }

    private static readonly float PowerfulLight = 222.7f - AaiLalaParts.FightClock(AaiLalaPart.SymmetricSurge);

    private static Dictionary<PartyRole, AaiLalaTile> WithTheBrightCornerInTheNorthEast(ScenarioProbe p) =>
        AaiLalaScenarioTests.All.ToDictionary(role => role, role => AaiLalaTile.Under(AaiLalaScenarioTests.At(p, role)).Turned(4 - AaiLalaScenarioTests.State(p).Plot.Quarters));

    // Whichever of the four a player goes to, the bots stand on the other three.
    [Test]
    public void TheBotsTakeTheTilesAPlayerLeaves([ValueSource(typeof(AaiLalaScenarioTests), nameof(AaiLalaScenarioTests.All))] PartyRole player, [Values] AaiLalaTaken tile, [Values(Eu, Na)] int strat)
    {
        Dictionary<PartyRole, AaiLalaTile> stood = [];
        AaiLalaHuman.Play(new AaiLalaHumanPlay(player, strat, AssHumanPace.Walking, 0.25f, Tile: tile), Random.Shared.Next(), o => o.Parts = AaiLalaPart.SymmetricSurge, PowerfulLight, p =>
        {
            if (p.Crossed(PowerfulLight - 0.05f)) stood = WithTheBrightCornerInTheNorthEast(p);
        });

        Assert.That(stood.Values.Distinct().Count(), Is.EqualTo(4), string.Join(", ", stood));
    }

    // After the march everyone has one beside it, with one of the two stacks between them, whichever two are marked and whichever of
    // the two that set off two mines a player takes.
    [Test]
    public void EveryPairHasOneStackAfterTheMarch([ValueSource(typeof(AaiLalaScenarioTests), nameof(AaiLalaScenarioTests.All))] PartyRole player, [Values] bool takesTheOther, [Values] AaiLalaMarker marker)
    {
        var starts = AaiLalaParts.FightClock(AaiLalaPart.PlanarTactics);
        Dictionary<PartyRole, Vector2> stood = [];
        IReadOnlyList<PartyRole> marked = [];
        AaiLalaHuman.Play(new AaiLalaHumanPlay(player, Eu, AssHumanPace.Walking, 0.25f, TakesTheOtherTwo: takesTheOther), Random.Shared.Next(), o =>
        {
            (o.Parts, o.Mines[player], o.MineMarkers[player]) = (AaiLalaPart.PlanarTactics, AaiLalaMines.Two, marker);
        }, 108.6f - starts, p =>
        {
            if (!p.Crossed(108.5f - starts)) return;
            stood = AaiLalaScenarioTests.All.ToDictionary(role => role, role => AaiLalaScenarioTests.At(p, role));
            marked = AaiLalaScenarioTests.State(p).MineMarkers;
        });

        foreach (var role in AaiLalaScenarioTests.All)
        {
            var beside = AaiLalaScenarioTests.All.Where(other => Vector2.Distance(stood[role], stood[other]) < 5.5f).ToList();
            Assert.That((beside.Count, beside.Count(marked.Contains)), Is.EqualTo((2, 1)), $"{role}: {string.Join(", ", stood)}, marked {string.Join(", ", marked)}");
        }
    }
}
