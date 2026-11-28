using System.Numerics;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Missile Command part as a whole, from a start here, played with no strat (TeaP2BjccStage, whose header has the
// timeline): each cast at its time, the Earth Missiles and their sludge, the minefield, the part's lines and the end
// of a run of the part alone, after which nothing decides.
public class TeaP2BjccMissileCommandTests
{
    internal static readonly Stage TheStage = new() { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand };

    private static readonly Stage TheStageInGodmode = new() { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, GodMode = true };

    // The sludge from 23.06, as it is despawned, is the queue's last entry.
    [Test]
    public void EveryoneWhereTheFightAsksSurvivesAndTheRunEndsASecondAfterTheSludgeHasGone()
    {
        var run = TheStage.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(24.0f, 24.3f), "the sludge is despawned at 23.06, and the run reports a second after");
    }

    [Test]
    public void EachCastComesAtItsTimeFromItsCaster()
    {
        var watch = new Scenario.Watch();
        var gone = new List<bool>();
        bool? gaolTargetable = null;
        var run = TheStage.Run(MainTank, probe: p =>
        {
            watch.See(p);
            foreach (var at in new[] { 16.45f, 16.55f })
                if (p.Crossed(at)) gone.Add(Stage.Fight(p).Tornadoes[0].Gone);
            if (p.Crossed(15.6f)) gaolTargetable = Stage.Fight(p).Gaol.Enemy?.Targetable;
        });

        Assert.That(run.Passed, run.ToString);
        var bruteJustice = watch.Spawned(P2BNpcBaseId.BruteJustice).Single();
        var helpers = watch.Spawned(P2BNpcBaseId.Helper);
        Assert.Multiple(() =>
        {
            Assert.That(watch.Bars(P2ActionId.MissileCommand), Is.EqualTo(new[] { (2.0f, bruteJustice, 2.7f) }).Using<(float, string, float)>(Bar));
            var release = watch.Sent("ability", P2ActionId.MissileCommand).Single();
            Assert.That((release.At, release.Hits.Count), Is.EqualTo((5.0f, 0)).Using<(float, int)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2),
                "it goes out at 5.0 at nobody");
            Assert.That(watch.Bars(P2ActionId.EarthMissile).Select(bar => (bar.At, bar.Bar)), Is.EqualTo(Enumerable.Repeat((6.16f, 2.7f), 2)).Using<(float, float)>(TimeAndBar));
            Assert.That(watch.Bars(P2ActionId.HiddenMinefield).Select(bar => (bar.At, bar.Bar)), Is.EqualTo(Enumerable.Repeat((8.17f, 2.7f), 2)).Using<(float, float)>(TimeAndBar));
            Assert.That(watch.Bars(P2ActionId.EarthMissile).Concat(watch.Bars(P2ActionId.HiddenMinefield)).Select(bar => bar.Actor), Is.All.AnyOf(helpers.ToArray()));
            Assert.That(watch.Sent("ability", P2ActionId.Enumeration).Select(sent => sent.At), Is.EqualTo(new[] { 13.2f, 13.2f }).Within(0.05f));
            Assert.That(watch.Sent("ability", P2ActionId.EarthMissileIce).Select(sent => (sent.At, sent.Hits.Single())),
                Is.EqualTo(new[] { (13.2f, MainTank) }).Using<(float, PartyRole)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2), "the Ice Missile on its tank alone");
            Assert.That(watch.Sent("ability", P2ActionId.HiddenMine).Select(sent => sent.At), Is.EqualTo(new[] { 13.6f, 14.6f }).Within(0.05f), "both mines, as the off tank comes onto each");
            IEnumerable<(float At, string Marker)> MarkersAfterTheStart(PartyRole seat) => watch.ActorControls(watch.ActorOf(seat), 0x22).Where(marker => marker.At > 1f);
            Assert.That(MarkersAfterTheStart(MainTank), Is.EqualTo(new[] { (8.08f, $"0x{P2LockonId.IceMissile:X}") }).Using<(float, string)>(Marker));
            foreach (var marked in new[] { MeleeDpsB, CasterDps })
                Assert.That(MarkersAfterTheStart(marked), Is.EqualTo(new[] { (8.08f, $"0x{P2LockonId.Enumeration:X}") }).Using<(float, string)>(Marker), $"{marked}");
            foreach (var unmarked in new[] { OffTank, RegenHealer, ShieldHealer, MeleeDpsA, PhysRangedDps })
                Assert.That(MarkersAfterTheStart(unmarked), Is.Empty, $"{unmarked}");
            Assert.That(watch.EventObjectsSpawned(P2EObjId.Sludge).Select(spawned => spawned.At), Is.EqualTo(new[] { 10.06f, 10.06f }).Within(0.05f));
            Assert.That(watch.EventObjectsSpawned(P2EObjId.SmallIce).Select(spawned => spawned.At), Is.EqualTo(new[] { 14.0f }).Within(0.05f));
            Assert.That(watch.EventObjectsSpawned(P2EObjId.LargeIce).Select(spawned => spawned.At), Is.EqualTo(new[] { 18.0f }).Within(0.05f));
            Assert.That(watch.SpawnedAt(P2BNpcBaseId.GelidGaol).Select(spawned => (spawned.At, spawned.Position)), Is.EqualTo(new[] { (15.5f, Stage.D) })
                .Using<(float, Vector2)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && Vector2.Distance(a.Item2, b.Item2) < 0.05f), "the gaol on the tornado");
            Assert.That(gaolTargetable, Is.False, "the gaol untargetable");
            Assert.That(watch.EnemyListed(watch.Spawned(P2BNpcBaseId.GelidGaol).Single()), Is.NaN, "and never on the enemy list");
            Assert.That(gone, Is.EqualTo(new[] { false, true }), "the tornado leaves at 16.5");
            foreach (var actionId in new[] { P2ActionId.EarthMissile, P2ActionId.HiddenMinefield })
                TeaP2BjccChakramsScenarioTests.AssertShownUnder(watch, watch.Sent("cast", actionId), P2BNpcNameId.BruteJustice, bruteJustice, 2, $"{actionId}");
            TeaP2BjccChakramsScenarioTests.AssertShownUnder(watch, watch.Sent("ability", P2ActionId.Enumeration, P2ActionId.EarthMissileIce, P2ActionId.HiddenMine),
                P2BNpcNameId.BruteJustice, bruteJustice, 5, "the Enumerations, the Ice Missile and the mines");
        });
    }

    // As the part begins each seat is told its duties in it, and the markers' line comes with the markers.
    [TestCase(MainTank, "Missile Command: hold Brute Justice at the north wall", "Enumeration on M2 and R2: stay out of both")]
    [TestCase(OffTank, "Missile Command: as its bar shows, take Cruise Chaser to the south wall", "Enumeration on M2 and R2: stay out of both")]
    [TestCase(RegenHealer, "Missile Command: wait west of the middle", "Enumeration on M2 and R2: join the left stack, on its south-west side")]
    [TestCase(MeleeDpsB, "Missile Command: wait west of the middle, 3 to 4 y from H1", "Enumeration on M2 and R2: you are marked: stand on the left stack's centre")]
    [TestCase(PhysRangedDps, "Missile Command: as its bar shows, stand at the south wall", "Enumeration on M2 and R2: join the right stack, on its south-west side")]
    public void ThePartsLinesComeAsItBeginsAndTheStacksWithTheMarkers(PartyRole seat, string duties, string stacks)
    {
        IReadOnlyList<string> atTheStart = [], beforeTheMarkers = [], chat = [];
        var run = TheStage.Run(seat, stopAt: 8.5f, probe: p =>
        {
            if (p.Crossed(0.1f)) atTheStart = p.Chat.ToList();
            if (p.Crossed(8.05f)) beforeTheMarkers = p.Chat.ToList();
            chat = p.Chat.ToList();
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(atTheStart.Count(line => line.Contains(duties)), Is.EqualTo(1), () => string.Join(Environment.NewLine, atTheStart));
            Assert.That(atTheStart.Count(line => line.Contains("Keep out of the sludge")), Is.EqualTo(1), "everyone's line");
            Assert.That(beforeTheMarkers, Has.None.Contains("Enumeration on"));
            Assert.That(chat.Count(line => line.Contains(stacks)), Is.EqualTo(1), () => string.Join(Environment.NewLine, chat));
            Assert.That(chat, Has.None.Contains("Your clock spot"), "nothing of the Chakrams part");
        });
    }

    // -- The end --

    [Test]
    public void WithVerdictUnplayedTheTimelineEndsAtTwentyTwoPointNineAndTheGrownIceStays()
    {
        var seen = new List<(bool Over, bool Grown)>();
        var run = TheStage.Run(MainTank, probe: p =>
        {
            foreach (var at in new[] { 22.85f, 22.95f })
                if (p.Crossed(at)) seen.Add((Stage.Fight(p).Over, Stage.Fight(p).Ice.GrownStands));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Is.EqualTo(new[] { (false, true), (true, true) }));
    }

    // Run on to 30 under godmode: the off tank stands in the grown ice from 23.0 and M1 on the frozen tornado; nothing is
    // reported after 22.9.
    [Test]
    public void NothingDecidesOnceTheTimelineHasEnded()
    {
        var reportedAtTheEnd = -1;
        IReadOnlyList<string> chat = [];
        var run = TheStageInGodmode.Run(MeleeDpsA, stopAt: 30f, runOn: true, takeovers: new Takeover(23f, Stage.D + new Vector2(1f, 0f)), probe: p =>
        {
            if (p.Crossed(22.9f)) reportedAtTheEnd = p.Chat.Count(line => line.Contains(" died: "));
            if (p.Crossed(23f)) Scenario.Put(p, OffTank, Stage.IceDrop(p, MainTank).X, Stage.IceDrop(p, MainTank).Y);
            chat = p.Chat.ToList();
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(chat.Count(line => line.Contains(" died: ")), Is.EqualTo(reportedAtTheEnd), () => string.Join(Environment.NewLine, chat));
    }

    // Pinned on to the Verdict part, which has no timeline yet: the grown ice leaves 5.8 s after it grew.
    [Test]
    public void WithVerdictPlayedTheGrownIceLeavesAtTwentyThreePointEight()
    {
        var grown = new List<bool>();
        var run = new Stage { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.Verdict }.Run(MainTank, stopAt: 24f, probe: p =>
        {
            foreach (var at in new[] { 23.75f, 23.85f })
                if (p.Crossed(at)) grown.Add(Stage.Fight(p).Ice.GrownStands);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(grown, Is.EqualTo(new[] { true, false }));
    }

    // -- Earth Missile and the sludge --

    [Test]
    public void TheMissilesGoOnTheSpotsOfTheTwoFarthestFromBruteJusticeAsTheyAreCast()
    {
        IReadOnlyList<Vector2> spots = [];
        var run = TheStage.Run(MainTank, stopAt: 6.3f, probe: p =>
        {
            if (p.Crossed(6.2f)) spots = Stage.Fight(p).EarthMissileSpots.Select(Stage.Flat).ToList();
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(spots, Is.EquivalentTo(new[] { Stage.OffTanksBait, Stage.PhysicalRangedsBait }).Using<Vector2>(Near));
    }

    // H1 is put on (-12, 13) at 6.1, farther from Brute Justice than R1 and not as far as the off tank.
    [Test]
    public void ASeatFartherThanABaiterAsTheyAreCastTakesItsMissile()
    {
        var aThird = new Vector2(-12f, 13f);
        IReadOnlyList<Vector2> spots = [];
        var run = TheStage.Run(MainTank, stopAt: 6.3f, probe: p =>
        {
            if (p.Crossed(6.1f)) Scenario.Put(p, RegenHealer, aThird.X, aThird.Y);
            if (p.Crossed(6.2f)) spots = Stage.Fight(p).EarthMissileSpots.Select(Stage.Flat).ToList();
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(spots, Is.EquivalentTo(new[] { Stage.OffTanksBait, aThird }).Using<Vector2>(Near));
    }

    // The off tank, the player, walks 3 y west at 6.14, after the two farthest are read 0.045 s before the missiles' cast and
    // before the cast: its circle goes where it stood as it was read.
    [Test]
    public void TheMissilesTakeTheSpotsTheTwoFarthestStoodOnAsTheyWereRead()
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(OffTank, stopAt: 6.5f, takeovers: new Takeover(6.14f, Stage.OffTanksBait + new Vector2(-3f, 0f)), probe: watch.See);

        Assert.That(run.Passed, run.ToString);
        var bars = watch.Sent("cast", P2ActionId.EarthMissile).Select(bar => bar.Position).ToList();
        Assert.That(bars, Has.One.Matches<Vector2>(at => Vector2.Distance(at, Stage.OffTanksBait) < 0.05f), string.Join(", ", bars));
    }

    // The off tank, the player, walks 3 y west at 8.12, after the two farthest are read with the markers at 8.08 and before
    // Hidden Minefield's cast at 8.17: its circle goes where it stood as it was read.
    [Test]
    public void TheMinefieldTakesTheSpotsTheTwoFarthestStoodOnAsTheMarkersShowed()
    {
        var watch = new Scenario.Watch();
        var stepped = Stage.OffTanksBait + new Vector2(0f, -Stage.StepNorth);
        var run = TheStage.Run(OffTank, stopAt: 8.5f, takeovers: new Takeover(8.12f, stepped + new Vector2(-3f, 0f)), probe: watch.See);

        Assert.That(run.Passed, run.ToString);
        var bars = watch.Sent("cast", P2ActionId.HiddenMinefield).Select(bar => bar.Position).ToList();
        Assert.That(bars, Has.One.Matches<Vector2>(at => Vector2.Distance(at, stepped) < 0.05f), string.Join(", ", bars));
    }

    // The off tank, the player, walks 3 y east at 6.5, inside the bar: the circle stays where it was cast.
    [Test]
    public void AMissileStaysOnTheSpotItWasCastAt()
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(OffTank, stopAt: 9.5f, takeovers: new Takeover(6.5f, Stage.OffTanksBait + new Vector2(3f, -6.5f)), probe: watch.See);

        Assert.That(run.Passed, run.ToString);
        var bars = watch.Sent("cast", P2ActionId.EarthMissile).Select(bar => bar.Position).ToList();
        Assert.That(bars, Has.One.Matches<Vector2>(at => Vector2.Distance(at, Stage.OffTanksBait) < 0.05f), string.Join(", ", bars));
    }

    // M1, the player, stands the given distance west of the off tank's missile from 8.0, as its bar ends at 8.86.
    [TestCase(4.9f, true)]
    [TestCase(5.1f, false)]
    public void AMissileKillsWhoeverStandsWithinFiveYalmsAsItsBarEnds(float fromIt, bool kills)
    {
        var run = TheStage.Run(MeleeDpsA, stopAt: 10f, takeovers: new Takeover(8f, Stage.OffTanksBait - new Vector2(fromIt, 0f)));

        if (kills) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.EarthMissile, 9.79f, TeaP2Actions.CaughtInAnEarthMissile);
        else Assert.That(run.Passed, run.ToString);
    }

    // The off tank, the player, stays on its bait under Holmgang from 7.0.
    [Test]
    public void AMissileSparesATankUnderItsInvulnerability()
    {
        var run = TheStage.Run(OffTank, stopAt: 10f, takeovers: new Takeover(6.2f, Stage.OffTanksBait), probe: p =>
        {
            if (p.Crossed(7f)) p.Member(OffTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void EachMissileLeavesASludgeOnItsSpotFromItsLandingUntilItFades()
    {
        var seen = new List<(int Sludge, int Obstacles)>();
        IReadOnlyList<Vector2> standing = [];
        var run = TheStage.Run(MainTank, probe: p =>
        {
            var fight = Stage.Fight(p);
            foreach (var at in new[] { 10.0f, 10.1f, 21.7f, 21.8f })
                if (p.Crossed(at))
                    seen.Add((fight.Sludge.Standing.Count, p.World.Obstacles.All.OfType<CircleObstacle>().Count(obstacle => MathF.Abs(obstacle.Radius - 5.2f) < 0.001f)));
            if (p.Crossed(10.1f)) standing = fight.Sludge.Standing.Select(Stage.Flat).ToList();
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(seen, Is.EqualTo(new[] { (0, 0), (2, 2), (2, 2), (0, 0) }), "from 10.06 to 21.76, each with the bots' way round it");
            Assert.That(standing, Is.EquivalentTo(new[] { Stage.OffTanksBait, Stage.PhysicalRangedsBait }).Using<Vector2>(Near), "on the missiles' spots");
        });
    }

    // The off tank, the player, steps onto its sludge at 11.0 and off it, to its wait, at 12.0.
    [Test]
    public void WhoeverStandsInTheSludgeCarriesSludgeAndHeavyUntilItLeaves()
    {
        var seen = new List<(bool Sludge, int? Heavy)>();
        var run = TheStage.Run(OffTank, stopAt: 12.5f,
            takeovers: [new Takeover(11f, Stage.OffTanksBait), new Takeover(12f, Stage.OffTanksBait + new Vector2(-6.5f, -6.5f))], probe: p =>
            {
                foreach (var at in new[] { 10.95f, 11.05f, 11.95f, 12.05f })
                    if (p.Crossed(at)) seen.Add(Carries(p.Member(OffTank)!));
            });

        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Is.EqualTo(new (bool, int?)[] { (false, null), (true, P2Rules.SludgeSlowsBy), (true, P2Rules.SludgeSlowsBy), (false, null) }));
    }

    // In godmode, the off tank, the player, stands in its sludge from 20.0 until it fades at 21.76.
    [Test]
    public void TheSludgeTakesItsStatusesWithItAsItFades()
    {
        var seen = new List<(bool Sludge, int? Heavy)>();
        var run = TheStageInGodmode.Run(OffTank, stopAt: 22f, takeovers: new Takeover(20f, Stage.OffTanksBait), probe: p =>
        {
            foreach (var at in new[] { 21.7f, 21.8f })
                if (p.Crossed(at)) seen.Add(Carries(p.Member(OffTank)!));
        });

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(seen, Is.EqualTo(new (bool, int?)[] { (true, P2Rules.SludgeSlowsBy), (false, null) }));
    }

    // The off tank, the player, steps into its sludge at 11.0, out at `outAt` and, with `backAt`, back in, its stay
    // counted again: it dies at the given time, or lives.
    [TestCase(null, null, 13.0f)]
    [TestCase(12.9f, null, null)]
    [TestCase(12.9f, 13.5f, 15.5f)]
    public void WhoeverStaysInTheSludgeTwoSecondsDies(float? outAt, float? backAt, float? diesAt)
    {
        var takeovers = new List<Takeover> { new(11f, Stage.OffTanksBait) };
        if (outAt is { } leaves) takeovers.Add(new Takeover(leaves, Stage.OffTanksBait + new Vector2(-6.5f, -6.5f)));
        if (backAt is { } back) takeovers.Add(new Takeover(back, Stage.OffTanksBait));
        var run = TheStage.Run(OffTank, stopAt: 16f, takeovers: takeovers.ToArray());

        if (diesAt is { } dies) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, OffTank, P2ActionId.EarthMissile, dies, TeaP2Sludge.StoodInSludge);
        else Assert.That(run.Passed, run.ToString);
    }

    // The off tank, the player, stands the given distance from its sludge's centre, on its 300, from 11.0 to 13.1: within
    // the sludge's 5 y it carries both statuses and dies at 13.0; past it, neither.
    [TestCase(4.9f, true)]
    [TestCase(5.1f, false)]
    public void TheSludgeHoldsWhoeverStandsWithinFiveYalmsOfItsCentre(float fromIt, bool holds)
    {
        (bool Sludge, int? Heavy) carries = default;
        var run = TheStage.Run(OffTank, stopAt: 13.5f,
            takeovers: [new Takeover(11f, Stage.Off(Stage.OffTanksBait, fromIt, 300f)), new Takeover(13.1f, Stage.OffTanksBait + new Vector2(-6.5f, -6.5f))], probe: p =>
            {
                if (p.Crossed(11.05f)) carries = Carries(p.Member(OffTank)!);
            });

        if (holds) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, OffTank, P2ActionId.EarthMissile, 13.0f, TeaP2Sludge.StoodInSludge);
        else Assert.That(run.Passed, run.ToString);
        Assert.That(carries, Is.EqualTo(holds ? (true, (int?)P2Rules.SludgeSlowsBy) : (false, (int?)null)));
    }

    // The off tank, the player, stands on its sludge's centre under Holmgang from 11.0 to 13.1: it carries both statuses
    // and lives.
    [Test]
    public void TheSludgeSparesATankUnderItsInvulnerability()
    {
        (bool Sludge, int? Heavy) carries = default;
        var run = TheStage.Run(OffTank, stopAt: 13.5f,
            takeovers: [new Takeover(11f, Stage.OffTanksBait), new Takeover(13.1f, Stage.OffTanksBait + new Vector2(-6.5f, -6.5f))], probe: p =>
            {
                if (p.Crossed(10.9f)) p.Member(OffTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
                if (p.Crossed(13.05f)) carries = Carries(p.Member(OffTank)!);
            });

        Assert.That(run.Passed, run.ToString);
        Assert.That(carries, Is.EqualTo((true, (int?)P2Rules.SludgeSlowsBy)));
    }

    // The off tank, the player, steps onto its sludge at 21.8, just after it faded at 21.76.
    [Test]
    public void ASludgeThatHasFadedHoldsNobody()
    {
        (bool Sludge, int? Heavy) carries = default;
        var run = TheStage.Run(OffTank, takeovers: new Takeover(21.8f, Stage.OffTanksBait), probe: p =>
        {
            if (p.Crossed(21.85f)) carries = Carries(p.Member(OffTank)!);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(carries, Is.EqualTo((false, (int?)null)));
    }

    // In godmode, the off tank, the player, stands in its sludge from 11.0 to 16.0.
    [Test]
    public void GodmodeHearsOfAStayInTheSludgeOnce()
    {
        IReadOnlyList<string> chat = [];
        var run = TheStageInGodmode.Run(OffTank, stopAt: 16.5f,
            takeovers: [new Takeover(11f, Stage.OffTanksBait), new Takeover(16f, Stage.OffTanksBait + new Vector2(-6.5f, -6.5f))], probe: p => chat = p.Chat.ToList());

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(chat.Count(line => line.Contains(TeaP2Sludge.StoodInSludge)), Is.EqualTo(1), () => string.Join(Environment.NewLine, chat));
    }

    // -- Hidden Minefield --

    [Test]
    public void TheMinefieldGoesOnTheTwoFarthestAgainAndLeavesAMineOnEachCircleAsItLands()
    {
        IReadOnlyList<Vector2> spots = [];
        var laid = new List<IReadOnlyList<TeaP2Mine>>();
        var run = TheStage.Run(MainTank, stopAt: 11.5f, probe: p =>
        {
            var fight = Stage.Fight(p);
            if (p.Crossed(8.2f)) spots = fight.MinefieldSpots.Select(Stage.Flat).ToList();
            foreach (var at in new[] { 11.1f, 11.2f })
                if (p.Crossed(at)) laid.Add(fight.Mines.Laid.ToList());
        });

        Assert.That(run.Passed, run.ToString);
        var stepped = new[] { Stage.OffTanksBait, Stage.PhysicalRangedsBait }.Select(bait => bait + new Vector2(0f, -Stage.StepNorth)).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(spots, Is.EquivalentTo(stepped).Using<Vector2>(Near), "where the baiters stepped to");
            Assert.That(laid[0], Is.Empty, "none before the circles land");
            Assert.That(laid[1].Select(mine => Stage.Flat(mine.At)), Is.EquivalentTo(stepped).Using<Vector2>(Near), "one on each circle's centre");
            Assert.That(laid[1].Select(mine => mine.LaidAt), Is.All.EqualTo(11.17f).Within(0.05f));
            Assert.That(laid[1].Select(mine => mine.WentOffAt), Is.All.Null);
        });
    }

    // M1, the player, stands the given distance south of the off tank's circle from 10.0, as its bar ends at 10.87, and
    // leaves at 10.9, before the mine lies there.
    [TestCase(4.9f, true)]
    [TestCase(5.1f, false)]
    public void AMinefieldCircleKillsWhoeverStandsWithinFiveYalmsAsItsBarEnds(float fromIt, bool kills)
    {
        var circle = Stage.OffTanksBait + new Vector2(0f, -Stage.StepNorth);
        var run = TheStage.Run(MeleeDpsA, stopAt: 12.5f,
            takeovers: [new Takeover(10f, circle + new Vector2(0f, fromIt)), new Takeover(10.9f, Stage.LeftInner)]);

        if (kills) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.HiddenMinefield, 11.8f, TeaP2Actions.CaughtInHiddenMinefield);
        else Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void GoingPastTheRimKills()
    {
        var run = TheStage.Run(MeleeDpsA, takeovers: new Takeover(3f, new Vector2(0f, -20.5f)));

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, SimCharacterDeathExtensions.Environment, 3f, TeaZone.WentPastTheRim);
    }

    // -- Support --

    // Whether a seat carries the sludge's two statuses, and Heavy's param.
    internal static (bool Sludge, int? Heavy) Carries(SimCharacter member)
        => (member.HasStatus(P2StatusId.Sludge), member.FindStatus(P2StatusId.Heavy) is { } heavy ? (int?)heavy.Stacks : null);

    private static bool Near(Vector2 a, Vector2 b) => Vector2.Distance(a, b) < 0.05f;

    private static bool Bar((float At, string Actor, float Bar) a, (float At, string Actor, float Bar) b)
        => MathF.Abs(a.At - b.At) < 0.05f && a.Actor == b.Actor && MathF.Abs(a.Bar - b.Bar) < 0.01f;

    private static bool TimeAndBar((float At, float Bar) a, (float At, float Bar) b) => MathF.Abs(a.At - b.At) < 0.05f && MathF.Abs(a.Bar - b.Bar) < 0.01f;

    private static bool Marker((float At, string Marker) a, (float At, string Marker) b) => MathF.Abs(a.At - b.At) < 0.05f && a.Marker == b.Marker;
}
