using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P1TeleTrouncing;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P1Kefka;

// The colossus behind Kefka and the statues before Tele-trouncing's, each a prop laid in the zone that plays its part by
// beats. A run that starts later spawns each as its last beat before then left it.
internal sealed class UmadP1Statues
{
    private readonly record struct Beat(uint State, uint Mask);

    private static readonly Beat Appears = new(0x0001, 0x0002);
    private static readonly Beat FiresItsTethers = new(0x0010, 0x0020);
    private static readonly Beat WindsUp = new(0x0040, 0x0080);
    private static readonly Beat Resolves = new(0x0100, 0x0200);
    private static readonly Beat Hides = new(0x0004, 0x0008);

    private const float FiresBefore = 0.06f;
    // UNVERIFIED for Wave Cannon's statue, taken from the cleaving ones.
    private const float WindsUpBefore = UmadP1KefkaScenario.CleaveWindUp;

    // It climbs a tier as Kefka starts his first Revolting Ruin and then each Light of Judgment, the last turning the sky
    // from blue-black to olive.
    private static readonly (float At, Beat Beat)[] ColossusBeats =
    [
        (UmadP1KefkaScenario.RuinsAt[0], Appears),
        (UmadP1KefkaScenario.LightsOfJudgmentAt[0], FiresItsTethers),
        (UmadP1KefkaScenario.LightsOfJudgmentAt[1], WindsUp),
    ];

    private readonly List<SimEventObject> standing = [];

    public SimEventObject? Colossus { get; private set; }

    public void Stand(SimWorld world, PhaseClock clock, UmadP1KefkaState state)
    {
        PutAway();
        Colossus = Spawn(world, clock, EObjId.GravenStatue, EObjId.GravenStatueLayoutId, Vector3.Zero, 0x4000EB8Au,
            EObjId.GravenStatueArg2, ColossusBeats);
        var beats = Beats(state);
        for (var i = 0; i < beats.Length; i++)
        {
            var (eobjId, layoutId, position, _, arg2) = UmadP1TeleTrouncingScenario.EarlierStatues[i];
            Spawn(world, clock, eobjId, layoutId, position, UmadConstants.Spawn.EarlierStatueEntityIdBase + (uint)i, arg2, beats[i]);
        }
    }

    // In EarlierStatues' order: Pulse Wave's, Wave Cannon's, Gravitas's, Vitrophyre's, then the two that cleave.
    private static (float At, Beat Beat)[][] Beats(UmadP1KefkaState state) =>
    [
        [(UmadP1KefkaScenario.PulseWaveTethersAt, Appears), (UmadP1KefkaScenario.PulseWaveAt - FiresBefore, FiresItsTethers)],
        [(UmadP1KefkaScenario.WaveCannonAt - WindsUpBefore, WindsUp), (UmadP1KefkaScenario.WaveCannonAt, Resolves)],
        Tethering(UmadP1KefkaScenario.GravitasAt),
        Tethering(UmadP1KefkaScenario.VitrophyresAt),
        Cleaving(state, UmadP1Half.West),
        Cleaving(state, UmadP1Half.East),
    ];

    private static (float At, Beat Beat)[] Tethering(float[] hitsAt) =>
        [(UmadP1KefkaScenario.StatueTethersAt[0], Appears), .. hitsAt.Select(at => (at - FiresBefore, FiresItsTethers))];

    private static (float At, Beat Beat)[] Cleaving(UmadP1KefkaState state, UmadP1Half half)
        => UmadP1KefkaScenario.CleavesAt.Where((_, i) => state.Cleaves[i] == half)
            .SelectMany(at => new[] { (at - UmadP1KefkaScenario.CleaveWindUp, WindsUp), (at, Resolves) }).ToArray();

    private SimEventObject? Spawn(SimWorld world, PhaseClock clock, uint eobjId, uint layoutId, Vector3 position, uint entityId,
        uint arg2, (float At, Beat Beat)[] beats)
    {
        var played = beats.Where(beat => !clock.Plays(beat.At)).Select(beat => beat.Beat).DefaultIfEmpty(Hides).Last();
        var prop = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = eobjId,
            LayoutId = layoutId,
            EventId = EObjId.PropEventId,
            EntityId = entityId,
            TargetableStatus = 5,
            Arg2 = arg2,
            Placement = new Placement(position, 0f),
            TimelineState = (ushort)played.State,
        });
        if (prop is null) return null;
        standing.Add(prop);
        foreach (var (at, beat) in beats) clock.Add(at, () => prop.PlayBeat(beat.State, beat.Mask));
        return prop;
    }

    // A prop's model outlives its actor, so one left standing would stand on into the next run.
    private void PutAway()
    {
        foreach (var prop in standing)
        {
            if (prop.IsAlive) prop.PlayBeat(Hides.State, Hides.Mask);
            prop.Despawn();
        }
        standing.Clear();
        Colossus = null;
    }
}
