using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

public enum TeaP4FinalWordKind { LightBeacon, Light, DarkBeacon, Dark }

public enum TeaP4AlphaRole { Defamation, SharedSentence, AggravatedAssault, Nothing }

public enum TeaP4SafeClone { NorthNorthWest, NorthNorthEast }

// One run's setup. Each part's rolls are drawn here in the fight's order, each whether or not it is forced, so forcing
// one leaves the others as the seed had them, and from a fork of the run's stream of the part's own, drawn whatever part
// the run starts at: a draw added to the run's stream, or to another part's fork, would shift every later draw of a
// seed. The prisons roll nothing.
public sealed class TeaP4PerfectAlexanderState
{
    private const string TheFinalWordsRolls = "tea-p4-final-word";
    private const string AlphasRolls = "tea-p4-alpha";

    // Alpha's dealing, slot by slot: three with nothing, three Aggravated Assaults, the defamation, the Shared Sentence.
    private static readonly TeaP4AlphaRole[] AlphaSlots =
    [
        TeaP4AlphaRole.Nothing, TeaP4AlphaRole.Nothing, TeaP4AlphaRole.Nothing,
        TeaP4AlphaRole.AggravatedAssault, TeaP4AlphaRole.AggravatedAssault, TeaP4AlphaRole.AggravatedAssault,
        TeaP4AlphaRole.Defamation, TeaP4AlphaRole.SharedSentence,
    ];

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

    // Alpha's: the seats in its dealing's slot order (AlphaRoleOfSlot), the order each clone shows, and the bearing of the clone
    // that fires no cross.
    public IReadOnlyList<PartyRole> AlphaOrder { get; }
    public TeaP4Order AlphaFirst { get; }
    public TeaP4Order AlphaSecond { get; }
    public float SafeClone { get; }
    // Whether each clone's cross is drawn ahead of its fire (TeaP4Clones.CrossOmens).
    internal bool CrossOmens { get; }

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

        var alpha = rng.Fork(AlphasRolls);
        var alphaDealt = alpha.Shuffle(PerRole.All);
        var alphaMotionFirst = alpha.NextBool();
        var alphaMotionSecond = alpha.NextBool();
        var safeNorthNorthWest = alpha.NextBool();
        AlphaOrder = overrides.AlphaOrderPin ?? DealAlpha(alphaDealt, overrides.AlphaRole.Resolve(party.PlayerRole));
        AlphaFirst = overrides.AlphaFirst ?? (alphaMotionFirst ? TeaP4Order.Motion : TeaP4Order.Stillness);
        AlphaSecond = overrides.AlphaSecond ?? (alphaMotionSecond ? TeaP4Order.Motion : TeaP4Order.Stillness);
        SafeClone = (overrides.AlphaSafeClone ?? (safeNorthNorthWest ? TeaP4SafeClone.NorthNorthWest : TeaP4SafeClone.NorthNorthEast)) switch
        {
            TeaP4SafeClone.NorthNorthWest => 337.5f,
            _ => 22.5f,
        };
        CrossOmens = overrides.CrossOmens;
    }

    public static TeaP4AlphaRole AlphaRoleOfSlot(int slot) => AlphaSlots[slot];

    public TeaP4AlphaRole AlphaRoleOf(PartyRole seat) => AlphaSlots[AlphaOrder.ToList().IndexOf(seat)];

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

    // Each seat that asked for a role, in seat order, keeps a slot of it it was dealt, or trades with the holder of the
    // first slot of that role no earlier asking seat holds, one whose holder did not ask for that role first; with none
    // left it keeps what it was dealt, which Validate refuses ahead. So no two asking seats share a slot, and rows that
    // ask for every slot are each honoured.
    private static IReadOnlyList<PartyRole> DealAlpha(IReadOnlyList<PartyRole> shuffled, IReadOnlyList<(PartyRole Role, TeaP4AlphaRole Value)> asked)
    {
        var slots = shuffled.ToArray();
        var wants = asked.ToDictionary(choice => choice.Role, choice => choice.Value);
        var claimed = new HashSet<int>();
        foreach (var (seat, role) in asked)
        {
            var mine = Array.IndexOf(slots, seat);
            var open = Enumerable.Range(0, AlphaSlots.Length).Where(i => AlphaSlots[i] == role && !claimed.Contains(i)).ToList();
            if (open.Count == 0) continue;
            var slot = open.Contains(mine) ? mine
                : open.Where(i => !(wants.TryGetValue(slots[i], out var theirs) && theirs == role)).DefaultIfEmpty(open[0]).First();
            (slots[mine], slots[slot]) = (slots[slot], slots[mine]);
            claimed.Add(slot);
        }
        return slots;
    }
}
