using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopP1Constants;

namespace AnoMech.Scenarios.Top.P1Omega;

// One run's rolls, each from a fork of its own, so pinning one leaves every other as the seed had it. Program Loop and
// Pantokrator each deal the numbers 1 to 4 to two players apiece. The two sets of four tower spots each split into two
// pairs, and the four pairs are dealt over Program Loop's rounds, so each spot shows once. Pantokrator's first flame pair
// stands on a multiple of 30 degrees and the rest turn one way; Wave Cannon Kyrios marks three of the six non-tanks,
// then the other three.
public sealed class TopP1OmegaState
{
    public const int Rounds = 4;
    public const int FlamePairs = 14;

    public static readonly IReadOnlyList<PartyRole> NonTanks =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB,
        PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    // Every pair of tower spots a round can show: two of one set's four.
    public static readonly IReadOnlyList<(float A, float B)> TowerPairsShown =
        new[] { P1Geometry.TowerSetA, P1Geometry.TowerSetB }
            .SelectMany(set => Enumerable.Range(0, set.Length)
                .SelectMany(i => Enumerable.Range(i + 1, set.Length - i - 1).Select(j => (set[i], set[j]))))
            .ToList();

    // Each seat's number, 1 to 4, in PerRole.All's order.
    public IReadOnlyList<int> ProgramLoopNumbers { get; }
    public IReadOnlyList<int> PantokratorNumbers { get; }
    public IReadOnlyList<(float A, float B)> TowerPairs { get; }

    // Whom Program Loop's tethers go to as they appear: the first two of these still up.
    public IReadOnlyList<PartyRole> TethersGoTo { get; }

    // The first flame pair's bearing in degrees, and +1 for a clockwise turn after it, -1 for counter-clockwise.
    public float FlameStart { get; private set; }
    public int FlameTurn { get; }

    public IReadOnlyList<PartyRole> WaveCannonFirst { get; }
    public IReadOnlyList<PartyRole> WaveCannonSecond { get; }

    // Where the run starts (Start from), and when that is on the phase's clock, which runs from the pull.
    public TopP1OmegaPart StartsWith { get; }
    public float StartsAt => TopP1OmegaParts.FightClock(StartsWith);

    internal SimEnemy? Omega { get; set; }

    // Program Loop's tethers as they stand, which the strat reads; the scenario keeps them.
    internal IReadOnlyList<SimTether> Tethers { get; set; } = [];

    public TopP1OmegaState(Rng rng, TopP1OmegaStateOverrides overrides, PartyRole player)
    {
        var programLoop = Numbers(rng.Fork("top-p1-program-loop"), overrides.ProgramLoopNumber, player);
        ProgramLoopNumbers = overrides.ProgramLoopPin is { Count: 8 } pinnedLoop ? pinnedLoop : programLoop;

        var towers = rng.Fork("top-p1-towers");
        var rolledTowers = towers.Shuffle(
            TwoPairs(P1Geometry.TowerSetA, towers.Next(3)).Concat(TwoPairs(P1Geometry.TowerSetB, towers.Next(3)))).ToList();
        TowerPairs = overrides.TowerPairs is { Count: Rounds } pinnedTowers ? pinnedTowers : rolledTowers;

        var tethers = rng.Fork("top-p1-tethers").Shuffle(PerRole.All).ToList();
        TethersGoTo = overrides.TethersGoTo is { Count: 8 } pinnedTethers ? pinnedTethers : tethers;

        var pantokrator = Numbers(rng.Fork("top-p1-pantokrator"), overrides.PantokratorNumber, player);
        PantokratorNumbers = overrides.PantokratorPin is { Count: 8 } pinnedPanto ? pinnedPanto : pantokrator;

        var flames = rng.Fork("top-p1-flames");
        var rolledStart = 30f * flames.Next(6);
        var rolledTurn = flames.NextSign();
        FlameStart = overrides.FlameThrowerStart ?? rolledStart;
        FlameTurn = overrides.FlameThrowerRotation switch
        {
            TopP1Rotation.Clockwise => 1,
            TopP1Rotation.CounterClockwise => -1,
            _ => rolledTurn,
        };

        var waveCannon = rng.Fork("top-p1-wave-cannon");
        var rolledFirst = waveCannon.Shuffle(NonTanks).Take(3).ToList();
        var first = overrides.WaveCannonFirst is { Count: 3 } pinnedFirst ? pinnedFirst : rolledFirst;
        WaveCannonFirst = first;
        WaveCannonSecond = NonTanks.Where(seat => !first.Contains(seat)).ToList();

        StartsWith = StartFromSetting.Of(overrides.StartFrom, TopP1OmegaParts.All);
    }

    public int ProgramLoopNumber(PartyRole seat) => ProgramLoopNumbers[(int)seat];
    public int PantokratorNumber(PartyRole seat) => PantokratorNumbers[(int)seat];

    // The first pair stands a multiple of 30 degrees from where he faces as he casts Pantokrator.
    internal void FlamesFollow(float omegasBearing)
    {
        var off = Normalize(omegasBearing) % 30f;
        FlameStart += off > 15f ? off - 30f : off;
    }

    // The first flame pair's bearing and the opposite one, `pair` pairs on, in degrees clockwise from north.
    public float FlameBearing(int pair) => Normalize(FlameStart + 30f * FlameTurn * pair);

    // A forced seat takes its number first; every other seat takes the shuffled pool's next.
    private static IReadOnlyList<int> Numbers(Rng rng, PerRoleSetting<TopP1Number> setting, PartyRole player)
    {
        var pool = rng.Shuffle(1, 1, 2, 2, 3, 3, 4, 4).ToList();
        var numbers = new int[8];
        foreach (var (role, value) in setting.Resolve(player))
            if (pool.Remove((int)value + 1)) numbers[(int)role] = (int)value + 1;
        foreach (var seat in PerRole.All)
        {
            if (numbers[(int)seat] != 0) continue;
            numbers[(int)seat] = pool[0];
            pool.RemoveAt(0);
        }
        return numbers;
    }

    // A set's first spot with one of its other three, and the two left with each other.
    private static IEnumerable<(float A, float B)> TwoPairs(float[] set, int split)
    {
        var left = Enumerable.Range(1, 3).Where(i => i != split + 1).ToList();
        return [(set[0], set[split + 1]), (set[left[0]], set[left[1]])];
    }

    private static float Normalize(float degrees) => ((degrees % 360f) + 360f) % 360f;
}
