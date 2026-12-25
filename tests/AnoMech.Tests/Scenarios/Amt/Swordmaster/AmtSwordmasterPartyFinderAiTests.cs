using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Amt.Swordmaster;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Where the party finder strat puts each player at his puzzles, and that the bots take what a player beside them leaves. Times are
// the fight's clock.
public class AmtSwordmasterPartyFinderAiTests
{
    private const float Near = 1.3f;

    private static readonly PartyRole[] All = AmtSwordmasterScenarioTests.All;

    // The Prey to the north, the ring's in the middle, the circle's to the south, and the fourth with the Prey under two swords.
    [Test]
    public void EachStandsByItsMarkAtHeaven([Values] bool isNear, [Values] bool isShared)
    {
        var stood = Stood(AmtSwordmasterPart.Pull, 27f, o => (o.FirstHeavenIsNear, o.FirstHeavenIsShared) = (isNear, isShared));

        Assert.Multiple(() =>
        {
            AssertStands(stood, MeleeDpsA, new(0f, -7f));
            AssertStands(stood, isNear ? RegenHealer : MainTank, Vector2.Zero);
            AssertStands(stood, isNear ? MainTank : RegenHealer, new(0f, 7f));
            AssertStands(stood, PhysRangedDps, isShared ? new(0f, -7f) : Vector2.Zero);
        });
    }

    [Test]
    public void ThePartyTurnsRoundWithAPlayerWhoTakesTheOtherSideAtHeaven()
    {
        var withThePrey = Stood(AmtSwordmasterPart.Pull, 27f, o => (o.FirstHeavenIsNear, o.FirstHeavenIsShared) = (true, false), MeleeDpsA, [new Takeover(24f, new Vector2(0f, 7f))]);
        var withTheCircle = Stood(AmtSwordmasterPart.Pull, 27f, o => (o.FirstHeavenIsNear, o.FirstHeavenIsShared) = (true, true), MainTank, [new Takeover(24f, new Vector2(0f, -7f))]);

        Assert.Multiple(() =>
        {
            AssertStands(withThePrey, MainTank, new(0f, -7f));
            AssertStands(withThePrey, RegenHealer, Vector2.Zero);
            AssertStands(withTheCircle, MeleeDpsA, new(0f, 7f));
            AssertStands(withTheCircle, PhysRangedDps, new(0f, 7f));
        });
    }

    // The tether's strikes come from the open side of whoever is handed it, so the one with the line keeps its own for the line.
    [Test]
    public void EachTetherGoesToTheOneWithoutALine()
    {
        PartyRole[] holders = [];
        var lines = new List<PartyRole>();
        AmtSwordmasterScenarioTests.Play(AmtSwordmasterPart.Pull, Random.Shared.Next(), stopAt: 50.1f, probe: p =>
        {
            if (!p.Crossed(50f)) return;
            var state = AmtSwordmasterScenarioTests.State(p);
            holders = [.. state.Portents.Select(tether => ((ISimPartyMember)tether.A!).Role)];
            lines = state.FirstLines.Select(line => line.On).ToList();
        });

        Assert.That(holders, Has.Length.EqualTo(2));
        Assert.That(holders.Concat(lines), Is.EquivalentTo(All));
    }

    // The two with the same sides stand across from each other and each has a cubby of its own on an open side.
    [Test]
    public void EachHasACubbyOfItsOwn([Values] AmtSide mainTanksLine, [Values(1, 2, 3)] int healersIsPastIt)
    {
        AmtSwordmasterState state = null!;
        var stood = Stood(AmtSwordmasterPart.Lava, 149f,
            o => o.SecondLine = new() { [MainTank] = mainTanksLine, [RegenHealer] = (AmtSide)(((int)mainTanksLine + healersIsPastIt) % 4) }, look: s => state = s);

        var cubbies = stood.ToDictionary(one => one.Key, one => CubbyAt(one.Value));
        Assert.Multiple(() =>
        {
            Assert.That(cubbies.Values, Is.Unique);
            foreach (var role in All) Assert.That(state.SecondHoles[role].Sides(), Does.Contain(cubbies[role]), $"{role}");
        });
    }

    // Its partner takes the cubby a player leaves, whichever of the two that is.
    [TestCase(AmtSide.North)]
    [TestCase(AmtSide.South)]
    public void ThePartnerTakesTheCubbyAPlayerLeaves(AmtSide taken)
    {
        var there = taken == AmtSide.North ? new Vector2(-5f, -18f) : new Vector2(5f, 18f);
        // The tank and the melee have the north and the south open and no line down either.
        var stood = Stood(AmtSwordmasterPart.Lava, 147f, o =>
        {
            o.SecondHoles = new() { [MainTank] = AmtAxis.NorthAndSouth, [MeleeDpsA] = AmtAxis.NorthAndSouth, [RegenHealer] = AmtAxis.EastAndWest, [PhysRangedDps] = AmtAxis.EastAndWest };
            o.SecondLine = new() { [MainTank] = AmtSide.East, [MeleeDpsA] = AmtSide.West, [RegenHealer] = AmtSide.North, [PhysRangedDps] = AmtSide.South };
        }, MainTank, [new Takeover(142.5f - AmtSwordmasterParts.FightClock(AmtSwordmasterPart.Lava), there)]);

        Assert.That(CubbyAt(stood[MeleeDpsA]), Is.EqualTo(taken.Across()));
    }

    // Two swords from open sides cross where each stands, and at the last wave one from the side that stays open.
    [Test]
    public void EverySwordOfTheThirdQuarteringComesFromAnOpenSide()
    {
        foreach (var (at, nth) in new[] { 181.9f, 187.5f, 193.1f }.Select((at, nth) => (at, nth)))
        {
            AmtSwordmasterState state = null!;
            var stood = Stood(AmtSwordmasterPart.ThirdQuartering, at, _ => { }, look: s => state = s);
            foreach (var role in All)
            {
                var wave = state.SmallWaves[nth];
                Assert.That(state.ThirdHoles[role].Sides(), Is.SupersetOf(new[] { wave.AlongTheRow(stood[role].Y), wave.AlongTheColumn(stood[role].X) }), $"{role} at {at}");
            }
        }

        AmtSwordmasterState last = null!;
        var inTheCubbies = Stood(AmtSwordmasterPart.ThirdQuartering, 198.8f, _ => { }, look: s => last = s);
        foreach (var role in All)
        {
            var cubby = CubbyAt(inTheCubbies[role]);
            Assert.That(cubby, Is.Not.Null, $"{role}");
            var wave = last.SmallWaves[^1];
            Assert.That(cubby!.Value.IsEastOrWest() ? wave.AlongTheRow(inTheCubbies[role].Y) : wave.AlongTheColumn(inTheCubbies[role].X), Is.EqualTo(last.KeptHole[role]), $"{role}");
        }
    }

    // Tank and ranged each have a corner, and the healer and the melee run to the one away from whom they are bound to.
    [Test]
    public void TheBoundRunToCornersAcrossFromEachOther([Values] AmtBonds bonds)
    {
        AmtSwordmasterState state = null!;
        var stood = Stood(AmtSwordmasterPart.Plummets, 247f, o => o.Bonds = bonds, look: s => state = s);
        var again = Stood(AmtSwordmasterPart.Plummets, 247f, o => (o.Bonds, o.PlummetAt, o.RocksRunNorthWestToSouthEast) = (bonds, AmtCorner.NorthWest, false));
        var tanksCorner = again[MainTank];

        Assert.Multiple(() =>
        {
            foreach (var (one, other) in state.Bonds) Assert.That(Vector2.Distance(stood[one], stood[other]), Is.GreaterThan(40f), $"{one} and {other}");
            Assert.That(Vector2.Distance(stood[MainTank], stood[PhysRangedDps]), Is.GreaterThan(40f));
            Assert.That(tanksCorner.X < 0f && tanksCorner.Y < 0f, Is.True, $"with the safe corner free of rocks the ranged takes it and the tank the other, not {tanksCorner}");
        });
    }

    [Test]
    public void ItsPartnerRunsForTheCornerAPlayerLeaves([Values(true, false)] bool toTheTanksCorner)
    {
        var there = new Vector2(17f, 17f) * (toTheTanksCorner ? -1f : 1f);
        var stood = Stood(AmtSwordmasterPart.Plummets, 247f, o => (o.Bonds, o.PlummetAt, o.RocksRunNorthWestToSouthEast) = (AmtBonds.TankWithRanged, AmtCorner.NorthWest, false),
            MeleeDpsA, [new Takeover(242f - AmtSwordmasterParts.FightClock(AmtSwordmasterPart.Plummets), there)]);

        Assert.That(Vector2.Distance(stood[RegenHealer], -there), Is.LessThan(3f));
    }

    // Each has the one sword from its open side and a rock in the way of the other.
    [Test]
    public void EachStandsBehindARockWithItsOpenSideToTheOtherSword()
    {
        foreach (var (at, nth) in new[] { 278.7f, 284.3f, 289.9f, 295.5f }.Select((at, nth) => (at, nth)))
        {
            AmtSwordmasterState state = null!;
            var stood = Stood(AmtSwordmasterPart.LargeSwords, at, _ => { }, look: s => state = s);
            foreach (var role in All)
            {
                var (row, column) = (state.LargeWaves[nth].AlongTheRow(stood[role].Y), state.LargeWaves[nth].AlongTheColumn(stood[role].X));
                Assert.That(new[] { row, column }, Does.Contain(state.LastHole[role]), $"{role} at {at}");
                var other = row == state.LastHole[role] ? column : row;
                Assert.That(state.Rocks.Select(rock => Vector2.Distance(stood[role], rock * 5.5f - other.Way() * 4.1f)).Min(), Is.LessThan(0.8f), $"{role} at {at}");
            }
        }
    }

    private static AmtSide? CubbyAt(Vector2 spot) =>
        AmtSideExtensions.All.Where(side => Vector2.Dot(spot, side.Way()) > 10.5f).Select(side => (AmtSide?)side).FirstOrDefault();

    private static void AssertStands(Dictionary<PartyRole, Vector2> stood, PartyRole role, Vector2 there) =>
        Assert.That(Vector2.Distance(stood[role], there), Is.LessThan(Near), $"{role} at {stood[role]}");

    private static Dictionary<PartyRole, Vector2> Stood(AmtSwordmasterPart part, float at, Action<AmtSwordmasterStateOverrides> pin, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, Action<AmtSwordmasterState>? look = null)
    {
        Dictionary<PartyRole, Vector2> stood = [];
        var starts = AmtSwordmasterParts.FightClock(part);
        AmtSwordmasterScenarioTests.Play(part, Random.Shared.Next(), o =>
        {
            o.FirstMarks = new() { [MainTank] = AmtMark.First, [RegenHealer] = AmtMark.Second, [MeleeDpsA] = AmtMark.Prey, [PhysRangedDps] = AmtMark.Unmarked };
            pin(o);
        }, player, takeovers, stopAt: at + 0.1f - starts, probe: p =>
        {
            if (!p.Crossed(at - starts)) return;
            look?.Invoke(AmtSwordmasterScenarioTests.State(p));
            stood = All.ToDictionary(role => role, role => p.Member(role)!.Position.Flat());
        }, passes: takeovers is null, godMode: takeovers is not null);
        return stood;
    }
}
