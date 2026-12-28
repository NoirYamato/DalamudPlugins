using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Tests;

// The tables: every button in them is one the job has at the level it is synced to, and comes up on a boss that stands still.
public class JobRotationsTests
{
    private const uint Spell = 2, Weaponskill = 3, Ability = 4;

    // Onslaught, Primal Rend and Ruination, Intervene, Elusive Jump, Spineshatter and Dragonfire Dive, Stardiver, Winged Glide,
    // Thunderclap, Repelling Shot, Aetherial Manipulation.
    private static readonly uint[] Movers = [7386, 25753, 36925, 16461, 94, 95, 96, 16480, 36951, 25762, 112, 155];

    private static readonly Dictionary<byte, IPhase> DutyOfLevel = new() { [70] = UwuZone.Garuda, [80] = TeaZone.P3, [90] = TopZone.P6, [100] = FruZone.P1 };
    private static readonly byte[] Levels = [70, 80, 90, 100];
    private static readonly JobId[] Jobs = PartyPresets.Standard.Select(preset => (JobId)preset.ClassJob).ToArray();

    [SetUp]
    public void InstallTheFakes() => FakeGame.Install();

    [Test]
    public void EveryButtonIsOneTheJobHasAtItsLevel([ValueSource(nameof(Jobs))] JobId job, [ValueSource(nameof(Levels))] byte level)
    {
        var rotation = JobRotations.Of((byte)job, level)!;
        var steps = Strings(rotation).SelectMany(steps => steps).ToList();
        var rounds = steps.Select(step => step.Action).Concat(steps.Select(step => step.Otherwise)).Append(rotation.Fallback).Concat(rotation.OnTheMove)
            .Where(action => action != 0).ToHashSet();
        var weaves = steps.SelectMany(step => step.Weaves).Append(rotation.Hastener).Append(rotation.BurstOn).Where(action => action != 0).ToHashSet();

        Assert.Multiple(() =>
        {
            Assert.That(rounds.Where(action => Row(action).ActionCategory is not (Spell or Weaponskill)), Is.Empty, "not on the global cooldown");
            Assert.That(weaves.Where(action => Row(action).ActionCategory != Ability), Is.Empty, "no ability");
            Assert.That(rounds.Concat(weaves).Where(action => !Natives.Data.CanUse((byte)job, action)), Is.Empty, "another job's");
            Assert.That(rounds.Concat(weaves).Where(action => Row(action).ClassJobLevel > level), Is.Empty, "of a higher level");
            Assert.That(rounds.Concat(weaves).Intersect(Movers), Is.Empty, "leaves its user somewhere else");
            Assert.That(steps.Select(step => step.Weaves.Length), Has.All.LessThanOrEqualTo(2));
            Assert.That(rotation.OnTheMove, Is.Unique);
        });
    }

    [Test]
    public void NoLevelLeavesAStringEmpty([ValueSource(nameof(Jobs))] JobId job, [ValueSource(nameof(Levels))] byte level)
    {
        var rotation = JobRotations.Of((byte)job, level)!;
        Assert.That(rotation.Loop, Is.Not.Empty.And.All.Not.Empty);
        Assert.That(rotation.Bursts, Has.All.Not.Empty);
    }

    [Test]
    public void AJobNoPresetSeatsHasNone() => Assert.That(JobRotations.Of((byte)JobId.Samurai, 100), Is.Null);

    // On a boss that stands still for ten minutes, but for what stands in for something else.
    [Test]
    public void EveryButtonComesUp([ValueSource(nameof(Levels))] byte level)
    {
        // The player's own seat has no bot, so two runs show all eight.
        var used = Jobs.ToDictionary(job => job, _ => new HashSet<uint>());
        foreach (var seat in new[] { PartyRole.MainTank, PartyRole.OffTank })
        {
            var run = TimelineRun.Execute(world =>
            {
                world.SpawnEnemy(new EnemySpawnConfig(TeaP1Constants.P1BNpcBaseId.LivingLiquid, Targetable: true));
                foreach (var member in world.Party.AllMembers()) member.SetPosition(new Vector3(0f, 0f, 4f));
                world.Events.Add(600f, () => { });
            }, new TimelineRunOptions { Phase = DutyOfLevel[level], PlayerRole = seat, Configure = config => config.BotRotations = true });
            Assert.That(run.Warnings, Is.Empty);
            foreach (var preset in PartyPresets.Standard)
                used[(JobId)preset.ClassJob].UnionWith(run.Rows.Where(row => row["kind"] == "ability" && row["actor_name"] == preset.Name)
                    .Select(row => uint.Parse(row["id"])));
        }

        Assert.Multiple(() =>
        {
            foreach (var job in Jobs)
            {
                var listed = Strings(JobRotations.Of((byte)job, level)!).SelectMany(steps => steps).SelectMany(step => step.Weaves.Append(step.Action)).ToHashSet();
                Assert.That(listed.Except(used[job]).Select(action => $"{action} {Row(action).Name}"), Is.Empty, $"{job}: never used");
            }
        });
    }

    private static IEnumerable<RotationStep[]> Strings(JobRotation rotation) => [rotation.Opener, .. rotation.Bursts, .. rotation.Loop];

    private static ActionRow Row(uint action) => Natives.Data.Action(action)!;
}
