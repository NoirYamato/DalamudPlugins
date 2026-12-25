using System.Globalization;
using System.Numerics;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ass.Gladiator;
using AnoMech.Scenarios.Ass.Silkie;

namespace AnoMech.Tests;

// The sign of Sculptor's Passion and of Slippery Soap runs from its caster's body to a player, so nothing of it shows from a
// caster the client doesn't draw: a helper with a body casts it, where the boss stands.
public class AssLineSignTests
{
    [Test]
    public void PassionsSignComesFromABodyWhereHeStands()
    {
        var casters = new Casters();
        var run = AssGladiatorScenarioTests.Play(null, Random.Shared.Next(), probe: casters.Look);
        casters.AreDrawnWhere(AssGladiatorConstants.BNpcBaseId.Gladiator, run.Rows, AssGladiatorConstants.ActionId.PassionGoesAt, 2, run.Seats.Keys);
    }

    [Test]
    public void SoapsSignComesFromABodyWhereSheStands()
    {
        var casters = new Casters();
        var run = AssSilkieScenarioTests.Play(null, Random.Shared.Next(), probe: casters.Look);
        casters.AreDrawnWhere(AssSilkieConstants.BNpcBaseId.Silkie, run.Rows, AssSilkieConstants.ActionId.SoapGoesAt, 3, run.Seats.Keys);
    }

    private sealed class Casters
    {
        private readonly Dictionary<string, SimEnemy> enemies = [];
        private readonly List<(float At, SimEnemy Enemy, Vector3 Stands)> stood = [];

        public void Look(ScenarioProbe p)
        {
            foreach (var enemy in p.World.Children.OfType<SimEnemy>())
            {
                enemies[enemy.EntityId.ToString("X8")] = enemy;
                stood.Add((p.Time, enemy, enemy.Position));
            }
        }

        public void AreDrawnWhere(uint boss, IReadOnlyList<Dictionary<string, string>> rows, uint sign, int times, ICollection<string> seats)
        {
            var signs = rows.Where(r => r["kind"] == "ability" && r["id"] == $"{sign}").ToList();
            Assert.That(signs, Has.Count.EqualTo(times));
            Assert.Multiple(() =>
            {
                foreach (var one in signs)
                {
                    var config = enemies[one["actor"]].SpawnConfig;
                    Assert.That((config.BNpcBaseId, config.Visibility, config.ModelCharaId, config.Targetable, config.EnemyList),
                        Is.EqualTo((BossRoom.HelperBase, SpawnVisibility.Visible, EnemySpawnConfig.UnseenBody, false, EnemyListMode.Never)));
                    Assert.That(seats, Does.Contain(one["target"]));
                    var at = float.Parse(one["t"], CultureInfo.InvariantCulture);
                    Vector3 Stands(Func<SimEnemy, bool> which) => stood.Where(s => s.At >= at && which(s.Enemy)).MinBy(s => s.At).Stands;
                    Assert.That(Vector3.Distance(Stands(e => e == enemies[one["actor"]]), Stands(e => e.SpawnConfig.BNpcBaseId == boss)), Is.LessThan(0.1f), $"at {at}");
                }
            });
        }
    }
}
