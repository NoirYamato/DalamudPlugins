using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.P4Eyes.DsrP4Constants;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

// The eight chains, four to each eye. A red and a blue player who touch trade them, whoever they are, unless either is
// still held by a trade made less than 3 s ago; nobody trades in the chains' first moments.
public sealed class DsrP4Chains(SimWorld world)
{
    // Centre to centre. UNVERIFIED.
    public const float TouchDistance = 1.2f;
    public const float LockedAsTheyAppear = 1.9f;

    private readonly Dictionary<PartyRole, (DsrP4Chain Chain, SimTether Tether)> held = [];
    private SimEnemy? leftEye;
    private SimEnemy? rightEye;
    private float tradesFrom;

    public sealed record Trade(PartyRole NowRed, PartyRole NowBlue, float At);

    // Every trade so far, at the run's time.
    public List<Trade> Trades { get; } = [];

    public bool Out => held.Count > 0;

    public DsrP4Chain? Of(PartyRole role) => held.TryGetValue(role, out var chain) ? chain.Chain : null;

    public IReadOnlyList<PartyRole> With(DsrP4Chain chain) => PerRole.All.Where(role => Of(role) == chain).ToList();

    public bool CanTrade(PartyRole role)
        => Out && world.Events.Elapsed >= tradesFrom && world.Party.Get(role) is { } member && !member.HasStatus(P4StatusId.BoundAndDetermined);

    // `lockedFor` keeps everybody from trading that long.
    internal void Deal(IReadOnlyCollection<PartyRole> reds, SimEnemy? left, SimEnemy? right, float lockedFor)
    {
        leftEye = left;
        rightEye = right;
        tradesFrom = world.Events.Elapsed + lockedFor;
        foreach (var role in PerRole.All)
            if (world.Party.Get(role) is { } member && member.IsAlive())
                Give(role, member, reds.Contains(role) ? DsrP4Chain.Red : DsrP4Chain.Blue);
    }

    internal void Tick()
    {
        foreach (var role in held.Keys.Where(role => !world.Party.Get(role).IsAlive()).ToList())
        {
            held[role].Tether.Despawn();
            held.Remove(role);
        }
        if (world.Events.Elapsed < tradesFrom) return;
        var touching = from red in With(DsrP4Chain.Red)
            where CanTrade(red)
            from blue in With(DsrP4Chain.Blue)
            where CanTrade(blue)
            let apart = Apart(red, blue)
            where apart <= TouchDistance
            orderby apart
            select (red, blue);
        var traded = new HashSet<PartyRole>();
        foreach (var (red, blue) in touching.ToList())
            if (!traded.Contains(red) && !traded.Contains(blue))
            {
                traded.Add(red);
                traded.Add(blue);
                Swap(red, blue);
            }
    }

    internal void Drop()
    {
        foreach (var (role, chain) in held)
        {
            chain.Tether.Despawn();
            world.Party.Get(role)?.RemoveStatus(StatusOf(chain.Chain));
        }
        held.Clear();
    }

    private void Swap(PartyRole red, PartyRole blue)
    {
        if (world.Party.Get(red) is not { } one || world.Party.Get(blue) is not { } other) return;
        one.RemoveStatus(P4StatusId.Clawbound);
        other.RemoveStatus(P4StatusId.Fangbound);
        Give(red, one, DsrP4Chain.Blue);
        Give(blue, other, DsrP4Chain.Red);
        one.AddStatus(P4StatusId.BoundAndDetermined, P4Duration.BoundAndDetermined);
        other.AddStatus(P4StatusId.BoundAndDetermined, P4Duration.BoundAndDetermined);
        Trades.Add(new Trade(blue, red, world.Events.Elapsed));
        Core.DiagnosticLog.Info($"[DSR P4] {red} and {blue} trade chains {Apart(red, blue):F2}y apart: {blue} is red now.");
    }

    // The new tether takes the old one's place before that one goes, so the player is never seen without.
    private void Give(PartyRole role, SimCharacter member, DsrP4Chain chain)
    {
        var red = chain == DsrP4Chain.Red;
        var tether = world.Tether(member, red ? leftEye : rightEye, red ? P4TetherId.Clawbound : P4TetherId.Fangbound);
        if (held.TryGetValue(role, out var before)) before.Tether.Despawn();
        held[role] = (chain, tether);
        member.AddStatus(StatusOf(chain));
    }

    private static ushort StatusOf(DsrP4Chain chain) => chain == DsrP4Chain.Red ? P4StatusId.Clawbound : P4StatusId.Fangbound;

    private float Apart(PartyRole one, PartyRole other)
        => world.Party.Get(one) is { } a && world.Party.Get(other) is { } b
            ? Vector2.Distance(new Vector2(a.Position.X, a.Position.Z), new Vector2(b.Position.X, b.Position.Z))
            : MathF.Sqrt(float.MaxValue);
}
