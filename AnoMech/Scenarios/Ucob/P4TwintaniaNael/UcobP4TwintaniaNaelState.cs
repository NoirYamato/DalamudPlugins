using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ucob.P4TwintaniaNael;

// One run's rolls, each from a fork of its own, so pinning one leaves every other as the seed had it. Generate marks
// three of the four DPS each time; four twisters drop each set; the second quote always opens with the other move.
public sealed class UcobP4TwintaniaNaelState
{
    public const int Generates = 2;
    public const int HatchesPerGenerate = 3;
    public const int TwisterSets = 4;
    public const int TwistersPerSet = 4;
    public const int QuoteCount = 2;

    public static readonly IReadOnlyList<PartyRole> Dps =
        [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    public IReadOnlyList<UcobP4Quote> Quotes { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Hatches { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Twisters { get; }
    public IReadOnlyList<PartyRole> RavenDives { get; }
    public IReadOnlyList<PartyRole> Beams { get; }

    // Where the run starts (Start from), and when that is on the phase's clock, which runs from 5 s before Bahamut
    // Prime's favour lands.
    public UcobP4TwintaniaNaelPart StartsWith { get; }
    public float StartsAt => UcobP4TwintaniaNaelParts.FightClock(StartsWith);

    // The run's bosses and what the strat reads of the arena; the scenario sets them.
    internal SimEnemy? Twintania { get; set; }
    internal SimEnemy? Nael { get; set; }
    internal UcobNeurolinks Neurolinks { get; } = new();
    internal UcobLiquidHell LiquidHell { get; } = new();

    public UcobP4TwintaniaNaelState(Rng rng, UcobP4TwintaniaNaelStateOverrides overrides, PartyRole player)
    {
        var quotes = rng.Fork("ucob-p4-quotes");
        var rolledFirst = quotes.Next(4);
        var rolledSecond = quotes.Next(2);
        var first = overrides.Quote1
                    ?? (overrides.Quote2 is { } pinnedSecond ? OtherKind(pinnedSecond)[rolledFirst % 2] : (UcobP4Quote)rolledFirst);
        var second = overrides.Quote2 ?? OtherKind(first)[rolledSecond];
        Quotes = [first, second];

        var hatches = rng.Fork("ucob-p4-hatches");
        var rolledHatches = Enumerable.Range(0, Generates)
            .Select(set => Marked(hatches.Shuffle(Dps), overrides.Hatch(set).Resolve(player)))
            .ToList();
        Hatches = overrides.HatchesPin is { Count: Generates } pinnedHatches ? pinnedHatches : rolledHatches;

        var twisters = rng.Fork("ucob-p4-twisters");
        var rolledTwisters = Enumerable.Range(0, TwisterSets)
            .Select(_ => (IReadOnlyList<PartyRole>)twisters.Shuffle(PerRole.All).Take(TwistersPerSet).ToList()).ToList();
        Twisters = overrides.Twisters is { Count: TwisterSets } pinnedTwisters ? pinnedTwisters : rolledTwisters;

        var dives = rng.Fork("ucob-p4-raven-dives");
        var rolledDives = Enumerable.Range(0, QuoteCount).Select(_ => dives.NextRole()).ToList();
        RavenDives = overrides.RavenDives is { Count: QuoteCount } pinnedDives ? pinnedDives : rolledDives;

        var beams = rng.Fork("ucob-p4-beams");
        var rolledBeams = Enumerable.Range(0, QuoteCount).Select(_ => beams.NextRole()).ToList();
        Beams = overrides.Beams is { Count: QuoteCount } pinnedBeams ? pinnedBeams : rolledBeams;
        StartsWith = StartFromSetting.Of(overrides.StartFrom, UcobP4TwintaniaNaelParts.All);
    }

    // The quotes that open with the other move.
    public static IReadOnlyList<UcobP4Quote> OtherKind(UcobP4Quote quote) => UcobP4TwintaniaNaelStateOverrides.OpensWithDynamo(quote)
        ? [UcobP4Quote.ChariotBeamDive, UcobP4Quote.ChariotDiveBeam]
        : [UcobP4Quote.DynamoDiveBeam, UcobP4Quote.DynamoChariotDive];

    public static IReadOnlyList<UcobQuoteMove> Moves(UcobP4Quote quote) => quote switch
    {
        UcobP4Quote.ChariotBeamDive => [UcobQuoteMove.Chariot, UcobQuoteMove.Beam, UcobQuoteMove.RavenDive],
        UcobP4Quote.ChariotDiveBeam => [UcobQuoteMove.Chariot, UcobQuoteMove.RavenDive, UcobQuoteMove.Beam],
        UcobP4Quote.DynamoDiveBeam => [UcobQuoteMove.Dynamo, UcobQuoteMove.RavenDive, UcobQuoteMove.Beam],
        _ => [UcobQuoteMove.Dynamo, UcobQuoteMove.Chariot, UcobQuoteMove.RavenDive],
    };

    public static uint Yell(UcobP4Quote quote) => quote switch
    {
        UcobP4Quote.ChariotBeamDive => UcobQuotes.ChariotBeamDive,
        UcobP4Quote.ChariotDiveBeam => UcobQuotes.ChariotDiveBeam,
        UcobP4Quote.DynamoDiveBeam => UcobQuotes.DynamoDiveBeam,
        _ => UcobQuotes.DynamoChariotDive,
    };

    // The strat's neurolinks: the left melee takes A, the right melee B, the physical ranged C, and the caster whichever
    // is left. Null for a seat Generate didn't mark.
    public static WaymarkSlot? LinkFor(IReadOnlyList<PartyRole> marked, PartyRole seat)
    {
        if (!marked.Contains(seat)) return null;
        return seat switch
        {
            PartyRole.MeleeDpsA => WaymarkSlot.A,
            PartyRole.MeleeDpsB => WaymarkSlot.B,
            PartyRole.PhysRangedDps => WaymarkSlot.C,
            PartyRole.CasterDps when !marked.Contains(PartyRole.MeleeDpsA) => WaymarkSlot.A,
            PartyRole.CasterDps when !marked.Contains(PartyRole.MeleeDpsB) => WaymarkSlot.B,
            PartyRole.CasterDps => WaymarkSlot.C,
            _ => null,
        };
    }

    // The rolled order's first three, the DPS set to take one first and those set to refuse one passed over.
    private static IReadOnlyList<PartyRole> Marked(IReadOnlyList<PartyRole> order, IReadOnlyList<(PartyRole Role, UcobP4Hatch Value)> forced)
    {
        var takes = forced.Where(pick => pick.Value == UcobP4Hatch.Hatch && Dps.Contains(pick.Role)).Select(pick => pick.Role);
        var refuses = forced.Where(pick => pick.Value == UcobP4Hatch.NoHatch).Select(pick => pick.Role).ToHashSet();
        var marked = takes.Take(HatchesPerGenerate).ToList();
        foreach (var seat in order.Where(seat => !refuses.Contains(seat) && !marked.Contains(seat)))
        {
            if (marked.Count == HatchesPerGenerate) break;
            marked.Add(seat);
        }
        foreach (var seat in order.Where(seat => !marked.Contains(seat)))
        {
            if (marked.Count == HatchesPerGenerate) break;
            marked.Add(seat);
        }
        return order.Where(marked.Contains).ToList();
    }
}
