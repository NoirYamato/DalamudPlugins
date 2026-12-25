using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

// The balloons, the marches, the presents and the fireworks.
public sealed partial class AaiStaticeScenario
{
    // -- Surprise Balloon --

    // Bearing and facing of the four needles that go off one after another, as the west balloon bursts first.
    private static readonly Placement[] Needles =
    [
        new(new Vector3(16.2f, 0f, -11.8f), Geometry.Facing(245f)), new(new Vector3(6.2f, 0f, -19.0f), Geometry.Facing(197f)),
        new(new Vector3(-6.2f, 0f, -19.0f), Geometry.Facing(163f)), new(new Vector3(-16.2f, 0f, -11.8f), Geometry.Facing(115f)),
    ];

    private static Placement Mirrored(Placement of) => new(of.Position with { X = -of.Position.X }, -of.Rotation);

    private void SurpriseBalloon(float bar, float comes, IReadOnlyList<float> needles, IReadOnlyList<float> pops)
    {
        const float fromBarToPop = 2.3f, fromBarToNeedle = 1.5f;
        Bar(bar, ActionId.SurpriseBalloon);
        float[] sides = state.WestPopsFirst ? [-1f, 1f] : [1f, -1f];
        for (var which = 0; which < pops.Count; which++)
        {
            var stands = new Placement(new Vector3(sides[which] * Geometry.BalloonsStandOut, 0f, 0f), Geometry.South);
            SimEventObject? balloon = null;
            clock.Add(comes, () => balloon = SpawnProp(EObjId.Balloon, stands));
            clock.Add(pops[which], () => statice?.CastFromHelper(AaiStaticeActions.Pop, at: stands));
            clock.Add(pops[which] + fromBarToPop, () => balloon?.FadeAway());
        }
        for (var which = 0; which < needles.Count; which++)
        {
            var stands = state.WestPopsFirst ? Needles[which] : Mirrored(Needles[which]);
            SimEnemy? needle = null;
            clock.Add(needles[which] - StandsThereBefore, () => needle = Bring(BNpcBaseId.Needle, BNpcNameId.Needle, stands));
            clock.Add(needles[which], () => needle?.Cast(AaiStaticeActions.SurpriseNeedle));
            clock.Add(needles[which] + fromBarToNeedle + GoesAfter, () => needle?.FadeOut());
        }
    }

    // -- Beguiling Glitter --

    private const float MarchTakes = 2.03f;
    private const float MarksReadyBefore = 1.2f;

    private static (ushort Status, ushort Param, float Turn) Of(AaiMarch march) => march switch
    {
        // UNVERIFIED: the first one's param.
        AaiMarch.Forward => (StatusId.ForwardMarch, 1, 0f),
        AaiMarch.Back => (StatusId.AboutFace, 2, MathF.PI),
        AaiMarch.Left => (StatusId.LeftFace, 4, MathF.PI / 2f),
        _ => (StatusId.RightFace, 8, -MathF.PI / 2f),
    };

    // How far a march turns from the way its holder faces.
    internal static float TurnOf(AaiMarch march) => Of(march).Turn;

    private void BeguilingGlitter(float bar, float statuses, IReadOnlyList<(PartyRole Role, AaiMarch March, float SetsOff)> marches)
    {
        Bar(bar, ActionId.BeguilingGlitter);
        foreach (var (role, march, setsOff) in marches)
        {
            var (status, param, turn) = Of(march);
            ForcedMarch? walk = null;
            clock.Add(statuses, () => world.Party.Living(role)?.AddStatus(status, setsOff - statuses));
            clock.Add(setsOff - MarksReadyBefore, () => walk = world.Party.Living(role) is { } member ? ForcedMarch.Ready(world, member) : null);
            clock.Add(setsOff, () =>
            {
                if (world.Party.Living(role) is not { } member) return;
                member.AddStatus(StatusId.ForcedMarch, MarchTakes, param);
                walk?.SetOff(member.Rotation + turn, Geometry.MarchIsLong, MarchTakes, () => member.HasStatus(StatusId.ForcedMarch));
            });
            clock.Add(setsOff + MarchTakes, () => walk?.End());
        }
    }

    // -- Present Box --

    private static readonly Vector2[] StaffSpots = [Geometry.At(0f, Geometry.StaffsStandOut), Geometry.At(90f, Geometry.StaffsStandOut),
        Geometry.At(180f, Geometry.StaffsStandOut), Geometry.At(270f, Geometry.StaffsStandOut)];

    private const float FromTheBarToThePresents = 3.95f;
    private const float FromTheBarToTheRings = 11f;
    private const float ChasesAt = 2.1f, Touches = 2f, LooksAtItsPlayerEvery = 0.1f;
    // UNVERIFIED: how long after the rings a missile and a claw still go after their players.
    private const float ChasesOnAfterTheRings = 1f;

    private void PresentBox(float bar, float tethers, float rings, float setOff, bool chasers)
    {
        var staffs = new List<SimEnemy?>();
        Bar(bar, ActionId.PresentBox);
        clock.Add(bar + FromTheBarToThePresents, () => staffs.AddRange(StaffSpots.Select(spot => Bring(BNpcBaseId.Staff, BNpcNameId.Staff, new Placement(spot.OnTheFloor(), Geometry.South)))));
        clock.Add(rings, () =>
        {
            // UNVERIFIED: that it is the healer all four turn to.
            var facing = world.Party.FirstLiving(TheHealerFirst);
            foreach (var staff in staffs)
            {
                staff?.Face(facing);
                staff?.Cast(AaiStaticeActions.FaerieRing);
            }
        });
        clock.Add(rings + FromTheBarToTheRings + GoesAfter, () => staffs.ForEach(staff => staff?.FadeOut()));
        if (!chasers) return;
        foreach (var chase in state.Chases) ChaseAPlayer(chase, bar + FromTheBarToThePresents, tethers, setOff, until: rings + FromTheBarToTheRings + ChasesOnAfterTheRings);
    }

    private void ChaseAPlayer(AaiChase chase, float comes, float tethered, float setsOff, float until)
    {
        SimEnemy? chaser = null;
        SimTether? link = null;
        var touched = false;
        clock.Add(comes, () => chaser = chase.With == AaiChaser.Missile
            ? Bring(BNpcBaseId.Missile, BNpcNameId.Missile, InwardFrom(chase))
            : Bring(BNpcBaseId.Claw, BNpcNameId.Claw, InwardFrom(chase)));
        clock.Add(tethered, () =>
        {
            if (world.Party.Living(chase.Player) is not { } player || chaser is null) return;
            link = world.Tether(chaser, player, TetherId.Chaser);
            state.Chasers[chase.Player] = chaser;
        });
        clock.Every(LooksAtItsPlayerEvery, setsOff, until, () =>
        {
            if (touched || chaser is null || world.Party.Living(chase.Player) is not { } player) return;
            if (player.Position.FlatDistance(chaser.Position) > Touches)
            {
                chaser.MoveTo(player.Position, ChasesAt);
                return;
            }
            touched = true;
            chaser.StopMoving();
            chaser.Cast(chase.With == AaiChaser.Missile ? AaiStaticeActions.MissileTouches : AaiStaticeActions.ClawTouches, player);
            Leave();
        });
        clock.Add(until, () =>
        {
            if (!touched) Leave();
        });

        void Leave()
        {
            link?.Despawn();
            world.Events.Add(GoesAfter, () => chaser?.FadeOut());
        }
    }

    private static Placement InwardFrom(AaiChase chase) => new(AaiStaticeState.Unwrapped(chase).OnTheFloor(), Geometry.Facing(chase.Bearing + 180f));

    // -- Fireworks --

    // Only what the icon counts down: a chain still whole as the fireworks go off kills.
    private const float ChainsShowFor = 15f;
    private const float ChainsBreakAfter = 34f;

    private void Fireworks(float bar, float chainMarks, float pairMark, float chains, float goOff, IReadOnlyList<PartyRole> chained, PartyRole pairOn)
    {
        SimTether? chain = null;
        Bar(bar, ActionId.Fireworks);
        clock.Add(chainMarks, () => MarkThem(LockonId.ChainsToCome));
        clock.Add(pairMark, () => world.Party.Living(pairOn)?.AttachLockonVfx(LockonId.Pair));
        clock.Add(chains, () =>
        {
            MarkThem(LockonId.Chained);
            if (world.Party.Living(chained[0]) is not { } one || world.Party.Living(chained[1]) is not { } other) return;
            var breaksAt = one.Position.FlatDistance(other.Position) + ChainsBreakAfter;
            chain = world.Tether(one, other, TetherId.Chains, ChainsShowFor, StatusId.BurningChains).BreaksWhen(link => link.StretchGt(breaksAt));
        });
        clock.Add(goOff, () =>
        {
            if (world.Party.Living(pairOn) is { } marked) statice?.CastFromHelper(AaiStaticeActions.FireworksPair, marked);
            foreach (var role in chained)
                if (world.Party.Living(role) is { } holder) statice?.CastFromHelper(AaiStaticeActions.FireworksSpread, holder);
            if (chain is not { IsActive: true }) return;
            statice?.CastFromHelper(AaiStaticeActions.BurningChains);
            world.Events.Add(AaiStaticeActions.BurningChains.Timing.ImpactDelay, chain.Despawn);
        });

        void MarkThem(uint lockon)
        {
            foreach (var role in chained) world.Party.Living(role)?.AttachLockonVfx(lockon);
        }
    }
}
