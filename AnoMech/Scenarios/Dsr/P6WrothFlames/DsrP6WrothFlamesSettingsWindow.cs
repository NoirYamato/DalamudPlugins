using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P6WrothFlames;

public sealed class DsrP6WrothFlamesSettingsWindow
{
    public DsrP6WrothFlamesStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##dsrp6wroth"))
        {
            Overrides.SecondWave = SettingsGrid.Directions("Second orbs:", "##dsrp6wrothorbs", Overrides.SecondWave, Direction.Intercardinal);
            Overrides.HotWing = SettingsGrid.Radios("Nidhogg:", "##dsrp6wrothnidhogg", Overrides.HotWing,
                [false, true], ["Hot Tail", "Hot Wing"]);
            Overrides.CauterizeFromNorth = SettingsGrid.Radios("Hraesvelgr from:", "##dsrp6wrothhraes", Overrides.CauterizeFromNorth,
                [true, false], ["North", "South"]);
            Overrides.CauterizeLane = SettingsGrid.Radios("Cauterize lane:", "##dsrp6wrothlane", Overrides.CauterizeLane,
                [-1, 0, 1], ["West", "Centre", "East"]);
            Overrides.Atonement = SettingsGrid.Radios("Atonement on:", "##dsrp6wrothatonement", Overrides.Atonement,
                [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps], ["M1", "M2", "R", "C"]);
            SettingsGrid.PlayerRadios("Flames:", "##dsrp6wrothflame", Overrides.Flame, PartyRole.MainTank,
                [WrothFlame.Spreading, WrothFlame.Entangled, WrothFlame.None], ["Spreading", "Entangled", "None"]);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.SecondWave = null;
        Overrides.HotWing = null;
        Overrides.CauterizeFromNorth = null;
        Overrides.CauterizeLane = null;
        Overrides.Atonement = null;
        Overrides.Flame.Clear();
    }
}
