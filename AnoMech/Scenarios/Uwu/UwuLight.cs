using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu;

// The light a woken primal leaves where it fell: the first to step into it takes Beyond Limits. It shows a few seconds
// after the primal leaves and goes 2.7 s after it is taken. The fight needs it on the seat the strat names, so another
// taker, or none within 10 s, fails the run. It watches through a chain of events, so the run stays open until it goes.
// UNVERIFIED: its reach, and how long it waits untaken.
public sealed class UwuLight
{
    public const float Reach = 2f;
    public const float GoesAfterTaken = 2.7f;
    public const float WaitsUntaken = 10f;
    private const float LookEvery = 0.1f;

    private readonly SimWorld world;
    private readonly string primal;
    private readonly PartyRole meantFor;
    private Vector3 at;
    private float shown;
    private float takenAt;
    private SimEventObject? shine;

    public SimCharacter? TakenBy { get; private set; }

    private UwuLight(SimWorld world, string primal, PartyRole meantFor)
    {
        this.world = world;
        this.primal = primal;
        this.meantFor = meantFor;
    }

    // Left where `primal` stands at `time`.
    public static UwuLight Drop(SimWorld world, float time, Func<SimEnemy?> fallen, string primal, PartyRole meantFor)
    {
        var light = new UwuLight(world, primal, meantFor);
        world.Events.Add(time, () =>
        {
            light.at = fallen()?.Position ?? Vector3.Zero;
            light.Shine();
        });
        return light;
    }

    // Left at `at` by a primal that fell in the phase before.
    public static UwuLight DropAt(SimWorld world, float time, Vector3 at, string primal, PartyRole meantFor)
    {
        var light = new UwuLight(world, primal, meantFor) { at = at };
        world.Events.Add(time, light.Shine);
        return light;
    }

    public Vector3 Position => at;

    private void Shine()
    {
        shine = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.PrimalLight,
            Placement = new Placement(at, 0f),
        });
        Look();
    }

    private void Look()
    {
        if (TakenBy is null && world.Party.ActiveMembers()
                .Where(member => member.IsAlive() && Flat(member.Position - at).Length() <= Reach)
                .MinBy(member => Flat(member.Position - at).Length()) is { } taker)
            Take(taker);
        if (TakenBy is null ? shown >= WaitsUntaken : shown >= takenAt + GoesAfterTaken)
        {
            shine?.Despawn();
            if (TakenBy is null) world.Fail($"Nobody took {primal}'s light");
            return;
        }
        shown += LookEvery;
        world.Events.Add(LookEvery, Look);
    }

    private void Take(SimCharacter taker)
    {
        TakenBy = taker;
        takenAt = shown;
        taker.AddStatus(StatusId.BeyondLimits);
        if (taker is ISimPartyMember { Role: var role } && role != meantFor)
            world.Fail($"{primal}'s light went to {SettingsGrid.RoleLabel(role)}; the strat gives it to {SettingsGrid.RoleLabel(meantFor)}");
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
