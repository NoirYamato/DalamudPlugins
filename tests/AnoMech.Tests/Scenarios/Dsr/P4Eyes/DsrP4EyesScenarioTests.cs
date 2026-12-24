using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P4Eyes;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P4Eyes.DsrP4Constants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Times are the phase's clock, whose 0 is the eyes moving out; a whole run starts 12 s before it.
//
//    3.03 both Souls, the party stacked on Alphinaud. 10.25 Resentment. 15.64 Hatebound, the orbs at 19.26, the chains
//         at 19.39: pinned MT, H1, M1 and R1 red, so OT and M2 are dealt blue and trade with H1 and R1 in the middle
//         from 21.29.
//   26.8  the yellow orbs pop on the tanks (east) and the melee (west); each passes its red on, MT to H1, OT to H2,
//         M1 to R1, M2 to R2. 32.7 the blue orbs: H1 NE, H2 SE, R1 NW, R2 SW.
//   45.50 dives on R1 (far north) and H1 (near north): MT relieves R1 and OT H1. 50.63 on MT and R2 (far south): M1 and
//         M2. 55.76 on OT (near north) and H2 (near south): R1 and H1. 60.88 on M1 and M2, the far ones.
//   61.46 the red eye falls; 64.71 the blue eye's Steep in Rage, landing at 70.71; 71.8 it falls.
public class DsrP4EyesScenarioTests
{
    private const float RunZero = 12f;

    internal static void Pin(DsrP4EyesStateOverrides o)
    {
        foreach (var role in PerRole.All)
            o.FirstChain[role] = role is MainTank or RegenHealer or MeleeDpsA or PhysRangedDps ? DsrP4Chain.Red : DsrP4Chain.Blue;
        o.MarkedForFriendship = CasterDps;
        o.FirstDive = DsrP4DivePair.BothNorth;
        o.SecondDive = DsrP4DivePair.BothFar;
        o.ThirdDive = DsrP4DivePair.BothNear;
        o.FourthDive = DsrP4DivePair.BothFar;
    }

    private static NegativeRun<DsrP4EyesScenario> P4(PartyRole player, Action<DsrP4EyesStateOverrides>? tweak = null)
        => Negative<DsrP4EyesScenario>(player).Overrides<DsrP4EyesStateOverrides>(o =>
        {
            Pin(o);
            tweak?.Invoke(o);
        });

    private static DsrP4EyesScenario Scenario(ScenarioProbe p) => (DsrP4EyesScenario)p.Game.ActiveScenario!;

    // Plays a run and hands each frame to `each`, with the phase's clock.
    private static (ScenarioRun Run, List<Dictionary<string, string>> Rows) Play(Action<DsrP4EyesStateOverrides> set, Action<ScenarioProbe, float>? each = null,
        int? seed = null, bool godMode = false)
    {
        List<Dictionary<string, string>> rows = [];
        var run = ScenarioRun.Execute(typeof(DsrP4EyesScenario), 0, seed ?? Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            GodMode = godMode,
            Overrides = o => set((DsrP4EyesStateOverrides)o),
            Probe = p =>
            {
                rows = [.. rows, .. p.Fake.Timeline.Rows.Skip(rows.Count)];
                each?.Invoke(p, Scenario(p).Clock.Now);
            },
        });
        return (run, rows);
    }

    private static float At(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture) - RunZero;

    private static float[] Times(IEnumerable<Dictionary<string, string>> rows, string kind, params uint[] ids)
        => rows.Where(row => row["kind"] == kind && ids.Any(id => row["id"] == $"{id}")).Select(At).Distinct().Order().ToArray();

    private static readonly (uint Id, float[] At)[] Bars =
    [
        (P4ActionId.RuinFirst, [6.10f, 18.72f, 29.06f, 42.78f, 53.16f, 66.77f]),
        (P4ActionId.RuinSecond, [11.41f, 23.89f, 34.32f, 47.86f, 58.33f]),
        (P4ActionId.Hatebound, [15.64f]),
        (P4ActionId.MirageDive, [41.71f]),
        (P4ActionId.SteepInRage, [64.71f]),
    ];

    private static readonly (uint Id, float[] At)[] Hits =
    [
        (P4ActionId.EyesMoveOut, [0f]),
        (P4ActionId.SoulOfFriendship, [3.03f]),
        (P4ActionId.SoulOfDevotion, [3.03f]),
        (P4ActionId.Resentment, [10.25f]),
        (P4ActionId.EyesAutoAttack, [7.22f, 10.34f, 12.48f, 22.82f, 25.98f, 29.15f, 32.27f, 35.43f, 38.55f, 48.98f, 52.09f, 55.26f, 58.43f, 61.54f]),
        (P4ActionId.RuinInstant, [15.56f, 39.62f, 63.60f]),
        (P4ActionId.MirageDiveHit, [45.50f, 50.63f, 55.76f, 60.88f]),
        (P4ActionId.SteepInRage, [70.71f]),
        (P4ActionId.FlareNovaFailed, []),
        (P4ActionId.FlareStarFailed, []),
        (P4ActionId.RevengeOfTheHorde, []),
    ];

    [Test]
    public void EveryBarAndHitComesAtItsTime()
    {
        var (run, rows) = Play(Pin);
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var (id, at) in Bars) Assert.That(Times(rows, "cast", id), Is.EqualTo(at).Within(0.05f), $"bar 0x{id:X}");
            foreach (var (id, at) in Hits) Assert.That(Times(rows, "ability", id), Is.EqualTo(at).Within(0.05f), $"hit 0x{id:X}");
            Assert.That(Times(rows, "ability", P4ActionId.FlareNova), Is.All.EqualTo(26.79f).Within(0.35f), "yellow orbs");
            Assert.That(Times(rows, "ability", P4ActionId.FlareStar), Is.All.EqualTo(32.75f).Within(0.35f), "blue orbs");
            Assert.That(rows.Count(row => row["kind"] == "ability" && row["id"] == $"{P4ActionId.FlareNova}"), Is.EqualTo(2));
            Assert.That(rows.Count(row => row["kind"] == "ability" && row["id"] == $"{P4ActionId.FlareStar}"), Is.EqualTo(4));
            Assert.That(rows.Count(row => row["kind"] == "ability" && row["id"] == $"{P4ActionId.MirageDiveHit}"), Is.EqualTo(8));
            Assert.That(rows.Count(row => row["kind"] == "ability" && row["id"] == $"{P4ActionId.EyesAutoAttack}"), Is.EqualTo(27),
                "both eyes' swings, the red one's down before the last");
        });
    }

    [Test]
    public void TheMusicTheGaugeAndTheLooksChangeWithTheFight()
    {
        var (run, rows) = Play(Pin);
        Assert.That(run.Passed, run.ToString);
        var bgm = rows.Where(row => row["kind"] == "bgm").Select(row => (At: At(row), Id: row["id"])).ToList();
        var gauge = rows.Where(row => row["kind"] == "director" && row["id"] == $"0x{P4Gauge.Category:X}")
            .Select(row => (At: At(row), Row: Param(row, 1), Value: Param(row, 2))).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(bgm.Select(one => one.Id), Is.EqualTo(new[] { "923", "1", "923", "1" }));
            Assert.That(bgm.Select(one => one.At), Is.EqualTo(new[] { -12f, -12f, -8.35f, 71.8f }).Within(0.1f));
            Assert.That(gauge.Select(one => one.Row), Is.All.EqualTo(P4Gauge.Row));
            Assert.That(gauge[0].Value, Is.Zero);
            Assert.That(gauge[0].At, Is.EqualTo(2.95f).Within(0.05f));
            Assert.That(gauge.Skip(1).Take(8).Select(one => one.Value), Is.EqualTo(Enumerable.Range(1, 8).Select(step => (uint)(138 * step))));
            Assert.That(gauge.Skip(1).Take(8).Select(one => one.At), Is.EqualTo(new[] { 3.97f, 4.95f, 5.98f, 6.96f, 7.98f, 8.96f, 9.97f, 10.97f }).Within(0.05f));
            Assert.That(gauge[^1].Value, Is.EqualTo(P4Gauge.Gone));
            Assert.That(gauge[^1].At, Is.EqualTo(71.85f).Within(0.05f));
            Assert.That(Tethers(P4TetherId.LeftEyeToEstinien).Concat(Tethers(P4TetherId.RightEyeToEstinien)), Is.All.EqualTo(-9.32f).Within(0.05f));
            Assert.That(Tethers(P4TetherId.Blessing), Is.EqualTo(new[] { -2.10f, -2.10f }).Within(0.05f));
            Assert.That(Tethers(P4TetherId.Clawbound).Take(4).Concat(Tethers(P4TetherId.Fangbound).Take(4)), Is.All.EqualTo(19.39f).Within(0.05f));
            Assert.That(Timelines(P4TimelineId.BoundOnesAppear), Is.EqualTo(new[] { -9.23f, -9.23f, -9.23f }).Within(0.05f));
            Assert.That(Timelines(P4TimelineId.AlliesAppear), Is.EqualTo(new[] { -8.18f, -2.01f, -2.01f }).Within(0.05f));
            Assert.That(Timelines(P4TimelineId.AlphinaudAsTheEyesFall), Is.EqualTo(new[] { 71.94f }).Within(0.05f));
            Assert.That(Timelines(P4TimelineId.EstinienFreed), Is.EqualTo(new[] { 71.94f }).Within(0.05f));
            Assert.That(rows.Where(row => row["kind"] == "ac" && row["id"] == "0x30").Select(row => (Math.Round(At(row), 1), Param(row, 0))).Distinct(),
                Is.EqualTo(new[] { (22d, 15u), (25d, 20u), (25d, 15u), (31d, 20u) }), "the yellow orbs grow, then both kinds, then the blue ones");
            Assert.That(rows.Where(row => row["kind"] == "map_effect").Select(row => (row["id"], row["detail"].Contains("flags=0x10001"))), Is.EqualTo(new[] { ("8", true) }));
        });

        float[] Tethers(ushort id) => rows.Where(row => row["kind"].StartsWith("ac") && row["id"] == "0x23" && Param(row, 1) == id).Select(At).ToArray();
        float[] Timelines(ushort id) => rows.Where(row => row["kind"] == "ac" && row["id"] == "0x197" && Param(row, 0) == id).Select(At).ToArray();
    }

    // P3's battle goes on to the south, out of reach, from every start's first frame until the run is over.
    [Test]
    public void TheBattleToTheSouthGoesOnFromTheFirstFrameToTheEnd([Values] DsrP4EyesPart part)
    {
        List<SimEnemy> fighters = [];
        var end = 0f;
        var (run, rows) = Play(o =>
        {
            Pin(o);
            o.StartFrom = part;
        }, (p, _) =>
        {
            if (fighters.Count == 0) fighters = p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId is >= 13563 and <= 13570).ToList();
            end = p.Time;
        });
        Assert.That(run.Passed, run.ToString);
        var swings = rows.Where(row => row["kind"] == "ability" && row["id"] == "870").GroupBy(row => row["actor"])
            .Select(fighter => fighter.Select(row => At(row) + RunZero).ToArray()).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(fighters, Has.Count.EqualTo(12));
            Assert.That(fighters.Select(fighter => fighter.SpawnConfig.Targetable || fighter.InEnemyList), Is.All.False);
            Assert.That(fighters.Select(fighter => fighter.SpawnConfig.Placement.Position.Z), Is.All.GreaterThan(35f));
            Assert.That(swings, Has.Count.EqualTo(10));
            foreach (var fighter in swings)
            {
                Assert.That(fighter[0], Is.LessThan(4f));
                Assert.That(fighter[^1], Is.GreaterThan(end - 4f));
                Assert.That(fighter.Zip(fighter.Skip(1), (one, next) => next - one), Is.All.EqualTo(3.03f).Within(0.04f));
            }
        });
    }

    private static uint Param(Dictionary<string, string> row, int index)
        => row["p"].Split(',') is var values && index < values.Length && values[index].Length > 0 ? Convert.ToUInt32(values[index], 16) : 0;

    [Test]
    public void EverybodyStandsWhereTheFightPutsThem()
    {
        var seen = new Dictionary<string, Placement>();
        var (run, _) = Play(Pin, (p, now) =>
        {
            foreach (var enemy in p.World.Children.OfType<SimEnemy>())
            {
                if (now is > -5f and < -4.9f) seen[$"{enemy.BNpcBaseId} first"] = enemy.Placement();
                if (now is > -2f and < -1.9f) seen[$"{enemy.BNpcBaseId} spirits"] = enemy.Placement();
                if (now is > 7f and < 7.1f) seen[$"{enemy.BNpcBaseId} out"] = enemy.Placement();
            }
            if (now is > 20f and < 20.1f)
                seen["orbs"] = new Placement(new Vector3(
                    p.World.Children.OfType<SimEnemy>().Count(enemy => enemy.BNpcBaseId == P4BNpcBaseId.YellowOrb), 0f,
                    p.World.Children.OfType<SimEnemy>().Count(enemy => enemy.BNpcBaseId == P4BNpcBaseId.BlueOrb)), 0f);
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Is_($"{P4BNpcBaseId.LeftEye} first", 2f, 0f);
            Is_($"{P4BNpcBaseId.RightEye} first", -2f, 0f);
            Is_($"{DsrActors.Estinien.BNpcBaseId} first", 0f, 0f);
            Is_($"{DsrActors.Alphinaud.BNpcBaseId} first", 0f, 10f);
            Is_($"{DsrActors.Haurchefant.BNpcBaseId} spirits", -3f, 2f);
            Is_($"{DsrP4Constants.Ysayle.BNpcBaseId} spirits", 3f, 2f);
            Is_($"{P4BNpcBaseId.LeftEye} out", 10f, 0f);
            Is_($"{P4BNpcBaseId.RightEye} out", -10f, 0f);
            Is_($"{DsrActors.Alphinaud.BNpcBaseId} out", 7f, 8f);
            Is_("orbs", 2f, 4f);
        });

        void Is_(string who, float x, float z)
        {
            Assert.That(seen.TryGetValue(who, out var at), Is.True, who);
            Assert.That((at.Position.X, at.Position.Z), Is.EqualTo((x, z)).Using<(float X, float Z)>((a, b) => MathF.Abs(a.X - b.X) < 0.1f && MathF.Abs(a.Z - b.Z) < 0.1f), who);
        }
    }

    // How much of its health each eye has left at a time on the phase's clock.
    private static readonly (float At, float Left, float Right)[] HealthByTheClock =
    [
        (7.2f, 97.9f, 48.1f), (10.3f, 95.7f, 46.3f), (18.6f, 89.2f, 41.5f), (22.8f, 86.0f, 39.4f), (26f, 83.5f, 37.6f), (29.1f, 64.9f, 35.8f),
        (32.2f, 62.1f, 33.7f), (35.4f, 44.0f, 31.8f), (38.5f, 42.3f, 29.5f), (46.3f, 30.3f, 21.8f), (51.4f, 20.1f, 16.8f), (56.5f, 9.9f, 12.4f),
    ];

    [Test]
    public void TheEyesLoseHealthAtTheFightsPace()
    {
        var read = new List<(float At, float Left, float Right)>();
        var bars = new List<(float At, float Left, float Right)>();
        float? leftFell = null, rightFell = null;
        var (run, _) = Play(Pin, (p, now) =>
        {
            var health = Scenario(p).Health;
            if (read.Count < HealthByTheClock.Length && now >= HealthByTheClock[read.Count].At)
            {
                read.Add((now, health.Left, health.Right));
                bars.Add((now, Bar(Scenario(p).State!.LeftEye), Bar(Scenario(p).State!.RightEye)));
            }
            if (!health.LeftUp) leftFell ??= now;
            if (!health.RightUp) rightFell ??= now;
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var (seen, due) in read.Zip(HealthByTheClock))
            {
                Assert.That(seen.Left, Is.EqualTo(due.Left).Within(0.6f), $"red eye at {due.At}");
                Assert.That(seen.Right, Is.EqualTo(due.Right).Within(0.6f), $"blue eye at {due.At}");
            }
            foreach (var (shown, seen) in bars.Zip(read))
                Assert.That((shown.Left, shown.Right), Is.EqualTo((seen.Left, seen.Right))
                    .Using<(float L, float R)>((a, b) => MathF.Abs(a.L - b.L) < 1.5f && MathF.Abs(a.R - b.R) < 1.5f), $"the bars at {shown.At}");
            Assert.That(leftFell, Is.EqualTo(61.46f).Within(0.05f));
            Assert.That(rightFell, Is.EqualTo(71.8f).Within(0.1f));
        });

        static float Bar(SimEnemy? eye) => eye!.Proxy is { } proxy ? 100f * proxy.Health / proxy.MaxHealth : 0f;
    }

    [Test]
    public void WithTheBarCutShortTheBlueEyeFallsWhileItStillCasts()
    {
        float? fell = null;
        var (run, rows) = Play(o => o.SteepInRageLands = false, (p, now) =>
        {
            if (!Scenario(p).Health.RightUp) fell ??= now;
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(fell, Is.EqualTo(68.89f).Within(0.1f));
            Assert.That(Times(rows, "cast", P4ActionId.SteepInRage), Has.Length.EqualTo(1));
            Assert.That(Times(rows, "ability", P4ActionId.SteepInRage), Is.Empty);
        });
    }

    // Bots alone, over the rolls: as many trades as pairs dealt wrong, four after the yellow orbs and two after each of the
    // first three dives, none anywhere else, none before the chains can be traded or within 3 s of the last.
    [Test]
    public void TheBotsTradeExactlyAsOftenAsTheyHaveTo()
    {
        var wrong = new List<string>();
        for (var seed = 0; seed < TestContext.Parameters.Get("TradeSeeds", 48); seed++)
        {
            DsrP4EyesState? state = null;
            var dived = new List<float>();
            var (run, _) = Play(_ => { }, (p, now) =>
            {
                state ??= Scenario(p).State;
                if (state!.DivesTaken.Count > dived.Count) dived.Add(now);
            }, seed);
            if (!run.Passed) wrong.Add($"seed {seed}: {run}");
            var at = state!.Chains.Trades.Select(trade => trade.At - RunZero).ToList();
            var dealtWrong = state.FirstReds.Count(red => !DsrP4EyesState.PopsYellow(red));
            Counts("before the orbs", 21.29f, 25f, dealtWrong);
            Counts("after the yellow orbs", 27f, 31f, 4);
            for (var dive = 0; dive < 3; dive++) Counts($"after pair {dive + 1}", dived[dive] + 1f, dived[dive] + 4f, 2);
            if (at.Count != dealtWrong + 10) wrong.Add($"seed {seed}: {at.Count} trades, {dealtWrong + 10} needed: {string.Join(", ", at.Select(one => $"{one:F2}"))}");
            if (state.DivesTaken.Any(pair => pair.Distinct().Count() != 2)) wrong.Add($"seed {seed}: a pair of dives on one player");
            foreach (var role in PerRole.All)
            {
                var own = state.Chains.Trades.Where(trade => trade.NowRed == role || trade.NowBlue == role).Select(trade => trade.At).ToList();
                if (own.Zip(own.Skip(1)).Any(pair => pair.Second - pair.First < P4Duration.BoundAndDetermined)) wrong.Add($"seed {seed}: {role} traded twice within 3 s");
            }

            void Counts(string when, float from, float to, int due)
            {
                var count = at.Count(one => one >= from - 0.02f && one <= to);
                if (count != due) wrong.Add($"seed {seed}: {count} trades {when}, {due} needed");
            }
        }
        Assert.That(wrong, Is.Empty, () => string.Join(Environment.NewLine, wrong.Take(20)));
    }

    // MT is dealt red and OT blue; the player is put beside the other tank as soon as they are chained.
    [Test]
    public void ARedAndABluePlayerWhoTouchTradeOnceTheChainsLetThem()
    {
        var trades = new List<DsrP4Chains.Trade>();
        var statuses = new List<string>();
        ScenarioRun.Execute(typeof(DsrP4EyesScenario), 0, 5, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = MainTank,
            Overrides = o => Pin((DsrP4EyesStateOverrides)o),
            Takeovers = [new Takeover(RunZero + 19f, null)],
            StopAt = RunZero + 26f,
            Probe = p =>
            {
                var state = Scenario(p).State!;
                if (Scenario(p).Clock.Now is < 19f or > 25f || p.Member(MainTank) is not { } me || p.Member(OffTank) is not { } other) return;
                me.SetPosition(other.Position + new Vector3(0f, 0f, 1.1f));
                trades = [.. state.Chains.Trades.Where(trade => trade.NowBlue == MainTank || trade.NowRed == MainTank)];
                if (trades.Count == 1)
                {
                    statuses.Add($"{me.HasStatus(P4StatusId.Fangbound)} {me.HasStatus(P4StatusId.Clawbound)} {me.HasStatus(P4StatusId.BoundAndDetermined)}");
                    statuses.Add($"{other.HasStatus(P4StatusId.Clawbound)} {other.HasStatus(P4StatusId.Fangbound)} {other.HasStatus(P4StatusId.BoundAndDetermined)}");
                }
            },
        });
        Assert.Multiple(() =>
        {
            Assert.That(trades, Has.Count.EqualTo(2), "one as the chains' first lock ends, one as the first trade's does");
            Assert.That(trades[0], Is.EqualTo(new DsrP4Chains.Trade(OffTank, MainTank, trades[0].At)));
            Assert.That(trades[0].At - RunZero, Is.EqualTo(19.39f + 1.9f).Within(0.05f));
            Assert.That(trades[1].At - trades[0].At, Is.EqualTo(3f).Within(0.05f));
            Assert.That(statuses.Distinct(), Is.EqualTo(new[] { "True False True" }), "both hold the other's chain and are bound for 3 s");
        });
    }

    [Test]
    public void PlayersOneAndAHalfYalmsApartDoNotTrade()
    {
        var trades = 0;
        ScenarioRun.Execute(typeof(DsrP4EyesScenario), 0, 5, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = MainTank,
            Overrides = o => Pin((DsrP4EyesStateOverrides)o),
            Takeovers = [new Takeover(RunZero + 19f, null)],
            StopAt = RunZero + 21.5f,
            Probe = p =>
            {
                if (Scenario(p).Clock.Now < 19f || p.Member(MainTank) is not { } me || p.Member(CasterDps) is not { } other) return;
                me.SetPosition(other.Position + new Vector3(0f, 0f, 1.5f));
                trades = Scenario(p).State!.Chains.Trades.Count(trade => trade.NowBlue == MainTank);
            },
        });
        Assert.That(trades, Is.Zero);
    }

    [Test]
    public void AMissedSoulIsNamedAndFailsTheRun()
    {
        var (reasons, _) = Mistakes(MeleeDpsA, [new Takeover(RunZero + 2.5f, new Vector2(0f, -8f))], stopAt: 5f);
        Assert.That(reasons, Has.Count.EqualTo(2));
        Assert.That(reasons, Has.All.StartsWith("M1: missed Soul of"));
    }

    // OT is dealt blue and stands on the yellow orb at (17,0) before anyone waits there. The orb takes it alone, which only a
    // tank survives, and its chain heals the blue eye by 30%.
    [Test]
    public void ABluePlayerWhoPopsAnOrbHealsTheBlueEye()
    {
        float before = 0f, after = 0f;
        var (reasons, run) = Mistakes(OffTank, [new Takeover(RunZero + 21f, new Vector2(16.5f, 0f))], stopAt: 24f, each: (p, now) =>
        {
            if (now < 21f) before = Scenario(p).Health.Right;
            if (now is > 22f and < 22.1f) after = Scenario(p).Health.Right;
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty);
            Assert.That(reasons, Is.EqualTo(new[] { "OT: took Flare Nova on a blue chain, which heals the blue eye by 30%" }));
            Assert.That(after - before, Is.EqualTo(30f).Within(0.7f));
        });
    }

    // MT, dealt red, stands beside an orb from the moment it is up: 1 y away pops it at once, and farther off only once it
    // has grown to there.
    [TestCase(true, 0.9f, 20f)]
    [TestCase(true, 1.3f, DsrP4EyesScenario.YellowGrowsAt)]
    [TestCase(true, 1.7f, DsrP4EyesScenario.YellowReadyAt)]
    [TestCase(false, 0.9f, 20f)]
    [TestCase(false, 1.3f, DsrP4EyesScenario.BlueGrowsAt)]
    [TestCase(false, 1.7f, DsrP4EyesScenario.BlueReadyAt)]
    [TestCase(false, 2.2f, null)]
    public void AnOrbPopsAsFarOutAsItHasGrown(bool yellow, float from, float? due)
    {
        float? popped = null;
        var orb = yellow ? new Vector2(17f, 0f) : new Vector2(10f, -7f);
        Mistakes(MainTank, [new Takeover(RunZero + 20f, orb + from * new Vector2(0.6f, yellow ? 0.8f : -0.8f))], stopAt: yellow ? 25.5f : 32f, each: (p, now) =>
        {
            if (Scenario(p).State!.Orbs.All.Any(one => one.Spent && one.At.X == orb.X && one.At.Z == orb.Y)) popped ??= now;
        });
        Assert.That(popped, due is null ? Is.Null : Is.EqualTo(due).Within(0.05f));
    }

    // The client drops a cast by an actor it doesn't have yet, so the orb waits for that before it pops.
    [Test]
    public void AnOrbOnSomeoneAlreadyStandingThereIsSeenToPop()
    {
        List<Dictionary<string, string>> rows = [];
        ScenarioRun.Execute(typeof(DsrP4EyesScenario), 0, 11, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            SpawnFrames = (6, 6),
            PlayerRole = MainTank,
            Overrides = o => Pin((DsrP4EyesStateOverrides)o),
            Takeovers = [new Takeover(RunZero + 19f, new Vector2(17f, 0f))],
            StopAt = RunZero + 21f,
            Probe = p => rows = [.. rows, .. p.Fake.Timeline.Rows.Skip(rows.Count)],
        });
        Assert.That(Times(rows, "ability", P4ActionId.FlareNova), Is.EqualTo(new[] { 19.36f }).Within(0.05f));
    }

    private static (List<string> Reasons, ScenarioRun Run) Mistakes(PartyRole player, IReadOnlyList<Takeover> takeovers, float stopAt,
        Action<ScenarioProbe, float>? each = null, Action<DsrP4EyesStateOverrides>? tweak = null)
    {
        var run = ScenarioRun.Execute(typeof(DsrP4EyesScenario), 0, 11, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Overrides = o =>
            {
                Pin((DsrP4EyesStateOverrides)o);
                tweak?.Invoke((DsrP4EyesStateOverrides)o);
            },
            Takeovers = takeovers,
            StopAt = RunZero + stopAt,
            Probe = p => each?.Invoke(p, Scenario(p).Clock.Now),
        });
        return (run.MechanicFailures.Select(failure => failure.Reason).ToList(), run);
    }

    // M1 is dealt red: alone at the yellow orb it dies; MT alone lives, and the red eye loses one hit's 4% instead of two.
    [Test]
    public void ALoneYellowOrbKillsAllButATank()
    {
        P4(MeleeDpsA).TeleportAt(RunZero + 21f, new Vector2(-16.5f, 0f)).ShouldKill(P4ActionId.FlareNova, MeleeDpsA).Because("takes two red players").ShouldKillNoOneElse();

        float before = 0f, after = 0f;
        var (reasons, run) = Mistakes(MainTank, [new Takeover(RunZero + 21f, new Vector2(16.5f, 0f))], stopAt: 24f, each: (p, now) =>
        {
            if (now < 21f) before = Scenario(p).Health.Left;
            if (now is > 22f and < 22.1f) after = Scenario(p).Health.Left;
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty);
            Assert.That(reasons, Is.Empty);
            Assert.That(before - after, Is.EqualTo(4f).Within(1f));
        });
    }

    [Test]
    public void AnEyesSwingPastTheTanksIsPutDownToTheirDeaths()
    {
        var (_, run) = Mistakes(CasterDps, [], stopAt: 14f, each: (p, now) =>
        {
            if (now > 10f && p.Member(MainTank)!.IsAlive()) p.DownWithBothTanks();
        });
        Assert.That(run.Deaths.Where(death => death.ActionId == P4ActionId.EyesAutoAttack).Select(death => death.Cause),
            Is.Not.Empty.And.All.Contains("an eye's swing goes at whoever is left once both tanks are down"), run.ToString);
    }

    // M1 popped the western yellow orb at about 26.8 and burns until 38.8.
    [Test]
    public void AnOrbOnSomeoneStillBurningKillsThem()
        => P4(MeleeDpsA).TeleportAt(RunZero + 28f, new Vector2(-10f, -7f)).ShouldKill(P4ActionId.FlareStar, MeleeDpsA).ShouldKillNoOneElse();

    // H1 has its red from MT by 30 and stays away from its orb, north-east: it goes off on everyone, and only H1 burns no
    // longer or not yet, and lives with a Damage Down.
    [Test]
    public void ABlueOrbLeftUpKillsWhoeverBurnsAndCostsTheRestADamageDown()
    {
        var down = false;
        IReadOnlyList<string> chat = [];
        var (reasons, run) = Mistakes(RegenHealer, [new Takeover(RunZero + 30.5f, new Vector2(3f, -8f))], stopAt: 36f, each: (p, now) =>
        {
            down |= p.Member(RegenHealer)!.HasStatus(StatusId.DamageDown);
            chat = [.. p.Chat];
        });
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(AllBut(RegenHealer)));
            Assert.That(run.Deaths.Select(death => death.ActionId), Is.All.EqualTo(P4ActionId.FlareStarFailed));
            Assert.That(run.Deaths.Select(death => death.Time - RunZero), Is.All.EqualTo(35.39f).Within(0.1f));
            Assert.That(down, Is.True);
            Assert.That(chat, Has.One.EndsWith(
                "The north-east blue orb was left up. It takes one red player without a burn; H1 had red and no burn, and stood elsewhere."));
            Assert.That(reasons, Is.EqualTo(new[] { "H1: a blue orb was left to go off by itself" }));
        });
    }

    // M2 stays away with its red, and M1 doesn't go in alone: the western yellow orb goes off.
    [Test]
    public void AYellowOrbLeftUpGoesOffToo()
    {
        IReadOnlyList<string> chat = [];
        var (reasons, run) = Mistakes(MeleeDpsB, [new Takeover(RunZero + 24.5f, new Vector2(-4f, 9f))], stopAt: 30f, each: (p, _) => chat = [.. p.Chat]);
        Assert.Multiple(() =>
        {
            Assert.That(chat, Has.One.EndsWith(
                "The west yellow orb was left up. It takes two red players without a burn; M2 had red and no burn, and stood elsewhere."));
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { MainTank, OffTank }), "the two still burning from the eastern one");
            Assert.That(run.Deaths.Select(death => death.ActionId), Is.All.EqualTo(P4ActionId.FlareNovaFailed));
            Assert.That(reasons, Has.Count.EqualTo(1).And.All.EndWith("a yellow orb was left to go off by itself"));
        });
    }

    // The first pair goes to R1 and H1; R1 is given what a dive leaves as if hit just before.
    [Test]
    public void ASecondDiveWithinThirteenSecondsKills()
        => P4(MeleeDpsB, o => o.StartFrom = DsrP4EyesPart.MirageDive)
            .At(5f, p => p.Member(PhysRangedDps)!.AddStatus(P4StatusId.PiercingResistanceDown, 13f))
            .ShouldKill(P4ActionId.MirageDiveHit, PhysRangedDps)
            .ShouldKillNoOneElse();

    // The first pair goes to R1 and H1; MT doesn't come, so R1 or H1 keeps its red chain and is hit again.
    [Test]
    public void WhoeverIsLeftRedIsToldThatNobodyRelievedThem()
    {
        IReadOnlyList<string> chat = [];
        var (_, run) = Mistakes(MainTank, [new Takeover(0.5f, new Vector2(12f, 12f))], stopAt: 0f, tweak: o =>
        {
            o.StartFrom = DsrP4EyesPart.MirageDive;
            o.SecondDive = DsrP4DivePair.BothNorth;
        }, each: (p, _) => chat = [.. p.Chat]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Has.Count.GreaterThanOrEqualTo(1));
            Assert.That(run.Deaths[0].ActionId, Is.EqualTo(P4ActionId.MirageDiveHit));
            Assert.That(chat, Has.Some.EndsWith("was hit by pair 1 of the dives and nobody took the red chain from them."));
        });
    }

    // MT stands 3 y from R1 as it is dived on: the same hit, and the throw carries it into the wall.
    [Test]
    public void WhoeverStandsInADiveIsThrownIntoTheWall()
    {
        var (reasons, run) = Mistakes(MainTank, [new Takeover(5.0f, new Vector2(-8.9f, -4.3f))], stopAt: -3f,
            tweak: o => o.StartFrom = DsrP4EyesPart.MirageDive);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), Is.EqualTo(new[] { (MainTank, (uint?)TheEnvironment) }));
            Assert.That(run.Deaths.Select(death => death.Cause), Is.All.Contains("thrown into the wall by a Mirage Dive on someone else"));
            Assert.That(reasons, Does.Contain("MT: took Mirage Dive on a blue chain, which heals the blue eye by 10%"));
        });
    }

    [Test]
    public void BothEyesFinishingSteepInRageKillsEveryone()
        => P4(MeleeDpsB, o => o.StartFrom = DsrP4EyesPart.MirageDive)
            .At(20f, p => Scenario(p).Health.CutLeft(-20f))
            .ShouldKill(P4ActionId.SteepInRage, PerRole.All);

    // A red eye 3% short after the last dives falls during its bar, which never lands.
    [Test]
    public void ARedEyeStillUpAfterTheDivesFallsDuringItsBar()
    {
        float? fell = null;
        var (run, rows) = Play(o => o.StartFrom = DsrP4EyesPart.MirageDive, (p, now) =>
        {
            if (p.Crossed(20f)) Scenario(p).Health.CutLeft(-6f);
            if (!Scenario(p).Health.LeftUp) fell ??= now;
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(fell, Is.InRange(64.8f, 70f));
            Assert.That(rows.Count(row => row["kind"] == "cast" && row["id"] == $"{P4ActionId.SteepInRage}"), Is.EqualTo(2));
            Assert.That(rows.Count(row => row["kind"] == "ability" && row["id"] == $"{P4ActionId.SteepInRage}"), Is.EqualTo(1));
        });
    }

    [Test]
    public void AnEyeStillUpAsTheGaugeFillsBringsNidhoggBack()
    {
        const float start = 63.5f;
        List<Dictionary<string, string>> rows = [];
        P4(MeleeDpsB, o => o.StartFrom = DsrP4EyesPart.SteepInRage)
            .At(2f, p => Scenario(p).Health.HealRight(30f))
            .At(27f, p => rows = [.. p.Fake.Timeline.Rows])
            .ShouldKill(P4ActionId.RevengeOfTheHorde, PerRole.All);
        var clock = new Func<Dictionary<string, string>, float>(row => At(row) + RunZero + start);
        Assert.Multiple(() =>
        {
            Assert.That(rows.Where(row => row["kind"] == "bgm").Select(row => (row["id"], MathF.Round(clock(row), 1))),
                Is.EqualTo(new[] { ("923", 63.5f), ("1", 77.9f), ("927", 81f) }));
            Assert.That(rows.Where(row => row["kind"] == "spawn" && row["id"] == $"{NidhoggRisen.BNpcBaseId}").ToList(), Has.Count.EqualTo(1));
            Assert.That(rows.Where(row => row["kind"] == "cast" && row["id"] == $"{P4ActionId.RevengeOfTheHorde}").Select(clock), Is.EqualTo(new[] { 84.1f }).Within(0.1f));
            Assert.That(rows.Where(row => row["kind"] == "battle_talk").Select(row => (row["id"], MathF.Round(clock(row), 1))), Is.EqualTo(new[] { ("32614", 84.1f) }));
            Assert.That(rows.Count(row => row["kind"] == "ability" && row["id"] == $"{P4ActionId.CreepingShadows}"), Is.EqualTo(2), "both eyes pour into Estinien");
            Assert.That(rows.Where(row => row["kind"] == "status_lose" && (row["id"] == $"{P4StatusId.Clawbound}" || row["id"] == $"{P4StatusId.Fangbound}")).Select(clock).ToArray(),
                Has.Length.EqualTo(8).And.All.EqualTo(77.93f).Within(0.05f), "the chains go as the eyes do");
            Assert.That(rows.Where(row => row["kind"] == "director" && row["id"] == $"0x{P4Gauge.Category:X}").Select(row => Param(row, 2)).Last(), Is.EqualTo(P4Gauge.Full),
                "the gauge stays full");
            Assert.That(rows.Count(row => row["kind"] == "ability" && row["id"] == "870" && clock(row) > 85f), Is.InRange(15, 20), "the battle to the south goes on");
        });
    }

    [Test]
    public void EachPickIsPlayed()
    {
        foreach (var pair in Enum.GetValues<DsrP4DivePair>())
        {
            DsrP4EyesState? state = null;
            var hits = new List<(PartyRole Role, Vector3 At)>();
            var (run, _) = Play(o =>
            {
                o.StartFrom = DsrP4EyesPart.MirageDive;
                o.FirstDive = pair;
            }, (p, _) =>
            {
                state = Scenario(p).State;
                if (hits.Count == 0 && state!.DivesTaken.Count > 0) hits = state.DivesTaken[0].Select(role => (role, p.Member(role)!.Position)).ToList();
            });
            Assert.That(run.Passed, run.ToString);
            var (north, south) = DsrP4EyesState.SpotsOf(pair);
            Assert.That(hits.Select(hit => hit.Role), Is.EqualTo(new[] { DsrP4EyesState.DiveSeats[(int)north], DsrP4EyesState.DiveSeats[(int)south] }), $"{pair}");
        }

        DsrP4EyesState? whole = null;
        SimCharacter? marked = null;
        Play(Pin, (p, now) =>
        {
            whole = Scenario(p).State;
            if (now is > -2f and < 0f) marked ??= p.World.Children.OfType<SimTether>().Single(tether => tether.TetherId == P4TetherId.Blessing && tether.B is ISimPartyMember).B;
        });
        Assert.Multiple(() =>
        {
            Assert.That(whole!.FirstReds, Is.EquivalentTo(new[] { MainTank, RegenHealer, MeleeDpsA, PhysRangedDps }));
            Assert.That((marked as ISimPartyMember)?.Role, Is.EqualTo(CasterDps));
        });
    }

    [Test]
    public void EveryRollIsDealtOverTheSeedsAndEachSetOfRedsCanBe()
    {
        var states = Enumerable.Range(0, 600).Select(seed => new DsrP4EyesState(new Rng(seed), MainTank, new DsrP4EyesStateOverrides())).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(states.Select(state => string.Join(",", state.FirstReds)).Distinct().Count(), Is.EqualTo(70));
            Assert.That(states.Select(state => state.FirstReds.Count), Is.All.EqualTo(4));
            Assert.That(states.Select(state => state.MarkedForFriendship).Distinct().Count(), Is.EqualTo(8));
            for (var dive = 0; dive < 4; dive++) Assert.That(states.Select(state => state.DivePairs[dive]).Distinct().Count(), Is.EqualTo(6), $"pair {dive + 1}");
            Assert.That(states.Select(state => state.SteepInRageLands), Is.All.True);
        });
    }

    [Test]
    public void ChainsThatCannotBeDealtAreConflicts()
    {
        PerRole.ForceSeats = true;
        var fine = new DsrP4EyesStateOverrides { TradesBeforeTheOrbs = 2 };
        fine.FirstChain[MainTank] = DsrP4Chain.Blue;
        fine.FirstChain[RegenHealer] = DsrP4Chain.Red;
        var tooMany = new DsrP4EyesStateOverrides();
        foreach (var role in new[] { MainTank, OffTank, MeleeDpsA, MeleeDpsB, RegenHealer }) tooMany.FirstChain[role] = DsrP4Chain.Red;
        var cannot = new DsrP4EyesStateOverrides { TradesBeforeTheOrbs = 0 };
        cannot.FirstChain[MainTank] = DsrP4Chain.Blue;
        Assert.Multiple(() =>
        {
            Assert.That(fine.Validate().Problems, Is.Empty);
            Assert.That(tooMany.Validate().Problems, Is.EqualTo(new[] { "MT, OT, H1, M1, M2 all want a red chain, but only 4 players get it." }));
            Assert.That(cannot.Validate().Problems, Is.EqualTo(new[] { "with 0 of the tanks and melee dealt blue, the picked chains can't all be dealt." }));
            var played = new DsrP4EyesState(new Rng(1), MainTank, cannot);
            Assert.That(played.FirstReds, Does.Not.Contain(MainTank), "the seat's own pick is kept");
        });
    }

    // What a later start puts in place against a whole run at the same moment: everyone's chain, statuses and place, the
    // eyes, the others, the tethers and the gauge.
    [TestCase(DsrP4EyesPart.Hatebound)]
    [TestCase(DsrP4EyesPart.MirageDive)]
    [TestCase(DsrP4EyesPart.SteepInRage)]
    public void ALaterStartIsSetUpAsAWholeRunIsAtThatMoment(DsrP4EyesPart part)
    {
        var moment = DsrP4EyesParts.FightClock(part) + 0.5f;
        var whole = Looks(o => { }, moment);
        var later = Looks(o => o.StartFrom = part, moment);
        Assert.That(later.Keys, Is.EquivalentTo(whole.Keys));
        Assert.Multiple(() =>
        {
            foreach (var (what, value) in whole)
                Assert.That(later[what], Is.EqualTo(value).Within(what.EndsWith("place") ? 1.2f : what.EndsWith("health") ? 1f : 0.45f), what);
        });
    }

    // A bot seated as the run starts reaches the client frames later than the statuses it carries.
    [TestCase(DsrP4EyesPart.Hatebound)]
    [TestCase(DsrP4EyesPart.MirageDive)]
    [TestCase(DsrP4EyesPart.SteepInRage)]
    public void TheClientShowsWhatALaterStartsPartyCarries(DsrP4EyesPart part)
    {
        var wrong = new List<string>();
        ScenarioRun.Execute(typeof(DsrP4EyesScenario), 0, 3, new ScenarioRunOptions
        {
            SpawnFrames = (3, 3),
            Overrides = o =>
            {
                Pin((DsrP4EyesStateOverrides)o);
                ((DsrP4EyesStateOverrides)o).StartFrom = part;
            },
            StopAt = 1f,
            Probe = p =>
            {
                if (!p.Crossed(0.5f)) return;
                foreach (var role in PerRole.All)
                {
                    var member = p.Member(role)!;
                    var shown = p.Fake.BattleCharas.ActorAt(member.Proxy!.Slot)!.StatusSlots.Select(slot => slot.StatusId).Where(id => id != 0).ToList();
                    var held = member.ActiveStatuses.Where(status => status.Slot >= 0).Select(status => status.StatusId).ToList();
                    if (held.Count == 0 || held.Except(shown).Any()) wrong.Add($"{role} holds {string.Join(", ", held)}, shown {string.Join(", ", shown)}");
                }
            },
        });
        Assert.That(wrong, Is.Empty, () => string.Join(Environment.NewLine, wrong));
    }

    private static Dictionary<string, float> Looks(Action<DsrP4EyesStateOverrides> tweak, float moment)
    {
        var looks = new Dictionary<string, float>();
        uint gauge = 0;
        var (run, _) = Play(o =>
        {
            Pin(o);
            tweak(o);
        }, (p, now) =>
        {
            if (p.Fake.Timeline.Rows.LastOrDefault(row => row["kind"] == "director" && row["id"] == $"0x{P4Gauge.Category:X}") is { } last) gauge = Param(last, 2);
            if (looks.Count > 0 || now < moment) return;
            var state = Scenario(p).State!;
            looks["gauge"] = gauge / 138;
            looks["red eye health"] = Scenario(p).Health.Left;
            looks["blue eye health"] = Scenario(p).Health.Right;
            foreach (var role in PerRole.All)
            {
                var member = p.Member(role)!;
                looks[$"{role} chain"] = state.Chains.Of(role) is { } chain ? (int)chain : -1;
                looks[$"{role} x place"] = member.Position.X;
                looks[$"{role} z place"] = member.Position.Z;
                foreach (var status in member.ActiveStatuses)
                {
                    looks[$"{role} status {status.StatusId}"] = status.RemainingTime;
                    if (status.StatusId is StatusId.Bleeding or P4StatusId.PiercingResistanceDown)
                        looks[$"{role} status {status.StatusId} given by"] = p.World.Children.OfType<SimEnemy>()
                            .FirstOrDefault(enemy => enemy.GameObjectId == status.ShownSource)?.BNpcBaseId ?? 0;
                }
            }
            foreach (var enemy in p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId != DsrActors.NidhoggClone.BNpcBaseId))
            {
                looks[$"{enemy.BNpcBaseId} x place"] = enemy.Position.X;
                looks[$"{enemy.BNpcBaseId} z place"] = enemy.Position.Z;
                looks[$"{enemy.BNpcBaseId} targetable"] = enemy.Targetable ? 1 : 0;
                looks[$"{enemy.BNpcBaseId} listed"] = enemy.InEnemyList ? 1 : 0;
                looks[$"{enemy.BNpcBaseId} model state"] = p.Fake.Timeline.Rows
                    .LastOrDefault(row => row["kind"] == "ac" && row["id"] == "0x3F" && row["actor"] == $"{enemy.EntityId:X8}") is { } changed
                    ? Param(changed, 0)
                    : enemy.SpawnConfig.ModelState;
                looks[$"{enemy.BNpcBaseId} on"] = enemy.Target is ISimPartyMember target ? (int)target.Role : -1;
            }
            foreach (var tethers in p.World.Children.OfType<SimTether>().Where(tether => tether.IsActive).GroupBy(tether => tether.TetherId))
                looks[$"tethers {tethers.Key}"] = tethers.Count();
        }, seed: 3);
        Assert.That(run.Passed, run.ToString);
        return looks;
    }
}
