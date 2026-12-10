using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

public enum TeaP3RobotSide { West, East }

public enum TeaP3InceptionSide { North, South }

public enum TeaP3InceptionDebuff { RestrainingOrder, SharedSentence, AggravatedAssault, Nothing }

public enum TeaP3WormholePair { WestNorthWestAndEastSouthEast, WestSouthWestAndEastNorthEast }

// User-forced rolls and setup for TeaP3AlexanderPrimeState; null leaves a roll random. No settings window draws them yet,
// so only a kept setup and tests set them.
public sealed class TeaP3AlexanderPrimeStateOverrides
{
    // Headless runs pin these, a later start or an earlier end among them, which no setting offers: a player's run plays
    // every built part (TeaP3AlexanderPrimeParts.Whole). Internal, so settings sync, the summary and a kept setup skip them.
    internal (TeaP3AlexanderPrimePart First, TeaP3AlexanderPrimePart Last)? Parts { get; set; }
    internal bool PlayerPressesItsOwnActions { get; set; }

    // Temporal Stasis's: each seat's future, and the side Brute Justice shows on.
    public PerRoleSetting<TeaP3StasisDebuff> StasisDebuff { get; set; } = new();
    public TeaP3RobotSide? BruteJusticeOn { get; set; }

    // Tests pin the whole dealing.
    internal IReadOnlyDictionary<PartyRole, TeaP3StasisDebuff>? StasisDeal { get; set; }

    // Inception's: the side he stands on, whether a seat takes a Plasmasphere (or else drops a crystal), and each seat's
    // future: Restraining Order on a tank and a damage dealer, Shared Sentence and Aggravated Assault on damage dealers.
    public TeaP3InceptionSide? AlexanderPrimeForInception { get; set; }
    public PerRoleSetting<bool> Plasmasphere { get; set; } = new();
    public PerRoleSetting<TeaP3InceptionDebuff> InceptionDebuff { get; set; } = new();

    // Tests pin these: the k-th orb's seat, the tank's Restraining Order, the damage dealers' Restraining Order and Shared
    // Sentence, and his Sacrament spot.
    internal IReadOnlyList<PartyRole>? OrbHoldersPin { get; set; }
    internal PartyRole? RestrainingOrderTankPin { get; set; }
    internal (PartyRole RestrainingOrder, PartyRole SharedSentence)? InceptionDealPin { get; set; }
    internal int? SacramentSpotPin { get; set; }

    // Wormhole's: the side Brute Justice shows on (north-west or north-east), the wormholes' pair, each seat's Limit Cut
    // number (1 to 8) and whether a damage dealer takes an Enumeration.
    public TeaP3RobotSide? BruteJusticeForWormhole { get; set; }
    public TeaP3WormholePair? Wormholes { get; set; }
    public PerRoleSetting<int> LimitCutNumber { get; set; } = new();
    public PerRoleSetting<bool> Enumeration { get; set; } = new();

    // Tests pin these: the numbers (the k-th seat holds number k + 1) and the two marked for the Enumerations.
    internal IReadOnlyList<PartyRole>? LimitCutNumbersPin { get; set; }
    internal IReadOnlyList<PartyRole>? EnumerationsPin { get; set; }

    // A local run knows no seat but the player's, whose own row can't conflict. Each future goes on one support and one
    // damage dealer.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var debuff in Enum.GetValues<TeaP3StasisDebuff>())
        {
            conflicts.AtMost(1, PerRole.All.Where(seat => !seat.IsDps() && StasisDebuff[seat] == debuff).ToList(), $"{StasisDebuffName(debuff)} on a support");
            conflicts.AtMost(1, PerRole.All.Where(seat => seat.IsDps() && StasisDebuff[seat] == debuff).ToList(),
                $"{StasisDebuffName(debuff)} on a damage dealer");
        }
        var orbs = TeaP3Constants.P3Rules.Orbs;
        conflicts.AtMost(orbs, PerRole.All.Where(seat => Plasmasphere[seat] == true).ToList(), "a Plasmasphere");
        conflicts.AtLeast(orbs, PerRole.All.Where(seat => Plasmasphere[seat] == false).ToList(), PerRole.All.Length, "a Plasmasphere");
        var tanks = PerRole.All.Where(seat => seat.IsTank()).ToList();
        var damageDealers = PerRole.All.Where(seat => seat.IsDps()).ToList();
        conflicts.AtMost(1, tanks.Where(seat => InceptionDebuff[seat] == TeaP3InceptionDebuff.RestrainingOrder).ToList(), "Restraining Order on a tank");
        conflicts.AtLeast(1, tanks.Where(seat => InceptionDebuff[seat] == TeaP3InceptionDebuff.Nothing).ToList(), tanks.Count, "Restraining Order on a tank");
        conflicts.AtMost(1, damageDealers.Where(seat => InceptionDebuff[seat] == TeaP3InceptionDebuff.RestrainingOrder).ToList(),
            "Restraining Order on a damage dealer");
        conflicts.AtMost(1, damageDealers.Where(seat => InceptionDebuff[seat] == TeaP3InceptionDebuff.SharedSentence).ToList(), "Shared Sentence");
        conflicts.AtMost(2, damageDealers.Where(seat => InceptionDebuff[seat] == TeaP3InceptionDebuff.AggravatedAssault).ToList(), "an Aggravated Assault");
        conflicts.Forbidden(damageDealers.Where(seat => InceptionDebuff[seat] == TeaP3InceptionDebuff.Nothing).ToList(), "go without a future in Inception");
        conflicts.Forbidden(tanks.Where(seat => InceptionDebuff[seat] is TeaP3InceptionDebuff.SharedSentence or TeaP3InceptionDebuff.AggravatedAssault).ToList(),
            "take Shared Sentence or Aggravated Assault in Inception");
        conflicts.Forbidden(PerRole.All.Where(seat => !seat.IsTank() && !seat.IsDps() && InceptionDebuff[seat] is { } asked && asked != TeaP3InceptionDebuff.Nothing).ToList(),
            "take a future in Inception");
        foreach (var number in Enumerable.Range(1, PerRole.All.Length))
            conflicts.AtMost(1, PerRole.All.Where(seat => LimitCutNumber[seat] == number).ToList(), $"Limit Cut number {number}");
        conflicts.AtMost(2, damageDealers.Where(seat => Enumeration[seat] == true).ToList(), "an Enumeration");
        conflicts.AtLeast(2, damageDealers.Where(seat => Enumeration[seat] == false).ToList(), damageDealers.Count, "an Enumeration");
        conflicts.Forbidden(PerRole.All.Where(seat => !seat.IsDps() && Enumeration[seat] == true).ToList(), "take an Enumeration");
        return conflicts;
    }

    private static string StasisDebuffName(TeaP3StasisDebuff debuff) => debuff switch
    {
        TeaP3StasisDebuff.HouseArrest => "House Arrest",
        TeaP3StasisDebuff.RestrainingOrder => "Restraining Order",
        TeaP3StasisDebuff.AggravatedAssault => "Aggravated Assault",
        _ => "no debuff in Temporal Stasis",
    };
}
