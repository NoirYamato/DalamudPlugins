using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

// One run's setup. Each part's rolls are drawn here in the fight's order, each whether or not it is forced, so forcing
// one leaves the others as the seed had them, and from a fork of the run's stream of the part's own, drawn whatever part
// the run starts at: a draw added to the run's stream, or to another part's fork, would shift every later draw of a seed.
public sealed class TeaP3AlexanderPrimeState
{
    private const string TheStasissRolls = "tea-p3-stasis";
    private const string InceptionsRolls = "tea-p3-inception";
    private const string WormholesRolls = "tea-p3-wormhole";

    private static readonly PartyRole[] Supports = [PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly PartyRole[] DamageDealers = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    public TeaP3AlexanderPrimeParts Parts { get; }

    // Headless runs that press the player's own actions themselves, while the debug driver still walks it.
    internal bool PlayerPressesItsOwnActions { get; }

    // The run's Alexander Prime, which the strat reads and puts a later start's state in place through; the scenario sets it.
    internal TeaP3AlexanderPrime? Fight { get; init; }

    // Temporal Stasis's: each seat's future, one of each on a support and one of each on a damage dealer (UNVERIFIED that
    // the fight never deals otherwise, the guides' rule), and the side Brute Justice shows on, Cruise Chaser on the other.
    public IReadOnlyDictionary<PartyRole, TeaP3StasisDebuff> StasisDebuffs { get; }
    public bool BruteJusticeWest { get; }

    // Inception's: the side he stands on, the k-th orb's seat (any four; the other four drop the crystals), Restraining Order
    // on a tank and a damage dealer, Shared Sentence on another damage dealer and Aggravated Assault on the other two, and
    // where he stands for Sacrament, 22.5 degrees plus 45 a spot clockwise from north.
    public bool HeStandsNorthForInception { get; }
    public IReadOnlyList<PartyRole> OrbHolders { get; }
    public IReadOnlyList<PartyRole> CrystalHolders => PerRole.All.Except(OrbHolders).ToList();
    public PartyRole RestrainingOrderTank { get; }
    public PartyRole RestrainingOrderDps { get; }
    public PartyRole SharedSentence { get; }
    public IReadOnlyList<PartyRole> AggravatedAssaults => DamageDealers.Except([RestrainingOrderDps, SharedSentence]).ToList();
    public int SacramentSpot { get; }

    // Wormhole's: Brute Justice's side (north-west, or north-east; Cruise Chaser on the other), the wormholes' pair
    // (false west-north-west and east-south-east, true west-south-west and east-north-east), the Limit Cut numbers (the
    // k-th seat holds number k + 1) and the two damage dealers marked for the Enumerations. Where upstream's Wormhole picks
    // at random as the fight plays, the fight takes the first living seat of an order rolled here: each chakram's aim,
    // Incinerating Heat's target and whom a dead number's hit goes to.
    public bool BruteJusticeNorthWest { get; }
    public bool WormholesMirrored { get; }
    public IReadOnlyList<PartyRole> LimitCutNumbers { get; }
    public IReadOnlyList<PartyRole> Enumerations { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> ChakramAims { get; }
    public IReadOnlyList<PartyRole> IncineratingHeatOrder { get; }
    public IReadOnlyList<PartyRole> DeadNumbersHitsGoTo { get; }

    public int LimitCutNumberOf(PartyRole seat) => LimitCutNumbers.ToList().IndexOf(seat) + 1;

    public TeaP3AlexanderPrimeState(Rng rng, SimParty party, TeaP3AlexanderPrimeStateOverrides overrides)
    {
        Parts = TeaP3AlexanderPrimeParts.From(overrides);
        PlayerPressesItsOwnActions = overrides.PlayerPressesItsOwnActions;

        var stasis = rng.Fork(TheStasissRolls);
        var supports = stasis.Shuffle(Supports);
        var damageDealers = stasis.Shuffle(DamageDealers);
        var bruteJusticeWest = stasis.NextBool();
        var asked = overrides.StasisDebuff.Resolve(party.PlayerRole);
        StasisDebuffs = overrides.StasisDeal ?? Deal(supports, asked.Where(choice => !choice.Role.IsDps()).ToList())
            .Concat(Deal(damageDealers, asked.Where(choice => choice.Role.IsDps()).ToList()))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        BruteJusticeWest = overrides.BruteJusticeOn is { } side ? side == TeaP3RobotSide.West : bruteJusticeWest;

        var inception = rng.Fork(InceptionsRolls);
        var north = inception.NextBool();
        var everyone = inception.Shuffle(PerRole.All);
        var orbOrder = inception.Shuffle(Enumerable.Range(0, TeaP3Constants.P3Rules.Orbs));
        var restrainingOrderOnTheMainTank = inception.NextBool();
        var damageDealerOrder = inception.Shuffle(DamageDealers);
        var sacramentSpot = inception.NextInt(TeaP3Constants.P3Rules.SacramentSpots);
        HeStandsNorthForInception = overrides.AlexanderPrimeForInception is { } inceptionSide ? inceptionSide == TeaP3InceptionSide.North : north;
        OrbHolders = overrides.OrbHoldersPin ?? PickOrbHolders(everyone, orbOrder, overrides.Plasmasphere.Resolve(party.PlayerRole));
        var askedDebuffs = overrides.InceptionDebuff.Resolve(party.PlayerRole);
        RestrainingOrderTank = overrides.RestrainingOrderTankPin ?? askedDebuffs.Where(choice => choice.Role.IsTank()).Select(choice => choice.Value == TeaP3InceptionDebuff.RestrainingOrder
                ? choice.Role
                : choice.Role == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank).Cast<PartyRole?>().FirstOrDefault()
            ?? (restrainingOrderOnTheMainTank ? PartyRole.MainTank : PartyRole.OffTank);
        (RestrainingOrderDps, SharedSentence) = overrides.InceptionDealPin
            ?? PickDamageDealersDebuffs(damageDealerOrder, askedDebuffs.Where(choice => choice.Role.IsDps()).ToList());
        SacramentSpot = overrides.SacramentSpotPin ?? sacramentSpot;

        var wormhole = rng.Fork(WormholesRolls);
        var northWest = wormhole.NextBool();
        var wormholesMirrored = wormhole.NextBool();
        var numbers = wormhole.Shuffle(PerRole.All);
        var enumerationOrder = wormhole.Shuffle(DamageDealers);
        ChakramAims = [wormhole.Shuffle(PerRole.All), wormhole.Shuffle(PerRole.All)];
        IncineratingHeatOrder = wormhole.Shuffle(PerRole.All);
        DeadNumbersHitsGoTo = wormhole.Shuffle(PerRole.All);
        BruteJusticeNorthWest = overrides.BruteJusticeForWormhole is { } wormholeSide ? wormholeSide == TeaP3RobotSide.West : northWest;
        WormholesMirrored = overrides.Wormholes is { } pair ? pair == TeaP3WormholePair.WestSouthWestAndEastNorthEast : wormholesMirrored;
        LimitCutNumbers = overrides.LimitCutNumbersPin ?? Number(numbers, overrides.LimitCutNumber.Resolve(party.PlayerRole));
        Enumerations = overrides.EnumerationsPin ?? PickEnumerations(enumerationOrder, overrides.Enumeration.Resolve(party.PlayerRole));
    }

    // Each seat that asked for a number trades with whoever the roll gave it, unless an earlier asking seat took it, when it
    // keeps its roll, which Validate refuses ahead.
    private static List<PartyRole> Number(IReadOnlyList<PartyRole> shuffled, IReadOnlyList<(PartyRole Role, int Value)> asked)
    {
        var numbers = shuffled.ToList();
        var taken = new bool[numbers.Count];
        foreach (var (seat, wanted) in asked)
        {
            if (wanted < 1 || wanted > numbers.Count || taken[wanted - 1]) continue;
            var mine = numbers.IndexOf(seat);
            (numbers[mine], numbers[wanted - 1]) = (numbers[wanted - 1], numbers[mine]);
            taken[wanted - 1] = true;
        }
        return numbers;
    }

    // The damage dealers asking first, those refusing last, the roll's order between.
    private static List<PartyRole> PickEnumerations(IReadOnlyList<PartyRole> order, IReadOnlyList<(PartyRole Role, bool Value)> asked)
    {
        var yes = asked.Where(choice => choice.Value && choice.Role.IsDps()).Select(choice => choice.Role).Take(2).ToList();
        var no = asked.Where(choice => !choice.Value).Select(choice => choice.Role).ToHashSet();
        return yes.Concat(order.Except(yes).OrderBy(no.Contains)).Take(2).ToList();
    }

    // Any four, those asking first and those refusing last, each then on its orb by the roll.
    private static List<PartyRole> PickOrbHolders(IReadOnlyList<PartyRole> everyone, IReadOnlyList<int> orbOrder,
        IReadOnlyList<(PartyRole Role, bool Value)> asked)
    {
        var yes = asked.Where(choice => choice.Value).Select(choice => choice.Role).Take(TeaP3Constants.P3Rules.Orbs).ToList();
        var no = asked.Where(choice => !choice.Value).Select(choice => choice.Role).ToHashSet();
        var four = yes.Concat(everyone.Except(yes).OrderBy(no.Contains)).Take(TeaP3Constants.P3Rules.Orbs).ToList();
        return orbOrder.Select(orb => four[orb]).ToList();
    }

    // In the roll's order of the four, each seat that asked for one of the two taking it; an Aggravated Assault asked
    // for keeps its seat off both.
    private static (PartyRole RestrainingOrder, PartyRole SharedSentence) PickDamageDealersDebuffs(IReadOnlyList<PartyRole> order,
        IReadOnlyList<(PartyRole Role, TeaP3InceptionDebuff Value)> asked)
    {
        PartyRole? Asked(TeaP3InceptionDebuff debuff) => asked.Where(choice => choice.Value == debuff).Select(choice => (PartyRole?)choice.Role).FirstOrDefault();
        var assaulted = asked.Where(choice => choice.Value == TeaP3InceptionDebuff.AggravatedAssault).Select(choice => choice.Role).ToHashSet();
        var restraining = Asked(TeaP3InceptionDebuff.RestrainingOrder);
        var shared = Asked(TeaP3InceptionDebuff.SharedSentence);
        restraining ??= order.Where(seat => seat != shared).OrderBy(assaulted.Contains).First();
        shared ??= order.Where(seat => seat != restraining).OrderBy(assaulted.Contains).First();
        return (restraining.Value, shared.Value);
    }

    public PartyRole SeatWith(TeaP3StasisDebuff debuff, bool damageDealer)
        => StasisDebuffs.First(pair => pair.Value == debuff && pair.Key.IsDps() == damageDealer).Key;

    // One group's four seats, the i-th dealt the i-th future. Each seat that asked for a future, in seat order, trades with
    // whoever holds it, unless an earlier asking seat took it, when it keeps what it was dealt, which Validate refuses ahead.
    private static IEnumerable<KeyValuePair<PartyRole, TeaP3StasisDebuff>> Deal(IReadOnlyList<PartyRole> shuffled,
        IReadOnlyList<(PartyRole Role, TeaP3StasisDebuff Value)> asked)
    {
        var slots = shuffled.ToArray();
        var claimed = new HashSet<int>();
        foreach (var (seat, debuff) in asked)
        {
            var mine = Array.IndexOf(slots, seat);
            var wanted = (int)debuff;
            if (mine < 0 || claimed.Contains(wanted)) continue;
            (slots[mine], slots[wanted]) = (slots[wanted], slots[mine]);
            claimed.Add(wanted);
        }
        return slots.Select((seat, slot) => KeyValuePair.Create(seat, (TeaP3StasisDebuff)slot));
    }
}
