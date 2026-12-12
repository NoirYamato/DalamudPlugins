using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ucob.P3BahamutPrime;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class UcobP3BahamutPrimeStateTests
{
    private static readonly IEnumerable<int> Seeds = Enumerable.Range(0, 200);

    // A multiplayer test can leave a hosting session installed, which would make every pick a seat's.
    [SetUp]
    public void PlaySolo()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = false;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    private static UcobP3BahamutPrimeState Roll(int seed, UcobP3BahamutPrimeStateOverrides? overrides = null, PartyRole player = MainTank)
        => new(new Rng(seed), overrides ?? new UcobP3BahamutPrimeStateOverrides(), player);

    // Megaflare marks three DPS, the fourth taking an Earth Shaker with both healers; the spreads go to both healers and
    // two of the marked, the stack to one of the marked.
    [Test]
    public void QuickmarchsRollsKeepTheirShapes()
    {
        var unmarked = new HashSet<PartyRole>();
        var spots = new HashSet<UcobP3Compass>();
        foreach (var seed in Seeds)
        {
            var state = Roll(seed);
            Assert.That(state.QuickmarchTwistersOn, Has.Count.EqualTo(UcobP3BahamutPrimeState.QuickmarchTwisters).And.Unique, $"seed {seed}");
            Assert.That(state.QuickmarchMarked, Has.Count.EqualTo(UcobP3BahamutPrimeState.QuickmarchMarkedCount).And.Unique
                .And.SubsetOf(UcobP3BahamutPrimeState.Dps), $"seed {seed}");
            Assert.That(state.QuickmarchSpreads, Has.Count.EqualTo(UcobP3BahamutPrimeState.QuickmarchSpreadCount).And.Unique, $"seed {seed}");
            Assert.That(state.QuickmarchSpreads.Except(UcobP3BahamutPrimeState.Healers).ToList(), Has.Count.EqualTo(2)
                .And.SubsetOf(state.QuickmarchMarked), $"seed {seed}");
            Assert.That(state.QuickmarchMarked, Does.Contain(state.QuickmarchStackOn), $"seed {seed}");
            Assert.That(state.QuickmarchShakers, Is.EquivalentTo(new[] { RegenHealer, ShieldHealer, state.QuickmarchUnmarked }), $"seed {seed}");
            Assert.That(state.QuickmarchTethers, Has.Count.EqualTo(UcobP3BahamutPrimeState.Tethers).And.Unique, $"seed {seed}");
            unmarked.Add(state.QuickmarchUnmarked);
            spots.Add(state.QuickmarchSpot);
        }
        Assert.That(unmarked, Is.EquivalentTo(UcobP3BahamutPrimeState.Dps));
        Assert.That(spots, Has.Count.EqualTo(8));
    }

    // A tank, a healer and two DPS take Megaflare's markers and the other four the towers; four Hypernovas on four
    // players.
    [Test]
    public void BlackfiresRollsKeepTheirShapes()
    {
        var spots = new HashSet<UcobP3Compass>();
        foreach (var seed in Seeds)
        {
            var state = Roll(seed);
            Assert.That(state.BlackfireMarked, Has.Count.EqualTo(UcobP3BahamutPrimeState.BlackfireMarkedCount).And.Unique, $"seed {seed}");
            Assert.That(state.BlackfireMarked.Count(UcobP3BahamutPrimeState.Tanks.Contains), Is.EqualTo(1), $"seed {seed}");
            Assert.That(state.BlackfireMarked.Count(UcobP3BahamutPrimeState.Healers.Contains), Is.EqualTo(1), $"seed {seed}");
            Assert.That(state.BlackfireMarked.Count(UcobP3BahamutPrimeState.Dps.Contains), Is.EqualTo(2), $"seed {seed}");
            Assert.That(state.BlackfireMarked, Does.Contain(state.BlackfireStackOn), $"seed {seed}");
            Assert.That(state.BlackfireHypernovas, Has.Count.EqualTo(UcobP3BahamutPrimeState.BlackfireHypernovaCount).And.Unique, $"seed {seed}");
            spots.Add(state.BlackfireNaelSpot);
        }
        Assert.That(spots, Has.Count.EqualTo(8));
    }

    [Test]
    public void FellruinsRollsKeepTheirShapes()
    {
        var quotes = new HashSet<UcobP3FellruinQuote>();
        var firsts = new HashSet<UcobP3Boss>();
        foreach (var seed in Seeds)
        {
            var state = Roll(seed);
            Assert.That(state.FellruinLinks, Is.EquivalentTo(Enum.GetValues<UcobP3Boss>()), $"seed {seed}");
            Assert.That(state.FellruinTethers, Has.Count.EqualTo(UcobP3BahamutPrimeState.Tethers).And.Unique, $"seed {seed}");
            Assert.That(state.FellruinMeteors, Has.Count.EqualTo(UcobP3BahamutPrimeState.FellruinMeteorCount).And.Unique, $"seed {seed}");
            Assert.That(state.FellruinLinkOf(state.FellruinLinks[0]), Is.EqualTo(WaymarkSlot.A), $"seed {seed}");
            Assert.That(state.FellruinLinkOf(state.FellruinLinks[2]), Is.EqualTo(WaymarkSlot.C), $"seed {seed}");
            quotes.Add(state.FellruinQuote);
            firsts.Add(state.FellruinLinks[0]);
        }
        Assert.That(quotes, Has.Count.EqualTo(2));
        Assert.That(firsts, Has.Count.EqualTo(3));
    }

    // Pinning one part's roll leaves every other as the seed had it.
    [Test]
    public void PinningOnePartLeavesTheOthersAlone()
    {
        foreach (var seed in Seeds)
        {
            var free = Roll(seed);
            var pinned = Roll(seed, new UcobP3BahamutPrimeStateOverrides { QuickmarchSpot = UcobP3Compass.S, BlackfireDivePin = CasterDps });
            Assert.That(pinned.QuickmarchSpot, Is.EqualTo(UcobP3Compass.S));
            Assert.That(pinned.BlackfireDive, Is.EqualTo(CasterDps));
            Assert.That(pinned.QuickmarchMarked, Is.EqualTo(free.QuickmarchMarked), $"seed {seed}");
            Assert.That(pinned.BlackfireMarked, Is.EqualTo(free.BlackfireMarked), $"seed {seed}");
            Assert.That(pinned.FellruinMeteors, Is.EqualTo(free.FellruinMeteors), $"seed {seed}");
            Assert.That(pinned.HeavensfallTowers, Is.EqualTo(free.HeavensfallTowers), $"seed {seed}");
            Assert.That(pinned.TenstrikeMeteors, Is.EqualTo(free.TenstrikeMeteors), $"seed {seed}");
            Assert.That(pinned.OctetDives, Is.EqualTo(free.OctetDives), $"seed {seed}");
        }
    }

    // The three on adjacent rim spots 45 degrees apart, clockwise in their order; two dive markers; one of the tower
    // layouts, each with towers under Nael and 22.5 degrees clockwise of her and none 22.5 degrees the other way; three
    // Hypernovas.
    [Test]
    public void HeavensfallsRollsKeepTheirShapes()
    {
        var spots = new HashSet<UcobP3Compass>();
        var turns = new HashSet<UcobP3Turn>();
        var layouts = new HashSet<string>();
        foreach (var seed in Seeds)
        {
            var state = Roll(seed);
            Assert.That(state.HeavensfallOrder, Is.EquivalentTo(Enum.GetValues<UcobP3Boss>()), $"seed {seed}");
            Assert.That(state.HeavensfallBearingOf(UcobP3Boss.Nael), Is.EqualTo(45f * (int)state.HeavensfallNaelSpot).Within(0.01f), $"seed {seed}");
            var bearings = state.HeavensfallOrder.Select(state.HeavensfallBearingOf).ToList();
            for (var next = 1; next < bearings.Count; next++)
                Assert.That(((bearings[next] - bearings[next - 1]) % 360f + 360f) % 360f, Is.EqualTo(45f).Within(0.01f), $"seed {seed}");
            Assert.That(state.HeavensfallDives, Has.Count.EqualTo(UcobP3BahamutPrimeState.HeavensfallDiveCount).And.Unique, $"seed {seed}");
            Assert.That(state.HeavensfallTwisters, Has.Count.EqualTo(UcobP3BahamutPrimeState.HeavensfallTwisterCount).And.Unique, $"seed {seed}");
            Assert.That(state.HeavensfallPuddles, Has.Count.EqualTo(UcobP3BahamutPrimeState.HeavensfallPuddleCount).And.Unique, $"seed {seed}");
            Assert.That(state.HeavensfallTowers, Has.Count.EqualTo(8).And.Unique.And.Contains(0).And.Contains(1)
                .And.Not.Contains(UcobP3BahamutPrimeState.HeavensfallSlots - 1), $"seed {seed}");
            Assert.That(state.HeavensfallTowers.Count(slot => slot is > 1 and < 8), Is.EqualTo(2), $"seed {seed}");
            Assert.That(state.HeavensfallHypernovas, Has.Count.EqualTo(UcobP3BahamutPrimeState.HeavensfallHypernovaCount).And.Unique, $"seed {seed}");
            spots.Add(state.HeavensfallNaelSpot);
            turns.Add(state.HeavensfallTurn);
            layouts.Add(string.Join(",", state.HeavensfallTowers));
        }
        Assert.That(spots, Has.Count.EqualTo(8));
        Assert.That(turns, Has.Count.EqualTo(2));
        Assert.That(layouts, Has.Count.GreaterThan(30));
    }

    // The same three hatch markers both times; the Meteor Streams on the DPS, then the healers, then the tanks; four
    // Earth Shakers, then the other four.
    [Test]
    public void TenstrikesRollsKeepTheirShapes()
    {
        foreach (var seed in Seeds)
        {
            var state = Roll(seed);
            Assert.That(state.TenstrikeHatches, Has.Count.EqualTo(UcobP3BahamutPrimeState.TenstrikeHatchCount).And.Unique, $"seed {seed}");
            Assert.That(state.TenstrikeMeteors.Take(4), Is.EquivalentTo(UcobP3BahamutPrimeState.Dps), $"seed {seed}");
            Assert.That(state.TenstrikeMeteors.Skip(4).Take(2), Is.EquivalentTo(UcobP3BahamutPrimeState.Healers), $"seed {seed}");
            Assert.That(state.TenstrikeMeteors.Skip(6), Is.EquivalentTo(UcobP3BahamutPrimeState.Tanks), $"seed {seed}");
            Assert.That(state.TenstrikeShakers, Has.Count.EqualTo(UcobP3BahamutPrimeState.TenstrikeShakerCount).And.Unique, $"seed {seed}");
            Assert.That(state.TenstrikeShakers.Concat(state.TenstrikeSecondShakers), Is.EquivalentTo(PerRole.All), $"seed {seed}");
        }
    }

    // The eight on the rim once each; every seat one dive marker, Bahamut's on the caster; four towers; Megaflare's
    // markers on a tank, a healer and two DPS, its stack on one of them; the dragons dive round the rim from him,
    // clockwise when he stands on an intercardinal and counter-clockwise on a cardinal; the limit break on.
    [Test]
    public void GrandOctetsRollsKeepTheirShapes()
    {
        var spots = new HashSet<int>();
        foreach (var seed in Seeds)
        {
            var state = Roll(seed);
            Assert.That(state.OctetRim, Is.EquivalentTo(Enum.GetValues<UcobP3Flier>()), $"seed {seed}");
            Assert.That(state.OctetDives, Is.EquivalentTo(PerRole.All), $"seed {seed}");
            Assert.That(state.OctetDiveOf(UcobP3OctetDive.Bahamut), Is.EqualTo(CasterDps), $"seed {seed}");
            Assert.That(state.OctetTowers, Has.Count.EqualTo(UcobP3BahamutPrimeState.OctetTowerCount).And.Unique.And.Ordered, $"seed {seed}");
            Assert.That(state.OctetMarked, Has.Count.EqualTo(UcobP3BahamutPrimeState.OctetMarkedCount).And.Unique, $"seed {seed}");
            Assert.That(state.OctetMarked.Count(UcobP3BahamutPrimeState.Tanks.Contains), Is.EqualTo(1), $"seed {seed}");
            Assert.That(state.OctetMarked.Count(UcobP3BahamutPrimeState.Healers.Contains), Is.EqualTo(1), $"seed {seed}");
            Assert.That(state.OctetMarked.Count(UcobP3BahamutPrimeState.Dps.Contains), Is.EqualTo(2), $"seed {seed}");
            Assert.That(state.OctetMarked, Does.Contain(state.OctetStackOn), $"seed {seed}");
            Assert.That(state.OctetTwisters, Has.Count.EqualTo(UcobP3BahamutPrimeState.OctetTwisterCount).And.Unique, $"seed {seed}");
            Assert.That(state.OctetTankLimitBreak3, Is.True, $"seed {seed}");
            var his = state.OctetSpotOf(UcobP3Flier.Bahamut);
            var turn = his % 2 == 1 ? 1 : -1;
            Assert.That(state.OctetTurn, Is.EqualTo(turn), $"seed {seed}");
            var dragons = state.OctetDragonSpots;
            Assert.That(dragons.Select(spot => state.OctetRim[spot]).ToList(), Has.Count.EqualTo(UcobP3BahamutPrimeState.OctetDragons)
                .And.None.EqualTo(UcobP3Flier.Bahamut).And.None.EqualTo(UcobP3Flier.Nael).And.None.EqualTo(UcobP3Flier.Twintania), $"seed {seed}");
            Assert.That(dragons.Select(spot => ((spot - his) * turn % 8 + 8) % 8), Is.Ordered.And.Unique, $"seed {seed}");
            spots.Add(his);
        }
        Assert.That(spots, Has.Count.EqualTo(8));
    }

    [Test]
    public void YourSecondHalfPicksMarkYouOrPassYouBy()
    {
        var overrides = new UcobP3BahamutPrimeStateOverrides
        {
            HeavensfallNaelSpot = UcobP3Compass.E,
            HeavensfallTurn = UcobP3Turn.CounterClockwise,
            OctetBahamutSpot = UcobP3Compass.SW,
            OctetTankLimitBreak3 = false,
        };
        overrides.HeavensfallDive.Mine = UcobP3Mark.Marked;
        overrides.TenstrikeHatch.Mine = UcobP3Mark.NotMarked;
        overrides.TenstrikeShaker.Mine = UcobP3Mark.Marked;
        overrides.OctetDive.Mine = UcobP3OctetDive.ThirdDragon;
        overrides.OctetMegaflare.Mine = UcobP3Mark.Marked;
        foreach (var seed in Seeds)
        {
            var state = Roll(seed, overrides, PhysRangedDps);
            Assert.That(state.HeavensfallNaelSpot, Is.EqualTo(UcobP3Compass.E), $"seed {seed}");
            Assert.That(state.HeavensfallTurn, Is.EqualTo(UcobP3Turn.CounterClockwise), $"seed {seed}");
            Assert.That(state.HeavensfallDives, Does.Contain(PhysRangedDps), $"seed {seed}");
            Assert.That(state.TenstrikeHatches, Does.Not.Contain(PhysRangedDps), $"seed {seed}");
            Assert.That(state.TenstrikeShakers, Does.Contain(PhysRangedDps), $"seed {seed}");
            Assert.That(state.OctetDiveOf(UcobP3OctetDive.ThirdDragon), Is.EqualTo(PhysRangedDps), $"seed {seed}");
            Assert.That(state.OctetDiveOf(UcobP3OctetDive.Bahamut), Is.EqualTo(CasterDps), $"seed {seed}");
            Assert.That(state.OctetMarked, Does.Contain(PhysRangedDps), $"seed {seed}");
            Assert.That(state.OctetSpotOf(UcobP3Flier.Bahamut), Is.EqualTo((int)UcobP3Compass.SW), $"seed {seed}");
            Assert.That(state.OctetTankLimitBreak3, Is.False, $"seed {seed}");
        }
    }

    // Set to Bahamut's dive marker in Grand Octet, the player takes it from the caster, who takes another.
    [Test]
    public void APickOfBahamutsOctetDiveTakesItFromTheCaster()
    {
        var overrides = new UcobP3BahamutPrimeStateOverrides();
        overrides.OctetDive.Mine = UcobP3OctetDive.Bahamut;
        foreach (var seed in Seeds)
        {
            var state = Roll(seed, overrides, MainTank);
            Assert.That(state.OctetDiveOf(UcobP3OctetDive.Bahamut), Is.EqualTo(MainTank), $"seed {seed}");
            Assert.That(state.OctetDives, Is.EquivalentTo(PerRole.All), $"seed {seed}");
        }
    }

    [Test]
    public void EveryOctetDivePickIsDealt()
    {
        PerRole.ForceSeats = true;
        var overrides = new UcobP3BahamutPrimeStateOverrides();
        var picks = new[] { CasterDps, MainTank, ShieldHealer, MeleeDpsB, OffTank, PhysRangedDps, MeleeDpsA, RegenHealer };
        for (var dive = 0; dive < picks.Length; dive++) overrides.OctetDive[picks[dive]] = (UcobP3OctetDive)dive;
        Assert.That(overrides.Validate().Problems, Is.Empty);
        foreach (var seed in Seeds)
            Assert.That(Roll(seed, overrides).OctetDives, Is.EqualTo(picks), $"seed {seed}");
    }

    [Test]
    public void ClashingSecondHalfSeatPicksAreConflicts()
    {
        PerRole.ForceSeats = true;
        var overrides = new UcobP3BahamutPrimeStateOverrides();
        overrides.HeavensfallDive[MainTank] = UcobP3Mark.Marked;
        overrides.HeavensfallDive[OffTank] = UcobP3Mark.Marked;
        overrides.HeavensfallDive[RegenHealer] = UcobP3Mark.Marked;
        foreach (var seat in new[] { MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA })
            overrides.TenstrikeShaker[seat] = UcobP3Mark.NotMarked;
        overrides.OctetDive[MeleeDpsA] = UcobP3OctetDive.Nael;
        overrides.OctetDive[MeleeDpsB] = UcobP3OctetDive.Nael;
        overrides.OctetMegaflare[MainTank] = UcobP3Mark.Marked;
        overrides.OctetMegaflare[OffTank] = UcobP3Mark.Marked;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(4));
    }

    [Test]
    public void YourPicksMarkYouOrPassYouBy()
    {
        var overrides = new UcobP3BahamutPrimeStateOverrides();
        overrides.QuickmarchMegaflare.Mine = UcobP3Mark.NotMarked;
        overrides.QuickmarchTether.Mine = UcobP3Mark.Marked;
        overrides.BlackfireDive.Mine = UcobP3Mark.Marked;
        overrides.BlackfireMegaflare.Mine = UcobP3Mark.Marked;
        overrides.FellruinTether.Mine = UcobP3Mark.NotMarked;
        foreach (var seed in Seeds)
        {
            var state = Roll(seed, overrides, CasterDps);
            Assert.That(state.QuickmarchMarked, Does.Not.Contain(CasterDps), $"seed {seed}");
            Assert.That(state.QuickmarchTethers, Does.Contain(CasterDps), $"seed {seed}");
            Assert.That(state.BlackfireDive, Is.EqualTo(CasterDps), $"seed {seed}");
            Assert.That(state.BlackfireMarked, Does.Contain(CasterDps), $"seed {seed}");
            Assert.That(state.FellruinTethers, Does.Not.Contain(CasterDps), $"seed {seed}");
        }
    }

    // A tank or healer is never given Quickmarch's Megaflare marker, whatever its row says.
    [Test]
    public void ANonDpsQuickmarchMegaflarePickIsIgnored()
    {
        var overrides = new UcobP3BahamutPrimeStateOverrides();
        overrides.QuickmarchMegaflare.Mine = UcobP3Mark.Marked;
        foreach (var seed in Seeds)
            Assert.That(Roll(seed, overrides, RegenHealer).QuickmarchMarked, Is.SubsetOf(UcobP3BahamutPrimeState.Dps), $"seed {seed}");
    }

    [Test]
    public void EverySeatPickIsDealt()
    {
        PerRole.ForceSeats = true;
        var overrides = new UcobP3BahamutPrimeStateOverrides();
        overrides.QuickmarchMegaflare[MeleeDpsA] = UcobP3Mark.NotMarked;
        overrides.QuickmarchTether[RegenHealer] = UcobP3Mark.Marked;
        overrides.QuickmarchTether[PhysRangedDps] = UcobP3Mark.Marked;
        overrides.BlackfireMegaflare[OffTank] = UcobP3Mark.Marked;
        overrides.BlackfireMegaflare[ShieldHealer] = UcobP3Mark.Marked;
        overrides.BlackfireMegaflare[MeleeDpsB] = UcobP3Mark.Marked;
        overrides.BlackfireMegaflare[CasterDps] = UcobP3Mark.Marked;
        Assert.That(overrides.Validate().Problems, Is.Empty);
        foreach (var seed in Seeds)
        {
            var state = Roll(seed, overrides);
            Assert.That(state.QuickmarchMarked, Is.EquivalentTo(new[] { MeleeDpsB, PhysRangedDps, CasterDps }), $"seed {seed}");
            Assert.That(state.QuickmarchTethers, Is.EquivalentTo(new[] { RegenHealer, PhysRangedDps }), $"seed {seed}");
            Assert.That(state.BlackfireMarked, Is.EquivalentTo(new[] { OffTank, ShieldHealer, MeleeDpsB, CasterDps }), $"seed {seed}");
        }
    }

    [Test]
    public void ClashingSeatPicksAreConflicts()
    {
        PerRole.ForceSeats = true;
        var overrides = new UcobP3BahamutPrimeStateOverrides();
        overrides.QuickmarchMegaflare[MainTank] = UcobP3Mark.Marked;
        overrides.QuickmarchTether[MeleeDpsA] = UcobP3Mark.Marked;
        overrides.QuickmarchTether[MeleeDpsB] = UcobP3Mark.Marked;
        overrides.QuickmarchTether[CasterDps] = UcobP3Mark.Marked;
        overrides.BlackfireDive[MainTank] = UcobP3Mark.Marked;
        overrides.BlackfireDive[OffTank] = UcobP3Mark.Marked;
        overrides.BlackfireMegaflare[RegenHealer] = UcobP3Mark.NotMarked;
        overrides.BlackfireMegaflare[ShieldHealer] = UcobP3Mark.NotMarked;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(4));
    }

    // Solo the player's rows can't clash with themselves.
    [Test]
    public void SoloPicksAreNeverConflicts()
    {
        var overrides = new UcobP3BahamutPrimeStateOverrides();
        overrides.QuickmarchMegaflare.Mine = UcobP3Mark.Marked;
        overrides.BlackfireMegaflare.Mine = UcobP3Mark.NotMarked;
        overrides.FellruinTether.Mine = UcobP3Mark.Marked;
        Assert.That(overrides.Validate().Problems, Is.Empty);
    }
}
