using System;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Gorai;

// What the Brazen Ballad does to the rocks and the flames: red grows them, blue splits them.
public enum AmrBallad { Red, Blue }

public enum AmrSpark { Stack, None }

public enum AmrCorner { NorthWest, NorthEast, SouthWest, SouthEast }

// Four numbered hands in all, two for each player: the first Reincarnation always deals these.
public enum AmrFirstHand { OrangeOneBlueThree, BlueOneOrangeThree, OrangeTwoBlueFour, BlueTwoOrangeFour }

// Which walls the long lanes of Cloud to Ground come from.
public enum AmrLanes { WestAndEast, NorthAndSouth }

public enum AmrFirstSparks { Spreads, Stacks }

public enum AmrNumber { First, Second, Third, Fourth }

public enum AmrSide { North, East, South, West }

// The last hands' first two are always of one colour. Full: everyone's third is of the other. Half: one of each.
public enum AmrHandsMix { Full, Half }

public enum AmrLastHand { OrangeOrangeBlue, OrangeOrangeOrange, BlueBlueBlue, BlueBlueOrange }

public sealed class AmrGoraiStateOverrides
{
    public AmrGoraiPart? StartFrom { get; set; }

    public AmrBallad? FirstBallad { get; set; }
    public PerRoleSetting<AmrSpark> FirstSparks { get; set; } = new();

    public AmrCorner? LoneBall { get; set; }

    public PerRoleSetting<AmrFirstHand> FirstHands { get; set; } = new();

    public AmrLanes? Lanes { get; set; }
    public AmrFirstSparks? FirstToGoOff { get; set; }
    public PerRoleSetting<AmrSpark> LaterSparks { get; set; } = new();

    public PerRoleSetting<AmrNumber> Numbers { get; set; } = new();

    public AmrSide? OrangeHalf { get; set; }
    public AmrHandsMix? LastHandsMix { get; set; }
    public PerRoleSetting<AmrLastHand> LastHands { get; set; } = new();

    public AmrBallad? LastBallad { get; set; }
    public PerRoleSetting<AmrSpark> LastSparks { get; set; } = new();

    // Headless runs pin these here. Internal, so settings sync, the summary and a kept setup skip them.
    internal AmrGoraiPart? Parts { get; set; }
    internal AmrRocks? FirstRocks { get; set; }
    internal AmrRocks? LastRocks { get; set; }
    internal bool? LanesMirrored { get; set; }

    internal AmrGoraiPart Part => Parts ?? StartFromSetting.Of(StartFrom, AmrGoraiParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (FirstBallad is { } ballad && LastBallad == ballad) conflicts.Add("The two ballads are never of one colour: pick one of them, and the other follows.");
        var lastHands = PerRole.SeatsActive ? PartySeats.Light.Roles.Select(role => LastHands[role]) : [LastHands.Mine];
        if (!AmrGoraiState.Deals(LastHandsMix, lastHands.OfType<AmrLastHand>().ToList()))
            conflicts.Add("No roll deals those last hands: full mixed has two players on each of its two, half mixed one player on each of all four.");
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var (sparks, what) in new[] { (FirstSparks, "the first seal"), (LaterSparks, "Cloud to Ground"), (LastSparks, "the last seal") })
        {
            conflicts.AtMost(2, sparks.Held(PartySeats.Light, AmrSpark.Stack), $"a stack at {what}");
            conflicts.AtMost(2, sparks.Held(PartySeats.Light, AmrSpark.None), $"no stack at {what}");
        }
        foreach (var hand in Enum.GetValues<AmrFirstHand>())
            conflicts.AtMost(1, FirstHands.Held(PartySeats.Light, hand), "the same hands at the first Reincarnation");
        foreach (var number in Enum.GetValues<AmrNumber>())
            conflicts.AtMost(1, Numbers.Held(PartySeats.Light, number), $"number {(int)number + 1}");
        return conflicts;
    }
}
