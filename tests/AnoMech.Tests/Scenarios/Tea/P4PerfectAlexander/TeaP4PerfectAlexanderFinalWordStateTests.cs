using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;

namespace AnoMech.Tests;

// The Final Word part's rolls: its fork's four draws in order, each drawn whether forced or not, the settings that force
// them and the pins that replace them. The player's seat is the main tank's; a host's rows play through PerRole.ForceSeats.
public class TeaP4PerfectAlexanderFinalWordStateTests
{
    // Multiplayer fixtures leave their hosting session installed, which would make every seat real here too.
    private AnoMech.Multiplayer.MultiplayerManager? leftInstalled;

    [SetUp]
    public void Solo()
    {
        leftInstalled = Plugin.Multiplayer;
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
    }

    [TearDown]
    public void PutBackWhatWasInstalled() => DalamudServices.Install(nameof(Plugin.Multiplayer), leftInstalled!);

    private static readonly TeaP4FinalWordKind[] SlotKinds =
    [
        TeaP4FinalWordKind.LightBeacon, TeaP4FinalWordKind.Light, TeaP4FinalWordKind.Light, TeaP4FinalWordKind.Light,
        TeaP4FinalWordKind.DarkBeacon, TeaP4FinalWordKind.Dark, TeaP4FinalWordKind.Dark, TeaP4FinalWordKind.Dark,
    ];

    // The fork's draws written out: the dealing, the first order, the first Optical Sight and the stack order.
    [Test]
    public void TheForksFourDrawsComeInOrder([Range(1, 20)] int seed)
    {
        var rolls = new Rng(seed).Fork("tea-p4-final-word");
        var dealt = rolls.Shuffle(PerRole.All);
        var motionFirst = rolls.NextBool();
        var spreadFirst = rolls.NextBool();
        var stackOrder = rolls.Shuffle(PerRole.All);

        var state = State(seed, new());

        Assert.Multiple(() =>
        {
            Assert.That(state.FinalWord.Select(role => role.Seat), Is.EqualTo(dealt));
            Assert.That(state.FinalWord.Select(Kind), Is.EqualTo(SlotKinds));
            Assert.That(state.FirstOrder, Is.EqualTo(motionFirst ? TeaP4Order.Motion : TeaP4Order.Stillness));
            Assert.That(state.SecondOrder, Is.Not.EqualTo(state.FirstOrder));
            Assert.That(state.FirstOpticalSight, Is.EqualTo(spreadFirst ? TeaP4OpticalSightKind.Spread : TeaP4OpticalSightKind.Stack));
            Assert.That(state.SecondOpticalSight, Is.Not.EqualTo(state.FirstOpticalSight));
            Assert.That(state.StackOrder, Is.EqualTo(stackOrder));
        });
    }

    // A roll forced leaves every other as the same seed had it.
    private static IEnumerable<TestCaseData> EachForced()
    {
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o => o.FirstOrder = TeaP4Order.Motion)).SetArgDisplayNames("first order");
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o => o.FirstOpticalSight = TeaP4OpticalSightKind.Stack))
            .SetArgDisplayNames("first Optical Sight");
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o => o.FinalWord.Mine = TeaP4FinalWordKind.DarkBeacon))
            .SetArgDisplayNames("Your Final Word");
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o => o.StackMarker.Mine = true)).SetArgDisplayNames("Your stack marker");
    }

    [TestCaseSource(nameof(EachForced))]
    public void EachRollIsDrawnWhetherItIsForcedOrNot(Action<TeaP4PerfectAlexanderStateOverrides> force)
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var overrides = new TeaP4PerfectAlexanderStateOverrides();
            force(overrides);
            var (free, forced) = (State(seed, new()), State(seed, overrides));

            if (overrides.FirstOrder is null) Assert.That(forced.FirstOrder, Is.EqualTo(free.FirstOrder), $"seed {seed}");
            if (overrides.FirstOpticalSight is null) Assert.That(forced.FirstOpticalSight, Is.EqualTo(free.FirstOpticalSight), $"seed {seed}");
            if (!overrides.FinalWord.AnySet) Assert.That(forced.FinalWord, Is.EqualTo(free.FinalWord), $"seed {seed}");
            if (!overrides.StackMarker.AnySet) Assert.That(forced.StackOrder, Is.EqualTo(free.StackOrder), $"seed {seed}");
        }
    }

    [Test]
    public void ForcedOrdersAndOpticalSightsAreTaken()
    {
        var state = State(1, new() { FirstOrder = TeaP4Order.Stillness, FirstOpticalSight = TeaP4OpticalSightKind.Spread });

        Assert.That((state.FirstOrder, state.SecondOrder, state.FirstOpticalSight, state.SecondOpticalSight),
            Is.EqualTo((TeaP4Order.Stillness, TeaP4Order.Motion, TeaP4OpticalSightKind.Spread, TeaP4OpticalSightKind.Stack)));
    }

    [Test]
    public void EveryDealingHasOneBeaconAndThreeFollowersOfEachColour([Range(1, 50)] int seed)
    {
        var dealing = State(seed, new()).FinalWord;

        Assert.Multiple(() =>
        {
            Assert.That(dealing.Select(role => role.Seat), Is.EquivalentTo(PerRole.All));
            foreach (var colour in Enum.GetValues<TeaP4Colour>())
            {
                Assert.That(dealing.Count(role => role.Colour == colour && role.Beacon), Is.EqualTo(1), $"{colour} beacons");
                Assert.That(dealing.Count(role => role.Colour == colour && !role.Beacon), Is.EqualTo(3), $"{colour} followers");
            }
        });
    }

    // The player trades with whoever held the first slot of its kind, which takes the player's own.
    [Test]
    public void YourFinalWordTradesWithAHolderOfTheKind([Values] TeaP4FinalWordKind kind, [Range(1, 10)] int seed)
    {
        var free = State(seed, new()).FinalWord;
        var forced = State(seed, Asking(kind)).FinalWord;
        var mine = free.Single(role => role.Seat == MainTank);
        var holder = free.First(role => Kind(role) == kind).Seat;

        Assert.That(Kind(forced.Single(role => role.Seat == MainTank)), Is.EqualTo(kind));
        if (Kind(mine) == kind)
            Assert.That(forced, Is.EqualTo(free));
        else
        {
            Assert.That(Kind(forced.Single(role => role.Seat == holder)), Is.EqualTo(Kind(mine)));
            Assert.That(forced.Where(role => role.Seat != MainTank && role.Seat != holder), Is.EquivalentTo(free.Where(role => role.Seat != MainTank && role.Seat != holder)));
        }
    }

    // A host's rows: each asking seat holds its kind, the first slot of a kind going to the first seat to ask for it.
    [Test]
    public void AHostsRowsEachGetTheirKind([Range(1, 10)] int seed)
    {
        var overrides = new TeaP4PerfectAlexanderStateOverrides();
        overrides.FinalWord[CasterDps] = TeaP4FinalWordKind.LightBeacon;
        overrides.FinalWord[MainTank] = TeaP4FinalWordKind.Dark;
        overrides.FinalWord[OffTank] = TeaP4FinalWordKind.Dark;
        overrides.FinalWord[RegenHealer] = TeaP4FinalWordKind.DarkBeacon;

        Hosting(() =>
        {
            var dealing = State(seed, overrides).FinalWord.ToDictionary(role => role.Seat, Kind);
            Assert.That((dealing[CasterDps], dealing[MainTank], dealing[OffTank], dealing[RegenHealer]),
                Is.EqualTo((TeaP4FinalWordKind.LightBeacon, TeaP4FinalWordKind.Dark, TeaP4FinalWordKind.Dark, TeaP4FinalWordKind.DarkBeacon)), $"seed {seed}");
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public void YourStackMarkerYesPutsTheSeatInTheFirstTwoAndNoOutOfThem(bool yes)
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var order = State(seed, new() { StackMarker = { Mine = yes } }).StackOrder;
            Assert.That(order.Take(2).Contains(MainTank), Is.EqualTo(yes), $"seed {seed}");
        }
    }

    // -- The pins --

    [Test]
    public void ThePinsReplaceTheDraws()
    {
        IReadOnlyList<TeaP4MarchRole> pinned = Enumerable.Reverse(PerRole.All).Select((seat, slot) => TeaP4PerfectAlexanderState.RoleOf(seat, SlotKinds[slot])).ToList();
        var state = State(3, new() { FinalWordDeal = pinned, StackMarked = (CasterDps, OffTank), FinalWord = { Mine = TeaP4FinalWordKind.Light } });

        Assert.That(state.FinalWord, Is.EqualTo(pinned));
        Assert.That(state.StackOrder.Take(2), Is.EqualTo(new[] { CasterDps, OffTank }));
        Assert.That(state.StackOrder, Is.EquivalentTo(PerRole.All));
    }

    // -- The settings' conflicts --

    [Test]
    public void ALocalRunsOwnRowsCannotConflict()
    {
        var overrides = new TeaP4PerfectAlexanderStateOverrides { FinalWord = { Mine = TeaP4FinalWordKind.LightBeacon }, StackMarker = { Mine = false } };
        overrides.FinalWord[OffTank] = TeaP4FinalWordKind.LightBeacon;

        Assert.That(overrides.Validate().Any, Is.False);
    }

    private static IEnumerable<TestCaseData> Conflicting()
    {
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o =>
        {
            o.FinalWord[MainTank] = TeaP4FinalWordKind.LightBeacon;
            o.FinalWord[OffTank] = TeaP4FinalWordKind.LightBeacon;
        })).SetArgDisplayNames("two light beacons");
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o =>
        {
            foreach (var seat in new[] { MainTank, OffTank, RegenHealer, ShieldHealer }) o.FinalWord[seat] = TeaP4FinalWordKind.Dark;
        })).SetArgDisplayNames("four dark followers");
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o =>
        {
            foreach (var seat in new[] { MainTank, OffTank, RegenHealer }) o.StackMarker[seat] = true;
        })).SetArgDisplayNames("three asking for a stack marker");
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o =>
        {
            foreach (var seat in PerRole.All.Skip(1)) o.StackMarker[seat] = false;
        })).SetArgDisplayNames("seven refusing one");
    }

    [TestCaseSource(nameof(Conflicting))]
    public void AHostsRowsThatNoDealingCanHonourAreRefused(Action<TeaP4PerfectAlexanderStateOverrides> rows)
    {
        var overrides = new TeaP4PerfectAlexanderStateOverrides();
        rows(overrides);

        Hosting(() => Assert.That(overrides.Validate().Any, Is.True));
    }

    [Test]
    public void AHostsRowsThatFitAreTaken()
    {
        var overrides = new TeaP4PerfectAlexanderStateOverrides();
        overrides.FinalWord[MainTank] = TeaP4FinalWordKind.LightBeacon;
        foreach (var seat in new[] { OffTank, RegenHealer, ShieldHealer }) overrides.FinalWord[seat] = TeaP4FinalWordKind.Light;
        overrides.FinalWord[MeleeDpsA] = TeaP4FinalWordKind.DarkBeacon;
        foreach (var seat in new[] { MeleeDpsB, PhysRangedDps, CasterDps }) overrides.FinalWord[seat] = TeaP4FinalWordKind.Dark;
        foreach (var seat in PerRole.All) overrides.StackMarker[seat] = seat is MainTank or OffTank;

        Hosting(() => Assert.That(overrides.Validate().Problems, Is.Empty));
    }

    private static TeaP4FinalWordKind Kind(TeaP4MarchRole role) => (role.Colour, role.Beacon) switch
    {
        (TeaP4Colour.Light, true) => TeaP4FinalWordKind.LightBeacon,
        (TeaP4Colour.Light, false) => TeaP4FinalWordKind.Light,
        (TeaP4Colour.Dark, true) => TeaP4FinalWordKind.DarkBeacon,
        _ => TeaP4FinalWordKind.Dark,
    };

    private static TeaP4PerfectAlexanderStateOverrides Asking(TeaP4FinalWordKind kind) => new() { FinalWord = { Mine = kind } };

    private static TeaP4PerfectAlexanderState State(int seed, TeaP4PerfectAlexanderStateOverrides overrides)
    {
        overrides.Parts ??= (FinalWord, FinalWord);
        return new TeaP4PerfectAlexanderState(new Rng(seed), new SimParty(), overrides);
    }

    private static void Hosting(Action check)
    {
        PerRole.ForceSeats = true;
        try
        {
            check();
        }
        finally
        {
            PerRole.ForceSeats = false;
        }
    }
}
