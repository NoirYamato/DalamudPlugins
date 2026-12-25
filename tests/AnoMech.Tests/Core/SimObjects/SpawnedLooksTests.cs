using AnoMech.Core.SimObjects;

namespace AnoMech.Tests;

// What an enemy's spawn hands the client of its gear and body: the client has no other source for them.
public class SpawnedLooksTests
{
    private const uint Lahabrea = 8732;
    private const uint Nael = 8161;
    private const uint Garuda = 8722;
    private const int AnothersModel = 480;

    [Test]
    public void AHumanSpawnsInItsOwnGearAndBody()
    {
        var looks = Spawned(new EnemySpawnConfig(Lahabrea));

        Assert.Multiple(() =>
        {
            Assert.That(looks?.MainHand, Is.EqualTo(0x100011F44));
            Assert.That(looks?.OffHand, Is.EqualTo(0x100011F45));
            Assert.That(looks?.Equipment, Is.EqualTo(new uint[] { 0, 0x32370, 0x126AF, 0x126AF, 0x126AF, 0, 0x12329, 0, 0, 0 }));
            Assert.That(looks?.Customize?.Take(6), Is.EqualTo(new byte[] { 1, 0, 1, 50, 1, 201 }));
        });
    }

    [Test]
    public void AMonsterSpawnsWithItsWeapon()
        => Assert.That(Spawned(new EnemySpawnConfig(Nael))?.MainHand, Is.EqualTo(0x1000101F6));

    [Test]
    public void AnEnemyWithNeitherRowSpawnsWithoutLooks()
        => Assert.That(Spawned(new EnemySpawnConfig(Garuda)), Is.Null);

    [Test]
    public void LooksAScenarioGivesStay()
    {
        var given = new NpcAppearance(MainHand: 1);
        Assert.That(Spawned(new EnemySpawnConfig(Lahabrea, Appearance: given)), Is.EqualTo(given));
    }

    [Test]
    public void AnotherModelDoesntWearTheRowsLooks()
        => Assert.That(Spawned(new EnemySpawnConfig(Lahabrea, ModelCharaId: AnothersModel)), Is.Null);

    private static NpcAppearance? Spawned(EnemySpawnConfig config)
    {
        NpcAppearance? looks = null;
        TimelineRun.Execute(world => looks = world.SpawnEnemy(config)?.Proxy?.Appearance);
        return looks;
    }
}
