using System;
using System.Linq;

namespace AnoMech.Scenarios.Fru.P4CrystallizeTime;

public sealed class FruP4CrystallizeTimeSettingsWindow
{
    private static readonly (string Label, CrystallizeDebuff[]? Debuffs)[] PlayerChoices =
    [
        ("Random", null),
        ("Red + Ice", [CrystallizeDebuff.RedIce]),
        ("Red + Aero", [CrystallizeDebuff.RedAero]),
        ("Blue + Darkness", [CrystallizeDebuff.BlueDarkness]),
        ("Blue + Ice / Water / Eruption", [CrystallizeDebuff.BlueIce, CrystallizeDebuff.BlueWater, CrystallizeDebuff.BlueEruption]),
    ];

    private int selected;

    public FruP4CrystallizeTimeStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##frup4crystallize"))
        {
            SettingsGrid.FightOnlyNote();
            SettingsGrid.Row("Your debuffs:");
            var labels = Array.ConvertAll(PlayerChoices, c => c.Label);
            selected = Array.FindIndex(PlayerChoices, c => c.Debuffs is null ? Overrides.PlayerDebuffs is null : Overrides.PlayerDebuffs?.SequenceEqual(c.Debuffs) == true);
            if (SettingsGrid.Pick("##ctplayer", ref selected, labels)) Select(selected);

            var slow = Overrides.SlowNorthwest;
            SettingsGrid.Row("Slowed hourglasses:");
            if (SettingsGrid.Option("Auto##ctslow", slow == null)) Overrides.SlowNorthwest = null;
            if (SettingsGrid.Option("NW + SE##ctslow", slow == true)) Overrides.SlowNorthwest = true;
            if (SettingsGrid.Option("NE + SW##ctslow", slow == false)) Overrides.SlowNorthwest = false;

            var corner = Overrides.Corner;
            SettingsGrid.Row("Last safe corner:");
            if (SettingsGrid.Option("Auto##ctcorner", corner == null)) Overrides.Corner = null;
            foreach (var choice in Enum.GetValues<CrystallizeCorner>())
            {
                if (SettingsGrid.Option($"{choice}##ctcorner", corner == choice)) Overrides.Corner = choice;
            }
            SettingsGrid.End();
        }
    }

    private void Select(int index)
    {
        selected = index;
        Overrides.PlayerDebuffs = PlayerChoices[index].Debuffs;
    }

    private void Reset()
    {
        Select(0);
        Overrides.SlowNorthwest = null;
        Overrides.Corner = null;
    }
}
