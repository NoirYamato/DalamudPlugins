using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P2Forsaken;

namespace AnoMech.Scenarios.Umad.P2ForsakenKefka;

// One run's rolls, each from a fork of its own, so pinning one leaves every other as the seed had it.
public sealed class UmadP2ForsakenKefkaState
{
    // The slots of UmadP2TrineLattice that burst together, in order: three of the ring, one, then the last two and the
    // middle one.
    public IReadOnlyList<IReadOnlyList<int>> Trines { get; }
    public bool MiddlePointsEast { get; }

    // The wing that glows, whose half of the arena goes: his left or his right.
    public UmadP2Wing Wing { get; }

    public PartyRole CloseTank { get; }
    public PartyRole FarTank => CloseTank == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;

    // Where the run starts (Start from), and when that is on the phase's clock.
    public UmadP2ForsakenKefkaPart StartsWith { get; }
    public float StartsAt => UmadP2ForsakenKefkaParts.FightClock(StartsWith);

    // Forsaken's own rolls, once it starts.
    public UmadP2ForsakenState? Forsaken { get; internal set; }

    internal SimEnemy? Kefka { get; set; }

    public UmadP2ForsakenKefkaState(Rng rng, UmadP2ForsakenKefkaStateOverrides overrides)
    {
        // UNVERIFIED: how likely each pattern is, and which of the three left bursts second; taken as even.
        var trines = rng.Fork("umad-p2-trines");
        var rolledPattern = (UmadP2TrinePattern)trines.NextInt(3);
        var (from, turnsBack) = (trines.NextInt(UmadP2TrineLattice.Ring), trines.NextBool());
        var second = trines.NextInt(3);
        var pointsEast = trines.NextBool();

        var first = Lay(overrides.TrinePattern ?? rolledPattern, from, turnsBack);
        var left = Enumerable.Range(0, UmadP2TrineLattice.Ring).Except(first).ToList();
        var next = left[second];
        if (overrides.Trines is { } pinned) (first, next) = pinned;
        var last = Enumerable.Range(0, UmadP2TrineLattice.Ring).Except(first).Where(slot => slot != next);
        Trines = [first, [next], [.. last, UmadP2TrineLattice.Middle]];
        MiddlePointsEast = overrides.MiddlePointsEast ?? pointsEast;

        var wing = rng.Fork("umad-p2-wing").NextBool() ? UmadP2Wing.Left : UmadP2Wing.Right;
        Wing = overrides.Wing ?? wing;
        CloseTank = overrides.CloseTank == UmadP2CloseTank.OffTank ? PartyRole.OffTank : PartyRole.MainTank;

        StartsWith = StartFromSetting.Of(overrides.StartFrom, UmadP2ForsakenKefkaParts.All);
    }

    private static IReadOnlyList<int> Lay(UmadP2TrinePattern pattern, int from, bool turnsBack)
    {
        int[] steps = pattern switch
        {
            UmadP2TrinePattern.Apart => [0, 2, 4],
            UmadP2TrinePattern.SideBySide => [0, 1, 2],
            _ => [0, 1, 3],
        };
        return steps.Select(step => (from + (turnsBack ? UmadP2TrineLattice.Ring - step : step)) % UmadP2TrineLattice.Ring).ToList();
    }
}
