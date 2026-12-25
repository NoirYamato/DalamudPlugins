using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tfv;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins what a player can pick: each of the three
// ways a Blade and what Grief adds to it go, one of them twice.
public partial class TfvScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(TfvStateOverrides o)
    {
        (o.FirstSafeWall, o.ThirdSafeWall) = (TfvWall.North, TfvWall.South);
        (o.FirstBounds, o.SecondBounds, o.FourthBounds, o.FifthBounds) = (TfvWallArrows.Inward, TfvWallArrows.Outward, TfvWallArrows.Inward, TfvWallArrows.Outward);
        (o.FirstBlade, o.SecondBlade, o.ThirdBlade, o.FourthBlade) = (TfvBlade.MiddleFirst, TfvBlade.SidesSecond, TfvBlade.SidesSecond, TfvBlade.MiddleSecond);
        (o.FirstAdds, o.ThirdAdds) = (TfvGriefsPart.Fire, TfvGriefsPart.Chains);
        (o.FirstRings, o.SecondRings, o.ThirdRings, o.FourthRings) = (TfvRing.Light, TfvRing.Dark, TfvRing.Light, TfvRing.Dark);
        (o.FirstChains, o.SecondChains, o.ThirdChains) = (MeleeDpsA, PhysRangedDps, MeleeDpsA);
        (o.FirstSpinelash, o.SecondSpinelash, o.ThirdSpinelash) = (PhysRangedDps, MeleeDpsA, RegenHealer);
        (o.FirstTail, o.SecondTail, o.ThirdTail) = (TfvSide.West, TfvSide.East, TfvSide.West);
        (o.FirstSinBearer, o.FirstDrain, o.SecondDrain) = (MainTank, TfvBoss.EminentGrief, TfvBoss.DevouredEater);
    }

    // ---- the timeline

    private static float[] Times(int count, params float[] at) => [.. at.SelectMany(time => Enumerable.Repeat(time, count))];

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (ActionId.BlazeRows, true, [10f, 369.99f]),
        (ActionId.BlazeColumns, true, [167.55f, 291.86f]),
        (ActionId.BlazeColumnsSecond, false, [20.98f, 380.98f]),
        (ActionId.BlazeRowsSecond, false, [178.56f, 302.84f]),
        (ActionId.CrystalComes, false, Times(6, 19.73f, 27.73f, 177.28f, 185.3f, 301.57f, 309.57f, 379.71f, 387.73f)),
        (ActionId.BlazeFirst, true, Times(12, 46.03f, 198.67f, 325.91f, 433.07f)),
        (ActionId.BoundsOfSin, true, [30.02f, 190.65f, 282.87f, 410.07f, 505.47f]),
        (ActionId.BoundsPull, false, [34.05f, 194.68f, 286.89f, 414.09f, 509.49f]),
        (ActionId.BoundsCircle, false, [40.8f, 293.66f, 421.79f]),
        (ActionId.BoundsDonut, false, [202.38f, 517.2f]),
        (ActionId.AbyssalSun, false, [46.09f, 412.08f]),
        (ActionId.BladeMiddleShort, true, [56.98f]),
        (ActionId.FireLong, true, [56.98f]),
        (ActionId.BladeSidesLong, true, [237.53f, 397f]),
        (ActionId.ChainsShort, true, [237.53f, 397f]),
        (ActionId.BladeMiddleLong, true, [516.43f]),
        (ActionId.FireShort, true, [516.43f]),
        (ActionId.BladeShortHit, false, [62f]),
        (ActionId.BladeLongHit, false, [245.55f, 245.55f, 405.02f, 405.02f, 524.45f]),
        (ActionId.ChainsShortHit, false, [242.55f, 402.02f]),
        (ActionId.FirePuddle, false, Times(4, 67.17f, 523.6f)),
        (ActionId.SpinelashMark, true, [80.06f, 256.69f, 419.1f]),
        (ActionId.Spinelash, true, [90.19f, 266.8f, 429.22f]),
        (ActionId.SpinelashHit, false, [93.17f, 269.81f, 432.22f]),
        (ActionId.SpinelashPose, false, [95f, 271.61f, 433.29f]),
        (ActionId.ShacklesOfGreaterSanctity, true, [106.31f]),
        (ActionId.ShackleHealing, false, [110.1f]),
        (ActionId.ShackleAbilities, false, [110.1f, 110.1f]),
        (ActionId.HellishEarth, true, [114.33f]),
        (ActionId.Eruption, true, [.. Times(3, 124.44f, 126.44f, 128.45f, 172.6f, 174.6f, 176.61f), .. Times(4, 474.33f, 476.33f, 478.34f, 499.45f, 501.46f, 503.46f)]),
        (ActionId.LashingsTailWest, true, [123.38f, 459.25f]),
        (ActionId.LashingsTailEast, true, [148.49f]),
        (ActionId.LashingsFirst, false, [129.69f, 154.8f, 465.56f]),
        (ActionId.LashingsRest, false, [130.4f, 131.04f, 155.51f, 156.16f, 466.26f, 466.91f]),
        (ActionId.LashingsTail, true, [131.71f, 156.82f, 467.6f]),
        (ActionId.LashingsTail, false, [134.03f, 159.14f, 469.91f]),
        (ActionId.UnholyDarkness, true, [139.41f, 334.96f]),
        (ActionId.LastUnholyDarkness, true, [533.52f]),
        (ActionId.LastUnholyDarknessHit, false, [543.3f]),
        (ActionId.CrimeAndPunishment, true, [226.54f]),
        (ActionId.SinBearer, false, [233.32f]),
        (ActionId.FeveredFlame, true, [356.92f]),
        (ActionId.DrainGriefFirst, true, [313.97f]),
        (ActionId.DrainEaterSecond, true, [313.97f]),
        (ActionId.DrainEaterFirst, true, [478.32f]),
        (ActionId.DrainGriefSecond, true, [478.32f]),
    ];

    [Test]
    public void EveryCastComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.08f), Natives.Data.ActionName(action) + $" {action}");
        });
    }

    // One kill's own swings, and none while a bar holds them.
    [Test]
    public void TheBossesSwingAsInTheFight()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        Assert.Multiple(() =>
        {
            Assert.That(Times(run, "ability", ActionId.GriefsSwing), Is.EqualTo(Swings.Griefs).Within(0.05f));
            Assert.That(Times(run, "ability", ActionId.EatersSwing), Is.EqualTo(Swings.Eaters).Within(0.05f));
            Assert.That(Swings.Griefs.Zip(Swings.Griefs.Skip(1), (one, next) => next - one), Has.All.GreaterThan(1.9f));
        });
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.Bind, 34.07f, 3f, 4), (StatusId.Bind, 194.7f, 3f, 4), (StatusId.Bind, 286.91f, 3f, 4), (StatusId.Bind, 414.11f, 3f, 4), (StatusId.Bind, 509.5f, 3f, 4),
        (StatusId.Bind, 88.09f, 6f, 1), (StatusId.Bind, 264.7f, 6f, 1), (StatusId.Bind, 427.12f, 6f, 1),
        (StatusId.TowerBleeding, 46.71f, 12f, 4), (StatusId.TowerBleeding, 412.7f, 12f, 4),
        (StatusId.UnholyBleeding, 147.14f, 15f, 4), (StatusId.UnholyBleeding, 342.69f, 15f, 4), (StatusId.UnholyBleeding, 544.25f, 15f, 4),
        (StatusId.ChainsOfCondemnation, 242.8f, 2f, 4), (StatusId.ChainsOfCondemnation, 402.27f, 2f, 4),
        (StatusId.SearingChains, 74f, 12f, 4), (StatusId.SearingChains, 289.82f, 12f, 4), (StatusId.SearingChains, 450.23f, 12f, 4),
        (StatusId.ShackledHealing, 110.71f, 65f, 1), (StatusId.ShackledAbilities, 110.71f, 65f, 2),
        (StatusId.HellishEarth, 120.83f, 0f, 1),
        (StatusId.SinBearer, 233.9f, 60f, 1),
    ];

    [Test]
    public void EveryStatusComesAtItsTimeForAsLong()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var gains = run.Rows.Where(r => r["kind"] == "status_gain" && run.Seats.ContainsKey(r["actor"])).ToList();

        Assert.Multiple(() =>
        {
            foreach (var (status, at, lasts, holders) in Statuses)
            {
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.08f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at}, of {string.Join(" ", gains.Where(r => r["id"] == $"{status}").Select(Time))}");
                Assert.That(given.Select(Lasts), Has.All.EqualTo(lasts).Within(0.1f), $"{status} at {at}");
            }
        });
    }

    private const string Marker = "0x22", Tether = "0x23";

    private static List<Dictionary<string, string>> Shown(Played run, string category, int at, uint id) =>
        [.. run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == category && r["p"].Split(',')[at] == $"0x{id:X}")];

    // The line comes at whom Spinelash marked, not at himself.
    [Test]
    public void TheSpinelashSignNamesWhomItGoesAt()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var signs = run.Rows.Where(r => r["kind"] is "ac" or "ac_self" or "ac_target" && r["id"] == Marker && r["p"].Split(',')[0] == $"0x{LockonId.LineStack:X}").ToList();

        Assert.That(signs.Select(r => run.Seats.GetValueOrDefault($"{Convert.ToUInt64(r["p"].Split(',')[1], 16):X8}")), Is.EqualTo(new[] { PhysRangedDps, MeleeDpsA, RegenHealer }));
        Assert.That(signs.Select(r => r["actor"]).Where(run.Seats.ContainsKey), Is.Empty, "over a player");
    }

    [Test]
    public void EveryMarkerShowsAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        void Marks(uint id, IReadOnlyList<(float At, PartyRole[] On)> times)
        {
            var shown = Shown(run, Marker, 0, id);
            Assert.That(shown.Select(Time), Is.EqualTo(times.SelectMany(one => one.On.Select(_ => one.At))).Within(0.08f), $"marker {id}");
            Assert.That(shown.Where(r => run.Seats.ContainsKey(r["actor"])).GroupBy(r => MathF.Round(Time(r))).Select(one => one.Select(r => run.Seats[r["actor"]]).Order().ToArray()),
                Is.EqualTo(times.Select(one => one.On.Order().ToArray())), $"marker {id}");
        }

        PartyRole[] supports = [MainTank, RegenHealer], damage = [MeleeDpsA, PhysRangedDps];
        Assert.Multiple(() =>
        {
            Marks(LockonId.LightRing, [(36.95f, supports), (209.5f, damage), (305.75f, supports), (427.95f, damage)]);
            Marks(LockonId.DarkRing, [(36.95f, damage), (209.5f, supports), (305.75f, damage), (427.95f, supports)]);
            Marks(LockonId.SearingChains, [(69.98f, All), (285.8f, All), (446.21f, All)]);
            Marks(LockonId.SpinelashTarget, [(82.8f, [PhysRangedDps]), (259.41f, [MeleeDpsA]), (421.83f, [RegenHealer])]);
            Assert.That(Shown(run, Marker, 0, LockonId.LineStack).Select(Time), Is.EqualTo(new[] { 90.19f, 266.8f, 429.22f }).Within(0.13f), "the line's");
            Assert.That(Shown(run, Marker, 0, LockonId.LineStack).Select(r => r["actor"]).Where(run.Seats.ContainsKey), Is.Empty, "on Grief");
        });
    }

    [Test]
    public void EveryTetherShowsAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        List<float> Drawn(uint id) => Shown(run, Tether, 1, id).Select(Time).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(Drawn(TetherId.SearingChains).Distinct(), Is.EqualTo(new[] { 74f, 289.82f, 450.23f }).Within(0.05f), "between two players each");
            Assert.That(Drawn(TetherId.HellishEarth).First(), Is.EqualTo(114.33f).Within(0.06f), "Grief's to the farthest");
            Assert.That(Drawn(TetherId.Flameborn), Has.Count.GreaterThanOrEqualTo(5), "the Flameborn's to whoever hit them");
            Assert.That(Drawn(TetherId.Flameborn), Has.All.InRange(364.1f, 382f));
        });
    }

    // ---- a later start

    private static readonly TfvPart[] LaterParts = [.. TfvParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it, but for what `ACrystalsWayIsToldBeforeItComes` is about.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] TfvPart part)
    {
        var starts = TfvParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Where(t => t > 1.5f || action != ActionId.BlazeColumnsSecond).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.08f), Natives.Data.ActionName(action) + $" {action}");
        });
    }

    // Some seconds in, a later start stands as the whole fight does then: the bosses, the party, its colours and what it
    // carries. What is left of a Vengeance is a guess, and enough of it for what comes.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] TfvPart part)
    {
        var seed = Random.Shared.Next();
        var after = part == TfvPart.HellishEarth ? 4f : 6f;
        var at = TfvParts.FightClock(part) + after;
        Stood? whole = null, later = null;
        Play(null, seed, Rolled, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); });
        Play(part, seed, Rolled, stopAt: after + 0.1f, probe: p => { if (p.Crossed(after)) later = Look(p); });

        Assert.Multiple(() =>
        {
            Assert.That(later!.Bosses, Is.EqualTo(whole!.Bosses));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(2f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
            Assert.That(later.Windows, Is.EqualTo(whole.Windows));
            Assert.That(later.Passes, Is.EqualTo(whole.Passes));
            Assert.That(later.Minions, Has.Count.EqualTo(whole.Minions.Count));
            foreach (var (one, other) in later.Minions.Zip(whole.Minions)) Assert.That(Vector2.Distance(one, other), Is.LessThan(5f), "the minion, beside the tank");
        });
    }

    private sealed record Stood(List<Vector2> Bosses, Dictionary<PartyRole, Vector2> Party, List<string> Statuses, List<int> Windows, int Passes, List<Vector2> Minions);

    private static Stood Look(ScenarioProbe p)
    {
        var fight = State(p).Fight;
        return new Stood([fight.Grief!.Position.Flat(), fight.Eater!.Position.Flat()], All.ToDictionary(role => role, role => Flat(p.Member(role)!.Position)),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}")).Order().ToList(),
            [.. Enumerable.Range(0, 3).Where(fight.Spinelash.IsBroken)], fight.Crime.Passes,
            [.. p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == BNpcBaseId.VodorigaMinion && enemy.IsActive).Select(enemy => enemy.Position.Flat())]);
    }

    internal static TfvState State(ScenarioProbe p) => ((TfvScenario)p.Game.ActiveScenario!).LastState!;

    // ---- the bots' clean run, whatever is rolled

    // The catalog's sunny days play the plan as it comes.
    [Test]
    public void EveryPlanClearsTheFlameborn([Values] TfvFlamePlan plan)
    {
        foreach (var _ in Enumerable.Range(0, Math.Max(3, TestContext.Parameters.Get("SunnySeeds", 0))))
            Play(TfvPart.FeveredFlame, Random.Shared.Next(), o => o.FlamePlan = plan, stopAt: 43f);
    }

    [Test]
    public void TheSafetySpotsBreakEveryChain([Values(TfvPart.SearingChains, TfvPart.BoundsWithChains, TfvPart.SecondTowers)] TfvPart part)
    {
        foreach (var _ in Enumerable.Range(0, Math.Max(3, TestContext.Parameters.Get("SunnySeeds", 0))))
            Play(part, Random.Shared.Next(), o => o.ChainSpots = TfvChainSpots.Safety, stopAt: part == TfvPart.SecondTowers ? 62f : 16f);
    }

    // As many bursts as the plan leaves Flameborn, none on the heels of another.
    [TestCase(TfvFlamePlan.OneMerge, 4)]
    [TestCase(TfvFlamePlan.TwoMerges, 3)]
    [TestCase(TfvFlamePlan.TripleMerge, 3)]
    public void TheFlamebornBurstOneAtATime(TfvFlamePlan plan, int bursts)
    {
        var run = Play(TfvPart.FeveredFlame, Random.Shared.Next(), o => o.FlamePlan = plan, stopAt: 43f);
        var goOff = Times(run, "ability", ActionId.SelfDestruct);
        Assert.That(goOff, Has.Count.EqualTo(bursts));
        Assert.That(goOff.Zip(goOff.Skip(1), (one, next) => next - one), Has.All.GreaterThan(5f));
    }

    // ---- helpers

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<string> Failures,
        IReadOnlyList<Death> Deaths, IReadOnlyList<string> Chat);

    internal static Played Play(TfvPart? part, int seed, Action<TfvStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true, bool mitigates = false, bool god = false,
        (int, int) spawnFrames = default)
    {
        SimTimeline? timeline = null;
        IReadOnlyList<string> chat = [];
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(TfvScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = god,
            SpawnFrames = spawnFrames,
            UserActionsEnabled = mitigates,
            Overrides = overrides =>
            {
                var o = (TfvStateOverrides)overrides;
                set?.Invoke(o);
                o.Parts = part ?? TfvPart.Pull;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                chat = p.Chat;
                foreach (var role in All)
                    if (p.Member(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
            },
        });
        if (passes) Assert.That(run.Passed, run.ToString);
        else Assert.That(run.Failure, Is.Null, run.ToString);
        return new Played(timeline!.Rows, seats, [.. run.MechanicFailures.Select(failure => failure.Reason)], run.Deaths, chat);
    }

    internal static List<float> Times(Played run, string kind, uint actionId)
        => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    internal static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    internal static void Stand(ScenarioProbe p, PartyRole role, Vector2 at) => p.Member(role)!.SetPosition(new Placement(at.OnTheFloor(), 0f));

    internal static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
