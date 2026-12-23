using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P3Nidhogg;

public sealed class DsrP3NidhoggSettingsWindow
{
    private static readonly string[] PartLabels = ["Dive from Grace", "Drachenlance", "Last stand"];
    private static readonly PartyRole[] MayStartTethered = PerRole.All.Where(DsrP3NidhoggState.CanStartTethered).ToArray();

    public DsrP3NidhoggStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, DsrP3NidhoggParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            ResetAll();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##dsrp3nidhogg"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##dsrp3start", Overrides.StartFrom, DsrP3NidhoggParts.All, PartLabels,
                "Dive from Grace plays the whole phase. Drachenlance begins 2 s before his cleave, after the last Geirskogul lines: him up on the main tank, the party in the north stack and the main tank at its spot, and plays all that follows. Last stand begins 2 s before his first swing after the Soul Tethers: the main tank holding him south, the party north and the last burns running out, and plays his swings, the second Drachenlance and his fall.");
            Overrides.ArrowPattern = SettingsGrid.Radios("Arrows on:", "##dsrp3arrows", Overrides.ArrowPattern, [0, 1, 2, 3, 4, 5], ["1 & 2", "3", "2 & 3", "1", "1 & 3", "2"]);
            Overrides.FirstOutFirst = SettingsGrid.Radios("First wheels:", "##dsrp3wheel1", Overrides.FirstOutFirst, [true, false], ["Out first", "In first"]);
            Overrides.SecondOutFirst = SettingsGrid.Radios("Second wheels:", "##dsrp3wheel2", Overrides.SecondOutFirst, [true, false], ["Out first", "In first"]);
            Overrides.CounterTowerShape = SettingsGrid.Radios("Tower counts:", "##dsrp3towers", Overrides.CounterTowerShape, [0, 1, 2, 3], ["2-2-2-2", "1-1-2-4", "1-1-3-3", "1-2-2-3"]);
            Overrides.TetherTower = SettingsGrid.Radios("Tethered tower:", "##dsrp3tether", Overrides.TetherTower, [0, 1, 2, 3], ["NE", "SE", "SW", "NW"]);
            Overrides.FirstDrachenlanceTarget = SettingsGrid.Seat("Drachenlance on:", "##dsrp3lance", Overrides.FirstDrachenlanceTarget, PerRole.All);
            Overrides.NidhoggsTetherOn = SettingsGrid.Seat("Nidhogg's tether on:", "##dsrp3tetherboss", Overrides.NidhoggsTetherOn, MayStartTethered);
            Overrides.ClonesTetherOn = SettingsGrid.Seat("Clone's tether on:", "##dsrp3tetherclone", Overrides.ClonesTetherOn, MayStartTethered);
            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) ResetPerPlayer();
        if (SettingsGrid.Begin("##dsrp3nidhoggplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp3nidhoggseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Numbers set:", Overrides.Order);
            SettingsGrid.ForcedRecapRow("Jumps set:", Overrides.Jump);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        SettingsGrid.PlayerRadios("number:", "##dsrp3order", Overrides.Order, editingSeat, [1, 2, 3], ["1", "2", "3"]);
        SettingsGrid.PlayerRadios("jump:", "##dsrp3jump", Overrides.Jump, editingSeat, [JumpKind.High, JumpKind.Forward, JumpKind.Backward], ["High Jump", "Up arrow", "Down arrow"]);
    }

    private void ResetAll()
    {
        Overrides.StartFrom = null;
        Overrides.ArrowPattern = null;
        Overrides.FirstOutFirst = null;
        Overrides.SecondOutFirst = null;
        Overrides.CounterTowerShape = null;
        Overrides.TetherTower = null;
        Overrides.FirstDrachenlanceTarget = null;
        Overrides.NidhoggsTetherOn = null;
        Overrides.ClonesTetherOn = null;
    }

    private void ResetPerPlayer()
    {
        Overrides.Order.Clear();
        Overrides.Jump.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.Order.Mine = null;
        Overrides.Jump.Mine = null;
    }
}
