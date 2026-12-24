using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P2KingThordan;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.DsrP2KingThordanHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat through the whole of P2 (DsrP2KingThordanHuman has how it plays).
public class DsrP2KingThordanLpduHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 4);

    private static readonly PartyRole[] NotTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values(0f, 0.25f, 0.5f)] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<DsrP2HumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP2HumanPlay(seat, pace, late, k % 2, 90f * k + 45f), 101 * k + 17 + (int)seat);
        runs.AssertNoneLostBut();
    }

    // Every line the dives leave, with the rings from every cardinal: each angle its group's end can make with them.
    [Test]
    public void AHumanWalksInBehindEveryRing([Values(MainTank, ShieldHealer, MeleeDpsA, CasterDps)] PartyRole seat, [Values] DsrP2Line line, [Values] DsrP2Cardinal impact)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new DsrP2HumanPlay(seat, DsrP2HumanPace.Walking, late, late, 90f * (int)impact), 211 + 7 * (int)line, o =>
            {
                o.SafeLine = line;
                o.HeavyImpact = impact;
                o.Parts = DsrP2KingThordanPart.StrengthOfTheWard;
            });
        runs.AssertNoneLostBut();
    }

    // Marked, it takes any of the three spots, and the bots the two it leaves.
    [Test]
    public void AHumanTakingItsLeapAnywhereLosesNobody([ValueSource(nameof(NotTanks))] PartyRole seat, [Values(97f, -97f, 180f)] float leaps)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.5f })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP2HumanPlay(seat, DsrP2HumanPace.Walking, late, k % 2, 90f * k, Leaps: leaps), 307 + k, o =>
            {
                o.Leap[seat] = true;
                o.Parts = DsrP2KingThordanPart.SkywardLeap;
            });
        runs.AssertNoneLostBut();
    }

    // Unmarked, it takes any of the three towers under King Thordan.
    [Test]
    public void AHumanSharingTheTowersAnyWayLosesNobody([ValueSource(nameof(NotTanks))] PartyRole seat, [Values(0f, 45f, -45f)] float shares)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.5f })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP2HumanPlay(seat, DsrP2HumanPace.Walking, late, k % 2, 90f * k, Shares: shares), 401 + k, o =>
            {
                o.Leap[seat] = false;
                o.Parts = DsrP2KingThordanPart.SkywardLeap;
            });
        runs.AssertNoneLostBut();
    }

    // Either paladin's tether, taken across or up its own side.
    [Test]
    public void AHumanTankWithEitherTetherLosesNobody([Values(MainTank, OffTank)] PartyRole seat, [Values(17f, -17f)] float end, [Values] bool uncrossed)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP2HumanPlay(seat, DsrP2HumanPace.Walking, late, TankEnd: end, StaysUncrossed: uncrossed), 503 + k,
                o => o.Parts = DsrP2KingThordanPart.SkywardLeap);
        runs.AssertNoneLostBut();
    }

    // Every corner Ser Zephirin takes, both ways round, with either sword or none.
    [Test]
    public void AHumanFindsItsSideInSanctity([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] DsrP2Sword sword, [Values] DsrP2Turn blades)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.5f })
        foreach (var corner in Enum.GetValues<DsrP2Corner>())
            Add(runs, new DsrP2HumanPlay(seat, DsrP2HumanPace.Walking, late, late, 90f * (int)corner), 601 + (int)corner, o =>
            {
                o.Zephirin = corner;
                o.Blades = blades;
                o.Sword[seat] = sword;
                o.Parts = DsrP2KingThordanPart.SanctityOfTheWard;
            });
        runs.AssertNoneLostBut();
    }

    // Its role partner has the sword on the wrong side, and it changes places with them.
    [Test]
    public void AHumanChangesPlacesWithItsPartnersSword([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values(0f, 0.5f)] float late)
    {
        var runs = new TeaP1HumanRuns();
        var partner = DsrLpdu.RolePartner(seat);
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP2HumanPlay(seat, DsrP2HumanPace.Walking, late), 701 + k, o =>
            {
                o.Sword[partner] = DsrLpdu.InGroupOne(partner) ? DsrP2Sword.Second : DsrP2Sword.First;
                o.Sword[seat] = DsrP2Sword.None;
                o.Parts = DsrP2KingThordanPart.SanctityOfTheWard;
            });
        runs.AssertNoneLostBut();
    }

    // With Prey, beside each of the three it can fall with, and beside those three without it.
    [Test]
    public void AHumanWithPreyRunsClearOfTheOther([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values(0f, 0.25f, 0.5f)] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var other in PerRole.All.Where(role => role != seat && DsrP2KingThordanState.IsASupport(role) == DsrP2KingThordanState.IsASupport(seat)))
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP2HumanPlay(seat, DsrP2HumanPace.Walking, late, k % 2, 90f * k + 45f), 809 + 13 * k + (int)other, o =>
            {
                o.Prey[seat] = true;
                o.Prey[other] = true;
                o.Parts = DsrP2KingThordanPart.PreyAndComets;
            });
        runs.AssertNoneLostBut();
    }

    // Both of its quadrant's towers are outer ones, and it takes the one meant for whoever shares the quadrant.
    [Test]
    public void AHumanTakingItsPartnersTowerLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] bool prey)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP2HumanPlay(seat, DsrP2HumanPace.Walking, late, TakesTheOther: true), 1103 + k, o =>
            {
                o.Prey[seat] = prey;
                o.Quadrant[seat] = DsrP2QuadrantTowers.Two;
                o.Parts = DsrP2KingThordanPart.PreyAndComets;
            });
        runs.AssertNoneLostBut();
    }

    // The main tank holds him on any side: the party stands across from it at the pull and before the Heel.
    [Test]
    public void AHumanTankHoldsHimOnAnySide([Values(0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f)] float bearing, [Values(0f, 0.5f)] float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var part in new[] { DsrP2KingThordanPart.Pull, DsrP2KingThordanPart.QuagaAndHeel })
        foreach (var k in Enumerable.Range(0, HumanSeeds))
            Add(runs, new DsrP2HumanPlay(MainTank, DsrP2HumanPace.Walking, late, TankBearing: bearing), 1201 + k, o => o.Parts = part);
        runs.AssertNoneLostBut();
    }

    // Without Prey, on any inner tower that is there and in any corner after it.
    [Test]
    public void AHumanOnAnyInnerTowerAndInAnyCornerLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values(45f, -45f, 135f, -135f)] float inner)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var corner in new int?[] { null, 0, 1, 2, 3 })
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new DsrP2HumanPlay(seat, DsrP2HumanPace.Walking, late, late, 90f * (corner ?? 0), Inner: inner, Corner: corner), 907 + (corner ?? 5), o =>
            {
                o.PreyOn = DsrP2KingThordanState.IsASupport(seat) ? DsrP2PreyOn.Dps : DsrP2PreyOn.Supports;
                o.Quadrant[seat] = DsrP2QuadrantTowers.One;
                o.Parts = DsrP2KingThordanPart.PreyAndComets;
            });
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanStepsToTheSideHeSwungFirst([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] DsrP2Swing first, [Values] DsrP2Swing second)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.5f })
            Add(runs, new DsrP2HumanPlay(seat, DsrP2HumanPace.Walking, late, late, 90f), 1009, o =>
            {
                o.FirstSwing = first;
                o.SecondSwing = second;
                o.Parts = DsrP2KingThordanPart.UltimateEnd;
            });
        runs.AssertNoneLostBut();
    }

    // It has no invulnerability, Provoke or cooldown to press, and is asked for none.
    [Test]
    public void ATanksSeatOnAnotherJobLivesThroughEveryBuster([Values(MainTank, OffTank)] PartyRole seat)
    {
        var (run, _) = Play(new DsrP2HumanPlay(seat, DsrP2HumanPace.Walking, 0.25f, Job: JobId.Dragoon), 7);
        Assert.That(run.Passed, run.ToString);
    }

    private static void Add(TeaP1HumanRuns runs, DsrP2HumanPlay play, int seed, Action<DsrP2KingThordanStateOverrides>? pin = null)
    {
        var (run, human) = Play(play, seed, pin);
        runs.Add($"seed {seed}, {play}", run, human.Problems);
    }
}
