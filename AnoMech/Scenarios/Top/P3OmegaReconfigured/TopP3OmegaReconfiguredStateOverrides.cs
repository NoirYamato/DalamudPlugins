using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Top.P3HelloWorld;
using AnoMech.Scenarios.Top.P3Intermission;
using AnoMech.Scenarios.Top.P3Monitors;

namespace AnoMech.Scenarios.Top.P3OmegaReconfigured;

// Each part's rows as its own scenario had them, flat, so that settings sync, the summary and a kept setup read them as any
// scenario's. Automarkers is one row for both parts that place signs.
public sealed class TopP3OmegaReconfiguredStateOverrides
{
    public TopP3OmegaReconfiguredPart? StartFrom { get; set; }

    public Automarkers Automarkers { get; set; } = Automarkers.On;

    public FirstArms? FirstArms { get; set; }
    public PerRoleSetting<SniperDebuff> Debuff { get; set; } = new();

    public RotColour? DefamationColour { get; set; }
    public TowerSpots? Towers { get; set; }
    public bool? SameLayoutEverySet { get; set; }
    public PerRoleSetting<HelloWorldKit> Kit { get; set; } = new();

    public OmegaMonitor? OmegaMonitor { get; set; }
    public PerRoleSetting<bool> Monitor { get; set; } = new();
    public PerRoleSetting<MonitorSide> Side { get; set; } = new();

    // Headless runs pin both ends and the parts' rolls. Internal, so settings sync, the summary and a kept setup skip them.
    internal TopP3OmegaReconfiguredParts? Parts { get; set; }
    internal IReadOnlyList<PartyRole>? DebuffOrder { get; set; }
    internal IReadOnlyList<PartyRole>? KitOrder { get; set; }
    internal IReadOnlyList<Direction>? Layouts { get; set; }

    internal TopP3IntermissionStateOverrides Intermission => new()
    {
        FirstArms = FirstArms,
        Automarkers = Automarkers,
        Debuff = Debuff,
        DebuffOrder = DebuffOrder,
    };

    internal TopP3HelloWorldStateOverrides HelloWorld => new()
    {
        DefamationColour = DefamationColour,
        Towers = Towers,
        SameLayoutEverySet = SameLayoutEverySet,
        Kit = Kit,
        KitOrder = KitOrder,
        Layouts = Layouts,
    };

    internal TopP3MonitorsStateOverrides Monitors => new()
    {
        OmegaMonitor = OmegaMonitor,
        Automarkers = Automarkers,
        Monitor = Monitor,
        Side = Side,
    };

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        foreach (var part in new[] { Intermission.Validate(), HelloWorld.Validate(), Monitors.Validate() })
        foreach (var problem in part.Problems)
            conflicts.Add(problem);
        return conflicts;
    }
}
