using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// The Verdict part's rolls, which the State draws from a fork of the run's stream of their own, each whether or not it
// is forced, and its setting.
public class TeaP2BjccVerdictStateTests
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

    // However much the run's stream and the earlier parts' forks have been drawn for, the part's rolls are the seed's.
    [Test]
    public void TheVerdictsRollsComeFromAForkOfTheirOwn([Range(1, 20)] int seed)
    {
        var drawn = new Rng(seed);
        for (var draw = 0; draw < 7; draw++) drawn.Next(100);
        drawn.Fork("tea-p2-chakrams").Next(100);
        drawn.Fork("tea-p2-missile-command").Next(100);

        Assert.That(Rolls(Roll(drawn)), Is.EqualTo(Rolls(Roll(new Rng(seed)))));
    }

    [Test]
    public void EachColourIsJudgedOnOneSupportAndOneDamageDealerAndEachSeatTakesEachColour()
    {
        var states = Enumerable.Range(1, 400).Select(seed => Roll(new Rng(seed))).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(states.All(state => state.Verdict.Select(judged => judged.Seat).SequenceEqual(PerRole.All)), "every seat, in seat order");
            foreach (var group in new[] { TeaP2BjccState.Supports, TeaP2BjccState.DamageDealers })
                Assert.That(states.All(state => state.Verdict.Where(judged => group.Contains(judged.Seat)).Select(judged => judged.Colour).Distinct().Count() == 4),
                    "each colour once in each group");
            foreach (var seat in PerRole.All)
            foreach (var colour in Enum.GetValues<TeaP2NisiColour>())
                Assert.That(states.Count(state => state.Verdict[(int)seat].Colour == colour), Is.InRange(60, 140), $"{seat} judged {colour} about a quarter of the time");
            Assert.That(states.Select(state => state.SecondWaterMovesTo[0]).Distinct(), Is.EquivalentTo(PerRole.All));
            Assert.That(states.Select(state => state.ThirdWaterMovesTo[0]).Distinct(), Is.EquivalentTo(PerRole.All));
        });
    }

    // The player alone, in M2's seat or in H1's.
    [TestCase(MeleeDpsB)]
    [TestCase(RegenHealer)]
    public void YourVerdictGivesYouTheColourAndTradesItWithinYourGroup(PartyRole seat)
    {
        var party = PartyWithPlayerIn(seat);
        var group = TeaP2BjccState.Supports.Contains(seat) ? TeaP2BjccState.Supports : TeaP2BjccState.DamageDealers;
        foreach (var seed in Enumerable.Range(1, 20))
        {
            var overrides = new TeaP2BjccStateOverrides();
            overrides.Verdict.Mine = TeaP2NisiColour.Alpha;
            var (forced, free) = (Roll(new Rng(seed), overrides, party), Roll(new Rng(seed), party: party));
            var hadIt = free.Verdict.Single(judged => group.Contains(judged.Seat) && judged.Colour == TeaP2NisiColour.Alpha).Seat;

            Assert.Multiple(() =>
            {
                Assert.That(forced.Verdict[(int)seat].Colour, Is.EqualTo(TeaP2NisiColour.Alpha), $"seed {seed}");
                Assert.That(forced.Verdict[(int)hadIt].Colour, Is.EqualTo(free.Verdict[(int)seat].Colour), $"seed {seed}: traded with whoever had it");
                Assert.That(forced.Verdict.Where(judged => !group.Contains(judged.Seat)), Is.EqualTo(free.Verdict.Where(judged => !group.Contains(judged.Seat))),
                    $"seed {seed}: the other group as the seed had it");
                Assert.That(forced.SecondWaterMovesTo, Is.EqualTo(free.SecondWaterMovesTo), $"seed {seed}");
                Assert.That(forced.ThirdWaterMovesTo, Is.EqualTo(free.ThirdWaterMovesTo), $"seed {seed}");
                Assert.That(forced.FirstNisi, Is.EqualTo(free.FirstNisi), $"seed {seed}: the Chakrams part's rolls untouched");
            });
        }
    }

    [Test]
    public void TwoSeatsOfOneGroupAskingForOneColourConflict()
    {
        PerRole.ForceSeats = true;
        try
        {
            var supports = new TeaP2BjccStateOverrides();
            (supports.Verdict[MainTank], supports.Verdict[RegenHealer]) = (TeaP2NisiColour.Alpha, TeaP2NisiColour.Alpha);
            var across = new TeaP2BjccStateOverrides();
            (across.Verdict[MainTank], across.Verdict[MeleeDpsA]) = (TeaP2NisiColour.Alpha, TeaP2NisiColour.Alpha);
            var dealers = new TeaP2BjccStateOverrides();
            (dealers.Verdict[MeleeDpsB], dealers.Verdict[CasterDps]) = (TeaP2NisiColour.Delta, TeaP2NisiColour.Delta);

            Assert.Multiple(() =>
            {
                Assert.That(supports.Validate().Problems, Has.Count.EqualTo(1).And.One.Contains("a support's blue Final Judgment"));
                Assert.That(across.Validate().Any, Is.False, "a support and a damage dealer share each colour");
                Assert.That(dealers.Validate().Problems, Has.Count.EqualTo(1).And.One.Contains("a damage dealer's green Final Judgment"));
            });
        }
        finally
        {
            PerRole.ForceSeats = false;
        }
    }

    [Test]
    public void AStartAtVerdictPlaysTheTrackFromWhereTheFightsClockStands()
    {
        var scenario = new TeaP2BjccScenario();
        ((TeaP2BjccStateOverrides)scenario.SettingsOverrides).Parts = (TeaP2BjccPart.Verdict, TeaP2BjccPart.Verdict);
        var onToTheFall = new TeaP2BjccScenario();
        ((TeaP2BjccStateOverrides)onToTheFall.SettingsOverrides).Parts = (TeaP2BjccPart.Verdict, TeaP2BjccPart.SuperJump);

        Assert.That(((IScenario)scenario).BgmSecondsAtStart, Is.EqualTo(76.4f));
        Assert.That(((IScenario)onToTheFall).BgmSecondsAtStart, Is.EqualTo(76.4f), "a start at Verdict that plays on to the fall");
        Assert.That(TeaP2BjccParts.FightClock(TeaP2BjccPart.Verdict), Is.EqualTo(76.4f));
        Assert.That(new TeaP2BjccParts(TeaP2BjccPart.Verdict, TeaP2BjccPart.SuperJump).Start(TeaP2BjccPart.SuperJump), Is.EqualTo(60.1f).Within(0.001f));
    }

    // ScenarioSettingsSync is also how a setup is kept across restarts.
    [Test]
    public void YourVerdictTravelsAndThePartsPinsDoNot()
    {
        var host = new TeaP2BjccStateOverrides
        {
            VerdictColours = [(MainTank, TeaP2NisiColour.Alpha)], SecondWaterMovesTo = [CasterDps], ThirdWaterMovesTo = [PhysRangedDps],
        };
        host.Verdict.Mine = TeaP2NisiColour.Gamma;
        host.Verdict[OffTank] = TeaP2NisiColour.Delta;
        var json = ScenarioSettingsSync.Serialize(host)!;
        var peer = new TeaP2BjccStateOverrides();

        Assert.That(ScenarioSettingsSync.Apply(peer, json), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That((peer.Verdict.Mine, peer.Verdict[OffTank]), Is.EqualTo(((TeaP2NisiColour?)TeaP2NisiColour.Gamma, (TeaP2NisiColour?)TeaP2NisiColour.Delta)));
            Assert.That((peer.VerdictColours, peer.SecondWaterMovesTo, peer.ThirdWaterMovesTo),
                Is.EqualTo(((IReadOnlyList<(PartyRole, TeaP2NisiColour)>?)null, (IReadOnlyList<PartyRole>?)null, (IReadOnlyList<PartyRole>?)null)));
            Assert.That(json, Does.Not.Contain("VerdictColours").And.Not.Contain("WaterMovesTo"));
        });
    }

    private static TeaP2BjccState Roll(Rng rng, TeaP2BjccStateOverrides? overrides = null, SimParty? party = null)
        => new(rng, party ?? new SimParty(), overrides ?? new TeaP2BjccStateOverrides());

    private sealed record RollsOf(string SecondWaterMovesTo, string Verdict, string ThirdWaterMovesTo);

    private static RollsOf Rolls(TeaP2BjccState state)
        => new(string.Join(",", state.SecondWaterMovesTo), string.Join(",", state.Verdict), string.Join(",", state.ThirdWaterMovesTo));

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
