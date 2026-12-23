using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P7DragonKing.DsrP7Constants;
using static AnoMech.Scenarios.Dsr.P7DragonKing.DsrP7Timeline;

namespace AnoMech.Scenarios.Dsr.P7DragonKing;

// Where Gigaflare's first blast lands and which way the other two follow it round Thordan.
public readonly record struct DsrP7Gigaflare(DsrP7Corner First, bool Clockwise)
{
    // Clockwise from his facing, the blasts counted from 0.
    public float Bearing(int blast) => First.Bearing() + (Clockwise ? 1f : -1f) * blast * 2f * MathF.PI / 3f;

    public Vector3 At(int blast, float thordansRotation) => Compass.AtBearing(MathF.PI - thordansRotation + Bearing(blast), GigaflareRadius);
}

// A status the Trinities before a later start have left on a seat.
public readonly record struct DsrP7Left(PartyRole Seat, ushort StatusId, int Stacks, float Seconds);

// One run's setup: a sword for each of the eight Edges, a layout for each Exaflare's, a first blast and a turn for each
// Gigaflare's.
public sealed class DsrP7DragonKingState
{
    public IReadOnlyList<bool> Flames { get; }
    public IReadOnlyList<DsrP7ExaflaresEdgeState> Exaflares { get; }
    public IReadOnlyList<DsrP7Gigaflare> Gigaflares { get; }

    public DsrP7DragonKingPart StartsWith { get; }
    public float StartsAt => DsrP7DragonKingParts.FightClock(StartsWith);

    internal SimEnemy? Thordan { get; set; }
    internal DsrP7Enmity? Enmity { get; set; }
    // The way he faced as the last Edge's bar started, which its whole mechanic keeps.
    internal float EdgeFacing { get; set; }

    private readonly DsrP7Facing? facing;

    public DsrP7DragonKingState(Rng rng, DsrP7DragonKingStateOverrides overrides)
    {
        Flames = [.. Edges.Select((edge, i) =>
        {
            var rolled = rng.NextBool();
            return overrides.FlamesPin?[i] ?? Forced(edge.Kind, overrides) ?? rolled;
        })];
        Exaflares = [.. Edges.Select((edge, i) => (edge, i)).Where(e => e.edge.Kind == DsrP7EdgeKind.Exaflare).Select(e =>
            new DsrP7ExaflaresEdgeState(rng.Fork($"dsr-p7-exaflare-{e.edge.Nth}"), new DsrP7ExaflaresEdgeStateOverrides
            {
                FlamesOfAscalon = Flames[e.i],
                SafeCorner = overrides.SafeExaflare,
                LayoutPin = overrides.ExaflareLayoutPins?[e.edge.Nth],
            }))];
        Gigaflares = [.. Edges.Where(edge => edge.Kind == DsrP7EdgeKind.Gigaflare).Select(_ =>
        {
            var (first, clockwise) = (rng.NextObj([.. DsrP7Corners.All]), rng.NextBool());
            return new DsrP7Gigaflare(overrides.GigaflareFirst ?? first, overrides.GigaflareClockwise ?? clockwise);
        })];
        StartsWith = StartFromSetting.Of(overrides.StartFrom, DsrP7DragonKingParts.All);
        facing = overrides.Facing;
        EdgeFacing = FacingAt((int)StartsWith);
    }

    private static bool? Forced(DsrP7EdgeKind kind, DsrP7DragonKingStateOverrides overrides) => kind switch
    {
        DsrP7EdgeKind.Exaflare => overrides.ExaflareFlames,
        DsrP7EdgeKind.AkhMorn => overrides.AkhMornFlames,
        _ => overrides.GigaflareFlames,
    };

    // The rotation the party wants him at for the nth Edge, counted from 0, and for the Trinities before it; 8 is Morn
    // Afah's.
    public float FacingAt(int edge) => facing switch
    {
        _ when edge <= 1 => MathF.PI,
        DsrP7Facing.AlwaysNorth => MathF.PI,
        DsrP7Facing.AlwaysSouth => 0f,
        _ => edge <= 4 ? 0f : MathF.PI,
    };

    // Whom the party has first in his enmity for the Trinities after the nth Edge, counted from 0, and until the next
    // one's bar; -1 is before the first.
    public static PartyRole FirstAfter(int edge) => edge % 2 == 1 ? PartyRole.OffTank : PartyRole.MainTank;

    public static readonly IReadOnlyList<PartyRole> BaitOrder =
        [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.RegenHealer, PartyRole.ShieldHealer];

    // Who stands nearest for the nth Trinity, counted from 0: each once in six.
    public static PartyRole Baiter(int trinity) => BaitOrder[trinity % BaitOrder.Count];

    // What the Trinities before the run's start have left on the party, as taken in their turns.
    public IReadOnlyList<DsrP7Left> LeftByTheTrinities()
    {
        var held = new Dictionary<(PartyRole Seat, ushort StatusId), (int Stacks, float Ends)>();
        for (var trinity = 0; trinity < TrinitiesAt.Count; trinity++)
        {
            var hits = TrinitiesAt[trinity] + TrinityHitsAfter;
            if (hits + TrinityLandsAfter >= StartsAt) break;
            var first = FirstAfter(trinity / 2);
            Give(first, P7StatusId.DarkResistanceDown, hits, ResistanceDownLasts);
            Give(DsrLpdu.RolePartner(first), P7StatusId.LightResistanceDown, hits, ResistanceDownLasts);
            Give(Baiter(trinity), P7StatusId.DarkResistanceDown, hits, ResistanceDownLasts);
            Give(Baiter(trinity), P7StatusId.LightResistanceDown, hits, ResistanceDownLasts);
            Give(Baiter(trinity), StatusId.PhysicalVulnerabilityUp, hits, VulnerabilityUpLasts);
        }
        return [.. held.Where(status => status.Value.Ends > StartsAt)
            .Select(status => new DsrP7Left(status.Key.Seat, status.Key.StatusId, status.Value.Stacks, status.Value.Ends - StartsAt))];

        void Give(PartyRole seat, ushort statusId, float hits, float lasts)
        {
            var before = held.TryGetValue((seat, statusId), out var status) && status.Ends > hits ? status.Stacks : 0;
            held[(seat, statusId)] = (before + 1, hits + TrinityLandsAfter + lasts);
        }
    }
}
