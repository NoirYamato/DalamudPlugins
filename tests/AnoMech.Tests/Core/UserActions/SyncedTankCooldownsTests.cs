using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Top;

namespace AnoMech.Tests;

// The level a duty syncs to decides what a tank's cooldown gives, for the player and for a bot.
public class SyncedTankCooldownsTests
{
    private const uint Ucob = 733, Uwu = 777, Tea = 887, Dsr = 968, Top = 1122, Fru = 1238, Umad = 1363, AnotherMountRokkon = 1156;

    // The cooldowns by the id a level 100 player presses.
    private const uint Guardian = 36920, Damnation = 36923, ShadowedVigil = 36927, GreatNebula = 36935;
    private const uint HolySheltron = 25746, Bloodwhetting = 25751, HeartOfCorundum = 25758, NascentFlash = 16464, Intervention = 7382, Reprisal = 7535;

    [Test]
    public void TheBigCooldownIsTheOldThirtyPercentBelowLevelNinetyTwo([Values(Ucob, Uwu, Tea, Dsr, Top)] uint duty)
    {
        Gives(duty, JobId.Paladin, Guardian, 74, 15f, not: 3829);
        Gives(duty, JobId.Warrior, Damnation, 89, 15f, not: 3832);
        Gives(duty, JobId.DarkKnight, ShadowedVigil, 747, 15f, not: 3835);
        Gives(duty, JobId.Gunbreaker, GreatNebula, 1834, 15f, not: 3838);
        foreach (ushort old in new ushort[] { 74, 89, 747, 1834 })
            Assert.That(Mitigation.Effective([old], new DamageType(5, 7)), Is.EqualTo(0.3f).Within(1e-5f));
    }

    [Test]
    public void AtLevelAHundredItIsTheNewOne([Values(Fru, Umad)] uint duty)
    {
        Gives(duty, JobId.Paladin, Guardian, 3829, 15f, not: 74);
        Gives(duty, JobId.Warrior, Damnation, 3832, 15f, not: 89);
        Gives(duty, JobId.DarkKnight, ShadowedVigil, 3835, 15f, not: 747);
        Gives(duty, JobId.Gunbreaker, GreatNebula, 3838, 15f, not: 1834);
    }

    [TestCase(Ucob, 1856, 4f)]
    [TestCase(Tea, 1856, 6f)]
    [TestCase(Top, 2674, 8f)]
    public void SheltronGrowsAtSeventyFourAndEightyTwo(uint duty, int status, float seconds)
        => Gives(duty, JobId.Paladin, HolySheltron, (ushort)status, seconds, not: status == 1856 ? (ushort)2674 : (ushort)1856);

    [TestCase(Uwu, 735, 6f)]
    [TestCase(Tea, 735, 6f)]
    [TestCase(Dsr, 2678, 8f)]
    public void RawIntuitionBecomesBloodwhettingAtEightyTwo(uint duty, int status, float seconds)
        => Gives(duty, JobId.Warrior, Bloodwhetting, (ushort)status, seconds, not: status == 735 ? (ushort)2678 : (ushort)735);

    [TestCase(Tea, 1840, 7f)]
    [TestCase(Dsr, 2683, 8f)]
    public void HeartOfStoneBecomesHeartOfCorundumAtEightyTwo(uint duty, int status, float seconds)
        => Gives(duty, JobId.Gunbreaker, HeartOfCorundum, (ushort)status, seconds, not: status == 1840 ? (ushort)2683 : (ushort)1840);

    [Test]
    public void ASyncedNascentFlashHasNoneOfBloodwhettingsShield()
    {
        using var client = new OwnActionsClient(JobId.Warrior, territory: Tea);
        client.Press(NascentFlash);

        Assert.That(client.Player.ActiveStatusSnapshot.Select(status => status.StatusId), Does.Contain((ushort)1857).And.Not.Contain((ushort)2679).And.Not.Contain((ushort)2680));
    }

    // A four-player duty at level 90, and a level 90 player in a level 100 one.
    [TestCase(AnotherMountRokkon, (byte)100)]
    [TestCase(Fru, (byte)90)]
    public void TheLowerOfTheDutysLevelAndThePlayersCounts(uint duty, byte level)
        => Gives(duty, JobId.Paladin, Guardian, 74, 15f, not: 3829, level);

    [TestCase(Tea, 6f, false)]
    [TestCase(Top, 8f, true)]
    public void AnInterventionAndANascentFlashOnTheOtherTankAreTheDutys(uint duty, float seconds, bool upgraded)
    {
        foreach (var (job, cooldown, status, extra) in new[] { (JobId.Paladin, Intervention, (ushort)1174, (ushort)2675), (JobId.Warrior, NascentFlash, (ushort)1858, (ushort)2679) })
        {
            using var client = new OwnActionsClient(job, territory: duty);
            var other = client.Game.World.Party.ActiveMembers().First(member => member != client.Player);
            client.Press(cooldown, (ulong)other.GameObjectId);

            Assert.That(other.FindStatus(status)?.RemainingTime, Is.EqualTo(seconds).Within(0.01f), $"{job}");
            Assert.That(other.HasStatus(extra), Is.EqualTo(upgraded), $"{job}");
        }
    }

    [TestCase(Top, 10f)]
    [TestCase(Fru, 15f)]
    public void ReprisalLastsLongerFromLevelNinetyEight(uint duty, float seconds)
    {
        using var client = new OwnActionsClient(JobId.Paladin, territory: duty);
        var boss = client.Game.World.SpawnEnemy(new EnemySpawnConfig(TopConstants.BNpcBaseId.OmegaM, Placement: new Placement(client.Player.Position, 0f)))!;
        client.Tick(1f);
        client.Press(Reprisal);

        Assert.That(boss.FindStatus(1193)?.RemainingTime, Is.EqualTo(seconds).Within(0.01f));
    }

    private static void Gives(uint duty, JobId job, uint cooldown, ushort status, float seconds, ushort not, byte level = 100)
    {
        using var client = new OwnActionsClient(job, level, duty);
        client.Press(cooldown);

        Assert.That(client.Player.FindStatus(status)?.RemainingTime, Is.EqualTo(seconds).Within(0.01f), $"{job} in {duty}: {status}");
        Assert.That(client.Player.HasStatus(not), Is.False, $"{job} in {duty}: {not}");
    }
}
