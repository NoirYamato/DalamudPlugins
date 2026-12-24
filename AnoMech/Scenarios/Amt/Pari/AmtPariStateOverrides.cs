using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amt.Pari;

public sealed class AmtPariStateOverrides
{
    public AmtPariPart? StartFrom { get; set; }

    public AmtArm? FireflightArm { get; set; }
    public AmtSide? FireflightSide { get; set; }
    public AmtShare? FireflightShare { get; set; }

    public AmtArm? WheelArm { get; set; }
    public AmtCorner? WheelCorner { get; set; }
    public AmtShare? WheelShare { get; set; }

    public AmtArm? NightsArm { get; set; }
    public AmtHalf? NightsFirst { get; set; }
    public AmtChange? NightsChange { get; set; }
    public AmtBaits? NightsBaits { get; set; }

    public AmtBurning? Burning { get; set; }
    public PerRoleSetting<AmtCurse> Curses { get; set; } = new();
    public AmtArm? CurseClone { get; set; }

    public AmtStains? Stains { get; set; }
    public AmtChained? Chained { get; set; }

    public AmtDoubles? Doubles { get; set; }

    public PerRoleSetting<AmtFlame> Flames { get; set; } = new();
    public AmtArm? CharmedArm { get; set; }
    public AmtHalf? CharmedFirst { get; set; }
    public AmtChange? CharmedChange { get; set; }

    // Headless runs pin these here. Internal, so settings sync, the summary and a kept setup skip them.
    internal AmtPariPart? Parts { get; set; }
    internal int? Shuffle { get; set; }
    internal int? Kindled { get; set; }
    internal int? Baubles { get; set; }
    internal int? TowersBySideWalls { get; set; }
    internal IReadOnlyList<PartyRole>? Pillars { get; set; }

    internal AmtPariPart Part => Parts ?? StartFromSetting.Of(StartFrom, AmtPariParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        conflicts.AtMost(1, Curses.Held(PartySeats.Light, AmtCurse.Stack), "the stack of Pari's Curse");
        conflicts.AtMost(1, Curses.Held(PartySeats.Light, AmtCurse.Beside), "the place beside the stack of Pari's Curse");
        conflicts.AtMost(1, Curses.Held(PartySeats.Light, AmtCurse.FirstSolitude), "the first Curse of Solitude");
        conflicts.AtMost(1, Curses.Held(PartySeats.Light, AmtCurse.SecondSolitude), "the second Curse of Solitude");
        conflicts.AtMost(AmtPariState.FlamesMarked, Flames.Held(PartySeats.Light, AmtFlame.Marked), "a Kindled Flame");
        conflicts.AtMost(AmtPariState.FlamesMarked, Flames.Held(PartySeats.Light, AmtFlame.Unmarked), "no Kindled Flame");
        return conflicts;
    }
}
