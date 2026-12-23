using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

public enum DsrP5Cardinal { North, East, South, West }

public enum DsrP5Compass { North, NorthEast, East, SouthEast, South, SouthWest, West, NorthWest }

// Where the eye opens: straight across from Thordan, or an eighth turn off that.
public enum DsrP5Eye { Across, Clockwise, Counterclockwise }

// Wrath's four markers and Liquid Heaven, which goes to one of those without any.
public enum DsrP5WrathJob { IgnasseTether, VellguineTether, SkywardLeap, Cauterize, LiquidHeaven, Nothing }

// Who takes the first Heavenly Heel's three Mights: its own tank under an invulnerability, or the other one.
public enum DsrP5TankPlan { Invulnerability, Swap }

public enum DsrP5MeteorLimitBreak { Caster, PhysicalRanged }

// The player's picks for the phase. A null roll stays random.
public sealed class DsrP5KingThordanStateOverrides
{
    // Where the run starts; null plays the whole phase from his arrival.
    public DsrP5KingThordanPart? StartFrom { get; set; }

    public DsrP5Cardinal? Vedrfolnir { get; set; }
    public bool? GrinnauxNearVedrfolnir { get; set; }

    public DsrP5Cardinal? Darkscale { get; set; }
    public bool? GuerriqueNearDarkscale { get; set; }
    public DsrP5Compass? Thordan { get; set; }
    public DsrP5Eye? Eye { get; set; }

    public DsrP5TankPlan TankPlan { get; set; } = DsrP5TankPlan.Invulnerability;
    public DsrP5MeteorLimitBreak MeteorLimitBreak { get; set; } = DsrP5MeteorLimitBreak.Caster;

    public PerRoleSetting<DsrP5WrathJob> WrathJob { get; set; } = new();
    public PerRoleSetting<bool> Thunderstruck { get; set; } = new();
    public PerRoleSetting<bool> AltarFlare { get; set; } = new();
    public PerRoleSetting<bool> Doomed { get; set; } = new();
    public PerRoleSetting<PlaystationMarker> Symbol { get; set; } = new();
    // 1 to 8, west to east.
    public PerRoleSetting<int> LinePlace { get; set; } = new();

    // Tests pin these. Internal, so settings sync, the summary and a kept setup skip them.
    internal (DsrP5KingThordanPart First, DsrP5KingThordanPart Last)? Parts { get; set; }
    internal DsrP5WrathOfTheHeavensState? WrathPin { get; set; }
    internal DsrP5DeathOfTheHeavensState? DeathPin { get; set; }

    // A headless run's player seat presses its own limit break, which a test then scripts.
    internal bool PlayerPressesItsOwnLimitBreaks { get; set; }

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (PerRole.SeatsActive) Between(conflicts);
        foreach (var seat in PerRole.SeatsActive ? PerRole.All : [PartyRole.MainTank]) Within(conflicts, seat);
        if (conflicts.Any) return conflicts;
        var (wrath, death) = CanDeal();
        if (!wrath) conflicts.Add("no Wrath of the Heavens gives every pick its job.");
        if (!death) conflicts.Add("no Death of the Heavens gives every pick its Doom, symbol and place.");
        return conflicts;
    }

    private (string Picks, bool Wrath, bool Death)? asked;

    // The settings ask on every frame they are drawn, and a deal that can't hold takes every draw it has to say so.
    private (bool Wrath, bool Death) CanDeal()
    {
        IPerRoleSetting[] settings = [WrathJob, Thunderstruck, AltarFlare, Doomed, Symbol, LinePlace];
        var picks = string.Join('|', settings.Select(setting => setting.Describe()));
        if (asked?.Picks != picks) asked = (picks, DsrP5Deal.CanDealWrath(this), DsrP5Deal.CanDealDeath(this));
        return (asked.Value.Wrath, asked.Value.Death);
    }

    private void Between(SettingsConflicts conflicts)
    {
        foreach (var (job, what) in JobNames)
            conflicts.AtMost(job == DsrP5WrathJob.Nothing ? 3 : 1, Wanting(WrathJob, job), what);
        conflicts.AtMost(2, Wanting(Thunderstruck, true), "Thunderstruck");
        conflicts.AtLeast(2, Wanting(Thunderstruck, false), 8, "Thunderstruck");
        conflicts.AtMost(1, Wanting(AltarFlare, true), "Altar Flare");
        conflicts.AtLeast(1, Wanting(AltarFlare, false), 8, "Altar Flare");
        conflicts.AtMost(4, Wanting(Doomed, true), "Doom");
        conflicts.AtLeast(4, Wanting(Doomed, false), 8, "Doom");
        foreach (var symbol in new[] { PlaystationMarker.Circle, PlaystationMarker.Triangle, PlaystationMarker.Square, PlaystationMarker.Cross })
            conflicts.AtMost(2, Wanting(Symbol, symbol), $"the {symbol.ToString().ToLowerInvariant()}");
        for (var place = 1; place <= 8; place++) conflicts.AtMost(1, Wanting(LinePlace, place), $"place {place} in the line");
    }

    private void Within(SettingsConflicts conflicts, PartyRole seat)
    {
        var who = PerRole.SeatsActive ? $"{SettingsGrid.RoleLabel(seat)}: " : "";
        var job = WrathJob.Effective(seat);
        var struck = Thunderstruck.Effective(seat);
        if (AltarFlare.Effective(seat) == true)
        {
            if (struck == true) conflicts.Add($"{who}Altar Flare never falls on a Thunderstruck player.");
            if (job is DsrP5WrathJob.LiquidHeaven or DsrP5WrathJob.Nothing)
                conflicts.Add($"{who}Altar Flare only falls on a tether, the blue marker or the Cauterize marker.");
        }
        if (job == DsrP5WrathJob.LiquidHeaven && struck == true) conflicts.Add($"{who}Liquid Heaven never falls on a Thunderstruck player.");
        var doomed = Doomed.Effective(seat);
        var symbol = Symbol.Effective(seat);
        if (symbol == PlaystationMarker.Circle && doomed == false) conflicts.Add($"{who}only Dooms get a circle.");
        if (symbol == PlaystationMarker.Cross && doomed == true) conflicts.Add($"{who}a Doom never gets a cross.");
        if (symbol is PlaystationMarker.Triangle or PlaystationMarker.Square && doomed == true && LinePlace.Effective(seat) is 1 or 8)
            conflicts.Add($"{who}a Doom at the end of the line gets a circle.");
    }

    private static List<PartyRole> Wanting<T>(PerRoleSetting<T> setting, T wanted) where T : struct
        => PerRole.All.Where(seat => setting[seat] is { } value && value.Equals(wanted)).ToList();

    private static readonly (DsrP5WrathJob Job, string What)[] JobNames =
    [
        (DsrP5WrathJob.IgnasseTether, "Ser Ignasse's tether"), (DsrP5WrathJob.VellguineTether, "Ser Vellguine's tether"),
        (DsrP5WrathJob.SkywardLeap, "the blue marker"), (DsrP5WrathJob.Cauterize, "the Cauterize marker"),
        (DsrP5WrathJob.LiquidHeaven, "Liquid Heaven"), (DsrP5WrathJob.Nothing, "nothing in Wrath"),
    ];
}
