using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Tests.TeaP4PerfectAlexanderFinalWordLpduAiTests;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The strat's alpha spots are the ones TeaP4PerfectAlexanderStage puts every seat on (its header has the timeline, on the
// part's clock t = P - 56.84), written from the toolbox's step 8 and the uptime layout of its step 18 rather than from the
// strat's code: the Assaults 18 y out 8.5 degrees right of the point opposite the safe clone, the Shared Sentence and the
// nothings 8.5 degrees left of it, the defamation 17.2 y out on the safe clone's bearing. Where the strat differs from
// the stage: each bot sets off as its cue fires and stands within its 0.3 y jitter of a spot, and the Motion walks 4.2 y
// toward the middle go from where each bot stands, exactly. The off tank shares the first Capital Punishment 2 y east of
// the main tank from 54.93, steps back onto its uptime spot at 63.2 and Provokes him at 64.3.
public class TeaP4PerfectAlexanderAlphaLpduAiTests
{
    private const float Exactly = 0.01f;
    private const float AFramesStep = 0.15f;
    private const float AnAlphaSpotsJitter = 0.3f;
    private const float TheUptimeJitter = 0.3f;
    private const float MotionsStep = 4.2f;
    private const float AFrame = 0.05f;

    private const float CrossHalfWidth = 8f;
    private const float CrossHalfLength = 100f;

    private const float OnTheAlphaSpotsAt = 32.0f;
    private const float BeforeTheFirstMotion = 38.9f;
    private const float WalkingUnderTheFirstMotion = 39.2f;
    private const float FirstOrderResolves = 39.25f;
    private const float BackOnTheAlphaSpotsAt = 41.1f;
    private const float BeforeTheSecondMotion = 43.0f;
    private const float WalkingUnderTheSecondMotion = 43.3f;
    private const float SecondOrderResolves = 43.36f;
    private const float EveryCrossHasFired = 44.5f;
    private const float OnTheUptimeLayoutAt = 50.0f;
    private const float TheOffTankSharesAt = 57.4f;
    private const float HisTargetTheOffTankAt = 64.8f;
    private const float TheOffTankHomeAt = 65.6f;
    private const float TheTimelineEnds = 74.96f;
    private const float TheOffTankProvokesAt = 64.3f;

    private static readonly Vector2 TheOffTanksShareSpot = new(1.8f, -10.3f);

    private static float Within(PartyRole seat, PartyRole player, float jitter) => jitter + Exactly + (seat == player ? AFramesStep : 0f);

    private static void Expect(List<string> problems, string what, PartyRole seat, Vector2 at, Vector2 spot, float within)
    {
        var off = Vector2.Distance(at, spot);
        if (off > within) problems.Add($"{what}: {seat} on ({F(at.X)}, {F(at.Y)}), {F(off)} y off ({F(spot.X)}, {F(spot.Y)}), more than {F(within)}");
    }

    private static Vector2 Destination(ScenarioProbe p, PartyRole seat) => p.Member(seat)!.MoveDestination is { } to ? new Vector2(to.X, to.Z) : At(p, seat);

    private static Vector2 TowardTheMiddleFrom(Vector2 at) => at - MotionsStep * Vector2.Normalize(at);

    // A firing clone faces the middle from 23.5 y out on its bearing; its cross is two strips 8 y either side of its lines.
    internal static bool InACross(Vector2 at, float cloneBearing)
    {
        var clone = Stage.OnBearing(23.5f, cloneBearing);
        var forward = -Vector2.Normalize(clone);
        var right = new Vector2(-forward.Y, forward.X);
        var along = Vector2.Dot(at - clone, forward);
        var side = Vector2.Dot(at - clone, right);
        return (MathF.Abs(along) <= CrossHalfLength && MathF.Abs(side) <= CrossHalfWidth) || (MathF.Abs(side) <= CrossHalfLength && MathF.Abs(along) <= CrossHalfWidth);
    }

    internal static IEnumerable<float> FiringClones(Stage stage) => TeaP4Constants.P4Geometry.AlphaCloneBearings.Where(bearing => bearing != stage.SafeCloneBearing);

    private static Stage AtAlpha(int rotation, TeaP4SafeClone safe, TeaP4Order first, TeaP4Order second) => new()
    {
        First = Alpha, Last = Alpha, AlphaDealing = Stage.AlphaRotation(rotation), SafeClone = safe, AlphaFirst = first, AlphaSecond = second,
    };

    // Over the eight combinations of the orders and the safe clone the player's seat takes every slot of the dealing, and
    // over the rotations every seat is the player's.
    private static PartyRole PlayerFor(int rotation, TeaP4SafeClone safe, TeaP4Order first, TeaP4Order second)
        => PerRole.All[(rotation + (int)first + 2 * (int)second + 4 * (int)safe) % PerRole.All.Length];

    // -- Every seat on its spots, on every dealing, both safe clones and every pair of orders --

    [Test]
    public void EverySeatTakesItsAlphaSpotsAndItsBusterSpots([Range(0, 7)] int rotation, [Values] TeaP4SafeClone safe, [Values] TeaP4Order first,
        [Values] TeaP4Order second)
    {
        var stage = AtAlpha(rotation, safe, first, second);
        var player = PlayerFor(rotation, safe, first, second);
        var seed = Random.Shared.Next();
        var context = $"dealing {rotation}, {safe} safe, {first} then {second}, player {player}, seed {seed}";
        var problems = new List<string>();
        var stood = new Dictionary<PartyRole, Vector2>();
        TraceLog? trace = null;
        var read = 0;
        var signs = 0;
        IReadOnlyList<string> chat = [];

        var run = Play(stage, player, seed, p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            chat = p.Chat;
            if (p.Crossed(OnTheAlphaSpotsAt))
            {
                read++;
                foreach (var seat in PerRole.All) Expect(problems, "on its alpha spot", seat, At(p, seat), stage.AlphaSpot(seat), Within(seat, player, AnAlphaSpotsJitter));
            }
            if (p.Crossed(BeforeTheFirstMotion) || p.Crossed(BeforeTheSecondMotion))
                foreach (var seat in PerRole.All) stood[seat] = At(p, seat);
            if (first == TeaP4Order.Motion && p.Crossed(WalkingUnderTheFirstMotion))
            {
                read++;
                foreach (var seat in PerRole.All)
                {
                    if (p.Member(seat)!.MoveDestination is null) problems.Add($"{seat} not walking as the first Motion resolves");
                    Expect(problems, "walking 4.2 y in under the first Motion", seat, Destination(p, seat), TowardTheMiddleFrom(stood[seat]), Exactly);
                }
            }
            if (first == TeaP4Order.Motion && p.Crossed(BackOnTheAlphaSpotsAt))
            {
                read++;
                foreach (var seat in PerRole.All) Expect(problems, "back on its alpha spot", seat, At(p, seat), stage.AlphaSpot(seat), Within(seat, player, AnAlphaSpotsJitter));
            }
            if (second == TeaP4Order.Motion && p.Crossed(WalkingUnderTheSecondMotion))
            {
                read++;
                foreach (var seat in PerRole.All)
                {
                    if (p.Member(seat)!.MoveDestination is null) problems.Add($"{seat} not walking as the second Motion resolves");
                    var role = stage.AlphaRoleOf(seat);
                    if (role == TeaP4AlphaRole.Defamation)
                        Expect(problems, "the defamation walking 4.2 y in under the second Motion", seat, Destination(p, seat), TowardTheMiddleFrom(stood[seat]), Exactly);
                    else
                        Expect(problems, "walking to the other clump under the second Motion", seat, Destination(p, seat),
                            role == TeaP4AlphaRole.AggravatedAssault ? stage.SharedSentencesSpot : stage.AssaultsSpot, AnAlphaSpotsJitter + Exactly);
                }
            }
            if (p.Crossed(EveryCrossHasFired))
            {
                read++;
                foreach (var seat in PerRole.All)
                foreach (var clone in FiringClones(stage).Where(clone => InACross(At(p, seat), clone)))
                    problems.Add($"{seat} on ({F(At(p, seat).X)}, {F(At(p, seat).Y)}) in the cross of the clone on {F(clone)}");
            }
            if (p.Crossed(OnTheUptimeLayoutAt))
            {
                read++;
                foreach (var seat in PerRole.All) Expect(problems, "on the uptime layout", seat, At(p, seat), Stage.UptimeLayout[seat], Within(seat, player, TheUptimeJitter));
            }
            if (p.Crossed(TheOffTankSharesAt))
            {
                read++;
                Expect(problems, "sharing the first Capital Punishment", OffTank, At(p, OffTank), TheOffTanksShareSpot, Within(OffTank, player, TheUptimeJitter));
            }
            if (p.Crossed(HisTargetTheOffTankAt))
            {
                read++;
                if (!ReferenceEquals(Stage.Fight(p).Alexander.Target, p.Member(OffTank))) problems.Add("his target is not the off tank's seat at 64.8");
            }
            if (p.Crossed(TheOffTankHomeAt))
            {
                read++;
                Expect(problems, "back home after the first busters", OffTank, At(p, OffTank), Stage.UptimeLayout[OffTank], Within(OffTank, player, TheUptimeJitter));
                signs = p.Fake.Timeline.Rows.Count(row => row["kind"] == "ac_target" && row["id"] == "0x1F6");
            }
        });

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        problems.AddRange(OrdersUnderStillness(trace!, first, second));
        Assert.That(problems, Is.Empty, context);
        Assert.That(read, Is.EqualTo(6 + (first == TeaP4Order.Motion ? 2 : 0) + (second == TeaP4Order.Motion ? 1 : 0)), "every cue was read");
        Assert.That(signs, Is.Zero, "no sign placed");
        Assert.That(chat.Where(line => !line.Contains("] Starting: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }

    // Under Stillness every bot stands from its arrival: nothing is cued from 2 s before the resolve to it, and nothing
    // is ever deferred.
    private static IEnumerable<string> OrdersUnderStillness(TraceLog trace, TeaP4Order first, TeaP4Order second)
    {
        var resolves = new[] { (first, FirstOrderResolves), (second, SecondOrderResolves) }.Where(order => order.Item1 == TeaP4Order.Stillness).Select(order => order.Item2);
        foreach (var (at, seat, deferred) in Moves(trace))
        {
            if (deferred) yield return $"{seat}'s move cued at {F(at)} is deferred";
            foreach (var resolve in resolves.Where(resolve => at >= resolve - 2f - AFrame && at <= resolve))
                yield return $"{seat}'s move cued at {F(at)}, within 2 s before Stillness resolves at {F(resolve)}";
        }
    }

    // -- The off tank's Provoke --

    private static (ScenarioRun Run, IReadOnlyList<TeaProvoke> Provokes, bool OnTheOffTank) Provoked(Takeover[] takeovers, JobId? job = null,
        bool playerPressesItsOwnActions = false)
    {
        var stage = new Stage { First = Alpha, Last = Alpha };
        IReadOnlyList<TeaProvoke> provokes = [];
        var onTheOffTank = false;
        var run = ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), LpduStrat, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            StopAt = TheOffTankHomeAt + 0.1f,
            Takeovers = takeovers,
            Overrides = o =>
            {
                stage.Pin((TeaP4PerfectAlexanderStateOverrides)o);
                ((TeaP4PerfectAlexanderStateOverrides)o).PlayerPressesItsOwnActions = playerPressesItsOwnActions;
            },
            Probe = p =>
            {
                if (job is { } j && p.Crossed(63.6f)) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)j;
                if (!p.Crossed(TheOffTankHomeAt)) return;
                provokes = Stage.Scenario(p).Presses!.Provokes.ToList();
                onTheOffTank = ReferenceEquals(Stage.Fight(p).Alexander.Target, p.Member(OffTank));
            },
        });
        return (run, provokes, onTheOffTank);
    }

    private static readonly Takeover[] AHumanOffTankFrom635 = [new(63.5f, Stage.UptimeLayout[OffTank])];

    [Test]
    public void TheStratProvokesForTheDebugDrivenOffTank()
    {
        var (run, provokes, onTheOffTank) = Provoked([]);

        Assert.That(run.Passed, run.ToString);
        Assert.That(provokes.Select(provoke => provoke.ByHuman), Is.EqualTo(new[] { false }));
        Assert.That(provokes[0].At, Is.EqualTo(TheOffTankProvokesAt).Within(0.06f));
        Assert.That(onTheOffTank, "his target the off tank's seat");
    }

    [Test]
    public void TheStratPressesNothingForAHumanOffTankOnATanksJob()
    {
        var (run, provokes, onTheOffTank) = Provoked(AHumanOffTankFrom635, JobId.Paladin);

        Assert.That(run.Passed, run.ToString);
        Assert.That(provokes, Is.Empty);
        Assert.That(onTheOffTank, Is.False, "his target still the main tank's seat");
    }

    [Test]
    public void TheStratProvokesForAHumanOffTankOnAJobWithoutProvoke()
    {
        var (run, provokes, onTheOffTank) = Provoked(AHumanOffTankFrom635, JobId.WhiteMage);

        Assert.That(run.Passed, run.ToString);
        Assert.That(provokes.Select(provoke => provoke.ByHuman), Is.EqualTo(new[] { false }));
        Assert.That(onTheOffTank, "his target the off tank's seat");
    }

    [Test]
    public void TheStratPressesNothingForADebugDrivenOffTankThatPressesItsOwn()
    {
        var (run, provokes, onTheOffTank) = Provoked([], playerPressesItsOwnActions: true);

        Assert.That(run.Passed, run.ToString);
        Assert.That(provokes, Is.Empty);
        Assert.That(onTheOffTank, Is.False, "his target still the main tank's seat");
    }

    // -- A whole run, and once the timeline has ended --

    [Test]
    public void ARunFromTheStartToAlphaPlaysTheFinalWordOnIntoAlpha()
    {
        var seed = Random.Shared.Next();
        var run = ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            Overrides = o => ((TeaP4PerfectAlexanderStateOverrides)o).Parts = (FinalWord, Alpha),
        });

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
        Assert.That(run.Elapsed, Is.InRange(58.84f + TheTimelineEnds + 0.9f, 58.84f + TheTimelineEnds + 1.1f), $"a second after alpha's end, seed {seed}");
    }

    [Test]
    public void NoBotWalksOnceARunPinnedToAlphaHasEnded([Range(0, 7)] int slot)
    {
        var player = PerRole.All[slot];
        var seed = Random.Shared.Next();
        var atTheEnd = new Dictionary<PartyRole, Vector2>();
        var later = new Dictionary<PartyRole, Vector2>();
        TraceLog? trace = null;
        var run = Play(AtAlpha(slot, TeaP4SafeClone.NorthNorthEast, TeaP4Order.Motion, TeaP4Order.Motion), player, seed, p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(TheTimelineEnds))
                foreach (var seat in PerRole.All) atTheEnd[seat] = At(p, seat);
            if (p.Time >= 79.0f)
                foreach (var seat in PerRole.All) later[seat] = At(p, seat);
        }, stopAt: 79.1f, runOn: true);

        var context = $"player {player}, seed {seed}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.That(Moves(trace!).Where(move => move.At > TheTimelineEnds), Is.Empty, context);
        Assert.That(later, Has.Count.EqualTo(8), "read at 79.0");
        Assert.Multiple(() =>
        {
            foreach (var seat in PerRole.All)
                Assert.That(Vector2.Distance(later[seat], atTheEnd[seat]), Is.LessThanOrEqualTo(Exactly), $"{seat} from 74.96 to 79.0, {context}");
        });
    }
}
