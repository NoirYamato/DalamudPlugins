using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

// Which group the first Nisi land on, forced.
public enum TeaP2NisiStartsOn { Supports, DamageDealers }

// Which tank the ice marker goes on, forced.
public enum TeaP2BjccIceOn { MainTank, OffTank }

// One run's setup. Each part's rolls are drawn here in the fight's order, each whether or not it is forced, so forcing
// one leaves the others as the seed had them, and from a fork of the run's stream of the part's own: a draw added to the
// run's stream, or to another part's fork, would shift every later draw of a seed. The Super Jump part rolls nothing:
// Photon goes to the tank seats, the punch to Brute Justice's target, Super Jump to the farthest player and the ray at
// his target, all read as the fight plays (UNVERIFIED: Photon's two tanks as seats, the ray's aim). UNVERIFIED: that the
// game draws each roll evenly.
public sealed class TeaP2BjccState
{
    private const string TheChakramsRolls = "tea-p2-chakrams";
    private const string TheMissileCommandRolls = "tea-p2-missile-command";
    private const string TheVerdictsRolls = "tea-p2-verdict";

    internal static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];
    internal static readonly PartyRole[] DamageDealers = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    private static readonly PartyRole[] Healers = [RegenHealer, ShieldHealer];

    public TeaP2BjccParts Parts { get; }

    // The group the first Nisi land on, and each of its seats with its colour, in seat order.
    public TeaP2NisiStartsOn NisiStartOn { get; }
    public IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> FirstNisi { get; }

    // Who takes the first Compressed Water and Lightning: the first seat of each that lives as they land. The
    // lightning's ends with the main tank, then the off tank, which take it only with no damage dealer alive
    // (UNVERIFIED as a rule: the main tank was seen to take it once so, the off tank never). The water's holds the two
    // healers alone: with neither alive it is not played, no stack and no tornado (UNVERIFIED).
    public IReadOnlyList<PartyRole> FirstWater { get; }
    public IReadOnlyList<PartyRole> FirstLightning { get; }

    // The axis the two chakrams stand on, and each one's order: it is aimed at the first living seat of it as it spawns.
    public TeaP2ChakramAxis Chakrams { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> ChakramAims { get; }

    // The first water moves to the first seat of this it hit, other than its carrier.
    public IReadOnlyList<PartyRole> FirstWaterMovesTo { get; }

    // Missile Command's: the tank seat the ice marker goes on, and the two damage dealers the Enumeration markers go on, in
    // seat order.
    public PartyRole IceOn { get; }
    public IReadOnlyList<PartyRole> EnumerationOn { get; }

    // The Verdict part's rolls, from a fork of their own, as the Chakrams part's are: whom the second water moves to and
    // whom the third does, as the first's; each seat's Final Judgment, in seat order, each colour on one support and one
    // damage dealer.
    public IReadOnlyList<PartyRole> SecondWaterMovesTo { get; }
    public IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> Verdict { get; }
    public IReadOnlyList<PartyRole> ThirdWaterMovesTo { get; }

    // What the strat asks of the human's seat, from the seats' jobs.
    public TeaP2BjccPlan Plan { get; }

    // The run's bosses, which the strat reads and puts a later start's state in place through; the scenario sets them.
    internal TeaP2BruteJusticeAndCruiseChaser? Fight { get; init; }

    public TeaP2BjccState(Rng rng, SimParty party, TeaP2BjccStateOverrides overrides)
    {
        Parts = TeaP2BjccParts.From(overrides);
        Plan = TeaP2BjccPlan.For(party);

        var rolls = rng.Fork(TheChakramsRolls);
        var onTheSupports = rolls.NextBool();
        var colours = rolls.Shuffle(Enum.GetValues<TeaP2NisiColour>());
        IReadOnlyList<PartyRole> water = rolls.NextBool() ? [RegenHealer, ShieldHealer] : [ShieldHealer, RegenHealer];
        var lightning = rolls.Shuffle(DamageDealers);
        var axis = (TeaP2ChakramAxis)rolls.NextInt(4);
        var firstAim = rolls.Shuffle(PerRole.All);
        var secondAim = rolls.Shuffle(PerRole.All);
        var waterMovesTo = rolls.Shuffle(PerRole.All);

        var asked = overrides.Nisi.Resolve(party.PlayerRole);
        NisiStartOn = overrides.FirstNisi is { Count: > 0 } pinnedNisi ? GroupOf(pinnedNisi[0].Seat)
            : asked.Count > 0 ? GroupOf(asked[0].Role)
            : overrides.NisiStartOn ?? (onTheSupports ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers);
        FirstNisi = overrides.FirstNisi ?? Deal(NisiStartOn, colours, asked);

        var debuffs = overrides.CompressedDebuff.Resolve(party.PlayerRole).ToDictionary(choice => choice.Role, choice => choice.Value);
        FirstWater = overrides.FirstWater is { } pinnedWater ? Healers.OrderBy(seat => seat != pinnedWater).ToList() : Asked(water, debuffs);
        var damageDealers = Asked(lightning, debuffs);
        var lightningFirst = overrides.FirstLightning is { } pinnedLightning ? damageDealers.OrderBy(seat => seat != pinnedLightning).ToList() : damageDealers;
        FirstLightning = lightningFirst.Concat([MainTank, OffTank]).ToList();

        Chakrams = overrides.Chakrams ?? axis;
        ChakramAims = overrides.ChakramAims ?? [firstAim, secondAim];
        FirstWaterMovesTo = overrides.FirstWaterMovesTo ?? waterMovesTo;

        var missileCommand = rng.Fork(TheMissileCommandRolls);
        var iceOnTheMainTank = missileCommand.NextBool();
        var enumeration = missileCommand.Shuffle(DamageDealers);

        IceOn = overrides.IceTank ?? overrides.IceOn switch
        {
            TeaP2BjccIceOn.MainTank => MainTank,
            TeaP2BjccIceOn.OffTank => OffTank,
            _ => iceOnTheMainTank ? MainTank : OffTank,
        };
        var marks = overrides.Enumeration.Resolve(party.PlayerRole).ToDictionary(choice => choice.Role, choice => choice.Value);
        IReadOnlyList<PartyRole> marked = overrides.EnumerationPair is { } pinnedPair
            ? [pinnedPair.First, pinnedPair.Second]
            : Asked(enumeration, marks).Take(TeaP2Constants.P2Rules.EnumerationMarkers).ToList();
        EnumerationOn = marked.OrderBy(seat => Array.IndexOf(PerRole.All, seat)).ToList();

        var verdict = rng.Fork(TheVerdictsRolls);
        var secondWaterMovesTo = verdict.Shuffle(PerRole.All);
        var supportsJudged = verdict.Shuffle(Enum.GetValues<TeaP2NisiColour>());
        var damageDealersJudged = verdict.Shuffle(Enum.GetValues<TeaP2NisiColour>());
        var thirdWaterMovesTo = verdict.Shuffle(PerRole.All);
        var judgmentsAsked = overrides.Verdict.Resolve(party.PlayerRole);
        SecondWaterMovesTo = overrides.SecondWaterMovesTo ?? secondWaterMovesTo;
        Verdict = overrides.VerdictColours ?? [.. Judge(Supports, supportsJudged, judgmentsAsked), .. Judge(DamageDealers, damageDealersJudged, judgmentsAsked)];
        ThirdWaterMovesTo = overrides.ThirdWaterMovesTo ?? thirdWaterMovesTo;
    }

    // The shuffled colours to `seats` in seat order, then each of them that asked for a colour takes it, trading with
    // whoever of them had it; one asking for a colour an earlier seat of the group asked for is left out.
    private static IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> Judge(IReadOnlyList<PartyRole> seats, IReadOnlyList<TeaP2NisiColour> colours,
        IReadOnlyList<(PartyRole Role, TeaP2NisiColour Value)> asked)
    {
        var judged = seats.Zip(colours).ToDictionary(pair => pair.First, pair => pair.Second);
        var taken = new List<TeaP2NisiColour>();
        foreach (var (seat, colour) in asked)
        {
            if (!judged.ContainsKey(seat) || taken.Contains(colour)) continue;
            var holder = judged.First(pair => pair.Value == colour).Key;
            (judged[holder], judged[seat]) = (judged[seat], colour);
            taken.Add(colour);
        }
        return seats.Select(seat => (seat, judged[seat])).ToList();
    }

    private static TeaP2NisiStartsOn GroupOf(PartyRole seat)
        => Supports.Contains(seat) ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers;

    // The shuffled colours to the group's seats in seat order, then each seat that asked for a colour takes it, trading
    // with whoever had it; a seat of the other group, or one asking for a colour an earlier seat asked for, is left out.
    private static IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> Deal(TeaP2NisiStartsOn group, IReadOnlyList<TeaP2NisiColour> colours,
        IReadOnlyList<(PartyRole Role, TeaP2NisiColour Value)> asked)
    {
        var seats = group == TeaP2NisiStartsOn.Supports ? Supports : DamageDealers;
        var dealt = seats.Zip(colours).ToDictionary(pair => pair.First, pair => pair.Second);
        var taken = new List<TeaP2NisiColour>();
        foreach (var (seat, colour) in asked)
        {
            if (!dealt.ContainsKey(seat) || taken.Contains(colour)) continue;
            var holder = dealt.First(pair => pair.Value == colour).Key;
            (dealt[holder], dealt[seat]) = (dealt[seat], colour);
            taken.Add(colour);
        }
        return seats.Select(seat => (seat, dealt[seat])).ToList();
    }

    // The rolled order with a seat that asked for it first and one that refused it last.
    private static IReadOnlyList<PartyRole> Asked(IReadOnlyList<PartyRole> rolled, IReadOnlyDictionary<PartyRole, bool> debuffs)
        => rolled.OrderBy(seat => debuffs.TryGetValue(seat, out var asks) ? asks ? 0 : 2 : 1).ToList();
}
