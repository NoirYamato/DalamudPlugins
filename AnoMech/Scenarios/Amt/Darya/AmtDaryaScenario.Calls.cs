using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;

namespace AnoMech.Scenarios.Amt.Darya;

// The animals, Echoed Serenade's order of them, Hydrobullet and Surging Current.
public sealed partial class AmtDaryaScenario
{
    private const float WatersongBar = 1f;
    // UNVERIFIED: how long after the last they go off.
    private const float AnimalsLeaveAfter = 1.5f;
    // UNVERIFIED: that they come in the order they go off, one kind after the other.
    private const float ComesAfterTheOneBefore = 0.2f;

    // Its fourth wave can be its first again, out of the same animals.
    private void FamiliarCall(IReadOnlyList<AmtDaryaWave> waves, float bar, float shows, IReadOnlyList<float> hits)
    {
        Bar(bar, ActionId.FamiliarCall);
        var comes = shows;
        foreach (var calls in waves.Zip(hits, (wave, hit) => (Wave: wave, Hit: hit)).GroupBy(call => call.Wave.Animal))
        {
            var (animal, stands) = (calls.Key, calls.First().Wave.Stands);
            var up = new List<SimEnemy?>();
            clock.Add(comes, () => up.AddRange(stands.Select(stand => SpawnAnimal(animal, stand))));
            foreach (var (_, hit) in calls) clock.Add(hit - WatersongBar, () => up.ForEach(one => one?.Cast(GoesOff(animal))));
            clock.Add(calls.Max(call => call.Hit) + AnimalsLeaveAfter, () => up.ForEach(one => one?.FadeOut()));
            comes += ComesAfterTheOneBefore;
        }
    }

    private SimEnemy? SpawnAnimal(AmtDaryaAnimal animal, AmtDaryaStand stand)
    {
        var (baseId, nameId) = animal switch
        {
            AmtDaryaAnimal.Horse => (BNpcBaseId.Horse, BNpcNameId.Horse),
            AmtDaryaAnimal.Crab => (BNpcBaseId.Crab, BNpcNameId.Crab),
            AmtDaryaAnimal.Turtle => (BNpcBaseId.Turtle, BNpcNameId.Turtle),
            AmtDaryaAnimal.Bomb => (BNpcBaseId.Bomb, BNpcNameId.Bomb),
            _ => (BNpcBaseId.Chicken, BNpcNameId.Chicken),
        };
        return world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: baseId, NameId: nameId, Level: Level, EnemyList: EnemyListMode.Never, Placement: stand.Placement));
    }

    private static EnemyAction GoesOff(AmtDaryaAnimal animal) => animal switch
    {
        AmtDaryaAnimal.Horse => AmtDaryaActions.HorsesLane,
        AmtDaryaAnimal.Crab => AmtDaryaActions.CrabsLane,
        AmtDaryaAnimal.Turtle => AmtDaryaActions.TurtlesLane,
        AmtDaryaAnimal.Bomb => AmtDaryaActions.BombsCone,
        _ => AmtDaryaActions.ChickensCone,
    };

    private void EchoedSerenade(IReadOnlyList<AmtDaryaWave> waves, float bar)
    {
        Bar(bar, ActionId.EchoedSerenade);
        // UNVERIFIED: when in the bar each shows.
        ShowTheOrder(waves, from: bar + 0.9f, every: 2f);
    }

    private void ShowTheOrder(IReadOnlyList<AmtDaryaWave> waves, float from, float every)
    {
        for (var wave = 0; wave < waves.Count; wave++)
        {
            var icon = IconOf(waves[wave].Animal);
            clock.Add(from + wave * every, () => world.PlaceGroundVfx(icon, InTheMiddle.Position));
        }
    }

    internal static uint IconOf(AmtDaryaAnimal animal) => animal switch
    {
        AmtDaryaAnimal.Horse => VfxId.Horse,
        AmtDaryaAnimal.Crab => VfxId.Crab,
        AmtDaryaAnimal.Turtle => VfxId.Turtle,
        AmtDaryaAnimal.Bomb => VfxId.Bomb,
        _ => VfxId.Chicken,
    };

    private void Hydrobullets(float bar, float marks)
    {
        clock.Add(bar, () => darya?.Cast(ActionId.HydrobulletMarks));
        clock.Add(marks, () =>
        {
            MarkEachLiving(LockonId.Hydrobullet);
            AtEachLiving(AmtDaryaActions.Hydrobullet);
        });
    }

    private const float BetweenTheCones = 3.02f;

    // Two cones across from each other out of the middle, and then the other two.
    private void SurgingCurrent(float facing, float bar, EnemyAction? last = null)
    {
        Bar(bar, ActionId.SurgingCurrentBar);
        foreach (var (at, first, cone) in new[]
                 { (bar, facing, AmtDaryaActions.SurgingCurrent), (bar + BetweenTheCones, facing + Geometry.Quarter, last ?? AmtDaryaActions.SurgingCurrent) })
            clock.Add(at, () =>
            {
                FromHelper(cone, new Placement(Vector3.Zero, first));
                FromHelper(cone, new Placement(Vector3.Zero, first + MathF.PI));
            });
    }
}
