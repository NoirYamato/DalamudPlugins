using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

public enum TeaP4FinalWordKind { LightBeacon, Light, DarkBeacon, Dark }

// One run's setup. Each part's rolls are drawn here in the fight's order, each whether or not it is forced, so forcing
// one leaves the others as the seed had them, and from a fork of the run's stream of the part's own, drawn whatever part
// the run starts at: a draw added to the run's stream, or to another part's fork, would shift every later draw of a
// seed. The prisons roll nothing.
public sealed class TeaP4PerfectAlexanderState
{
    private const string TheFinalWordsRolls = "tea-p4-final-word";
    private const string AlphasRolls = "tea-p4-alpha";
    private const string BetasRolls = "tea-p4-beta";
    private const string TheJudgmentsRolls = "tea-p4-judgment";

    // The Final Word's dealing, slot by slot: the light beacon, its three followers, the dark beacon, its three.
    private static readonly TeaP4FinalWordKind[] Slots =
    [
        TeaP4FinalWordKind.LightBeacon, TeaP4FinalWordKind.Light, TeaP4FinalWordKind.Light, TeaP4FinalWordKind.Light,
        TeaP4FinalWordKind.DarkBeacon, TeaP4FinalWordKind.Dark, TeaP4FinalWordKind.Dark, TeaP4FinalWordKind.Dark,
    ];

    public TeaP4PerfectAlexanderParts Parts { get; }

    // Headless runs that press the player's own actions themselves, while the debug driver still walks it.
    internal bool PlayerPressesItsOwnActions { get; }

    // The run's Perfect Alexander, which the strat reads and puts a later start's state in place through; the scenario
    // sets it.
    internal TeaP4PerfectAlexander? Fight { get; init; }

    // In the dealing's slot order.
    public IReadOnlyList<TeaP4MarchRole> FinalWord { get; }
    public TeaP4Order FirstOrder { get; }
    public TeaP4Order SecondOrder => FirstOrder == TeaP4Order.Motion ? TeaP4Order.Stillness : TeaP4Order.Motion;
    public TeaP4OpticalSightKind FirstOpticalSight { get; }
    public TeaP4OpticalSightKind SecondOpticalSight
        => FirstOpticalSight == TeaP4OpticalSightKind.Spread ? TeaP4OpticalSightKind.Stack : TeaP4OpticalSightKind.Spread;
    // The stack's markers go on its first two living seats.
    public IReadOnlyList<PartyRole> StackOrder { get; }

    public TeaP4PerfectAlexanderState(Rng rng, SimParty party, TeaP4PerfectAlexanderStateOverrides overrides)
    {
        Parts = TeaP4PerfectAlexanderParts.From(overrides);
        PlayerPressesItsOwnActions = overrides.PlayerPressesItsOwnActions;

        var finalWord = rng.Fork(TheFinalWordsRolls);
        var dealt = finalWord.Shuffle(PerRole.All);
        var motionFirst = finalWord.NextBool();
        var spreadFirst = finalWord.NextBool();
        var stackOrder = finalWord.Shuffle(PerRole.All);
        FinalWord = overrides.FinalWordDeal ?? Deal(dealt, overrides.FinalWord.Resolve(party.PlayerRole));
        FirstOrder = overrides.FirstOrder ?? (motionFirst ? TeaP4Order.Motion : TeaP4Order.Stillness);
        FirstOpticalSight = overrides.FirstOpticalSight ?? (spreadFirst ? TeaP4OpticalSightKind.Spread : TeaP4OpticalSightKind.Stack);
        var asked = overrides.StackMarker.Resolve(party.PlayerRole).ToDictionary(choice => choice.Role, choice => choice.Value);
        var ordered = stackOrder.OrderBy(seat => asked.TryGetValue(seat, out var yes) ? yes ? 0 : 2 : 1).ToList();
        StackOrder = overrides.StackMarked is { } marked
            ? [marked.First, marked.Second, .. ordered.Where(seat => seat != marked.First && seat != marked.Second)]
            : ordered;

        _ = rng.Fork(AlphasRolls);
        _ = rng.Fork(BetasRolls);
        _ = rng.Fork(TheJudgmentsRolls);
    }

    public static TeaP4MarchRole RoleOf(PartyRole seat, TeaP4FinalWordKind kind)
        => new(seat, kind is TeaP4FinalWordKind.LightBeacon or TeaP4FinalWordKind.Light ? TeaP4Colour.Light : TeaP4Colour.Dark,
            kind is TeaP4FinalWordKind.LightBeacon or TeaP4FinalWordKind.DarkBeacon);

    // Each seat that asked for a kind trades with whoever holds the first slot of that kind not already asked for; one
    // asking for a kind every slot of which is taken keeps what it was dealt.
    private static IReadOnlyList<TeaP4MarchRole> Deal(IReadOnlyList<PartyRole> shuffled, IReadOnlyList<(PartyRole Role, TeaP4FinalWordKind Value)> asked)
    {
        var slots = shuffled.ToArray();
        var claimed = new HashSet<int>();
        foreach (var (seat, kind) in asked)
        {
            var mine = Array.IndexOf(slots, seat);
            var slot = Slots[mine] == kind && !claimed.Contains(mine)
                ? mine
                : Enumerable.Range(0, Slots.Length).Where(i => Slots[i] == kind && !claimed.Contains(i)).DefaultIfEmpty(-1).First();
            if (slot < 0) continue;
            (slots[mine], slots[slot]) = (slots[slot], slots[mine]);
            claimed.Add(slot);
        }
        return slots.Select((seat, slot) => RoleOf(seat, Slots[slot])).ToList();
    }
}
