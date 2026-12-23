using System.Collections.Generic;
using System.Linq;
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

namespace AnoMech.Scenarios.Dsr.P7DragonKing;

public enum DsrP7EdgeKind
{
    Exaflare,
    AkhMorn,
    Gigaflare,
}

// One of his eight Edges: when its bar starts on the phase's clock, which of its kind it is, and his two Trinities
// after it.
public sealed record DsrP7Edge(DsrP7EdgeKind Kind, int Nth, float At, float FirstTrinityAt, float SecondTrinityAt)
{
    public float SwordAfter => Kind switch
    {
        DsrP7EdgeKind.Exaflare => DsrP7ExaflaresEdgePlay.SwordAfter,
        DsrP7EdgeKind.AkhMorn => 6.78f,
        _ => 9.14f,
    };

    // Akh Morn's: how many times each tower is hit, counting the bar's own.
    public int Hits => 5 + Nth;
}

// The phase's clock starts 0.27 s after he can be targeted.
public static class DsrP7Timeline
{
    public const float AlternativeEndAt = -9.30f;
    public const float WhiteFlashAt = -9.0f;
    public const float SpawnsAt = -0.8f;
    public const float TargetableAt = -0.27f;

    public static readonly IReadOnlyList<DsrP7Edge> Edges =
    [
        new(DsrP7EdgeKind.Exaflare, 0, 4.01f, 18.15f, 22.19f),
        new(DsrP7EdgeKind.AkhMorn, 0, 25.23f, 42.63f, 46.67f),
        new(DsrP7EdgeKind.Gigaflare, 0, 49.70f, 75.86f, 79.91f),
        new(DsrP7EdgeKind.Exaflare, 1, 82.94f, 97.08f, 101.12f),
        new(DsrP7EdgeKind.AkhMorn, 1, 104.16f, 122.62f, 126.67f),
        new(DsrP7EdgeKind.Gigaflare, 1, 129.70f, 155.84f, 159.88f),
        new(DsrP7EdgeKind.Exaflare, 2, 162.92f, 177.07f, 181.10f),
        new(DsrP7EdgeKind.AkhMorn, 2, 184.14f, 203.68f, 207.69f),
    ];

    public static readonly IReadOnlyList<float> TrinitiesAt = [.. Edges.SelectMany(edge => new[] { edge.FirstTrinityAt, edge.SecondTrinityAt })];
    public const float TrinityHitsAfter = 1.07f;
    // From its hits.
    public const float TrinityLandsAfter = 0.31f;
    public const float ResistanceDownLasts = 37f;
    public const float VulnerabilityUpLasts = 60f;

    // Akh Morn's towers and Gigaflare's blasts, from their Edge's bar; the first of each come off bars of their own.
    public const float AkhMornSwingsAfter = 8.08f;
    public const float AkhMornHitsAgainAfter = 8.88f;
    public const float AkhMornEvery = 1.07f;
    public static readonly float[] GigaflareBlastsAfter = [8.7f, 12.7f, 16.7f];
    public const float GigaflareRadius = 14f;

    public const float MornAfahAt = 210.78f;
    // Where most parties that see Morn Afah's bar kill him: under it, before its first towers go off at 221.47.
    public const float FallsAt = 214.6f;
}
