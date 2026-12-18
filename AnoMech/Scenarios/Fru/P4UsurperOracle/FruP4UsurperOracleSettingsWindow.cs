using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

public sealed class FruP4UsurperOracleSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "Darklit Dragonsong", "Crystallize Time"];
    private static readonly PartyRole[] Tanks = [PartyRole.MainTank, PartyRole.OffTank];
    private static readonly (string Label, CrystallizeDebuff[]? Debuffs)[] DebuffChoices =
    [
        ("Auto", null),
        ("Red + Ice", [CrystallizeDebuff.RedIce]),
        ("Red + Aero", [CrystallizeDebuff.RedAero]),
        ("Blue + Darkness", [CrystallizeDebuff.BlueDarkness]),
        ("Blue + Ice / Water / Eruption", [CrystallizeDebuff.BlueIce, CrystallizeDebuff.BlueWater, CrystallizeDebuff.BlueEruption]),
    ];

    public FruP4UsurperOracleStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, FruP4UsurperOracleParts.All, PartLabels);

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (!SettingsGrid.Begin("##frup4usurperoracle")) return;
        Overrides.StartFrom = StartFromSetting.Row("##frup4start", Overrides.StartFrom, FruP4UsurperOracleParts.All, PartLabels,
            "The pull plays the whole phase from Materialization. A later start puts the Usurper, her wyrm, the Oracle and the "
            + "Fragment of Fate where they stand and the party on its spots.");
        Overrides.OracleFellOnA = Either("Oracle fell on:", "##frup4fell", Overrides.OracleFellOnA, "A", "C",
            "Where the Oracle fell in P3. The Usurper comes on the other side: on C when she fell on A, and the party stacks "
            + "on 3; on A when she fell on C, and the party stacks on 1.");
        SettingsGrid.Section("Darklit Dragonsong");
        Overrides.PlayerChained = Either("Your chain:", "##frup4chain", Overrides.PlayerChained, "Chained", "Free",
            "Whether you are one of the four the light chains bind.");
        Overrides.PlayerWater = Either("Your Dark Water:", "##frup4water", Overrides.PlayerWater, "Yes", "No",
            "Whether you hold one of the two Dark Water stacks.");
        Overrides.EastWing = Either("Hallowed Wings:", "##frup4wing", Overrides.EastWing, "East", "West",
            "The half of the arena the Usurper's wing cleaves.");
        Overrides.DarklitSpiritTaker = Seat("Spirit Taker:", "##frup4spirit", Overrides.DarklitSpiritTaker, PerRole.All,
            "Who the Oracle jumps on during Darklit Dragonsong.");
        Overrides.SomberDanceTank = Seat("Somber Dance:", "##frup4somber", Overrides.SomberDanceTank, Tanks,
            "The tank who baits Somber Dance. Auto: the off tank.");
        SettingsGrid.Section("Akh Morn");
        Overrides.FirstAkhMornTank = Seat("First, alone:", "##frup4akh1", Overrides.FirstAkhMornTank, Tanks,
            "The tank who takes the first Akh Morn alone while the party takes the other boss's on the other tank. Auto: the "
            + "tank not on Somber Dance.");
        Overrides.SecondAkhMornTank = Seat("Second, alone:", "##frup4akh2", Overrides.SecondAkhMornTank, Tanks,
            "The tank who takes the second Akh Morn alone. Auto: the Somber Dance tank.");
        SettingsGrid.Section("Crystallize Time");
        DrawDebuffs();
        Overrides.SlowNorthwest = Either("Slowed hourglasses:", "##frup4slow", Overrides.SlowNorthwest, "NW + SE", "NE + SW",
            "The hourglasses the Oracle's yellow tethers slow.");
        DrawCorner();
        Overrides.CrystallizeSpiritTaker = Seat("Spirit Taker:", "##frup4ctspirit", Overrides.CrystallizeSpiritTaker, PerRole.All,
            "Who the Oracle jumps on during Crystallize Time.");
        SettingsGrid.End();
    }

    private void ResetAll()
    {
        Overrides.OracleFellOnA = null;
        Overrides.PlayerChained = null;
        Overrides.PlayerWater = null;
        Overrides.EastWing = null;
        Overrides.DarklitSpiritTaker = null;
        Overrides.SomberDanceTank = null;
        Overrides.FirstAkhMornTank = null;
        Overrides.SecondAkhMornTank = null;
        Overrides.PlayerDebuffs = null;
        Overrides.SlowNorthwest = null;
        Overrides.Corner = null;
        Overrides.CrystallizeSpiritTaker = null;
    }

    private void DrawDebuffs()
    {
        SettingsGrid.Row("Your debuffs:");
        SettingsGrid.ItemWidth(300);
        var labels = Array.ConvertAll(DebuffChoices, c => c.Label);
        var selected = Array.FindIndex(DebuffChoices, c => c.Debuffs is null
            ? Overrides.PlayerDebuffs is null
            : Overrides.PlayerDebuffs?.SequenceEqual(c.Debuffs) == true);
        if (ImGui.Combo("##frup4debuffs", ref selected, labels, labels.Length)) Overrides.PlayerDebuffs = DebuffChoices[selected].Debuffs;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("The claw and the spell you get.");
    }

    private void DrawCorner()
    {
        SettingsGrid.Row("Last safe corner:");
        if (ImGui.RadioButton("Auto##frup4corner", Overrides.Corner == null)) Overrides.Corner = null;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("The corner both Tidal Lights leave safe, where the party rewinds.");
        foreach (var corner in Enum.GetValues<CrystallizeCorner>())
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{corner}##frup4corner", Overrides.Corner == corner)) Overrides.Corner = corner;
        }
    }

    private static PartyRole? Seat(string label, string id, PartyRole? current, PartyRole[] seats, string tooltip)
    {
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"Auto{id}", current == null)) current = null;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        foreach (var role in seats)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{SettingsGrid.RoleLabel(role)}{id}", current == role)) current = role;
        }
        return current;
    }

    private static bool? Either(string label, string id, bool? current, string yes, string no, string tooltip)
    {
        SettingsGrid.Row(label);
        if (ImGui.RadioButton($"Auto{id}", current == null)) current = null;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{yes}{id}", current == true)) current = true;
        ImGui.SameLine();
        if (ImGui.RadioButton($"{no}{id}", current == false)) current = false;
        return current;
    }
}
