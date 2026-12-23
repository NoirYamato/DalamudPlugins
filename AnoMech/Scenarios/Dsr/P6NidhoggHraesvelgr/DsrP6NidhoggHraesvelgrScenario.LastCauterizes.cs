using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;
using Actions = AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Actions;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

// Both Cauterizes at once, side by side from the north, over the whole floor: a tank in front in each lane, and behind him
// those whose debuff that dragon's element cleanses. Boiling has turned to Pyretic by then, which burns at every action,
// and Freezing to Deep Freeze, which holds still. Then Touchdown from the middle and the south, and the enrage's bar.
public sealed partial class DsrP6NidhoggHraesvelgrScenario
{
    private const float DebuffsTurnFor = 30f;
    public const float LastDivesStart = 145.20f;
    public const float EnrageBarAt = 159.73f;

    // UNVERIFIED: how soon after it comes the first action burns, and how often a player who goes on does.
    private const float PyreticBurnsAfter = 0.3f;
    private const float PyreticBurnsEvery = 1f;
    // UNVERIFIED: that a step sets it off as an action does; it is said to come of every action.
    private const float StepCountsFrom = 0.1f;

    private sealed record UnderPyretic(Vector3 At, float BurnsFrom, int Burns, bool Swung);

    private readonly Dictionary<SimCharacter, UnderPyretic> underPyretic = [];

    private void ResetTheLastCauterizes() => underPyretic.Clear();

    private void TurnTheDebuffs(StatusLost lost)
    {
        if (lost.Reason != StatusLossReason.Expired || !lost.Holder.IsAlive()) return;
        if (lost.StatusId == P6StatusId.Boiling) lost.Holder.AddStatus(P6StatusId.Pyretic, DebuffsTurnFor).ShownSource = nidhogg?.GameObjectId;
        if (lost.StatusId == P6StatusId.Freezing) lost.Holder.AddStatus(P6StatusId.DeepFreeze, DebuffsTurnFor).ShownSource = hraesvelgr?.GameObjectId;
    }

    private void TheLastCauterizes()
    {
        var other = state.NidhoggDivesLast == DsrP6Side.West ? DsrP6Side.East : DsrP6Side.West;
        Flies(() => nidhogg, 143.99f, LastDivesStart, () => DiveStart(Lane(state.NidhoggDivesLast), DsrP6Half.North));
        Flies(() => hraesvelgr, 143.99f, LastDivesStart, () => DiveStart(Lane(other), DsrP6Half.North));
        clock.Add(146.50f, () =>
        {
            nidhogg?.Cast(Actions.NidhoggLastCauterize);
            hraesvelgr?.Cast(OathBroken ? Actions.ForswornLastCauterize : Actions.HraesvelgrLastCauterize);
        });
        clock.Add(151.47f, () => BothDragons(dragon => dragon.SetTargetable(false)));

        clock.Add(157.60f, () =>
        {
            nidhogg?.TeleportTo(new Placement(Vector3.Zero, 0f));
            hraesvelgr?.TeleportTo(new Placement(new Vector3(0f, 0f, P6Geometry.HraesvelgrLandsAt), MathF.PI));
            BothDragons(dragon => dragon.Cast(P6ActionId.Touchdown, animationLock: 0.9f));
        });
        clock.Add(158.49f, () =>
        {
            nidhogg?.CastFromHelper(Actions.TouchdownOfNidhogg);
            hraesvelgr?.CastFromHelper(OathBroken ? Actions.ForswornTouchdown : Actions.TouchdownOfHraesvelgr);
        });
        clock.Add(158.53f, () => BothDragons(dragon => dragon.SetTargetable(true)));
        clock.Add(EnrageBarAt, () => BothDragons(dragon => dragon.Cast(P6ActionId.RevengeOfTheHorde)));
    }

    // The first action under it burns half a player away, the second kills. A human's own input tells here, another
    // player's by where they stand.
    private void BurnWhoeverActsUnderPyretic(float elapsed)
    {
        foreach (var member in party.ActiveMembers())
        {
            if (!member.HasStatus(P6StatusId.Pyretic))
            {
                underPyretic.Remove(member);
                continue;
            }
            if (!underPyretic.TryGetValue(member, out var before))
                before = new UnderPyretic(member.Position, elapsed + PyreticBurnsAfter, 0, false);
            if (elapsed < before.BurnsFrom)
            {
                underPyretic[member] = before with { At = member.Position };
                continue;
            }
            var swings = !before.Swung && member is SimPlayer attacker && SwingsAtADragon(attacker);
            if (!swings && member is not SimPlayer { IsMoving: true } and not SimPlayer { Proxy.IsCasting: true }
                && Vector3.Distance(member.Position, before.At) <= StepCountsFrom) continue;
            underPyretic[member] = new UnderPyretic(member.Position, elapsed + PyreticBurnsEvery, before.Burns + 1, before.Swung || swings);
            if (before.Burns > 0) member.DieOfStatus(P6StatusId.Pyretic, "acted or moved twice under it");
            else world.Fail($"{DsrMistakes.Names([member])}: acted or moved under Pyretic; from Boiling's end until Hraesvelgr's Cauterize do nothing at all, auto-attack off too");
        }
    }

    // Auto-attack left on: once, as Pyretic lasts no longer than a weapon's delay before the dive, and only at a dragon in
    // reach.
    private bool SwingsAtADragon(SimPlayer player)
        => Natives.PlayerInput.IsAutoAttacking && new[] { nidhogg, hraesvelgr }.Any(dragon => dragon is { Dead: false, Targetable: true }
            && player.Position.FlatDistance(dragon.Position) <= AutoAttackHandler.ReachOf((JobId)player.ClassJob) + player.HitboxRadius + dragon.HitboxRadius);
}
