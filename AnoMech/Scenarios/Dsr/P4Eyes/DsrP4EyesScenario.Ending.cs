using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P4Eyes.DsrP4Constants;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

// The gauge, the last eye's fall, the enrage, and what a later start puts in place.
public sealed partial class DsrP4EyesScenario
{
    private const float GaugeStep = 1.0003f;
    private const int GaugeSteps = 72;
    // When an eye still up brings Nidhogg back, and when that kills everybody.
    private const float GaugeFills = 77.91f;
    private const float RevengeLands = 91f;
    private const float EyesDieAfter = 2.05f;
    private const float NidhoggSpeaksAfter = 5.05f;
    private const float OrbHitsWerePoppedAt = 32.65f;

    private readonly List<SimTether> eyeTethers = [];
    private bool leaving;
    private SimEnemy? risen;

    private void ResetEnding()
    {
        eyeTethers.Clear();
        leaving = false;
        risen = null;
    }

    private void Gauge()
    {
        world.Events.Add(0f, () =>
        {
            if (clock.StartsAt > GaugeStartsAt) SetGauge(GaugeBy((int)((clock.StartsAt - GaugeStartsAt) / GaugeStep)));
        });
        for (var step = 0; step <= GaugeSteps; step++)
        {
            var value = GaugeBy(step);
            clock.Add(GaugeStartsAt + step * GaugeStep, () =>
            {
                if (!leaving) SetGauge(value);
            });
        }
    }

    private static uint GaugeBy(int step) => Math.Min(P4Gauge.LastButFull, (uint)step * P4Gauge.EachSecond);

    private void SetGauge(uint value) => world.Map.DirectorUpdate(P4Gauge.Category, P4Gauge.Row, value);

    private void TheLastEyeFalls()
    {
        leaving = true;
        world.Events.Add(0.05f, () =>
        {
            world.SwitchBgm(P4BgmId.Silence);
            SetGauge(P4Gauge.Gone);
            state.Chains.Drop();
            foreach (var member in party.ActiveMembers().ToList())
            {
                member.RemoveStatus(P4StatusId.SoulOfFriendship);
                member.RemoveStatus(P4StatusId.SoulOfDevotion);
            }
            alphinaud?.SetModelState(P4ModelState.AlphinaudAtTheEnd);
        });
        world.Events.Add(0.14f, () =>
        {
            alphinaud?.PlayActionTimeline(P4TimelineId.AlphinaudAsTheEyesFall);
            estinien?.PlayActionTimeline(P4TimelineId.EstinienFreed);
        });
        world.Events.Add(EyesDieAfter, () =>
        {
            foreach (var tether in eyeTethers) tether.Despawn();
            leftEye?.Defeat(corpseFadeDelay: 1.5f);
            rightEye?.Defeat(corpseFadeDelay: 1.5f);
        });
        world.Events.Add(NidhoggSpeaksAfter,
            () => world.Map.BattleTalk(DsrConstants.BNpcNameId.Nidhogg, P4BattleTalkId.UndoneByMortalWill, 4000, style: BattleTalkStyle.Dark));
    }

    // With an eye still up as the gauge fills, both pour into Estinien and Nidhogg rises where he stood. UNVERIFIED that
    // one already fallen does too.
    private void Enrage()
    {
        clock.Add(GaugeFills, () =>
        {
            if (leaving) return;
            leaving = true;
            foreach (var eye in new[] { leftEye, rightEye })
            {
                eye?.CancelCast(CastCancelReason.Interrupted);
                eye?.SetTargetable(false);
                eye?.SetTarget(null);
                eye?.KeepFacing(null);
                eye?.Face(estinien);
                eye?.Cast(P4ActionId.CreepingShadows, estinien);
            }
            alphinaud?.SetModelState(P4ModelState.AlphinaudAtTheEnd);
            world.SwitchBgm(P4BgmId.Silence);
            state.Chains.Drop();
            At(GaugeFullAt, () => SetGauge(P4Gauge.Full));
            At(78.00f, () => alphinaud?.PlayActionTimeline(P4TimelineId.AlphinaudAsTheEyesFall));
            At(79.50f, SpawnNidhoggRisen);
            At(80.59f, () =>
            {
                foreach (var tether in eyeTethers) tether.Despawn();
                foreach (var gone in new[] { leftEye, rightEye, estinien }) gone?.FadeOut();
            });
            At(81.03f, () => world.SwitchBgm(P4BgmId.Enrage));
            At(81.04f, () => Warps.Play(world, risen, P4TimelineId.NidhoggRises));
            At(84.00f, () =>
            {
                risen?.SetVisibleInEnemyList(true);
                risen?.SetTargetable(true);
                risen?.SetTarget(NextFor(leftEye!), follow: false);
            });
            At(84.05f, () => risen?.BattleTalk(P4BattleTalkId.NidhoggRises, 4000));
            At(84.10f, () => risen?.Cast(DsrP4Actions.RevengeOfTheHorde));
            background.Swing(GaugeFills, RevengeLands);
        });

        void At(float time, Action what) => world.Events.Add(time - clock.Now, what);
    }

    private void SpawnNidhoggRisen() => risen = world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: P4BNpcBaseId.NidhoggRisen,
        NameId: DsrConstants.BNpcNameId.Nidhogg,
        Level: Level,
        EnemyList: EnemyListMode.Manual,
        Visibility: SpawnVisibility.HiddenUntilShown,
        Appearance: Appearance.Nidhogg));

    // A later start: the eyes out and up on their tanks with their health where a whole run has it, Alphinaud and Estinien
    // in their places, the blessings and burns still running, and past Hatebound the chains as a clean run has traded them.
    private void PickUpMidPhase(DsrP4EyesLpduAi? strat)
    {
        SpawnEyes(P4Geometry.LeftEye, MathF.PI / 2f, P4Geometry.RightEye, -MathF.PI / 2f, SpawnVisibility.Visible, modelState: 0);
        SpawnEstinien(SpawnVisibility.Visible, P4ModelState.EstinienInPain);
        SpawnAlphinaud(new Placement(P4Geometry.Alphinaud, 0f).Face(health.LeftUp ? P4Geometry.LeftEye : P4Geometry.RightEye),
            SpawnVisibility.Visible, targetable: false);
        EyesCanBeTargeted();
        EyesTakeTheirTanks();
        if (!health.LeftUp) Fall(leftEye);

        var (seats, dived) = state.AfterTheDives();
        var spots = strat?.StartSpots(state);
        foreach (var role in PerRole.All)
        {
            if (Living(role) is not { } member) continue;
            var spot = spots?[(int)role] is { } at ? new Vector3(at.X, 0f, at.Y) : Compass.Point((int)role, 6f);
            member.TeleportTo(new Placement(spot, 0f).Face(spot.X < -4f ? P4Geometry.RightEye : P4Geometry.LeftEye));
            Carry(member, P4StatusId.SoulOfFriendship, SoulsAt + P4Duration.Soul);
            Carry(member, P4StatusId.SoulOfDevotion, SoulsAt + P4Duration.Soul);
            Carry(member, StatusId.Bleeding, ResentmentAt + DsrP4Actions.Resentment.Timing.ImpactDelay + P4Duration.Bleeding, estinien);
        }
        switch (state.StartsWith)
        {
            case DsrP4EyesPart.MirageDive:
                IReadOnlyList<PartyRole> blueOrbs = [.. DsrP4EyesState.DiveSeats.Take(DsrP4EyesState.RedChains)];
                foreach (var role in blueOrbs)
                    if (Living(role) is { } member) Carry(member, StatusId.FireResistanceDownII, OrbHitsWerePoppedAt + P4Duration.FireResistanceDown);
                OnceTheEyesAreThere(() => DealChains(blueOrbs, 0f));
                break;
            case DsrP4EyesPart.SteepInRage:
                state.DivesTaken.AddRange(dived);
                for (var dive = 0; dive < DivesAt.Length; dive++)
                    for (var i = 0; i < dived[dive].Count; i++)
                        if (Living(dived[dive][i]) is { } member)
                            Carry(member, P4StatusId.PiercingResistanceDown, DivesAt[dive] + P4Duration.PiercingResistanceDown, clones.ElementAtOrDefault(i));
                OnceTheEyesAreThere(() => DealChains(seats.Take(DsrP4EyesState.RedChains).ToList(), 0f));
                break;
        }
        OnceTheEyesAreThere(() =>
        {
            TetherTheEyes();
            ShowHealth();
        });

        // `from`: who gave it, if they are still about.
        void Carry(SimCharacter member, ushort statusId, float until, SimEnemy? from = null)
        {
            if (until <= clock.StartsAt) return;
            var status = member.AddStatus(statusId, until - clock.StartsAt);
            if (from is null) return;
            OnceTheEyesAreThere(() =>
            {
                status.ShownAsFrom(from);
                member.StatusListChanged();
            });
        }
    }

    // What the client is sent about an actor before it has it is lost.
    private void OnceTheEyesAreThere(Action what, int looks = 40)
    {
        if (looks > 0 && new[] { leftEye, rightEye, estinien }.Concat(clones).Any(one => one is { PacketSpawnPending: true }))
            world.Events.Add(0.05f, () => OnceTheEyesAreThere(what, looks - 1));
        else
            what();
    }
}
