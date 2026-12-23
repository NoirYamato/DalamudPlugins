using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

public sealed class DsrP2KingThordanSettingsWindow
{
    private static readonly string[] PartLabels =
        ["The pull", "Strength of the Ward", "Skyward Leap", "Quaga and Heavenly Heel", "Sanctity of the Ward", "Prey and comets", "Ultimate End"];
    private static readonly PartyRole?[] Targets =
        [null, PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];
    private static readonly string[] TargetLabels =
        [.. Targets.Select(role => role is { } seat ? SettingsGrid.RoleLabel(seat) : "Random")];
    private static readonly string[] LineLabels = ["Random", "North and south", "Northeast and southwest", "East and west", "Northwest and southeast"];
    private static readonly string[] CardinalLabels = ["Random", "North", "East", "South", "West"];
    private static readonly string[] DirectionLabels =
        ["Random", "North", "Northeast", "East", "Southeast", "South", "Southwest", "West", "Northwest"];
    private static readonly string[] CornerLabels = ["Random", "Northeast", "Southeast", "Southwest", "Northwest"];
    private static readonly string[] EyeLabels =
        ["Random", "90° clockwise", "135° clockwise", "Opposite", "135° counter-clockwise", "90° counter-clockwise"];
    private static readonly string[] TurnLabels = ["Random", "Clockwise", "Counter-clockwise"];
    private static readonly string[] BladedanceLabels = ["Random", "Short: 3 and 4 hits", "Long: 6 and 6 hits"];
    private static readonly string[] PreyLabels = ["Random", "Supports", "DPS"];
    private static readonly string[] TowerLabels = ["Random", "6 outer, 2 inner", "5 outer, 3 inner"];
    private static readonly string[] SwingLabels = ["Random", "His right first", "His left first"];

    public DsrP2KingThordanStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        DsrP2KingThordanParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Random"))
        {
            ResetFight();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##dsrp2thordan"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##dsrp2start", Overrides.StartFrom, DsrP2KingThordanParts.All, PartLabels,
                "The pull plays the whole phase. A later start puts King Thordan, his knights and the party where they are by then; Sanctity of the Ward starts with Heavenly Heel's Slashing Resistance Down still on the off tank.");
            SettingsGrid.Section("Strength of the Ward");
            Overrides.SafeLine = Combo("Safe line:", "##dsrp2line", Overrides.SafeLine, LineLabels,
                "The line the three Spiral Thrusts leave clear. The first light party takes its number waymark, the second its letter.");
            Overrides.HeavyImpact = Combo("Heavy Impact:", "##dsrp2impact", Overrides.HeavyImpact, CardinalLabels,
                "The cardinal Ser Guerrique's rings start from.");
            Overrides.LeapSide = Combo("Thordan lands:", "##dsrp2leap", Overrides.LeapSide, DirectionLabels,
                "Where King Thordan jumps to; the pools, the towers and the paladins are laid out from it.");
            if (solo) DrawLeap();
            Overrides.AdelphelTether = Target("Adelphel's tether:", "##dsrp2adelphel", Overrides.AdelphelTether,
                "Whom Ser Adelphel's tether starts on: a non-tank with no Skyward Leap. A tank takes it from them.");
            Overrides.JanlenouxTether = Target("Janlenoux's tether:", "##dsrp2janlenoux", Overrides.JanlenouxTether,
                "Whom Ser Janlenoux's tether starts on: a non-tank with no Skyward Leap. A tank takes it from them.");
            Overrides.Bladedance = Combo("Holy Bladedance:", "##dsrp2dance", Overrides.Bladedance, BladedanceLabels,
                "How often it hits the two tanks the bashes floored.");
            SettingsGrid.Section("Sanctity of the Ward");
            Overrides.GazeSide = Combo("Thordan's gaze:", "##dsrp2gaze", Overrides.GazeSide, DirectionLabels,
                "Where King Thordan stands for The Dragon's Gaze.");
            Overrides.Eye = Combo("The eye:", "##dsrp2eye", Overrides.Eye, EyeLabels,
                "Where the second gaze comes from, counted from King Thordan.");
            Overrides.Zephirin = Combo("Ser Zephirin:", "##dsrp2zephirin", Overrides.Zephirin, CornerLabels,
                "His corner. The second light party goes towards him, the first away.");
            Overrides.Blades = Combo("Shining Blade:", "##dsrp2blades", Overrides.Blades, TurnLabels,
                "Which way round both paladins charge.");
            if (solo) DrawSword();
            Overrides.PreyOn = Combo("Prey:", "##dsrp2preyon", Overrides.PreyOn, PreyLabels, "Which role group has the two Preys.");
            if (solo) DrawPrey();
            Overrides.Towers = Combo("First towers:", "##dsrp2towers", Overrides.Towers, TowerLabels, "How many of the first eight towers are at the edge.");
            if (solo) DrawQuadrant();
            SettingsGrid.Section("After Ultimate End");
            Overrides.FirstSwing = Combo("First Broad Swing:", "##dsrp2swing1", Overrides.FirstSwing, SwingLabels, "Which side King Thordan swings first.");
            Overrides.SecondSwing = Combo("Second Broad Swing:", "##dsrp2swing2", Overrides.SecondSwing, SwingLabels, "Which side King Thordan swings first.");
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Random"))
        {
            Overrides.Leap.Clear();
            Overrides.Sword.Clear();
            Overrides.Prey.Clear();
            Overrides.Quadrant.Clear();
        }
        if (SettingsGrid.Begin("##dsrp2thordanplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp2seat", editingSeat);
            DrawLeap();
            DrawSword();
            DrawPrey();
            DrawQuadrant();
            SettingsGrid.ForcedRecapRow("Skyward Leaps chosen:", Overrides.Leap);
            SettingsGrid.ForcedRecapRow("Swords chosen:", Overrides.Sword);
            SettingsGrid.ForcedRecapRow("Preys chosen:", Overrides.Prey);
            SettingsGrid.ForcedRecapRow("Outer towers chosen:", Overrides.Quadrant);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ResetFight()
    {
        Overrides.SafeLine = null;
        Overrides.HeavyImpact = null;
        Overrides.LeapSide = null;
        Overrides.AdelphelTether = null;
        Overrides.JanlenouxTether = null;
        Overrides.Bladedance = null;
        Overrides.GazeSide = null;
        Overrides.Eye = null;
        Overrides.Zephirin = null;
        Overrides.Blades = null;
        Overrides.PreyOn = null;
        Overrides.Towers = null;
        Overrides.FirstSwing = null;
        Overrides.SecondSwing = null;
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.Leap.Mine = null;
        Overrides.Sword.Mine = null;
        Overrides.Prey.Mine = null;
        Overrides.Quadrant.Mine = null;
    }

    private void DrawLeap()
    {
        PartyRole? seat = PerRole.SeatsActive ? editingSeat : SettingsGrid.YourSeat();
        SettingsGrid.PlayerRow("Skyward Leap:");
        if (seat is { } tank && DsrP2KingThordanState.IsATank(tank))
        {
            if (Overrides.Leap.Effective(editingSeat) is not null) Overrides.Leap.Set(editingSeat, null);
            ImGui.TextDisabled("Never on a tank");
            return;
        }
        YesOrNo("##dsrp2myleap", Overrides.Leap, "Marked", "Not marked");
    }

    private void DrawSword()
    {
        var picked = Overrides.Sword.Effective(editingSeat);
        SettingsGrid.PlayerRow("sword:");
        if (ImGui.RadioButton("Random##dsrp2sword", picked == null)) Overrides.Sword.Set(editingSeat, null);
        foreach (var (sword, label) in new[] { (DsrP2Sword.None, "None"), (DsrP2Sword.First, "First"), (DsrP2Sword.Second, "Second") })
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{label}##dsrp2sword", picked == sword)) Overrides.Sword.Set(editingSeat, sword);
        }
    }

    private void DrawPrey()
    {
        SettingsGrid.PlayerRow("Prey:");
        YesOrNo("##dsrp2myprey", Overrides.Prey, "Yes", "No");
    }

    private void DrawQuadrant()
    {
        var picked = Overrides.Quadrant.Effective(editingSeat);
        SettingsGrid.PlayerRow("quadrant's outer towers:");
        if (ImGui.RadioButton("Random##dsrp2quadrant", picked == null)) Overrides.Quadrant.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("One##dsrp2quadrant", picked == DsrP2QuadrantTowers.One)) Overrides.Quadrant.Set(editingSeat, DsrP2QuadrantTowers.One);
        ImGui.SameLine();
        if (ImGui.RadioButton("Two##dsrp2quadrant", picked == DsrP2QuadrantTowers.Two)) Overrides.Quadrant.Set(editingSeat, DsrP2QuadrantTowers.Two);
    }

    private void YesOrNo(string id, PerRoleSetting<bool> setting, string yes, string no)
    {
        var picked = setting.Effective(editingSeat);
        if (ImGui.RadioButton($"Random{id}", picked == null)) setting.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{yes}{id}", picked == true)) setting.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{no}{id}", picked == false)) setting.Set(editingSeat, false);
    }

    private static PartyRole? Target(string label, string id, PartyRole? current, string tooltip)
    {
        SettingsGrid.Row(label);
        var index = Math.Max(0, Array.IndexOf(Targets, current));
        SettingsGrid.ItemWidth(170);
        var changed = ImGui.Combo(id, ref index, TargetLabels, TargetLabels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return changed ? Targets[index] : current;
    }

    private static T? Combo<T>(string label, string id, T? current, string[] labels, string tooltip) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = current is { } forced ? Convert.ToInt32(forced) + 1 : 0;
        SettingsGrid.ItemWidth(170);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        if (!changed) return current;
        return index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1);
    }
}
