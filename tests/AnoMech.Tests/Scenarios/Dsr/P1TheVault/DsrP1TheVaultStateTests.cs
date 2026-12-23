using System.Text.Json;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P1TheVault;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class DsrP1TheVaultStateTests
{
    private static readonly PartyRole[] Tanks = [MainTank, OffTank], Healers = [RegenHealer, ShieldHealer];

    // A multiplayer test can leave a hosting session installed, which would make every pick a seat's.
    [SetUp]
    public void PlaySolo()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = false;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    private static DsrP1TheVaultState Roll(int seed, DsrP1TheVaultStateOverrides? overrides = null, PartyRole player = MainTank)
        => new(new Rng(seed), player, overrides ?? new DsrP1TheVaultStateOverrides());

    private static string Deal(DsrP1TheVaultState state) => string.Join(" ", PerRole.All.Select(role => state.Markers[role]));

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Enumerable.Range(0, 400).Select(seed => Roll(seed)).ToList();

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.TetherOrder, Is.EquivalentTo(PerRole.All.Except(Tanks)));
                Assert.That(state.HeavensblazeOrder, Is.EquivalentTo(PerRole.All.Except(Tanks)));
                Assert.That(state.FirstBeams, Has.Count.EqualTo(4));
                Assert.That(state.Marked(1), Is.EquivalentTo(PerRole.All.Except(state.Marked(0))));
                Assert.That(Tanks.Select(role => state.Markers[role]), Is.EquivalentTo(new[] { PlaystationMarker.Square, PlaystationMarker.Cross }));
                Assert.That(Healers.Select(role => state.Markers[role]), Is.EquivalentTo(new[] { PlaystationMarker.Triangle, PlaystationMarker.Cross }));
                foreach (var role in PerRole.All) Assert.That(state.PartnerOf(state.PartnerOf(role)), Is.EqualTo(role));
            }
            Assert.That(rolled.Select(s => s.TetherOrder[0]).Distinct().Count(), Is.EqualTo(6));
            Assert.That(rolled.Select(s => s.HeavensblazeOrder[0]).Distinct().Count(), Is.EqualTo(6));
            Assert.That(rolled.Select(s => (s.Wall, s.Dashes)).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => (s.LastDimension, s.FirstToFall)).Distinct().Count(), Is.EqualTo(4));
        });
    }

    [Test]
    public void TheFortyEightDealsOfTheMarkersAreEquallyLikely()
    {
        var deals = Enumerable.Range(0, 9600).Select(seed => Deal(Roll(seed))).CountBy(deal => deal).ToList();
        Assert.That(deals, Has.Count.EqualTo(48));
        Assert.That(deals.Select(deal => deal.Value), Has.All.InRange(140, 265));
    }

    // One pick leaves every other roll of the seed as it was.
    [Test]
    public void APickMovesNoOtherRoll()
    {
        foreach (var seed in Enumerable.Range(0, 60))
        {
            var free = Roll(seed);
            var picked = Roll(seed, new DsrP1TheVaultStateOverrides
            {
                TetherTarget = MeleeDpsB, HeavensblazeTarget = RegenHealer, Wall = DsrP1Wall.West, Dashes = DsrP1Turn.CounterClockwise,
            });
            Assert.That(picked.TetherOrder[0], Is.EqualTo(MeleeDpsB));
            Assert.That(picked.HeavensblazeOrder[0], Is.EqualTo(RegenHealer));
            Assert.That((picked.Wall, picked.Dashes), Is.EqualTo((DsrP1Wall.West, DsrP1Turn.CounterClockwise)));
            Assert.That(picked.FirstBeams, Is.EquivalentTo(free.FirstBeams));
            Assert.That(picked.ConeOrder, Is.EqualTo(free.ConeOrder));
            Assert.That(Deal(picked), Is.EqualTo(Deal(free)));
            Assert.That((picked.LastDimension, picked.FirstToFall), Is.EqualTo((free.LastDimension, free.FirstToFall)));
        }
    }

    [Test]
    public void ASoloPlayersPicksReachItsOwnSeat([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] bool firstSet)
    {
        foreach (var marker in DsrP1TheVaultSettingsWindow.Offered(seat))
        foreach (var seed in Enumerable.Range(0, 20))
        {
            var overrides = new DsrP1TheVaultStateOverrides();
            overrides.FirstBeams.Mine = firstSet;
            overrides.Marker.Mine = marker;
            var state = Roll(seed, overrides, seat);
            Assert.That(state.MarkedIn(0, seat), Is.EqualTo(firstSet));
            Assert.That(state.Markers[seat], Is.EqualTo(marker));
        }
    }

    [Test]
    public void AHostsPicksReachEverySeat()
    {
        PerRole.ForceSeats = true;
        foreach (var seed in Enumerable.Range(0, 60))
        {
            var wanted = Roll(1000 + seed);
            var overrides = new DsrP1TheVaultStateOverrides();
            foreach (var role in PerRole.All)
            {
                overrides.FirstBeams[role] = wanted.MarkedIn(0, role);
                overrides.Marker[role] = wanted.Markers[role];
            }
            Assert.That(overrides.Validate().Problems, Is.Empty);
            var state = Roll(seed, overrides);
            Assert.That(state.FirstBeams, Is.EquivalentTo(wanted.FirstBeams));
            Assert.That(Deal(state), Is.EqualTo(Deal(wanted)));
        }
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("a tank on the tether", o => o.TetherTarget = MainTank),
        Case("a tank under Heavensblaze", o => o.HeavensblazeTarget = OffTank),
        Case("a tank with a circle", o => o.Marker[MainTank] = PlaystationMarker.Circle),
        Case("a healer with a square", o => o.Marker[RegenHealer] = PlaystationMarker.Square),
        Case("a DPS with a cross", o => o.Marker[CasterDps] = PlaystationMarker.Cross),
        Case("both tanks with a square", o => o.Marker[MainTank] = o.Marker[OffTank] = PlaystationMarker.Square),
        Case("three circles", o => o.Marker[MeleeDpsA] = o.Marker[MeleeDpsB] = o.Marker[PhysRangedDps] = PlaystationMarker.Circle),
        Case("two DPS with a triangle", o => o.Marker[MeleeDpsA] = o.Marker[MeleeDpsB] = PlaystationMarker.Triangle),
        Case("five in the first set", o =>
        {
            foreach (var role in PerRole.All.Take(5)) o.FirstBeams[role] = true;
        }),
        Case("five in the second set", o =>
        {
            foreach (var role in PerRole.All.Take(5)) o.FirstBeams[role] = false;
        }),
    ];

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReportedAndLeftOut(Action<DsrP1TheVaultStateOverrides> pick)
    {
        PerRole.ForceSeats = true;
        var overrides = new DsrP1TheVaultStateOverrides();
        pick(overrides);
        var state = Roll(5, overrides);

        Assert.Multiple(() =>
        {
            Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
            Assert.That(state.FirstBeams, Has.Count.EqualTo(4));
            Assert.That(Tanks, Does.Not.Contain(state.TetherOrder[0]).And.Not.Contain(state.HeavensblazeOrder[0]));
            Assert.That(PerRole.All.CountBy(role => state.Markers[role]).Select(marker => marker.Value), Has.All.EqualTo(2));
        });
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        PerRole.ForceSeats = true;
        var overrides = new DsrP1TheVaultStateOverrides
        {
            StartFrom = DsrP1TheVaultPart.Heavensflame, TetherTarget = CasterDps, HeavensblazeTarget = MeleeDpsA, Wall = DsrP1Wall.South,
            Dashes = DsrP1Turn.Clockwise, LastDimension = DsrP1Dimension.Full, FirstToFall = DsrP1Knight.Grinnaux,
        };
        overrides.FirstBeams[MainTank] = false;
        overrides.Marker[MainTank] = PlaystationMarker.Cross;
        var back = JsonSerializer.Deserialize<DsrP1TheVaultStateOverrides>(JsonSerializer.Serialize(overrides))!;

        Assert.That(JsonSerializer.Serialize(back), Is.EqualTo(JsonSerializer.Serialize(overrides)));
        Assert.That((back.StartFrom, back.Marker[MainTank], back.FirstBeams[MainTank]), Is.EqualTo(((DsrP1TheVaultPart?)DsrP1TheVaultPart.Heavensflame, (PlaystationMarker?)PlaystationMarker.Cross, (bool?)false)));
    }

    private static TestCaseData Case(string name, Action<DsrP1TheVaultStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
