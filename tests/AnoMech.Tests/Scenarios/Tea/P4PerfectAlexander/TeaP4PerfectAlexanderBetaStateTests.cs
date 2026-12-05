using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;

namespace AnoMech.Tests;

// Beta's rolls: its fork's four draws in order, each drawn whether forced or not, the settings that force them and the pins
// that replace them. The player's seat is the main tank's; a host's rows play through PerRole.ForceSeats.
public class TeaP4PerfectAlexanderBetaStateTests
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

    private static readonly TeaP4BetaRole[] SlotRoles =
    [
        TeaP4BetaRole.LightLong, TeaP4BetaRole.DarkLong, TeaP4BetaRole.LightShort, TeaP4BetaRole.DarkShort,
        TeaP4BetaRole.LightSharedSentence, TeaP4BetaRole.DarkNothing, TeaP4BetaRole.LightBeacon, TeaP4BetaRole.DarkBeacon,
    ];

    // The fork's draws written out: the dealing, spread or stack, the clone that stays north and the Radiant jumper among
    // the three others, west to east.
    [Test]
    public void TheForksFourDrawsComeInOrder([Range(1, 20)] int seed)
    {
        var rolls = new Rng(seed).Fork("tea-p4-beta");
        var dealt = rolls.Shuffle(PerRole.All);
        var spread = rolls.NextBool();
        var northNorthWest = rolls.NextBool();
        var jumper = rolls.Next(3);
        var north = northNorthWest ? 337.5f : 22.5f;
        float[] jumpers = northNorthWest ? [292.5f, 22.5f, 67.5f] : [292.5f, 337.5f, 67.5f];

        var state = State(seed, new());

        Assert.Multiple(() =>
        {
            Assert.That(state.BetaOrder, Is.EqualTo(dealt));
            Assert.That(Enumerable.Range(0, 8).Select(TeaP4PerfectAlexanderState.BetaRoleOfSlot), Is.EqualTo(SlotRoles));
            Assert.That(PerRole.All.Select(seat => state.BetaRoles[seat]), Is.EqualTo(PerRole.All.Select(seat => SlotRoles[dealt.ToList().IndexOf(seat)])));
            Assert.That(state.BetaOpticalSight, Is.EqualTo(spread ? TeaP4OpticalSightKind.Spread : TeaP4OpticalSightKind.Stack));
            Assert.That(state.NorthClone, Is.EqualTo(north));
            Assert.That(TeaP4PerfectAlexanderState.Jumpers(north), Is.EqualTo(jumpers));
            Assert.That(state.RadiantJumper, Is.EqualTo(jumpers[jumper]));
        });
    }

    // Over enough seeds both kinds, both north clones and every jumper of each come up, and the jumper is never north.
    [Test]
    public void EveryRollComesUpAndTheJumperIsNeverNorth()
    {
        var states = Enumerable.Range(1, 300).Select(seed => State(seed, new())).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(states.Select(state => state.BetaOpticalSight).Distinct().Count(), Is.EqualTo(2));
            Assert.That(states.Select(state => (state.NorthClone, state.RadiantJumper)).Distinct().Count(), Is.EqualTo(6));
            Assert.That(states.Where(state => state.RadiantJumper == state.NorthClone), Is.Empty);
            Assert.That(states.Select(state => state.BetaRoles.Values.Distinct().Count()), Has.All.EqualTo(8));
        });
    }

    // The earlier parts' forks are untouched by beta's.
    [Test]
    public void TheEarlierPartsRollsAreUntouched([Range(1, 20)] int seed)
    {
        var finalWord = new Rng(seed).Fork("tea-p4-final-word").Shuffle(PerRole.All);
        var alpha = new Rng(seed).Fork("tea-p4-alpha").Shuffle(PerRole.All);
        var state = State(seed, new()
        {
            BetaRole = { Mine = TeaP4BetaRole.DarkBeacon }, BetaOpticalSight = TeaP4OpticalSightKind.Stack,
            BetaRadiantSacrament = TeaP4RadiantSide.South,
        });

        Assert.That(state.FinalWord.Select(role => role.Seat), Is.EqualTo(finalWord));
        Assert.That(state.AlphaOrder, Is.EqualTo(alpha));
    }

    // A start at beta rolls what a run from the Final Word part rolls on the same seed.
    [Test]
    public void AStartAtBetaRollsAsARunFromTheStart([Range(1, 20)] int seed)
    {
        var (fromTheStart, atBeta) = (State(seed, new()), State(seed, new() { Parts = (Beta, Beta) }));

        Assert.That((atBeta.BetaOrder, atBeta.BetaOpticalSight, atBeta.NorthClone, atBeta.RadiantJumper),
            Is.EqualTo((fromTheStart.BetaOrder, fromTheStart.BetaOpticalSight, fromTheStart.NorthClone, fromTheStart.RadiantJumper)));
    }

    // A roll forced leaves every other as the same seed had it.
    private static IEnumerable<TestCaseData> EachForced()
    {
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o => o.BetaRole.Mine = TeaP4BetaRole.LightSharedSentence))
            .SetArgDisplayNames("Your role in beta");
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o => o.BetaOpticalSight = TeaP4OpticalSightKind.Spread))
            .SetArgDisplayNames("beta's Optical Sight");
        yield return new TestCaseData((Action<TeaP4PerfectAlexanderStateOverrides>)(o => o.BetaRadiantSacrament = TeaP4RadiantSide.West))
            .SetArgDisplayNames("Radiant Sacrament");
    }

    [TestCaseSource(nameof(EachForced))]
    public void EachRollIsDrawnWhetherItIsForcedOrNot(Action<TeaP4PerfectAlexanderStateOverrides> force)
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var overrides = new TeaP4PerfectAlexanderStateOverrides();
            force(overrides);
            var (free, forced) = (State(seed, new()), State(seed, overrides));

            if (!overrides.BetaRole.AnySet) Assert.That(forced.BetaOrder, Is.EqualTo(free.BetaOrder), $"seed {seed}");
            if (overrides.BetaOpticalSight is null) Assert.That(forced.BetaOpticalSight, Is.EqualTo(free.BetaOpticalSight), $"seed {seed}");
            Assert.That(forced.NorthClone, Is.EqualTo(free.NorthClone), $"seed {seed}");
            if (overrides.BetaRadiantSacrament is null) Assert.That(forced.RadiantJumper, Is.EqualTo(free.RadiantJumper), $"seed {seed}");
        }
    }

    [TestCase(TeaP4OpticalSightKind.Spread)]
    [TestCase(TeaP4OpticalSightKind.Stack)]
    public void OpticalSightForcesItsRoll(TeaP4OpticalSightKind kind)
        => Assert.That(Enumerable.Range(1, 20).Select(seed => State(seed, new() { BetaOpticalSight = kind }).BetaOpticalSight), Has.All.EqualTo(kind));

    // West is the north-east clone, East the north-west one and South the middle jumper, whichever clone stays north.
    [Test]
    public void RadiantSacramentForcesTheJumperOnItsSide([Values] TeaP4RadiantSide side, [Range(1, 20)] int seed)
    {
        var state = State(seed, new() { BetaRadiantSacrament = side });
        var expected = side switch
        {
            TeaP4RadiantSide.West => 67.5f,
            TeaP4RadiantSide.East => 292.5f,
            _ => state.NorthClone == 337.5f ? 22.5f : 337.5f,
        };

        Assert.That(state.RadiantJumper, Is.EqualTo(expected));
        Assert.That(TeaP4PerfectAlexanderPlan.RadiantSide(state.RadiantJumper, state.NorthClone), Is.EqualTo(side));
    }

    // The player trades with whoever was dealt its role, which takes the player's own; one dealt its role keeps the
    // dealing as it was.
    [Test]
    public void YourRoleInBetaTradesWithItsHolder([Values] TeaP4BetaRole role, [Range(1, 10)] int seed)
    {
        var free = State(seed, new());
        var forced = State(seed, new() { BetaRole = { Mine = role } });
        var holder = free.BetaSeatOf(role);

        Assert.That(forced.BetaRoles[MainTank], Is.EqualTo(role));
        Assert.That(forced.BetaRoles[holder], Is.EqualTo(free.BetaRoles[MainTank]));
        Assert.That(PerRole.All.Where(seat => seat != MainTank && seat != holder).Select(seat => forced.BetaRoles[seat]),
            Is.EqualTo(PerRole.All.Where(seat => seat != MainTank && seat != holder).Select(seat => free.BetaRoles[seat])));
    }

    // A host's rows, one seat to a role: every asking seat holds its role on every seed.
    private static IEnumerable<TestCaseData> FittingRows()
    {
        yield return new TestCaseData(new[] { (CasterDps, TeaP4BetaRole.LightBeacon), (MainTank, TeaP4BetaRole.DarkBeacon) })
            .SetArgDisplayNames("both beacons");
        yield return new TestCaseData(new[]
        {
            (OffTank, TeaP4BetaRole.DarkLong), (RegenHealer, TeaP4BetaRole.LightLong), (MeleeDpsB, TeaP4BetaRole.DarkShort),
            (PhysRangedDps, TeaP4BetaRole.LightShort),
        }).SetArgDisplayNames("both pairs");
        yield return new TestCaseData(PerRole.All.Select((seat, slot) => (seat, SlotRoles[(slot + 3) % 8])).ToArray())
            .SetArgDisplayNames("every seat");
    }

    [TestCaseSource(nameof(FittingRows))]
    public void AHostsRowsEachGetTheirRole((PartyRole Seat, TeaP4BetaRole Role)[] rows)
    {
        var overrides = new TeaP4PerfectAlexanderStateOverrides();
        foreach (var (seat, role) in rows) overrides.BetaRole[seat] = role;

        Hosting(() =>
        {
            Assert.That(overrides.Validate().Problems, Is.Empty);
            for (var seed = 1; seed <= 50; seed++)
            {
                var state = State(seed, overrides);
                Assert.That(state.BetaOrder, Is.EquivalentTo(PerRole.All), $"seed {seed}: every seat once");
                Assert.That(rows.Select(row => state.BetaRoles[row.Seat]), Is.EqualTo(rows.Select(row => row.Role)), $"seed {seed}");
            }
        });
    }

    // -- The pins --

    [Test]
    public void ThePinsReplaceTheDraws()
    {
        IReadOnlyList<PartyRole> pinned = Enumerable.Reverse(PerRole.All).ToList();
        var state = State(3, new()
        {
            BetaOrderPin = pinned, BetaRole = { Mine = TeaP4BetaRole.LightBeacon }, BetaNorthClone = 22.5f, BetaRadiantJumper = 337.5f,
            BetaRadiantSacrament = TeaP4RadiantSide.West,
        });

        Assert.Multiple(() =>
        {
            Assert.That(state.BetaOrder, Is.EqualTo(pinned));
            Assert.That(state.BetaRoles[CasterDps], Is.EqualTo(TeaP4BetaRole.LightLong));
            Assert.That(state.BetaRoles[MainTank], Is.EqualTo(TeaP4BetaRole.DarkBeacon));
            Assert.That((state.NorthClone, state.RadiantJumper), Is.EqualTo((22.5f, 337.5f)));
        });
    }

    // -- The settings' conflicts --

    [Test]
    public void ALocalRunsOwnRowCannotConflict()
    {
        var overrides = new TeaP4PerfectAlexanderStateOverrides { BetaRole = { Mine = TeaP4BetaRole.DarkNothing } };
        overrides.BetaRole[OffTank] = TeaP4BetaRole.DarkNothing;

        Assert.That(overrides.Validate().Any, Is.False);
    }

    [Test]
    public void AHostsTwoRowsAskingForOneRoleAreRefused([Values] TeaP4BetaRole role)
    {
        var overrides = new TeaP4PerfectAlexanderStateOverrides();
        overrides.BetaRole[MainTank] = role;
        overrides.BetaRole[CasterDps] = role;
        var one = new TeaP4PerfectAlexanderStateOverrides();
        one.BetaRole[MainTank] = role;

        Hosting(() =>
        {
            Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
            Assert.That(overrides.Validate().Problems.Single(), Does.Contain("beta"));
            Assert.That(one.Validate().Problems, Is.Empty);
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
