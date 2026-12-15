using System.Reflection;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using AnoMech.Scenarios.Tea.P2Bjcc;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;

namespace AnoMech.Tests;

// The parts a run plays, which no setting picks, and the State's forks, one per part that rolls, each made whatever part
// the run starts at. A run without a pin plays the parts built; a headless run's pin picks others.
public class TeaP4PerfectAlexanderStateTests
{
    private static readonly TeaP4PerfectAlexanderPart[] EveryPart = [FinalWord, Alpha, Beta, Judgment, Prison];

    // Two streams of one seed, one of them handed to a State: their next draws agree.
    [Test]
    public void TheStateDrawsNothingFromTheRunsStream([Range(1, 20)] int seed)
    {
        var (handed, untouched) = (new Rng(seed), new Rng(seed));
        _ = new TeaP4PerfectAlexanderState(handed, new SimParty(), Pinned(FinalWord, Prison));

        Assert.That(handed.Next(1_000_000), Is.EqualTo(untouched.Next(1_000_000)));
    }

    // One fork for each part that rolls, in the fight's order, under names no other TEA phase uses; and a fork of a seed
    // and a name is the same however much the run's stream, or another fork, has been drawn for, so a draw a part adds to
    // its own leaves every other part's rolls as the seed had them.
    [Test]
    public void EachForkIsMadeUnderItsName([Range(1, 20)] int seed)
    {
        var names = ForkNames(typeof(TeaP4PerfectAlexanderState));
        var drawn = new Rng(seed);
        for (var draw = 0; draw < 7; draw++) drawn.Next(100);
        var earlier = drawn.Fork(names[0]);
        for (var draw = 0; draw < 7; draw++) earlier.Next(100);

        Assert.Multiple(() =>
        {
            Assert.That(names, Is.EqualTo(new[] { "tea-p4-final-word", "tea-p4-alpha", "tea-p4-beta", "tea-p4-judgment", "tea-p4-prison" }));
            Assert.That(names.Intersect(ForkNames(typeof(TeaP1LivingLiquidState)).Concat(ForkNames(typeof(TeaP2BjccState)))), Is.Empty);
            foreach (var name in names)
                Assert.That(drawn.Fork(name).Next(1_000_000), Is.EqualTo(new Rng(seed).Fork(name).Next(1_000_000)), name);
        });
    }

    [Test]
    public void APinnedLastBeforeItsFirstIsTheFirst()
        => Assert.That(Parts(Pinned(Judgment, Alpha)), Is.EqualTo(new TeaP4PerfectAlexanderParts(Judgment, Judgment)));

    // A headless run's pin is taken as it is: a later start, an earlier end, or both.
    [TestCase(FinalWord, Prison)]
    [TestCase(FinalWord, FinalWord)]
    [TestCase(Alpha, Beta)]
    [TestCase(Judgment, Prison)]
    [TestCase(Prison, Prison)]
    public void AHeadlessRunsPinIsTakenAsItIs(TeaP4PerfectAlexanderPart first, TeaP4PerfectAlexanderPart last)
        => Assert.That(Parts(Pinned(first, last)), Is.EqualTo(new TeaP4PerfectAlexanderParts(first, last)));

    [Test]
    public void APartIsPlayedWhenItLiesBetweenTheFirstAndTheLast()
    {
        var middle = new TeaP4PerfectAlexanderParts(Alpha, Judgment);

        Assert.That(EveryPart.Select(middle.Plays), Is.EqualTo(new[] { false, true, true, true, false }));
    }

    // The Final Word part has its clock, two seconds before he turns targetable, and every later part its own. A whole
    // run plays every part, from the Final Word to his fall.
    [Test]
    public void EveryPartHasItsClockAndAWholeRunPlaysThemAll()
    {
        Assert.Multiple(() =>
        {
            Assert.That(TeaP4PerfectAlexanderParts.Whole, Is.EqualTo(new TeaP4PerfectAlexanderParts(FinalWord, Prison)));
            Assert.That(Parts(new TeaP4PerfectAlexanderStateOverrides()), Is.EqualTo(new TeaP4PerfectAlexanderParts(FinalWord, Prison)));
            Assert.That(TeaP4PerfectAlexanderParts.FightClock(FinalWord), Is.EqualTo(-2.0f));
            Assert.That(TeaP4PerfectAlexanderParts.FightClock(Alpha), Is.EqualTo(56.84f));
            Assert.That(TeaP4PerfectAlexanderParts.FightClock(Beta), Is.EqualTo(131.8f));
            Assert.That(TeaP4PerfectAlexanderParts.FightClock(Judgment), Is.EqualTo(206.8f));
            Assert.That(TeaP4PerfectAlexanderParts.FightClock(Prison), Is.EqualTo(303.59f));
            Assert.That(new TeaP4PerfectAlexanderParts(FinalWord, FinalWord).Start(FinalWord), Is.Zero);
            Assert.That(new TeaP4PerfectAlexanderParts(FinalWord, Alpha).Start(Alpha), Is.EqualTo(58.84f).Within(1e-4f));
            Assert.That(new TeaP4PerfectAlexanderParts(Alpha, Alpha).Start(Alpha), Is.Zero);
            Assert.That(new TeaP4PerfectAlexanderParts(Alpha, Beta).Start(Beta), Is.EqualTo(74.96f).Within(1e-4f));
            Assert.That(new TeaP4PerfectAlexanderParts(FinalWord, Beta).Start(Beta), Is.EqualTo(133.8f).Within(1e-4f));
            Assert.That(new TeaP4PerfectAlexanderParts(Beta, Judgment).Start(Judgment), Is.EqualTo(75.0f).Within(1e-4f));
            Assert.That(new TeaP4PerfectAlexanderParts(Judgment, Prison).Start(Prison), Is.EqualTo(96.79f).Within(1e-4f));
        });
    }

    // Start from picks the first part; the run plays on to his fall. A pinned range wins over it.
    [TestCase(FinalWord)]
    [TestCase(Alpha)]
    [TestCase(Beta)]
    [TestCase(Judgment)]
    [TestCase(Prison)]
    public void StartFromPlaysFromThatPartToHisFall(TeaP4PerfectAlexanderPart part)
    {
        Assert.That(Parts(new TeaP4PerfectAlexanderStateOverrides { StartFrom = part }), Is.EqualTo(new TeaP4PerfectAlexanderParts(part, Prison)));
        var pinned = Pinned(FinalWord, Alpha);
        pinned.StartFrom = part;
        Assert.That(Parts(pinned), Is.EqualTo(new TeaP4PerfectAlexanderParts(FinalWord, Alpha)));
    }

    // Start from travels and is kept; a part this build doesn't know plays the whole phase.
    [Test]
    public void StartFromTravelsAndAnUnknownPartPlaysTheWholePhase()
    {
        var peer = new TeaP4PerfectAlexanderStateOverrides();
        var unknown = new TeaP4PerfectAlexanderStateOverrides();

        Assert.Multiple(() =>
        {
            Assert.That(ScenarioSettingsSync.Apply(peer, ScenarioSettingsSync.Serialize(new TeaP4PerfectAlexanderStateOverrides { StartFrom = Beta })!), Is.True);
            Assert.That(peer.StartFrom, Is.EqualTo(Beta));
            Assert.That(ScenarioSettingsSync.Apply(unknown, "{\"StartFrom\":15}"), Is.True);
            Assert.That(Parts(unknown), Is.EqualTo(TeaP4PerfectAlexanderParts.Whole));
        });
    }

    // The pins are internal, which settings sync, the summary and a kept setup skip.
    [Test]
    public void ThePinsAreNeitherShownNorSerialized()
    {
        var shown = typeof(TeaP4PerfectAlexanderStateOverrides).GetProperties(BindingFlags.Instance | BindingFlags.Public);
        var pinned = Pinned(Beta, Judgment);
        pinned.PlayerPressesItsOwnActions = true;
        pinned.FinalWordDeal = [TeaP4PerfectAlexanderState.RoleOf(PartyRole.MainTank, TeaP4FinalWordKind.LightBeacon)];
        pinned.StackMarked = (PartyRole.RegenHealer, PartyRole.ShieldHealer);
        pinned.AlphaOrderPin = PerRole.All;
        pinned.CrossOmens = true;
        pinned.BetaOrderPin = PerRole.All;
        pinned.BetaNorthClone = 22.5f;
        pinned.BetaRadiantJumper = 67.5f;
        var json = ScenarioSettingsSync.Serialize(pinned)!;
        var peer = new TeaP4PerfectAlexanderStateOverrides();

        Assert.Multiple(() =>
        {
            Assert.That(shown.Select(property => Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType),
                Has.None.EqualTo(typeof((TeaP4PerfectAlexanderPart, TeaP4PerfectAlexanderPart))));
            Assert.That(json, Does.Not.Contain("Parts").And.Not.Contain("PlayerPressesItsOwnActions")
                .And.Not.Contain("FinalWordDeal").And.Not.Contain("StackMarked")
                .And.Not.Contain("AlphaOrderPin").And.Not.Contain("CrossOmens")
                .And.Not.Contain("BetaOrderPin").And.Not.Contain("BetaNorthClone").And.Not.Contain("BetaRadiantJumper"));
            Assert.That(ScenarioSettingsSync.Apply(peer, json), Is.True);
            Assert.That((peer.Parts, peer.PlayerPressesItsOwnActions), Is.EqualTo(((ValueTuple<TeaP4PerfectAlexanderPart, TeaP4PerfectAlexanderPart>?)null, false)));
            Assert.That((peer.FinalWordDeal, peer.StackMarked), Is.EqualTo(((IReadOnlyList<TeaP4MarchRole>?)null, ((PartyRole, PartyRole)?)null)));
            Assert.That((peer.AlphaOrderPin, peer.CrossOmens), Is.EqualTo(((IReadOnlyList<PartyRole>?)null, false)));
            Assert.That((peer.BetaOrderPin, peer.BetaNorthClone, peer.BetaRadiantJumper),
                Is.EqualTo(((IReadOnlyList<PartyRole>?)null, (float?)null, (float?)null)));
        });
    }

    // TEA has no automarkers.
    [Test]
    public void NoAutomarkersAnywhere()
    {
        const BindingFlags every = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var members = typeof(TeaP4PerfectAlexanderStateOverrides).GetProperties(every)
            .Concat(typeof(TeaP4PerfectAlexanderState).GetProperties(every))
            .Select(property => property.Name);

        Assert.That(members, Has.None.Contains("Automarker").And.None.Contains("Marks"));
    }

    private static TeaP4PerfectAlexanderStateOverrides Pinned(TeaP4PerfectAlexanderPart first, TeaP4PerfectAlexanderPart last)
        => new() { Parts = (first, last) };

    private static TeaP4PerfectAlexanderParts Parts(TeaP4PerfectAlexanderStateOverrides overrides)
        => new TeaP4PerfectAlexanderState(new Rng(1), new SimParty(), overrides).Parts;

    // A State's fork names, its private string constants, in declaration order.
    private static string[] ForkNames(Type state)
        => state.GetFields(BindingFlags.Static | BindingFlags.NonPublic)
            .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Where(name => name.StartsWith("tea-p", StringComparison.Ordinal))
            .ToArray();
}
