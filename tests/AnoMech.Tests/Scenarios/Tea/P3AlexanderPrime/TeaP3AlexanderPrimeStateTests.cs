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
            Assert.That(names, Is.EqualTo(new[] { "tea-p3-stasis", "tea-p3-inception", "tea-p3-wormhole" }));
            Assert.That(names.Intersect(ForkNames(typeof(TeaP1LivingLiquidState)).Concat(ForkNames(typeof(TeaP2BjccState)))
                .Concat(ForkNames(typeof(TeaP4PerfectAlexanderState)))), Is.Empty);
            foreach (var name in names)
                Assert.That(drawn.Fork(name).Next(1_000_000), Is.EqualTo(new Rng(seed).Fork(name).Next(1_000_000)), name);
        });
    }

    [Test]
    public void APinnedLastBeforeItsFirstIsTheFirst()
        => Assert.That(State(1, new() { Parts = (Inception, Stasis) }).Parts, Is.EqualTo(new TeaP3AlexanderPrimeParts(Inception, Inception)));

    // The Stasis part has its clock, two seconds before Temporal Stasis's cast, Inception its own and Wormhole its own, 1 s
    // before Wormhole Formation, where Inception's last Chastening Heat leaves the fight; Judgment none yet. A whole run
    // plays the three.
    [Test]
    public void EachPartHasItsClockAndAWholeRunPlaysThemAll()
    {
        Assert.Multiple(() =>
        {
            Assert.That(TeaP3AlexanderPrimeParts.Whole, Is.EqualTo(new TeaP3AlexanderPrimeParts(Stasis, Judgment)));
            Assert.That(new TeaP3AlexanderPrimeState(new Rng(1), new SimParty(), new()).Parts, Is.EqualTo(new TeaP3AlexanderPrimeParts(Stasis, Judgment)));
            Assert.That(TeaP3AlexanderPrimeParts.FightClock(Stasis), Is.EqualTo(-2.0f));
            Assert.That(TeaP3AlexanderPrimeParts.FightClock(Inception), Is.EqualTo(40.03f));
            Assert.That(TeaP3AlexanderPrimeParts.FightClock(Wormhole), Is.EqualTo(132.45f));
            Assert.That(TeaP3AlexanderPrimeParts.FightClock(Judgment), Is.EqualTo(185.17f));
            Assert.That(new TeaP3AlexanderPrimeParts(Stasis, Judgment).Start(Inception), Is.EqualTo(42.03f).Within(1e-4f));
            Assert.That(new TeaP3AlexanderPrimeParts(Stasis, Judgment).Start(Wormhole), Is.EqualTo(134.45f).Within(1e-4f));
            Assert.That(new TeaP3AlexanderPrimeParts(Stasis, Judgment).Start(Judgment), Is.EqualTo(187.17f).Within(1e-4f));
            Assert.That(new TeaP3AlexanderPrimeParts(Inception, Wormhole).Start(Wormhole), Is.EqualTo(92.42f).Within(1e-4f));
            Assert.That(new TeaP3AlexanderPrimeParts(Wormhole, Judgment).Start(Judgment), Is.EqualTo(52.72f).Within(1e-4f));
            Assert.That(new TeaP3AlexanderPrimeParts(Inception, Inception).Start(Inception), Is.Zero);
            Assert.That(new TeaP3AlexanderPrimeParts(Wormhole, Wormhole).Start(Wormhole), Is.Zero);
            Assert.That(new TeaP3AlexanderPrimeParts(Judgment, Judgment).Start(Judgment), Is.Zero);
        });
    }

    // Start from picks the first part; the run plays on to the last blow. A pinned range wins over it.
    [TestCase(Stasis)]
    [TestCase(Inception)]
    [TestCase(Wormhole)]
    [TestCase(Judgment)]
    public void StartFromPlaysFromThatPartToTheLastBlow(TeaP3AlexanderPrimePart part)
    {
        Assert.That(State(1, new() { StartFrom = part }).Parts, Is.EqualTo(new TeaP3AlexanderPrimeParts(part, Judgment)));
        Assert.That(State(1, new() { StartFrom = part, Parts = (Stasis, Inception) }).Parts, Is.EqualTo(new TeaP3AlexanderPrimeParts(Stasis, Inception)));
    }

    // Start from travels and is kept; a part this build doesn't know plays the whole phase.
    [Test]
    public void StartFromTravelsAndAnUnknownPartPlaysTheWholePhase()
    {
        var peer = new TeaP3AlexanderPrimeStateOverrides();
        var unknown = new TeaP3AlexanderPrimeStateOverrides();

        Assert.Multiple(() =>
        {
            Assert.That(ScenarioSettingsSync.Apply(peer, ScenarioSettingsSync.Serialize(new TeaP3AlexanderPrimeStateOverrides { StartFrom = Wormhole })!), Is.True);
            Assert.That(peer.StartFrom, Is.EqualTo(Wormhole));
            Assert.That(ScenarioSettingsSync.Apply(unknown, "{\"StartFrom\":25}"), Is.True);
            Assert.That(State(1, unknown).Parts, Is.EqualTo(TeaP3AlexanderPrimeParts.Whole));
        });
    }

    // The pins are internal, which settings sync, the summary and a kept setup skip.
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
            LimitCutNumbersPin = PerRole.All,
            EnumerationsPin = [MeleeDpsA, CasterDps],
        };
        var json = ScenarioSettingsSync.Serialize(pinned)!;
        var peer = new TeaP3AlexanderPrimeStateOverrides();

        Assert.Multiple(() =>
        {
            foreach (var name in new[] { "Parts", "PlayerPressesItsOwnActions", "StasisDeal", "OrbHoldersPin", "RestrainingOrderTankPin", "InceptionDealPin", "SacramentSpotPin",
                         "LimitCutNumbersPin", "EnumerationsPin" })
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

    // -- Wormhole's rolls --

    // The fork's draws written out: Brute Justice's side, the wormholes' pair, the numbers, the damage dealers' order (its
    // first two marked), each chakram's aim order, Incinerating Heat's order and the order a dead number's hit goes by.
    [Test]
    public void WormholesForkDrawsInOrder([Range(1, 20)] int seed)
    {
        var rolls = new Rng(seed).Fork("tea-p3-wormhole");
        var northWest = rolls.NextBool();
        var mirrored = rolls.NextBool();
        var numbers = rolls.Shuffle(PerRole.All);
        var damageDealers = rolls.Shuffle(DamageDealers);
        var aims = new[] { rolls.Shuffle(PerRole.All), rolls.Shuffle(PerRole.All) };
        var heat = rolls.Shuffle(PerRole.All);
        var standIns = rolls.Shuffle(PerRole.All);

        var state = State(seed, new());

        Assert.Multiple(() =>
        {
            Assert.That((state.BruteJusticeNorthWest, state.WormholesMirrored), Is.EqualTo((northWest, mirrored)));
            Assert.That(state.LimitCutNumbers, Is.EqualTo(numbers));
            Assert.That(state.Enumerations, Is.EqualTo(damageDealers.Take(2)));
            Assert.That(state.ChakramAims[0], Is.EqualTo(aims[0]));
            Assert.That(state.ChakramAims[1], Is.EqualTo(aims[1]));
            Assert.That(state.IncineratingHeatOrder, Is.EqualTo(heat));
            Assert.That(state.DeadNumbersHitsGoTo, Is.EqualTo(standIns));
            foreach (var seat in PerRole.All) Assert.That(state.LimitCutNumbers[state.LimitCutNumberOf(seat) - 1], Is.EqualTo(seat));
        });
    }

    [Test]
    public void EverySideWormholePairNumberAndMarkedPairComesUp()
    {
        var states = Enumerable.Range(1, 400).Select(seed => State(seed, new())).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(states.Select(state => state.BruteJusticeNorthWest).Distinct().Count(), Is.EqualTo(2));
            Assert.That(states.Select(state => state.WormholesMirrored).Distinct().Count(), Is.EqualTo(2));
            foreach (var seat in PerRole.All)
                Assert.That(states.Select(state => state.LimitCutNumberOf(seat)).Distinct().Order(), Is.EqualTo(Enumerable.Range(1, 8)), seat.ToString());
            Assert.That(states.Select(state => string.Join(",", state.Enumerations.Order())).Distinct().Count(), Is.EqualTo(6));
            Assert.That(states.SelectMany(state => state.Enumerations), Is.All.Matches<PartyRole>(seat => seat.IsDps()));
        });
    }

    // The earlier parts' forks are untouched by Wormhole's: forcing all of Wormhole leaves them as the seed had them.
    [Test]
    public void TheEarlierPartsRollsAreUntouchedByWormholes([Range(1, 20)] int seed)
    {
        var free = State(seed, new());
        var forced = State(seed, new()
        {
            BruteJusticeForWormhole = TeaP3RobotSide.East,
            Wormholes = TeaP3WormholePair.WestSouthWestAndEastNorthEast,
            LimitCutNumber = { Mine = 3 },
            Enumeration = { Mine = true },
        });

        Assert.That((forced.StasisDebuffs, forced.BruteJusticeWest, forced.HeStandsNorthForInception, forced.OrbHolders, forced.RestrainingOrderTank,
                forced.RestrainingOrderDps, forced.SharedSentence, forced.SacramentSpot),
            Is.EqualTo((free.StasisDebuffs, free.BruteJusticeWest, free.HeStandsNorthForInception, free.OrbHolders, free.RestrainingOrderTank,
                free.RestrainingOrderDps, free.SharedSentence, free.SacramentSpot)));
    }

    // A start at Wormhole rolls what a run from the Stasis rolls on the same seed.
    [Test]
    public void AStartAtWormholeRollsAsARunFromTheStart([Range(1, 20)] int seed)
    {
        var (fromTheStart, atWormhole) = (State(seed, new()), State(seed, new() { Parts = (Wormhole, Wormhole) }));

        Assert.That(Wormholes(atWormhole), Is.EqualTo(Wormholes(fromTheStart)));
    }

    private static IEnumerable<TestCaseData> EachWormholeRollForced()
    {
        yield return new TestCaseData((Action<TeaP3AlexanderPrimeStateOverrides>)(o => o.BruteJusticeForWormhole = TeaP3RobotSide.West))
            .SetArgDisplayNames("Brute Justice's side");
        yield return new TestCaseData((Action<TeaP3AlexanderPrimeStateOverrides>)(o => o.Wormholes = TeaP3WormholePair.WestNorthWestAndEastSouthEast))
            .SetArgDisplayNames("the wormholes");
        yield return new TestCaseData((Action<TeaP3AlexanderPrimeStateOverrides>)(o => o.LimitCutNumber.Mine = 5)).SetArgDisplayNames("your number");
        yield return new TestCaseData((Action<TeaP3AlexanderPrimeStateOverrides>)(o => o.Enumeration[CasterDps] = true)).SetArgDisplayNames("an Enumeration");
    }

    [TestCaseSource(nameof(EachWormholeRollForced))]
    public void EachOfWormholesRollsIsDrawnWhetherItIsForcedOrNot(Action<TeaP3AlexanderPrimeStateOverrides> force)
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var overrides = new TeaP3AlexanderPrimeStateOverrides();
            force(overrides);
            var (free, forced) = Hosted(() => (State(seed, new()), State(seed, overrides)));

            if (overrides.BruteJusticeForWormhole is null)
                Assert.That(forced.BruteJusticeNorthWest, Is.EqualTo(free.BruteJusticeNorthWest), $"seed {seed}");
            if (overrides.Wormholes is null) Assert.That(forced.WormholesMirrored, Is.EqualTo(free.WormholesMirrored), $"seed {seed}");
            if (!overrides.LimitCutNumber.AnySet) Assert.That(forced.LimitCutNumbers, Is.EqualTo(free.LimitCutNumbers), $"seed {seed}");
            if (!overrides.Enumeration.AnySet) Assert.That(forced.Enumerations, Is.EqualTo(free.Enumerations), $"seed {seed}");
            Assert.That((forced.ChakramAims, forced.IncineratingHeatOrder, forced.DeadNumbersHitsGoTo),
                Is.EqualTo((free.ChakramAims, free.IncineratingHeatOrder, free.DeadNumbersHitsGoTo)), $"seed {seed}");
        }
    }

    [TestCase(TeaP3RobotSide.West, true)]
    [TestCase(TeaP3RobotSide.East, false)]
    public void AForcedSideForWormholeIsTaken(TeaP3RobotSide side, bool northWest)
        => Assert.That(Enumerable.Range(1, 10).Select(seed => State(seed, new() { BruteJusticeForWormhole = side }).BruteJusticeNorthWest),
            Is.All.EqualTo(northWest));

    [TestCase(TeaP3WormholePair.WestNorthWestAndEastSouthEast, false)]
    [TestCase(TeaP3WormholePair.WestSouthWestAndEastNorthEast, true)]
    public void AForcedWormholePairIsTaken(TeaP3WormholePair pair, bool mirrored)
        => Assert.That(Enumerable.Range(1, 10).Select(seed => State(seed, new() { Wormholes = pair }).WormholesMirrored), Is.All.EqualTo(mirrored));

    [Test]
    public void YourNumberIsTakenOnEverySeed([Range(1, 8)] int number)
        => Assert.That(Enumerable.Range(1, 20).Select(seed => State(seed, new() { LimitCutNumber = { Mine = number } }).LimitCutNumberOf(MainTank)),
            Is.All.EqualTo(number));

    // A damage dealer asking for an Enumeration is always marked, and one refusing never; a tank's row is no damage
    // dealer's, and the roll stands.
    [TestCase(CasterDps, true)]
    [TestCase(CasterDps, false)]
    [TestCase(MeleeDpsA, true)]
    [TestCase(MeleeDpsA, false)]
    public void AnEnumerationAskedOrRefusedIsTakenOnEverySeed(PartyRole seat, bool asked)
    {
        var overrides = new TeaP3AlexanderPrimeStateOverrides();
        overrides.Enumeration[seat] = asked;

        Hosting(() => Assert.That(Enumerable.Range(1, 40).Select(seed => State(seed, overrides).Enumerations.Contains(seat)), Is.All.EqualTo(asked)));
    }

    // A host's rows: every number asked for is taken, and the two damage dealers asking for an Enumeration are marked.
    [Test]
    public void AHostsWormholeRowsAreTakenOnEverySeed()
    {
        var overrides = new TeaP3AlexanderPrimeStateOverrides();
        foreach (var (seat, number) in PerRole.All.Select((seat, k) => (seat, 8 - k))) overrides.LimitCutNumber[seat] = number;
        overrides.Enumeration[MeleeDpsB] = true;
        overrides.Enumeration[PhysRangedDps] = true;

        Hosting(() =>
        {
            Assert.That(overrides.Validate().Problems, Is.Empty);
            for (var seed = 1; seed <= 40; seed++)
            {
                var state = State(seed, overrides);
                Assert.That(state.LimitCutNumbers, Is.EqualTo(PerRole.All.Reverse()), $"seed {seed}");
                Assert.That(state.Enumerations, Is.EquivalentTo(new[] { MeleeDpsB, PhysRangedDps }), $"seed {seed}");
            }
        });
    }

    [Test]
    public void WormholesPinsReplaceTheDraws()
    {
        var numbers = new[] { CasterDps, MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps };
        var state = State(3, new() { LimitCutNumbersPin = numbers, EnumerationsPin = [MeleeDpsA, CasterDps], LimitCutNumber = { Mine = 4 } });

        Assert.That((state.LimitCutNumbers, state.Enumerations), Is.EqualTo((numbers, new[] { MeleeDpsA, CasterDps })));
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
        yield return Rows("two seats' number 4", (OffTank, (o, seat) => o.LimitCutNumber[seat] = 4), (CasterDps, (o, seat) => o.LimitCutNumber[seat] = 4));
        yield return Rows("three Enumerations", DamageDealers.Take(3).Select(seat => (seat, (Action<TeaP3AlexanderPrimeStateOverrides, PartyRole>)((o, s) => o.Enumeration[s] = true))).ToArray());
        yield return Rows("three refusing an Enumeration", DamageDealers.Take(3).Select(seat => (seat, (Action<TeaP3AlexanderPrimeStateOverrides, PartyRole>)((o, s) => o.Enumeration[s] = false))).ToArray());
        yield return Rows("a healer's Enumeration", (ShieldHealer, (o, seat) => o.Enumeration[seat] = true));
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

    private static string Wormholes(TeaP3AlexanderPrimeState s)
        => string.Join(" ", s.BruteJusticeNorthWest, s.WormholesMirrored, string.Join(",", s.LimitCutNumbers), string.Join(",", s.Enumerations),
            string.Join(";", s.ChakramAims.Select(aim => string.Join(",", aim))), string.Join(",", s.IncineratingHeatOrder), string.Join(",", s.DeadNumbersHitsGoTo));

    private static T Hosted<T>(Func<T> read)
    {
        var result = default(T)!;
        Hosting(() => result = read());
        return result;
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

    // A State's fork names, its private string constants, in declaration order.
    private static string[] ForkNames(Type state)
        => state.GetFields(BindingFlags.Static | BindingFlags.NonPublic)
            .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Where(name => name.StartsWith("tea-p", StringComparison.Ordinal))
            .ToArray();
}
