using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;

namespace AnoMech.Tests;

// The parts a run plays and the settings that pick them, and the Chakrams part's rolls, which the State draws from a
// fork of the run's stream of their own, each whether or not it is forced. The Super Jump part rolls nothing.
public class TeaP2BjccStateTests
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

    // A kept setup holds a part as its number.
    [Test]
    public void ThePartsKeepTheirNumbers()
        => Assert.That(((int)Chakrams, (int)MissileCommand, (int)TeaP2BjccPart.Verdict, (int)SuperJump), Is.EqualTo((10, 20, 30, 40)));

    [Test]
    public void ThePartsBuiltAreOfferedInTheFightsOrderFromTheFirst()
    {
        Assert.That(TeaP2BjccParts.Built, Is.Ordered.And.Unique.And.Not.Empty);
        Assert.That(TeaP2BjccParts.DefaultFirst, Is.EqualTo(TeaP2BjccParts.Built[0]));
        Assert.That(TeaP2BjccParts.Built, Is.EqualTo(new[] { Chakrams, SuperJump }));
    }

    [Test]
    public void ARunPlaysFromTheFirstPartBuiltUnlessAskedForAnother()
    {
        var whole = Parts(new TeaP2BjccStateOverrides());
        var asked = Parts(new TeaP2BjccStateOverrides { StartFrom = SuperJump });

        Assert.Multiple(() =>
        {
            Assert.That(whole, Is.EqualTo(new TeaP2BjccParts(Chakrams, Chakrams)), "Missile Command is not built");
            Assert.That(asked, Is.EqualTo(new TeaP2BjccParts(SuperJump, SuperJump)));
            Assert.That(whole.Start(Chakrams), Is.Zero);
            Assert.That(asked.Start(SuperJump), Is.Zero);
            Assert.That(TeaP2BjccParts.FightClock(SuperJump), Is.EqualTo(136.5f));
            Assert.That(TeaP2BjccParts.FightClock(Chakrams), Is.EqualTo(-2f), "2 s before J Kick");
        });
    }

    // A setup kept by a build that offered more parts.
    [Test]
    public void APickOfAPartNotBuiltPlaysFromTheFirstBuilt([Values(MissileCommand, TeaP2BjccPart.Verdict)] TeaP2BjccPart notBuilt)
        => Assert.That(Parts(new TeaP2BjccStateOverrides { StartFrom = notBuilt }), Is.EqualTo(new TeaP2BjccParts(Chakrams, Chakrams)));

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
            Assert.That(new[] { (TeaP2BjccPart?)null, Chakrams, SuperJump }.Select(TeaP2BjccSettingsWindow.StartFromIndex), Is.EqualTo(new[] { 0, 0, 1 }));
            Assert.That((TeaP2BjccSettingsWindow.StartFromOfRow(0), TeaP2BjccSettingsWindow.StartFromOfRow(1)), Is.EqualTo(((TeaP2BjccPart?)null, (TeaP2BjccPart?)SuperJump)));
            Assert.That(TeaP2BjccParts.Built.Select(TeaP2BjccSettingsWindow.Label), Is.EqualTo(new[] { "Chakrams", "Super Jump" }));
            Assert.That(new[] { Chakrams, MissileCommand, TeaP2BjccPart.Verdict, SuperJump }.Select(TeaP2BjccSettingsWindow.Label),
                        Is.EqualTo(new[] { "Chakrams", "Missile Command", "Verdict", "Super Jump" }));
        });
    }

    [Test]
    public void TheTrackStartsWhereTheFightsClockStandsAsThePartStarts()
    {
        IScenario scenario = new TeaP2BjccScenario();
        var superJump = new TeaP2BjccScenario();
        ((TeaP2BjccStateOverrides)superJump.SettingsOverrides).StartFrom = SuperJump;

        Assert.That(scenario.BgmSecondsAtStart, Is.Zero, "a start at the Chakrams part, the default, plays the phase's track from the run's start");
        Assert.That(((IScenario)superJump).BgmSecondsAtStart, Is.EqualTo(136.5f));
    }

    // Two streams of one seed, one of them handed to a State: their next draws agree.
    [Test]
    public void TheStateDrawsNothingFromTheRunsStream([Range(1, 20)] int seed)
    {
        var (handed, untouched) = (new Rng(seed), new Rng(seed));
        _ = new TeaP2BjccState(handed, new SimParty(), new TeaP2BjccStateOverrides());

        Assert.That(handed.Next(1_000_000), Is.EqualTo(untouched.Next(1_000_000)));
    }

    // However much the run's stream has been drawn for, the part's rolls are the seed's.
    [Test]
    public void TheChakramsPartsRollsComeFromAForkOfTheirOwn([Range(1, 20)] int seed)
    {
        var drawn = new Rng(seed);
        for (var draw = 0; draw < 7; draw++) drawn.Next(100);

        Assert.That(Rolls(Roll(drawn)), Is.EqualTo(Rolls(Roll(new Rng(seed)))));
    }

    [Test]
    public void EachRollSpreadsOverEveryOutcome()
    {
        var states = Enumerable.Range(1, 400).Select(seed => Roll(new Rng(seed))).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(states.Select(state => state.NisiStartOn).Distinct(), Is.EquivalentTo(Enum.GetValues<TeaP2NisiStartsOn>()));
            Assert.That(states.Select(state => string.Join(",", state.FirstNisi.Select(nisi => nisi.Colour))).Distinct().Count(), Is.EqualTo(24),
                "every order of the four colours");
            Assert.That(states.All(state => state.FirstNisi.Select(nisi => nisi.Seat).SequenceEqual(
                state.NisiStartOn == TeaP2NisiStartsOn.Supports ? TeaP2BjccState.Supports : TeaP2BjccState.DamageDealers)), "dealt to the group's seats in seat order");
            Assert.That(states.Select(state => state.FirstWater[0]).Distinct(), Is.EquivalentTo(new[] { RegenHealer, ShieldHealer }));
            Assert.That(states.Select(state => state.FirstLightning[0]).Distinct(), Is.EquivalentTo(TeaP2BjccState.DamageDealers));
            Assert.That(states.Select(state => state.Chakrams).Distinct(), Is.EquivalentTo(Enum.GetValues<TeaP2ChakramAxis>()));
            Assert.That(states.Select(state => state.ChakramAims[0][0]).Distinct(), Is.EquivalentTo(PerRole.All), "either chakram at any seat");
            Assert.That(states.Select(state => state.ChakramAims[1][0]).Distinct(), Is.EquivalentTo(PerRole.All));
            Assert.That(states.Count(state => state.ChakramAims[0][0] == state.ChakramAims[1][0]), Is.GreaterThan(0), "both at one seat now and then");
            Assert.That(states.Select(state => state.FirstWaterMovesTo[0]).Distinct(), Is.EquivalentTo(PerRole.All));
        });
    }

    [Test]
    public void TheLightningsOrderEndsWithTheTwoTanks([Range(1, 20)] int seed)
    {
        var lightning = Roll(new Rng(seed)).FirstLightning;

        Assert.That(lightning.Take(4), Is.EquivalentTo(TeaP2BjccState.DamageDealers));
        Assert.That(lightning.Skip(4), Is.EqualTo(new[] { MainTank, OffTank }));
    }

    // Each forced in turn on seeds 1 to 20: the roll it forces changes, every other roll stays the seed's.
    [Test]
    public void EachSettingForcesItsRollAndLeavesTheOthersAsTheSeedHadThem()
    {
        foreach (var seed in Enumerable.Range(1, 20))
        {
            var free = Roll(new Rng(seed));
            var otherGroup = free.NisiStartOn == TeaP2NisiStartsOn.Supports ? TeaP2NisiStartsOn.DamageDealers : TeaP2NisiStartsOn.Supports;
            var otherAxis = (TeaP2ChakramAxis)(((int)free.Chakrams + 1) % 4);
            var group = Roll(new Rng(seed), new TeaP2BjccStateOverrides { NisiStartOn = otherGroup });
            var axis = Roll(new Rng(seed), new TeaP2BjccStateOverrides { Chakrams = otherAxis });

            Assert.Multiple(() =>
            {
                Assert.That(group.NisiStartOn, Is.EqualTo(otherGroup));
                Assert.That(group.FirstNisi.Select(nisi => nisi.Colour), Is.EqualTo(free.FirstNisi.Select(nisi => nisi.Colour)), "the same colours, in seat order");
                Assert.That(Rolls(group) with { Group = free.NisiStartOn, Colours = Rolls(free).Colours }, Is.EqualTo(Rolls(free)), $"seed {seed}");
                Assert.That(axis.Chakrams, Is.EqualTo(otherAxis));
                Assert.That(Rolls(axis) with { Axis = free.Chakrams }, Is.EqualTo(Rolls(free)), $"seed {seed}");
            });
        }
    }

    // The player alone, in M2's seat or in the main tank's.
    [TestCase(MeleeDpsB, TeaP2NisiStartsOn.DamageDealers)]
    [TestCase(MainTank, TeaP2NisiStartsOn.Supports)]
    public void YourNisiPutsTheNisiOnYourGroupAndGivesYouTheColour(PartyRole seat, TeaP2NisiStartsOn group)
    {
        var party = PartyWithPlayerIn(seat);
        foreach (var seed in Enumerable.Range(1, 20))
        {
            var overrides = new TeaP2BjccStateOverrides();
            overrides.Nisi.Mine = TeaP2NisiColour.Gamma;
            var forced = Roll(new Rng(seed), overrides, party);
            var free = Roll(new Rng(seed), party: party);

            Assert.That(forced.NisiStartOn, Is.EqualTo(group));
            Assert.That(forced.FirstNisi.Single(nisi => nisi.Seat == seat).Colour, Is.EqualTo(TeaP2NisiColour.Gamma));
            Assert.That(forced.FirstNisi.Select(nisi => nisi.Colour), Is.EquivalentTo(Enum.GetValues<TeaP2NisiColour>()), "each colour once");
            Assert.That(Rolls(forced) with { Group = free.NisiStartOn, Colours = Rolls(free).Colours }, Is.EqualTo(Rolls(free)), $"seed {seed}");
        }
    }

    // The player alone, its own row: a healer's Yes puts it first for the water and its No after the other healer, a
    // damage dealer's Yes first for the lightning and its No last of the damage dealers; a tank's does nothing.
    [TestCase(ShieldHealer, true)]
    [TestCase(RegenHealer, false)]
    [TestCase(CasterDps, true)]
    [TestCase(MeleeDpsB, false)]
    [TestCase(MainTank, true)]
    public void YourCompressedDebuffMovesYouToTheFrontOrTheBackOfItsOrder(PartyRole seat, bool asks)
    {
        var party = PartyWithPlayerIn(seat);
        foreach (var seed in Enumerable.Range(1, 20))
        {
            var overrides = new TeaP2BjccStateOverrides();
            overrides.CompressedDebuff.Mine = asks;
            var (forced, free) = (Roll(new Rng(seed), overrides, party), Roll(new Rng(seed), party: party));

            Assert.Multiple(() =>
            {
                if (seat is RegenHealer or ShieldHealer)
                {
                    Assert.That(forced.FirstWater[asks ? 0 : 1], Is.EqualTo(seat), $"seed {seed}");
                    Assert.That(Rolls(forced) with { Water = Rolls(free).Water }, Is.EqualTo(Rolls(free)), $"seed {seed}");
                }
                else if (TeaP2BjccState.DamageDealers.Contains(seat))
                {
                    Assert.That(forced.FirstLightning[asks ? 0 : 3], Is.EqualTo(seat), $"seed {seed}");
                    Assert.That(forced.FirstLightning.Skip(4), Is.EqualTo(new[] { MainTank, OffTank }));
                    Assert.That(Rolls(forced) with { Lightning = Rolls(free).Lightning }, Is.EqualTo(Rolls(free)), $"seed {seed}");
                }
                else Assert.That(Rolls(forced), Is.EqualTo(Rolls(free)), $"seed {seed}: a tank's row does nothing");
            });
        }
    }

    // With seats: H2 asks for the water, M2 refuses the lightning, R1 asks for it.
    [Test]
    public void EachSeatsCompressedDebuffMovesItToTheFrontOrTheBackOfItsOrder()
    {
        Hosting(() =>
        {
            foreach (var seed in Enumerable.Range(1, 20))
            {
                var overrides = new TeaP2BjccStateOverrides();
                overrides.CompressedDebuff[ShieldHealer] = true;
                overrides.CompressedDebuff[MeleeDpsB] = false;
                var asked = Roll(new Rng(seed), overrides);
                overrides.CompressedDebuff[PhysRangedDps] = true;
                var both = Roll(new Rng(seed), overrides);

                Assert.That(asked.FirstWater, Is.EqualTo(new[] { ShieldHealer, RegenHealer }));
                Assert.That(asked.FirstLightning[3], Is.EqualTo(MeleeDpsB), "a refusal last of the damage dealers");
                Assert.That(both.FirstLightning[0], Is.EqualTo(PhysRangedDps));
                Assert.That(both.FirstLightning.Skip(4), Is.EqualTo(new[] { MainTank, OffTank }));
            }
        });
    }

    [Test]
    public void NothingForcedConflictsWithNothing()
    {
        Assert.That(new TeaP2BjccStateOverrides { StartFrom = SuperJump, NisiStartOn = TeaP2NisiStartsOn.Supports, Chakrams = TeaP2ChakramAxis.EastWest }.Validate().Any,
            Is.False);
        Hosting(() => Assert.That(new TeaP2BjccStateOverrides().Validate().Any, Is.False));
    }

    [Test]
    public void ALocalRunsNisiStartOnAndYourNisiConflict()
    {
        var overrides = new TeaP2BjccStateOverrides { NisiStartOn = TeaP2NisiStartsOn.Supports };
        overrides.Nisi.Mine = TeaP2NisiColour.Alpha;

        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1).And.One.Contains("Your Nisi already puts them on your own group"));
    }

    [Test]
    public void SeatsTheFightCannotSatisfyConflict()
    {
        Hosting(() =>
        {
            var cases = new (Action<TeaP2BjccStateOverrides> Set, string Says)[]
            {
                (o => (o.Nisi[MainTank], o.Nisi[MeleeDpsA]) = (TeaP2NisiColour.Alpha, TeaP2NisiColour.Beta), "the first Nisi land on one group"),
                (o => (o.NisiStartOn, o.Nisi[MeleeDpsA]) = (TeaP2NisiStartsOn.Supports, TeaP2NisiColour.Beta), "Nisi start on names the supports"),
                (o => (o.Nisi[RegenHealer], o.Nisi[ShieldHealer]) = (TeaP2NisiColour.Delta, TeaP2NisiColour.Delta), "the green Nisi"),
                (o => (o.CompressedDebuff[RegenHealer], o.CompressedDebuff[ShieldHealer]) = (true, true), "all want Compressed Water"),
                (o => (o.CompressedDebuff[RegenHealer], o.CompressedDebuff[ShieldHealer]) = (false, false), "all refuse Compressed Water"),
                (o => (o.CompressedDebuff[MeleeDpsA], o.CompressedDebuff[CasterDps]) = (true, true), "all want Compressed Lightning"),
                (o =>
                {
                    foreach (var seat in TeaP2BjccState.DamageDealers) o.CompressedDebuff[seat] = false;
                }, "all refuse Compressed Lightning"),
            };
            foreach (var (set, says) in cases)
            {
                var overrides = new TeaP2BjccStateOverrides();
                set(overrides);
                Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1).And.One.Contains(says), says);
            }
        });
    }

    [Test]
    public void NoAutomarkersAnywhere()
    {
        var members = typeof(TeaP2BjccStateOverrides).GetProperties(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .Concat(typeof(TeaP2BjccState).GetProperties(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            .Select(property => property.Name);

        Assert.That(members, Has.None.Contains("Automarker").And.None.Contains("Marks"));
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
    public void TheSettingsTravelAndThePinsDoNot()
    {
        var host = new TeaP2BjccStateOverrides
        {
            StartFrom = SuperJump, NisiStartOn = TeaP2NisiStartsOn.DamageDealers, Chakrams = TeaP2ChakramAxis.SoutheastNorthwest,
            Parts = (Chakrams, TeaP2BjccPart.Verdict), FirstNisi = [(MainTank, TeaP2NisiColour.Alpha)], FirstWater = RegenHealer, FirstLightning = CasterDps,
            ChakramAims = [[MainTank], [OffTank]], FirstWaterMovesTo = [CasterDps],
        };
        host.Nisi[MeleeDpsB] = TeaP2NisiColour.Delta;
        host.Nisi.Mine = TeaP2NisiColour.Beta;
        host.CompressedDebuff[ShieldHealer] = false;
        var json = ScenarioSettingsSync.Serialize(host)!;
        var peer = new TeaP2BjccStateOverrides();

        Assert.That(ScenarioSettingsSync.Apply(peer, json), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That((peer.StartFrom, peer.NisiStartOn, peer.Chakrams), Is.EqualTo(((TeaP2BjccPart?)SuperJump, (TeaP2NisiStartsOn?)TeaP2NisiStartsOn.DamageDealers,
                (TeaP2ChakramAxis?)TeaP2ChakramAxis.SoutheastNorthwest)));
            Assert.That((peer.Nisi[MeleeDpsB], peer.Nisi.Mine, peer.CompressedDebuff[ShieldHealer]),
                Is.EqualTo(((TeaP2NisiColour?)TeaP2NisiColour.Delta, (TeaP2NisiColour?)TeaP2NisiColour.Beta, (bool?)false)));
            Assert.That((peer.Parts, peer.FirstNisi, peer.FirstWater, peer.FirstLightning, peer.ChakramAims, peer.FirstWaterMovesTo),
                Is.EqualTo(((ValueTuple<TeaP2BjccPart, TeaP2BjccPart>?)null, (IReadOnlyList<(PartyRole, TeaP2NisiColour)>?)null, (PartyRole?)null, (PartyRole?)null,
                    (IReadOnlyList<IReadOnlyList<PartyRole>>?)null, (IReadOnlyList<PartyRole>?)null)));
            Assert.That(json, Does.Not.Contain("\"Parts\"").And.Not.Contain("FirstNisi").And.Not.Contain("ChakramAims"));
        });
    }

    private static TeaP2BjccParts Parts(TeaP2BjccStateOverrides overrides)
        => new TeaP2BjccState(new Rng(1), new SimParty(), overrides).Parts;

    private static TeaP2BjccState Roll(Rng rng, TeaP2BjccStateOverrides? overrides = null, SimParty? party = null)
        => new(rng, party ?? new SimParty(), overrides ?? new TeaP2BjccStateOverrides());

    // Every roll of the part, flat, to compare two States.
    private sealed record RollsOf(TeaP2NisiStartsOn Group, string Colours, string Water, string Lightning, TeaP2ChakramAxis Axis, string Aims, string MovesTo);

    private static RollsOf Rolls(TeaP2BjccState state) => new(
        state.NisiStartOn, string.Join(",", state.FirstNisi), string.Join(",", state.FirstWater), string.Join(",", state.FirstLightning), state.Chakrams,
        string.Join("|", state.ChakramAims.Select(aims => string.Join(",", aims))), string.Join(",", state.FirstWaterMovesTo));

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

    private static SimParty PartyWithPlayerIn(PartyRole seat)
    {
        SimParty? party = null;
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), TeaP2BjccStage.NoStrat, 1, new ScenarioRunOptions
        {
            PlayerRole = seat,
            StopAt = 0.1f,
            Probe = p => party ??= p.World.Party,
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(party!.PlayerRole, Is.EqualTo(seat));
        return party;
    }
}
