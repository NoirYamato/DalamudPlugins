using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// One run's rolls, and what the strat reads of the run as it plays.
public sealed class DsrP5KingThordanState
{
    // Where the run starts (Start from), and when that is on the phase's clock.
    public DsrP5KingThordanPart StartsWith { get; }
    public float StartsAt => DsrP5KingThordanParts.FightClock(StartsWith);

    // The last part played, short of the end only in a test.
    internal DsrP5KingThordanPart EndsWith { get; }

    public DsrP5WrathOfTheHeavensState Wrath { get; }
    public DsrP5DeathOfTheHeavensState Death { get; }

    // Death of the Heavens' line, west to east.
    public IReadOnlyList<PartyRole> Line { get; }

    public DsrP5TankPlan TankPlan { get; }
    public DsrP5MeteorLimitBreak MeteorLimitBreak { get; }

    internal bool PlayerPressesItsOwnLimitBreaks { get; }
    internal TopP6LimitBreaks? LimitBreaks { get; set; }
    internal UmadBoss? King { get; set; }

    // The eight circles by compass point, null once destroyed.
    internal SimEnemy?[] Meteors { get; } = new SimEnemy?[8];

    // On the phase's clock, null until he is back from the meteors.
    internal float? ReturnedAt { get; set; }

    // Where Wings of Salvation's circles lie, and each player's symbol once they are out.
    internal IReadOnlyList<Vector3> Wings { get; set; } = [];
    internal IReadOnlyDictionary<PartyRole, PlaystationMarker> Symbols { get; set; } = new Dictionary<PartyRole, PlaystationMarker>();

    public DsrP5KingThordanState(SimWorld world, DsrP5KingThordanStateOverrides overrides)
    {
        StartsWith = overrides.Parts?.First ?? StartFromSetting.Of(overrides.StartFrom, DsrP5KingThordanParts.All);
        EndsWith = overrides.Parts?.Last ?? DsrP5KingThordanPart.SecondBusters;
        TankPlan = overrides.TankPlan;
        MeteorLimitBreak = overrides.MeteorLimitBreak;
        PlayerPressesItsOwnLimitBreaks = overrides.PlayerPressesItsOwnLimitBreaks;

        var player = world.Party.PlayerRole;
        Line = DsrP5Deal.Line(player, overrides);
        Wrath = overrides.WrathPin ?? DsrP5Deal.Wrath(world.Rng.Fork("dsr-p5-wrath"), player, overrides, out _);
        Death = overrides.DeathPin ?? DsrP5Deal.Death(world.Rng.Fork("dsr-p5-death"), player, overrides, Line, out _);
    }

    internal bool Plays(DsrP5KingThordanPart part) => part >= StartsWith && part <= EndsWith;
}
