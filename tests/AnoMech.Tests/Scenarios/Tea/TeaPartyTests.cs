using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Tests;

// What every TEA rule reads of the party, read off a party seated as a run seats it, the human in the seat a test
// names, on the job its client has.
public class TeaPartyTests
{
    private const string Explanation = "Caught in the test's hit";

    [Test]
    public void TwoSpotsAreApartOnTheFloorWhateverTheirHeights()
        => Assert.That(TeaParty.Apart(new Vector3(0f, 5f, 0f), new Vector3(3f, -2f, 4f)), Is.EqualTo(5f).Within(1e-5f));

    [TestCase(MainTank, JobId.Warrior)]
    [TestCase(OffTank, JobId.WhiteMage)]
    [TestCase(RegenHealer, JobId.Paladin)]
    [TestCase(MeleeDpsA, JobId.Dragoon)]
    public void ATankSeatIsTheSeatWhateverItsJob(PartyRole seat, JobId job)
    {
        var onATankSeat = new Dictionary<PartyRole, bool>();
        var run = Seated(seat, job, world => world.Events.Add(1f, () =>
        {
            foreach (var role in PerRole.All) onATankSeat[role] = TeaParty.OnATankSeat(world.Party.Get(role)!);
        }));

        Assert.That(run.Passed, run.ToString);
        Assert.That(onATankSeat, Is.EqualTo(PerRole.All.ToDictionary(role => role, role => role.IsTank())));
    }

    // A bot's job is its own, which fits its seat; the human's is its client's, which the Role setting need not fit.
    [TestCase(MainTank, JobId.Warrior, true)]
    [TestCase(OffTank, JobId.Gunbreaker, true)]
    [TestCase(MainTank, JobId.WhiteMage, false)]
    [TestCase(OffTank, JobId.Dragoon, false)]
    [TestCase(RegenHealer, JobId.DarkKnight, true)]
    public void ATanksJobIsABotsOwnAndTheHumansClients(PartyRole seat, JobId job, bool onATankJob)
    {
        var jobs = new Dictionary<PartyRole, bool>();
        var run = Seated(seat, job, world => world.Events.Add(1f, () =>
        {
            foreach (var role in PerRole.All) jobs[role] = TankPresses.OnATankJob(world.Party.Get(role)!);
        }));

        Assert.That(run.Passed, run.ToString);
        Assert.That(jobs[seat], Is.EqualTo(onATankJob), "the human");
        var bots = PerRole.All.Where(role => role != seat).ToList();
        Assert.That(bots.Select(role => jobs[role]), Is.EqualTo(bots.Select(role => role.IsTank())), "the bots");
    }

    // The main tank gets `status` for 10 s at 1.0.
    [TestCase(P1StatusId.HallowedGround, true)]
    [TestCase(P1StatusId.Holmgang, true)]
    [TestCase(P1StatusId.LivingDead, true)]
    [TestCase(P1StatusId.Superbolide, true)]
    [TestCase(1191, false)]
    public void AnInvulnerabilityIsOneOfATanksFour(int status, bool invulnerable)
    {
        var seen = new List<bool>();
        var run = Seated(MainTank, JobId.Warrior, world =>
        {
            world.Events.Add(0.9f, () => seen.Add(TeaParty.Invulnerable(world.Party.Get(MainTank)!)));
            world.Events.Add(1f, () => world.Party.Get(MainTank)!.AddStatus((ushort)status, 10f));
            world.Events.Add(1.1f, () => seen.Add(TeaParty.Invulnerable(world.Party.Get(MainTank)!)));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Is.EqualTo(new[] { false, invulnerable }));
    }

    // A 5 y circle that kills on its own, cast at 1.5 on the main tank, under `status` from 1.0, and on M1 a yalm from it.
    [TestCase(P1StatusId.HallowedGround)]
    [TestCase(P1StatusId.Holmgang)]
    [TestCase(P1StatusId.LivingDead)]
    [TestCase(P1StatusId.Superbolide)]
    public void AHitThatSparesTheInvulnerableLandsAsAPlainOneOnATankUnderOne(int status)
    {
        var lethal = new EnemyAction(P1ActionId.Sluice)
        {
            Effects = [Damage(Lethal, split: new TeaParty.SparesTheInvulnerable())],
            DeathExplanation = Explanation,
        };
        Dictionary<string, PartyRole> seats = [];
        var run = Seated(MainTank, JobId.Warrior, world =>
        {
            var helper = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: P1BNpcBaseId.Helper,
                NameId: P1BNpcNameId.LivingLiquid,
                Level: Level,
                EnemyList: EnemyListMode.Never,
                Visibility: SpawnVisibility.InvisibleHelper,
                Placement: new Placement(Vector3.Zero, 0f)));
            world.Events.Add(1f, () =>
            {
                seats = TimelineRun.Seats(world);
                TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => new Vector2(0f, -18f)));
                TimelineRun.Place(world, MainTank, 0f, 0f);
                TimelineRun.Place(world, MeleeDpsA, 1f, 0f);
                world.Party.Get(MainTank)!.AddStatus((ushort)status, 10f);
            });
            world.Events.Add(1.5f, () => helper!.Cast(lethal, Vector3.Zero));
            world.Events.Add(7f, () => { });
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MeleeDpsA }), run.ToString);
        Assert.That(run.Deaths[0].Cause, Does.Contain(Explanation));
        Assert.That(run.Sent("ability", P1ActionId.Sluice).Single().Hits.Select(id => seats[id]), Is.EquivalentTo(new[] { MainTank, MeleeDpsA }),
            "it lands on both");
    }

    // A 10 y circle cast at 8.0 on (0, 0) throws whom it reaches as far as TeaParty.Thrown says, 6 y at 30 y/s straight
    // away from its centre: the main tank, the player, 3 y east of it, and the off tank, a bot, 3 y west. The player is a
    // human, or a headless run's seat driven as a bot, and presses Arm's Length `armsLengthBefore` the hit, if at all.
    [TestCase(true, null, 9f, TestName = "{m}(a human, no anti-knockback)")]
    [TestCase(true, 1f, 3f, TestName = "{m}(a human, Arm's Length 1 s before)")]
    [TestCase(true, 7f, 9f, TestName = "{m}(a human, Arm's Length 7 s before)")]
    [TestCase(false, null, 3f, TestName = "{m}(the player's seat driven as a bot)")]
    public void AHitThrowsAHumanWithoutItsAntiKnockbackAndNeverABot(bool human, float? armsLengthBefore, float playerEndsOn)
    {
        const float hitAt = 8f;
        Vector2 player = default, bot = default;
        TeaPresses? presses = null;
        var run = TimelineRun.Execute(world =>
        {
            presses = new TeaPresses(world);
            var throws = new EnemyAction(P1ActionId.HawkBlaster) { Effects = [Damage(), Push(TeaParty.Thrown(presses, 6f), 30f, pushDelay: 0f)] };
            var helper = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: P1BNpcBaseId.Helper,
                NameId: P1BNpcNameId.LivingLiquid,
                Level: Level,
                EnemyList: EnemyListMode.Never,
                Visibility: SpawnVisibility.InvisibleHelper,
                Placement: new Placement(Vector3.Zero, 0f)));
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => new Vector2(0f, -18f)));
                TimelineRun.Place(world, MainTank, 3f, 0f);
                TimelineRun.Place(world, OffTank, -3f, 0f);
            });
            if (armsLengthBefore is { } before)
                world.Events.Add(hitAt - before, () => ((FakeUserActions)Natives.UserActions).Act(
                    new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, P1PlayerActionId.ArmsLength, 0)));
            world.Events.Add(hitAt, () => helper!.Cast(throws, Vector3.Zero));
            world.Events.Add(hitAt + 1f, () =>
            {
                player = Flat(world.Party.Get(MainTank)!.Position);
                bot = Flat(world.Party.Get(OffTank)!.Position);
            });
        }, new TimelineRunOptions { Phase = TeaZone.P1, HumanPlayer = human });
        presses?.Dispose();

        Assert.That(run.Passed, run.ToString);
        Assert.That(Vector2.Distance(player, new Vector2(playerEndsOn, 0f)), Is.LessThan(0.05f), $"the player on {player}");
        Assert.That(Vector2.Distance(bot, new Vector2(-3f, 0f)), Is.LessThan(0.05f), $"the bot on {bot}");
    }

    // -- A human tank's own mitigation, asked in code --
    // The main tank, the player on the job its client has, carries `statuses` from 1.0; at 1.5 a rule asks it for 0.2
    // against Hidden Mine's magic hit.

    [TestCase(JobId.Warrior, new ushort[0], true, TestName = "{m}(nothing up)")]
    [TestCase(JobId.Warrior, new ushort[] { 1191 }, false, TestName = "{m}(Rampart, a hair under 0.2 in the engine's terms)")]
    [TestCase(JobId.DarkKnight, new ushort[] { 746 }, false, TestName = "{m}(Dark Mind against a magic hit)")]
    [TestCase(JobId.Gunbreaker, new ushort[] { 1832 }, true, TestName = "{m}(Camouflage, a tenth)")]
    [TestCase(JobId.Paladin, new ushort[] { P1StatusId.HallowedGround }, true, TestName = "{m}(an invulnerability, which is not counted)")]
    [TestCase(JobId.Warrior, new ushort[] { P1StatusId.Holmgang, 1191 }, false, TestName = "{m}(Rampart beside an invulnerability)")]
    public void AHumanTankOnATanksJobIsShortWithoutTheMitigationAsked(JobId job, ushort[] statuses, bool isShort)
    {
        var asked = AskedForTwoTenths(job, statuses, humanPlayer: true, userActions: true);

        Assert.That(asked.Short, Is.EqualTo(isShort));
    }

    // The Blackest Night's quarter shield counts for 0.2 and is spent by the hit it was counted against.
    [Test]
    public void AShieldCountedIsSpent()
    {
        var asked = AskedForTwoTenths(JobId.DarkKnight, [1178], humanPlayer: true, userActions: true);

        Assert.That((asked.Short, asked.ShieldLeft), Is.EqualTo((false, false)));
    }

    [Test]
    public void NothingIsAskedOfABotOfAHumanOnAnotherJobOrWithTheModuleOffOrNothingRequired()
    {
        Assert.Multiple(() =>
        {
            Assert.That(AskedForTwoTenths(JobId.Warrior, [], humanPlayer: false, userActions: true).Short, Is.False, "the player's seat driven as a bot");
            Assert.That(AskedForTwoTenths(JobId.WhiteMage, [], humanPlayer: true, userActions: true).Short, Is.False, "a white mage in the tank's seat");
            Assert.That(AskedForTwoTenths(JobId.Warrior, [], humanPlayer: true, userActions: false).Short, Is.False, "the module off");
            Assert.That(AskedForTwoTenths(JobId.Warrior, [], humanPlayer: true, userActions: true, mitigationRequired: false).Short, Is.False, "the setting off");
            Assert.That(AskedForTwoTenths(JobId.Warrior, [], humanPlayer: true, userActions: true, asks: 0f).Short, Is.False, "nothing asked");
            Assert.That(AskedForTwoTenths(JobId.Warrior, [], humanPlayer: true, userActions: true, of: OffTank).Short, Is.False, "the off tank, a bot");
        });
    }

    private static (bool Short, bool ShieldLeft) AskedForTwoTenths(JobId job, ushort[] statuses, bool humanPlayer, bool userActions, bool mitigationRequired = true,
        float asks = 0.2f, PartyRole of = MainTank)
    {
        (bool, bool) asked = default;
        var run = TimelineRun.Execute(world =>
        {
            ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
            world.Events.Add(1f, () =>
            {
                foreach (var status in statuses) world.Party.Get(of)!.AddStatus(status, 10f);
            });
            world.Events.Add(1.5f, () =>
            {
                var tank = world.Party.Get(of)!;
                asked = (TeaParty.ShortOfMitigation(tank, asks, TeaP2Constants.P2ActionId.HiddenMine, world.Party), tank.HasStatus(1178));
            });
        }, new TimelineRunOptions
        {
            Phase = TeaZone.P2, PlayerRole = MainTank, HumanPlayer = humanPlayer, UserActionsEnabled = userActions,
            Configure = config => config.EnableTankMitigation = mitigationRequired,
        });

        Assert.That(run.Passed, run.ToString);
        return asked;
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static TimelineRunResult Seated(PartyRole seat, JobId job, Action<SimWorld> schedule)
        => TimelineRun.Execute(world =>
        {
            ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
            schedule(world);
        }, new TimelineRunOptions { Phase = TeaZone.P1, PlayerRole = seat });
}
