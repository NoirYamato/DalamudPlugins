using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Exaflares;
using AnoMech.Scenarios.Umad.P5Flood;

namespace AnoMech.Scenarios.Umad.P5UltimaKefka;

// One run's rolls. An order of seats is who a hit falls on: the first of them alive when it does.
public sealed class UmadP5UltimaKefkaState
{
    private static readonly IReadOnlyList<PartyRole> Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly IReadOnlyList<PartyRole> Dps = [.. PerRole.All.Where(seat => seat.IsDps())];
    private static readonly IReadOnlyList<PartyRole> NonTanks = [.. PerRole.All.Where(seat => !seat.IsTank())];

    // Where the run starts (Start from), and when that is on the phase's clock.
    public UmadP5UltimaKefkaPart StartsWith { get; }
    public float StartsAt => UmadP5UltimaKefkaParts.FightClock(StartsWith);

    public UmadP5FloodState Flood { get; }
    public UmadP5CelestriadState Celestriad { get; }
    public UmadP5ExaflaresState Exaflares { get; }
    public UmadP5ForsakenGround Ground { get; }

    // Fell Forces' healer and DPS, a pair of orders a hit.
    public IReadOnlyList<(IReadOnlyList<PartyRole> Healers, IReadOnlyList<PartyRole> Dps)> FellForces { get; }

    // Each Orchestra's first Holies, on three of them.
    public IReadOnlyList<IReadOnlyList<PartyRole>> Holies { get; }

    // Each round of Forsaken: whom its Bonds mark, and whom its circle aims at.
    public IReadOnlyList<IReadOnlyList<PartyRole>> Bonds { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Baits { get; }

    internal SimEnemy? Kefka { get; set; }

    // Where the round's three circles are being cast.
    internal IReadOnlyList<Vector2> Circles { get; set; } = [];

    // The open ones, as indexes of ForsakenHoles.
    internal HashSet<int> Holes { get; } = [];

    public UmadP5UltimaKefkaState(SimWorld world, UmadP5UltimaKefkaStateOverrides overrides)
    {
        StartsWith = StartFromSetting.Of(overrides.StartFrom, UmadP5UltimaKefkaParts.All);
        var flood = world.Rng.Fork("umad-p5-flood");
        Flood = new UmadP5FloodState(flood, overrides.Flood(flood));
        Celestriad = new UmadP5CelestriadState(world.Rng.Fork("umad-p5-celestriad"), world.Party, overrides.Celestriad(world.Party.PlayerRole));
        Exaflares = new UmadP5ExaflaresState(world.Rng.Fork("umad-p5-exaflares"), overrides.Exaflares());
        Ground = new UmadP5ForsakenGround(world.Rng.Fork("umad-p5-ground"), overrides);

        var hits = world.Rng.Fork("umad-p5-fell-forces");
        FellForces = [.. UmadP5UltimaKefkaScenario.FellForcesAt.Select(_ => (First(overrides.Struck, hits.Shuffle(Healers)), First(overrides.Struck, hits.Shuffle(Dps))))];

        var holies = world.Rng.Fork("umad-p5-holies");
        Holies = [.. new[] { overrides.OwnFirstOrchestra, overrides.OwnSecondOrchestra }
            .Select(own => Asked(holies.Shuffle(NonTanks), world.Party.PlayerRole, own))];

        var forsaken = world.Rng.Fork("umad-p5-forsaken");
        Bonds = [.. UmadP5UltimaKefkaScenario.BondsAt.Select(_ => First(overrides.Struck, forsaken.Shuffle(NonTanks)))];
        // UNVERIFIED: whom the circle aims at; it has always landed by a party standing together.
        Baits = [.. UmadP5UltimaKefkaScenario.BondsAt.Select(_ => First(overrides.Struck, forsaken.Shuffle(PerRole.All)))];
    }

    private static IReadOnlyList<PartyRole> First(PartyRole? wanted, IReadOnlyList<PartyRole> order)
        => wanted is { } first && order.Contains(first) ? [first, .. order.Where(seat => seat != first)] : order;

    private static IReadOnlyList<PartyRole> Asked(IReadOnlyList<PartyRole> order, PartyRole own, UmadP5OwnHoly? wants)
    {
        if (wants is not { } wanted || own.IsTank()) return order;
        return wanted == UmadP5OwnHoly.First ? First(own, order) : [.. order.Where(seat => seat != own), own];
    }
}
