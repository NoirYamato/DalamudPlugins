using System;
using System.Linq;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

public sealed class TeaP2BjccSettingsWindow
{
    public TeaP2BjccStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.Begin("##teabjcc"))
        {
            DrawStartFrom();
            SettingsGrid.End();
        }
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
            ImGui.SetTooltip("A later start puts both bosses and the party where that part begins (Super Jump: the Gavel line-up).");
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
