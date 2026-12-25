using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Amt.Pari;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Who goes where: what the two party finder strats share, where they part, and what the bots do beside a player who takes another's
// place.
public class AmtPariPartyFinderAiTests
{
    private const int Braindead = 0, CornerPuddles = 1;

    // ---- Four Long Nights

    private static readonly (AmtBaits Baits, PartyRole[] Order)[] WhoBaits =
    [
        (AmtBaits.NearNearFarFar, [MainTank, MeleeDpsA, RegenHealer, PhysRangedDps]),
        (AmtBaits.NearFarFarNear, [MainTank, RegenHealer, PhysRangedDps, MeleeDpsA]),
        (AmtBaits.FarNearNearFar, [RegenHealer, MainTank, MeleeDpsA, PhysRangedDps]),
        (AmtBaits.FarFarNearNear, [RegenHealer, PhysRangedDps, MainTank, MeleeDpsA]),
    ];

    [Test]
    public void TankThenMeleeBaitHerNearAndHealerThenRangedFar([Values] AmtBaits baits)
        => Assert.That(BaitersBeside(baits), Is.EqualTo(WhoBaits.Single(one => one.Baits == baits).Order));

    // The healer steps in to her for the first near one, and the tank and the melee share out what is left.
    [Test]
    public void APlayerWhoBaitsOutOfTurnIsLeftToIt()
        => Assert.That(BaitersBeside(AmtBaits.NearFarFarNear, RegenHealer, [new Takeover(Into(AmtPariPart.LongNights, 100.6f), new(0f, 1.2f)), new Takeover(Into(AmtPariPart.LongNights, 102.8f), new(5.5f, -2.2f)),
                new Takeover(Into(AmtPariPart.LongNights, 105.8f), new(5.5f, 2.2f))]),
            Is.EqualTo(new[] { RegenHealer, PhysRangedDps, MeleeDpsA, MainTank }));

    private static List<PartyRole> BaitersBeside(AmtBaits baits, PartyRole? player = null, IReadOnlyList<Takeover>? takeovers = null)
    {
        var baiters = new List<PartyRole>();
        AmtPariScenarioTests.Play(AmtPariPart.LongNights, Random.Shared.Next(), o =>
        {
            (o.NightsBaits, o.NightsFirst, o.NightsChange) = (baits, AmtHalf.Front, AmtChange.AfterTheThird);
        }, player, takeovers, Into(AmtPariPart.LongNights, 112.6f), p =>
        {
            foreach (var (cut, at) in new[] { 102.6f, 105.67f, 108.76f, 111.83f }.Select((at, cut) => (cut, at)))
            {
                if (!p.Crossed(Into(AmtPariPart.LongNights, at))) continue;
                var nearestFirst = AmtPariScenarioTests.All.OrderBy(role => p.Member(role)!.Position.Flat().Length()).ToList();
                baiters.Add(AmtPariScenarioTests.State(p).Baits[cut] == AmtBait.Near ? nearestFirst[0] : nearestFirst[^1]);
            }
        });
        return baiters;
    }

    // ---- Pari's Curse

    // The two with the stack between them take the first iced tile clockwise from the corner the clone burns when they burn, and one who
    // burns alone the second; when both Solitudes burn, whoever is first of tank, melee, ranged and healer takes the first.
    [Test]
    public void EachFindsItsOwnTileOnceTheCarpetsAreDown([Values] AmtBurning burning, [Range(0, 11)] int shuffle)
    {
        AmtPariState state = null!;
        var stood = Stood(Braindead, AmtPariPart.Curse, 157.6f, o => (o.Burning, o.Shuffle) = (burning, shuffle), s => state = s);

        var ice = state.Shuffle.Ice;
        var tiles = AmtPariScenarioTests.All.ToDictionary(role => role, role => AmtPariPlaces.Tiles.MinBy(tile => Vector2.Distance(tile, stood[role])));
        var pair = state.Curses.Where(held => held.Value is AmtCurse.Stack or AmtCurse.Beside).Select(held => held.Key).ToList();
        var alone = AmtPariScenarioTests.All.Except(pair).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(tiles[pair[0]], Is.EqualTo(tiles[pair[1]]), "the stack");
            Assert.That(tiles.Values.Distinct().Count(), Is.EqualTo(3));
            foreach (var role in AmtPariScenarioTests.All)
            {
                var burns = state.Burns(role) || burning == AmtBurning.TheStackAndASolitude && pair.Contains(role);
                Assert.That(AmtPariPlaces.Crosses(ice, stood[role]), Is.EqualTo(burns), $"{role} on the ice's cross");
                Assert.That(state.Shuffle.Fires.Any(fire => AmtPariPlaces.Crosses(fire, stood[role], 0.8f)), Is.False, $"{role} clear of the fires");
            }
            foreach (var role in pair) Assert.That(alone.Select(other => Vector2.Distance(stood[role], stood[other])), Has.All.GreaterThan(15.5f), "clear of the Solitudes");
        });
    }

    // ---- Spurning Flames

    // Both let Hot Foot go off with nobody within 10 y of anybody else, and break every chain however the letters fall.
    [Test]
    public void EachRunsToItsOwnEndOfTheFloorWithTheChains([Values(Braindead, CornerPuddles)] int strat, [Values] AmtStains stains, [Values] AmtChained chained)
    {
        AmtPariState state = null!;
        var stood = Stood(strat, AmtPariPart.SpurningFlames, 217.9f, o => (o.Stains, o.Chained) = (stains, chained), s => state = s);

        foreach (var (one, other, _) in state.Chains) Assert.That(Vector2.Distance(stood[one], stood[other]), Is.GreaterThan(35.5f), $"{one} and {other}");
        if (strat == Braindead)
        {
            Assert.That(stood[MainTank], Near(-19.2f, -19.2f));
            Assert.That(stood[PhysRangedDps], Near(19.2f, -19.2f));
            Assert.That(stood[RegenHealer], Near(-19.2f, 19.2f));
            Assert.That(stood[MeleeDpsA], Near(19.2f, 19.2f));
            return;
        }
        // The two beside the open corner keep to its walls, the supports to the left of it from the middle.
        var open = state.Stains.Way();
        var left = -open.RightOf();
        foreach (var role in new[] { RegenHealer, PhysRangedDps }) Assert.That(stood[role], Near((role == RegenHealer ? left : -left) * 19.1f));
        var tankIsLeft = chained != AmtChained.TankWithHealer;
        foreach (var role in new[] { MainTank, MeleeDpsA })
        {
            var side = role == MainTank == tankIsLeft ? left : -left;
            var wall = (open + side) / 2f;
            Assert.That(Vector2.Dot(stood[role], wall), Is.GreaterThan(18.5f), $"{role} at the wall");
            Assert.That(Vector2.Dot(stood[role], (side - open) / 2f), Is.InRange(0.4f, 8f), $"{role} toward its own corner");
        }
    }

    // ---- Doubling

    // Whom a clone rides at takes the tower on that clone's hand, and the two whose clones wait take one each of the two left.
    [Test]
    public void EachTakesTheTowerOnItsClonesHand([Values(Braindead, CornerPuddles)] int strat, [Values] AmtDoubles doubles)
    {
        for (var set = 0; set < 2; set++)
        {
            AmtPariState state = null!;
            var stood = Stood(strat, AmtPariPart.Doubling, set == 0 ? 246.02f : 252.93f, o => o.Doubles = doubles, s => state = s);
            foreach (var (clone, on) in state.ClonesOn(set))
                Assert.That(stood[on] * clone.QuarterOnItsArm(), Is.EqualTo(Vector2.Abs(stood[on])), $"set {set}, {on} for {clone}");
            foreach (var tower in state.Towers[set])
                Assert.That(stood.Values.Count(at => Vector2.Distance(at, tower) < 3.6f), Is.EqualTo(1), $"set {set}, the tower at {tower}");
        }
    }

    // A player who takes the other wall as the clones come gets the clone there, and that player's seat goes to the wall left.
    [Test]
    public void APlayerAtAnothersWallGetsThatWallsClone()
    {
        const AmtPariPart part = AmtPariPart.Doubling;
        AmtPariState state = null!;
        var stood = Stood(Braindead, part, 239.5f, _ => { }, s => state = s, RegenHealer, [new Takeover(Into(part, 233f), new(11f, 0f))]);

        Assert.That(state.CloneIsOn.Single(clone => clone.Value == RegenHealer).Key.Wall, Is.EqualTo(AmtWall.East));
        Assert.That(state.CloneIsOn.Single(clone => clone.Value == MeleeDpsA).Key.Wall, Is.EqualTo(AmtWall.West));
        Assert.That(stood[MeleeDpsA].X, Is.LessThan(-9f));
    }

    // Whichever clones move first and wherever the towers are, the bots' own spots hold every tower clear of both halves.
    [Test]
    public void EveryTowerHasRoomBesideTheCuts([Values] AmtDoubles doubles)
    {
        foreach (var towers in Enumerable.Range(0, 16))
            AmtPariScenarioTests.Play(AmtPariPart.Doubling, Random.Shared.Next(), o => (o.Doubles, o.TowersBySideWalls) = (doubles, towers), stopAt: Into(AmtPariPart.Doubling, 255.5f), strat: towers % 2);
    }

    // ---- the Wheel

    // Looking in from the corner the healer has the left and the melee the right, whichever corner it is.
    [Test]
    public void TheWheelsSpreadTurnsWithItsCorner([Values(Braindead, CornerPuddles)] int strat, [Values] AmtCorner corner)
    {
        var stood = Stood(strat, AmtPariPart.Wheel, 66.4f, o => (o.WheelCorner, o.WheelShare) = (corner, AmtShare.Spread));
        var toTheRight = Vector2.Normalize((-corner.Way()).RightOf());
        var out_ = Vector2.Normalize(corner.Way());
        Assert.That(Vector2.Dot(stood[RegenHealer], toTheRight), Is.LessThan(-4f));
        Assert.That(Vector2.Dot(stood[MeleeDpsA], toTheRight), Is.GreaterThan(4f));
        Assert.That(stood.Keys.MinBy(role => Vector2.Dot(stood[role], out_)), Is.EqualTo(MainTank));
        Assert.That(stood.Keys.MaxBy(role => Vector2.Dot(stood[role], out_)), Is.EqualTo(PhysRangedDps));
    }

    // ---- Kindled Flame

    [Test]
    public void EveryFlameIsSharedByTwo([ValueSource(typeof(AmtPariScenarioTests), nameof(AmtPariScenarioTests.All))] PartyRole one, [ValueSource(typeof(AmtPariScenarioTests), nameof(AmtPariScenarioTests.All))] PartyRole other)
    {
        Assume.That(one, Is.LessThan(other));
        var stood = Stood(Braindead, AmtPariPart.CharmedFlight, 266.3f, o => (o.Flames[one], o.Flames[other]) = (AmtFlame.Marked, AmtFlame.Marked));

        var beside = new[] { one, other }.Select(role => stood.Where(at => at.Key != role).MinBy(at => Vector2.Distance(at.Value, stood[role])).Key).ToList();
        Assert.That(beside.Concat([one, other]).Distinct().Count(), Is.EqualTo(4));
        Assert.That(Vector2.Distance(stood[one], stood[other]), Is.GreaterThan(8f));
    }

    // A player who stands where the strats' document has them, the supports left and the DPS right, finds the party there: each side has
    // one flame, the tank and the melee trading for it, and nobody is in both.
    [Test]
    public void BesideAPlayerToTheLeftOrRightTheyShareLeftAndRight([ValueSource(typeof(AmtPariScenarioTests), nameof(AmtPariScenarioTests.All))] PartyRole seat, [Range(0, 3)] int kindled)
    {
        foreach (var one in AmtPariScenarioTests.All)
        foreach (var other in AmtPariScenarioTests.All.Where(role => role > one))
        {
            AmtPariState state = null!;
            Dictionary<PartyRole, Vector2> stood = [];
            var run = AmtPariHuman.Play(new AmtPariHumanPlay(kindled % 2, seat, AssHumanPace.Walking, 0.25f, LeftAndRight: true), 13 * kindled + (int)one, o =>
            {
                (o.Parts, o.Kindled, o.Flames[one], o.Flames[other]) = (AmtPariPart.CharmedFlight, kindled, AmtFlame.Marked, AmtFlame.Marked);
            }, until: Into(AmtPariPart.CharmedFlight, 268.5f), look: p =>
            {
                if (!p.Crossed(Into(AmtPariPart.CharmedFlight, 266.3f))) return;
                state = AmtPariScenarioTests.State(p);
                stood = AmtPariScenarioTests.All.ToDictionary(role => role, role => p.Member(role)!.Position.Flat());
            });
            Assert.That(run.Passed, run.ToString);
            var toTheRight = (-state.Kindled.Clear).RightOf();
            var right = AmtPariScenarioTests.All.Where(role => Vector2.Dot(stood[role], toTheRight) > 0f).ToList();
            Assert.That(right, Is.EquivalentTo(state.Flames.Contains(MainTank) == state.Flames.Contains(RegenHealer) ? new[] { MainTank, PhysRangedDps } : [MeleeDpsA, PhysRangedDps]), $"{one} and {other}");
        }
    }

    // ---- helpers

    private static float Into(AmtPariPart part, float at) => at - AmtPariParts.FightClock(part);

    private static NUnit.Framework.Constraints.IResolveConstraint Near(float x, float z) => Near(new Vector2(x, z));

    private static NUnit.Framework.Constraints.IResolveConstraint Near(Vector2 spot) => new NUnit.Framework.Constraints.PredicateConstraint<Vector2>(at => Vector2.Distance(at, spot) < 0.7f);

    private static Dictionary<PartyRole, Vector2> Stood(int strat, AmtPariPart part, float at, Action<AmtPariStateOverrides> pin, Action<AmtPariState>? look = null,
        PartyRole? player = null, IReadOnlyList<Takeover>? takeovers = null)
    {
        Dictionary<PartyRole, Vector2> stood = [];
        AmtPariScenarioTests.Play(part, Random.Shared.Next(), pin, player, takeovers, Into(part, at) + 0.1f, p =>
        {
            if (!p.Crossed(Into(part, at))) return;
            look?.Invoke(AmtPariScenarioTests.State(p));
            stood = AmtPariScenarioTests.All.ToDictionary(role => role, role => p.Member(role)!.Position.Flat());
        }, strat: strat);
        return stood;
    }
}
