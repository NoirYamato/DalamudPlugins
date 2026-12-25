using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P4BlueScreen;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopP4Constants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Either side of the Wave Cannons. Omega stands as P3 leaves him until 3.0, shuts down on his last point of health, and is
// back in full at 10.1; a melee limit break 3 has to land on him from then until his Blue Screen's bar ends at 65.1, or the
// Blue Screen wipes the party at 66.2.
public class TopP4BlueScreenRebootTests
{
    private const float ShutsDown = 3f, Back = 10.1f, BlueScreenGoesOff = 65.1f, BlueScreenHits = 66.2f;

    private static uint LimitBreak3(PartyRole seat) => LimitBreakHandler.ActionId(PartyPresets.Standard[(int)seat].ClassJob, 3);

    private static SimEnemy? Omega(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>().LastOrDefault(e => e.BNpcBaseId == TopP3Constants.OmegaP3);

    private static ScenarioRun Whole(Action<ScenarioProbe> probe, Action<TopP4BlueScreenStateOverrides>? tweak = null, PartyRole player = MainTank)
        => ScenarioRun.Execute(typeof(TopP4BlueScreenScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            Configure = config => config.SuppressBgm = false,
            Overrides = o => tweak?.Invoke((TopP4BlueScreenStateOverrides)o),
            Probe = probe,
        });

    private static IReadOnlyList<Dictionary<string, string>> Rows(out string omega)
    {
        SimTimeline? timeline = null;
        string? id = null;
        var run = Whole(p =>
        {
            timeline ??= p.Fake.Timeline;
            id ??= Omega(p)?.EntityId.ToString("X8");
        });
        Assert.That(run.Passed, run.ToString);
        omega = id!;
        return timeline!.Rows;
    }

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    [Test]
    public void OmegaShutsDownAndIsBackInFull()
    {
        var rows = Rows(out var omega);
        var actions = rows.Where(r => r["kind"] == "ability" && r["actor"] == omega).Select(r => (r["id"], At: Time(r))).Where(a => a.At < 19f).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(actions.Select(a => a.Item1), Is.EqualTo(new[] { $"{P4ActionId.ShutsDown}", $"{P4ActionId.Reboots}", $"{P4ActionId.TakesTheMiddle}" }));
            Assert.That(actions.Select(a => a.At), Is.EqualTo(new[] { 3.1f, 10.2f, 18.3f }).Within(0.05f));
            Assert.That(rows.Where(r => r["kind"] == "status_gain" && r["actor"] == omega && r["id"] == $"{InfiniteLimit}").Select(Time),
                Is.EqualTo(new[] { Back }).Within(0.1f), "Infinite Limit comes with the reboot");
        });
    }

    // On the player's client as in the fight: there to be hit until he shuts down, out of reach until he is back, and out
    // of it again as his Blue Screen goes off.
    [TestCase(ShutsDown - 0.5f, true)]
    [TestCase(ShutsDown + 0.1f, false)]
    [TestCase(Back - 0.1f, false)]
    [TestCase(Back + 0.1f, true)]
    [TestCase(BlueScreenGoesOff - 0.1f, true)]
    [TestCase(BlueScreenGoesOff + 0.1f, false)]
    public void OmegaIsTargetableOnlyWhileHeStands(float at, bool targetable)
    {
        bool? was = null;
        var run = Whole(p =>
        {
            if (p.Crossed(at)) was = Omega(p)!.Targetable;
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(was, Is.EqualTo(targetable));
    }

    [Test]
    public void TheArenaTurnsAsHeShutsDownAndTheShellGoesAtTheEnd()
    {
        var rows = Rows(out _);
        var weathers = rows.Where(r => r["kind"] == "weather").ToList();
        var shell = rows.Where(r => r["kind"] == "map_effect" && r["id"] == $"{ArenaMapEffect.Shell}").ToList();
        Assert.Multiple(() =>
        {
            Assert.That(weathers.Select(r => r["id"]), Is.EqualTo(new[] { $"{TopP4Constants.Weather}", $"{RebootedWeather}" }));
            Assert.That(Time(weathers[^1]), Is.InRange(7f, 8f));
            Assert.That(shell.Select(r => r["detail"].Split("flags=")[1]), Is.EqualTo(new[] { "0x20001", "0x80004" }));
            Assert.That(shell.Select(Time), Is.EqualTo(new[] { 5f, 67.1f }).Within(0.05f));
        });
    }

    [Test]
    public void TheMusicStopsAsTheBlueScreenGoesOff()
    {
        var music = Rows(out _).Where(r => r["kind"] == "bgm").ToList();
        Assert.That(music.Select(r => r["id"]), Is.EqualTo(new[] { $"{TopP4Constants.Bgm}", $"{NoBgm}" }));
        Assert.That(Time(music[^1]), Is.EqualTo(BlueScreenGoesOff).Within(0.05f));
    }

    [Test]
    public void SuppressedMusicStaysOutOfItToTheEnd()
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(typeof(TopP4BlueScreenScenario), 0, 1, new ScenarioRunOptions
        {
            Configure = config => config.SuppressBgm = true,
            Probe = p => timeline ??= p.Fake.Timeline,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(timeline!.Rows.Where(r => r["kind"] == "bgm"), Is.Empty);
    }

    // The phase opens on more actors than the game makes in its first frames, and a cast from one it never made shows nothing.
    [Test]
    public void EveryLaserGoesOutFromAnActorTheClientHas()
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(typeof(TopP4BlueScreenScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            SpawnFrames = (2, 2),
            SpawnsPerFrame = FakeBattleCharas.GameSpawnsPerFrame,
            Probe = p => timeline ??= p.Fake.Timeline,
        });
        Assert.That(run.Passed, run.ToString);
        int Sent(uint actionId) => timeline!.Rows.Count(r => r["kind"] == "ability" && r["id"] == $"{actionId}");
        Assert.Multiple(() =>
        {
            Assert.That(Sent(P4ActionId.StackMarker), Is.EqualTo(6), "stack markers");
            Assert.That(Sent(P4ActionId.LineStack), Is.EqualTo(6), "line stacks");
            Assert.That(Sent(P4ActionId.WaveCannonBeam), Is.EqualTo(24), "beams");
            Assert.That(Sent(P4ActionId.WaveCannonRepeat), Is.EqualTo(24), "repeats");
        });
    }

    // As in the fight: one of the zone's unseen helpers, in the middle.
    [Test]
    public void EachStackMarkerComesFromAPooledHelperInTheMiddle()
    {
        var casters = new Dictionary<string, SimEnemy>();
        SimTimeline? timeline = null;
        var run = Whole(p =>
        {
            timeline ??= p.Fake.Timeline;
            foreach (var enemy in p.World.Children.OfType<SimEnemy>()) casters[enemy.EntityId.ToString("X8")] = enemy;
        });
        Assert.That(run.Passed, run.ToString);
        var markers = timeline!.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{P4ActionId.StackMarker}").ToList();
        Assert.That(markers, Has.Count.EqualTo(6));
        Assert.Multiple(() =>
        {
            var configs = markers.Select(r => casters[r["actor"]].SpawnConfig).ToList();
            Assert.That(configs.Select(c => c.Visibility), Has.All.EqualTo(SpawnVisibility.InvisibleHelper));
            Assert.That(configs.Select(c => c.BNpcBaseId), Has.All.EqualTo(OmegaHelper));
            Assert.That(configs.Select(c => c.Level), Has.All.EqualTo(1), "the pool's");
            Assert.That(markers.Select(r => r["actor"]).Take(2), Is.Unique);
            Assert.That(markers.Select(r => (float.Parse(r["x"], CultureInfo.InvariantCulture), float.Parse(r["z"], CultureInfo.InvariantCulture))),
                Has.All.EqualTo((100f, 100f)), "the middle");
        });
    }

    [Test]
    public void EachStackMarkerPlaysUntilItsLineStack()
    {
        var rows = Rows(out _);
        var markers = rows.Where(r => r["kind"] == "ability" && r["id"] == $"{P4ActionId.StackMarker}").ToList();
        var stacks = rows.Where(r => r["kind"] == "ability" && r["id"] == $"{P4ActionId.LineStack}").Select(Time).ToList();
        Assert.That(markers, Has.Count.EqualTo(6));
        Assert.Multiple(() =>
        {
            for (var i = 0; i < markers.Count; i++)
                Assert.That(Time(markers[i]) + float.Parse(markers[i]["anim_lock"], CultureInfo.InvariantCulture), Is.EqualTo(stacks[i]).Within(0.2f));
        });
    }

    [Test]
    public void TheFirstMeleePressesTheLimitBreakOnHimAsHeComesBack()
    {
        TopP6LimitBreakPress? press = null;
        var gauges = new List<float>();
        ulong omega = 0;
        var run = Whole(p =>
        {
            var limitBreaks = ((TopP4BlueScreenScenario)p.Game.ActiveScenario!).LimitBreaks!;
            foreach (var at in new[] { 1f, 15.5f, 60f })
                if (p.Crossed(at)) gauges.Add(limitBreaks.Gauge);
            if (!p.Crossed(16f)) return;
            press = limitBreaks.Presses.Single();
            omega = Omega(p)!.GameObjectId;
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(press!.Seat, Is.EqualTo(MeleeDpsA));
            Assert.That(press.Is(TopP6LimitBreakKind.Melee), Is.True);
            Assert.That(press.TargetId, Is.EqualTo(omega));
            Assert.That(press.CastStartedAt, Is.InRange(Back, Back + 1f));
            Assert.That(gauges, Is.EqualTo(new[] { 3f, 0f, 0.33f }).Within(0.06f), "full as he shuts down, spent, and filling again");
        });
    }

    [Test]
    public void TheSettingGivesItToTheSecondMelee()
    {
        PartyRole? seat = null;
        var run = Whole(p =>
        {
            if (p.Crossed(16f)) seat = ((TopP4BlueScreenScenario)p.Game.ActiveScenario!).LimitBreaks!.Presses.Single().Seat;
        }, o => o.LimitBreakSeat = MeleeDpsB);
        Assert.That(run.Passed, run.ToString);
        Assert.That(seat, Is.EqualTo(MeleeDpsB));
    }

    private static NegativeRun<TopP4BlueScreenScenario> AHumanWhoOwesIt()
        => Negative<TopP4BlueScreenScenario>(MeleeDpsA).Overrides<TopP4BlueScreenStateOverrides>(o => o.PlayerPressesItsOwnLimitBreaks = true);

    [Test]
    public void LeavingItUnpressedWipesToTheBlueScreen()
        => AHumanWhoOwesIt().ShouldKill(P4ActionId.BlueScreenHit, PerRole.All);

    // It would have landed on nobody: he is out of reach as its bar ends.
    [Test]
    public void OnePressedBeforeHeShutsDownWipesToTheBlueScreen()
        => AHumanWhoOwesIt()
            .At(1.5f, p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MeleeDpsA), () => Omega(p)))
            .ShouldKill(P4ActionId.BlueScreenHit, PerRole.All);

    [Test]
    public void OneOnSomeoneElseWipesToTheBlueScreen()
        => AHumanWhoOwesIt()
            .At(11f, p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MeleeDpsA), () => p.Member(MainTank)))
            .ShouldKill(P4ActionId.BlueScreenHit, PerRole.All);

    [Test]
    public void OneThatWouldLandAfterTheBarWipesToTheBlueScreen()
        => AHumanWhoOwesIt()
            .At(61f, p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MeleeDpsA), () => Omega(p)))
            .ShouldKill(P4ActionId.BlueScreenHit, PerRole.All);

    [TestCase(10.3f)]
    [TestCase(59f)]
    public void AHumanPressingItOnHimWhileHeStandsLosesNobody(float at)
    {
        var run = Whole(p =>
        {
            if (p.Crossed(at)) TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MeleeDpsA), () => Omega(p));
        }, o => o.PlayerPressesItsOwnLimitBreaks = true, MeleeDpsA);
        Assert.That(run.Passed, run.ToString);
    }

    // Only "Resolve your own actions" plays a player's limit break in the sim, so with it off the run presses for them.
    [TestCase(false, 1)]
    [TestCase(true, 0)]
    public void APlayerWhoseActionsAreNotResolvedHasItPressedForThem(bool resolvesItsOwnActions, int pressedForThem)
    {
        int? pressed = null;
        ScenarioRun.Execute(typeof(TopP4BlueScreenScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            UserActionsEnabled = resolvesItsOwnActions,
            Takeovers = [new Takeover(10f, null)],
            Probe = p =>
            {
                if (p.Crossed(16f)) pressed = ((TopP4BlueScreenScenario)p.Game.ActiveScenario!).LimitBreaks!.Presses.Count;
            },
        });
        Assert.That(pressed, Is.EqualTo(pressedForThem));
    }

    // The bots hit him from where they will take their rows, and are on them before the lines aim.
    [Test]
    public void TheBotsStandOnHimUntilTheWaveCannon()
    {
        var radii = new Dictionary<float, List<float>>();
        var run = Whole(p =>
        {
            foreach (var at in new[] { 2.9f, 18.5f, 24.4f })
                if (p.Crossed(at))
                    radii[at] = PerRole.All.Where(r => r != MainTank).Select(r => p.Member(r)!.Position).Select(at => new Vector2(at.X, at.Z).Length()).ToList();
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(radii[2.9f], Is.All.InRange(5.5f, 6.5f));
            Assert.That(radii[18.5f], Is.All.InRange(5.5f, 6.5f));
            Assert.That(radii[24.4f], Is.All.InRange(13f, 14f));
        });
    }
}
