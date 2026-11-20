using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;

namespace AnoMech.Tests;

// The parts a run plays and the settings that pick them. The parts built so far roll nothing.
public class TeaP2BjccStateTests
{
    // A kept setup holds a part as its number.
    [Test]
    public void ThePartsKeepTheirNumbers()
        => Assert.That(((int)Chakrams, (int)MissileCommand, (int)TeaP2BjccPart.Verdict, (int)SuperJump), Is.EqualTo((10, 20, 30, 40)));

    [Test]
    public void ThePartsBuiltAreOfferedInTheFightsOrderFromTheFirst()
    {
        Assert.That(TeaP2BjccParts.Built, Is.Ordered.And.Unique.And.Not.Empty);
        Assert.That(TeaP2BjccParts.DefaultFirst, Is.EqualTo(TeaP2BjccParts.Built[0]));
        Assert.That(TeaP2BjccParts.Built, Is.EqualTo(new[] { SuperJump }));
    }

    [Test]
    public void ARunPlaysFromTheFirstPartBuiltUnlessAskedForAnother()
    {
        var whole = Parts(new TeaP2BjccStateOverrides());
        var asked = Parts(new TeaP2BjccStateOverrides { StartFrom = SuperJump });

        Assert.Multiple(() =>
        {
            Assert.That(whole, Is.EqualTo(new TeaP2BjccParts(SuperJump, SuperJump)));
            Assert.That(asked, Is.EqualTo(new TeaP2BjccParts(SuperJump, SuperJump)));
            Assert.That(whole.Start(SuperJump), Is.Zero);
            Assert.That(TeaP2BjccParts.FightClock(SuperJump), Is.EqualTo(135.7f));
        });
    }

    // A setup kept by a build that offered more parts.
    [Test]
    public void APickOfAPartNotBuiltPlaysFromTheFirstBuilt([Values(Chakrams, MissileCommand, TeaP2BjccPart.Verdict)] TeaP2BjccPart notBuilt)
        => Assert.That(Parts(new TeaP2BjccStateOverrides { StartFrom = notBuilt }), Is.EqualTo(new TeaP2BjccParts(SuperJump, SuperJump)));

    // A run goes on through the parts built after its first until one is not, so it never waits out a part with no
    // timeline.
    [TestCase(new[] { Chakrams, SuperJump }, null, Chakrams, Chakrams)]
    [TestCase(new[] { Chakrams, SuperJump }, SuperJump, SuperJump, SuperJump)]
    [TestCase(new[] { Chakrams, MissileCommand, SuperJump }, null, Chakrams, MissileCommand)]
    [TestCase(new[] { Chakrams, MissileCommand, TeaP2BjccPart.Verdict, SuperJump }, null, Chakrams, SuperJump)]
    [TestCase(new[] { Chakrams, MissileCommand, TeaP2BjccPart.Verdict, SuperJump }, TeaP2BjccPart.Verdict, TeaP2BjccPart.Verdict, SuperJump)]
    [TestCase(new[] { Chakrams, TeaP2BjccPart.Verdict, SuperJump }, MissileCommand, Chakrams, Chakrams)]
    public void ARunPlaysOnThroughThePartsBuiltAfterItsFirstUntilOneIsNot(TeaP2BjccPart[] built, TeaP2BjccPart? startFrom, TeaP2BjccPart first, TeaP2BjccPart last)
        => Assert.That(TeaP2BjccParts.From(new TeaP2BjccStateOverrides { StartFrom = startFrom }, built), Is.EqualTo(new TeaP2BjccParts(first, last)));

    // So a part's mechanics can be tested before its strat offers it.
    [Test]
    public void AHeadlessRunsPinIsTakenAsItIsBuiltOrNot()
    {
        var pinned = Parts(new TeaP2BjccStateOverrides { Parts = (Chakrams, SuperJump), StartFrom = SuperJump });

        Assert.That(pinned, Is.EqualTo(new TeaP2BjccParts(Chakrams, SuperJump)));
        Assert.That(new[] { Chakrams, MissileCommand, TeaP2BjccPart.Verdict, SuperJump }.Select(pinned.Plays), Is.All.True);
    }

    [Test]
    public void APinnedLastBeforeItsFirstIsTheFirst()
        => Assert.That(Parts(new TeaP2BjccStateOverrides { Parts = (SuperJump, TeaP2BjccPart.Verdict) }), Is.EqualTo(new TeaP2BjccParts(SuperJump, SuperJump)));

    [Test]
    public void APartIsPlayedWhenItLiesBetweenTheFirstAndTheLast()
    {
        var middle = new TeaP2BjccParts(MissileCommand, TeaP2BjccPart.Verdict);

        Assert.That(new[] { Chakrams, MissileCommand, TeaP2BjccPart.Verdict, SuperJump }.Select(middle.Plays), Is.EqualTo(new[] { false, true, true, false }));
    }

    // Start from lists the parts built, in order; its first row, the first part built, is stored as no pick, so that no
    // pick goes on playing the whole fight as earlier parts are built.
    [Test]
    public void StartFromsRowsAreThePartsBuiltAndItsFirstIsStoredAsNoPick()
    {
        Assert.Multiple(() =>
        {
            Assert.That(new[] { (TeaP2BjccPart?)null, SuperJump, Chakrams }.Select(TeaP2BjccSettingsWindow.StartFromIndex), Is.EqualTo(new[] { 0, 0, 0 }));
            Assert.That(TeaP2BjccSettingsWindow.StartFromOfRow(0), Is.Null);
            Assert.That(TeaP2BjccParts.Built.Select(TeaP2BjccSettingsWindow.Label), Is.EqualTo(new[] { "Super Jump" }));
            Assert.That(new[] { Chakrams, MissileCommand, TeaP2BjccPart.Verdict, SuperJump }.Select(TeaP2BjccSettingsWindow.Label),
                        Is.EqualTo(new[] { "Chakrams", "Missile Command", "Verdict", "Super Jump" }));
        });
    }

    [Test]
    public void TheTrackStartsWhereTheFightsClockStandsAsThePartStarts()
    {
        IScenario scenario = new TeaP2BjccScenario();

        Assert.That(scenario.BgmSecondsAtStart, Is.EqualTo(135.7f));
    }

    // Two streams of one seed, one of them handed to a State: their next draws agree.
    [Test]
    public void TheStateDrawsNothingFromTheRunsStream([Range(1, 20)] int seed)
    {
        var (handed, untouched) = (new Rng(seed), new Rng(seed));
        _ = new TeaP2BjccState(handed, new SimParty(), new TeaP2BjccStateOverrides());

        Assert.That(handed.Next(1_000_000), Is.EqualTo(untouched.Next(1_000_000)));
    }

    [Test]
    public void AKeptStartFromIsTakenForAPartAndNothingElse()
    {
        foreach (var (kept, taken) in new[] { (40, (TeaP2BjccPart?)SuperJump), (10, Chakrams), (15, null), (0, null) })
        {
            var overrides = new TeaP2BjccStateOverrides();

            ScenarioSettingsSync.Apply(overrides, $"{{\"StartFrom\":{kept}}}");
            Assert.That(overrides.StartFrom, Is.EqualTo(taken), $"{kept}");
        }
    }

    // ScenarioSettingsSync is also how a setup is kept across restarts.
    [Test]
    public void TheSettingTravelsAndThePinDoesNot()
    {
        var host = new TeaP2BjccStateOverrides { StartFrom = SuperJump, Parts = (Chakrams, TeaP2BjccPart.Verdict) };
        var json = ScenarioSettingsSync.Serialize(host)!;
        var peer = new TeaP2BjccStateOverrides();

        Assert.That(ScenarioSettingsSync.Apply(peer, json), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(peer.StartFrom, Is.EqualTo(SuperJump));
            Assert.That(peer.Parts, Is.Null);
            Assert.That(json, Does.Not.Contain("\"Parts\""));
        });
    }

    [Test]
    public void NoSettingConflictsWithAnother()
        => Assert.That(new TeaP2BjccStateOverrides { StartFrom = SuperJump }.Validate().Any, Is.False);

    private static TeaP2BjccParts Parts(TeaP2BjccStateOverrides overrides)
        => new TeaP2BjccState(new Rng(1), new SimParty(), overrides).Parts;
}
