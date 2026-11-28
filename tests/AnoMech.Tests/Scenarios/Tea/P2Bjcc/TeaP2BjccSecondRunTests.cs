using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The plugin keeps one scenario instance for the session, so a second Start, a Retry, Auto-restart and Drill all play
// it again, on the same world; every other test plays a fresh instance once. Here one instance plays the Super Jump
// part twice in one stay, on the strat-free stage (TeaP2BjccStage), the player a human main tank that presses Provoke
// on Brute Justice at 0.3 in each run. Each run's start is read at 0.55, before the tanks leave the line-up. The first
// run is left at 21.0: Brute Justice landed and held, the ray not yet begun.
public class TeaP2BjccSecondRunTests
{
    [Test]
    public void ASecondRunStartsCleanAndTheFirstRunsListenerHearsNothingOfIt()
    {
        using var stay = new Stay(new Stage { HumanUntil = 60f }, MainTank);

        var first = stay.Play(until: 21f);
        var (firstRunsPresses, firstRunsFight) = (stay.Scenario.Presses!, stay.Scenario.Fight!);
        var second = stay.Play(until: 1f);
        // Whatever the first run's listener still heard of the second run's press would settle now.
        firstRunsPresses.CatchUp();

        var bruteJustice = new Placement(Stage.BruteJusticeAtTheLineUp, 0f).Position2;
        Assert.Multiple(() =>
        {
            Assert.That(first.AtTheStart, Is.EqualTo(new Seen(Bosses: 2, Helpers: 17, Held: false, Landed: false, Fallen: false, Provokes: 1)), "the first run's start");
            Assert.That(first.AtTheEnd, Is.EqualTo(new Seen(Bosses: 2, Helpers: 17, Held: true, Landed: true, Fallen: false, Provokes: 1)), "the first run at 21.0");
            Assert.That(second.AtTheStart, Is.EqualTo(new Seen(Bosses: 2, Helpers: 17, Held: false, Landed: false, Fallen: false, Provokes: 1)), "the second run's start");
            Assert.That(Vector2.Distance(second.BruteJusticeAtTheStart, bruteJustice), Is.LessThan(0.01f), "Brute Justice back where the line-up has him");
            Assert.That(firstRunsPresses.Provokes, Has.Count.EqualTo(1), "the first run's listener heard nothing of the second");
            Assert.That(stay.Scenario.Presses, Is.Not.SameAs(firstRunsPresses));
            Assert.That(stay.Scenario.Fight, Is.Not.SameAs(firstRunsFight));
        });
    }

    // The Chakrams part played twice, the first run left at 45.0, with the Nisi on all eight, the chakrams gone and the
    // blasts spent; each run's start is read at 0.55, before J Kick.
    [Test]
    public void ASecondRunOfTheChakramsPartStartsWithNothingOfTheFirstLeft()
    {
        using var stay = new Stay(new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, HumanUntil = 60f }, MainTank);

        var first = stay.Play(until: 45f, Chakrams);
        var (firstRunsPresses, firstRunsFight) = (stay.Scenario.Presses!, stay.Scenario.Fight!);
        var second = stay.Play(until: 1f, Chakrams);
        firstRunsPresses.CatchUp();

        var nothing = new ChakramsSeen(Unseen: true, NisiHolders: 0, Carriers: 0, Chakrams: 0, Tornadoes: 0, Obstacles: 0);
        Assert.Multiple(() =>
        {
            Assert.That(first.AtTheStart, Is.EqualTo(nothing), "the first run's start");
            Assert.That(first.AtTheEnd, Is.EqualTo(nothing with { Unseen = false, NisiHolders = 8, Carriers = 2 }), "the first run at 45.0");
            Assert.That(second.AtTheStart, Is.EqualTo(nothing), "the second run's start");
            Assert.That(firstRunsPresses.Provokes, Has.Count.EqualTo(1), "the first run's listener heard nothing of the second");
            Assert.That(stay.Scenario.Presses, Is.Not.SameAs(firstRunsPresses));
            Assert.That(stay.Scenario.Fight, Is.Not.SameAs(firstRunsFight));
        });
    }

    // The Missile Command part played twice, the first run left at 14.3: the off tank's mine gone off and R1's still live,
    // the Ice Missile landed and its puddle settled, both sludges up, and M2, put in R1's sludge at 13.7, carrying its
    // statuses. Each run's start is read at 0.55, its tornado's first check from its piece.
    [Test]
    public void ASecondRunOfMissileCommandStartsWithNothingOfTheFirstLeft()
    {
        using var stay = new Stay(new Stage { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, HumanUntil = 60f }, MainTank);

        var first = stay.Play(until: 14.3f, Ground, p =>
        {
            if (p.Crossed(13.7f)) TeaP2BjccScenarioTests.Put(p, MeleeDpsB, Stage.PhysicalRangedsBait.X, Stage.PhysicalRangedsBait.Y);
        });
        var (firstRunsPresses, firstRunsFight) = (stay.Scenario.Presses!, stay.Scenario.Fight!);
        var second = stay.Play(until: 1f, Ground);
        firstRunsPresses.CatchUp();

        Assert.Multiple(() =>
        {
            Assert.That(first.AtTheEnd, Is.EqualTo(new GroundSeen(Mines: 2, MinesLive: 1, Sludge: 2, IceLanded: true, SmallIce: true, Gaol: false, Tornadoes: 1,
                SludgeStatuses: 1, Obstacles: 4)), "the first run at 14.3");
            Assert.That(second.AtTheStart, Is.EqualTo(new GroundSeen(Mines: 0, MinesLive: 0, Sludge: 0, IceLanded: false, SmallIce: false, Gaol: false, Tornadoes: 1,
                SludgeStatuses: 0, Obstacles: 1)), "the second run's start: its own tornado, round which alone the bots walk");
            Assert.That(stay.Scenario.Fight!.Tornadoes[0].FirstChecksAt, Is.EqualTo(2.39f).Within(0.001f), "its own checks, timed from its own wave");
            Assert.That(firstRunsPresses.Provokes, Has.Count.EqualTo(1), "the first run's listener heard nothing of the second");
            Assert.That(stay.Scenario.Fight, Is.Not.SameAs(firstRunsFight));
            Assert.That(stay.Scenario.Fight!.Enumerations, Is.Not.SameAs(firstRunsFight.Enumerations), "new stacks");
        });
    }

    // How many mines were laid and how many are live, how much sludge and ice stands, whether the gaol does, how many
    // tornadoes the piece raised, how many members carry the sludge's statuses and how many obstacles stand.
    private sealed record GroundSeen(int Mines, int MinesLive, int Sludge, bool IceLanded, bool SmallIce, bool Gaol, int Tornadoes, int SludgeStatuses, int Obstacles);

    private static GroundSeen Ground(TeaP2BjccScenario scenario, Game game)
    {
        var fight = scenario.Fight!;
        return new GroundSeen(fight.Mines.Laid.Count, fight.Mines.Laid.Count(mine => mine.WentOffAt is null), fight.Sludge.Standing.Count, fight.Ice.LandedOn is not null,
            fight.Ice.SmallStands, fight.Gaol.Enemy is { IsActive: true }, fight.Tornadoes.Count,
            game.World.Party.ActiveMembers().Count(member => member.HasStatus(P2StatusId.Sludge) || member.HasStatus(P2StatusId.Heavy)), game.World.Obstacles.All.Count);
    }

    // The scenario keeps one strat instance too, which has to forget a run's part as the next run starts. Here the LPDU
    // strat plays the Chakrams part twice in one stay, the player's seat driven as a bot as in the sunny day, on one seed.
    // The first run is left at 55.0: the pairs gone to their split spots, the stacks gone off, the tornado and its obstacle
    // up and the planner's walks given. The second starts with none of it, the members carrying no status of the first,
    // its own planner with no walk yet, and plays to the part's end as a first run does, every pair carrying one colour
    // at 53.9 and nobody dying.
    [Test]
    public void TheStratPlaysASecondRunOfTheChakramsPartAsItPlaysAFirst()
    {
        const int seed = 7;
        using var stay = new Stay(new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams }, MeleeDpsA, botDriven: true);
        var strat = (TeaP2BjccLpduAi)stay.Scenario.AiStrats[TeaP2BjccHuman.LpduStrat];

        var first = stay.PlayTheStrat(seed, until: 55f, _ => { });
        var firstRunsPlanner = strat.Traffic;
        var firstAtItsEnd = StratSeen(stay.Scenario, stay.Game);
        StratsSeen? secondAtItsStart = null;
        ContactTraffic? secondRunsPlanner = null;
        var unshared = new List<string>();
        var second = stay.PlayTheStrat(seed, until: null, p =>
        {
            if (p.Crossed(0.55f))
            {
                secondAtItsStart = StratSeen(stay.Scenario, stay.Game);
                secondRunsPlanner = strat.Traffic;
            }
            if (p.Crossed(53.9f)) unshared.AddRange(PairsNotSharing(stay.Scenario, stay.Game));
        });

        Assert.Multiple(() =>
        {
            Assert.That(first.Deaths, Is.Empty, "the first run");
            Assert.That((firstAtItsEnd.Statuses > 0, firstAtItsEnd.Tornadoes, firstAtItsEnd.Obstacles, firstAtItsEnd.PlannersWalks), Is.EqualTo((true, 1, 1, true)),
                $"the first run at 55.0: {firstAtItsEnd}");
            Assert.That(secondAtItsStart, Is.EqualTo(new StratsSeen(Statuses: 0, Chakrams: 0, Tornadoes: 0, Obstacles: 0, PlannersWalks: false)), "the second run's start");
            Assert.That(secondRunsPlanner, Is.Not.Null.And.Not.SameAs(firstRunsPlanner), "its own planner");
            Assert.That(second.Status, Is.EqualTo(SessionStatus.Succeeded), $"the second run: {string.Join("; ", second.Deaths)}");
            Assert.That(second.Deaths, Is.Empty, "the second run");
            Assert.That(unshared, Is.Empty, "pairs carrying no one colour at 53.9");
        });
    }

    // The Verdict part played twice in one stay, under godmode, so that what the first run leaves kills nobody. It is left
    // at 14.9, Brute Justice held after the cone, which left Fire Resistance Down II on the main tank and burnt the
    // tornado, still standing; or at 40.0 with the shield left standing, Cruise Chaser stood facing south at 1.6 with the
    // off tank south of him, so that he gained Damage Up and Whirlwind's wipe was reported, the third tornado checking,
    // and the third water and lightning on their next carriers. The second run's start, read at 0.55, is the first's.
    [TestCase(14.9f, false)]
    [TestCase(40f, true)]
    public void ASecondRunOfTheVerdictPartStartsWithNothingOfTheFirstLeft(float leftAt, bool shieldLeftStanding)
    {
        using var stay = new Stay(new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, HumanUntil = 80f }, MainTank, godMode: true);
        Action<ScenarioProbe>? noDrag = shieldLeftStanding
            ? p =>
            {
                if (!p.Crossed(1.6f)) return;
                Stage.Fight(p).Stand(TeaP2Boss.CruiseChaser, new Placement(new Vector3(Stage.CruiseChaserDraggedTo.X, 0f, Stage.CruiseChaserDraggedTo.Y), 0f));
                TeaP2BjccScenarioTests.Put(p, OffTank, Stage.CruiseChaserDraggedTo.X, Stage.CruiseChaserDraggedTo.Y + 5.8f);
            }
            : null;

        var first = stay.Play(until: leftAt, VerdictSeen, noDrag);
        var (firstRunsPresses, firstRunsFight) = (stay.Scenario.Presses!, stay.Scenario.Fight!);
        var whirlwindsWipe = stay.Chat.Count(line => line.Contains(TeaP2PlasmaShield.ThePlasmaShieldStood));
        var second = stay.Play(until: 1f, VerdictSeen);
        firstRunsPresses.CatchUp();

        Assert.Multiple(() =>
        {
            Assert.That(first.AtTheEnd, shieldLeftStanding
                ? Is.EqualTo(first.AtTheStart with { Judged = 8, TornadoesStanding = 1, Shield = true, DamageUp = true })
                : Is.EqualTo(first.AtTheStart with { Judged = 8, FireResistanceDown = 1, Burnt = true, TornadoesStanding = 1, Shield = true, BruteJusticeHeld = true }),
                $"the first run at {leftAt}");
            if (shieldLeftStanding) Assert.That(whirlwindsWipe, Is.EqualTo(8), "Whirlwind's wipe reported once for each");
            Assert.That(second.AtTheStart, Is.EqualTo(first.AtTheStart), "the second run's start");
            Assert.That(second.AtTheStart with { Carriers = 0, Gaols = 0 }, Is.EqualTo(new VerdictsSeen(0, 0, false, 0, false, false, false, 0, 0)),
                "nothing judged, burnt or standing");
            Assert.That(second.AtTheStart.Gaols, Is.EqualTo(1), "its own gaol, and none of the first run's");
            Assert.That(stay.Scenario.Fight, Is.Not.SameAs(firstRunsFight));
            Assert.That(stay.Scenario.Fight!.BruteJusticesCone, Is.Not.SameAs(firstRunsFight.BruteJusticesCone), "a cone of its own");
            Assert.That(stay.Scenario.Presses, Is.Not.SameAs(firstRunsPresses));
        });
    }

    // How many members carry a Final Judgment with its Penalty III, and Fire Resistance Down II; whether a burnt tornado
    // still stands, and how many stand; whether a Plasma Shield stands; Damage Up on Cruise Chaser; Brute Justice held;
    // how many carry a compressed debuff; and how many Gelid Gaols stand in the world.
    private sealed record VerdictsSeen(int Judged, int FireResistanceDown, bool Burnt, int TornadoesStanding, bool Shield, bool DamageUp, bool BruteJusticeHeld,
        int Carriers, int Gaols);

    private static VerdictsSeen VerdictSeen(TeaP2BjccScenario scenario, Game game)
    {
        var fight = scenario.Fight!;
        var members = game.World.Party.ActiveMembers().ToList();
        return new VerdictsSeen(
            members.Count(member => Enum.GetValues<TeaP2NisiColour>().Any(colour => member.HasStatus(TeaP2Nisi.JudgmentStatusOf(colour)))
                                    && member.HasStatus(P2StatusId.FinalJudgmentPenaltyIII)),
            members.Count(member => member.HasStatus(P2StatusId.FireResistanceDownII)),
            fight.Tornadoes.Any(tornado => tornado.Frozen && !tornado.Gone),
            fight.Tornadoes.Count(tornado => !tornado.Gone),
            game.World.Children.OfType<SimEnemy>().Any(enemy => enemy.IsActive && enemy.IsAlive() && enemy.BNpcBaseId == P2BNpcBaseId.PlasmaShield),
            fight.CruiseChaser.Enemy!.HasStatus(P2StatusId.DamageUp),
            fight.BruteJustice.Enemy!.AnimationLock,
            members.Count(member => member.HasStatus(P2StatusId.CompressedWater) || member.HasStatus(P2StatusId.CompressedLightning)),
            game.World.Children.OfType<SimEnemy>().Count(enemy => enemy.IsActive && enemy.BNpcBaseId == P2BNpcBaseId.GelidGaol));
    }

    // How many members carry a Final Decree Nisi, a compressed debuff or a Resistance Down; how many chakrams, tornadoes
    // and obstacles stand; and whether the strat's planner has given a walk.
    private sealed record StratsSeen(int Statuses, int Chakrams, int Tornadoes, int Obstacles, bool PlannersWalks);

    private static readonly ushort[] TheChakramsPartsStatuses =
    [
        P2StatusId.FinalDecreeNisiAlpha, P2StatusId.FinalDecreeNisiBeta, P2StatusId.FinalDecreeNisiGamma, P2StatusId.FinalDecreeNisiDelta,
        P2StatusId.CompressedWater, P2StatusId.CompressedLightning, P2StatusId.WaterResistanceDown, P2StatusId.LightningResistanceDown,
    ];

    private static StratsSeen StratSeen(TeaP2BjccScenario scenario, Game game)
    {
        var fight = scenario.Fight!;
        var strat = (TeaP2BjccLpduAi)scenario.AiStrats[TeaP2BjccHuman.LpduStrat];
        return new StratsSeen(
            game.World.Party.ActiveMembers().Count(member => TheChakramsPartsStatuses.Any(member.HasStatus)),
            game.World.Children.OfType<SimEnemy>().Count(enemy => enemy.IsActive && enemy.BNpcBaseId == P2BNpcBaseId.SteamChakram),
            fight.Tornadoes.Count(tornado => !tornado.Gone),
            game.World.Obstacles.All.Count,
            strat.Traffic is { } traffic && traffic.Moves.Count > 0);
    }

    private static IEnumerable<string> PairsNotSharing(TeaP2BjccScenario scenario, Game game)
    {
        var (fight, party) = (scenario.Fight!, game.World.Party);
        foreach (var dealer in TeaP2BjccPlan.DamageDealers)
        {
            var partner = TeaP2BjccPlan.PassPartner(dealer);
            if (party.Get(dealer) is not { } a || party.Get(partner) is not { } b || fight.Nisi.Held(a) is not { } colour || fight.Nisi.Held(b) != colour)
                yield return $"{dealer} and {partner}";
        }
    }

    // Both bosses unseen and off the enemy list; how many carry a Nisi and a compressed debuff, and how many chakrams,
    // tornadoes and obstacles stand.
    private sealed record ChakramsSeen(bool Unseen, int NisiHolders, int Carriers, int Chakrams, int Tornadoes, int Obstacles);

    private static ChakramsSeen Chakrams(TeaP2BjccScenario scenario, Game game)
    {
        var fight = scenario.Fight!;
        return new ChakramsSeen(
            new[] { fight.BruteJustice.Enemy!, fight.CruiseChaser.Enemy! }.All(boss => !boss.Targetable && !boss.InEnemyList),
            Enum.GetValues<TeaP2NisiColour>().Sum(colour => fight.Nisi.Holders(colour).Count),
            Enum.GetValues<TeaP2Element>().Count(element => fight.Compressed.Carrier(element) is not null),
            game.World.Children.OfType<SimEnemy>().Count(enemy => enemy.IsActive && enemy.BNpcBaseId == P2BNpcBaseId.SteamChakram),
            fight.Tornadoes.Count,
            game.World.Obstacles.All.Count);
    }

    // The bosses and helpers standing in the world, Brute Justice held, landed and fallen, and the human's Provokes the
    // run's listener has reported.
    private sealed record Seen(int Bosses, int Helpers, bool Held, bool Landed, bool Fallen, int Provokes);

    // One fake game and one zone-in, as ScenarioRun sets a run up, with the player a human from the first frame, or, with
    // `botDriven`, driven as a bot as a sunny day drives it.
    private sealed class Stay : IDisposable
    {
        private const float ProvokeAt = 0.3f;
        private const float ReadTheStartAt = 0.55f;
        private const float NoRunOfThePartLastsLongerThan = 120f;

        private readonly Stage stage;
        private readonly PartyRole seat;
        private readonly bool botDriven;
        private readonly FakeGame fake;
        private readonly TraceLog log;
        private readonly ChatLog chat;
        private readonly Game game;
        private int runs;

        public TeaP2BjccScenario Scenario { get; }

        public Game Game => game;

        public IReadOnlyList<string> Chat => chat.Lines;

        public Stay(Stage stage, PartyRole seat, bool botDriven = false, bool godMode = false)
        {
            this.stage = stage;
            this.seat = seat;
            this.botDriven = botDriven;
            DebugBotControl.Enabled = botDriven;
            fake = FakeGame.Install();
            fake.BattleCharas.Player.ClassJob = PartyPresets.Standard[(int)seat].ClassJob;
            Game? starting = null;
            log = TraceLog.Create(() => starting?.World.Events.Elapsed ?? 0f);
            fake.Timeline.Clock = () => starting?.World.Events.Elapsed ?? 0f;
            fake.Timeline.Source = () => log.LastFired;
            DalamudServices.Install(nameof(Plugin.Log), log);
            DalamudServices.Install(nameof(Plugin.Config), new Configuration());
            chat = ChatLog.Create();
            DalamudServices.Install(nameof(Plugin.ChatGui), chat);
            game = starting = new Game { GodMode = godMode };
            DalamudServices.Install(nameof(Plugin.Game), game);
            Scenario = game.Catalog.Scenarios.OfType<TeaP2BjccScenario>().SingleOrDefault() ?? new TeaP2BjccScenario();
            stage.Pin((TeaP2BjccStateOverrides)Scenario.SettingsOverrides);
            game.ZoneIn(Scenario.Phase.Zone, SessionMode.Local);
        }

        // Starts the scenario, over the run before it if that is still going, and plays it until `until`.
        public (Seen AtTheStart, Vector2 BruteJusticeAtTheStart, Seen AtTheEnd) Play(float until)
        {
            Vector2? bruteJustice = null;
            var (atTheStart, atTheEnd) = Play(until, (_, _) =>
            {
                var at = Scenario.Fight!.BruteJustice.Position();
                bruteJustice ??= new Vector2(at.X, at.Z);
                return See();
            });
            return (atTheStart, bruteJustice ?? Vector2.Zero, atTheEnd);
        }

        // The same, read by `read` at the start and at `until`, `everyFrame` called after the stage has moved its seats.
        public (T AtTheStart, T AtTheEnd) Play<T>(float until, Func<TeaP2BjccScenario, Game, T> read, Action<ScenarioProbe>? everyFrame = null)
        {
            game.StartScenario(new RunScenarioParams(Scenario, new LocalPartyProvider { RoleOverride = seat }, Stage.NoStrat, 0, ++runs));
            fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
            Assert.That(game.Status, Is.EqualTo(SessionStatus.Running), $"run {runs} started");

            T atTheStart = default!;
            var probe = new ScenarioProbe(game, fake, log, chat, () => []);
            while (probe.Time < until)
            {
                Assert.That(game.Status, game.GodMode ? Is.AnyOf(SessionStatus.Running, SessionStatus.RunningWithMistake) : Is.EqualTo(SessionStatus.Running),
                    $"run {runs} at {probe.Time:F2}: {string.Join("; ", log.Warnings)}");
                fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
                stage.Follow(probe);
                everyFrame?.Invoke(probe);
                if (probe.Crossed(ProvokeAt))
                    fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, TeaP1Constants.P1PlayerActionId.Provoke,
                        (ulong)Scenario.Fight!.BruteJustice.Enemy!.GameObjectId));
                if (probe.Crossed(ReadTheStartAt)) atTheStart = read(Scenario, game);
                probe.EndFrame();
            }
            return (atTheStart, read(Scenario, game));
        }

        // Starts the scenario on the LPDU strat, over the run before it if that is still going, on `seed`, and plays it
        // until `until`, or with none until the run has ended; `see` is called every frame. The run's status at the end
        // and its deaths.
        public (SessionStatus Status, IReadOnlyList<string> Deaths) PlayTheStrat(int seed, float? until, Action<ScenarioProbe> see)
        {
            var deaths = new List<string>();
            void Killed(PartyRole role, string cause, uint? actionId, ushort? statusId) => deaths.Add($"{role} at {game.World.Events.Elapsed:F2}: {cause}");
            game.PartyMemberKilled += Killed;
            try
            {
                runs++;
                game.StartScenario(new RunScenarioParams(Scenario, new LocalPartyProvider { RoleOverride = seat }, TeaP2BjccHuman.LpduStrat, 0, seed));
                fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
                Assert.That(game.Status, Is.EqualTo(SessionStatus.Running), $"run {runs} started");
                var probe = new ScenarioProbe(game, fake, log, chat, () => []);
                while (game.Status is SessionStatus.Running && (until is null || probe.Time < until) && probe.Time < NoRunOfThePartLastsLongerThan)
                {
                    fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
                    see(probe);
                    probe.EndFrame();
                }
                return (game.Status, deaths);
            }
            finally
            {
                game.PartyMemberKilled -= Killed;
            }
        }

        private Seen See()
        {
            var fight = Scenario.Fight!;
            var enemies = game.World.Children.OfType<SimEnemy>().Where(enemy => enemy.IsActive).ToList();
            return new Seen(
                enemies.Count(enemy => enemy.BNpcBaseId is P2BNpcBaseId.BruteJustice or P2BNpcBaseId.CruiseChaser),
                enemies.Count(enemy => enemy.BNpcBaseId == P2BNpcBaseId.Helper),
                fight.BruteJustice.KeepsItsFacing, fight.BruteJusticeLandedOn is not null, fight.Fallen,
                Scenario.Presses!.Provokes.Count(provoke => provoke.ByHuman));
        }

        public void Dispose()
        {
            if (botDriven) DebugBotControl.Enabled = false;
            game.Dispose();
        }
    }
}
