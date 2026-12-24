using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ass.Gladiator;

public enum AssGlows { One, Two, Three }

// The west mirage's glows, then the east one's.
public enum AssSpecterGlows { OneAndTwo, TwoAndOne, OneAndThree, ThreeAndOne, TwoAndThree, ThreeAndTwo }

// What Curse of the Fallen gives a seat beside its Echo of the Fallen.
public enum AssCurse { Stack, Puddle, SpreadAlone }

// The index into AssVisages.All.
public enum AssVisagesPick { First, Second, Third, Fourth }

public enum AssFate { GildedTwice, SilveredTwice, OneOfEach }

public enum AssAxis { NorthSouth, EastWest }

public enum AssLine { First, Second }

public sealed class AssGladiatorStateOverrides
{
    public AssGladiatorPart? StartFrom { get; set; }

    public AssSpecterGlows? Specters1 { get; set; }
    public AssSpecterGlows? Specters2 { get; set; }
    public AssSpecterGlows? Specters3 { get; set; }
    public AssSpecterGlows? Specters4 { get; set; }

    public PerRoleSetting<AssCurse> Curse { get; set; } = new();
    public bool? SpreadsFirst { get; set; }
    public AssGlows? Ring { get; set; }

    public AssVisagesPick? Hateful { get; set; }
    public AssVisagesPick? Accursed { get; set; }
    public PerRoleSetting<AssFate> Fate { get; set; } = new();

    public AssAxis? FirstCircles { get; set; }
    public AssAxis? FirstTowers { get; set; }
    public PerRoleSetting<AssLine> Line { get; set; } = new();

    // Headless runs pin the part here. Internal, so settings sync, the summary and a kept setup skip it.
    internal AssGladiatorPart? Parts { get; set; }

    internal AssGladiatorPart Part => Parts ?? StartFromSetting.Of(StartFrom, AssGladiatorParts.All);

    internal AssSpecterGlows? Wave(int wave) => wave switch { 0 => Specters1, 1 => Specters2, 2 => Specters3, _ => Specters4 };

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (Hateful is { } hateful && hateful == Accursed) conflicts.Add("Hateful Visage and Accursed Visage never bring the same heads.");
        if (!PerRole.SeatsActive)
        {
            if (Curse.Mine is { } mine && SettingsGrid.YourSeat() is { } you && !AssGladiatorState.CanHold(you, mine)) conflicts.Add("The stack never goes to the tank.");
            return conflicts;
        }

        conflicts.Forbidden(Held(Curse, AssCurse.Stack).Where(role => !AssGladiatorState.CanHold(role, AssCurse.Stack)).ToList(), "hold the stack");
        conflicts.AtMost(1, Held(Curse, AssCurse.Stack), "the stack");
        conflicts.AtMost(1, Held(Curse, AssCurse.Puddle), "the puddle");
        conflicts.AtMost(2, Held(Curse, AssCurse.SpreadAlone), "the spread alone");
        conflicts.AtMost(1, Held(Fate, AssFate.GildedTwice), "Gilded Fate twice");
        conflicts.AtMost(1, Held(Fate, AssFate.SilveredTwice), "Silvered Fate twice");
        conflicts.AtMost(2, Held(Fate, AssFate.OneOfEach), "one Fate of each");
        conflicts.AtMost(2, Held(Line, AssLine.First), "First in Line");
        conflicts.AtMost(2, Held(Line, AssLine.Second), "Second in Line");
        return conflicts;
    }

    private static List<PartyRole> Held<T>(PerRoleSetting<T> setting, T card) where T : struct =>
        PartySeats.Light.Roles.Where(role => setting[role] is { } held && EqualityComparer<T>.Default.Equals(held, card)).ToList();
}
