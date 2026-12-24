using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amr.Moko.AmrMokoConstants;

namespace AnoMech.Scenarios.Amr.Moko;

public abstract partial class AmrMokoPartyFinderAi
{
    private const float BaitsNear = 12.2f, KeepsOffANearBait = 18.8f;
    private const float BaitsFar = 19.3f, KeepsOffAFarBait = 12.5f;
    private const float StepsBehindTheShadow = 3f;

    protected abstract Vector2 SafeWall(AmrTwins twins, PartyRole role);

    protected static bool IsTethered(AmrTwins twins, PartyRole role) => twins.Shadows.Any(twin => twin.On == role);

    private void ShadowTwin(AmrTwins twins, float clawsShow, float edgeShows, float jump, float secondCut)
    {
        moves.Move(clawsShow + 1.0f, () => Gathered(role => SafeWall(twins, role) * (IsTethered(twins, role) ? 16.5f : 14f)));
        moves.Move(edgeShows + 1.0f, () => Gathered(role => BeforeTheShadowsJump(twins, role)), jitter: 0f);
        TurnBots(jump - 2.4f, role => FacingForTheShadow(twins, role));
        TurnBots(jump - 0.5f, role => FacingForTheShadow(twins, role));
        Look(jump + 0.45f, jump + 1.7f, () => Gathered(role => IsTethered(twins, role) ? BehindTheirShadow(twins, role) : null));
        Look(jump + 2.45f, jump + 4.45f, () => Gathered(role => ClearOfTheSecondCut(twins, role, clawsReachIn: true)));
        Look(jump + 4.7f, secondCut - 0.1f, () => Gathered(role => ClearOfTheSecondCut(twins, role, clawsReachIn: false)));
    }

    private Vector2 BeforeTheShadowsJump(AmrTwins twins, PartyRole role) => SafeWall(twins, role) * (twins.Edge, IsTethered(twins, role)) switch
    {
        (AmrEdge.Near, false) => BaitsNear,
        (AmrEdge.Near, true) => KeepsOffANearBait,
        (AmrEdge.Far, false) => BaitsFar,
        _ => KeepsOffAFarBait,
    };

    private float? FacingForTheShadow(AmrTwins twins, PartyRole role) => !IsTethered(twins, role) ? null
        : Facing(SafeWall(twins, role) * (twins.Edge == AmrEdge.Near ? 1f : -1f));

    private Vector2? BehindTheirShadow(AmrTwins twins, PartyRole role)
        => state.Shadows.GetValueOrDefault(role) is { } shadow ? shadow.Position.Flat() - Way(shadow.Rotation) * StepsBehindTheShadow : null;

    private Vector2? ClearOfTheSecondCut(AmrTwins twins, PartyRole role, bool clawsReachIn)
    {
        var side = SafeWall(twins, role);
        var near = twins.Shadows.Where(twin => state.Shadows.ContainsKey(twin.On)).OrderByDescending(twin => Vector2.Dot(state.Shadows[twin.On].Position.Flat(), side)).ToList();
        if (near.Count == 0) return null;
        var shadow = state.Shadows[near[0].On].Placement();
        return Roomiest(shadow.Position.Flat(), 5f, 0.25f, 1.7f, spot => MathF.Min(RoomToTheWall(spot),
            MathF.Min(RoomBehindTheBlade(spot, shadow, near[0].SecondBlade), clawsReachIn ? RoomBetweenTheClaws(spot, twins.Claws) : 2f))) + Quarter(role) * 0.1f;
    }

    private static float RoomBetweenTheClaws(Vector2 spot, AmrClaws claws)
    {
        var claw = claws == AmrClaws.EastAndWest ? new Vector2(Geometry.ClawsStandOut, 0f) : new Vector2(0f, Geometry.ClawsStandOut);
        return MathF.Min(Vector2.Distance(spot, claw), Vector2.Distance(spot, -claw)) - Geometry.ClearoutReaches;
    }
}
