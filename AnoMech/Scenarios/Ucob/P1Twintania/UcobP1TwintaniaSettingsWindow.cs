using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ucob.P1Twintania;

public sealed class UcobP1TwintaniaSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "First neurolink", "Second neurolink"];

    public UcobP1TwintaniaStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "The pull plays the whole phase. A later start puts Twintania, her neurolinks, the party and their debuffs where the phase so far leaves them.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, UcobP1TwintaniaParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Overrides.FirstFireballOut = null;

        if (!SettingsGrid.Begin("##ucobp1twintania")) return;
        Overrides.StartFrom = StartFromSetting.Row("##ucobp1start", Overrides.StartFrom, UcobP1TwintaniaParts.All, PartLabels, StartFromTip);
        SettingsGrid.FightOnlyNote();
        SettingsGrid.Row("First Fireball out:");
        var outHealer = Overrides.FirstFireballOut ?? PartyRole.RegenHealer;
        if (SettingsGrid.Option("H1##ucobp1fireballout", outHealer == PartyRole.RegenHealer)) Overrides.FirstFireballOut = PartyRole.RegenHealer;
        if (SettingsGrid.Option("H2##ucobp1fireballout", outHealer == PartyRole.ShieldHealer)) Overrides.FirstFireballOut = PartyRole.ShieldHealer;
        SettingsGrid.Tip("The healer who stays out of the first Fireball's stack, which five share.");
        SettingsGrid.End();
    }
}
