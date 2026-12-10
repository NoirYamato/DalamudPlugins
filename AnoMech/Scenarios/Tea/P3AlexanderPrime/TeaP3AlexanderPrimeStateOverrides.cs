using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

public enum TeaP3RobotSide { West, East }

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
