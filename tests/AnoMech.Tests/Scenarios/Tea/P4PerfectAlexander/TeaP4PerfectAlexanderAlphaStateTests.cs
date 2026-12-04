using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;

namespace AnoMech.Tests;

// Alpha's rolls: its fork's four draws in order, each drawn whether forced or not, the settings that force them and the pins
// that replace them. The player's seat is the main tank's; a host's rows play through PerRole.ForceSeats.
public class TeaP4PerfectAlexanderAlphaStateTests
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

    private static readonly TeaP4AlphaRole[] SlotRoles =
    [
        TeaP4AlphaRole.Nothing, TeaP4AlphaRole.Nothing, TeaP4AlphaRole.Nothing,
        TeaP4AlphaRole.AggravatedAssault, TeaP4AlphaRole.AggravatedAssault, TeaP4AlphaRole.AggravatedAssault,
        TeaP4AlphaRole.Defamation, TeaP4AlphaRole.SharedSentence,
    ];

    // The fork's draws written out: the dealing, the first order, the second, drawn apart, and the safe clone.
    [Test]
    public void TheForksFourDrawsComeInOrder([Range(1, 20)] int seed)
    {
        var rolls = new Rng(seed).Fork("tea-p4-alpha");
        var dealt = rolls.Shuffle(PerRole.All);
        var motionFirst = rolls.NextBool();
        var motionSecond = rolls.NextBool();
        var northNorthWest = rolls.NextBool();

        var state = State(seed, new());

        Assert.Multiple(() =>
        {
            Assert.That(state.AlphaOrder, Is.EqualTo(dealt));
            Assert.That(Enumerable.Range(0, 8).Select(TeaP4PerfectAlexanderState.AlphaRoleOfSlot), Is.EqualTo(SlotRoles));
            Assert.That(state.AlphaFirst, Is.EqualTo(motionFirst ? TeaP4Order.Motion : TeaP4Order.Stillness));
            Assert.That(state.AlphaSecond, Is.EqualTo(motionSecond ? TeaP4Order.Motion : TeaP4Order.Stillness));
            Assert.That(state.SafeClone, Is.EqualTo(northNorthWest ? 337.5f : 22.5f));
            Assert.That(state.CrossOmens, Is.True);
        });
    }

    // Drawn apart, the second order can repeat the first; over enough seeds every pair comes up, and both clones.
    [Test]
    public void EveryPairOfOrdersAndBothSafeClonesComeUp()
    {
        var states = Enumerable.Range(1, 200).Select(seed => State(seed, new())).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(states.Select(state => (state.AlphaFirst, state.AlphaSecond)).Distinct().Count(), Is.EqualTo(4));
            Assert.That(states.Select(state => state.SafeClone).Distinct(), Is.EquivalentTo(new[] { 337.5f, 22.5f }));
        });
    }

    // The Final Word's fork is untouched by alpha's: its rolls are those of the same seed before alpha rolled anything.
    [Test]
    public void TheFinalWordsRollsAreUntouched([Range(1, 20)] int seed)
    {
        var rolls = new Rng(seed).Fork("tea-p4-final-word");
        var dealt = rolls.Shuffle(PerRole.All);
        var state = State(seed, new() { AlphaRole = { Mine = TeaP4AlphaRole.Defamation }, AlphaFirst = TeaP4Order.Motion });

        Assert.That(state.FinalWord.Select(role => role.Seat), Is.EqualTo(dealt));
    }

    // A start at alpha rolls what a run from the Final Word part rolls on the same seed, and the run's stream is not drawn.
    [Test]
    public void AStartAtAlphaRollsAsARunFromTheStart([Range(1, 20)] int seed)
    {
        var (fromTheStart, atAlpha) = (State(seed, new()), State(seed, new() { Parts = (Alpha, Alpha) }));

        Assert.That((atAlpha.AlphaOrder, atAlpha.AlphaFirst, atAlpha.AlphaSecond, atAlpha.SafeClone),
            Is.EqualTo((fromTheStart.AlphaOrder, fromTheStart.AlphaFirst, fromTheStart.AlphaSecond, fromTheStart.SafeClone)));
    }

    // A roll forced leaves every other as the same seed had it.
    private static IEnumerable<TestCaseData> EachForced()
    {
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o => o.AlphaRole.Mine = TeaP4AlphaRole.SharedSentence))
            .SetArgDisplayNames("Your role in alpha");
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o => o.AlphaFirst = TeaP4Order.Stillness)).SetArgDisplayNames("alpha #1");
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o => o.AlphaSecond = TeaP4Order.Motion)).SetArgDisplayNames("alpha #2");
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o => o.AlphaSafeClone = TeaP4SafeClone.NorthNorthEast))
            .SetArgDisplayNames("alpha safe clone");
    }

    [TestCaseSource(nameof(EachForced))]
    public void EachRollIsDrawnWhetherItIsForcedOrNot(Action<TeaP4PerfectAlexanderStateOverrides> force)
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var overrides = new TeaP4PerfectAlexanderStateOverrides();
            force(overrides);
            var (free, forced) = (State(seed, new()), State(seed, overrides));

            if (!overrides.AlphaRole.AnySet) Assert.That(forced.AlphaOrder, Is.EqualTo(free.AlphaOrder), $"seed {seed}");
            if (overrides.AlphaFirst is null) Assert.That(forced.AlphaFirst, Is.EqualTo(free.AlphaFirst), $"seed {seed}");
            if (overrides.AlphaSecond is null) Assert.That(forced.AlphaSecond, Is.EqualTo(free.AlphaSecond), $"seed {seed}");
            if (overrides.AlphaSafeClone is null) Assert.That(forced.SafeClone, Is.EqualTo(free.SafeClone), $"seed {seed}");
        }
    }

    [TestCase(TeaP4Order.Motion, TeaP4Order.Motion, TeaP4SafeClone.NorthNorthWest, 337.5f)]
    [TestCase(TeaP4Order.Stillness, TeaP4Order.Motion, TeaP4SafeClone.NorthNorthEast, 22.5f)]
    public void ForcedOrdersAndTheSafeCloneAreTaken(TeaP4Order first, TeaP4Order second, TeaP4SafeClone safe, float bearing)
    {
        var state = State(1, new() { AlphaFirst = first, AlphaSecond = second, AlphaSafeClone = safe });

        Assert.That((state.AlphaFirst, state.AlphaSecond, state.SafeClone), Is.EqualTo((first, second, bearing)));
    }

    // The player trades with whoever held the first slot of its role, which takes the player's own; one dealt its role
    // keeps the dealing as it was.
    [Test]
    public void YourRoleInAlphaTradesWithTheFirstHolderOfIt([Values] TeaP4AlphaRole role, [Range(1, 10)] int seed)
    {
        var free = State(seed, new());
        var forced = State(seed, new() { AlphaRole = { Mine = role } });
        var holder = free.AlphaOrder[Array.IndexOf(SlotRoles, role)];

        Assert.That(forced.AlphaRoleOf(MainTank), Is.EqualTo(role));
        if (free.AlphaRoleOf(MainTank) == role)
            Assert.That(forced.AlphaOrder, Is.EqualTo(free.AlphaOrder));
        else
        {
            Assert.That(forced.AlphaRoleOf(holder), Is.EqualTo(free.AlphaRoleOf(MainTank)));
            Assert.That(forced.AlphaOrder.Select((seat, slot) => (seat, slot)).Where(pair => pair.seat != MainTank && pair.seat != holder),
                Is.EqualTo(free.AlphaOrder.Select((seat, slot) => (seat, slot)).Where(pair => pair.seat != MainTank && pair.seat != holder)));
        }
    }

    // A host's rows, as many as alpha deals of each: every asking seat holds its role on every seed, each in a slot of its
    // own, whatever it was dealt.
    private static IEnumerable<TestCaseData> FittingRows()
    {
        yield return new TestCaseData(new[] { (CasterDps, TeaP4AlphaRole.Defamation), (MainTank, TeaP4AlphaRole.SharedSentence) })
            .SetArgDisplayNames("the defamation and the Shared Sentence");
        yield return new TestCaseData(new[]
        {
            (MainTank, TeaP4AlphaRole.AggravatedAssault), (OffTank, TeaP4AlphaRole.AggravatedAssault), (RegenHealer, TeaP4AlphaRole.AggravatedAssault),
        }).SetArgDisplayNames("three Aggravated Assaults");
        yield return new TestCaseData(new[]
        {
            (MainTank, TeaP4AlphaRole.Nothing), (OffTank, TeaP4AlphaRole.Nothing), (MeleeDpsA, TeaP4AlphaRole.Nothing),
            (MeleeDpsB, TeaP4AlphaRole.Defamation),
        }).SetArgDisplayNames("three with nothing and the defamation");
        yield return new TestCaseData(PerRole.All.Select((seat, slot) => (seat, SlotRoles[(slot + 3) % 8])).ToArray())
            .SetArgDisplayNames("every seat");
    }

    [TestCaseSource(nameof(FittingRows))]
    public void AHostsRowsEachGetTheirRoleInASlotOfTheirOwn((PartyRole Seat, TeaP4AlphaRole Role)[] rows)
    {
        var overrides = new TeaP4PerfectAlexanderStateOverrides();
        foreach (var (seat, role) in rows) overrides.AlphaRole[seat] = role;

        Hosting(() =>
        {
            Assert.That(overrides.Validate().Problems, Is.Empty);
            for (var seed = 1; seed <= 50; seed++)
            {
                var state = State(seed, overrides);
                Assert.That(state.AlphaOrder, Is.EquivalentTo(PerRole.All), $"seed {seed}: every seat once");
                Assert.That(rows.Select(row => state.AlphaRoleOf(row.Seat)), Is.EqualTo(rows.Select(row => row.Role)), $"seed {seed}");
            }
        });
    }

    // -- The pins --

    [Test]
    public void ThePinsReplaceTheDraws()
    {
        IReadOnlyList<PartyRole> pinned = Enumerable.Reverse(PerRole.All).ToList();
        var state = State(3, new() { AlphaOrderPin = pinned, AlphaRole = { Mine = TeaP4AlphaRole.Defamation }, CrossOmens = false });

        Assert.Multiple(() =>
        {
            Assert.That(state.AlphaOrder, Is.EqualTo(pinned));
            Assert.That(state.AlphaRoleOf(CasterDps), Is.EqualTo(TeaP4AlphaRole.Nothing));
            Assert.That(state.AlphaRoleOf(MainTank), Is.EqualTo(TeaP4AlphaRole.SharedSentence));
            Assert.That(state.CrossOmens, Is.False);
        });
    }

    // -- The settings' conflicts --

    [Test]
    public void ALocalRunsOwnRowCannotConflict()
    {
        var overrides = new TeaP4PerfectAlexanderStateOverrides { AlphaRole = { Mine = TeaP4AlphaRole.Defamation } };
        overrides.AlphaRole[OffTank] = TeaP4AlphaRole.Defamation;

        Assert.That(overrides.Validate().Any, Is.False);
    }

    [TestCase(TeaP4AlphaRole.Defamation, 2)]
    [TestCase(TeaP4AlphaRole.SharedSentence, 2)]
    [TestCase(TeaP4AlphaRole.AggravatedAssault, 4)]
    [TestCase(TeaP4AlphaRole.Nothing, 4)]
    public void AHostsRowsAskingForMoreThanAlphaDealsAreRefused(TeaP4AlphaRole role, int seats)
    {
        var overrides = new TeaP4PerfectAlexanderStateOverrides();
        foreach (var seat in PerRole.All.Take(seats)) overrides.AlphaRole[seat] = role;
        var fewer = new TeaP4PerfectAlexanderStateOverrides();
        foreach (var seat in PerRole.All.Take(seats - 1)) fewer.AlphaRole[seat] = role;

        Hosting(() =>
        {
            Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
            Assert.That(fewer.Validate().Problems, Is.Empty);
        });
    }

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
