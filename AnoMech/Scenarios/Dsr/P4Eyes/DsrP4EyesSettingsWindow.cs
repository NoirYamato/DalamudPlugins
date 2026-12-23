using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

public sealed class DsrP4EyesSettingsWindow
{
    private static readonly string[] PartLabels = ["The Eyes", "Hatebound", "Mirage Dive", "Steep in Rage"];
    private static readonly string[] PairLabels = ["Both north", "Both far", "N far, S near", "N near, S far", "Both near", "Both south"];

    public DsrP4EyesStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, DsrP4EyesParts.All, PartLabels);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            ResetAll();
            if (solo) Overrides.FirstChain.Mine = null;
        }
        if (SettingsGrid.Begin("##dsrp4eyes"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##dsrp4start", Overrides.StartFrom, DsrP4EyesParts.All, PartLabels,
                "The Eyes plays the whole phase, from Nidhogg's fall. Hatebound begins 2 s before its bar, with both eyes out, both "
                + "Souls on everyone and the party on its opening spots. Mirage Dive begins 2 s before its bar, the orbs popped and the "
                + "chains passed on: healers and ranged red on their spots, tanks and melee blue on the blue eye. Steep in Rage begins "
                + "1 s before its bar, the red eye down and the chains where the dives' hand-overs left them.");
            SettingsGrid.Section("The blessing");
            Overrides.MarkedForFriendship = Choices("Marked for Friendship:", "marked", PerRole.All.Select(SettingsGrid.RoleLabel).ToArray(), PerRole.All,
                Overrides.MarkedForFriendship, "Whom Haurchefant's circle lands round. Ysayle's always lands round Alphinaud.");
            SettingsGrid.Section("Hatebound");
            Overrides.TradesBeforeTheOrbs = Choices("Trades before the orbs:", "trades", ["0", "1", "2", "3", "4"], [0, 1, 2, 3, 4], Overrides.TradesBeforeTheOrbs,
                "How many of the tanks and melee are dealt blue: as many pairs have to trade in the middle.");
            if (solo) DrawPlayerRows();
            SettingsGrid.Section("Mirage Dive");
            Overrides.FirstDive = Dive("First dives on:", 1, Overrides.FirstDive);
            Overrides.SecondDive = Dive("Second dives on:", 2, Overrides.SecondDive);
            Overrides.ThirdDive = Dive("Third dives on:", 3, Overrides.ThirdDive);
            Overrides.FourthDive = Dive("Fourth dives on:", 4, Overrides.FourthDive);
            SettingsGrid.Section("Steep in Rage");
            DrawSteepInRage();
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate(SettingsGrid.YourSeat()));
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) Overrides.FirstChain.Clear();
        if (SettingsGrid.Begin("##dsrp4eyesplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp4eyesseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow("Chains set:", Overrides.FirstChain);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        SettingsGrid.PlayerRow("first chain:");
        var chain = Overrides.FirstChain.Effective(editingSeat);
        var picked = Radios("chain", ["Red", "Blue"], [DsrP4Chain.Red, DsrP4Chain.Blue], chain,
            "The chain dealt with Hatebound. Tanks and melee want red for the yellow orbs, healers and ranged blue.");
        if (picked != chain) Overrides.FirstChain.Set(editingSeat, picked);
    }

    // One landing is the pick a run with nothing set plays.
    private void DrawSteepInRage()
    {
        SettingsGrid.Row("Blue eye's bar:");
        const string tooltip = "Lands: the party takes one Steep in Rage from the blue eye, which falls a second later. Cut short: the blue eye falls "
                               + "during the bar.";
        if (ImGui.RadioButton("Lands##steep", Overrides.SteepInRageLands != false)) Overrides.SteepInRageLands = null;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        ImGui.SameLine();
        if (ImGui.RadioButton("Cut short##steep", Overrides.SteepInRageLands == false)) Overrides.SteepInRageLands = false;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
    }

    // Solo's own chain is reset by its button; a host's seats are kept apart.
    private void ResetAll()
    {
        Overrides.StartFrom = null;
        Overrides.MarkedForFriendship = null;
        Overrides.TradesBeforeTheOrbs = null;
        Overrides.FirstDive = null;
        Overrides.SecondDive = null;
        Overrides.ThirdDive = null;
        Overrides.FourthDive = null;
        Overrides.SteepInRageLands = null;
    }

    private static DsrP4DivePair? Dive(string label, int dive, DsrP4DivePair? current)
        => Choices(label, $"dive{dive}", PairLabels, Enum.GetValues<DsrP4DivePair>(), current,
            "Of the four red players, two north and two south of the middle: the far one of each two stands by the blue eye, the near one towards the middle.");

    private static T? Choices<T>(string label, string id, string[] labels, T[] values, T? current, string tooltip) where T : struct
    {
        SettingsGrid.Row(label);
        return Radios(id, labels, values, current, tooltip);
    }

    private static T? Radios<T>(string id, string[] labels, T[] values, T? current, string tooltip) where T : struct
    {
        if (ImGui.RadioButton($"Auto##{id}", current == null)) current = null;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        for (var i = 0; i < labels.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{labels[i]}##{id}{i}", current is { } c && c.Equals(values[i]))) current = values[i];
        }
        return current;
    }
}
