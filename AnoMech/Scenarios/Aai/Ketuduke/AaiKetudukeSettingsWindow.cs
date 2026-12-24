using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Aai.Ketuduke;

public sealed class AaiKetudukeSettingsWindow
{
    private static readonly string[] PartLabels =
        ["The pull", "Blowing Bubbles", "First Twintides", "The snakes", "Angry Seas", "Fluke Typhoon", "Last crystals", "Last Twintides"];
    private static readonly string[] PairLabels = ["Supports", "DPS"];
    private static readonly string[] HydroLabels = ["Stacks", "Spreads"];
    private static readonly string[] TideLabels = ["Out, then in", "In, then out"];
    private static readonly string[] NetLabels = ["Bubble", "Bind"];

    private static readonly AaiPair[] Pairs = Enum.GetValues<AaiPair>();
    private static readonly AaiHydro[] Hydros = Enum.GetValues<AaiHydro>();
    private static readonly AaiTides[] Tides = Enum.GetValues<AaiTides>();

    public AaiKetudukeStateOverrides Overrides { get; } = new();

    private const string StartFromTip = "The pull plays the whole fight. A later start puts him in the middle just before that mechanic.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AaiKetudukeParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##aaiketuduke"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##aaiketstart", Overrides.StartFrom, AaiKetudukeParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Rolls");
            Overrides.FirstBubbled = SettingsGrid.Radios("First bubbles:", "##aaiketbubbles", Overrides.FirstBubbled, Pairs, PairLabels,
                "First Fluke Gale: who is in a bubble. The other two are bound, and the last Fluke Gale has it the other way round.");
            Overrides.FirstHydro = SettingsGrid.Radios("First crystals:", "##aaikethydro", Overrides.FirstHydro, Hydros, HydroLabels,
                "First Fluke Gale: what goes off with the crystals. The last Fluke Gale brings the other.");
            Overrides.BlowingBubblesFirst = SettingsGrid.Radios("Blowing Bubbles:", "##aaiketblowing", Overrides.BlowingBubblesFirst, Hydros, HydroLabels,
                "Which goes off first among the bubbles.");
            Overrides.Blowers = SettingsGrid.Radios("Bubbles turn:", "##aaiketblowers", Overrides.Blowers, Enum.GetValues<AaiBlowers>(),
                ["Clockwise", "Counter-clockwise"], "Blowing Bubbles: which way round the room the clear floor goes.");
            Overrides.FirstTides = SettingsGrid.Radios("First Twintides:", "##aaikettides1", Overrides.FirstTides, Tides, TideLabels,
                "Out, then in: the circle goes off first.");
            Overrides.SnakeCrystals = SettingsGrid.Radios("Snake crystals:", "##aaiketsnakes", Overrides.SnakeCrystals, Enum.GetValues<AaiSnakeCrystals>(),
                ["East and west", "Corners", "North and south"], "The floor the crystals leave clear for the spreads.");
            Overrides.AngrySeasFirst = SettingsGrid.Radios("Angry Seas:", "##aaiketseas", Overrides.AngrySeasFirst, Hydros, HydroLabels,
                "Which goes off right after the push.");
            Overrides.Orbs = SettingsGrid.Radios("Orbs:", "##aaiketorbs", Overrides.Orbs, Enum.GetValues<AaiSide>(), ["West", "East"],
                "Fluke Typhoon: the side the four orbs stand on.");
            Overrides.LastTides = SettingsGrid.Radios("Last Twintides:", "##aaikettides2", Overrides.LastTides, Tides, TideLabels,
                "Unless picked, the last one goes the other way round from the first.");
            SettingsGrid.Section("Yours");
            SettingsGrid.PlayerRadios("debuff at the snakes:", "##aaiketnet", Overrides.SnakeNets, PartyRole.MainTank, Enum.GetValues<AaiNet>(), NetLabels,
                "A bubble takes a snake on the floor, a bind one in a bubble.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void Reset()
    {
        Overrides.FirstBubbled = null;
        Overrides.FirstHydro = Overrides.BlowingBubblesFirst = Overrides.AngrySeasFirst = null;
        Overrides.Blowers = null;
        Overrides.FirstTides = Overrides.LastTides = null;
        Overrides.SnakeCrystals = null;
        Overrides.Orbs = null;
        Overrides.SnakeNets.Mine = null;
    }
}
