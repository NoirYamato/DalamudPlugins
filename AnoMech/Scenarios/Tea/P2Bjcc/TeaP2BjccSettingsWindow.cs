using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

public sealed class TeaP2BjccSettingsWindow
{
    private static readonly string[] NisiStartOnLabels = ["Auto", "Supports", "Damage dealers"];
    private static readonly string[] ChakramLabels =
        ["Auto", "North and south", "North-east and south-west", "East and west", "South-east and north-west"];
    private static readonly string[] NisiLabels = ["Auto", "Blue", "Orange", "Purple", "Green"];
    private static readonly string[] IceOnLabels = ["Auto", "Main tank", "Off tank"];

    public TeaP2BjccStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto"))
        {
            Overrides.NisiStartOn = null;
            Overrides.Chakrams = null;
            Overrides.IceOn = null;
            if (solo)
            {
                Overrides.Nisi.Mine = null;
                Overrides.CompressedDebuff.Mine = null;
                Overrides.Enumeration.Mine = null;
                Overrides.Verdict.Mine = null;
            }
        }
        if (SettingsGrid.Begin("##teabjcc"))
        {
            DrawStartFrom();
            SettingsGrid.Section("Chakrams");
            DrawNisiStartOn();
            DrawChakrams();
            if (solo)
            {
                DrawNisi();
                DrawCompressedDebuff();
            }
            SettingsGrid.Section("Missile Command");
            DrawIceOn();
            if (solo)
            {
                DrawEnumeration();
                SettingsGrid.Section("Verdict");
                DrawVerdict();
            }
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.Nisi.Clear();
            Overrides.CompressedDebuff.Clear();
            Overrides.Enumeration.Clear();
            Overrides.Verdict.Clear();
        }
        if (SettingsGrid.Begin("##teabjccplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##teabjccseat", editingSeat);
            DrawNisi();
            DrawCompressedDebuff();
            DrawEnumeration();
            DrawVerdict();
            SettingsGrid.ForcedRecapRow("Nisi set:", Overrides.Nisi);
            SettingsGrid.ForcedRecapRow("Compressed set:", Overrides.CompressedDebuff);
            SettingsGrid.ForcedRecapRow("Enumeration set:", Overrides.Enumeration);
            SettingsGrid.ForcedRecapRow("Verdict set:", Overrides.Verdict);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawStartFrom()
    {
        SettingsGrid.Row("Start from:");
        var labels = TeaP2BjccParts.Built.Select(Label).ToArray();
        var row = StartFromIndex(Overrides.StartFrom);
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teabjccstart", ref row, labels, labels.Length))
            Overrides.StartFrom = StartFromOfRow(row);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("A later start puts both bosses and the party where that part begins (Missile Command: as the first water leaves them; Verdict: as the missiles leave them; Super Jump: the Gavel line-up).");
    }

    private void DrawNisiStartOn()
    {
        SettingsGrid.Row("Nisi start on:");
        var group = Overrides.NisiStartOn is { } forced ? (int)forced + 1 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teabjccnisigroup", ref group, NisiStartOnLabels, NisiStartOnLabels.Length))
            Overrides.NisiStartOn = group == 0 ? null : (TeaP2NisiStartsOn)(group - 1);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Judgment Nisi puts the four colours on the four supports or on the four damage dealers.");
    }

    private void DrawChakrams()
    {
        SettingsGrid.Row("Chakrams:");
        var axis = Overrides.Chakrams is { } forced ? (int)forced + 1 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##teabjccchakrams", ref axis, ChakramLabels, ChakramLabels.Length))
            Overrides.Chakrams = axis == 0 ? null : (TeaP2ChakramAxis)(axis - 1);
    }

    private void DrawNisi()
    {
        var colour = Overrides.Nisi.Effective(editingSeat) is { } forced ? (int)forced + 1 : 0;
        SettingsGrid.Row(PerRole.SeatsActive ? "Nisi:" : "Your Nisi:");
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teabjccnisi", ref colour, NisiLabels, NisiLabels.Length))
            Overrides.Nisi.Set(editingSeat, colour == 0 ? null : (TeaP2NisiColour)(colour - 1));
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("A colour puts the first Nisi on this seat's group, the supports or the damage dealers, and gives the seat that colour.");
    }

    // A healer's seat is asked for the water and a damage dealer's for the lightning; a tank's has no choice.
    private void DrawCompressedDebuff()
    {
        var debuff = Overrides.CompressedDebuff.Effective(editingSeat);
        var seats = PerRole.SeatsActive;
        var takes = !seats ? "Yes" : editingSeat.IsDps() ? "Lightning" : "Water";
        SettingsGrid.Row(seats ? "Compressed debuff:" : "Your compressed debuff:");
        var tank = seats && editingSeat.IsTank();
        if (tank) ImGui.BeginDisabled();
        if (ImGui.RadioButton("Auto##teabjcccompressed", debuff == null)) Overrides.CompressedDebuff.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{takes}##teabjcccompressed", debuff == true)) Overrides.CompressedDebuff.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton("None##teabjcccompressed", debuff == false)) Overrides.CompressedDebuff.Set(editingSeat, false);
        if (tank) ImGui.EndDisabled();
        if (ImGui.IsItemHovered() && !seats)
            ImGui.SetTooltip("Yes: Compressed Water at Link-up in a healer's seat, Compressed Lightning in a damage dealer's. A tank takes neither.");
    }

    private void DrawIceOn()
    {
        SettingsGrid.Row("Ice on:");
        var tank = Overrides.IceOn is { } forced ? (int)forced + 1 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teabjccice", ref tank, IceOnLabels, IceOnLabels.Length))
            Overrides.IceOn = tank == 0 ? null : (TeaP2BjccIceOn)(tank - 1);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("The tank the ice marker goes on: it takes the Ice Missile beside the tornado, whose ice freezes it.");
    }

    // A damage dealer's seat is asked for an Enumeration marker; a tank's or a healer's has no choice.
    private void DrawEnumeration()
    {
        var marked = Overrides.Enumeration.Effective(editingSeat);
        var seats = PerRole.SeatsActive;
        SettingsGrid.Row(seats ? "Enumeration:" : "Your Enumeration:");
        var support = seats && !editingSeat.IsDps();
        if (support) ImGui.BeginDisabled();
        if (ImGui.RadioButton("Auto##teabjccenumeration", marked == null)) Overrides.Enumeration.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Yes##teabjccenumeration", marked == true)) Overrides.Enumeration.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton("No##teabjccenumeration", marked == false)) Overrides.Enumeration.Set(editingSeat, false);
        if (support) ImGui.EndDisabled();
        if (ImGui.IsItemHovered() && !seats)
            ImGui.SetTooltip("Yes: an Enumeration marker on you in a damage dealer's seat; two of the four take one. A tank or a healer takes none.");
    }

    private void DrawVerdict()
    {
        var colour = Overrides.Verdict.Effective(editingSeat) is { } forced ? (int)forced + 1 : 0;
        SettingsGrid.Row(PerRole.SeatsActive ? "Verdict:" : "Your Verdict:");
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##teabjccverdict", ref colour, NisiLabels, NisiLabels.Length))
            Overrides.Verdict.Set(editingSeat, colour == 0 ? null : (TeaP2NisiColour)(colour - 1));
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("The colour your Final Judgment names: Gavel needs you to carry that Nisi as its cast ends.");
    }

    // The row's index into the parts built: no pick, and a part not built, are the first.
    internal static int StartFromIndex(TeaP2BjccPart? startFrom)
        => Math.Max(0, TeaP2BjccParts.Built.ToList().IndexOf(startFrom ?? TeaP2BjccParts.DefaultFirst));

    // The first row is stored as no pick, so that no pick plays the whole fight once an earlier part is built.
    internal static TeaP2BjccPart? StartFromOfRow(int row) => row <= 0 ? null : TeaP2BjccParts.Built[row];

    internal static string Label(TeaP2BjccPart part) => part switch
    {
        TeaP2BjccPart.Chakrams => "Chakrams",
        TeaP2BjccPart.MissileCommand => "Missile Command",
        TeaP2BjccPart.Verdict => "Verdict",
        _ => "Super Jump",
    };
}
