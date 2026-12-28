using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Tests;

// The client has an actor only some frames after its spawn packet and drops what is sent to it before. Every enemy of
// every fight on the menu still shows the target the sim has it on, and whether it can be targeted, whenever either was
// given. A human or a demihuman also spawns with the gear and body it is built from. It also makes only so many a frame,
// and none that a fight spawns is given up on before the client has made it, however many spawn at once. Played from the
// pull with each strat, and from each later start.
public class ShownEnemiesTests
{
    private const string SetTarget = "0x32";

    // An enemy shown wrong this long was never shown right: an order given inside a frame is on the wire by its end.
    private const int FramesOff = 3;

    [TestCaseSource(typeof(ScenarioCatalogTests), nameof(ScenarioCatalogTests.ScenarioStrats))]
    public void FromThePull(Type scenarioType, int strat)
        => Assert.That(NeverShown(scenarioType, strat, new ScenarioRunOptions()), Is.Empty);

    [TestCaseSource(typeof(StartFromTests), nameof(StartFromTests.LaterStarts))]
    public void FromALaterStart(Type scenarioType, string part)
        => Assert.That(NeverShown(scenarioType, 0, new ScenarioRunOptions { Overrides = StartFromTests.From(part) }), Is.Empty);

    // Its target given on the frame it spawns at 1.0, 8 frames before the client has it. Only the last one given goes
    // out, on the frame the client has it.
    [Test]
    public void ATargetGivenBeforeTheClientHasTheEnemyIsShownOnceItDoes([Values] bool changedMeanwhile)
    {
        Dictionary<string, PartyRole> seats = [];
        var run = TimelineRun.Execute(world =>
        {
            SimEnemy? boss = null;
            world.Events.Add(0.5f, () => seats = TimelineRun.Seats(world));
            world.Events.Add(0.5f, () => ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = (8, 8));
            world.Events.Add(1f, () =>
            {
                boss = world.SpawnEnemy(new EnemySpawnConfig(P1BNpcBaseId.LiquidHand));
                boss!.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false);
            });
            if (changedMeanwhile) world.Events.Add(1.05f, () => boss!.SetTarget(world.Party.Get(PartyRole.OffTank), follow: false));
            world.Events.Add(2f, () => { });
        }, new TimelineRunOptions { Phase = TeaZone.P1 });

        Assert.That(run.Passed, run.ToString);
        var shown = run.Rows.Where(row => row["kind"] == "ac_target" && row["id"] == SetTarget).ToList();
        Assert.That(shown.Select(row => seats[row["target"]]), Is.EqualTo(new[] { changedMeanwhile ? PartyRole.OffTank : PartyRole.MainTank }));
        Assert.That(float.Parse(shown[0]["t"], CultureInfo.InvariantCulture), Is.EqualTo(1f + 8 * ScenarioRun.FrameSeconds).Within(0.05f));
    }

    // The enemy is there from 1.0; what it is on spawns at 2.0 and is there 8 frames later.
    [Test]
    public void ATargetTheClientDoesNotHaveYetIsShownOnceItDoes()
    {
        var run = TimelineRun.Execute(world =>
        {
            SimEnemy? boss = null;
            world.Events.Add(1f, () => boss = world.SpawnEnemy(new EnemySpawnConfig(P1BNpcBaseId.LiquidHand)));
            world.Events.Add(1.5f, () => ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = (8, 8));
            world.Events.Add(2f, () => boss!.SetTarget(world.SpawnEnemy(new EnemySpawnConfig(P1BNpcBaseId.LivingLiquid)), follow: false));
            world.Events.Add(3f, () => { });
        }, new TimelineRunOptions { Phase = TeaZone.P1 });

        Assert.That(run.Passed, run.ToString);
        var shown = run.Rows.Single(row => row["kind"] == "ac_target" && row["id"] == SetTarget);
        Assert.That(shown["target"], Is.EqualTo(run.Spawned(P1BNpcBaseId.LivingLiquid).Single()));
        Assert.That(float.Parse(shown["t"], CultureInfo.InvariantCulture), Is.EqualTo(2f + 8 * ScenarioRun.FrameSeconds).Within(0.05f));
    }

    // Said on the frame it spawns, 8 frames before the client has it, whatever its spawn asked for.
    [Test]
    public void WhetherItCanBeTargetedSaidBeforeTheClientHasTheEnemyHoldsOnceItDoes([Values] bool targetable)
    {
        var shown = new List<bool>();
        var run = TimelineRun.Execute(world =>
        {
            SimEnemy? boss = null;
            world.Events.Add(0.5f, () => ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = (8, 8));
            world.Events.Add(1f, () =>
            {
                boss = world.SpawnEnemy(new EnemySpawnConfig(P1BNpcBaseId.LiquidHand, Targetable: !targetable));
                boss!.SetTargetable(targetable);
            });
            world.Events.Add(2f, () => shown.Add(ShownTargetable(boss!)));
        }, new TimelineRunOptions { Phase = TeaZone.P1 });

        Assert.That(run.Passed, run.ToString);
        Assert.That(shown, Is.EqualTo(new[] { targetable }));
    }

    // Its name is orange until the server says someone of the party struck it, which nothing says in a run.
    [Test]
    public void AnEnemyIsThePlayersFromTheFrameTheClientHasIt([Values] bool engaged)
    {
        var run = TaggerOf(new EnemySpawnConfig(P1BNpcBaseId.LiquidHand, Engaged: engaged));

        Assert.That(run, Is.EqualTo(((FakeBattleCharas)Natives.BattleCharas).Player.EntityId));
    }

    [TestCase(false, SpawnVisibility.Visible)]
    [TestCase(true, SpawnVisibility.InvisibleHelper)]
    public void AnAllyAndAnUnseenHelperAreNobodys(bool hostile, SpawnVisibility visibility)
        => Assert.That(TaggerOf(new EnemySpawnConfig(P1BNpcBaseId.LiquidHand, IsHostile: hostile, Visibility: visibility)), Is.Zero);

    // Who the client has as the first to strike an enemy, a frame after it has it.
    private static uint TaggerOf(EnemySpawnConfig config)
    {
        uint? tagger = null;
        var run = TimelineRun.Execute(world =>
        {
            SimEnemy? enemy = null;
            world.Events.Add(0.5f, () => ((FakeBattleCharas)Natives.BattleCharas).PacketSpawnFrames = (8, 8));
            world.Events.Add(1f, () => enemy = world.SpawnEnemy(config));
            world.Events.Add(1f + 10 * ScenarioRun.FrameSeconds, () => tagger = ((FakeBattleCharas)Natives.BattleCharas).ActorAt(enemy!.Proxy!.Slot)!.Tagger.ObjectId);
        }, new TimelineRunOptions { Phase = TeaZone.P1 });

        Assert.That(run.Passed, run.ToString);
        return tagger!.Value;
    }

    private static bool ShownTargetable(SimEnemy enemy) => (enemy.Proxy!.TargetableStatus & 0x01) != 0;

    private const byte Human = 1;
    private const byte Demihuman = 2;

    // The client builds these two from the gear and body in their spawn, and from nothing else.
    private static bool IsUndressed(SimEnemy enemy)
    {
        if (enemy.Proxy is not { Appearance: null }) return false;
        var model = enemy.SpawnConfig.ModelCharaId != 0 ? enemy.SpawnConfig.ModelCharaId : Natives.Data.BNpcBase(enemy.BNpcBaseId)?.ModelChara ?? 0;
        return Natives.Data.ModelChara(model)?.Type is Human or Demihuman;
    }

    private static List<string> NeverShown(Type scenarioType, int strat, ScenarioRunOptions options)
    {
        var shown = new Dictionary<string, string>();
        var off = new Dictionary<(SimEnemy Enemy, string What), int>();
        var never = new List<string>();
        var undressed = new HashSet<SimEnemy>();
        var waitedFor = new HashSet<SimEnemy>();
        var read = 0;
        var run = ScenarioRun.Execute(scenarioType, strat, 1, options with
        {
            SpawnFrames = (2, 6),
            SpawnsPerFrame = FakeBattleCharas.GameSpawnsPerFrame,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                waitedFor.UnionWith(p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.PacketSpawnPending));
                foreach (var enemy in waitedFor.Where(enemy => enemy.PacketSpawnFailed))
                    never.Add(string.Create(CultureInfo.InvariantCulture, $"{enemy.SpawnConfig.BNpcBaseId} at {p.Time:F2}: given up on before the client had it"));
                waitedFor.RemoveWhere(enemy => !enemy.PacketSpawnPending);
                for (var rows = p.Fake.Timeline.Rows; read < rows.Count; read++)
                {
                    var row = rows[read];
                    if (row["kind"] == "spawn") shown[row["actor"]] = "";
                    else if (row["kind"] == "ac_target" && row["id"] == SetTarget) shown[row["actor"]] = row["target"];
                }
                foreach (var enemy in p.World.Children.OfType<SimEnemy>())
                {
                    if (enemy.PacketSpawnPending || !enemy.IsActive) continue;
                    if (IsUndressed(enemy) && undressed.Add(enemy)) never.Add(string.Create(CultureInfo.InvariantCulture, $"{enemy.DisplayName} at {p.Time:F2}: neither gear nor body"));
                    Hold(enemy, "targetable", enemy.Targetable.ToString(), ShownTargetable(enemy).ToString());
                    if (enemy.Target is SimNpc { PacketSpawnPending: true }) continue;
                    Hold(enemy, "on", enemy.Target is { IsActive: true } target ? target.EntityId.ToString("X8") : "",
                        shown.GetValueOrDefault(enemy.EntityId.ToString("X8"), ""));
                }

                void Hold(SimEnemy enemy, string what, string held, string shownAs)
                {
                    if (held == shownAs)
                    {
                        off.Remove((enemy, what));
                        return;
                    }
                    var frames = off[(enemy, what)] = off.GetValueOrDefault((enemy, what)) + 1;
                    if (frames == FramesOff)
                        never.Add(string.Create(CultureInfo.InvariantCulture, $"{enemy.DisplayName} at {p.Time:F2}: {what} '{held}', shown '{shownAs}'"));
                }
            },
        });
        Assert.That(run.Failure, Is.Null);
        return never;
    }
}
