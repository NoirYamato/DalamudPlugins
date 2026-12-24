using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Shishio;

public sealed class AmrShishioSettingsWindow
{
    private static readonly string[] PartLabels =
        ["The pull", "First clouds", "Noble Pursuit", "First thralls", "First lines", "Second wail", "Ghosts", "Last clouds", "Last lines"];
    private static readonly string[] BreathLabels = ["One", "Two", "Three"];
    private static readonly string[] WailLabels = ["Spread", "Stack"];
    private static readonly string[] VortexLabels = ["Out", "In"];
    private static readonly string[] PursuitLabels = ["Auto", "East, then up", "East, then across", "West, then up", "West, then across"];
    private static readonly string[] StackLabels = Array.ConvertAll(AmrShishioState.StackGoesOn, role => SettingsGrid.RoleLabel(role, PartySeats.Light));

    public AmrShishioStateOverrides Overrides { get; } = new();

    private const string StartFromTip = "The pull plays the whole fight. A later start puts Shishio in the middle and the party on its spots for that part.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AmrShishioParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##amrshishio"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##amrshishiostart", Overrides.StartFrom, AmrShishioParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Clouds");
            Overrides.FirstClouds = SettingsGrid.Radios("First clouds:", "##amrshishioclouds1", Overrides.FirstClouds, Enum.GetValues<AmrBreaths>(), BreathLabels,
                "How many breaths he takes, so how many lines come and how far the clouds blast.");
            Overrides.LastClouds = SettingsGrid.Radios("Last clouds:", "##amrshishioclouds2", Overrides.LastClouds, Enum.GetValues<AmrBreaths>(), BreathLabels,
                "The same before the last lines; never as many as the first time.");
            Overrides.LastLines = SettingsGrid.Radios("Last lines:", "##amrshishiolines", Overrides.LastLines, [AmrBreaths.Two, AmrBreaths.Three], ["Two", "Three"],
                "His breaths before the last Cloud to Cloud, so how wide its lines are. The first one always takes one.");
            SettingsGrid.Section("Rolls");
            Overrides.NoblePursuit = SettingsGrid.Combo("Noble Pursuit:", "##amrshishiopursuit", Overrides.NoblePursuit, PursuitLabels,
                "Where he turns at the south wall, and whether he then runs up that side or across the room first.");
            Overrides.StackOn = SettingsGrid.Radios("Stack on:", "##amrshishiostack", Overrides.StackOn, AmrShishioState.StackGoesOn, StackLabels,
                "Who holds a stack beside the healer, at every wail.");
            Overrides.FirstWail = SettingsGrid.Radios("First wail:", "##amrshishiowail1", Overrides.FirstWail, Enum.GetValues<AmrWail>(), WailLabels, "Which goes off first.");
            Overrides.Thralls = SettingsGrid.Radios("Thralls:", "##amrshishiothralls", Overrides.Thralls, Enum.GetValues<AmrThralls>(),
                ["Cardinals", "Corners"], "Where the first four stand; the second four stand at the others.");
            Overrides.SecondWail = SettingsGrid.Radios("Second wail:", "##amrshishiowail2", Overrides.SecondWail, Enum.GetValues<AmrWail>(), WailLabels, "Which goes off first.");
            Overrides.SecondVortex = SettingsGrid.Radios("With it, go:", "##amrshishiovortex2", Overrides.SecondVortex, Enum.GetValues<AmrVortex>(), VortexLabels,
                "Where to be first: out for the Eye, in for the Vortex.");
            Overrides.LastWail = SettingsGrid.Radios("Last wail:", "##amrshishiowail3", Overrides.LastWail, Enum.GetValues<AmrWail>(), WailLabels, "Which goes off first.");
            Overrides.LastVortex = SettingsGrid.Radios("With it, go:", "##amrshishiovortex3", Overrides.LastVortex, Enum.GetValues<AmrVortex>(), VortexLabels,
                "Where to be first: out for the Eye, in for the Vortex.");
            SettingsGrid.Section("Yours");
            SettingsGrid.PlayerRadios("after the ghosts:", "##amrshishiosouls", Overrides.Souls, PartyRole.MainTank, Enum.GetValues<AmrSouls>(), ["Tower", "Aura"],
                "Whether you soak a tower or are marked with Stygian Aura.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void Reset()
    {
        Overrides.FirstClouds = Overrides.LastClouds = Overrides.LastLines = null;
        Overrides.NoblePursuit = null;
        Overrides.StackOn = null;
        Overrides.FirstWail = Overrides.SecondWail = Overrides.LastWail = null;
        Overrides.Thralls = null;
        Overrides.SecondVortex = Overrides.LastVortex = null;
        Overrides.Souls.Mine = null;
    }
}
