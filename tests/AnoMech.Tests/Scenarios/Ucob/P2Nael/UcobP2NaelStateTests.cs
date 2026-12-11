using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ucob;
using AnoMech.Scenarios.Ucob.P2Nael;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class UcobP2NaelStateTests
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

    [Test]
    public void TheDragonsFlyToTheFiveSpotsTicked()
    {
        var overrides = new UcobP2NaelStateOverrides { Dragons = UcobP2RimSpots.N | UcobP2RimSpots.E | UcobP2RimSpots.S | UcobP2RimSpots.W | UcobP2RimSpots.NW };
        Assert.That(overrides.Validate().Problems, Is.Empty);
        var kinds = new HashSet<UcobDragon>();
        foreach (var seed in Seeds)
        {
            var state = new UcobP2NaelState(new Rng(seed), overrides, MainTank);
            Assert.That(state.DragonSpots.Values, Is.EquivalentTo(new[] { 0, 2, 4, 6, 7 }), $"seed {seed}");
            kinds.Add(state.DragonSpots.First(dragon => dragon.Value == 0).Key);
        }
        Assert.That(kinds, Has.Count.EqualTo(5), "which dragon takes which spot stays random");
    }

    [TestCase(UcobP2RimSpots.N | UcobP2RimSpots.E | UcobP2RimSpots.S)]
    [TestCase(UcobP2RimSpots.N | UcobP2RimSpots.NE | UcobP2RimSpots.E | UcobP2RimSpots.SE | UcobP2RimSpots.S | UcobP2RimSpots.SW)]
    public void TickingOtherThanFiveDragonSpotsIsAConflictAndLeavesThePatternToTheRun(UcobP2RimSpots spots)
    {
        var overrides = new UcobP2NaelStateOverrides { Dragons = spots };
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        var state = new UcobP2NaelState(new Rng(7), overrides, MainTank);
        Assert.That(state.DragonSpots.Values.Distinct().Count(), Is.EqualTo(5));
    }

    [Test]
    public void NoDragonSpotTickedIsNoConflict()
        => Assert.That(new UcobP2NaelStateOverrides().Validate().Problems, Is.Empty);

    [Test]
    public void YourThunderPutsYouInThatPair()
    {
        foreach (var thunder in Enum.GetValues<UcobP2Thunder>())
        {
            var overrides = new UcobP2NaelStateOverrides();
            overrides.Thunder.Mine = thunder;
            foreach (var seed in Seeds)
            {
                var state = new UcobP2NaelState(new Rng(seed), overrides, MeleeDpsB);
                Assert.That(state.Thunders[(int)thunder], Does.Contain(MeleeDpsB), $"{thunder}, seed {seed}");
                ExpectEveryoneOnce(state.Thunders, $"{thunder}, seed {seed}");
            }
        }
    }

    [Test]
    public void YourDoomGivesYouThatRoundAndTimer()
    {
        foreach (var doom in Enum.GetValues<UcobP2Doom>())
        {
            var overrides = new UcobP2NaelStateOverrides();
            overrides.Doom.Mine = doom;
            var (round, index) = doom switch
            {
                UcobP2Doom.FirstSix => (0, 0), UcobP2Doom.FirstTen => (0, 1),
                UcobP2Doom.SecondSix => (1, 0), UcobP2Doom.SecondTen => (1, 1), UcobP2Doom.SecondSixteen => (1, 2),
                UcobP2Doom.ThirdSix => (2, 0), UcobP2Doom.ThirdTen => (2, 1), _ => (2, 2),
            };
            foreach (var seed in Seeds)
            {
                var state = new UcobP2NaelState(new Rng(seed), overrides, RegenHealer);
                Assert.That(state.Dooms[round][index], Is.EqualTo(RegenHealer), $"{doom}, seed {seed}");
                Assert.That(state.Dooms.Select(set => set.Count), Is.EqualTo(UcobP2NaelState.DoomsPerRound), $"{doom}, seed {seed}");
                ExpectEveryoneOnce(state.Dooms, $"{doom}, seed {seed}");
            }
        }
    }

    [Test]
    public void YourFireMarksYouThenOrNever()
    {
        foreach (var fire in Enum.GetValues<UcobP2Fire>())
        {
            var overrides = new UcobP2NaelStateOverrides();
            overrides.Fire.Mine = fire;
            foreach (var seed in Seeds)
            {
                var state = new UcobP2NaelState(new Rng(seed), overrides, CasterDps);
                if (fire == UcobP2Fire.None) Assert.That(state.Fires, Does.Not.Contain(CasterDps), $"seed {seed}");
                else Assert.That(state.Fires[(int)fire], Is.EqualTo(CasterDps), $"{fire}, seed {seed}");
                Assert.That(state.Fires.Distinct().Count(), Is.EqualTo(UcobP2NaelState.Fireballs), $"{fire}, seed {seed}");
            }
        }
    }

    [Test]
    public void EverySeatPickIsDealt()
    {
        PerRole.ForceSeats = true;
        var overrides = new UcobP2NaelStateOverrides();
        overrides.Thunder[MainTank] = UcobP2Thunder.Third;
        overrides.Thunder[OffTank] = UcobP2Thunder.Third;
        overrides.Doom[MainTank] = UcobP2Doom.FirstSix;
        overrides.Doom[OffTank] = UcobP2Doom.FirstTen;
        overrides.Doom[MeleeDpsA] = UcobP2Doom.ThirdSixteen;
        overrides.Fire[ShieldHealer] = UcobP2Fire.First;
        overrides.Fire[RegenHealer] = UcobP2Fire.None;
        overrides.Fire[CasterDps] = UcobP2Fire.None;
        overrides.Fire[PhysRangedDps] = UcobP2Fire.Fourth;
        overrides.DiveMarker[MeleeDpsB] = UcobP2DiveMarker.Third;
        Assert.That(overrides.Validate().Problems, Is.Empty);
        foreach (var seed in Seeds)
        {
            var state = new UcobP2NaelState(new Rng(seed), overrides, MainTank);
            Assert.That(state.Thunders[2], Is.EquivalentTo(new[] { MainTank, OffTank }), $"seed {seed}");
            Assert.That(state.Dooms[0], Is.EqualTo(new[] { MainTank, OffTank }), $"seed {seed}");
            Assert.That(state.Dooms[2][2], Is.EqualTo(MeleeDpsA), $"seed {seed}");
            Assert.That((state.Fires[0], state.Fires[3]), Is.EqualTo((ShieldHealer, PhysRangedDps)), $"seed {seed}");
            Assert.That(state.Fires, Does.Not.Contain(RegenHealer).And.Not.Contain(CasterDps), $"seed {seed}");
            Assert.That(state.Fires.Distinct().Count(), Is.EqualTo(UcobP2NaelState.Fireballs), $"seed {seed}");
            Assert.That(state.ForcedDiveMarkers, Is.EquivalentTo(new Dictionary<PartyRole, int?> { [MeleeDpsB] = 2 }), $"seed {seed}");
            ExpectEveryoneOnce(state.Thunders, $"seed {seed}");
            ExpectEveryoneOnce(state.Dooms, $"seed {seed}");
        }
    }

    [Test]
    public void ClashingSeatPicksAreConflicts()
    {
        PerRole.ForceSeats = true;
        var overrides = new UcobP2NaelStateOverrides();
        foreach (var seat in new[] { MainTank, OffTank, RegenHealer }) overrides.Thunder[seat] = UcobP2Thunder.First;
        overrides.Doom[MeleeDpsA] = UcobP2Doom.SecondTen;
        overrides.Doom[MeleeDpsB] = UcobP2Doom.SecondTen;
        overrides.Fire[CasterDps] = UcobP2Fire.Second;
        overrides.Fire[PhysRangedDps] = UcobP2Fire.Second;
        foreach (var seat in new[] { MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA }) overrides.Fire[seat] = UcobP2Fire.None;
        overrides.DiveMarker[MainTank] = UcobP2DiveMarker.First;
        overrides.DiveMarker[OffTank] = UcobP2DiveMarker.First;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(5));
    }

    // Solo the player's row can't clash with itself.
    [Test]
    public void SoloPicksAreNeverConflicts()
    {
        var overrides = new UcobP2NaelStateOverrides();
        overrides.Thunder.Mine = UcobP2Thunder.Fourth;
        overrides.Fire.Mine = UcobP2Fire.None;
        overrides.DiveMarker.Mine = UcobP2DiveMarker.First;
        Assert.That(overrides.Validate().Problems, Is.Empty);
    }

    // The pinned order deals M1, then caster, then H2; the healer's pick takes the second marker, and a None passes M1 by.
    // A headless run reads the seat rows.
    [TestCase(UcobP2DiveMarker.Second, RegenHealer, new[] { MeleeDpsA, RegenHealer, CasterDps })]
    [TestCase(UcobP2DiveMarker.None, MeleeDpsA, new[] { CasterDps, ShieldHealer, MeleeDpsB })]
    public void YourDiveMarkerIsDealtToYou(UcobP2DiveMarker marker, PartyRole player, PartyRole[] expected)
    {
        SimTimeline? timeline = null;
        var roleById = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(UcobP2NaelScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                var overrides = (UcobP2NaelStateOverrides)o;
                overrides.DiveMarkers = [MeleeDpsA, CasterDps, ShieldHealer, MeleeDpsB, PhysRangedDps, RegenHealer, MainTank, OffTank];
                overrides.DiveMarker[player] = marker;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                if (roleById.Count == 0)
                    foreach (var role in PerRole.All) roleById[p.Member(role)!.EntityId.ToString("X8")] = role;
            },
        });
        Assert.That(run.Passed, run.ToString);
        var marked = timeline!.Rows
            .Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x22" && r["p"].StartsWith($"0x{UcobConstants.LockonId.Divebomb:X},"))
            .OrderBy(r => float.Parse(r["t"], CultureInfo.InvariantCulture))
            .Select(r => roleById[r["actor"]])
            .ToArray();
        Assert.That(marked, Is.EqualTo(expected));
    }

    private static void ExpectEveryoneOnce(IReadOnlyList<IReadOnlyList<PartyRole>> sets, string because)
        => Assert.That(sets.SelectMany(set => set), Is.EquivalentTo(PerRole.All), because);
}
