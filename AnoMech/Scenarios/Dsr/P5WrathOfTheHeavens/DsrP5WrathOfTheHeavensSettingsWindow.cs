using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;

public sealed class DsrP5WrathOfTheHeavensSettingsWindow
{
    public DsrP5WrathOfTheHeavensStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##dsrp5woth"))
        {
            Overrides.Vedrfolnir = SettingsGrid.Directions("Vedrfolnir:", "##dsrp5wothvedrfolnir", Overrides.Vedrfolnir, Direction.Cardinal);
            Overrides.GrinnauxNearVedrfolnir = SettingsGrid.Radios("Ser Grinnaux:", "##dsrp5wothgrinnaux", Overrides.GrinnauxNearVedrfolnir,
                [true, false], ["Vedrfolnir's side", "Across"]);
            Overrides.AltarFlareOn = SettingsGrid.Radios("Altar Flare chases:", "##dsrp5wothaltar", Overrides.AltarFlareOn,
                [WrathPick.IgnasseTether, WrathPick.VellguineTether, WrathPick.SkywardLeap], ["Ignasse's tether", "Vellguine's tether", "Blue marker"]);
            SettingsGrid.PlayerRadios("You get:", "##dsrp5wothpick", Overrides.Pick, PartyRole.MainTank,
                [WrathPick.IgnasseTether, WrathPick.VellguineTether, WrathPick.SkywardLeap, WrathPick.Thunderstruck, WrathPick.Cauterize, WrathPick.LiquidHeaven, WrathPick.Nothing],
                ["Ignasse's tether", "Vellguine's tether", "Blue marker", "Thunderstruck", "Cauterize marker", "Liquid Heaven", "Nothing"]);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Vedrfolnir = null;
        Overrides.GrinnauxNearVedrfolnir = null;
        Overrides.AltarFlareOn = null;
        Overrides.Pick.Clear();
    }
}
