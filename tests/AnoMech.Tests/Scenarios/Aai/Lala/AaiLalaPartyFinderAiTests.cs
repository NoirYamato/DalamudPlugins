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

    // Whichever of the four a player goes to, and wherever on it, the bots stand on the other three.
    [Test]
    public void TheBotsTakeTheTilesAPlayerLeaves([ValueSource(typeof(AaiLalaScenarioTests), nameof(AaiLalaScenarioTests.All))] PartyRole player, [Values] AaiLalaTaken tile,
        [Values(Eu, Na)] int strat, [Values(1.6f, 0f, -3.4f)] float offItsMiddle)
    {
        Dictionary<PartyRole, AaiLalaTile> stood = [];
        AaiLalaHuman.Play(new AaiLalaHumanPlay(player, strat, AssHumanPace.Walking, 0.25f, Tile: tile, OffItsTilesMiddle: offItsMiddle), Random.Shared.Next(), o => o.Parts = AaiLalaPart.SymmetricSurge, PowerfulLight, p =>
        {
            if (p.Crossed(PowerfulLight - 0.05f)) stood = WithTheBrightCornerInTheNorthEast(p);
        });

        Assert.That(stood.Values.Distinct().Count(), Is.EqualTo(4), string.Join(", ", stood));
    }

    // With golems at the first and the third row the tank and the melee drop their circles by the wall in EU and by the tiles they lit
    // in NA, the row below. Beside a player its partner drops its own on the side the player does.
    [Test]
    public void ThePairDropsItsCirclesOnOneSide([Values(Eu, Na)] int strat, [Values(MainTank, MeleeDpsA)] PartyRole player, [Values(null, false, true)] bool? takesTheOther)
    {
        Dictionary<PartyRole, Vector2> stood = [];
        var circles = 231.65f - AaiLalaParts.FightClock(AaiLalaPart.SymmetricSurge);
        void Look(ScenarioProbe p)
        {
            if (p.Crossed(circles)) stood = AaiLalaScenarioTests.All.ToDictionary(role => role, role => AaiLalaScenarioTests.At(p, role));
        }
        void Pin(AaiLalaStateOverrides o) => (o.Parts, o.BrightCorner, o.GolemRows) = (AaiLalaPart.SymmetricSurge, AaiLalaCorner.NorthEast, AaiLalaGolemRows.FirstAndThird);
        if (takesTheOther is { } other)
            AaiLalaHuman.Play(new AaiLalaHumanPlay(player, strat, AssHumanPace.Walking, 0.25f, SpreadsOnTheOtherSide: other), Random.Shared.Next(), Pin, circles + 0.05f, Look);
        else
            AaiLalaScenarioTests.Play(AaiLalaPart.SymmetricSurge, Random.Shared.Next(), Pin, strat: strat, stopAt: circles + 0.05f, probe: Look);

        var byTheBlue = strat == Na != (takesTheOther ?? false);
        Assert.That(new[] { stood[MainTank].Y, stood[MeleeDpsA].Y }, Is.All.EqualTo(byTheBlue ? -5.1f : -10.9f).Within(0.6f));
    }

    // After the march everyone has one beside it, with one of the two stacks between them, whichever two are marked, whichever of
    // the two that set off two mines a player takes and whichever of the two layouts it plays.
    [Test]
    public void EveryPairHasOneStackAfterTheMarch([ValueSource(typeof(AaiLalaScenarioTests), nameof(AaiLalaScenarioTests.All))] PartyRole player, [Values] bool takesTheOther, [Values] AaiLalaMarker marker,
        [Values] bool mirrored)
    {
        var starts = AaiLalaParts.FightClock(AaiLalaPart.PlanarTactics);
        Dictionary<PartyRole, Vector2> stood = [];
        IReadOnlyList<PartyRole> marked = [];
        AaiLalaHuman.Play(new AaiLalaHumanPlay(player, Eu, AssHumanPace.Walking, 0.25f, TakesTheOtherTwo: takesTheOther, Mirrored: mirrored), Random.Shared.Next(), o =>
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
