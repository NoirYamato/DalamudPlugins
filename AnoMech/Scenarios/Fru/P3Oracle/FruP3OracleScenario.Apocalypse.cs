using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P3Apocalypse;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P3Apocalypse.FruP3ApocalypseState;
using static AnoMech.Scenarios.Fru.P3Oracle.FruP3OracleState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P3Oracle;

// Apocalypse, upstream's scenario's timeline and rules on the phase's clock: its 0 falls at 104.77, 2.1 s before Spirit
// in Waiting Refrain. She holds her swings from Spirit Taker until she is back on the main tank after Darkest Dance.
public sealed partial class FruP3OracleScenario
{
    // Darkest Dance lands this short of its target.
    private const float DanceLandingShort = 6.3f;
    // Her swings come no later after her bars than the logs': she is free to swing as each bar ends.
    private const float BarLock = 1.1f;

    private const uint LightBeatState = 4;
    // Bit n plays the light SGB's timeline n: shine_front_a1, front_a2, off, front_a3, right_a1,
    // right_a2, rleft_a1, rleft_a2. A spoke light curls toward its own right or left.
    private const uint CenterLightMask = 0x1;
    private const uint ClockwiseSpokeLightMask = 0x10;
    private const uint ClockwiseLastSpokeLightMask = 0x20;
    private const uint CounterclockwiseSpokeLightMask = 0x40;
    private const uint CounterclockwiseLastSpokeLightMask = 0x80;
    private const uint LightArg2Base = 0x40;

    private readonly List<SimEventObject?> centerLights = [];
    private readonly SimEventObject?[] spokeLights = new SimEventObject?[8];

    private FruP3ApocalypseState Apocalypses => state.Apocalypse;

    private void ResetApocalypse()
    {
        centerLights.Clear();
        Array.Clear(spokeLights);
    }

    private void Apocalypse()
    {
        clock.Add(106.87f, () => oracle?.VoiceLine(VoiceLineId.SpellInWaitingRefrain));
        clock.Add(106.87f, () => oracle?.Cast(ActionId.SpellInWaitingRefrain, animationLock: BarLock));
        clock.Add(109.67f, () => oracle?.AddStatus(StatusId.SpellInWaitingRefrain, sourceObject: oracle.GameObjectId));
        clock.Add(111.97f, () => oracle?.Cast(ActionId.DarkWaterCast, animationLock: BarLock));
        clock.Add(111.97f, () => MarkWaterHolders(LockonId.Stack, 1, 2, 3));
        clock.Add(117.07f, TargetWaterHolders);
        clock.Add(ApocalypseAt + WaterAppliedAt, ApplyDarkWater);
        clock.Add(117.77f, () => oracle?.RemoveStatus(StatusId.SpellInWaitingRefrain, sourceObject: oracle.GameObjectId));
        clock.Add(120.07f, () => OracleBattleTalk(0xB));
        clock.Add(120.07f, () => oracle?.Cast(ActionId.ApocalypseCast, animationLock: BarLock));
        clock.Add(120.57f, SpawnLights);
        clock.Add(ApocalypseAt + WaterMarkerAt(1), () => MarkWaterHolders(LockonId.WaterCountdown, 1));
        clock.Add(124.87f, () => world.Map.AddEffect(MapEffect.OracleFloorApocalypse, MapEffect.OracleFloor));
        clock.Add(126.27f, () => autos.HoldUntil(clock.RunTime(154.74f)));
        clock.Add(126.27f, () => oracle?.KeepFacing(null));
        clock.Add(126.27f, () => oracle?.Cast(ActionId.SpiritTakerCast, animationLock: 0.2f));
        for (var beat = 0; beat < LightBeatCount; beat++)
        {
            var b = beat;
            clock.Add(ApocalypseAt + LightBeatAt(b), () => BeatLights(b));
        }
        clock.Add(ApocalypseAt + WaterAt(1), () => DarkWater(1));
        clock.Add(129.57f, () => oracle?.Cast(Actions.SpiritTaker, Living(Apocalypses.SpiritTakerTarget)));
        clock.Add(132.37f, () => oracle?.Cast(ActionId.OracleReposition, animationLock: 1.1f));
        clock.Add(133.47f, () => oracle?.SetRotation(MathF.PI));
        clock.Add(135.67f, () => oracle?.Cast(ActionId.DarkEruptionCast, animationLock: 3.1f));
        clock.Add(135.67f, () => LivingMembers().ForEach(member => member.AttachLockonVfx(LockonId.Spread)));
        for (var wave = 0; wave < WaveCount; wave++)
        {
            var w = wave;
            clock.Add(ApocalypseAt + WaveAt(w), () => Explode(w));
        }
        clock.Add(ApocalypseAt + WaterMarkerAt(2), () => MarkWaterHolders(LockonId.WaterCountdown, 2));
        clock.Add(140.77f, DarkEruption);
        clock.Add(143.27f, () => oracle?.Cast(ActionId.DarkestDanceCast, animationLock: 0.2f));
        clock.Add(ApocalypseAt + WaterAt(2), () => DarkWater(2));
        clock.Add(148.77f, DarkestDance);
        clock.Add(150.02f, () => world.Map.AddEffect(MapEffect.OracleFloorAfterApocalypse, MapEffect.OracleFloor));
        clock.Add(150.27f, RemoveLights);
        clock.Add(ApocalypseAt + WaterMarkerAt(3), () => MarkWaterHolders(LockonId.WaterCountdown, 3));
        clock.Add(151.57f, () => oracle?.Cast(Actions.DarkestDanceKnockback));
        clock.Add(152.2f, TakesHerTarget);
        clock.Add(ApocalypseAt + WaterAt(3), () => DarkWater(3));
    }

    private void MarkWaterHolders(uint lockonId, params int[] durations)
    {
        foreach (var duration in durations)
            foreach (var role in Apocalypses.WaterHolders(duration))
                Living(role)?.AttachLockonVfx(lockonId);
    }

    private void TargetWaterHolders()
    {
        foreach (var holder in Enumerable.Range(1, 3).SelectMany(Apocalypses.WaterHolders).Select(Living))
            if (holder is not null) oracle?.CastFromHelper(ActionId.DarkWaterTarget, holder, animationLock: 1.1f);
    }

    private void ApplyDarkWater()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (Apocalypses.WaterDuration(role) is > 0 and var duration && Living(role) is { } member)
            {
                member.AddStatus(StatusId.DarkWaterWaiting, WaterAt(duration) - WaterAppliedAt);
                member.AddStatus(StatusId.DarkWaterMarkerDelay, WaterMarkerAt(duration) - WaterAppliedAt);
            }
    }

    // Center lights face the first spokes; UNVERIFIED for Rotation 1.
    private void SpawnLights()
    {
        var centerRotation = -Apocalypses.Rotation * MathF.PI / 4;
        centerLights.Clear();
        centerLights.Add(SpawnLight(0, new Placement(Vector3.Zero, centerRotation)));
        centerLights.Add(SpawnLight(1, new Placement(Vector3.Zero, centerRotation + MathF.PI)));
        var spokeTangent = Apocalypses.Clockwise ? MathF.PI / 2 : -MathF.PI / 2;
        for (var spoke = 0; spoke < spokeLights.Length; spoke++)
            spokeLights[spoke] = SpawnLight(2 + spoke, new Placement(SpokePosition(spoke), spokeTangent - spoke * MathF.PI / 4));
    }

    private SimEventObject? SpawnLight(int index, Placement placement) => world.SpawnEventObject(new EventObjectSpawnConfig
    {
        EObjId = EObjId.ApocalypseLight,
        Placement = placement,
        EventId = DirectorEventId,
        TargetableStatus = 5,
        TimelineState = 4,
        Arg2 = (LightArg2Base + (uint)index) << 16 | 3,
    });

    private void BeatLights(int beat)
    {
        if (beat < 2)
            foreach (var light in centerLights) light?.PlayBeat(LightBeatState, CenterLightMask);
        var last = beat == LightBeatCount - 1;
        var mask = Apocalypses.Clockwise
            ? last ? ClockwiseLastSpokeLightMask : ClockwiseSpokeLightMask
            : last ? CounterclockwiseLastSpokeLightMask : CounterclockwiseSpokeLightMask;
        foreach (var step in LitSteps(beat))
        {
            spokeLights[Apocalypses.Spoke(step)]?.PlayBeat(LightBeatState, mask);
            spokeLights[(Apocalypses.Spoke(step) + 4) % 8]?.PlayBeat(LightBeatState, mask);
        }
    }

    private void RemoveLights()
    {
        foreach (var light in centerLights.Concat(spokeLights)) light?.Despawn();
        centerLights.Clear();
        Array.Clear(spokeLights);
    }

    private void DarkWater(int duration)
    {
        foreach (var holder in Apocalypses.WaterHolders(duration).Select(Living))
            if (holder is not null) oracle?.CastFromHelper(Actions.DarkWater, holder);
    }

    private void Explode(int wave)
    {
        foreach (var position in Apocalypses.Explosions(wave))
            oracle?.CastFromHelper(Actions.Apocalypse, at: new Placement(position, 0f));
    }

    // Retail casts the targeted helper actions from where the Oracle stands.
    private void DarkEruption()
    {
        foreach (var member in party.ActiveMembers().ToList())
            oracle?.CastFromHelper(Actions.DarkEruption, member);
    }

    // She jumps at whoever stands farthest and lands short of them, by when the jump has played out.
    private void DarkestDance()
    {
        if (oracle is not { } boss) return;
        var target = party.ActiveMembers().MaxBy(member => Vector3.DistanceSquared(member.Position, boss.Position));
        if (target is null) return;
        boss.Cast(Actions.DarkestDance, target);
        var offset = target.Position - boss.Position;
        var landing = offset.Length() > DanceLandingShort
            ? boss.Position + Vector3.Normalize(offset) * (offset.Length() - DanceLandingShort)
            : boss.Position;
        clock.Add(149.87f, () => oracle?.SetPosition(landing));
    }
}
