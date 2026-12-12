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
        }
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
