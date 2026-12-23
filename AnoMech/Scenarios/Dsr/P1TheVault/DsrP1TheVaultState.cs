using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

// Every roll of P1, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class DsrP1TheVaultState
{
    public DsrP1TheVaultPart StartsWith { get; }
    public float StartsAt { get; }

    // Ser Adelphel's tether and Heavensblaze go at the first living of theirs, never at a tank.
    public IReadOnlyList<PartyRole> TetherOrder { get; }
    public IReadOnlyList<PartyRole> HeavensblazeOrder { get; }

    // The four of Hyperdimensional Slash's first set; the second set is the other four.
    public IReadOnlySet<PartyRole> FirstBeams { get; }
    // Each set's cone goes at the first living one of these the set didn't mark.
    public IReadOnlyList<PartyRole> ConeOrder { get; }

    // The wall Adelphel comes back at, and which way round his first dash goes.
    public DsrP1Wall Wall { get; }
    public DsrP1Turn Dashes { get; }

    public IReadOnlyDictionary<PartyRole, PlaystationMarker> Markers { get; }
    public DsrP1Dimension LastDimension { get; }
    public DsrP1Knight FirstToFall { get; }

    // The run's own actors, for the strat to look at.
    internal SimEnemy? Adelphel { get; set; }
    internal SimEnemy? Grinnaux { get; set; }
    internal SimEnemy? Charibert { get; set; }
    internal SimTether? BashTether { get; set; }
    internal DsrP1Interrupts? Interrupts { get; set; }

    private static readonly PartyRole[] Dps =
        [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];
    private static readonly PartyRole[] NotTanks = [PartyRole.RegenHealer, PartyRole.ShieldHealer, .. Dps];

    public DsrP1TheVaultState(Rng rng, PartyRole playerRole, DsrP1TheVaultStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = DsrP1TheVaultParts.FightClock(StartsWith);
        TetherOrder = Led(rng.Shuffle(NotTanks), overrides.TetherTarget);
        HeavensblazeOrder = Led(rng.Shuffle(NotTanks), overrides.HeavensblazeTarget);
        FirstBeams = FourOf(rng.Shuffle(PerRole.All), overrides.FirstBeams.Resolve(playerRole));
        ConeOrder = rng.Shuffle(PerRole.All);
        var wall = (DsrP1Wall)rng.Next(4);
        Wall = overrides.Wall ?? wall;
        var turn = (DsrP1Turn)rng.Next(2);
        Dashes = overrides.Dashes ?? turn;
        Markers = MarkersFor(rng, overrides.Marker.Resolve(playerRole));
        var dimension = (DsrP1Dimension)rng.Next(2);
        LastDimension = overrides.LastDimension ?? dimension;
        var first = (DsrP1Knight)rng.Next(2);
        FirstToFall = overrides.FirstToFall ?? first;
    }

    public bool MarkedIn(int set, PartyRole role) => FirstBeams.Contains(role) == (set == 0);

    public IEnumerable<PartyRole> Marked(int set) => PerRole.All.Where(role => MarkedIn(set, role));

    // A bearing from north for one counted from Adelphel's wall toward his first dash.
    public float Bearing(float degreesFromTheWall)
    {
        var turn = Dashes == DsrP1Turn.Clockwise ? 1f : -1f;
        return ((int)Wall * 90f + turn * degreesFromTheWall) * MathF.PI / 180f;
    }

    public Vector3 At(float degreesFromTheWall, float radius) => Compass.AtBearing(Bearing(degreesFromTheWall), radius);

    public Vector2 SpotAt(float degreesFromTheWall, float radius)
    {
        var at = At(degreesFromTheWall, radius);
        return at.Flat();
    }

    public PartyRole PartnerOf(PartyRole role) => PerRole.All.First(other => other != role && Markers[other] == Markers[role]);

    // Circle is two DPS, triangle a healer and a DPS, square a tank and a DPS, cross a tank and a healer.
    public static bool CanHold(PartyRole role, PlaystationMarker marker) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => marker is PlaystationMarker.Square or PlaystationMarker.Cross,
        PartyRole.RegenHealer or PartyRole.ShieldHealer => marker is PlaystationMarker.Triangle or PlaystationMarker.Cross,
        _ => marker is not PlaystationMarker.Cross,
    };

    private static readonly IReadOnlyList<IReadOnlyDictionary<PartyRole, PlaystationMarker>> EveryDeal = Deals().ToList();

    private static IEnumerable<IReadOnlyDictionary<PartyRole, PlaystationMarker>> Deals()
    {
        foreach (var triangle in Dps)
        foreach (var square in Dps.Where(role => role != triangle))
        foreach (var tank in new[] { PartyRole.MainTank, PartyRole.OffTank })
        foreach (var healer in new[] { PartyRole.RegenHealer, PartyRole.ShieldHealer })
            yield return PerRole.All.ToDictionary(role => role, role => role switch
            {
                _ when role == triangle => PlaystationMarker.Triangle,
                _ when role == square => PlaystationMarker.Square,
                PartyRole.MainTank or PartyRole.OffTank => role == tank ? PlaystationMarker.Square : PlaystationMarker.Cross,
                PartyRole.RegenHealer or PartyRole.ShieldHealer => role == healer ? PlaystationMarker.Triangle : PlaystationMarker.Cross,
                _ => PlaystationMarker.Circle,
            });
    }

    // Whether some deal gives every one of `picks` at once.
    public static bool CanDeal(IReadOnlyList<(PartyRole Role, PlaystationMarker Marker)> picks)
        => EveryDeal.Any(deal => picks.All(pick => deal[pick.Role] == pick.Marker));

    // Every deal is as likely as the next. A pick no deal can give along with the seats' before it is left out.
    private static IReadOnlyDictionary<PartyRole, PlaystationMarker> MarkersFor(Rng rng, IReadOnlyList<(PartyRole Role, PlaystationMarker Marker)> picks)
    {
        var deals = EveryDeal;
        foreach (var (role, marker) in picks)
            if (deals.Where(deal => deal[role] == marker).ToList() is { Count: > 0 } left) deals = left;
        return deals[rng.Next(deals.Count)];
    }

    private static IReadOnlyList<PartyRole> Led(IReadOnlyList<PartyRole> order, PartyRole? by)
        => by is { } first && order.Contains(first) ? [first, .. order.Where(role => role != first)] : order;

    private static IReadOnlySet<PartyRole> FourOf(IReadOnlyList<PartyRole> order, IReadOnlyList<(PartyRole Role, bool Wanted)> picks)
    {
        var wanted = picks.Where(pick => pick.Wanted).Select(pick => pick.Role).ToList();
        var refused = picks.Where(pick => !pick.Wanted).Select(pick => pick.Role).ToList();
        return wanted.Concat(order.Where(role => !wanted.Contains(role) && !refused.Contains(role))).Concat(refused).Take(4).ToHashSet();
    }
}
