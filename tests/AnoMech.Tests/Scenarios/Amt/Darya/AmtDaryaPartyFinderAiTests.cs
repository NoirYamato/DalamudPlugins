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

    // From behind the middle a player's arrow alone says which corner it is going to.
    [Test]
    public void TheyMarchWithAPlayerBehindTheMiddle([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaFreeCorners free, [Values(0.8f, 2.4f)] float behind, [Values] bool theOtherWay)
    {
        var (state, party) = StandsAt(93.7f, AmtDaryaPart.AlluringOrder, Human(seat) with { Behind = behind, MarchesTheOtherWay = theOtherWay }, o => o.FreeCorners = free);
        foreach (var corner in free.Both())
        {
            var there = party.Where(one => QuarterOf(one.Value) == corner).Select(one => one.Key).ToList();
            Assert.That(there, Has.Count.EqualTo(2), $"in the {corner}: {string.Join(", ", party)}");
            Assert.That(there.Count(state.FirstOrder.Marked.Contains), Is.EqualTo(1));
            Assert.That(Vector2.Distance(party[there[0]], party[there[1]]), Is.LessThan(5f));
        }
    }

    [Test]
    public void TheyMarchToTheRingAPlayerBehindTheMiddleLeaves([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaWall cracked, [Values(1f, 3.6f)] float behind, [Values] bool theOtherWay)
    {
        var (state, party) = StandsAt(169.5f, AmtDaryaPart.SunkenTreasure, Human(seat) with { Behind = behind, MarchesTheOtherWay = theOtherWay }, o => o.CrackedBubble = cracked);
        foreach (var ring in party.GroupBy(one => QuarterOf(one.Value)))
        {
            Assert.That(ring.Count(), Is.EqualTo(2), string.Join(", ", party));
            Assert.That(ring.Select(one => one.Key).Count(state.SecondOrder.Marked.Contains), Is.EqualTo(1));
        }
    }

    // Nothing shows it before the first walls' bars.
    [Test]
    public void NobodyKnowsTheWallsCornerBeforeTheirBars()
    {
        var seed = Random.Shared.Next();
        Dictionary<PartyRole, Vector2> StandingWith(AmtDaryaCorner corner)
        {
            Dictionary<PartyRole, Vector2>? party = null;
            var starts = AmtDaryaParts.FightClock(AmtDaryaPart.CeaselessCurrent);
            AmtDaryaScenarioTests.Play(AmtDaryaPart.CeaselessCurrent, seed, o => o.WallsStartAt = corner, stopAt: 109f - starts, probe: p =>
            {
                if (p.Crossed(108.77f - starts)) party = Party(p);
            });
            return party!;
        }
        foreach (var corner in Enum.GetValues<AmtDaryaCorner>()) Assert.That(StandingWith(corner), Is.EqualTo(StandingWith(AmtDaryaCorner.NorthWest)));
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

    // A player who steps over to the tile next to the one it waited on keeps a row and a column of its own for its cross.
    [Test]
    public void TheirCrossesKeepClearOfAPlayersThatChangedItsTile([ValueSource(nameof(Seats))] PartyRole seat, [ValueSource(nameof(Tiles))] AmtDaryaTile tile)
    {
        var human = Human(seat) with { Late = 0f, Tile = tile, StepsOverToItsTile = true };
        Assert.That(AmtDaryaTile.Under(StandsAt(192.8f, AmtDaryaPart.AquaSpear, human).Party[seat]), Is.EqualTo(tile));
        var (_, party) = StandsAt(232.7f, AmtDaryaPart.AquaSpear, human);
        var crosses = party.Values.Select(AmtDaryaTile.Under).ToList();
        Assert.That(crosses.Select(cross => cross.East).Distinct().Count(), Is.EqualTo(4), string.Join(", ", crosses));
        Assert.That(crosses.Select(cross => cross.South).Distinct().Count(), Is.EqualTo(4), string.Join(", ", crosses));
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

    // One whom Far Shore ties waits for the bubbles by her, and its partner with it, whichever side it is on.
    [Test]
    public void FarShoresPartnerKeepsByAPlayerWhoStaysByHer([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaWall bubbles, [Values(20f, 110f, 200f, 290f)] float byHer, [Values] AmtDaryaMark mark)
    {
        foreach (var at in new[] { 286.2f, 290.5f, 292.5f, 295f, 298f, 302.5f })
        {
            var (state, party) = StandsAt(at, AmtDaryaPart.SeaShackles, Human(seat) with { ByHer = byHer },
                o => (o.Shackle[seat], o.LastMark[seat], o.FirstBubbles) = (AmtDaryaShackle.FarShore, mark, bubbles));
            var own = state.Shackles.Single(pair => pair.Has(seat));
            Assert.That(Vector2.Distance(party[own.Marked], party[own.Other]), Is.LessThan(4.5f), $"at {at}");
        }
    }

    // One Hydrobullet to a ring, whichever a player takes.
    [Test]
    public void TheyLeaveAPlayerTheRingItGoesTo([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmtDaryaWall bubbles, [Values] bool inTheEast, [Values] bool theOther, [Values] AmtDaryaShackle shackle)
    {
        var (state, party) = StandsAt(305f, AmtDaryaPart.SeaShackles, Human(seat) with { EndsInTheEast = inTheEast, TakesTheOtherRing = theOther && bubbles is AmtDaryaWall.East or AmtDaryaWall.West },
            o => (o.Shackle[seat], o.FirstBubbles) = (shackle, bubbles));
        foreach (var pair in state.Shackles)
        {
            var together = Vector2.Distance(party[pair.Marked], party[pair.Other]) < 5f;
            Assert.That(together, Is.EqualTo(pair.Shackle == AmtDaryaShackle.FarShore), $"{pair}: {string.Join(", ", party)}");
        }
        Assert.That(Vector2.Distance(party[state.Shackles[0].Marked], party[state.Shackles[1].Marked]), Is.GreaterThan(25f), "one Hydrobullet to a ring");
    }

    // Each goes round to its ring from where it waited, on the other side of the middle from the one it's tied to.
    [Test]
    public void NearShoresTwoStayApartAllTheWayToTheRings([Values] AmtDaryaWall bubbles, [Values] bool besideAPlayer)
    {
        foreach (var seat in Seats)
        {
            var nearest = float.MaxValue;
            var starts = AmtDaryaParts.FightClock(AmtDaryaPart.SeaShackles);
            void Look(ScenarioProbe p)
            {
                if (starts + p.Time is < 286.2f or > 307f) return;
                var (state, party) = (AmtDaryaScenarioTests.State(p), Party(p));
                foreach (var pair in state.Shackles.Where(pair => pair.Shackle == AmtDaryaShackle.NearShore))
                    nearest = MathF.Min(nearest, Vector2.Distance(party[pair.Marked], party[pair.Other]));
            }
            void Pin(AmtDaryaStateOverrides o) => (o.Shackle[seat], o.FirstBubbles) = (AmtDaryaShackle.NearShore, bubbles);
            var seed = Random.Shared.Next();
            if (besideAPlayer) AmtDaryaHuman.Play(Human(seat), seed, o => { Pin(o); o.Parts = AmtDaryaPart.SeaShackles; }, 307f - starts, Look);
            else AmtDaryaScenarioTests.Play(AmtDaryaPart.SeaShackles, seed, Pin, stopAt: 307f - starts, probe: Look);
            Assert.That(nearest, Is.GreaterThan(10f), $"{seat}, seed {seed}");
        }
    }
}
