using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Amt.Darya;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Where the strat puts the bots, and what they do beside a player who takes another's place (AmtDaryaHuman has how it plays).
public class AmtDaryaPartyFinderAiTests
{
    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];
    private static readonly AmtDaryaTile[] Tiles = [new(-1, -2), new(1, -2), new(2, -1), new(2, 1), new(1, 2), new(-1, 2), new(-2, 1), new(-2, -1)];

    private static Dictionary<PartyRole, Vector2> Party(ScenarioProbe p) => Seats.ToDictionary(role => role, role => AmtDaryaScenarioTests.At(p, role));

    // Where all four stand at `at`, beside a human if there is one.
    private static (AmtDaryaState State, Dictionary<PartyRole, Vector2> Party) StandsAt(float at, AmtDaryaPart part, AmtDaryaHumanPlay? play, Action<AmtDaryaStateOverrides>? pin = null)
    {
        var starts = AmtDaryaParts.FightClock(part);
        AmtDaryaState? state = null;
        Dictionary<PartyRole, Vector2>? party = null;
        void Look(ScenarioProbe p)
        {
            if (p.Crossed(at - starts)) (state, party) = (AmtDaryaScenarioTests.State(p), Party(p));
        }
        var seed = Random.Shared.Next();
        if (play is null)
            AmtDaryaScenarioTests.Play(part, seed, pin, stopAt: at + 0.1f - starts, probe: Look);
        else
        {
            var run = AmtDaryaHuman.Play(play, seed, o => { pin?.Invoke(o); o.Parts = part; }, at + 0.1f - starts, Look);
            Assert.That(run.Passed, run.ToString);
        }
        return (state!, party!);
    }

    private static AmtDaryaHumanPlay Human(PartyRole seat) => new(seat, AssHumanPace.Walking, 0.25f);

    private static AmtDaryaCorner QuarterOf(Vector2 spot) => (spot.X > 0f, spot.Y > 0f) switch
    {
        (false, false) => AmtDaryaCorner.NorthWest,
        (true, false) => AmtDaryaCorner.NorthEast,
        (true, true) => AmtDaryaCorner.SouthEast,
        _ => AmtDaryaCorner.SouthWest,
    };

    [Test]
    public void EachHasAQuarterAtTheFirstCall()
    {
        foreach (var at in new[] { 43.2f, 46.4f, 49.5f, 52.6f })
        {
            var (_, party) = StandsAt(at, AmtDaryaPart.Pull, null);
            Assert.That(Seats.Select(role => QuarterOf(party[role])), Is.EqualTo(new[] { AmtDaryaCorner.NorthWest, AmtDaryaCorner.SouthWest, AmtDaryaCorner.SouthEast, AmtDaryaCorner.NorthEast }));
        }
    }

    [Test]
    public void TheyTakeTheQuartersAPlayerLeaves([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaCorner quarter)
    {
        var (_, party) = StandsAt(43.2f, AmtDaryaPart.Pull, Human(seat) with { Quarter = quarter });
        Assert.That(QuarterOf(party[seat]), Is.EqualTo(quarter));
        Assert.That(party.Values.Select(QuarterOf).Distinct().Count(), Is.EqualTo(4));
    }

    // One Tidalspout and one without it end in each free corner, whichever a player marches to.
    [Test]
    public void EachPairMarchesToACornerOfItsOwn([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaFreeCorners free, [Values] bool theOtherWay)
    {
        var (state, party) = StandsAt(93.7f, AmtDaryaPart.AlluringOrder, Human(seat) with { MarchesTheOtherWay = theOtherWay }, o => o.FreeCorners = free);
        foreach (var corner in free.Both())
        {
            var there = party.Where(one => QuarterOf(one.Value) == corner).Select(one => one.Key).ToList();
            Assert.That(there, Has.Count.EqualTo(2), $"in the {corner}: {string.Join(", ", party)}");
            Assert.That(there.Count(state.FirstOrder.Marked.Contains), Is.EqualTo(1));
        }
    }

    [Test]
    public void EachPairMarchesToARingOfItsOwn([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaWall cracked, [Values] bool theOtherWay)
    {
        var (state, party) = StandsAt(169.5f, AmtDaryaPart.SunkenTreasure, Human(seat) with { MarchesTheOtherWay = theOtherWay }, o => o.CrackedBubble = cracked);
        foreach (var ring in party.GroupBy(one => QuarterOf(one.Value)))
        {
            Assert.That(ring.Count(), Is.EqualTo(2));
            Assert.That(Vector2.Dot(ring.Key.Way(), cracked.Way()), Is.LessThan(0f), "away from the cracked bubble");
            Assert.That(ring.Select(one => one.Key).Count(state.SecondOrder.Marked.Contains), Is.EqualTo(1));
        }
    }

    [Test]
    public void EachPutsItsTileWhereTheGuideHasIt()
    {
        var (_, party) = StandsAt(192.4f, AmtDaryaPart.AquaSpear, null);
        Assert.That(Seats.Select(role => AmtDaryaTile.Under(party[role])), Is.EqualTo(AmtDaryaState.ThePartysTiles.Select((_, seat) => seat switch
        {
            0 => new AmtDaryaTile(-1, -2), 1 => new(-1, 2), 2 => new(-2, 1), _ => new(2, -1),
        })));
    }

    // Whichever of the eight a player puts its own on, the four lie so that each keeps three tiles in a corner of its own.
    [Test]
    public void TheyLayTheTilesOutRoundAPlayers([ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Tiles))] AmtDaryaTile tile)
    {
        var (_, party) = StandsAt(192.4f, AmtDaryaPart.AquaSpear, Human(seat) with { Tile = tile });
        var put = party.ToDictionary(one => one.Key, one => AmtDaryaTile.Under(one.Value));
        Assert.That(put[seat], Is.EqualTo(tile));
        Assert.That(put.Values.Distinct().Count(), Is.EqualTo(4), string.Join(", ", put));
        Assert.That(put.Values, Is.SubsetOf(Tiles));

        var clear = AmtDaryaTile.All.Except(AmtDaryaState.SpearsTiles).Except(put.Values).ToHashSet();
        var parts = 0;
        while (clear.Count > 0)
        {
            var part = new List<AmtDaryaTile> { clear.First() };
            clear.Remove(part[0]);
            for (var next = 0; next < part.Count; next++)
                foreach (var beside in clear.Where(one => Math.Abs(one.East - part[next].East) + Math.Abs(one.South - part[next].South) == 1).ToList())
                {
                    part.Add(beside);
                    clear.Remove(beside);
                }
            Assert.That(part, Has.Count.EqualTo(3));
            parts++;
        }
        Assert.That(parts, Is.EqualTo(4));
    }

    // On either side, those Far Shore ties stand together and those Near Shore does stand apart, one Hydrobullet to a side.
    [Test]
    public void TheyTakeTheSideAPlayersShackleNeeds([ValueSource(nameof(Seats))] PartyRole seat, [Values] bool inTheEast, [Values] AmtDaryaShackle shackle, [Values] AmtDaryaMark mark)
    {
        var (state, party) = StandsAt(287.6f, AmtDaryaPart.SeaShackles, Human(seat) with { EndsInTheEast = inTheEast }, o => (o.Shackle[seat], o.LastMark[seat]) = (shackle, mark));
        Assert.That(party[seat].X > 0f, Is.EqualTo(inTheEast));
        foreach (var pair in state.Shackles)
        {
            var apart = Vector2.Distance(party[pair.Marked], party[pair.Other]);
            Assert.That(apart, pair.Shackle == AmtDaryaShackle.NearShore ? Is.GreaterThan(10f) : Is.LessThan(5f), $"{pair}");
        }
        Assert.That(state.Shackles.Select(pair => party[pair.Marked].X > 0f).Distinct().Count(), Is.EqualTo(2), "one Hydrobullet to a side");
    }
}
