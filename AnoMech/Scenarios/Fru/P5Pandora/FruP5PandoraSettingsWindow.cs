using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P5Pandora;

public sealed class FruP5PandoraSettingsWindow
{
    private static readonly string[] PartLabels =
        ["The pull", "Paradise Regained", "Polarizing Strikes", "Pandora's Box", "Second cycle", "Third cycle"];
    private static readonly string[] Pockets = ["S", "N", "E", "W"];
    private static readonly PartyRole[] Tanks = [PartyRole.MainTank, PartyRole.OffTank];
    private static readonly PartyRole[] Melee = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];

    public FruP5PandoraStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "The pull plays the whole phase from Pandora turning targetable. A later start puts Pandora in the middle, the "
        + "party on its spots and the limit break gauge where the fight has it by then.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, FruP5PandoraParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) ResetAll();
        if (!SettingsGrid.Begin("##frup5pandora")) return;
        Overrides.StartFrom = StartFromSetting.Row("##frup5start", Overrides.StartFrom, FruP5PandoraParts.All, PartLabels, StartFromTip);
        SettingsGrid.Section("Fulgent Blade");
        DrawPocket();
        Overrides.Mirrored = SettingsGrid.Either("Mirrored:", "##frup5mirror", Overrides.Mirrored, "Yes", "No",
            "Whether the exalines' pattern is mirrored, in every cycle.");
        SettingsGrid.Section("Paradise Regained");
        Overrides.DarkFirst = SettingsGrid.Either("First wing:", "##frup5wing", Overrides.DarkFirst, "Dark", "Light",
            "The first wing, in both cycles: a dark one's buster goes to the nearest player, a light one's to the farthest.");
        Overrides.EastSecond = SettingsGrid.Either("Second tower:", "##frup5tower", Overrides.EastSecond, "East", "West",
            "The side the second tower stands on, taking the first tower as south, in both cycles.");
        SettingsGrid.Section("Limit breaks");
        Overrides.BoxTank = SettingsGrid.Seat("Pandora's Box:", "##frup5box", Overrides.BoxTank, Tanks,
            "The tank who presses limit break 3 on the D of \"Pandora's Box\". Auto: by job, warrior, dark knight, "
            + "paladin, then gunbreaker.");
        Overrides.LastLimitBreak = SettingsGrid.Seat("Paradise Lost:", "##frup5lost", Overrides.LastLimitBreak, Melee,
            "The melee who presses limit break 3 on Pandora as soon as Paradise Lost's bar fills the gauge. Auto: M1.");
        SettingsGrid.End();
    }

    private void ResetAll()
    {
        Overrides.PocketIndex = null;
        Overrides.Mirrored = null;
        Overrides.DarkFirst = null;
        Overrides.EastSecond = null;
        Overrides.BoxTank = null;
        Overrides.LastLimitBreak = null;
    }

    private void DrawPocket()
    {
        SettingsGrid.Row("Starting pocket:");
        if (SettingsGrid.Option("Auto##frup5pocket", Overrides.PocketIndex == null)) Overrides.PocketIndex = null;
        SettingsGrid.Tip("Where the exalines' safe path starts, in every cycle.");
        for (var i = 0; i < Pockets.Length; i++)
        {
            if (SettingsGrid.Option($"{Pockets[i]}##frup5pocket", Overrides.PocketIndex == i)) Overrides.PocketIndex = i;
        }
    }
}
