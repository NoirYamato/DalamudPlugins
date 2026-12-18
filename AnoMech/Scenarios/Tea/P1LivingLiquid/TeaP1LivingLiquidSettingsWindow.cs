using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Tea.P1LimitCut;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P1LivingLiquid;

public sealed class TeaP1LivingLiquidSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "Protean 1", "Cascade 2", "Limit Cut"];
    private static readonly string[] TornadoLabels =
        ["Auto", "Open N", "Open NE", "Open E", "Open SE", "Open S", "Open SW", "Open W", "Open NW"];
    private static readonly string[] DrainageLabels = ["Auto", "The tanks", "Others"];
    private static readonly string[] FirstBlasterLabels = ["Auto", "W-E", "NW-SE", "N-S", "NE-SW"];
    private static readonly string[] NumberLabels = ["Auto", "1", "2", "3", "4", "5", "6", "7", "8"];

    public TeaP1LivingLiquidStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, TeaP1LivingLiquidParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            Overrides.Tornadoes1 = null;
            Overrides.Tornadoes2 = null;
            Overrides.DrainageStartsOn = null;
            Overrides.FirstBlasters = null;
            if (solo)
            {
                Overrides.Throttle.Mine = null;
                Overrides.LimitCutNumber.Mine = null;
            }
        }
        if (SettingsGrid.Begin("##tealivingliquid"))
        {
            DrawStartFrom();
            SettingsGrid.Section("The pull");
            Overrides.Tornadoes1 = Tornadoes(Overrides.Tornadoes1, "##teallltornadoes1");
            SettingsGrid.Section("Protean 1");
            DrawDrainage();
            SettingsGrid.Section("Cascade 2");
            Overrides.Tornadoes2 = Tornadoes(Overrides.Tornadoes2, "##teallltornadoes2");
            if (solo) DrawThrottle();
            SettingsGrid.Section("Limit Cut");
            DrawFirstBlasters();
            if (solo) DrawNumber();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.Throttle.Clear();
            Overrides.LimitCutNumber.Clear();
        }
        if (SettingsGrid.Begin("##tealivingliquidplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##tealllseat", editingSeat);
            DrawThrottle();
            DrawNumber();
            SettingsGrid.ForcedRecapRow("Throttle set:", Overrides.Throttle);
            SettingsGrid.ForcedRecapRow("Numbers set:", Overrides.LimitCutNumber);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private static TeaP1OpenQuarter? Tornadoes(TeaP1OpenQuarter? current, string id)
    {
        SettingsGrid.Row("Tornadoes:");
        var open = current is { } quarter ? (int)quarter + 1 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo(id, ref open, TornadoLabels, TornadoLabels.Length))
            current = open == 0 ? null : (TeaP1OpenQuarter)(open - 1);
        return current;
    }

    private void DrawDrainage()
    {
        SettingsGrid.Row("Drainage tethers start on:");
        var startsOn = Overrides.DrainageStartsOn is { } forced ? (int)forced + 1 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teallldrainage", ref startsOn, DrainageLabels, DrainageLabels.Length))
            Overrides.DrainageStartsOn = startsOn == 0 ? null : (TeaP1DrainageStartsOn)(startsOn - 1);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("The tanks: each tank starts with one, its own or the other's. Two tanks that start with each other's keep them, each on its own spot: a tether's holder can't take the second.\nOthers: both start on the other six.");
    }

    private void DrawThrottle()
    {
        var throttle = Overrides.Throttle.Effective(editingSeat);
        SettingsGrid.Row(PerRole.SeatsActive ? "Throttle:" : "Your Throttle:");
        if (ImGui.RadioButton("Auto##tealllthrottle", throttle == null)) Overrides.Throttle.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Yes##tealllthrottle", throttle == true)) Overrides.Throttle.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton("No##tealllthrottle", throttle == false)) Overrides.Throttle.Set(editingSeat, false);
    }

    private void DrawFirstBlasters()
    {
        SettingsGrid.Row("First blasters:");
        var first = Overrides.FirstBlasters is { } axis ? (int)axis + 1 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teallfirstblasters", ref first, FirstBlasterLabels, FirstBlasterLabels.Length))
            Overrides.FirstBlasters = first == 0 ? null : (TeaP1FirstBlasters)(first - 1);
    }

    private void DrawNumber()
    {
        SettingsGrid.Row(PerRole.SeatsActive ? "Limit Cut number:" : "Your number:");
        var number = Overrides.LimitCutNumber.Effective(editingSeat) ?? 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##tealllnumber", ref number, NumberLabels, NumberLabels.Length))
            Overrides.LimitCutNumber.Set(editingSeat, number == 0 ? null : number);
    }

    private void DrawStartFrom()
        => Overrides.StartFrom = StartFromSetting.Row("##tealllstart", Overrides.StartFrom, TeaP1LivingLiquidParts.All, PartLabels,
            "The pull plays the whole phase, on through Limit Cut to J Kick. A later start puts the bosses in the middle on the two tanks and the party on its spots for that second of the fight; Cascade 2 starts with no tornado up, and Limit Cut with no boss up and the party in the middle.");
}
