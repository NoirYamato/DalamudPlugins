using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Scenarios.Ucob;

// Nael's dragons' marks. Fire and Ice cancel each other: a Fireball takes Icebitten off whoever it hits and leaves
// Firescorched on whoever had neither, and kills whoever already had Firescorched; an Iceball does the same the other
// way round. Thunderstruck bursts round its player as it runs out. Doom kills as it runs out unless its player walks
// into a patch of light first; each patch takes one Doom, and waits for it (one took a Doom 75 s after it showed).
// UNVERIFIED: a patch's reach (Doom went 0.95 y median from the patch's centre, p90 2.66).
public static class UcobElements
{
    public const float ElementFor = 60f;
    public const float ThunderstruckFor = 5f;
    public const float ParalysisFor = 45f;
    public const float LightPatchRadius = 1.5f;
    public const float LightPatchLasts = float.PositiveInfinity;

    public sealed class Fire : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => Cancel(ctx, hits, StatusId.Firescorched, StatusId.Icebitten, "a Fireball on a Firescorched player");
    }

    public sealed class Ice : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => Cancel(ctx, hits, StatusId.Icebitten, StatusId.Firescorched, "an Iceball on an Icebitten player");
    }

    private static void Cancel(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits, ushort own, ushort other, string death)
    {
        foreach (var hit in hits)
        {
            if (ctx.IsKilled(hit) || !hit.IsAlive()) continue;
            if (hit.HasStatus(own)) ctx.Kill(hit, death);
            else if (hit.HasStatus(other)) ctx.RemoveStatusAtImpact(hit, other);
            else ctx.AddStatus(hit, own, ElementFor, delayToEffectResult: true);
        }
    }
}

// The patches of light Wings of Salvation leaves, and the Doom they cleanse.
public sealed class UcobLightPatches
{
    private const uint Arg2Base = 0x30;

    private sealed class Patch(Vector3 at, float goneAt, SimEventObject? visual)
    {
        public Vector3 At { get; } = at;
        public float GoneAt { get; } = goneAt;
        public SimEventObject? Visual { get; } = visual;
    }

    private readonly List<Patch> patches = [];
    private readonly Dictionary<SimCharacter, float> doomEnds = [];
    private uint shown;

    public IEnumerable<Vector3> Patches => patches.Select(patch => patch.At);

    public void Show(SimWorld world, Vector3 at)
    {
        var spot = at with { Y = 0f };
        var visual = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.LightPatch,
            Placement = new Placement(spot, 0f),
            EventId = DirectorEventId,
            TargetableStatus = 5,
            Arg2 = (Arg2Base + shown++ % 0x10) << 16 | 3,
        });
        patches.Add(new Patch(spot, world.Events.Elapsed + UcobElements.LightPatchLasts, visual));
    }

    public void Doom(SimWorld world, SimCharacter member, float seconds)
    {
        if (!member.IsAlive()) return;
        member.AddStatus(StatusId.Doom, seconds);
        doomEnds[member] = world.Events.Elapsed + seconds;
    }

    public void Tick(SimWorld world)
    {
        if (patches.Count == 0 && doomEnds.Count == 0) return;
        var now = world.Events.Elapsed;
        foreach (var patch in patches.Where(patch => now >= patch.GoneAt).ToList()) Remove(patch);
        foreach (var (member, end) in doomEnds.ToList())
        {
            if (!member.IsAlive())
            {
                doomEnds.Remove(member);
                continue;
            }
            if (patches.FirstOrDefault(patch => Flat(patch.At, member.Position) <= UcobElements.LightPatchRadius) is { } used)
            {
                member.RemoveStatus(StatusId.Doom);
                doomEnds.Remove(member);
                Remove(used);
            }
            else if (now >= end)
            {
                doomEnds.Remove(member);
                member.DieOfStatus(StatusId.Doom, "not cleansed in a patch of light");
            }
        }
    }

    private void Remove(Patch patch)
    {
        patch.Visual?.Despawn();
        patches.Remove(patch);
    }

    private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
}
