using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

public sealed class DsrP5DeathOfTheHeavensSettingsWindow
{
    public DsrP5DeathOfTheHeavensStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##dsrp5doth"))
        {
            Overrides.Darkscale = SettingsGrid.Directions("Darkscale lands:", "##dsrp5dothdarkscale", Overrides.Darkscale, Direction.Cardinal);
            Overrides.GuerriqueNearDarkscale = SettingsGrid.Radios("Guerrique lands:", "##dsrp5dothguerrique", Overrides.GuerriqueNearDarkscale,
                [false, true], ["Far side", "Darkscale's side"]);
            Overrides.Thordan = SettingsGrid.Directions("Thordan lands:", "##dsrp5doththordan", Overrides.Thordan, Direction.All);
            Overrides.EyeOffset = SettingsGrid.Radios("Eye:", "##dsrp5dotheye", Overrides.EyeOffset,
                [0, -1, 1], ["Across Thordan", "45° counterclockwise", "45° clockwise"]);
            SettingsGrid.PlayerRadios("Doom:", "##dsrp5dothdoom", Overrides.Doomed, PartyRole.MainTank,
                [true, false], ["Doom", "No Doom"]);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Darkscale = null;
        Overrides.GuerriqueNearDarkscale = null;
        Overrides.Thordan = null;
        Overrides.EyeOffset = null;
        Overrides.Doomed.Clear();
    }
}
