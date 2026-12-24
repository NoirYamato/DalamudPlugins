using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Moko;

public sealed class AmrMokoSettingsWindow
{
    private static readonly string[] PartLabels = ["The pull", "Scarlet", "First twins", "Azure", "Soldiers of Death"];
    private static readonly string[] BladeLabels = ["Front", "Right", "Left"];
    private static readonly string[] SecondBladeLabels = ["Right", "Back", "Left"];
    private static readonly string[] SoldierBladeLabels = ["Right", "Left"];
    private static readonly string[] CornerLabels = ["Auto", "North-west", "North-east", "South-west", "South-east"];
    private static readonly string[] EdgeLabels = ["Near", "Far"];
    private static readonly string[] ClawsLabels = ["East and west", "North and south"];
    private static readonly string[] TwinLabels = ["First, west", "First, east", "Second, west", "Second, east"];

    private static readonly IReadOnlyList<PartyRole> Seats = PartySeats.Light.Roles;
    private static readonly string[] SeatLabels = [.. Seats.Select(role => SettingsGrid.RoleLabel(role, PartySeats.Light))];
    private static readonly AmrEdge[] Edges = Enum.GetValues<AmrEdge>();
    private static readonly AmrClaws[] Claws = Enum.GetValues<AmrClaws>();

    public AmrMokoStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "The pull plays the whole fight. A later start puts him in the middle just before Scarlet Auspice, the first Shadow-twin, "
        + "Azure Auspice or Soldiers of Death.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        AmrMokoParts.All, PartLabels, StartFromTip);

    public void Draw()
    {
        if (SettingsGrid.Reset()) Reset();
        if (SettingsGrid.Begin("##amrmoko"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##amrmokostart", Overrides.StartFrom, AmrMokoParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Scarlet");
            Overrides.FleetingAt = SettingsGrid.Radios("Fleeting on:", "##amrmokofleeton", Overrides.FleetingAt, Seats, SeatLabels,
                "Whom Fleeting Iai-giri tethers.");
            Overrides.FleetingBlade = SettingsGrid.Radios("Fleeting blade:", "##amrmokofleet", Overrides.FleetingBlade, AmrMokoState.FleetingsBlades, BladeLabels,
                "The blade over his head for it.");
            Overrides.FirstCorner = SettingsGrid.Combo("First corner:", "##amrmokocorner", Overrides.FirstCorner, CornerLabels,
                "The corner the first two Explosions leave. The second is the one straight across, north to south.");
            Overrides.FirstDebuff = SettingsGrid.Radios("First debuffs:", "##amrmokodebuff", Overrides.FirstDebuff, [AmrDebuff.Pyre, AmrDebuff.Flame],
                ["Stacks", "Spreads"], "Which of the two goes off with the first pair of Explosions.");
            SettingsGrid.PlayerRadios("debuff:", "##amrmokoyours", Overrides.Debuffs, PartyRole.MainTank, [AmrDebuff.Pyre, AmrDebuff.Flame],
                ["Stack and spread", "Spread only"], "One of tank and healer and one of the DPS have the stack.");
            SettingsGrid.Section("Shadow-twin");
            Overrides.FirstEdge = SettingsGrid.Radios("First edge:", "##amrmokoedge1", Overrides.FirstEdge, Edges, EdgeLabels,
                "First set: whether the baits are the two nearest to him or the two farthest.");
            Overrides.FirstClaws = SettingsGrid.Radios("First claws:", "##amrmokoclaws1", Overrides.FirstClaws, Claws, ClawsLabels,
                "First set: the two walls Clearout reaches in from.");
            Overrides.SecondEdge = SettingsGrid.Radios("Second edge:", "##amrmokoedge2", Overrides.SecondEdge, Edges, EdgeLabels,
                "Second set: whether the baits are the two nearest to him or the two farthest.");
            Overrides.SecondClaws = SettingsGrid.Radios("Second claws:", "##amrmokoclaws2", Overrides.SecondClaws, Claws, ClawsLabels,
                "Second set: the two walls Clearout reaches in from.");
            SettingsGrid.PlayerRadios("shadow:", "##amrmokotwin", Overrides.Twins, PartyRole.MainTank, Enum.GetValues<AmrTwinPlace>(), TwinLabels,
                "The set that tethers you, and where your shadow stands.");
            SettingsGrid.PlayerRadios("shadow's second blade:", "##amrmokoblade", Overrides.TwinBlades, PartyRole.MainTank, AmrMokoState.TwinsSecondBlades,
                SecondBladeLabels, "Its first is always in front.");
            SettingsGrid.Section("Soldiers of Death");
            Overrides.BlueCorner = SettingsGrid.Combo("Blue circle:", "##amrmokoblue", Overrides.BlueCorner, CornerLabels, "The corner the blue archer shoots at.");
            SettingsGrid.PlayerRadios("shadow's second blade:", "##amrmokosoldier", Overrides.SoldierBlades, PartyRole.MainTank, AmrMokoState.SoldiersBlades,
                SoldierBladeLabels, "Of tank and healer one has it right and one left, and so do the DPS.");
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void Reset()
    {
        Overrides.FleetingAt = null;
        Overrides.FleetingBlade = null;
        Overrides.FirstCorner = Overrides.BlueCorner = null;
        Overrides.FirstDebuff = null;
        Overrides.Debuffs.Mine = null;
        Overrides.FirstEdge = Overrides.SecondEdge = null;
        Overrides.FirstClaws = Overrides.SecondClaws = null;
        Overrides.Twins.Mine = null;
        Overrides.TwinBlades.Mine = Overrides.SoldierBlades.Mine = null;
    }
}
