using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Amr.Moko;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Where the two party finder strats part: which wall each player takes at the shadows.
public class AmrMokoPartyFinderAiTests
{
    private const int Eu = 0, Na = 1;

    // The shadow to the west tethers the first of the two, the one to the east the second. With the claws to the east and west the
    // first wall is the northern one, otherwise the western one.
    private static readonly TestCaseData[] Walls =
    [
        Case("EU: supports the first wall, DPS the second", Eu, MainTank, MeleeDpsA, [MainTank, RegenHealer]),
        Case("EU: whichever shadow it is", Eu, PhysRangedDps, RegenHealer, [MainTank, RegenHealer]),
        Case("EU: both supports tethered, tank and melee swap", Eu, MainTank, RegenHealer, [RegenHealer, MeleeDpsA]),
        Case("EU: both DPS tethered, tank and melee swap", Eu, PhysRangedDps, MeleeDpsA, [RegenHealer, MeleeDpsA]),
        Case("NA: the western shadow's player the first wall, with its own half", Na, MainTank, MeleeDpsA, [MainTank, RegenHealer]),
        Case("NA: and the other way round", Na, PhysRangedDps, RegenHealer, [MeleeDpsA, PhysRangedDps]),
        Case("NA: both supports tethered, the tank with the ranged", Na, MainTank, RegenHealer, [MainTank, PhysRangedDps]),
        Case("NA: both DPS tethered, the melee with the healer", Na, PhysRangedDps, MeleeDpsA, [MainTank, PhysRangedDps]),
    ];

    private static TestCaseData Case(string name, int strat, PartyRole west, PartyRole east, PartyRole[] first)
        => new TestCaseData(strat, west, east, first).SetArgDisplayNames(name);

    [TestCaseSource(nameof(Walls))]
    public void EachTakesItsWallAtTheFirstShadows(int strat, PartyRole west, PartyRole east, PartyRole[] first)
    {
        foreach (var claws in Enum.GetValues<AmrClaws>())
        {
            var stood = Stood(strat, AmrMokoPart.FirstTwins, 155.3f, o => (o.Twins[west], o.Twins[east], o.FirstClaws) = (AmrTwinPlace.FirstWest, AmrTwinPlace.FirstEast, claws));
            var atTheFirst = stood.Where(one => (claws == AmrClaws.EastAndWest ? one.Value.Y : one.Value.X) < -10f).Select(one => one.Key);
            Assert.That(atTheFirst, Is.EquivalentTo(first), $"{claws}");
        }
    }

    // EU sends the supports to the northern or southern wall of the two left. NA sends them to the one away from the blue archer
    // whichever corner it shoots: north or south for one by the east or the west wall, and east or west for the others.
    [Test]
    public void EachTakesItsWallAtSoldiersOfDeath([Values(Eu, Na)] int strat, [Values] AmrCorner blue, [Values] bool mirrored)
    {
        AmrArcher archer = default;
        var stood = Stood(strat, AmrMokoPart.Soldiers, 287.9f, o => (o.BlueCorner, o.ArchersMirrored) = (blue, mirrored), state => archer = state.Archers.Single(one => one.Form == AmrForm.Blue));

        var northOrSouth = new Vector2(0f, archer.Shoots.Y > 0f ? -1f : 1f);
        var eastOrWest = new Vector2(archer.Shoots.X > 0f ? -1f : 1f, 0f);
        var supports = strat == Eu || MathF.Abs(archer.Stands.X) > 20f ? northOrSouth : eastOrWest;
        Assert.Multiple(() =>
        {
            foreach (var role in new[] { MainTank, RegenHealer }) Assert.That(Vector2.Dot(stood[role], supports), Is.GreaterThan(18f), $"{role}");
            foreach (var role in new[] { MeleeDpsA, PhysRangedDps }) Assert.That(Vector2.Dot(stood[role], supports == northOrSouth ? eastOrWest : northOrSouth), Is.GreaterThan(18f), $"{role}");
        });
    }

    // Two within 6 y of each other wipe the party.
    [Test]
    public void TheBotsKeepTheirShadowsApart([Values(Eu, Na)] int strat)
    {
        var starts = AmrMokoParts.FightClock(AmrMokoPart.FirstTwins);
        for (var run = 0; run < 5; run++)
            AmrMokoScenarioTests.Play(AmrMokoPart.FirstTwins, Random.Shared.Next(), stopAt: 289.1f - starts, strat: strat, probe: p =>
            {
                foreach (var jump in new[] { 155.57f, 176.40f, 288.03f })
                {
                    if (!p.Crossed(jump + 0.8f - starts)) continue;
                    var landed = AmrMokoScenarioTests.State(p).Shadows.Values.Select(shadow => shadow.Position.Flat()).ToList();
                    foreach (var (one, at) in landed.Select((one, at) => (one, at)))
                        Assert.That(landed.Skip(at + 1).Select(other => Vector2.Distance(one, other)), Has.All.GreaterThan(6.5f), $"at {jump}");
                }
            });
    }

    // Which side of their partner each goes shows on their own shadow alone, and not before its blade does.
    [Test]
    public void NoBotGivesAwayASideAtSoldiersOfDeath([Values(Eu, Na)] int strat)
    {
        var seed = Random.Shared.Next();
        var (left, right) = (Waits(AmrBlade.Left), Waits(AmrBlade.Right));
        foreach (var role in AmrMokoScenarioTests.All) Assert.That(Vector2.Distance(left[role], right[role]), Is.LessThan(0.05f), $"{role}");

        Dictionary<PartyRole, Vector2> Waits(AmrBlade tanks)
            => Stood(strat, AmrMokoPart.Soldiers, 281.8f, o => o.SoldierBlades[MainTank] = o.SoldierBlades[MeleeDpsA] = tanks, seed: seed);
    }

    private static Dictionary<PartyRole, Vector2> Stood(int strat, AmrMokoPart part, float at, Action<AmrMokoStateOverrides> pin, Action<AmrMokoState>? look = null, int? seed = null)
    {
        Dictionary<PartyRole, Vector2> stood = [];
        var starts = AmrMokoParts.FightClock(part);
        AmrMokoScenarioTests.Play(part, seed ?? Random.Shared.Next(), pin, stopAt: at + 0.1f - starts, strat: strat, probe: p =>
        {
            if (!p.Crossed(at - starts)) return;
            look?.Invoke(AmrMokoScenarioTests.State(p));
            stood = AmrMokoScenarioTests.All.ToDictionary(role => role, role => p.Member(role)!.Position.Flat());
        });
        return stood;
    }
}
