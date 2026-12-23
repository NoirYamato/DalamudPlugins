using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P1TheVault.DsrP1Constants;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

// The Aetherial Tears Hyperdimensional Slash's lines leave at the wall. Whoever comes within reach of one dies, two of
// them close together kill everyone, and one beside a Brightsphere as it appears weakens everyone. One per run.
public sealed class DsrP1Tears(SimWorld world)
{
    // UNVERIFIED: that a tear reaches for nobody until it is as old as the pair links are, about a second; the players
    // whose lines left it get away in that time.
    private const float ArmsAfter = 1.1f;
    private const float StrikesAfterItsTether = 0.09f;
    private const float SphereSetsItOffAfter = 0.05f;
    // A survivor under an invulnerability isn't struck again on every frame.
    private const float RestsAfterAStrike = 3f;

    private sealed record Tear(SimEnemy Actor, float ArmedAt);

    private readonly List<Tear> tears = [];
    private readonly HashSet<(SimEnemy, SimEnemy)> linked = [];
    private readonly Dictionary<SimCharacter, float> restingUntil = [];

    public IReadOnlyList<Vector3> Spots => tears.Select(tear => tear.Actor.Position).ToList();

    public void Open(Vector3 at, bool armed = false)
    {
        var actor = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P1BNpcBaseId.AetherialTear,
            NameId: P1BNpcNameId.AetherialTear,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Placement: new Placement(at, 0f)));
        if (actor is not null) tears.Add(new Tear(actor, world.Events.Elapsed + (armed ? 0f : ArmsAfter)));
    }

    public void Close()
    {
        foreach (var tear in tears) tear.Actor.FadeOut();
        tears.Clear();
    }

    public void Tick()
    {
        var armed = tears.Where(tear => world.Events.Elapsed >= tear.ArmedAt && !tear.Actor.PacketSpawnPending).Select(tear => tear.Actor).ToList();
        if (armed.Count == 0) return;
        for (var i = 0; i < armed.Count; i++)
            for (var j = i + 1; j < armed.Count; j++)
                if (Apart(armed[i], armed[j]) <= P1Geometry.TearsLinkWithin && linked.Add((armed[i], armed[j])))
                    SetEachOtherOff(armed[i], armed[j]);
        foreach (var member in world.Party.ActiveMembers().ToList())
        {
            if (restingUntil.TryGetValue(member, out var until) && world.Events.Elapsed < until) continue;
            if (armed.FirstOrDefault(tear => Apart(tear, member) <= P1Geometry.TearReach) is { } tear) ReachFor(member, tear);
        }
    }

    // A Brightsphere as it appears; `sphere` is where it stands.
    public void MeetASphere(SimEnemy sphere)
    {
        foreach (var tear in tears.Select(tear => tear.Actor).Where(tear => Apart(tear, sphere) <= P1Geometry.TearReach).ToList())
        {
            world.Tether(tear, sphere, P1TetherId.Tear, duration: 1f);
            world.Events.Add(SphereSetsItOffAfter, () => tear.Cast(DsrP1Actions.PurgationOfABrightsphere));
        }
    }

    private void SetEachOtherOff(SimEnemy one, SimEnemy other)
    {
        world.Tether(one, other, P1TetherId.Tear, duration: 1f);
        world.Events.Add(StrikesAfterItsTether, () => one.Cast(DsrP1Actions.PurgationOfTwoTears));
    }

    private void ReachFor(SimCharacter member, SimEnemy tear)
    {
        restingUntil[member] = world.Events.Elapsed + RestsAfterAStrike;
        world.Tether(tear, member, P1TetherId.Tear, duration: 1f);
        world.Events.Add(StrikesAfterItsTether, () => tear.Cast(DsrP1Actions.DimensionalTorsion, member));
    }

    private static float Apart(SimCharacter a, SimCharacter b)
        => Vector2.Distance(new(a.Position.X, a.Position.Z), new(b.Position.X, b.Position.Z));
}
