using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Aai.Statice;

public enum AaiPop { West, East }

public enum AaiMarch { Forward, Back, Left, Right }

// How the two bombs of the ring that go off at the first Present Box stand.
public enum AaiPattern { Neighbours, Apart }

public enum AaiChaser { Missile, Claw }

public enum AaiFirework { Chain, Pair }

public enum AaiDart { Yes, No }

// Which of the last two marches comes for a player.
public enum AaiTimer { Short, Long }

public sealed class AaiStaticeStateOverrides
{
    public AaiStaticePart? StartFrom { get; set; }

    public AaiTrap? FirstGunFirst { get; set; }
    public AaiSlice? FirstGunBlank { get; set; }

    public AaiTrap? SecondGunFirst { get; set; }
    public AaiSlice? SecondGunBlank { get; set; }
    public PerRoleSetting<AaiDart> FirstDarts { get; set; } = new();

    public AaiPop? FirstPop { get; set; }
    public PerRoleSetting<AaiMarch> FirstMarch { get; set; } = new();

    public AaiPattern? Presents { get; set; }
    public PerRoleSetting<AaiChaser> Chasers { get; set; } = new();

    public AaiColour? Forbidden { get; set; }
    public AaiTurn? ArmsTurn { get; set; }
    public PerRoleSetting<AaiDart> LastDarts { get; set; } = new();
    public PerRoleSetting<AaiFirework> LastFireworks { get; set; } = new();

    public AaiTrap? LastGunFirst { get; set; }
    public AaiSlice? LastGunBlank { get; set; }
    public AaiMarch? ShortMarch { get; set; }
    public AaiMarch? LongMarch { get; set; }
    public PerRoleSetting<AaiTimer> LastTimers { get; set; } = new();

    // Headless runs pin these here. Internal, so settings sync, the summary and a kept setup skip them.
    internal AaiStaticePart? Parts { get; set; }
    internal IReadOnlyList<int>? FirstLit { get; set; }
    internal IReadOnlyList<int>? TurningLit { get; set; }
    internal IReadOnlyList<int>? PresentsLit { get; set; }
    internal IReadOnlyList<int>? LastLit { get; set; }
    internal int? RingSteps { get; set; }
    internal int? ArmsStartOn { get; set; }

    internal AaiStaticePart Part => Parts ?? StartFromSetting.Of(StartFrom, AaiStaticeParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        conflicts.AtMost(3, FirstDarts.Held(PartySeats.Light, AaiDart.Yes), "a dart at the first dartboard");
        conflicts.AtMost(1, FirstDarts.Held(PartySeats.Light, AaiDart.No), "no dart at the first dartboard");
        conflicts.AtMost(2, LastDarts.Held(PartySeats.Light, AaiDart.Yes), "a dart at the second dartboard");
        conflicts.AtMost(2, LastDarts.Held(PartySeats.Light, AaiDart.No), "no dart at the second dartboard");
        conflicts.AtMost(2, LastTimers.Held(PartySeats.Light, AaiTimer.Short), "the 40s march");
        conflicts.AtMost(2, LastTimers.Held(PartySeats.Light, AaiTimer.Long), "the 51s march");
        foreach (var pair in new[] { AaiStaticeState.Supports, AaiStaticeState.Dps })
        {
            conflicts.AtMost(1, Among(pair, Chasers.Held(PartySeats.Light, AaiChaser.Missile)), "a missile, which goes to one support and one DPS");
            conflicts.AtMost(1, Among(pair, Chasers.Held(PartySeats.Light, AaiChaser.Claw)), "a claw, which goes to one support and one DPS");
            conflicts.AtMost(1, Among(pair, LastFireworks.Held(PartySeats.Light, AaiFirework.Chain)), "the second chain, which binds one support and one DPS");
            conflicts.AtMost(1, Among(pair, LastFireworks.Held(PartySeats.Light, AaiFirework.Pair)), "the second stack, which takes one support and one DPS");
        }
        return conflicts;
    }

    private static List<PartyRole> Among(IReadOnlyList<PartyRole> pair, List<PartyRole> held) => held.Where(pair.Contains).ToList();
}
