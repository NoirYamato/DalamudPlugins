using MitCue.Core;
using MitCue.Core.Actions;
using MitCue.Core.Events;
using MitCue.Core.Plans;
using MitCue.Core.Reminders;
using MitCue.Core.Timelines;
using MitCue.PluginTests.Support;
using MitCue.Runtime;

namespace MitCue.PluginTests;

/// <summary>"Automatically execute actions": which calls MitCue uses for the player, when, on whom, and how often.</summary>
public class AutoExecutorTests
{
    private const double Pull = 1000;
    private const uint Asylum = 3569;
    private const uint Aquaveil = 25861;
    private const uint Liturgy = 25862;
    private const uint LiturgySecondPress = 28509;
    private const uint DivineCaress = 37011;
    private const uint AetherialShift = 37008;
    private const uint Rescue = 7571;
    private const uint HealingWind = 206;
    private const uint LucidDreaming = 7562;
    private const uint Adloquium = 185;
    private const uint Succor = 186;
    private const uint Concitation = 37013;
    private const uint Seraphism = 37014;
    private const uint Manifestation = 37015;
    private const uint Reprisal = 7535;
    private const uint Provoke = 7533;
    private const uint Shirk = 7537;

    private const ulong Me = 1;
    private const ulong TankTheBossHits = 2;
    private const ulong OtherTank = 3;
    private const ulong TargetedPartyMember = 4;
    private const ulong Boss = 100;

    private static readonly FakeCatalog Actions = new(
    [
        WhmAction(Kit.Temperance, "Temperance", ActionKind.PartyMit, ActionTarget.Party),
        WhmAction(Kit.PlenaryIndulgence, "Plenary Indulgence", ActionKind.PartyMit, ActionTarget.Party),
        WhmAction(Kit.DivineBenison, "Divine Benison", ActionKind.Shield, ActionTarget.Single),
        WhmAction(Aquaveil, "Aquaveil", ActionKind.TankMit, ActionTarget.Single),
        WhmAction(Asylum, "Asylum", ActionKind.Regen, ActionTarget.Ground),
        WhmAction(Liturgy, "Liturgy of the Bell", ActionKind.Heal, ActionTarget.Ground),
        new ActionInfo { Id = DivineCaress, Name = "Divine Caress", Jobs = [Job.WHM], Level = 100, Kind = ActionKind.Shield, Target = ActionTarget.Party, FollowUpOf = Kit.Temperance },
        WhmAction(AetherialShift, "Aetherial Shift", ActionKind.Movement, ActionTarget.Self),
        WhmAction(Rescue, "Rescue", ActionKind.Other, ActionTarget.Single),
        WhmAction(HealingWind, "Healing Wind", ActionKind.LimitBreak, ActionTarget.Party),
        WhmAction(LucidDreaming, "Lucid Dreaming", ActionKind.Other, ActionTarget.Self),
        new ActionInfo { Id = Adloquium, Name = "Adloquium", Jobs = [Job.SCH], Level = 30, Kind = ActionKind.Shield, Target = ActionTarget.Single, IsGcd = true },
        new ActionInfo { Id = Succor, Name = "Succor", Jobs = [Job.SCH], Level = 35, Kind = ActionKind.Shield, Target = ActionTarget.Party, IsGcd = true, ReplacedBy = Concitation, ReplacedAtLevel = 96 },
        new ActionInfo { Id = Concitation, Name = "Concitation", Jobs = [Job.SCH], Level = 96, Kind = ActionKind.Shield, Target = ActionTarget.Party, IsGcd = true, UpgradeOf = Succor },
        new ActionInfo { Id = Seraphism, Name = "Seraphism", Jobs = [Job.SCH], Level = 100, Kind = ActionKind.Buff, Target = ActionTarget.Party },
        new ActionInfo { Id = Manifestation, Name = "Manifestation", Jobs = [Job.SCH], Level = 100, Kind = ActionKind.Shield, Target = ActionTarget.Single, IsGcd = true, FollowUpOf = Seraphism },
        new ActionInfo { Id = Reprisal, Name = "Reprisal", Jobs = [Job.WAR], Level = 22, Kind = ActionKind.PartyMit, Target = ActionTarget.Enemy },
    ]);

    [Fact]
    public void UsesTheCallOnTheFrameItTurnsNowAndOnlyOnce()
    {
        var (session, driver) = Pulled(Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance"));
        var game = new FakeGame();
        var executor = new AutoExecutor();
        var reminder = Assert.Single(session.Scheduler.All);

        double? dueAt = null;
        var uses = new List<(double Clock, AutoUse Use)>();
        Run(driver, Pull + 28, () =>
        {
            if (reminder.State == ReminderState.Due)
                dueAt ??= driver.Clock;
            if (executor.Update(session, driver.Clock, Job.WHM, game, Actions) is { } use)
                uses.Add((driver.Clock, use));
        });

        var (clock, used) = Assert.Single(uses);
        Assert.Equal(dueAt, clock);
        Assert.Equal(Kit.Temperance, used.ActionId);
        Assert.Equal(AutoTarget.Self, used.Target);
        Assert.True(used.Accepted);
        Assert.Equal((Kit.Temperance, AutoTarget.Self, Me), Assert.Single(game.Uses));
        Assert.Equal(1, executor.Recent.Count);
    }

    [Fact]
    public void TheUsedCallTurnsDoneLikeAPressAndTheNowCueStillShows()
    {
        var (session, driver) = Pulled(Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance"));
        var game = new FakeGame();
        var executor = new AutoExecutor();
        var reminder = Assert.Single(session.Scheduler.All);

        // The game reports the use the way the ActionEffect hook does, one frame later.
        AutoUse? used = null;
        Run(driver, Pull + 28, () =>
        {
            if (used != null && reminder.State == ReminderState.Due)
                session.OnOwnUse(Kit.Temperance, driver.Clock);
            used ??= executor.Update(session, driver.Clock, Job.WHM, game, Actions);
        });

        Assert.NotNull(used);
        Assert.Equal(ReminderState.Done, reminder.State);
        Assert.Single(driver.Due); // the NOW cue (and its sound) came as without the setting
        Assert.Single(game.Uses);
    }

    [Fact]
    public void NeverUsesAnythingInAPreview()
    {
        var engine = new ScriptedSyncEngine();
        var own = new[] { Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance") };
        var session = new EncounterSession(new SessionSetup
        {
            Fight = Kit.Fight(),
            Timeline = Kit.EmptyTimeline,
            Plan = Kit.Plan(own),
            Me = new PlayerContext(Job.WHM, 90),
            OwnEntries = own,
            Actions = Actions,
            Options = new ReminderOptions(),
            SyncOptions = SyncMatchOptions.Default,
            Engine = (_, _) => engine,
            IsPreview = true,
        });
        var driver = new SessionDriver(session, Pull);
        driver.CombatEdge(true);
        var game = new FakeGame();
        var executor = new AutoExecutor();

        Run(driver, Pull + 28, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));

        Assert.Single(driver.Due);
        Assert.Empty(game.Uses);
    }

    [Fact]
    public void WaitsUntilThePlayerCanActAndTheGameWouldTakeTheAction()
    {
        var (session, driver) = Pulled(Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance"));
        var game = new FakeGame { CanActNow = false };
        var executor = new AutoExecutor();
        var reminder = Assert.Single(session.Scheduler.All);

        Run(driver, Pull + 24.5, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));
        Assert.Equal(ReminderState.Due, reminder.State);
        Assert.Empty(game.Uses); // casting, animation lock or a queued action

        game.CanActNow = true;
        game.Usable = (_, _) => false; // on cooldown, out of range, no Lily
        Run(driver, Pull + 25.5, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));
        Assert.Empty(game.Uses);

        game.Usable = (_, _) => true;
        Run(driver, Pull + 25.7, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));
        Assert.Single(game.Uses);
    }

    [Fact]
    public void AUseTheGameRefusedIsTriedAgainAfterASecondAtMostThreeTimes()
    {
        var (session, driver) = Pulled(Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance"));
        var game = new FakeGame { Accepts = false };
        var executor = new AutoExecutor();
        var clocks = new List<double>();

        Run(driver, Pull + 29.5, () =>
        {
            if (executor.Update(session, driver.Clock, Job.WHM, game, Actions) is { Accepted: false })
                clocks.Add(driver.Clock);
        });

        Assert.Equal(AutoExecutor.MaxTries, clocks.Count);
        for (var i = 1; i < clocks.Count; i++)
            Assert.InRange(clocks[i] - clocks[i - 1], AutoExecutor.RetryAfter - 1e-6, AutoExecutor.RetryAfter + 0.1 + 1e-6);
        Assert.Equal(AutoExecutor.MaxTries, executor.Recent.Count);
        Assert.False(executor.Recent[0].Accepted);
    }

    [Fact]
    public void TwoCallsDueTogetherAreUsedAnAnimationLockApart()
    {
        var (session, driver) = Pulled(
            Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance"),
            Kit.Entry("p1.raid", -5, Kit.PlenaryIndulgence, "Plenary Indulgence"));
        var game = new FakeGame();
        var executor = new AutoExecutor();
        var uses = new List<(double Clock, uint Action)>();

        Run(driver, Pull + 28, () =>
        {
            if (executor.Update(session, driver.Clock, Job.WHM, game, Actions) is { } use)
                uses.Add((driver.Clock, use.ActionId));
        });

        Assert.Equal(new[] { Kit.Temperance, Kit.PlenaryIndulgence }, uses.Select(u => u.Action));
        Assert.True(uses[1].Clock - uses[0].Clock >= AutoExecutor.MinInterval - 1e-6);
    }

    [Fact]
    public void SingleTargetCallsGoWhereTheCallSays()
    {
        var tank = Kit.Entry("p1.raid", -5, Kit.DivineBenison, "Divine Benison");
        tank.Target = "Tank";
        var coTank = Kit.Entry("p1.raid", -5, Aquaveil, "Aquaveil");
        coTank.Target = "Co-Tank";
        var unnamed = Kit.Entry("p1.raid2", -5, Kit.DivineBenison, "Divine Benison");
        var asylum = Kit.Entry("p1.raid2", -5, Asylum, "Asylum");
        var (session, driver) = Pulled(tank, coTank, unnamed, asylum);
        var game = new FakeGame();
        game.Targets[AutoTarget.PartyTarget] = TargetedPartyMember;
        var executor = new AutoExecutor();

        Run(driver, Pull + 58, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));

        var expected = new (uint Action, AutoTarget Target, ulong TargetId)[]
        {
            (Kit.DivineBenison, AutoTarget.MainTank, TankTheBossHits),
            (Aquaveil, AutoTarget.OffTank, OtherTank),
            (Kit.DivineBenison, AutoTarget.PartyTarget, TargetedPartyMember),
            (Asylum, AutoTarget.Ground, Me),
        };
        Assert.Equal(expected, game.Uses);
    }

    [Fact]
    public void ACallOnSomeoneMitCueCannotFindStaysThePlayers()
    {
        var r1 = Kit.Entry("p1.raid", -5, Kit.DivineBenison, "Divine Benison");
        r1.Target = "R1";
        var tank = Kit.Entry("p1.raid2", -5, Aquaveil, "Aquaveil");
        tank.Target = "MT";
        var (session, driver) = Pulled(r1, tank);
        var game = new FakeGame();
        game.Targets[AutoTarget.MainTank] = null; // the boss is attacking no tank of the party
        var executor = new AutoExecutor();

        Run(driver, Pull + 58, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));

        Assert.Empty(game.Uses);
        Assert.Equal(2, driver.Due.Count); // both still turned NOW for the player
    }

    [Fact]
    public void NeverUsesLimitBreaksMovementOrActionsOnOtherPlayers()
    {
        var (session, driver) = Pulled(
            Kit.Entry("p1.raid", -5, HealingWind, "Healing Wind"),
            Kit.Entry("p1.raid", -4, AetherialShift, "Aetherial Shift"),
            Kit.Entry("p1.raid", -3, Rescue, "Rescue"),
            Kit.Entry("p1.raid2", -5, LucidDreaming, "Lucid Dreaming"));
        var game = new FakeGame();
        var executor = new AutoExecutor();

        Run(driver, Pull + 58, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));

        Assert.Equal(new[] { LucidDreaming }, game.Uses.Select(u => u.Action));
        Assert.False(AutoExecutor.MayUse(Actions.Get(HealingWind)!));
        Assert.False(AutoExecutor.MayUse(Actions.Get(AetherialShift)!));
        Assert.False(AutoExecutor.MayUse(Actions.Get(Rescue)!));
        Assert.False(AutoExecutor.MayUse(new ActionInfo { Id = 1, Name = "Unknown target" }));
    }

    [Fact]
    public void LeavesOptionalCallsNotesAndActionsMitCueDoesNotKnow()
    {
        var optional = Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance");
        optional.Optional = true;
        var note = new PlanEntry { Id = "note", Mechanic = "p1.raid", Offset = -4, Who = new WhoSpec { Job = Job.WHM }, Do = [PlanItem.ForNote("Stack middle")] };
        var unknown = Kit.Entry("p1.raid2", -5, 99999, "Something new");
        var (session, driver) = Pulled(optional, note, unknown);
        var game = new FakeGame();
        var executor = new AutoExecutor();

        Run(driver, Pull + 58, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));

        Assert.Empty(game.Uses);
    }

    [Fact]
    public void ASequenceStepWaitsForTheStepBeforeIt()
    {
        var entry = Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance");
        entry.Do.Add(PlanItem.ForAction(Kit.PlenaryIndulgence, "Plenary Indulgence"));
        entry.Seq = true;
        var (session, driver) = Pulled(entry);
        var game = new FakeGame();
        var executor = new AutoExecutor();
        var first = session.Scheduler.All.Single(r => r.ItemIndex == 0);
        var uses = new List<(double Clock, uint Action)>();

        // The first step's use is only seen 2 s later: the second waits for it, not just for the animation lock.
        Run(driver, Pull + 29, () =>
        {
            if (uses.Count == 1 && driver.Clock - uses[0].Clock >= 2 && first.State == ReminderState.Due)
                session.OnOwnUse(Kit.Temperance, driver.Clock);
            if (executor.Update(session, driver.Clock, Job.WHM, game, Actions) is { } use)
                uses.Add((driver.Clock, use.ActionId));
        });

        Assert.Equal(new[] { Kit.Temperance, Kit.PlenaryIndulgence }, uses.Select(u => u.Action));
        Assert.True(uses[1].Clock - uses[0].Clock >= 2 - 1e-6);
    }

    [Fact]
    public void AnEitherOrCallUsesTheFirstOptionTheGameTakes()
    {
        var entry = new PlanEntry
        {
            Id = "either",
            Mechanic = "p1.raid",
            Offset = -5,
            Who = new WhoSpec { Job = Job.WHM },
            Do = [PlanItem.AnyOf([PlanItem.ForAction(Kit.Temperance, "Temperance"), PlanItem.ForAction(Kit.PlenaryIndulgence, "Plenary Indulgence")])],
        };
        var (session, driver) = Pulled(entry);
        var game = new FakeGame { Usable = (id, _) => id != Kit.Temperance };
        var executor = new AutoExecutor();

        Run(driver, Pull + 28, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));

        Assert.Equal(new[] { Kit.PlenaryIndulgence }, game.Uses.Select(u => u.Action));
    }

    [Fact]
    public void AButtonThatNowFiresTheCallsOwnSecondPressIsLeftAlone()
    {
        // Liturgy of the Bell already placed: its button detonates a stack; Temperance used earlier: it is Divine Caress.
        var (session, driver) = Pulled(
            Kit.Entry("p1.raid", -5, Liturgy, "Liturgy of the Bell"),
            Kit.Entry("p1.raid2", -5, Kit.Temperance, "Temperance"));
        var game = new FakeGame();
        game.Adjusted[Liturgy] = LiturgySecondPress;
        game.Adjusted[Kit.Temperance] = DivineCaress;
        var executor = new AutoExecutor();

        Run(driver, Pull + 58, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));

        Assert.Empty(game.Uses);
    }

    [Fact]
    public void PressesPlannedAcceptsUpgradesAndFormsOtherActionsGaveTheButton()
    {
        Assert.True(AutoExecutor.PressesPlanned(Actions, Succor, Succor));
        Assert.True(AutoExecutor.PressesPlanned(Actions, Succor, Concitation)); // level 96+
        Assert.True(AutoExecutor.PressesPlanned(Actions, Concitation, Succor)); // synced below 96
        Assert.True(AutoExecutor.PressesPlanned(Actions, Adloquium, Manifestation)); // in Seraphism
        Assert.False(AutoExecutor.PressesPlanned(Actions, Kit.Temperance, DivineCaress));
        Assert.False(AutoExecutor.PressesPlanned(Actions, Liturgy, LiturgySecondPress));
        Assert.False(AutoExecutor.PressesPlanned(Actions, Kit.Temperance, Kit.PlenaryIndulgence));
        Assert.False(AutoExecutor.PressesPlanned(Actions, Kit.Temperance, 0));
    }

    [Fact]
    public void AnOffGcdActionWaitsForTheGcdThatIsAboutToComeBack()
    {
        var (session, driver) = Pulled(Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance"));
        var game = new FakeGame { GcdRemaining = 0.3 };
        var executor = new AutoExecutor();
        var reminder = Assert.Single(session.Scheduler.All);

        Run(driver, Pull + 25, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));
        Assert.Equal(ReminderState.Due, reminder.State);
        Assert.Empty(game.Uses);

        game.GcdRemaining = 1.8; // the next GCD went off: weave now
        Run(driver, Pull + 25.1, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));
        Assert.Single(game.Uses);
    }

    [Fact]
    public void AnOffGcdActionStopsWaitingForTheGcdWhenItsCallIsEnding()
    {
        var (session, driver) = Pulled(Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance"));
        var game = new FakeGame { GcdRemaining = 0.3 };
        var executor = new AutoExecutor();
        var reminder = Assert.Single(session.Scheduler.All);
        double? usedAt = null;

        Run(driver, Pull + 31, () =>
        {
            if (executor.Update(session, driver.Clock, Job.WHM, game, Actions) != null)
                usedAt ??= driver.Clock;
        });

        Assert.NotNull(usedAt);
        Assert.InRange(reminder.Latest - (usedAt.Value - Pull), 0, AutoExecutor.WeaveWindow + AutoExecutor.MinInterval + 0.1);
    }

    [Fact]
    public void OnlyThePlayersJobsActionsAreUsed()
    {
        var (session, driver) = Pulled(
            Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance"),
            Kit.Entry("p1.raid2", -5, Reprisal, "Reprisal"));
        var game = new FakeGame();
        var executor = new AutoExecutor();

        // Another job than the session's (a job change waiting for the pull to end) uses nothing; a WHM never Reprisal.
        Run(driver, Pull + 28, () => executor.Update(session, driver.Clock, Job.SCH, game, Actions));
        Assert.Empty(game.Uses);
        Run(driver, Pull + 58, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));
        Assert.Equal(new[] { Kit.Temperance }, game.Uses.Select(u => u.Action));
    }

    [Fact]
    public void AWipeLetsTheNextPullUseTheCallAgain()
    {
        var (session, driver) = Pulled(Kit.Entry("p1.raid", -5, Kit.Temperance, "Temperance"));
        var game = new FakeGame { Accepts = true };
        var executor = new AutoExecutor();

        Run(driver, Pull + 28, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));
        Assert.Single(game.Uses);

        driver.Event(new DutyReset(driver.Clock, DutyResetKind.Wipe));
        driver.CombatEdge(false);
        Run(driver, Pull + 60, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));
        driver.CombatEdge(true);
        var second = driver.Clock;
        Run(driver, second + 28, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));

        Assert.Equal(2, game.Uses.Count);
    }

    [Fact]
    public void AHealersCallThatNamesNoOneNeedsAPartyMemberTargeted()
    {
        // NoirMit's P6 Divine Benisons name no one: MitCue never puts them on the White Mage by default.
        var (session, driver) = Pulled(Kit.Entry("p1.raid", -5, Kit.DivineBenison, "Divine Benison"));
        var game = new FakeGame();
        var executor = new AutoExecutor();

        Run(driver, Pull + 25, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));
        Assert.Empty(game.Uses);

        game.Targets[AutoTarget.PartyTarget] = TargetedPartyMember;
        Run(driver, Pull + 25.2, () => executor.Update(session, driver.Clock, Job.WHM, game, Actions));
        Assert.Equal((Kit.DivineBenison, AutoTarget.PartyTarget, TargetedPartyMember), Assert.Single(game.Uses));
    }

    [Fact]
    public void ACallThatNamesNoOneGoesWhereTheButtonWouldForTanksAndSpreadAdloquium()
    {
        var blackestNight = new PlanEntry { Id = "tbn", Mechanic = "p1.raid", Do = [PlanItem.ForAction(7393, "The Blackest Night")] };
        var spreadlo = new PlanEntry
        {
            Id = "spreadlo",
            Mechanic = "p1.raid",
            Seq = true,
            Do = [PlanItem.ForAction(Adloquium, "Adloquium"), PlanItem.ForAction(AutoTargets.DeploymentTactics, "Deployment Tactics")],
        };
        var excogitation = new PlanEntry { Id = "excog", Mechanic = "p1.raid", Do = [PlanItem.ForAction(7434, "Excogitation")] };
        var onTheOt = new PlanEntry { Id = "ot", Mechanic = "p1.raid", Target = "OT", Do = [PlanItem.ForAction(7434, "Excogitation")] };
        var succor = new PlanEntry { Id = "succor", Mechanic = "p1.raid", Target = "R1", Do = [PlanItem.ForAction(Succor, "Succor")] };

        Assert.Equal(AutoTarget.FriendlyOrSelf, AutoTargets.ForCall(ActionTarget.Single, blackestNight, Job.DRK));
        Assert.Equal(AutoTarget.FriendlyOrSelf, AutoTargets.ForCall(ActionTarget.Single, spreadlo, Job.SCH));
        Assert.Equal(AutoTarget.PartyTarget, AutoTargets.ForCall(ActionTarget.Single, excogitation, Job.SCH));
        Assert.Equal(AutoTarget.OffTank, AutoTargets.ForCall(ActionTarget.Single, onTheOt, Job.SCH));
        Assert.Equal(AutoTarget.Self, AutoTargets.ForCall(ActionTarget.Party, succor, Job.SCH));
    }

    [Fact]
    public void AnEnemyDebuffTheGameOnlyTakesOnThePlayerGoesOnThePlayer()
    {
        var engine = new ScriptedSyncEngine();
        var own = new[] { Kit.Entry("p1.raid", -5, Reprisal, "Reprisal", Job.WAR), Kit.Entry("p1.raid2", -5, Reprisal, "Reprisal", Job.WAR) };
        var session = Kit.Session(Kit.Fight(), own, engine, Actions, Job.WAR);
        var driver = new SessionDriver(session, Pull);
        driver.CombatEdge(true);
        var game = new FakeGame { Usable = (_, aim) => aim == AutoTarget.Self }; // Reprisal: centred on the player
        var executor = new AutoExecutor();

        Run(driver, Pull + 28, () => executor.Update(session, driver.Clock, Job.WAR, game, Actions));
        Assert.Equal((Reprisal, AutoTarget.Self, Me), Assert.Single(game.Uses));

        game.Usable = (_, _) => true; // a debuff the game takes on the enemy (Feint, Addle) goes there
        Run(driver, Pull + 58, () => executor.Update(session, driver.Clock, Job.WAR, game, Actions));
        Assert.Equal((Reprisal, AutoTarget.Enemy, Boss), game.Uses[1]);
    }

    [Theory]
    [InlineData(null, "FriendlyOrSelf")]
    [InlineData("  ", "FriendlyOrSelf")]
    [InlineData("Tank", "MainTank")]
    [InlineData("tank", "MainTank")]
    [InlineData("MT", "MainTank")]
    [InlineData("the tanks", "None")]
    [InlineData("a tank", "MainTank")]
    [InlineData("the front tank", "MainTank")]
    [InlineData("the Bladedance tank", "MainTank")]
    [InlineData("the Solar Ray tank", "MainTank")]
    [InlineData("MT/OT", "None")]
    [InlineData("OT", "OffTank")]
    [InlineData("Co-Tank", "OffTank")]
    [InlineData("off tank", "OffTank")]
    [InlineData("T2", "OffTank")]
    [InlineData("you or another non-tank", "Self")]
    [InlineData("yourself", "Self")]
    [InlineData("R1", "None")]
    [InlineData("R1/2", "None")]
    [InlineData("Range", "None")]
    [InlineData("4", "None")]
    [InlineData("your 3rd/4th-in-line player", "None")]
    [InlineData("Totem", "None")]
    public void SingleTargetCallsReadTheTargetsOfTheBundledPlans(string? text, string expected)
    {
        Assert.Equal(expected, AutoTargets.ForSingle(text).ToString());
    }

    [Fact]
    public void OnlySingleTargetActionsReadTheCallsTarget()
    {
        Assert.Equal(AutoTarget.Self, AutoTargets.For(ActionTarget.Party, "R1"));
        Assert.Equal(AutoTarget.Self, AutoTargets.For(ActionTarget.Self, "Tank"));
        Assert.Equal(AutoTarget.Ground, AutoTargets.For(ActionTarget.Ground, "Tank"));
        Assert.Equal(AutoTarget.Enemy, AutoTargets.For(ActionTarget.Enemy, null));
        Assert.Equal(AutoTarget.OffTank, AutoTargets.For(ActionTarget.Single, "OT"));
        Assert.Equal(AutoTarget.None, AutoTargets.For(ActionTarget.Unknown, null));
    }

    [Fact]
    public void TheBundledActionCatalogKeepsDangerousActionsAndSecondPressesOut()
    {
        var data = new MitCue.Data.CoreData(Kit.Errors(), () => []);
        data.EnsureLoaded();
        var real = data.Actions;

        Assert.Equal(AutoTarget.Ground, AutoTargets.For(real.Get(Asylum)!.Target, null));
        Assert.Equal(AutoTarget.Ground, AutoTargets.For(real.Get(Kit.SacredSoil)!.Target, null));
        Assert.Equal(AutoTarget.Ground, AutoTargets.For(real.Get(Liturgy)!.Target, null));
        Assert.Equal(AutoTarget.MainTank, AutoTargets.For(real.Get(Kit.DivineBenison)!.Target, "Tank"));
        foreach (var id in new[] { Kit.Temperance, Kit.DivineBenison, Asylum, Liturgy, Kit.SacredSoil, Adloquium, Succor, Kit.Consolation, Reprisal, LucidDreaming })
            Assert.True(AutoExecutor.MayUse(real.Get(id)!), real.Get(id)!.Name);
        foreach (var id in new[] { Rescue, AetherialShift, HealingWind, Provoke, Shirk })
            Assert.False(AutoExecutor.MayUse(real.Get(id)!), real.Get(id)!.Name);

        Assert.False(AutoExecutor.PressesPlanned(real, Liturgy, LiturgySecondPress));
        Assert.False(AutoExecutor.PressesPlanned(real, Kit.Temperance, DivineCaress));
        Assert.True(AutoExecutor.PressesPlanned(real, Adloquium, Manifestation));
        Assert.True(AutoExecutor.PressesPlanned(real, Succor, Concitation));
    }

    private static ActionInfo WhmAction(uint id, string name, ActionKind kind, ActionTarget target) => new()
    {
        Id = id,
        Name = name,
        Jobs = [Job.WHM],
        Level = 1,
        Kind = kind,
        Target = target,
    };

    private static (EncounterSession Session, SessionDriver Driver) Pulled(params PlanEntry[] own)
    {
        var session = Kit.Session(Kit.Fight(), own, new ScriptedSyncEngine(), Actions);
        var driver = new SessionDriver(session, Pull);
        driver.CombatEdge(true);
        return (session, driver);
    }

    /// <summary>Runs frames 0.1 s apart up to <paramref name="clock"/>, calling <paramref name="afterEach"/> after each, as the plugin's tick does.</summary>
    private static void Run(SessionDriver driver, double clock, Action afterEach)
    {
        while (driver.Clock + 0.1 <= clock + 1e-9)
        {
            driver.RunTo(driver.Clock + 0.1);
            afterEach();
        }
    }

    private sealed class FakeGame : IActionInvoker
    {
        public bool CanActNow { get; set; } = true;

        public double GcdRemaining { get; set; }

        public bool Accepts { get; set; } = true;

        public Func<uint, AutoTarget, bool> Usable { get; set; } = (_, _) => true;

        public Dictionary<AutoTarget, ulong?> Targets { get; } = new()
        {
            [AutoTarget.Self] = Me,
            [AutoTarget.Ground] = Me,
            [AutoTarget.FriendlyOrSelf] = Me,
            [AutoTarget.PartyTarget] = null,
            [AutoTarget.MainTank] = TankTheBossHits,
            [AutoTarget.OffTank] = OtherTank,
            [AutoTarget.Enemy] = Boss,
        };

        public Dictionary<uint, uint> Adjusted { get; } = [];

        public List<(uint Action, AutoTarget Target, ulong TargetId)> Uses { get; } = [];

        public ulong? Resolve(AutoTarget target) => this.Targets.GetValueOrDefault(target);

        public uint Adjust(uint actionId) => this.Adjusted.GetValueOrDefault(actionId, actionId);

        public bool CanUse(uint actionId, AutoTarget target, ulong targetId) => this.Usable(actionId, target);

        public bool Use(uint actionId, AutoTarget target, ulong targetId)
        {
            this.Uses.Add((actionId, target, targetId));
            return this.Accepts;
        }
    }
}
