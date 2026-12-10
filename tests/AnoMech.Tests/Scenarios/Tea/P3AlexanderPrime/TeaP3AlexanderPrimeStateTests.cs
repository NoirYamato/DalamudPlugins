using System.Reflection;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using AnoMech.Scenarios.Tea.P2Bjcc;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;

namespace AnoMech.Tests;

// The parts a run plays, which no setting picks, the State's forks, one per part that rolls, each made whatever part the
// run starts at, and Inception's rolls: its fork's draws in order, each drawn whether forced or not, the settings that
// force them and the pins that replace them. The player's seat is the main tank's; a host's rows play through
// PerRole.ForceSeats.
public class TeaP3AlexanderPrimeStateTests
{
    private static readonly PartyRole[] DamageDealers = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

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

    // -- The parts and the forks --

    [Test]
    public void TheStateDrawsNothingFromTheRunsStream([Range(1, 20)] int seed)
    {
        var (handed, untouched) = (new Rng(seed), new Rng(seed));
        _ = new TeaP3AlexanderPrimeState(handed, new SimParty(), new TeaP3AlexanderPrimeStateOverrides());

        Assert.That(handed.Next(1_000_000), Is.EqualTo(untouched.Next(1_000_000)));
    }

    [Test]
    public void EachForkIsMadeUnderItsName([Range(1, 20)] int seed)
    {
        var names = ForkNames(typeof(TeaP3AlexanderPrimeState));
        var drawn = new Rng(seed);
        for (var draw = 0; draw < 7; draw++) drawn.Next(100);

        Assert.Multiple(() =>
        {
            Assert.That(names, Is.EqualTo(new[] { "tea-p3-stasis", "tea-p3-inception" }));
            Assert.That(names.Intersect(ForkNames(typeof(TeaP1LivingLiquidState)).Concat(ForkNames(typeof(TeaP2BjccState)))
                .Concat(ForkNames(typeof(TeaP4PerfectAlexanderState)))), Is.Empty);
            foreach (var name in names)
                Assert.That(drawn.Fork(name).Next(1_000_000), Is.EqualTo(new Rng(seed).Fork(name).Next(1_000_000)), name);
        });
    }

    [Test]
    public void APinnedLastBeforeItsFirstIsTheFirst()
        => Assert.That(State(1, new() { Parts = (Inception, Stasis) }).Parts, Is.EqualTo(new TeaP3AlexanderPrimeParts(Inception, Inception)));

    // The Stasis part has its clock, two seconds before Temporal Stasis's cast, and Inception its own; the later parts none
    // yet. A whole run plays both.
    [Test]
    public void TheFirstTwoPartsHaveTheirClocksAndAWholeRunPlaysBoth()
    {
        Assert.Multiple(() =>
        {
            Assert.That(TeaP3AlexanderPrimeParts.Whole, Is.EqualTo(new TeaP3AlexanderPrimeParts(Stasis, Inception)));
            Assert.That(new TeaP3AlexanderPrimeState(new Rng(1), new SimParty(), new()).Parts, Is.EqualTo(new TeaP3AlexanderPrimeParts(Stasis, Inception)));
            Assert.That(TeaP3AlexanderPrimeParts.FightClock(Stasis), Is.EqualTo(-2.0f));
            Assert.That(TeaP3AlexanderPrimeParts.FightClock(Inception), Is.EqualTo(40.03f));
            Assert.That(new TeaP3AlexanderPrimeParts(Stasis, Inception).Start(Inception), Is.EqualTo(42.03f).Within(1e-4f));
            Assert.That(new TeaP3AlexanderPrimeParts(Inception, Inception).Start(Inception), Is.Zero);
            foreach (var part in new[] { Wormhole, Judgment })
                Assert.That(() => TeaP3AlexanderPrimeParts.FightClock(part), Throws.TypeOf<ArgumentOutOfRangeException>(), part.ToString());
        });
    }

    // The overrides hold no part a setting could pick, and no pin: they are internal, which settings sync, the summary and
    // a kept setup skip.
    [Test]
    public void ThePinsAreNeitherShownNorSerialized()
    {
        var pinned = new TeaP3AlexanderPrimeStateOverrides
        {
            Parts = (Inception, Inception),
            PlayerPressesItsOwnActions = true,
            StasisDeal = PerRole.All.ToDictionary(seat => seat, _ => TeaP3StasisDebuff.Nothing),
            OrbHoldersPin = [MainTank, OffTank, RegenHealer, ShieldHealer],
            RestrainingOrderTankPin = OffTank,
            InceptionDealPin = (MeleeDpsA, MeleeDpsB),
            SacramentSpotPin = 3,
        };
        var json = ScenarioSettingsSync.Serialize(pinned)!;
        var peer = new TeaP3AlexanderPrimeStateOverrides();

        Assert.Multiple(() =>
        {
            foreach (var name in new[] { "Parts", "PlayerPressesItsOwnActions", "StasisDeal", "OrbHoldersPin", "RestrainingOrderTankPin", "InceptionDealPin", "SacramentSpotPin" })
                Assert.That(json, Does.Not.Contain(name));
            Assert.That(ScenarioSettingsSync.Apply(peer, json), Is.True);
            Assert.That((peer.Parts, peer.OrbHoldersPin, peer.RestrainingOrderTankPin, peer.InceptionDealPin, peer.SacramentSpotPin),
                Is.EqualTo(((ValueTuple<TeaP3AlexanderPrimePart, TeaP3AlexanderPrimePart>?)null, (IReadOnlyList<PartyRole>?)null, (PartyRole?)null,
                    ((PartyRole, PartyRole)?)null, (int?)null)));
        });
    }

    // TEA has no automarkers.
    [Test]
    public void NoAutomarkersAnywhere()
    {
        const BindingFlags every = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var members = typeof(TeaP3AlexanderPrimeStateOverrides).GetProperties(every)
            .Concat(typeof(TeaP3AlexanderPrimeState).GetProperties(every))
            .Select(property => property.Name);

        Assert.That(members, Has.None.Contains("Automarker").And.None.Contains("Marks"));
    }

    // -- Inception's rolls --

    // The fork's draws written out: his side, everyone's order (its first four the orbs'), the orbs' order among them, the
    // tank's Restraining Order, the damage dealers' order (its first the Restraining Order's, its second the Shared
    // Sentence) and the Sacrament spot.
    [Test]
    public void InceptionsForkDrawsInOrder([Range(1, 20)] int seed)
    {
        var rolls = new Rng(seed).Fork("tea-p3-inception");
        var north = rolls.NextBool();
        var everyone = rolls.Shuffle(PerRole.All);
        var orbOrder = rolls.Shuffle(Enumerable.Range(0, 4));
        var onTheMainTank = rolls.NextBool();
        var damageDealers = rolls.Shuffle(DamageDealers);
        var spot = rolls.NextInt(8);

        var state = State(seed, new());

        Assert.Multiple(() =>
        {
            Assert.That(state.HeStandsNorthForInception, Is.EqualTo(north));
            Assert.That(state.OrbHolders, Is.EqualTo(orbOrder.Select(orb => everyone[orb])));
            Assert.That(state.CrystalHolders, Is.EquivalentTo(everyone.Skip(4)));
            Assert.That(state.RestrainingOrderTank, Is.EqualTo(onTheMainTank ? MainTank : OffTank));
            Assert.That((state.RestrainingOrderDps, state.SharedSentence), Is.EqualTo((damageDealers[0], damageDealers[1])));
            Assert.That(state.AggravatedAssaults, Is.EquivalentTo(damageDealers.Skip(2)));
            Assert.That(state.SacramentSpot, Is.EqualTo(spot));
        });
    }

    [Test]
    public void EverySideOrbSeatAndSacramentSpotComesUp()
    {
        var states = Enumerable.Range(1, 400).Select(seed => State(seed, new())).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(states.Select(state => state.HeStandsNorthForInception).Distinct().Count(), Is.EqualTo(2));
            Assert.That(states.SelectMany(state => state.OrbHolders).Distinct(), Is.EquivalentTo(PerRole.All));
            Assert.That(states.Select(state => state.SacramentSpot).Distinct().Count(), Is.EqualTo(8));
            Assert.That(states.Select(state => state.RestrainingOrderTank).Distinct(), Is.EquivalentTo(new[] { MainTank, OffTank }));
            Assert.That(states.Select(state => state.SharedSentence).Distinct(), Is.EquivalentTo(DamageDealers));
        });
    }

    // The Stasis's fork is untouched by Inception's: forcing all of Inception leaves the Stasis as the seed had it.
    [Test]
    public void TheStasissRollsAreUntouched([Range(1, 20)] int seed)
    {
        var free = State(seed, new());
        var forced = State(seed, new()
        {
            AlexanderPrimeForInception = TeaP3InceptionSide.South,
            Plasmasphere = { Mine = true },
            InceptionDebuff = { Mine = TeaP3InceptionDebuff.RestrainingOrder },
        });

        Assert.That((forced.StasisDebuffs, forced.BruteJusticeWest), Is.EqualTo((free.StasisDebuffs, free.BruteJusticeWest)));
    }

    // A start at Inception rolls what a run from the Stasis rolls on the same seed.
    [Test]
    public void AStartAtInceptionRollsAsARunFromTheStart([Range(1, 20)] int seed)
    {
        var (fromTheStart, atInception) = (State(seed, new()), State(seed, new() { Parts = (Inception, Inception) }));

        Assert.That((atInception.HeStandsNorthForInception, atInception.OrbHolders, atInception.RestrainingOrderTank, atInception.RestrainingOrderDps,
                atInception.SharedSentence, atInception.SacramentSpot),
            Is.EqualTo((fromTheStart.HeStandsNorthForInception, fromTheStart.OrbHolders, fromTheStart.RestrainingOrderTank, fromTheStart.RestrainingOrderDps,
                fromTheStart.SharedSentence, fromTheStart.SacramentSpot)));
    }

    private static IEnumerable<TestCaseData> EachForced()
    {
        yield return new TestCaseData((Action<TeaP3AlexanderPrimeStateOverrides>)(o => o.AlexanderPrimeForInception = TeaP3InceptionSide.North))
            .SetArgDisplayNames("his side");
        yield return new TestCaseData((Action<TeaP3AlexanderPrimeStateOverrides>)(o => o.Plasmasphere.Mine = true)).SetArgDisplayNames("your Plasmasphere");
        yield return new TestCaseData((Action<TeaP3AlexanderPrimeStateOverrides>)(o => o.InceptionDebuff.Mine = TeaP3InceptionDebuff.RestrainingOrder))
            .SetArgDisplayNames("your future in Inception");
    }

    [TestCaseSource(nameof(EachForced))]
    public void EachRollIsDrawnWhetherItIsForcedOrNot(Action<TeaP3AlexanderPrimeStateOverrides> force)
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var overrides = new TeaP3AlexanderPrimeStateOverrides();
            force(overrides);
            var (free, forced) = (State(seed, new()), State(seed, overrides));

            if (overrides.AlexanderPrimeForInception is null)
                Assert.That(forced.HeStandsNorthForInception, Is.EqualTo(free.HeStandsNorthForInception), $"seed {seed}");
            if (!overrides.Plasmasphere.AnySet) Assert.That(forced.OrbHolders, Is.EqualTo(free.OrbHolders), $"seed {seed}");
            if (!overrides.InceptionDebuff.AnySet) Assert.That(forced.RestrainingOrderTank, Is.EqualTo(free.RestrainingOrderTank), $"seed {seed}");
            Assert.That((forced.RestrainingOrderDps, forced.SharedSentence, forced.SacramentSpot),
                Is.EqualTo((free.RestrainingOrderDps, free.SharedSentence, free.SacramentSpot)), $"seed {seed}");
        }
    }

    [TestCase(TeaP3InceptionSide.North, true)]
    [TestCase(TeaP3InceptionSide.South, false)]
    public void AForcedSideIsTaken(TeaP3InceptionSide side, bool north)
        => Assert.That(Enumerable.Range(1, 10).Select(seed => State(seed, new() { AlexanderPrimeForInception = side }).HeStandsNorthForInception),
            Is.All.EqualTo(north));

    [TestCase(true)]
    [TestCase(false)]
    public void YourPlasmasphereIsTakenOnEverySeed(bool asked)
        => Assert.That(Enumerable.Range(1, 40).Select(seed => State(seed, new() { Plasmasphere = { Mine = asked } }).OrbHolders.Contains(MainTank)),
            Is.All.EqualTo(asked));

    // The main tank asking for Restraining Order takes it; asking for nothing hands it to the off tank.
    [TestCase(TeaP3InceptionDebuff.RestrainingOrder, MainTank)]
    [TestCase(TeaP3InceptionDebuff.Nothing, OffTank)]
    public void YourFutureInInceptionIsTakenOnEverySeed(TeaP3InceptionDebuff asked, PartyRole restrainingOrder)
        => Assert.That(Enumerable.Range(1, 20).Select(seed => State(seed, new() { InceptionDebuff = { Mine = asked } }).RestrainingOrderTank),
            Is.All.EqualTo(restrainingOrder));

    // A host's rows: four seats asking for an orb take all four, and each damage dealer's future is the one it asked for.
    [Test]
    public void AHostsRowsAreTakenOnEverySeed()
    {
        var overrides = new TeaP3AlexanderPrimeStateOverrides();
        foreach (var seat in new[] { OffTank, ShieldHealer, MeleeDpsB, CasterDps }) overrides.Plasmasphere[seat] = true;
        overrides.InceptionDebuff[OffTank] = TeaP3InceptionDebuff.RestrainingOrder;
        overrides.InceptionDebuff[CasterDps] = TeaP3InceptionDebuff.RestrainingOrder;
        overrides.InceptionDebuff[MeleeDpsA] = TeaP3InceptionDebuff.SharedSentence;
        overrides.InceptionDebuff[MeleeDpsB] = TeaP3InceptionDebuff.AggravatedAssault;

        Hosting(() =>
        {
            Assert.That(overrides.Validate().Problems, Is.Empty);
            for (var seed = 1; seed <= 40; seed++)
            {
                var state = State(seed, overrides);
                Assert.That(state.OrbHolders, Is.EquivalentTo(new[] { OffTank, ShieldHealer, MeleeDpsB, CasterDps }), $"seed {seed}");
                Assert.That((state.RestrainingOrderTank, state.RestrainingOrderDps, state.SharedSentence),
                    Is.EqualTo((OffTank, CasterDps, MeleeDpsA)), $"seed {seed}");
            }
        });
    }

    [Test]
    public void ThePinsReplaceTheDraws()
    {
        var state = State(3, new()
        {
            OrbHoldersPin = [CasterDps, MainTank, RegenHealer, MeleeDpsB],
            RestrainingOrderTankPin = OffTank,
            InceptionDealPin = (PhysRangedDps, MeleeDpsA),
            SacramentSpotPin = 5,
            Plasmasphere = { Mine = false },
        });

        Assert.Multiple(() =>
        {
            Assert.That(state.OrbHolders, Is.EqualTo(new[] { CasterDps, MainTank, RegenHealer, MeleeDpsB }));
            Assert.That((state.RestrainingOrderTank, state.RestrainingOrderDps, state.SharedSentence, state.SacramentSpot),
                Is.EqualTo((OffTank, PhysRangedDps, MeleeDpsA, 5)));
            Assert.That(state.AggravatedAssaults, Is.EquivalentTo(new[] { MeleeDpsB, CasterDps }));
        });
    }

    // -- The settings' conflicts --

    [Test]
    public void ALocalRunsOwnRowCannotConflict()
    {
        var overrides = new TeaP3AlexanderPrimeStateOverrides { InceptionDebuff = { Mine = TeaP3InceptionDebuff.SharedSentence } };
        overrides.Plasmasphere[OffTank] = true;

        Assert.That(overrides.Validate().Any, Is.False);
    }

    private static IEnumerable<TestCaseData> RefusedRows()
    {
        TestCaseData Rows(string name, params (PartyRole Seat, Action<TeaP3AlexanderPrimeStateOverrides, PartyRole> Ask)[] rows)
            => new TestCaseData((Action<TeaP3AlexanderPrimeStateOverrides>)(o =>
            {
                foreach (var (seat, ask) in rows) ask(o, seat);
            })).SetArgDisplayNames(name);
        static void Orb(TeaP3AlexanderPrimeStateOverrides o, PartyRole seat) => o.Plasmasphere[seat] = true;
        static void NoOrb(TeaP3AlexanderPrimeStateOverrides o, PartyRole seat) => o.Plasmasphere[seat] = false;
        static Action<TeaP3AlexanderPrimeStateOverrides, PartyRole> Future(TeaP3InceptionDebuff debuff) => (o, seat) => o.InceptionDebuff[seat] = debuff;

        yield return Rows("five orbs", PerRole.All.Take(5).Select(seat => (seat, (Action<TeaP3AlexanderPrimeStateOverrides, PartyRole>)Orb)).ToArray());
        yield return Rows("five refusing an orb", PerRole.All.Take(5).Select(seat => (seat, (Action<TeaP3AlexanderPrimeStateOverrides, PartyRole>)NoOrb)).ToArray());
        yield return Rows("both tanks' Restraining Order", (MainTank, Future(TeaP3InceptionDebuff.RestrainingOrder)), (OffTank, Future(TeaP3InceptionDebuff.RestrainingOrder)));
        yield return Rows("neither tank's Restraining Order", (MainTank, Future(TeaP3InceptionDebuff.Nothing)), (OffTank, Future(TeaP3InceptionDebuff.Nothing)));
        yield return Rows("two damage dealers' Restraining Order", (MeleeDpsA, Future(TeaP3InceptionDebuff.RestrainingOrder)), (CasterDps, Future(TeaP3InceptionDebuff.RestrainingOrder)));
        yield return Rows("two Shared Sentences", (MeleeDpsA, Future(TeaP3InceptionDebuff.SharedSentence)), (MeleeDpsB, Future(TeaP3InceptionDebuff.SharedSentence)));
        yield return Rows("three Assaults", DamageDealers.Take(3).Select(seat => (seat, Future(TeaP3InceptionDebuff.AggravatedAssault))).ToArray());
        yield return Rows("a damage dealer with nothing", (MeleeDpsA, Future(TeaP3InceptionDebuff.Nothing)));
        yield return Rows("a tank's Shared Sentence", (OffTank, Future(TeaP3InceptionDebuff.SharedSentence)));
        yield return Rows("a healer's Restraining Order", (RegenHealer, Future(TeaP3InceptionDebuff.RestrainingOrder)));
    }

    [TestCaseSource(nameof(RefusedRows))]
    public void AHostsRowsNoDealingCanHonourAreRefused(Action<TeaP3AlexanderPrimeStateOverrides> ask)
    {
        var overrides = new TeaP3AlexanderPrimeStateOverrides();
        ask(overrides);

        Hosting(() => Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1)));
    }

    private static TeaP3AlexanderPrimeState State(int seed, TeaP3AlexanderPrimeStateOverrides overrides)
        => new(new Rng(seed), new SimParty(), overrides);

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

    // A State's fork names, its private string constants, in declaration order.
    private static string[] ForkNames(Type state)
        => state.GetFields(BindingFlags.Static | BindingFlags.NonPublic)
            .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Where(name => name.StartsWith("tea-p", StringComparison.Ordinal))
            .ToArray();
}
