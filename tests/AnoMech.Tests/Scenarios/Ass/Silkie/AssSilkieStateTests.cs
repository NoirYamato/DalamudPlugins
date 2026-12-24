using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ass.Silkie;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AssSilkieStateTests
{
    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];

    // Seats as a host's or a headless run's picks go, unless a test plays solo.
    [SetUp]
    public void SeatTheParty()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = true;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    private static T InARun<T>(PartyRole player, Func<SimParty, T> read)
    {
        T result = default!;
        var run = ScenarioRun.Execute(typeof(AssSilkieScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p => result = read(p.World.Party),
        });
        Assert.That(run.Passed, run.ToString);
        return result;
    }

    private static List<AssSilkieState> Roll(int count, AssSilkieStateOverrides? overrides = null, PartyRole player = MainTank, bool solo = false)
        => InARun(player, party =>
        {
            PerRole.ForceSeats = !solo;
            var rolled = Enumerable.Range(0, count).Select(seed => new AssSilkieState(new Rng(seed), party, overrides ?? new AssSilkieStateOverrides())).ToList();
            PerRole.ForceSeats = true;
            return rolled;
        });

    private static string Colours(IEnumerable<AssPuffComes> puffs) => string.Concat(puffs.Select(puff => $"{puff.Colour}"[0]));

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(600);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.FirstPuffs.Skip(1).Select(puff => puff.Colour), Is.EquivalentTo(new[] { AssSuds.Blue, AssSuds.Yellow }));
                Assert.That(Colours(state.TetheredPuffs), Is.EqualTo("BYBY").Or.EqualTo("YBYB"));
                Assert.That(state.TetheredPuffs.Select(puff => puff.TetheredTo), Is.EquivalentTo(Seats.Cast<PartyRole?>()));
                Assert.That(Vector2.Distance(state.TetheredPuffs[0].Stands, -state.TetheredPuffs[2].Stands), Is.Zero);
                Assert.That(state.SoapsOn, Has.None.EqualTo(MainTank));
                Assert.That(state.SoapsOn[2], Is.EqualTo(RegenHealer));
                Assert.That(Colours(state.Rows).Order(), Is.EqualTo("BBGYYYYY"));
                Assert.That(Enumerable.Range(0, 4).Select(column => Colours([state.Rows[column], state.Rows[column + 4]])), Has.All.Contains("Y"));
                Assert.That(state.LastPuffs.Select(puff => puff.TetheredTo), Is.EquivalentTo(Seats.Cast<PartyRole?>()));
            }
            Assert.That(rolled.Select(s => (Colours(s.FirstPuffs), s.FirstSweep)).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => (s.TetheredPuffs[0].Stands, s.TetheredPuffs[0].Colour)).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => (s.TethersTail, s.SecondSoap)).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => (Colours(s.Rows), s.DryColumn)).Distinct().Count(), Is.EqualTo(16));
            Assert.That(rolled.Select(s => (s.SoapsOn[0], s.SoapsOn[1])).Distinct().Count(), Is.EqualTo(9));
            Assert.That(rolled.Select(s => s.LastSweep).Distinct().Count(), Is.EqualTo(2));
        });
    }

    // Each player is as likely on any of the four puffs, both times.
    [Test]
    public void EveryPuffIsAsLikelyAnyones()
    {
        var rolled = Roll(6000);
        Even(rolled.Select(s => string.Join(" ", s.TetheredPuffs.Select(puff => puff.TetheredTo))));
        Even(rolled.Select(s => string.Join(" ", s.LastPuffs.Select(puff => puff.TetheredTo))));

        void Even(IEnumerable<string> deals)
        {
            var counted = deals.CountBy(deal => deal).ToList();
            Assert.That(counted, Has.Count.EqualTo(24));
            Assert.That(counted.Select(deal => deal.Value), Has.All.EqualTo(rolled.Count / 24).Within(30).Percent);
        }
    }

    // One pick leaves every other roll of the seed as it was.
    [Test]
    public void APickMovesNoOtherRoll()
    {
        var overrides = new AssSilkieStateOverrides
        {
            NorthPuff = AssSuds.Yellow, FirstSweep = AssSide.West, FirstSoapOn = MeleeDpsA, TetheredPuffs = AssTetheredPuffs.CornersBlueNorthEast, Rows = AssPuffRows.Third,
            LastSweep = AssSide.East,
        };
        overrides.LastPuff[MeleeDpsA] = AssLastPuff.Fourth;

        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
        {
            Assert.That((picked.FirstPuffs[0].Colour, picked.FirstSweep, picked.SoapsOn[0], picked.LastSweep), Is.EqualTo((AssSuds.Yellow, AssSide.West, MeleeDpsA, AssSide.East)));
            Assert.That(picked.TetheredPuffs[0], Has.Property(nameof(AssPuffComes.Stands)).EqualTo(new Vector2(10f, -10f)).And.Property(nameof(AssPuffComes.Colour)).EqualTo(AssSuds.Blue));
            Assert.That(Colours(picked.Rows), Is.EqualTo("YBYYBYGY"));
            Assert.That(picked.LastPuffs[3].TetheredTo, Is.EqualTo(MeleeDpsA));
            Assert.That(picked.FirstPuffs.Skip(1), Is.EqualTo(free.FirstPuffs.Skip(1)));
            Assert.That((picked.TethersTail, picked.SecondSoap, picked.SoapsOn[1], picked.DryColumn), Is.EqualTo((free.TethersTail, free.SecondSoap, free.SoapsOn[1], free.DryColumn)));
        }
    }

    [Test]
    public void ASoloPlayersPicksReachItsOwnSeat([ValueSource(nameof(Seats))] PartyRole seat)
    {
        foreach (var colour in new[] { AssSuds.Blue, AssSuds.Yellow })
        foreach (var last in Enum.GetValues<AssLastPuff>())
        {
            var overrides = new AssSilkieStateOverrides();
            overrides.TetheredTo.Mine = colour;
            overrides.LastPuff.Mine = last;
            foreach (var state in Roll(5, overrides, seat, solo: true))
            {
                Assert.That(state.TetheredPuffs.Single(puff => puff.TetheredTo == seat).Colour, Is.EqualTo(colour));
                Assert.That(state.LastPuffs[(int)last].TetheredTo, Is.EqualTo(seat));
            }
        }
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("three on blue puffs", o => o.TetheredTo[MainTank] = o.TetheredTo[RegenHealer] = o.TetheredTo[MeleeDpsA] = AssSuds.Blue),
        Case("three on yellow puffs", o => o.TetheredTo[MainTank] = o.TetheredTo[RegenHealer] = o.TetheredTo[MeleeDpsA] = AssSuds.Yellow),
        Case("two on one of the last puffs", o => o.LastPuff[MainTank] = o.LastPuff[RegenHealer] = AssLastPuff.Second),
    ];

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReported(Action<AssSilkieStateOverrides> pick)
    {
        var overrides = new AssSilkieStateOverrides();
        pick(overrides);
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        Assert.That(() => Roll(20, overrides), Throws.Nothing);
    }

    // The settings offer none of these, but another build's might.
    [Test]
    public void AColourOrASeatThePlaceNeverHasIsRolledInstead()
    {
        var overrides = new AssSilkieStateOverrides { NorthPuff = AssSuds.Green, TethersTail = AssSuds.Yellow, SecondSoap = AssSuds.Blue, FirstSoapOn = MainTank };
        foreach (var (free, picked) in Roll(40).Zip(Roll(40, overrides)))
            Assert.That((picked.FirstPuffs[0], picked.TethersTail, picked.SecondSoap, picked.SoapsOn[0]), Is.EqualTo((free.FirstPuffs[0], free.TethersTail, free.SecondSoap, free.SoapsOn[0])));
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new AssSilkieStateOverrides
        {
            StartFrom = AssSilkiePart.Ewers, SouthWestPuff = AssSuds.Blue, FirstSweep = AssSide.West, SecondSoapOn = PhysRangedDps,
            TetheredPuffs = AssTetheredPuffs.SidesBlueEastWest, DryColumn = AssColumn.Third,
        };
        overrides.TetheredTo[RegenHealer] = AssSuds.Yellow;
        overrides.LastPuff[MainTank] = AssLastPuff.Second;
        var json = JsonSerializer.Serialize(overrides);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AssSilkieStateOverrides>(json)!), Is.EqualTo(json));
    }

    private static TestCaseData Case(string name, Action<AssSilkieStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
