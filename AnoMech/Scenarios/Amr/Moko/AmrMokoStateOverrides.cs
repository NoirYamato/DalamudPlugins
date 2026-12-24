using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Moko;

public sealed class AmrMokoStateOverrides
{
    public AmrMokoPart? StartFrom { get; set; }

    public PartyRole? FleetingAt { get; set; }
    public AmrBlade? FleetingBlade { get; set; }
    public AmrCorner? FirstCorner { get; set; }
    public AmrDebuff? FirstDebuff { get; set; }
    public PerRoleSetting<AmrDebuff> Debuffs { get; set; } = new();

    public PerRoleSetting<AmrTwinPlace> Twins { get; set; } = new();
    public PerRoleSetting<AmrBlade> TwinBlades { get; set; } = new();
    public AmrEdge? FirstEdge { get; set; }
    public AmrClaws? FirstClaws { get; set; }
    public AmrEdge? SecondEdge { get; set; }
    public AmrClaws? SecondClaws { get; set; }

    public AmrCorner? BlueCorner { get; set; }
    public PerRoleSetting<AmrBlade> SoldierBlades { get; set; } = new();

    // Headless runs pin these here. Internal, so settings sync, the summary and a kept setup skip them.
    internal AmrMokoPart? Parts { get; set; }
    internal IReadOnlyList<AmrCut>? EveryTriple { get; set; }
    internal IReadOnlyList<AmrLine>? Upwells { get; set; }
    internal bool? ArchersMirrored { get; set; }

    internal AmrMokoPart Part => Parts ?? StartFromSetting.Of(StartFrom, AmrMokoParts.All);

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        foreach (var half in AmrMokoState.Halves)
        {
            foreach (var debuff in Enum.GetValues<AmrDebuff>())
                conflicts.AtMost(1, Of(half, Debuffs, debuff), debuff == AmrDebuff.Pyre ? "their half's Vengeful Pyre" : "their half's lone Vengeful Flame");
            foreach (var blade in AmrMokoState.SoldiersBlades)
                conflicts.AtMost(1, Of(half, SoldierBlades, blade), $"their half's {blade.ToString().ToLowerInvariant()} blade at Soldiers of Death");
        }
        foreach (var place in Enum.GetValues<AmrTwinPlace>())
            conflicts.AtMost(1, Twins.Held(PartySeats.Light, place), "the same shadow of the first Shadow-twin");
        return conflicts;
    }

    private static List<PartyRole> Of<T>(IReadOnlyList<PartyRole> half, PerRoleSetting<T> setting, T held) where T : struct, Enum
        => setting.Held(PartySeats.Light, held).Where(half.Contains).ToList();
}
