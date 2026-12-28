using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// What the party's doppels hold: their job's weapon from the fight they are in, in hand for as long as a run lasts.
public class BotWeaponsTests
{
    private const uint AnotherDuty = 1;
    private const uint UnendingCoil = 733, WeaponsRefrain = 777, EpicOfAlexander = 887, DragonsongsReprise = 968, OmegaProtocol = 1122,
        FuturesRewritten = 1238, DancingMad = 1363;

    private static readonly uint[] Duties =
        [UnendingCoil, WeaponsRefrain, EpicOfAlexander, DragonsongsReprise, OmegaProtocol, FuturesRewritten, DancingMad, AnotherDuty];

    private static readonly JobId[] Jobs =
    [
        JobId.Paladin, JobId.Warrior, JobId.DarkKnight, JobId.Gunbreaker, JobId.WhiteMage, JobId.Scholar, JobId.Astrologian, JobId.Sage,
        JobId.Monk, JobId.Dragoon, JobId.Ninja, JobId.Samurai, JobId.Reaper, JobId.Viper, JobId.Bard, JobId.Machinist, JobId.Dancer,
        JobId.BlackMage, JobId.Summoner, JobId.RedMage, JobId.Pictomancer,
    ];

    [SetUp]
    public void InstallTheFakes() => FakeGame.Install();

    private const uint MainHand = 1, OffHand = 2, BothHands = 13;

    [Test]
    public void EveryJobHoldsAWeaponOfItsOwnInEveryDuty([ValueSource(nameof(Duties))] uint duty, [ValueSource(nameof(Jobs))] JobId job)
    {
        var held = BotWeapons.Of((uint)job, duty);
        var weapon = DataminingGameData.Item(held.MainHand);
        Assert.That(WhoHolds(weapon?.ClassJobCategory), Is.EqualTo(new[] { job }));
        Assert.That(weapon?.Slot, Is.EqualTo(MainHand).Or.EqualTo(BothHands));
        if (job != JobId.Paladin)
        {
            Assert.That(held.Shield, Is.Zero);
            return;
        }
        var shield = DataminingGameData.Item(held.Shield);
        Assert.That(WhoHolds(shield?.ClassJobCategory), Is.EqualTo(new[] { job }));
        Assert.That(shield?.Slot, Is.EqualTo(OffHand));
        Assert.That(shield?.ItemLevel, Is.EqualTo(weapon?.ItemLevel));
    }

    private static IEnumerable<JobId> WhoHolds(uint? category) => Jobs.Where(job => Natives.Data.ClassJobCategoryIncludes(category ?? 0, (byte)job));

    // One set a duty: a weapon of another one would stand out by its item level.
    [Test]
    public void EachUltimateHasASetOfItsOwn()
    {
        var party = PartyPresets.Standard.Select(preset => (uint)preset.ClassJob).ToList();
        var levels = Duties.Where(duty => duty != AnotherDuty)
            .Select(duty => party.Select(job => DataminingGameData.Item(BotWeapons.Of(job, duty).MainHand)!.Value.ItemLevel).Distinct().Single()).ToList();
        Assert.That(levels, Is.Unique);
        Assert.That(levels, Is.Ordered);
    }

    [TestCase(JobId.Adventurer)]
    [TestCase(JobId.Conjurer)]
    [TestCase(JobId.BlueMage)]
    public void AClassOfNoSetHoldsNothing(JobId job) => Assert.That(BotWeapons.Of((uint)job, FuturesRewritten), Is.EqualTo(default(BotWeapon)));

    // One phase of every fight there is.
    private static IEnumerable<TestCaseData> Fights()
        => ScenarioCatalog.Create().Scenarios.Select(scenario => scenario.Phase).DistinctBy(phase => phase.Zone.TerritoryId)
            .Select(phase => new TestCaseData(phase).SetArgDisplayNames(phase.Zone.GetType().Name));

    [TestCaseSource(nameof(Fights))]
    public void EveryBotOfTheFightIsArmed(IPhase phase)
    {
        using var run = new PracticeRun(PracticeRun.Clean, phase: phase);
        run.StartInZone(run.Params(MainTank));
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);

        var armed = Bots(run).ToDictionary(bot => bot.Role, bot => bot.Appearance?.MainHand);
        Assert.That(armed, Is.Not.Empty);
        Assert.That(armed, Is.EqualTo(armed.Keys.ToDictionary(role => role,
            role => (ulong?)BotWeapons.Of(PartyPresets.Standard[(int)role].ClassJob, phase.Zone.TerritoryId).MainHand)));
        Assert.That(armed.Values, Has.None.Zero);
    }

    [Test]
    public void TheWeaponsComeOutAtThePullAndGoAwayAfterIt()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Game.ZoneIn(run.Scenario.Phase.Zone, SessionMode.Local);
        run.Game.PrepareRun(run.Params(MainTank));
        run.Until(() => Bots(run).Count == 7);
        run.For(1f);
        Assert.That(Draws(run), Is.Empty, "waiting for the pull");

        run.Game.StartScenario(run.Params(MainTank));
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);
        Assert.That(Draws(run), Is.EquivalentTo(Bots(run).Select(bot => (bot.DisplayName, true))));

        run.Game.Reset();
        run.For(1f);
        Assert.That(Draws(run).Skip(Bots(run).Count), Is.EquivalentTo(Bots(run).Select(bot => (bot.DisplayName, false))));
    }

    // The same frame puts them away and takes them out, which nobody is to see.
    [Test]
    public void ARestartLeavesTheWeaponsOut()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.StartInZone(run.Params(MainTank));
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);
        var before = Draws(run);

        run.Game.StartScenario(run.Params(MainTank));
        run.Until(() => run.Started.Count == 2 && run.Game.Status == SessionStatus.Succeeded);
        Assert.That(Draws(run), Is.EqualTo(before));
    }

    [Test]
    public void ABotThatFellHasItsWeaponOutAgainInTheNextRun()
    {
        using var run = new PracticeRun(world => world.Events.Add(1f, () => world.Party.Get(OffTank)?.Die(SimCharacterDeathExtensions.Environment, "a test death")));
        run.StartInZone(run.Params(MainTank));
        run.Until(() => run.Game.Status == SessionStatus.Failed);
        var before = Draws(run).Count;

        run.Game.StartScenario(run.Params(MainTank));
        run.Until(() => run.Started.Count == 2);
        run.For(0.5f);
        Assert.That(Draws(run).Skip(before), Is.EqualTo(new[] { (PartyPresets.Standard[(int)OffTank].Name, true) }));
    }

    // A seat filled as the run begins: the client loses what reaches it before the bot does.
    [Test]
    public void ABotStillOnItsWayDrawsOnceItIsThere()
    {
        using var run = new PracticeRun(PracticeRun.Clean);
        run.Fake.BattleCharas.PacketSpawnFrames = (12, 12);
        run.StartInZone(run.Params(MainTank));
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);
        run.Game.StartScenario(run.Params(OffTank));
        run.Until(() => run.Started.Count == 2 && run.Game.Status == SessionStatus.Succeeded);

        Assert.That(Draws(run).Count(draw => draw == (PartyPresets.Standard[(int)MainTank].Name, true)), Is.EqualTo(1));
    }

    private static List<SimPartyNpc> Bots(PracticeRun run) => run.Game.World.Party.AllMembers().OfType<SimPartyNpc>().ToList();

    // Every draw and sheathe that reached the client, in order.
    private static List<(string Bot, bool Drawn)> Draws(PracticeRun run)
    {
        var names = PartyPresets.Standard.Select(preset => preset.Name).ToHashSet();
        return run.Fake.Timeline.Rows.Where(row => row["kind"] == "ac" && row["id"] == "0x0" && names.Contains(row["actor_name"]))
            .Select(row => (row["actor_name"], row["p"] == "0x1,0x1")).ToList();
    }
}
