using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopP2Constants;

namespace AnoMech.Scenarios.Top.P2OmegaMF;

// Limitless Synergy's rolls, each drawn whether or not a pin forces it, so a later start rolls as a whole run does.
// Party Synergy rolls its own, from a fork of its own, through its scenario's State.
public sealed class TopP2OmegaMFState
{
    public TopP2OmegaMFState(TopP2OmegaMFParts parts, Rng rng, SimParty party, TopP2OmegaMFStateOverrides overrides)
    {
        Parts = parts;

        var quarter = rng.Next(4);
        BladedanceQuarter = overrides.BladedanceQuarter ?? quarter;

        var twelfths = rng.Shuffle(Enumerable.Range(0, 12));
        CloneTwelfths = overrides.CloneTwelfths ?? (twelfths[0], twelfths[1], twelfths[2]);

        var membership = PerRole.All.Where(role => role.IsTank()).ToDictionary(role => role, _ => false);
        foreach (var (role, holds) in overrides.BladedanceTether.Resolve(party.PlayerRole))
            if (!role.IsTank()) membership[role] = holds;
        var holders = new RoleListBuilder { Size = 2, Membership = membership }.Build(rng, party);
        BladedanceHolders = overrides.BladedanceHolders ?? [holders[0], holders[1]];

        var farther = rng.NextBool();
        BeyondDefenseOnTheFarther = overrides.BeyondDefenseOnTheFarther ?? farther;

        var marked = rng.Shuffle(PerRole.All);
        MeteorTargets = overrides.MeteorTargets ?? marked.Take(3).ToList();
    }

    public TopP2OmegaMFParts Parts { get; }

    public TopP2OmegaMFPart StartsWith => Parts.First;
    public float StartsAt => TopP2OmegaMFParts.FightClock(StartsWith);

    public int BladedanceQuarter { get; }
    public (int Arrow, int Shield, int Meteor) CloneTwelfths { get; }

    // Omega-M's clone's tether starts on the first, Omega-F's clone's on the second.
    public IReadOnlyList<PartyRole> BladedanceHolders { get; }

    // Of the two players closest to the shield clone as it jumps, the nearer or the farther.
    public bool BeyondDefenseOnTheFarther { get; }

    public IReadOnlyList<PartyRole> MeteorTargets { get; }

    // Each clone's bearing from north, clockwise, in degrees.
    public float BladedanceMBearing => 45f + 90f * BladedanceQuarter;
    public float BladedanceFBearing => BladedanceMBearing + 180f;
    public float ArrowBearing => 30f * CloneTwelfths.Arrow;
    public float ShieldBearing => 30f * CloneTwelfths.Shield;
    public float MeteorBearing => 30f * CloneTwelfths.Meteor;

    public static Vector3 OnTheRing(float bearingDegrees, float radius = P2Geometry.ClonesStand)
    {
        var radians = bearingDegrees * MathF.PI / 180f;
        return new Vector3(radius * MathF.Sin(radians), 0f, -radius * MathF.Cos(radians));
    }

    // The run's two Omegas and Bladedance's tethers, which the strat reads; the scenario sets them.
    internal SimEnemy? OmegaM { get; set; }
    internal SimEnemy? OmegaF { get; set; }
    internal SimTether? TetherOfM { get; set; }
    internal SimTether? TetherOfF { get; set; }
}
