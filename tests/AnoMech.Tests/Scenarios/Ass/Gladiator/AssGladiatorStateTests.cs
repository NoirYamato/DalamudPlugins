using System.Text.Json;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ass.Gladiator;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AssGladiatorStateTests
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
        var run = ScenarioRun.Execute(typeof(AssGladiatorScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p => result = read(p.World.Party),
        });
        Assert.That(run.Passed, run.ToString);
        return result;
    }

    private static List<AssGladiatorState> Roll(int count, AssGladiatorStateOverrides? overrides = null, PartyRole player = MainTank, bool solo = false)
        => InARun(player, party =>
        {
            PerRole.ForceSeats = !solo;
            var rolled = Enumerable.Range(0, count).Select(seed => new AssGladiatorState(new Rng(seed), party, overrides ?? new AssGladiatorStateOverrides())).ToList();
            PerRole.ForceSeats = true;
            return rolled;
        });

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(600);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.Specters, Has.Count.EqualTo(4).And.All.Matches<AssSpecters>(wave => wave.West != wave.East));
                Assert.That(Seats.Select(role => state.Curses[role]), Is.EquivalentTo(new[] { AssCurse.Stack, AssCurse.Puddle, AssCurse.SpreadAlone, AssCurse.SpreadAlone }));
                Assert.That(state.Curses[MainTank], Is.Not.EqualTo(AssCurse.Stack));
                Assert.That(state.Accursed, Is.Not.SameAs(state.Hateful));
                Assert.That(Seats.Select(role => state.Fates[role]), Is.EquivalentTo(new[] { AssFate.GildedTwice, AssFate.SilveredTwice, AssFate.OneOfEach, AssFate.OneOfEach }));
                Assert.That(Seats.Select(role => state.Lines[role]), Is.EquivalentTo(new[] { AssLine.First, AssLine.First, AssLine.Second, AssLine.Second }));
            }
            Assert.That(rolled.Select(s => s.Specters[0]).Distinct().Count(), Is.EqualTo(6));
            Assert.That(rolled.Select(s => (s.Hateful, s.Accursed)).Distinct().Count(), Is.EqualTo(12));
            Assert.That(rolled.Select(s => (s.Ring, s.SpreadsFirst)).Distinct().Count(), Is.EqualTo(6));
            Assert.That(rolled.Select(s => (s.FirstCircles, s.FirstTowers)).Distinct().Count(), Is.EqualTo(4));
        });
    }

    // Nine deals of the curses, twelve of the Fates, six of the lines, each as likely as its like.
    [Test]
    public void EveryDealIsAsLikelyAsTheNext()
    {
        var rolled = Roll(6000);
        Even(rolled.Select(s => string.Join(" ", Seats.Select(role => s.Curses[role]))), 9);
        Even(rolled.Select(s => string.Join(" ", Seats.Select(role => s.Fates[role]))), 12);
        Even(rolled.Select(s => string.Join(" ", Seats.Select(role => s.Lines[role]))), 6);

        void Even(IEnumerable<string> deals, int ways)
        {
            var counted = deals.CountBy(deal => deal).ToList();
            Assert.That(counted, Has.Count.EqualTo(ways));
            Assert.That(counted.Select(deal => deal.Value), Has.All.EqualTo(rolled.Count / ways).Within(25).Percent);
        }
    }

    // One pick leaves every other roll of the seed as it was.
    [Test]
    public void APickMovesNoOtherRoll()
    {
        var overrides = new AssGladiatorStateOverrides
        {
            Specters2 = AssSpecterGlows.ThreeAndOne, SpreadsFirst = true, Ring = AssGlows.Three, FirstCircles = AssAxis.EastWest, FirstTowers = AssAxis.NorthSouth,
        };
        overrides.Fate[MeleeDpsA] = AssFate.GildedTwice;

        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
        {
            Assert.That(picked.Specters[1], Is.EqualTo(new AssSpecters(AssGlows.Three, AssGlows.One)));
            Assert.That((picked.SpreadsFirst, picked.Ring, picked.FirstCircles, picked.FirstTowers), Is.EqualTo((true, AssGlows.Three, AssAxis.EastWest, AssAxis.NorthSouth)));
            Assert.That(picked.Fates[MeleeDpsA], Is.EqualTo(AssFate.GildedTwice));
            Assert.That(new[] { 0, 2, 3 }.Select(wave => picked.Specters[wave]), Is.EqualTo(new[] { 0, 2, 3 }.Select(wave => free.Specters[wave])));
            Assert.That(picked.Curses, Is.EquivalentTo(free.Curses));
            Assert.That(picked.Lines, Is.EquivalentTo(free.Lines));
            Assert.That((picked.Hateful, picked.Accursed), Is.EqualTo((free.Hateful, free.Accursed)));
        }
    }

    // Either cast's heads picked, the other's stay another way.
    [Test]
    public void PickedHeadsNeverComeTwice([Values] AssVisagesPick pick)
    {
        foreach (var state in Roll(60, new AssGladiatorStateOverrides { Hateful = pick })) Assert.That((state.Hateful, state.Accursed == state.Hateful), Is.EqualTo((AssVisages.All[(int)pick], false)));
        foreach (var state in Roll(60, new AssGladiatorStateOverrides { Accursed = pick })) Assert.That((state.Accursed, state.Accursed == state.Hateful), Is.EqualTo((AssVisages.All[(int)pick], false)));
    }

    [Test]
    public void ASoloPlayersPicksReachItsOwnSeat([ValueSource(nameof(Seats))] PartyRole seat)
    {
        foreach (var curse in Enum.GetValues<AssCurse>().Where(curse => AssGladiatorState.CanHold(seat, curse)))
        foreach (var fate in Enum.GetValues<AssFate>())
        foreach (var line in Enum.GetValues<AssLine>())
        {
            var overrides = new AssGladiatorStateOverrides();
            overrides.Curse.Mine = curse;
            overrides.Fate.Mine = fate;
            overrides.Line.Mine = line;
            foreach (var state in Roll(5, overrides, seat, solo: true))
                Assert.That((state.Curses[seat], state.Fates[seat], state.Lines[seat]), Is.EqualTo((curse, fate, line)));
        }
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("the stack on the tank", o => o.Curse[MainTank] = AssCurse.Stack),
        Case("two stacks", o => o.Curse[RegenHealer] = o.Curse[MeleeDpsA] = AssCurse.Stack),
        Case("two puddles", o => o.Curse[RegenHealer] = o.Curse[MeleeDpsA] = AssCurse.Puddle),
        Case("three spreads alone", o => o.Curse[MainTank] = o.Curse[RegenHealer] = o.Curse[MeleeDpsA] = AssCurse.SpreadAlone),
        Case("two gilded twice", o => o.Fate[RegenHealer] = o.Fate[MeleeDpsA] = AssFate.GildedTwice),
        Case("three of each Fate", o => o.Fate[RegenHealer] = o.Fate[MeleeDpsA] = o.Fate[MainTank] = AssFate.OneOfEach),
        Case("three Firsts", o => o.Line[RegenHealer] = o.Line[MeleeDpsA] = o.Line[MainTank] = AssLine.First),
        Case("the same heads twice", o => o.Hateful = o.Accursed = AssVisagesPick.Third),
    ];

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReported(Action<AssGladiatorStateOverrides> pick)
    {
        var overrides = new AssGladiatorStateOverrides();
        pick(overrides);
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        Assert.That(() => Roll(20, overrides), Throws.Nothing);
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new AssGladiatorStateOverrides
        {
            StartFrom = AssGladiatorPart.AccursedVisage, Specters1 = AssSpecterGlows.TwoAndThree, SpreadsFirst = false, Ring = AssGlows.One,
            Hateful = AssVisagesPick.Fourth, FirstCircles = AssAxis.EastWest,
        };
        overrides.Curse[RegenHealer] = AssCurse.Puddle;
        overrides.Line[MainTank] = AssLine.Second;
        var json = JsonSerializer.Serialize(overrides);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AssGladiatorStateOverrides>(json)!), Is.EqualTo(json));
    }

    private static TestCaseData Case(string name, Action<AssGladiatorStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
