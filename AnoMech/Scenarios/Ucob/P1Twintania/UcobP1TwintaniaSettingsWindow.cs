using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Ucob.P1Twintania;

public sealed class UcobP1TwintaniaSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "First neurolink", "Second neurolink"];

    public UcobP1TwintaniaStateOverrides Overrides { get; } = new();

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UcobP1TwintaniaParts.All, PartLabels);

    public void Draw()
    {
        if (ImGui.Button("Auto")) Overrides.FirstFireballOut = null;

        if (!SettingsGrid.Begin("##ucobp1twintania")) return;
        Overrides.StartFrom = StartFromSetting.Row("##ucobp1start", Overrides.StartFrom, UcobP1TwintaniaParts.All, PartLabels,
            "The pull plays the whole phase. A later start puts Twintania, her neurolinks, the party and their debuffs where the phase so far leaves them.");
        SettingsGrid.FightOnlyNote();
        SettingsGrid.Row("First Fireball out:");
        var outHealer = Overrides.FirstFireballOut ?? PartyRole.RegenHealer;
        if (ImGui.RadioButton("H1##ucobp1fireballout", outHealer == PartyRole.RegenHealer)) Overrides.FirstFireballOut = PartyRole.RegenHealer;
        ImGui.SameLine();
        if (ImGui.RadioButton("H2##ucobp1fireballout", outHealer == PartyRole.ShieldHealer)) Overrides.FirstFireballOut = PartyRole.ShieldHealer;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("The healer who stays out of the first Fireball's stack, which five share.");
        SettingsGrid.End();
    }
}
