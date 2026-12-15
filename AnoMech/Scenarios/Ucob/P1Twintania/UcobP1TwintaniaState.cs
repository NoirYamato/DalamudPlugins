using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ucob.P1Twintania;

// One run's rolls and the party's picks, each roll from a fork of its own, so pinning one leaves every other as the seed
// had it.
public sealed class UcobP1TwintaniaState
{
    public const int TwisterSets = 3;
    public const int TwistersPerSet = 4;
    public static readonly IReadOnlyList<int> HatchesPerGenerate = [1, 1, 2, 2, 2];

    // The order the strat sends a Generate's two marked players by: the first to neurolink A, the second to B.
    public static readonly IReadOnlyList<PartyRole> HatchOrder =
        [PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.MeleeDpsB, PartyRole.CasterDps];

    public PartyRole FirstFireballOut { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Twisters { get; }
    public PartyRole FirstFireball { get; }
    public PartyRole LateFireball { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Hatches { get; }
    public PartyRole TargetedLiquidHell { get; }

    // Where the run starts (Start from), and when that is on the phase's clock, which runs from the pull.
    public UcobP1TwintaniaPart StartsWith { get; }
    public float StartsAt => UcobP1TwintaniaParts.FightClock(StartsWith);

    // The run's Twintania, which the strat provokes, and her neurolinks, which it walks to; the scenario sets them.
    internal SimEnemy? Twintania { get; set; }
    internal UcobNeurolinks Neurolinks { get; set; } = new();
    internal UcobLiquidHell LiquidHell { get; set; } = new();

    public UcobP1TwintaniaState(Rng rng, UcobP1TwintaniaStateOverrides overrides)
    {
        FirstFireballOut = overrides.FirstFireballOut is PartyRole.ShieldHealer ? PartyRole.ShieldHealer : PartyRole.RegenHealer;

        var twisters = rng.Fork("ucob-p1-twisters");
        var rolledTwisters = Enumerable.Range(0, TwisterSets)
            .Select(_ => (IReadOnlyList<PartyRole>)twisters.Shuffle(PerRole.All).Take(TwistersPerSet).ToList()).ToList();
        Twisters = overrides.Twisters is { Count: TwisterSets } pinnedTwisters ? pinnedTwisters : rolledTwisters;

        var fireballs = rng.Fork("ucob-p1-fireballs");
        var stackers = PerRole.All.Where(seat => !seat.IsTank() && seat != FirstFireballOut).ToArray();
        var rolledFirst = fireballs.NextObj(stackers);
        var rolledLate = fireballs.NextObj(PerRole.All.Where(seat => !seat.IsTank()).ToArray());
        FirstFireball = overrides.FirstFireball ?? rolledFirst;
        LateFireball = overrides.LateFireball ?? rolledLate;

        var hatches = rng.Fork("ucob-p1-hatches");
        var rolledHatches = HatchesPerGenerate
            .Select(count => (IReadOnlyList<PartyRole>)hatches.Shuffle(HatchOrder).Take(count).OrderBy(Order).ToList()).ToList();
        Hatches = overrides.Hatches is { Count: 5 } pinnedHatches
            ? pinnedHatches.Select(set => (IReadOnlyList<PartyRole>)set.OrderBy(Order).ToList()).ToList()
            : rolledHatches;

        // Never the main tank, nor a player still holding a hatch as the drops start.
        var targeted = rng.Fork("ucob-p1-targeted-liquid-hell");
        var rolledTargeted = targeted.NextObj(PerRole.All.Where(seat => seat != PartyRole.MainTank && !Hatches[2].Contains(seat)).ToArray());
        TargetedLiquidHell = overrides.TargetedLiquidHell ?? rolledTargeted;
        StartsWith = StartFromSetting.Of(overrides.StartFrom, UcobP1TwintaniaParts.All);
    }

    private static int Order(PartyRole seat)
    {
        var index = HatchOrder.ToList().IndexOf(seat);
        return index < 0 ? HatchOrder.Count : index;
    }
}
