using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP3Constants;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;

namespace AnoMech.Tests;

// The Stasis part as a whole, played with no strat (TeaP3AlexanderPrimeStage, whose header has the timeline): everyone is
// put where the fight asks, and a test moves one seat into one mistake. By the stage's default deal MT and M1 hold House
// Arrest, OT and M2 Restraining Order, H1 and R1 the Aggravated Assaults and H2 and R2 nothing, with Brute Justice west:
// Cruise Chaser's swords go at MT and M1 (2 y north and south of him) and then OT (8 y east of him), Brute Justice's
// flames at H2 and then R2 (3.5 y north and south of him).
public class TeaP3AlexanderPrimeStasisTests
{
    private static readonly Stage AtTheStasis = new();
    private const float RobotsOut = P3Geometry.RobotsOutForTheStasis;

    private const float TheFuturesShow = 1.7f;
    private const float TheWeatherAndTheTrackTurn = 10.0f;
    private const float TimeStandsStill = 11.09f;
    private const float TheThaw = 20.07f;
    private const float ThePlaintsGoOff = 13.1f;
    private const float APlaintsDeathsShowAfter = 0.7f;
    private static readonly float[] SwordsGoOut = [15.1f, 16.1f, 17.2f];
    private static readonly float[] FlamesGoOut = [15.2f, 17.4f];
    private const float ASwordsDeathShowsAfter = 0.3f;
    private const float AFlamesDeathShowsAfter = 0.8f;
    private const float HeWarpsIn = 21.25f;
    private static readonly float[] SpearsGoOut = [34.62f, 36.71f, 38.81f];
    private const float TheTimelineEnds = 49.0f;

    // -- Nobody dead --

    [Test]
    public void AStasisRunPlaysThePartWithNobodyDeadAndEndsASecondAfterItsLastLine()
    {
        var run = AtTheStasis.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(TheTimelineEnds + 0.9f, TheTimelineEnds + 1.1f), "a second after the part's end");
    }

    // Rotations 0 to 3 move the supports' futures round, 4 to 7 the damage dealers'.
    [Test]
    public void EveryDealingSurvivesOnEitherSide([Range(0, 7)] int rotation, [Values] bool bruteJusticeWest)
    {
        var run = new Stage { StasisDeal = Stage.Rotation(rotation), BruteJusticeWest = bruteJusticeWest }.Run((PartyRole)rotation);

        Assert.That(run.Passed, run.ToString);
    }

    // Each sword and flame goes at its robot's closest seat not yet hit, so on the stage's spots each lands where the plan
    // means it to, and none on anyone else.
    [Test]
    public void EachConeGoesAtItsRobotsClosestSeatNotYetHit([Values] bool bruteJusticeWest)
    {
        var stage = new Stage { BruteJusticeWest = bruteJusticeWest };
        var slashed = new List<PartyRole>();
        var burnt = new List<PartyRole>();
        var run = stage.Run(MainTank, probe: p =>
        {
            var stasis = Stage.Fight(p).Stasis;
            if (stasis.Slashed.Count > slashed.Count) slashed.Add(SeatOf(p, stasis.Slashed.Last()));
            if (stasis.Burnt.Count > burnt.Count) burnt.Add(SeatOf(p, stasis.Burnt.Last()));
        });

        Assert.That(run.Passed, run.ToString);
        var houseArrest = new[] { stage.Seat(TeaP3StasisDebuff.HouseArrest, false), stage.Seat(TeaP3StasisDebuff.HouseArrest, true) };
        var nothing = new[] { stage.Seat(TeaP3StasisDebuff.Nothing, false), stage.Seat(TeaP3StasisDebuff.Nothing, true) };
        var cruiseChasersPair = bruteJusticeWest ? houseArrest : nothing;
        var bruteJusticesPair = bruteJusticeWest ? nothing : houseArrest;
        var third = bruteJusticeWest ? stage.Seat(TeaP3StasisDebuff.RestrainingOrder, false) : stage.Seat(TeaP3StasisDebuff.RestrainingOrder, true);
        Assert.That(slashed, Is.EquivalentTo(cruiseChasersPair.Append(third)), "Cruise Chaser's three");
        Assert.That(burnt, Is.EquivalentTo(bruteJusticesPair), "Brute Justice's two");
    }

    [Test]
    public void TheRobotsShowOnTheRolledSidesFacingTheMiddleUntargetableAndLeaveBeforeTheThaw([Values] bool bruteJusticeWest)
    {
        var stage = new Stage { BruteJusticeWest = bruteJusticeWest };
        Vector3? bruteJustice = null, cruiseChaser = null;
        bool? anyTargetable = null;
        var run = stage.Run(MainTank, stopAt: 20f, probe: p =>
        {
            var fight = Stage.Fight(p);
            if (!p.Crossed(4.1f)) return;
            bruteJustice = fight.BruteJustice.Enemy!.Position;
            cruiseChaser = fight.CruiseChaser.Enemy!.Position;
            anyTargetable = fight.BruteJustice.Enemy.Targetable || fight.CruiseChaser.Enemy.Targetable || fight.Alexander.Enemy!.Targetable;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(Stage.Flat(bruteJustice!.Value), Is.EqualTo(stage.BruteJusticesSpot));
        Assert.That(Stage.Flat(cruiseChaser!.Value), Is.EqualTo(stage.CruiseChasersSpot));
        Assert.That(anyTargetable, Is.False, "nobody targetable through the stasis");
    }

    // -- Time standing still --

    [Test]
    public void TimeStandsStillFromTheBarsEndToTheThawWithEveryoneLockedWhereTheyStand()
    {
        var lockedBefore = new List<PartyRole>();
        var lockedDuring = new List<PartyRole>();
        var lockedAfter = new List<PartyRole>();
        var run = AtTheStasis.Run(MainTank, probe: p =>
        {
            void Read(List<PartyRole> into)
                => into.AddRange(PerRole.All.Where(seat => p.Member(seat) is { } member && member.HasStatus(P3StatusId.TemporalDisplacement) && member.MovementLocked));
            if (p.Crossed(TimeStandsStill - 0.1f)) Read(lockedBefore);
            if (p.Crossed(TimeStandsStill + 0.1f)) Read(lockedDuring);
            if (p.Crossed(TheThaw + 0.1f)) Read(lockedAfter);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(lockedBefore, Is.Empty);
        Assert.That(lockedDuring, Is.EquivalentTo(PerRole.All));
        Assert.That(lockedAfter, Is.Empty);
    }

    // The run opens on BJCC's track, as their fall leaves it (UNVERIFIED), over the phase's, which every run starts with.
    [Test]
    public void TheWeatherAndTheTrackTurnWhileTimeStandsStillAndTurnBackAtTheThaw()
    {
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = new Stage { Configure = config => config.SuppressBgm = false }.Run(MainTank, probe: p => rows = p.Fake.Timeline.Rows);

        Assert.That(run.Passed, run.ToString);
        var turns = rows.Where(row => row["kind"] is "weather" or "bgm").Select(row => (Kind: row["kind"], Id: row["id"], T: Float(row["t"]))).ToList();
        Assert.That(turns.Where(turn => turn.Kind == "bgm").Select(turn => turn.Id), Is.EqualTo(new[]
        {
            $"{TeaConstants.Bgm.P3}", $"{P3Bgm.BeforeTheStasis}", $"{P3Bgm.WhileTimeStandsStill}", $"{P3Bgm.FromTheThaw}",
        }));
        var later = turns.Where(turn => turn.T > 0.5f).ToList();
        Assert.That(later.Select(turn => (turn.Kind, turn.Id)), Is.EqualTo(new[]
        {
            ("weather", $"{WeatherWhileTimeStandsStill}"), ("bgm", $"{P3Bgm.WhileTimeStandsStill}"),
            ("weather", $"{TeaConstants.Weather.BeyondTime}"), ("bgm", $"{P3Bgm.FromTheThaw}"),
        }));
        Assert.That(later.Take(2).Select(turn => turn.T), Is.All.EqualTo(TheWeatherAndTheTrackTurn).Within(0.05f));
        Assert.That(later.Skip(2).Select(turn => turn.T), Is.All.EqualTo(TheThaw).Within(0.05f));
    }

    // -- The futures --

    [Test]
    public void TheFuturesShowOnTheirPlayersTetheredInPairsAndComeOffWithTheJudgment()
    {
        var stage = AtTheStasis;
        var shown = new Dictionary<PartyRole, ushort[]>();
        var cleared = new List<PartyRole>();
        var tethers = new List<ushort>();
        var run = stage.Run(MainTank, probe: p =>
        {
            if (p.Crossed(TheFuturesShow + 0.05f))
            {
                foreach (var seat in PerRole.All)
                    shown[seat] = Futures.Where(status => p.Member(seat)!.HasStatus(status)).ToArray();
                tethers.AddRange(p.World.Children.OfType<SimTether>().Where(tether => tether.IsActive).Select(tether => tether.TetherId));
            }
            if (p.Crossed(ThePlaintsGoOff + 0.05f))
                cleared.AddRange(PerRole.All.Where(seat => !Futures.Any(status => p.Member(seat)!.HasStatus(status))));
        });

        Assert.That(run.Passed, run.ToString);
        foreach (var seat in PerRole.All)
            Assert.That(shown[seat], Is.EqualTo(stage.StasisDeal[seat] switch
            {
                TeaP3StasisDebuff.HouseArrest => new[] { TeaPlaintIds.HouseArrest },
                TeaP3StasisDebuff.RestrainingOrder => new[] { TeaPlaintIds.RestrainingOrder },
                TeaP3StasisDebuff.AggravatedAssault => new[] { TeaPlaintIds.AggravatedAssault },
                _ => Array.Empty<ushort>(),
            }), seat.ToString());
        Assert.That(tethers, Is.EquivalentTo(new[] { TeaPlaintIds.HouseArrestTether, TeaPlaintIds.RestrainingOrderTether }));
        Assert.That(cleared, Is.EquivalentTo(PerRole.All));
    }

    private static readonly ushort[] Futures = [TeaPlaintIds.HouseArrest, TeaPlaintIds.RestrainingOrder, TeaPlaintIds.AggravatedAssault];

    [Test]
    public void HouseArrestPulledApartKillsBothAsThePlaintsGoOff()
    {
        var run = AtTheStasis.Run(MainTank, takeovers: new Takeover(5f, new Vector2(RobotsOut, 4.0f), Bot: MeleeDpsA));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => death.Role), Is.EquivalentTo(new[] { MainTank, MeleeDpsA }), run.ToString);
        Assert.That(first.Select(Why), Is.All.EqualTo(TeaPlaints.HouseArrestPulledApart));
        Assert.That(first.Select(death => death.Time), Is.All.EqualTo(ThePlaintsGoOff + APlaintsDeathsShowAfter).Within(0.05f));
    }

    [Test]
    public void RestrainingOrderHeldTooCloseKillsBothAsThePlaintsGoOff()
    {
        var run = AtTheStasis.Run(MainTank, takeovers: new Takeover(5f, new Vector2(-4f, 0f), Bot: MeleeDpsB));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => death.Role), Is.EquivalentTo(new[] { OffTank, MeleeDpsB }), run.ToString);
        Assert.That(first.Select(Why), Is.All.EqualTo(TeaPlaints.RestrainingOrderHeldTooClose));
        Assert.That(first.Select(death => death.Time), Is.All.EqualTo(ThePlaintsGoOff + APlaintsDeathsShowAfter).Within(0.05f));
    }

    // -- The cones --

    // M1 stands north of MT, both of House Arrest: the first sword, at MT, takes it in and leaves it struck, and the second,
    // at M1 as the closest left, takes MT in too and kills both.
    [Test]
    public void ASeatInAnotherSeatsAlphaSwordIsStruckAndDiesOfTheNext()
    {
        var struck = false;
        var run = AtTheStasis.Run(MainTank, probe: p =>
        {
            if (p.Crossed(SwordsGoOut[0] + 0.1f)) struck = p.Member(MeleeDpsA)!.HasStatus(P3StatusId.PhysicalVulnerabilityUp);
        }, takeovers: new Takeover(5f, new Vector2(RobotsOut, -3.5f), Bot: MeleeDpsA));

        var first = FirstDeaths(run);
        Assert.That(struck, "M1 carries the first sword's Physical Vulnerability Up");
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EquivalentTo(new[]
        {
            (MainTank, TeaP3Stasis.ConeOnAVulnerable), (MeleeDpsA, TeaP3Stasis.ConeOnAVulnerable),
        }), run.ToString);
        Assert.That(first.Select(death => death.Time), Is.All.EqualTo(SwordsGoOut[1] + ASwordsDeathShowsAfter).Within(0.05f));
    }

    // R1, an Aggravated Assault, stands north of H2: the first flame, at H2, takes it in with Severity's vulnerabilities on it.
    [Test]
    public void AVulnerableSeatInAnotherSeatsFlarethrowerDiesOfIt()
    {
        var run = AtTheStasis.Run(MainTank, takeovers: new Takeover(5f, new Vector2(-RobotsOut, -6f), Bot: PhysRangedDps));

        var first = run.Deaths.MinBy(death => death.Time);
        Assert.That(first, Is.Not.Null, run.ToString);
        Assert.That((first!.Role, Why(first)), Is.EqualTo((PhysRangedDps, TeaP3Stasis.ConeOnAVulnerable)), run.ToString);
        Assert.That(first.Time, Is.EqualTo(FlamesGoOut[0] + AFlamesDeathShowsAfter).Within(0.05f));
    }

    // H1, an Aggravated Assault, stands 2 y east of Cruise Chaser: Severity has left it vulnerable, and his second sword
    // goes at it.
    [Test]
    public void AConeOnAnAggravatedAssaultSeatKillsIt()
    {
        var run = AtTheStasis.Run(MainTank, takeovers: new Takeover(5f, new Vector2(RobotsOut + 2f, 0f), Bot: RegenHealer));

        var healer = run.Deaths.Where(death => death.Role == RegenHealer).ToList();
        Assert.That(healer, Has.Count.EqualTo(1), run.ToString);
        Assert.That(Why(healer[0]), Is.EqualTo(TeaP3Stasis.ConeOnAVulnerable));
        Assert.That(healer[0].Time, Is.EqualTo(SwordsGoOut[1] + ASwordsDeathShowsAfter).Within(0.05f));
    }

    // Brute Justice's flames go at whoever is closest that has not been burnt: with both seats of nothing gone, the next
    // closest takes the flames, here R1, already hit by Severity.
    [Test]
    public void WithNobodyByBruteJusticeHisFlamesGoAtTheNextClosest()
    {
        var run = AtTheStasis.Run(MainTank, takeovers:
        [
            new Takeover(5f, new Vector2(-3f, 15f), Bot: ShieldHealer),
            new Takeover(5f, new Vector2(3f, 15f), Bot: CasterDps),
        ]);

        Assert.That(run.Deaths.Any(death => Why(death) == TeaP3Stasis.ConeOnAVulnerable && death.Time < FlamesGoOut[0] + AFlamesDeathShowsAfter + 0.05f),
            run.ToString);
    }

    // -- The first Chastening Heat and its spears --

    [Test]
    public void ANonTankInChasteningHeatDies()
    {
        var run = AtTheStasis.Run(MainTank, takeovers: new Takeover(25f, new Vector2(1.8f, -10.3f), Bot: ShieldHealer));

        Assert.That(run.Deaths.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (ShieldHealer, TeaP3Busters.NonTankInChasteningHeat) }),
            run.ToString);
    }

    [Test]
    public void AMainTankThatTakesTheHeatWithoutItsInvulnerabilityDiesOfTheFirstSpear()
    {
        var run = new Stage { MainTankInvulnerable = false }.Run(OffTank);

        Assert.That(run.Deaths.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (MainTank, TeaP3Busters.DivineSpearOnAVulnerable) }),
            run.ToString);
        Assert.That(run.Deaths[0].Time, Is.EqualTo(SpearsGoOut[0] + 0.8f).Within(0.05f));
    }

    // The off tank Provokes him once the Heat has landed, from east of him, and takes the spears.
    [Test]
    public void AnOffTankThatProvokesOnceTheHeatHasLandedTakesTheSpearsAndNobodyDies()
    {
        var stage = new Stage { MainTankInvulnerable = false };
        var targets = new List<PartyRole>();
        var run = stage.Run(MainTank, probe: p =>
        {
            var fight = Stage.Fight(p);
            if (p.Crossed(32.5f) && p.Member(OffTank) is { } offTank)
                Stage.Scenario(p).Presses!.Provoke(offTank, fight.Alexander.Enemy!);
            foreach (var at in SpearsGoOut)
                if (p.Crossed(at) && fight.Alexander.Target is { } target) targets.Add(SeatOf(p, target));
        }, takeovers: new Takeover(32.4f, new Vector2(9f, -4f), Bot: OffTank));

        Assert.That(run.Passed, run.ToString);
        Assert.That(targets, Is.EqualTo(new[] { OffTank, OffTank, OffTank }));
    }

    [Test]
    public void ANonTankInADivineSpearDies()
    {
        var run = AtTheStasis.Run(MainTank, takeovers: new Takeover(33f, new Vector2(0f, -4f), Bot: MeleeDpsA));

        Assert.That(run.Deaths.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (MeleeDpsA, TeaP3Busters.NonTankInDivineSpear) }),
            run.ToString);
        Assert.That(run.Deaths[0].Time, Is.EqualTo(SpearsGoOut[0] + 0.8f).Within(0.05f));
    }

    // -- His comings and goings --

    [Test]
    public void HeIsUntargetableNorthThroughTheStasisAndWarpsInInTheMiddleOnTheMainTank()
    {
        Vector3? atTheStasis = null, atHisReturn = null;
        bool? targetableAtTheStasis = null, targetableBack = null;
        PartyRole? target = null;
        var run = AtTheStasis.Run(MainTank, stopAt: 23f, probe: p =>
        {
            var alexander = Stage.Fight(p).Alexander;
            if (p.Crossed(5f))
            {
                atTheStasis = alexander.Enemy!.Position;
                targetableAtTheStasis = alexander.Enemy.Targetable;
            }
            if (p.Crossed(HeWarpsIn + 0.6f))
            {
                atHisReturn = alexander.Enemy!.Position;
                targetableBack = alexander.Enemy.Targetable;
                target = alexander.Target is { } member ? SeatOf(p, member) : null;
            }
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(Stage.Flat(atTheStasis!.Value), Is.EqualTo(new Vector2(0f, -12.5f)));
        Assert.That(targetableAtTheStasis, Is.False);
        Assert.That(Stage.Flat(atHisReturn!.Value), Is.EqualTo(Vector2.Zero));
        Assert.That(targetableBack, Is.True);
        Assert.That(target, Is.EqualTo(MainTank));
    }

    // A death's reason, as its rule words it: the run names the action, then the reason in brackets.
    private static string Why(Death death) => death.Cause[(death.Cause.IndexOf('(') + 1)..^1];

    // Those that died with the first: once a bait has died, the cones go on at whoever is closest next.
    private static List<Death> FirstDeaths(ScenarioRun run)
        => run.Deaths.Where(death => death.Time <= run.Deaths.Min(other => other.Time) + 0.01f).ToList();

    private static PartyRole SeatOf(ScenarioProbe p, SimCharacter member) => PerRole.All.Single(seat => ReferenceEquals(p.Member(seat), member));

    private static float Float(string value) => float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
