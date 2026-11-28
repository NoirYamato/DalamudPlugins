using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The unseen mines Hidden Minefield leaves, on the stage (TeaP2BjccStage), from a start at Missile Command: the off
// tank's own lies on (-4.5, 10.4) and R1's on (3.2, 10.8) from 11.17, and the stage's off tank sets off its own at 13.6
// and R1's at 14.6, standing on each. A mine goes off once a seat's centre comes within 5 y of its own, round its own
// centre; whoever set it off dies on a non-tank seat or, a human tank on a tank's job, short of a cooldown, counting no
// invulnerability; everyone else within 8 y of the mine dies, an invulnerable tank too.
public class TeaP2BjccMineTests
{
    private static readonly Stage TheStage = TeaP2BjccMissileCommandTests.TheStage;

    private static readonly Vector2 OffTanksMine = Stage.OffTanksBait + new Vector2(0f, -Stage.StepNorth);
    private static readonly Vector2 PhysicalRangedsMine = Stage.PhysicalRangedsBait + new Vector2(0f, -Stage.StepNorth);

    // M1, the player, stands the given distance north of the off tank's mine from 13.3, after Enumeration, as the stage's
    // off tank, a bot, sets it off at 13.6.
    [TestCase(7.9f, true)]
    [TestCase(8.1f, false)]
    public void AMineGoesOffRoundItsOwnCentreAndKillsEveryoneElseWithinEightYalmsOfIt(float fromIt, bool kills)
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MeleeDpsA, stopAt: 14f, takeovers: new Takeover(13.3f, OffTanksMine - new Vector2(0f, fromIt)), probe: watch.See);

        if (kills)
        {
            TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.HiddenMine, 13.6f, TeaP2Mines.InAMinesBlast);
            Assert.That(run.Deaths, Has.Count.EqualTo(1), "the off tank, which set it off, lives");
        }
        else Assert.That(run.Passed, run.ToString);
        var mine = watch.Sent("ability", P2ActionId.HiddenMine).First();
        Assert.Multiple(() =>
        {
            Assert.That(mine.At, Is.EqualTo(13.6f).Within(0.05f));
            Assert.That(Vector2.Distance(mine.Position, OffTanksMine), Is.LessThan(0.05f), "from a helper on the mine");
            Assert.That(mine.Hits, Does.Contain(OffTank));
        });
    }

    // The off tank, the player, sets its own mine off 4.1 y west of it at 13.6, with M1, a bot, 4 y beyond it, 8.1 y from
    // the mine; or with the main tank, a bot under Holmgang, 7 y north of the mine. The main tank carries the lightning,
    // whose Punishing then wipes the party.
    [TestCase(false)]
    [TestCase(true)]
    public void TheBlastsCentreIsTheMinesAndNoInvulnerabilityTakesATankThroughIt(bool theMainTankNearIt)
    {
        var run = TheStage.Run(OffTank, stopAt: 14.5f, takeovers: [new Takeover(13.3f, OffTanksMine + new Vector2(-6f, 0f)), new Takeover(13.6f, OffTanksMine + new Vector2(-4.1f, 0f))],
            probe: p =>
            {
                if (!p.Crossed(13.55f)) return;
                Scenario.Put(p, MeleeDpsA, OffTanksMine.X - 8.1f, OffTanksMine.Y);
                if (!theMainTankNearIt) return;
                Scenario.Put(p, MainTank, OffTanksMine.X, OffTanksMine.Y - 7f);
                p.Member(MainTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
            });

        if (!theMainTankNearIt)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MainTank, P2ActionId.HiddenMine, 13.6f, TeaP2Mines.InAMinesBlast);
        Assert.That(run.Deaths.Skip(1).Select(death => death.Cause), Is.All.Contain(TeaP2Compressed.LightningCarrierDied), run.ToString);
    }

    // The off tank, the player, stands the given distance west of its own mine from 13.3 to 15.3, and on it from 15.4.
    [TestCase(5.1f, false)]
    [TestCase(4.9f, true)]
    public void AMineGoesOffOnlyOnceASeatsCentreComesWithinFiveYalmsOfIt(float fromIt, bool goesOff)
    {
        var wentOff = new List<float?>();
        var run = TheStage.Run(OffTank, stopAt: 15.6f, takeovers: [new Takeover(13.3f, OffTanksMine + new Vector2(-fromIt, 0f)), new Takeover(15.4f, OffTanksMine)],
            probe: p =>
            {
                foreach (var at in new[] { 15.3f, 15.5f })
                    if (p.Crossed(at)) wentOff.Add(OwnMine(p).WentOffAt);
            });

        Assert.That(run.Passed, run.ToString);
        Assert.That(wentOff[0], goesOff ? Is.EqualTo(13.3f).Within(0.05f) : Is.Null, "while it stands there");
        Assert.That(wentOff[1], goesOff ? Is.EqualTo(13.3f).Within(0.05f) : Is.EqualTo(15.4f).Within(0.05f), "once on it, if not before");
    }

    // The off tank, the player, steps onto where its own mine lies at 11.1, before it lies, or at 11.2: it goes off as it
    // lies, at 11.17, or then.
    [TestCase(11.1f, 11.17f)]
    [TestCase(11.2f, 11.2f)]
    public void AMineGoesOffOnlyOnceItLiesOnTheFirstTickASeatStandsOnIt(float stepsOnAt, float goesOffAt)
    {
        float? wentOff = null;
        var run = TheStage.Run(OffTank, stopAt: 11.5f, takeovers: new Takeover(stepsOnAt, OffTanksMine), probe: p =>
        {
            if (p.Crossed(11.4f)) wentOff = OwnMine(p).WentOffAt;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(wentOff, Is.EqualTo(goesOffAt).Within(0.03f));
    }

    // M1, the player, walks onto R1's mine at 13.4, with M2, a bot, put 7 y from it at 13.35.
    [Test]
    public void ANonTankThatSetsOffAMineDiesAndSoDoesEveryoneElseWithinItsBlast()
    {
        var run = TheStage.Run(MeleeDpsA, stopAt: 14f, takeovers: new Takeover(13.4f, PhysicalRangedsMine), probe: p =>
        {
            if (p.Crossed(13.35f)) Scenario.Put(p, MeleeDpsB, PhysicalRangedsMine.X, PhysicalRangedsMine.Y - 7f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Mines.NonTankOnAMine), death.Cause.Contains(TeaP2Mines.InAMinesBlast))),
            Is.EquivalentTo(new[] { (MeleeDpsA, true, false), (MeleeDpsB, false, true) }), run.ToString);
        Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(13.4f).Within(0.05f));
    }

    // At 13.5, in one frame, the off tank and M1 both come within 5 y of the off tank's mine, M1 the nearer or not: the
    // off tank, first in seat order, sets it off, and M1 dies of its blast.
    [TestCase(4.0f, 4.9f)]
    [TestCase(4.9f, 4.0f)]
    public void OfTwoComingWithinFiveYalmsOfAMineInOneFrameTheFirstInSeatOrderSetsItOff(float offTankFromIt, float meleeOneFromIt)
    {
        var run = TheStage.Run(MainTank, stopAt: 14f, probe: p =>
        {
            if (!p.Crossed(13.5f)) return;
            Scenario.Put(p, OffTank, OffTanksMine.X - offTankFromIt, OffTanksMine.Y);
            Scenario.Put(p, MeleeDpsA, OffTanksMine.X, OffTanksMine.Y - meleeOneFromIt);
        });

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.HiddenMine, 13.5f, TeaP2Mines.InAMinesBlast);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // -- A human tank's own mitigation --
    // The off tank, a human on its seat's job, sets off both mines as the stage has it, at 13.6 and 14.6, with "Resolve
    // your own actions" on; what it presses it presses at 12.0.

    private static readonly Stage TheHumanOffTank = MissileCommand(humanUntil: 60f, userActions: true);

    private static readonly JobId[] TankJobs = [JobId.Warrior, JobId.DarkKnight, JobId.Paladin, JobId.Gunbreaker];

    [Test]
    public void AHumanTankOnATanksJobWithoutACooldownDiesOfItsMine([ValueSource(nameof(TankJobs))] JobId job)
    {
        var run = TheOffTankThroughTheMines(TheHumanOffTank, job);

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, OffTank, P2ActionId.HiddenMine, 13.6f, TeaP2Mines.MineWithoutMitigation);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // Rampart's 0.2, which Mitigation.Effective gives as a hair under 0.2, and Bulwark's and Dark Mind's against a magic
    // hit, each alone, last through both mines.
    [TestCase(JobId.Warrior, TopP6HumanMitigation.Rampart)]
    [TestCase(JobId.Paladin, TopP6HumanMitigation.Bulwark)]
    [TestCase(JobId.DarkKnight, TopP6HumanMitigation.DarkMind)]
    public void OneCooldownTakesAHumanTankThroughBothMines(JobId job, uint cooldown)
    {
        var run = TheOffTankThroughTheMines(TheHumanOffTank, job, cooldown);

        Assert.That(run.Passed, run.ToString);
    }

    [TestCase(JobId.Paladin, TopP6HumanMitigation.HallowedGround)]
    [TestCase(JobId.Warrior, TopP6HumanMitigation.Holmgang)]
    [TestCase(JobId.DarkKnight, TopP6HumanMitigation.LivingDead)]
    [TestCase(JobId.Gunbreaker, TopP6HumanMitigation.Superbolide)]
    public void AnInvulnerabilityDoesNotTakeAHumanTankThroughAMine(JobId job, uint invulnerability)
    {
        var invulnerable = false;
        var run = TheOffTankThroughTheMines(TheHumanOffTank, job, invulnerability, probe: p =>
        {
            if (p.Crossed(13.55f)) invulnerable = TeaParty.Invulnerable(p.Member(OffTank)!);
        });

        Assert.That(invulnerable, Is.True, "under its invulnerability as it sets its mine off");
        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, OffTank, P2ActionId.HiddenMine, 13.6f, TeaP2Mines.MineWithoutMitigation);
    }

    // The Blackest Night's shield counts for 0.2 at the first mine and is spent there: nothing is left for the second.
    [Test]
    public void AShieldCountedAtOneMineIsSpentThere()
    {
        var shielded = new List<bool>();
        var run = TheOffTankThroughTheMines(TheHumanOffTank, JobId.DarkKnight, TopP6HumanMitigation.TheBlackestNight, probe: p =>
        {
            foreach (var at in new[] { 13.55f, 13.65f })
                if (p.Crossed(at)) shielded.Add(p.Member(OffTank)!.HasStatus(TheBlackestNightsShield));
        });

        Assert.That(shielded, Is.EqualTo(new[] { true, false }));
        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, OffTank, P2ActionId.HiddenMine, 14.6f, TeaP2Mines.MineWithoutMitigation);
    }

    [Test]
    public void TheMinesAskNoCooldownWithTheSettingOrTheModuleOffOfABotOfADebugDrivenPlayerOrOfAHumanOnAnotherJob()
    {
        var runs = new Dictionary<string, ScenarioRun>
        {
            ["setting off"] = TheOffTankThroughTheMines(MissileCommand(humanUntil: 60f, userActions: true, configure: config => config.EnableTankMitigation = false), JobId.Warrior),
            ["module off"] = TheOffTankThroughTheMines(MissileCommand(humanUntil: 60f), JobId.Warrior),
            ["a bot"] = TheHumanOffTank.Run(RegenHealer, stopAt: 15f),
            ["debug-driven"] = TheOffTankThroughTheMines(MissileCommand(userActions: true), JobId.Warrior),
            ["a white mage"] = TheOffTankThroughTheMines(TheHumanOffTank, JobId.WhiteMage),
            ["a machinist"] = TheOffTankThroughTheMines(TheHumanOffTank, JobId.Machinist),
        };

        Assert.Multiple(() =>
        {
            foreach (var (what, run) in runs) Assert.That(run.Passed, $"{what}: {run}");
        });
    }

    // -- A mine left --

    // With the off tank leaving both alone.
    [Test]
    public void AMineLeftGoesOffAsShrapnelAndKillsEveryone()
    {
        var watch = new Scenario.Watch();
        var run = MissileCommand(noMines: true).Run(MainTank, probe: watch.See);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(20.2f).Within(0.05f));
            Assert.That(run.Deaths.Select(death => death.Cause), Is.All.Contain(TeaP2Mines.AMineWasLeft));
            Assert.That(watch.Sent("ability", P2ActionId.Shrapnel).Select(shrapnel => shrapnel.At), Is.EqualTo(new[] { 20.2f, 20.2f }).Within(0.05f), "one on each");
        });
    }

    [Test]
    public void UnderGodmodeAMineLeftIsReportedOnceForEachSeat()
    {
        IReadOnlyList<string> chat = [];
        var run = MissileCommand(noMines: true, godMode: true).Run(MainTank, probe: p => chat = p.Chat.ToList());

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(chat.Count(line => line.Contains(TeaP2Mines.AMineWasLeft)), Is.EqualTo(8), () => string.Join(Environment.NewLine, chat));
    }

    // The stage's off tank leaves them alone, and the test puts it on its own at 19.8 and on R1's at 19.9.
    [Test]
    public void MinesSetOffBeforeTheirDeadlineLeaveNothingToGoOff()
    {
        var run = MissileCommand(noMines: true).Run(MainTank, probe: p =>
        {
            if (p.Crossed(19.8f)) Scenario.Put(p, OffTank, OffTanksMine.X, OffTanksMine.Y);
            if (p.Crossed(19.9f)) Scenario.Put(p, OffTank, PhysicalRangedsMine.X, PhysicalRangedsMine.Y);
        });

        Assert.That(run.Passed, run.ToString);
    }

    // -- Support --

    private const ushort TheBlackestNightsShield = 1178;

    private static Stage MissileCommand(float? humanUntil = null, bool userActions = false, Action<Configuration>? configure = null, bool noMines = false,
        bool godMode = false)
        => new()
        {
            First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, HumanUntil = humanUntil, UserActionsEnabled = userActions,
            Configure = configure, NoMines = noMines, GodMode = godMode,
        };

    private static TeaP2Mine OwnMine(ScenarioProbe p) => Stage.Fight(p).Mines.Laid.MinBy(mine => mine.At.X)!;

    // The part on the stage to just past the second mine, the off tank on `job`, as its client has it; `press` pressed at
    // 12.0.
    private static ScenarioRun TheOffTankThroughTheMines(Stage stage, JobId job, uint? press = null, Action<ScenarioProbe>? probe = null)
        => stage.Run(OffTank, stopAt: 15f, probe: p =>
        {
            if (p.Crossed(0.1f)) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
            if (press is { } pressed && p.Crossed(12f)) TopP6HumanMitigation.PressNow(p.World, [pressed]);
            probe?.Invoke(p);
        });
}
