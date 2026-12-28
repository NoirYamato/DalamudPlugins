using System.Globalization;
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
        var weaves = steps.SelectMany(step => step.Weaves).Concat(rotation.AsReady).Append(rotation.Hastener).Append(rotation.BurstOn).Where(action => action != 0).ToHashSet();

        Assert.Multiple(() =>
        {
            Assert.That(rounds.Where(action => Row(action).ActionCategory is not (Spell or Weaponskill)), Is.Empty, "not on the global cooldown");
            Assert.That(weaves.Where(action => Row(action).ActionCategory != Ability), Is.Empty, "no ability");
            Assert.That(rounds.Concat(weaves).Where(action => !Natives.Data.CanUse((byte)job, action)), Is.Empty, "another job's");
            Assert.That(rounds.Concat(weaves).Where(action => Row(action).ClassJobLevel > level), Is.Empty, "of a higher level");
            Assert.That(rounds.Concat(weaves).Intersect(Movers), Is.Empty, "leaves its user somewhere else");
            Assert.That(steps.Select(step => step.Weaves.Length), Has.All.LessThanOrEqualTo(2));
            Assert.That(rotation.OnTheMove, Is.Unique);
            Assert.That(rotation.AsReady, Is.Unique);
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
            foreach (var press in Presses(level, 600f, seat)) used[press.Job].Add(press.Action);

        Assert.Multiple(() =>
        {
            foreach (var job in Jobs)
            {
                var rotation = JobRotations.Of((byte)job, level)!;
                var listed = Strings(rotation).SelectMany(steps => steps).SelectMany(step => step.Weaves.Append(step.Action)).Concat(rotation.AsReady).ToHashSet();
                Assert.That(listed.Except(used[job]).Select(action => $"{action} {Row(action).Name}"), Is.Empty, $"{job}: never used");
            }
        });
    }

    private const uint DragonKick = 74, Bootshine = 53, LeapingOpo = 36945, TrueStrike = 54, TwinSnakes = 61, RisingRaptor = 36946, SnapPunch = 56,
        Demolish = 66, PouncingCoeurl = 36947, PerfectBalance = 69, WindsReply = 36949, FiresReply = 36950;

    // Dragon Kick and Leaping Opo want the first form, Twin Snakes and Rising Raptor the second, Demolish and Pouncing Coeurl the third, and each
    // brings on the next; a blitz and Fire's Reply leave any, as Perfect Balance does for three.
    [Test]
    public void AMonkIsAlwaysInTheFormItNeeds([ValueSource(nameof(Levels))] byte level)
    {
        int? form = null;
        var free = 0;
        var broken = new List<string>();
        foreach (var (_, time, action) in Presses(level, 400f, PartyRole.OffTank).Where(press => press.Job == JobId.Monk))
        {
            int? wants = action switch
            {
                DragonKick or Bootshine or LeapingOpo => 0,
                TrueStrike or TwinSnakes or RisingRaptor => 1,
                SnapPunch or Demolish or PouncingCoeurl => 2,
                _ => null,
            };
            if (action == PerfectBalance) free = 3;
            else if (wants is { } wanted)
            {
                if (free == 0 && form is { } stands && stands != wanted) broken.Add($"{time} {Row(action).Name}");
                if (free > 0) free--;
                else form = (wanted + 1) % 3;
            }
            else if (action != WindsReply && Row(action).ActionCategory == Weaponskill) form = null;
        }
        Assert.That(broken, Is.Empty);
    }

    // A lily every 20 seconds, however often the white mage has to walk.
    [Test]
    public void AWhiteMageSpendsNoLilyItCantHave([ValueSource(nameof(Levels))] byte level)
    {
        const uint afflatusSolace = 16531, afflatusRapture = 16534;
        var lilies = Presses(level, 300f, PartyRole.OffTank, world =>
        {
            for (var i = 0; i < 40; i++)
            {
                var side = i % 2 == 0 ? 10f : -10f;
                world.Events.Add(5f + 7f * i, () => world.Party.Get(PartyRole.RegenHealer)!.MoveTo(new Vector3(side, 0f, 4f), 6f));
            }
        }).Where(press => press.Job == JobId.WhiteMage && press.Action is afflatusSolace or afflatusRapture).ToList();

        Assert.That(lilies, Has.Count.GreaterThan(8));
        for (var i = 0; i < lilies.Count; i++) Assert.That(lilies[i].Time, Is.GreaterThan(20f * (i + 1)), $"lily {i + 1}");
    }

    // On a boss in the middle that everybody stands at.
    private static List<(JobId Job, float Time, uint Action)> Presses(byte level, float seconds, PartyRole player, Action<SimWorld>? timeline = null)
    {
        var run = TimelineRun.Execute(world =>
        {
            world.SpawnEnemy(new EnemySpawnConfig(TeaP1Constants.P1BNpcBaseId.LivingLiquid, Targetable: true));
            foreach (var member in world.Party.AllMembers()) member.SetPosition(new Vector3(0f, 0f, 4f));
            world.Events.Add(seconds, () => { });
            timeline?.Invoke(world);
        }, new TimelineRunOptions { Phase = DutyOfLevel[level], PlayerRole = player, Configure = config => config.BotRotations = true });
        Assert.That(run.Warnings, Is.Empty);
        var jobs = PartyPresets.Standard.ToDictionary(preset => preset.Name, preset => (JobId)preset.ClassJob);
        return run.Rows.Where(row => row["kind"] == "ability" && jobs.ContainsKey(row["actor_name"]))
            .Select(row => (jobs[row["actor_name"]], float.Parse(row["t"], CultureInfo.InvariantCulture), uint.Parse(row["id"]))).ToList();
    }

    private static IEnumerable<RotationStep[]> Strings(JobRotation rotation) => [rotation.Opener, .. rotation.Bursts, .. rotation.Loop];

    private static ActionRow Row(uint action) => Natives.Data.Action(action)!;
}
