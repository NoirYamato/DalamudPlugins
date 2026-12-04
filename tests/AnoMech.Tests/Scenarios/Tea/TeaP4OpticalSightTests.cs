using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// Optical Sight on a real Perfect Alexander, the piece without a scenario: everyone put on its spot at 0.1, the markers
// at 1.0 and the Reprobation at 3.0. Spread out, everyone stands on a ring of 15 y, 11.5 y from each neighbour. For the
// stacks the two melee are marked, M1 on (-6, 0) and M2 on (6, 0), each with three others round it.
public class TeaP4OpticalSightTests
{
    private const float MarkedAt = 1f;
    private const float GoesOffAt = 3f;

    private static readonly PartyRole[] StackOrder = [MeleeDpsA, MeleeDpsB, MainTank, OffTank, RegenHealer, ShieldHealer, PhysRangedDps, CasterDps];

    private static Dictionary<PartyRole, Vector2> Ring()
        => PerRole.All.Select((seat, i) => (seat, Angle: i * MathF.PI / 4f)).ToDictionary(entry => entry.seat,
            entry => new Vector2(15f * MathF.Sin(entry.Angle), -15f * MathF.Cos(entry.Angle)));

    private static Dictionary<PartyRole, Vector2> FourAndFour() => new()
    {
        [MeleeDpsA] = new(-6f, 0f), [MainTank] = new(-8f, 0f), [RegenHealer] = new(-6f, 2f), [PhysRangedDps] = new(-6f, -2f),
        [MeleeDpsB] = new(6f, 0f), [OffTank] = new(8f, 0f), [ShieldHealer] = new(6f, 2f), [CasterDps] = new(6f, -2f),
    };

    private static Dictionary<PartyRole, Vector2> FourAndFour(params (PartyRole Seat, Vector2 Spot)[] moved)
    {
        var spots = FourAndFour();
        foreach (var (seat, spot) in moved) spots[seat] = spot;
        return spots;
    }

    // -- The markers --

    [Test]
    public void ASpreadMarksEveryLivingSeat()
    {
        var sight = Sighted(Ring(), (world, fight) =>
        {
            world.Events.Add(0.5f, () => world.Party.Get(CasterDps)!.Die(SimCharacterDeathExtensions.Environment, "the test"));
            fight.OpticalSight.Mark(MarkedAt, TeaP4OpticalSightKind.Spread, StackOrder);
        });

        Assert.That(sight.Markers(), Is.EquivalentTo(PerRole.All.Where(seat => seat != CasterDps).Select(seat => (seat, P4LockonId.Spread))));
        Assert.That(sight.Fight.OpticalSight.StackMarked, Is.Null);
    }

    [Test]
    public void AStackMarksTheFirstTwoLivingSeatsOfTheOrderAndNamesThem()
    {
        var sight = Sighted(Ring(), (world, fight) =>
        {
            world.Events.Add(0.5f, () => world.Party.Get(MeleeDpsA)!.Die(SimCharacterDeathExtensions.Environment, "the test"));
            fight.OpticalSight.Mark(MarkedAt, TeaP4OpticalSightKind.Stack, StackOrder);
        });

        Assert.That(sight.Markers(), Is.EquivalentTo(new[] { (MeleeDpsB, P4LockonId.Stack), (MainTank, P4LockonId.Stack) }));
        Assert.That(sight.Fight.OpticalSight.StackMarked, Is.EqualTo((MeleeDpsB, MainTank)));
    }

    // A second stack's markers with one seat living mark nobody, and forget the first's: its Reprobation does nothing,
    // where the first's pair, M1 still standing beside its fallen partner, would have set off Faithlessness.
    [Test]
    public void AStackMarkingNobodyLeavesNoPairOfAnEarlierStack()
    {
        var sight = Sighted(FourAndFour(), (world, fight) =>
        {
            fight.OpticalSight.Mark(MarkedAt, TeaP4OpticalSightKind.Stack, StackOrder);
            world.Events.Add(1.5f, () =>
            {
                foreach (var seat in PerRole.All.Where(seat => seat != MeleeDpsA))
                    world.Party.Get(seat)!.Die(SimCharacterDeathExtensions.Environment, "the test");
            });
            fight.OpticalSight.Mark(2f, TeaP4OpticalSightKind.Stack, StackOrder);
            fight.OpticalSight.Reprobation(GoesOffAt, TeaP4OpticalSightKind.Stack);
        });

        Assert.Multiple(() =>
        {
            Assert.That(sight.Fight.OpticalSight.StackMarked, Is.Null);
            Assert.That(sight.Deaths().Select(death => death.Reason), Is.EqualTo(Enumerable.Repeat("the test", 7)), sight.Run.ToString);
            Assert.That(sight.Run.Sent("ability", P4ActionId.CollectiveReprobation), Is.Empty);
        });
    }

    // -- The spread --

    [TestCase(5.9f, true)]
    [TestCase(6.1f, false)]
    public void TwoWithinSixYalmsOfEachOtherBothDieOfTheSpread(float apart, bool die)
    {
        var spots = Ring();
        spots[OffTank] = spots[MainTank] + new Vector2(apart, 0f);
        var sight = Spread(spots);

        Assert.That(sight.Run.Sent("ability", P4ActionId.IndividualReprobation), Has.Count.EqualTo(8));
        Assert.That(sight.Deaths(), Is.EquivalentTo(die ? new[] { (MainTank, TeaP4OpticalSight.InAnotherSpread), (OffTank, TeaP4OpticalSight.InAnotherSpread) } : []),
            sight.Run.ToString);
        if (die) Assert.That(sight.Run.Deaths.Select(death => death.Time), Has.All.EqualTo(GoesOffAt).Within(TimelineRun.FrameLate));
    }

    [Test]
    public void ATankUnderItsInvulnerabilityLivesThroughASpreadAndItsPartnerStillDies()
    {
        var spots = Ring();
        spots[OffTank] = spots[MainTank] + new Vector2(3f, 0f);
        var sight = Spread(spots, invulnerable: MainTank);

        Assert.That(sight.Deaths(), Is.EqualTo(new[] { (OffTank, TeaP4OpticalSight.InAnotherSpread) }), sight.Run.ToString);
    }

    // -- The stacks --

    private static IEnumerable<TestCaseData> StacksEveryoneLives()
    {
        yield return new TestCaseData(FourAndFour()).SetArgDisplayNames("4-4");
        yield return new TestCaseData(FourAndFour((CasterDps, new Vector2(-4f, 0f)))).SetArgDisplayNames("5-3");
        yield return new TestCaseData(FourAndFour((PhysRangedDps, new Vector2(4f, 0f)))).SetArgDisplayNames("3-5");
    }

    [TestCaseSource(nameof(StacksEveryoneLives))]
    public void FourAndFourFiveAndThreeAndThreeAndFiveAllLive(Dictionary<PartyRole, Vector2> spots)
    {
        var sight = Stacked(spots);

        Assert.That(sight.Run.Passed, sight.Run.ToString);
        Assert.That(sight.Run.Sent("ability", P4ActionId.CollectiveReprobation), Has.Count.EqualTo(2));
    }

    [Test]
    public void AStackOfTwoKillsBoth()
    {
        var sight = Stacked(FourAndFour((ShieldHealer, new Vector2(-6f, 3f)), (CasterDps, new Vector2(-4f, -1f))));

        Assert.That(sight.Deaths(), Is.EquivalentTo(new[] { (MeleeDpsB, TeaP4OpticalSight.TooFewInAStack), (OffTank, TeaP4OpticalSight.TooFewInAStack) }),
            sight.Run.ToString);
    }

    [Test]
    public void AStackTakenAloneWipesEveryoneAnInvulnerableTankToo()
    {
        var sight = Stacked(FourAndFour((OffTank, new Vector2(-6f, -3f)), (ShieldHealer, new Vector2(-6f, 3f)), (CasterDps, new Vector2(-4f, -1f))),
            invulnerable: MainTank);

        Assert.That(sight.Deaths(), Is.EquivalentTo(PerRole.All.Select(seat => (seat, TeaP4OpticalSight.AStackTakenAlone))), sight.Run.ToString);
        Assert.That(sight.Run.Deaths.Select(death => death.ActionId), Has.All.EqualTo(P4ActionId.Faithlessness));
    }

    // The two marked stand 8 y apart, and H1 between them is in both.
    private static Dictionary<PartyRole, Vector2> Close() => new()
    {
        [MeleeDpsA] = new(-4f, 0f), [MainTank] = new(-7f, 0f), [RegenHealer] = new(-6f, 2f), [PhysRangedDps] = new(-6f, -2f),
        [MeleeDpsB] = new(4f, 0f), [OffTank] = new(7f, 0f), [ShieldHealer] = new(6f, 2f), [CasterDps] = new(6f, -2f),
    };

    [Test]
    public void APlayerInBothStacksDies()
    {
        var spots = Close();
        spots[RegenHealer] = Vector2.Zero;
        var sight = Stacked(spots);

        Assert.That(sight.Deaths(), Is.EqualTo(new[] { (RegenHealer, TeaP4OpticalSight.InBothStacks) }), sight.Run.ToString);
    }

    [Test]
    public void ATankUnderItsInvulnerabilityInBothStacksIsSpared()
    {
        var spots = Close();
        spots[MainTank] = Vector2.Zero;
        var sight = Stacked(spots, invulnerable: MainTank);

        Assert.That(sight.Run.Passed, sight.Run.ToString);
    }

    [Test]
    public void InAStackOfTwoATankUnderItsInvulnerabilityLivesAndTheOtherDies()
    {
        var sight = Stacked(FourAndFour((MainTank, new Vector2(6f, 1f)), (OffTank, new Vector2(-8f, 0f)), (ShieldHealer, new Vector2(-6f, 3f)),
            (CasterDps, new Vector2(-4f, -1f))), invulnerable: MainTank);

        Assert.That(sight.Deaths(), Is.EqualTo(new[] { (MeleeDpsB, TeaP4OpticalSight.TooFewInAStack) }), sight.Run.ToString);
    }

    // M2 falls after the markers: its stack doesn't go, and M1's holds its rules alone, four in it.
    [Test]
    public void ADeadTargetsStackDoesNotGoAndTheOthersRulesHoldAlone()
    {
        var sight = Stacked(FourAndFour(), extra: (world, _) => world.Events.Add(2f,
            () => world.Party.Get(MeleeDpsB)!.Die(SimCharacterDeathExtensions.Environment, "the test")));

        Assert.That(sight.Deaths(), Is.EqualTo(new[] { (MeleeDpsB, "the test") }), sight.Run.ToString);
        Assert.That(sight.Run.Sent("ability", P4ActionId.CollectiveReprobation).Select(cast => sight.Seats[cast.Target]), Is.EqualTo(new[] { MeleeDpsA }));
    }

    [Test]
    public void ADeadTargetsStackDoesNotGoAndTheOtherTakenByTwoKillsThem()
    {
        var sight = Stacked(FourAndFour((MainTank, new Vector2(0f, -12f)), (RegenHealer, new Vector2(-14f, 10f))), extra: (world, _) => world.Events.Add(2f,
            () => world.Party.Get(MeleeDpsB)!.Die(SimCharacterDeathExtensions.Environment, "the test")));

        Assert.That(sight.Deaths().Skip(1), Is.EquivalentTo(new[] { (MeleeDpsA, TeaP4OpticalSight.TooFewInAStack), (PhysRangedDps, TeaP4OpticalSight.TooFewInAStack) }),
            sight.Run.ToString);
    }

    // β's stacks come with no markers: the same rules on the two it names.
    [TestCase(false)]
    [TestCase(true)]
    public void StacksWithoutMarkersPlayTheSame(bool twoInOne)
    {
        var spots = twoInOne ? FourAndFour((ShieldHealer, new Vector2(-6f, 3f)), (CasterDps, new Vector2(-4f, -1f))) : FourAndFour();
        var sight = Sighted(spots, (world, fight) => world.Events.FromRunStart(() =>
        {
            fight.OpticalSight.Stack(GoesOffAt, world.Party.Get(MeleeDpsA)!, world.Party.Get(MeleeDpsB)!);
            return true;
        }));

        Assert.That(sight.Markers(), Is.Empty);
        Assert.That(sight.Deaths(), Is.EquivalentTo(twoInOne ? new[] { (MeleeDpsB, TeaP4OpticalSight.TooFewInAStack), (OffTank, TeaP4OpticalSight.TooFewInAStack) } : []),
            sight.Run.ToString);
    }

    // -- His bar --

    [TestCase(TeaP4OpticalSightKind.Spread, P4ActionId.OpticalSightSpread)]
    [TestCase(TeaP4OpticalSightKind.Stack, P4ActionId.OpticalSightStack)]
    public void HisBarShowsTheKind(TeaP4OpticalSightKind kind, uint bar)
    {
        var sight = Sighted(Ring(), (_, fight) => fight.OpticalSightBar(MarkedAt, kind));

        var alexander = sight.Run.Spawned(P4ActorId.PerfectAlexanderBase).Single();
        Assert.That(sight.Run.Sent("cast", P4ActionId.OpticalSightSpread, P4ActionId.OpticalSightStack).Select(cast => (cast.ActionId, cast.Actor)),
            Is.EqualTo(new[] { (bar, alexander) }));
    }

    // -- The run --

    private sealed record Sight(TimelineRunResult Run, TeaP4PerfectAlexander Fight, Dictionary<string, PartyRole> Seats)
    {
        public IEnumerable<(PartyRole Seat, uint Lockon)> Markers()
            => Run.Rows.Where(row => row["kind"] is "ac" or "ac_self" && row["id"] == "0x22" && Seats.ContainsKey(row["actor"]))
                .Select(row => (Seats[row["actor"]], Convert.ToUInt32(row["p"].Split(',')[0], 16)));

        public IEnumerable<(PartyRole Role, string Reason)> Deaths() => Run.Deaths.Select(death => (death.Role, TeaP4OrdainedTests.Reason(death.Cause)));
    }

    private static Sight Spread(Dictionary<PartyRole, Vector2> spots, PartyRole? invulnerable = null)
        => Sighted(spots, (world, fight) =>
        {
            Invulnerable(world, invulnerable);
            fight.OpticalSight.Mark(MarkedAt, TeaP4OpticalSightKind.Spread, StackOrder);
            fight.OpticalSight.Reprobation(GoesOffAt, TeaP4OpticalSightKind.Spread);
        });

    private static Sight Stacked(Dictionary<PartyRole, Vector2> spots, PartyRole? invulnerable = null,
        Action<SimWorld, TeaP4PerfectAlexander>? extra = null)
        => Sighted(spots, (world, fight) =>
        {
            Invulnerable(world, invulnerable);
            fight.OpticalSight.Mark(MarkedAt, TeaP4OpticalSightKind.Stack, StackOrder);
            fight.OpticalSight.Reprobation(GoesOffAt, TeaP4OpticalSightKind.Stack);
            extra?.Invoke(world, fight);
        });

    // Hallowed Ground from 0.5.
    private static void Invulnerable(SimWorld world, PartyRole? seat)
    {
        if (seat is { } tank) world.Events.Add(0.5f, () => world.Party.Get(tank)!.AddStatus(82, 10f));
    }

    private static Sight Sighted(Dictionary<PartyRole, Vector2> spots, Action<SimWorld, TeaP4PerfectAlexander> schedule)
    {
        TeaP4PerfectAlexander? piece = null;
        TeaPresses? presses = null;
        Dictionary<string, PartyRole> seats = [];
        var run = TimelineRun.Execute(world =>
        {
            presses = new TeaPresses(world);
            var fight = piece = new TeaP4PerfectAlexander(world, presses);
            fight.Spawn(targetable: true);
            world.Events.Add(0.1f, () => TimelineRun.Place(world, spots));
            world.Events.Add(0.2f, () => seats = TimelineRun.Seats(world));
            schedule(world, fight);
            world.Events.Add(5f, () => { });
        }, new TimelineRunOptions { Phase = TeaZone.P4, Tick = () => piece?.Tick() });
        presses?.Dispose();
        return new Sight(run, piece!, seats);
    }
}
