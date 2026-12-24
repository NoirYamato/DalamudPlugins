using System;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Umad.P3BlackHole;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Umad.P3LimitCut;

public sealed class UmadP3LimitCutSettingsWindow
{
    public UmadP3LimitCutStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static readonly string[] SpotLabels = ["Random", "S", "SE", "E", "NE", "N", "NW", "W", "SW"];
    private static readonly string[] OrderLabels = ["Random", "Clockwise", "Counter-clockwise"];
    private static readonly string[] NumberLabels = ["Random", "1", "2", "3", "4", "5", "6", "7", "8"];
    private static readonly string[] WindLabels = ["Random", "Headwind", "Tailwind"];
    private static readonly string[] BossSpotLabels = ["Random", "NE", "SE", "SW", "NW"];
    private static readonly int[] BossSpotValues = [3, 1, 7, 5];
    private static readonly string[] BaitLabels =
        ["Phys ranged (default)", "Main tank", "Off tank", "Regen healer", "Shield healer", "Melee A", "Melee B", "Caster"];
    private static readonly PartyRole[] BaitRoles =
    [
        PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.CasterDps,
    ];

    // Solo, the player's own picks sit in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            ResetAll();
            if (solo) ResetMine();
        }

        if (SettingsGrid.Begin("##p3limitcut"))
        {
            SettingsGrid.Row("First clone:");
            var spot = (Overrides.StartSpot ?? -1) + 1;
            if (SettingsGrid.Pick("##lcstartspot", ref spot, SpotLabels))
                Overrides.StartSpot = spot == 0 ? null : spot - 1;

            SettingsGrid.Row("Clone order:");
            var order = Overrides.Clockwise switch { true => 1, false => 2, null => 0 };
            if (SettingsGrid.Pick("##lcorder", ref order, OrderLabels))
                Overrides.Clockwise = order switch { 1 => true, 2 => false, _ => null };

            SettingsGrid.Row("Bosses held at:");
            var boss = Overrides.BossSpot is { } b ? Array.IndexOf(BossSpotValues, b) + 1 : 0;
            if (SettingsGrid.Pick("##lcbossspot", ref boss, BossSpotLabels))
                Overrides.BossSpot = boss == 0 ? null : BossSpotValues[boss - 1];

            SettingsGrid.Row("Umbra Smash bait:");
            var bait = Overrides.BaitRole is { } r ? Array.IndexOf(BaitRoles, r) + 1 : 0;
            if (SettingsGrid.Pick("##lcbait", ref bait, BaitLabels))
                Overrides.BaitRole = bait == 0 ? null : BaitRoles[bait - 1];

            if (solo) DrawPlayerRows();
            SettingsGrid.End();
        }
        // The Thunder III plan is drawn by UmadP3LimitCutScenario.DrawMultiplayerSettings so it
        // stays editable while a multiplayer fight is running, as Black Hole's does.
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) ResetPerPlayer();
        if (SettingsGrid.Begin("##p3limitcutplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##lcseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Numbers set:", Overrides.Number);
            SettingsGrid.ForcedRecapRow("Winds set:", Overrides.Wind);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        var whose = PerRole.SeatsActive ? "" : "Your ";

        SettingsGrid.Row($"{whose}number:");
        var number = Overrides.Number.Effective(editingSeat) ?? 0;
        if (SettingsGrid.Pick("##lcnumber", ref number, NumberLabels))
            Overrides.Number.Set(editingSeat, number == 0 ? null : number);

        SettingsGrid.Row($"{whose}wind:");
        var wind = Overrides.Wind.Effective(editingSeat) switch { Wind.Headwind => 1, Wind.Tailwind => 2, _ => 0 };
        if (SettingsGrid.Pick("##lcwind", ref wind, WindLabels))
            Overrides.Wind.Set(editingSeat, wind switch { 1 => Wind.Headwind, 2 => Wind.Tailwind, _ => null });
    }

    private void ResetAll()
    {
        Overrides.StartSpot = null;
        Overrides.Clockwise = null;
        Overrides.BossSpot = null;
        Overrides.BaitRole = null;
        Overrides.ThunderPlan = ThunderIIIAssignment.MtInvulnsBoth;
    }

    private void ResetPerPlayer()
    {
        Overrides.Number.Clear();
        Overrides.Wind.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.Number.Mine = null;
        Overrides.Wind.Mine = null;
    }

    // Black Hole's planner for the one Thunder III set here (the two hits at ~38.6s and ~41.6s):
    // which tank stands on Exdeath, with an invuln or a swap. Only the host's pick is read.
    public void DrawThunderIIIPlan()
    {
        var mpGuest = Plugin.Multiplayer is { IsConnected: true, IsHost: false };
        SettingsGrid.Begin("##lcthunderplan");
        SettingsGrid.Section("Thunder III plan", mpGuest ? "Only the host's plan is used in multiplayer." : "Which tank takes the set, as the planning tank bots will follow.");
        ImGui.BeginDisabled(mpGuest);
        SettingsGrid.Row("After the charges (~38.6s):");
        DrawThunderIIIOption("MT invulns both##lcthunder", ThunderIIIAssignment.MtInvulnsBoth);
        DrawThunderIIIOption("OT invulns both##lcthunder", ThunderIIIAssignment.OtInvulnsBoth);
        DrawThunderIIIOption("Share, MT first##lcthunder", ThunderIIIAssignment.ShareMtFirst);
        DrawThunderIIIOption("Share, OT first##lcthunder", ThunderIIIAssignment.ShareOtFirst);
        ImGui.EndDisabled();
        SettingsGrid.End();
    }

    private void DrawThunderIIIOption(string label, ThunderIIIAssignment option)
    {
        if (SettingsGrid.Option(label, Overrides.ThunderPlan == option)) Overrides.ThunderPlan = option;
    }
}
