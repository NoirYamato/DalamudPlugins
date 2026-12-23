using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

public sealed class DsrP7ExaflaresEdgeSettingsWindow
{
    public DsrP7ExaflaresEdgeStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto"))
        {
            Overrides.FlamesOfAscalon = null;
            Overrides.SafeCorner = null;
        }
        if (SettingsGrid.Begin("##dsrp7exaflares"))
        {
            Overrides.FlamesOfAscalon = SettingsGrid.Radios("Sword:", "##dsrp7exaflaresascalon", Overrides.FlamesOfAscalon,
                [true, false], ["Flames (out)", "Ice (in)"]);
            Overrides.SafeCorner = SettingsGrid.Radios("Safe exaflare:", "##dsrp7exaflaressafe", Overrides.SafeCorner,
                [DsrP7Corner.Rear, DsrP7Corner.FrontLeft, DsrP7Corner.FrontRight], ["Rear", "Front left", "Front right"]);
            SettingsGrid.End();
        }
    }
}
