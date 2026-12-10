using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

public enum TeaP4FinalWordKind { LightBeacon, Light, DarkBeacon, Dark }

public enum TeaP4AlphaRole { Defamation, SharedSentence, AggravatedAssault, Nothing }

public enum TeaP4SafeClone { NorthNorthWest, NorthNorthEast }

// The side of the arena beta's Radiant Sacrament goes off on, which names the clone that casts it: the north-east clone
// lands in the west, the north-west one in the east and the middle jumper in the south.
public enum TeaP4RadiantSide { West, South, East }

// One run's setup. Each part's rolls are drawn here in the fight's order, each whether or not it is forced, so forcing
// one leaves the others as the seed had them, and from a fork of the run's stream of the part's own, drawn whatever part
// the run starts at: a draw added to the run's stream, or to another part's fork, would shift every later draw of a
// seed.
public sealed class TeaP4PerfectAlexanderState
{
    private const string TheFinalWordsRolls = "tea-p4-final-word";
    private const string AlphasRolls = "tea-p4-alpha";
    private const string BetasRolls = "tea-p4-beta";
    private const string JudgmentsRolls = "tea-p4-judgment";
    private const string PrisonsRolls = "tea-p4-prison";

    // Alpha's dealing, slot by slot: three with nothing, three Aggravated Assaults, the defamation, the Shared Sentence.
    private static readonly TeaP4AlphaRole[] AlphaSlots =
    [
        TeaP4AlphaRole.Nothing, TeaP4AlphaRole.Nothing, TeaP4AlphaRole.Nothing,
        TeaP4AlphaRole.AggravatedAssault, TeaP4AlphaRole.AggravatedAssault, TeaP4AlphaRole.AggravatedAssault,
        TeaP4AlphaRole.Defamation, TeaP4AlphaRole.SharedSentence,
    ];

    // Beta's dealing, slot by slot, one role each.
    private static readonly TeaP4BetaRole[] BetaSlots =
    [
        TeaP4BetaRole.LightLong, TeaP4BetaRole.DarkLong, TeaP4BetaRole.LightShort, TeaP4BetaRole.DarkShort,
        TeaP4BetaRole.LightSharedSentence, TeaP4BetaRole.DarkNothing, TeaP4BetaRole.LightBeacon, TeaP4BetaRole.DarkBeacon,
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
    // Where alpha's projections walk, by dealt slot (TeaP4Projections.Walk): to the huddles, out to the ring as the time
    // rolled here comes (the fight's set off 15.24 and 17.0 s into the part), and back to the huddles.
    public IReadOnlyList<int> AlphaHuddleDeal { get; }
    public IReadOnlyList<int> AlphaRingDeal { get; }
    public IReadOnlyList<int> AlphaRehuddleDeal { get; }
    public float AlphaToTheRingAt { get; }

    // Beta's: the seats in its dealing's slot order (BetaRoleOfSlot) and each seat's role, spread or stack, and the
    // bearings of the clone that stays north and of the one that casts Radiant Sacrament.
    public IReadOnlyList<PartyRole> BetaOrder { get; }
    public IReadOnlyDictionary<PartyRole, TeaP4BetaRole> BetaRoles { get; }
    public TeaP4OpticalSightKind BetaOpticalSight { get; }
    public float NorthClone { get; }
    public float RadiantJumper { get; }
    // Where beta's projections first walk, by dealt slot: to the huddle in the south.
    public IReadOnlyList<int> BetaHuddleDeal { get; }

    // The Judgment part's: which of Almighty Judgment's three waves (P4Geometry.AlmightyJudgmentWaves) goes first in each of
    // the two Judgments, and the order Irresistible Grace picks its targets from, the first living non-tank of it.
    // UNVERIFIED that Grace never takes a tank: it took two non-tanks in the one clear.
    public IReadOnlyList<int> FirstWaves { get; }
    public IReadOnlyList<PartyRole> GraceOrder { get; }

    // The Prison part's: the order Temporal Prison jails the party, healers first, each pair in a rolled order, then the
    // rest rolled. UNVERIFIED past the two seen, the shield healer then the regen healer: the order may be the enmity
    // list's, which is not played.
    public IReadOnlyList<PartyRole> JailOrder { get; }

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
        AlphaOrder = overrides.AlphaOrderPin ?? Deal(alphaDealt, overrides.AlphaRole.Resolve(party.PlayerRole), AlphaSlots);
        AlphaFirst = overrides.AlphaFirst ?? (alphaMotionFirst ? TeaP4Order.Motion : TeaP4Order.Stillness);
        AlphaSecond = overrides.AlphaSecond ?? (alphaMotionSecond ? TeaP4Order.Motion : TeaP4Order.Stillness);
        SafeClone = (overrides.AlphaSafeClone ?? (safeNorthNorthWest ? TeaP4SafeClone.NorthNorthWest : TeaP4SafeClone.NorthNorthEast)) switch
        {
            TeaP4SafeClone.NorthNorthWest => 337.5f,
            _ => 22.5f,
        };
        CrossOmens = overrides.CrossOmens;
        AlphaHuddleDeal = alpha.Shuffle(Enumerable.Range(0, 8));
        AlphaRingDeal = alpha.Shuffle(Enumerable.Range(0, 8));
        AlphaRehuddleDeal = alpha.Shuffle(Enumerable.Range(0, 8));
        AlphaToTheRingAt = AlphaToTheRingFrom + alpha.NextSingle() * (AlphaToTheRingUntil - AlphaToTheRingFrom);

        var beta = rng.Fork(BetasRolls);
        var betaDealt = beta.Shuffle(PerRole.All);
        var betaSpread = beta.NextBool();
        var northNorthWest = beta.NextBool();
        var jumper = beta.Next(3);
        BetaOrder = overrides.BetaOrderPin ?? Deal(betaDealt, overrides.BetaRole.Resolve(party.PlayerRole), BetaSlots);
        BetaRoles = BetaOrder.Select((seat, slot) => (seat, slot)).ToDictionary(pair => pair.seat, pair => BetaSlots[pair.slot]);
        BetaOpticalSight = overrides.BetaOpticalSight ?? (betaSpread ? TeaP4OpticalSightKind.Spread : TeaP4OpticalSightKind.Stack);
        NorthClone = overrides.BetaNorthClone ?? (northNorthWest ? 337.5f : 22.5f);
        var jumpers = TeaP4Clones.Jumpers(NorthClone);
        RadiantJumper = overrides.BetaRadiantJumper
            ?? (overrides.BetaRadiantSacrament is { } side ? RadiantJumperOn(side, NorthClone) : jumpers[jumper]);
        BetaHuddleDeal = beta.Shuffle(Enumerable.Range(0, 8));

        var judgment = rng.Fork(JudgmentsRolls);
        var firstWaves = new[] { judgment.Next(3), judgment.Next(3) };
        var graceOrder = judgment.Shuffle(PerRole.All.Where(seat => !seat.IsTank()));
        FirstWaves = overrides.FirstWaves ?? firstWaves;
        GraceOrder = overrides.GraceTargets ?? graceOrder;

        var prison = rng.Fork(PrisonsRolls);
        var healers = prison.Shuffle(new[] { PartyRole.ShieldHealer, PartyRole.RegenHealer });
        var others = prison.Shuffle(PerRole.All.Where(seat => seat is not (PartyRole.ShieldHealer or PartyRole.RegenHealer)));
        JailOrder = [.. healers, .. others];
    }

    private const float AlphaToTheRingFrom = 15.24f, AlphaToTheRingUntil = 17.0f;

    // Whoever stands farthest from a north-east clone is in the west, from a north-west one in the east, and from the
    // middle jumper in the south.
    public static float RadiantJumperOn(TeaP4RadiantSide side, float northClone) => side switch
    {
        TeaP4RadiantSide.West => 67.5f,
        TeaP4RadiantSide.East => 292.5f,
        _ => TeaP4Clones.Jumpers(northClone)[1],
    };

    public static TeaP4BetaRole BetaRoleOfSlot(int slot) => BetaSlots[slot];

    public PartyRole BetaSeatOf(TeaP4BetaRole role) => BetaRoles.Single(pair => pair.Value == role).Key;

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
    private static IReadOnlyList<PartyRole> Deal<TRole>(IReadOnlyList<PartyRole> shuffled, IReadOnlyList<(PartyRole Role, TRole Value)> asked,
        TRole[] slotRoles) where TRole : struct, Enum
    {
        var slots = shuffled.ToArray();
        var wants = asked.ToDictionary(choice => choice.Role, choice => choice.Value);
        var claimed = new HashSet<int>();
        foreach (var (seat, role) in asked)
        {
            var mine = Array.IndexOf(slots, seat);
            var open = Enumerable.Range(0, slotRoles.Length).Where(i => slotRoles[i].Equals(role) && !claimed.Contains(i)).ToList();
            if (open.Count == 0) continue;
            var slot = open.Contains(mine) ? mine
                : open.Where(i => !(wants.TryGetValue(slots[i], out var theirs) && theirs.Equals(role))).DefaultIfEmpty(open[0]).First();
            (slots[mine], slots[slot]) = (slots[slot], slots[mine]);
            claimed.Add(slot);
        }
        return slots;
    }
}
