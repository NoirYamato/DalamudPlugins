using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P1TheVault;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.DsrP1TheVaultHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat through the whole of P1 (DsrP1TheVaultHuman has how it plays).
public class DsrP1TheVaultLpduHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 4);

    private static readonly PartyRole[] Dps = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values(0f, 0.25f, 0.5f)] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<DsrP1HumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP1HumanPlay(seat, pace, late, k % 2, 90f * k + 45f), 101 * k + 17 + (int)seat);
        runs.AssertNoneLostBut();
    }

    // Marked in either set, it takes any of the four spots, and the bots the three it leaves.
    [Test]
    public void AHumanTakingAnySlashSpotLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] bool firstSet)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var beam in Enumerable.Range(0, 4))
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new DsrP1HumanPlay(seat, DsrP1HumanPace.Walking, late, 1f, 90f * beam, Beam: beam), 211 * beam + (int)seat, o =>
            {
                o.FirstBeams[seat] = firstSet;
                o.Parts = DsrP1TheVaultPart.HyperdimensionalSlash;
            });
        runs.AssertNoneLostBut();
    }

    // Closer in than the bots go, where a line on the next spot passes under 5 y from it.
    [Test]
    public void AHumanTakingItsSlashSpotCloseInLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] bool firstSet)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var beam in Enumerable.Range(0, 4))
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
            Add(runs, new DsrP1HumanPlay(seat, DsrP1HumanPace.Walking, late, late, 90f * beam + 45f, Beam: beam, CloseIn: true), 223 * beam + (int)seat, o =>
            {
                o.FirstBeams[seat] = firstSet;
                o.Parts = DsrP1TheVaultPart.HyperdimensionalSlash;
            });
        runs.AssertNoneLostBut();
    }

    // Grinnaux casts the second Faith Unmoving wherever his tank left him, and the bots aim their landing from there.
    [Test]
    public void AMainTankLeavingGrinnauxOffTheMiddleLosesNobody([Values(3f, 5f, 6f)] float off, [Values(0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f)] float bearing)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var marker in new[] { PlaystationMarker.Square, PlaystationMarker.Cross })
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new DsrP1HumanPlay(MainTank, DsrP1HumanPace.Walking, late, GrinnauxOff: off, GrinnauxBearing: bearing), 601 + (int)bearing, o =>
            {
                o.Marker[MainTank] = marker;
                o.Parts = DsrP1TheVaultPart.Heavensflame;
            });
        runs.AssertNoneLostBut();
    }

    // The two circles are nobody's by seat: it goes to either side and its partner to the other.
    [Test]
    public void AHumanWithACircleOnEitherSideLosesNobody([ValueSource(nameof(Dps))] PartyRole seat, [Values] bool west, [Values(0f, 0.5f)] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var partner in Dps.Where(role => role != seat))
            Add(runs, new DsrP1HumanPlay(seat, DsrP1HumanPace.Walking, late, 1f, 120f * (int)partner, CircleGoesWest: west), 307 + (int)partner, o =>
            {
                o.Marker[seat] = PlaystationMarker.Circle;
                o.Marker[partner] = PlaystationMarker.Circle;
                o.Parts = DsrP1TheVaultPart.Heavensflame;
            });
        runs.AssertNoneLostBut();
    }

    // It steps in on either side of Charibert, and its partner on the other.
    [Test]
    public void AHumanBaitingOnEitherSideLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] bool west)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP1HumanPlay(seat, DsrP1HumanPace.Walking, late, k % 2, 90f * k, BaitsWest: west), 401 + k,
                o => o.Parts = DsrP1TheVaultPart.PureOfHeart);
        runs.AssertNoneLostBut();
    }

    // Every wall Adelphel comes back at, both ways round, as either tank and as one of the group.
    [Test]
    public void AHumanFindsTheSafeCornerFromEveryWall([Values(MainTank, OffTank, CasterDps)] PartyRole seat, [Values] DsrP1Wall wall, [Values] DsrP1Turn dashes)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new DsrP1HumanPlay(seat, DsrP1HumanPace.Walking, late, 1f, 90f * (int)wall), 503 + (int)wall, o =>
            {
                o.Wall = wall;
                o.Dashes = dashes;
                o.Parts = DsrP1TheVaultPart.ShiningBlade;
            });
        runs.AssertNoneLostBut();
    }

    private static void Add(TeaP1HumanRuns runs, DsrP1HumanPlay play, int seed, Action<DsrP1TheVaultStateOverrides>? pin = null)
    {
        var (run, human) = Play(play, seed, pin);
        runs.Add($"seed {seed}, {play}", run, human.Problems);
    }
}
