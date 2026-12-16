using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P1Fatebreaker;

// One run's setup, every roll drawn here in the fight's order from the phase's own fork, each whether or not it is
// forced, so forcing one leaves the others as the seed had them. Directions are eighths of the clock from north.
public sealed class FruP1FatebreakerState
{
    private const string FatebreakersRolls = "fru-p1-fatebreaker";
    public const int FallOfFaithTethers = 4;

    // The towers' counts north to south: three towers of one to four that take six in all, each order alike.
    // UNVERIFIED how often the game picks each.
    private static readonly int[][] TowerCountRolls =
    [
        [1, 1, 4], [1, 4, 1], [4, 1, 1],
        [1, 2, 3], [1, 3, 2], [2, 1, 3], [2, 3, 1], [3, 1, 2], [3, 2, 1],
        [2, 2, 2],
    ];

    public FruP1Element FirstCyclonicBreak { get; }
    public FruP1Element UtopianSky { get; }
    public FruP1Axis SafeAxis { get; }
    // The three images that raise their swords, one on each other axis, as eighths.
    public IReadOnlyList<int> RaisedSwords { get; }
    public FruP1Element SecondCyclonicBreak { get; }
    public FruP1Element TurnOfTheHeavens { get; }
    public FruP1Side SmallHalos { get; }
    public IReadOnlyList<PartyRole> BoundOfFaith { get; }
    public IReadOnlyList<PartyRole> FallOfFaith { get; }
    public IReadOnlyList<FruP1Element> FallOfFaithElements { get; }
    public FruP1Element BurntStrike { get; }
    public FruP1Side Towers { get; }
    // North, middle, south.
    public IReadOnlyList<int> TowerCounts { get; }

    public FruP1FatebreakerPart StartsWith { get; }
    public float StartsAt => FruP1FatebreakerParts.FightClock(StartsWith);

    public FruP1FatebreakerState(Rng rng, FruP1FatebreakerStateOverrides overrides)
    {
        var rolls = rng.Fork(FatebreakersRolls);
        var firstCyclone = Element(rolls);
        var utopianSky = Element(rolls);
        var safeAxis = (FruP1Axis)rolls.Next(4);
        var raisedEnds = Enumerable.Range(0, 3).Select(_ => rolls.Next(2)).ToList();
        var secondCyclone = Element(rolls);
        var turn = Element(rolls);
        var halos = (FruP1Side)rolls.Next(2);
        var bound = rolls.Shuffle(PerRole.All).Take(2).ToList();
        var faith = rolls.Shuffle(PerRole.All).Take(FallOfFaithTethers).ToList();
        var faithElements = Enumerable.Range(0, FallOfFaithTethers).Select(_ => Element(rolls)).ToList();
        var burntStrike = Element(rolls);
        var towers = (FruP1Side)rolls.Next(2);
        var towerCounts = TowerCountRolls[rolls.Next(TowerCountRolls.Length)];

        FirstCyclonicBreak = overrides.FirstCyclonicBreak ?? firstCyclone;
        UtopianSky = overrides.UtopianSky ?? utopianSky;
        SafeAxis = overrides.SafeAxis ?? safeAxis;
        RaisedSwords = Enumerable.Range(0, 4).Where(axis => axis != (int)SafeAxis)
            .Select((axis, i) => axis + 4 * raisedEnds[i]).ToList();
        SecondCyclonicBreak = overrides.SecondCyclonicBreak ?? secondCyclone;
        TurnOfTheHeavens = overrides.TurnOfTheHeavens ?? turn;
        SmallHalos = overrides.SmallHalos ?? halos;
        BoundOfFaith = overrides.BoundOfFaithPin ?? bound;
        FallOfFaith = overrides.FallOfFaithPin ?? faith;
        FallOfFaithElements = overrides.FallOfFaithElementsPin ?? faithElements;
        BurntStrike = overrides.BurntStrike ?? burntStrike;
        Towers = overrides.Towers ?? towers;
        TowerCounts = overrides.TowerCountsPin ?? towerCounts;
        StartsWith = StartFromSetting.Of(overrides.StartFrom, FruP1FatebreakerParts.All);
    }

    private static FruP1Element Element(Rng rolls) => rolls.Next(2) == 0 ? FruP1Element.Fire : FruP1Element.Lightning;

    // The safe axis' end in the west half (N, NW, W or SW): group one's.
    public int SafeEndOfGroupOne => SafeAxis switch
    {
        FruP1Axis.NorthSouth => 0,
        FruP1Axis.NortheastSouthwest => 5,
        FruP1Axis.EastWest => 6,
        _ => 7,
    };

    // The side Bound of Faith's halos leave room on: +1 east, -1 west.
    public float SafeSide => SmallHalos == FruP1Side.East ? 1f : -1f;

    public float TowerSide => Towers == FruP1Side.East ? 1f : -1f;
}
