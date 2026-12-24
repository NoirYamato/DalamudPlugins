using System.Globalization;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P2KingThordan;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole of P2 from the pull, whose clock every time below is on. `Rolled` pins every roll but the exact towers:
//
//   Strength  safe line north and south, the first group south; Ser Guerrique east; King Thordan lands north, so the
//             paladins stand at (8.7, 5) and (-8.7, 5); leaps on M1, M2 and R1, tethers on H1 and H2; long Bladedance
//   Sanctity  gazes from north and south; Ser Zephirin north-east, so the first group goes south-west; charges clockwise;
//             the swords MT and OT; Prey on R1 (north) and R2 (south); six outer towers
//   swings    his right first, then his left first
public class DsrP2KingThordanScenarioTests
{
    internal static void Rolled(DsrP2KingThordanStateOverrides o)
    {
        o.SafeLine = DsrP2Line.NorthSouth;
        o.HeavyImpact = DsrP2Cardinal.East;
        o.LeapSide = DsrP2Direction.North;
        foreach (var role in new[] { MeleeDpsA, MeleeDpsB, PhysRangedDps }) o.Leap[role] = true;
        foreach (var role in new[] { RegenHealer, ShieldHealer, CasterDps }) o.Leap[role] = false;
        o.AdelphelTether = RegenHealer;
        o.JanlenouxTether = ShieldHealer;
        o.Bladedance = DsrP2Bladedance.Long;
        o.GazeSide = DsrP2Direction.North;
        o.Eye = DsrP2Eye.Opposite;
        o.Zephirin = DsrP2Corner.Northeast;
        o.Blades = DsrP2Turn.Clockwise;
        o.Sword[MainTank] = DsrP2Sword.First;
        o.Sword[OffTank] = DsrP2Sword.Second;
        o.PreyOn = DsrP2PreyOn.Dps;
        o.Prey[PhysRangedDps] = true;
        o.Prey[CasterDps] = true;
        o.Towers = DsrP2Towers.SixAndTwo;
        o.FirstSwing = DsrP2Swing.RightFirst;
        o.SecondSwing = DsrP2Swing.LeftFirst;
    }

    private static NegativeRun<DsrP2KingThordanScenario> Phase(PartyRole player, Action<DsrP2KingThordanStateOverrides>? tweak = null)
        => Negative<DsrP2KingThordanScenario>(player).Overrides<DsrP2KingThordanStateOverrides>(o =>
        {
            Rolled(o);
            tweak?.Invoke(o);
        });

    // ---- the timeline

    private static float[] Each(int count, params float[] at) => at.SelectMany(time => Enumerable.Repeat(time, count)).ToArray();

    private static float[] Spheres(float after) => Each(2, 2.45f, 2.77f, 3.12f, 4.06f, 4.37f, 4.72f, 5.62f, 5.93f, 6.28f).Select(burst => 111.25f + burst + after).ToArray();

    private static readonly float[] Bladedances = Each(2, 62.30f, 62.75f, 63.20f, 63.65f, 64.10f, 64.55f);

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (ActionId.ThordanAttack, false, [4.03f, 7.15f, 74.13f]),
        (P2ActionId.AscalonsMercyConcealed, true, [9.20f, 44.47f]),
        (P2ActionId.AscalonsMercyConcealedHit, true, Each(8, 12.28f, 47.54f)),
        (ActionId.AscalonsMight, false, [15.31f, 16.97f, 18.62f, 83.29f, 84.97f, 86.62f]),
        (ActionId.ThordanJumps, false, [21.47f, 49.61f, 61.94f, 89.47f, 117.40f]),
        (ActionId.KnightsOfTheRound, false, [22.58f, 90.58f]),
        (P2ActionId.StrengthOfTheWard, true, [25.70f]),
        (ActionId.LightningStorm, true, [36.38f]),
        (P2ActionId.SpiralThrust, true, Each(3, 36.38f)),
        (ActionId.HeavyImpact, true, [36.38f]),
        (ActionId.HeavyImpactHit, true, [36.38f]),
        (ActionId.LightningStormHit, false, Each(8, 42.55f)),
        (ActionId.HeavyImpactRings[0], false, [44.29f]),
        (ActionId.HeavyImpactRings[1], false, [46.16f]),
        (ActionId.HeavyImpactRings[2], false, [48.04f]),
        (ActionId.HeavyImpactRings[3], false, [49.91f]),
        (P2ActionId.DimensionalCollapse, true, [49.48f]),
        (P2ActionId.DimensionalCollapsePool, true, Each(8, 49.48f)),
        (P2ActionId.Conviction, true, [51.25f]),
        (P2ActionId.ConvictionTower, true, Each(6, 51.25f)),
        (P2ActionId.DragonsRage, true, [52.81f]),
        (P2ActionId.SkywardLeap, false, [58.49f, 58.51f, 58.53f]),
        (ActionId.HolyShieldBash, false, Each(2, 58.86f)),
        (P2ActionId.DragonsRageHit, false, [59.00f]),
        (ActionId.HolyShieldBashCone, false, Each(2, 59.57f)),
        (ActionId.HolyBladedance, false, Each(2, 60.95f)),
        (ActionId.HolyBladedanceHit, false, Bladedances),
        (ActionId.AncientQuaga, true, [64.01f]),
        (ActionId.HeavenlyHeel, true, [76.19f]),
        (P2ActionId.SanctityOfTheWard, true, [93.70f]),
        (ActionId.DragonsGaze, true, [106.31f]),
        (P2ActionId.SacredSever, false, [111.25f, 113.03f, 114.81f, 116.60f]),
        (P2ActionId.ShiningBlade, false, Each(2, 111.34f, 112.90f, 114.46f)),
        (ActionId.DragonsGazeHit, false, [111.40f]),
        (ActionId.DragonsGlory, false, [111.40f]),
        (ActionId.BrightFlare, true, Spheres(-1f)),
        (P2ActionId.FirstConviction, true, [121.64f]),
        (P2ActionId.FirstConvictionTower, true, Each(8, 121.64f)),
        (P2ActionId.HolyComet, true, [121.68f]),
        (P2ActionId.HeavensStake, true, [121.73f]),
        (P2ActionId.HeavensStakeCircle, true, Each(4, 121.73f)),
        (P2ActionId.HeavensStakeDonut, true, [121.73f]),
        (P2ActionId.HiemalStorm, true, [121.77f]),
        (P2ActionId.HiemalStormHit, false, Each(4, 129.37f)),
        (P2ActionId.HolyCometLands, false, Each(2, 135.06f, 136.49f, 137.91f, 139.33f, 140.76f, 142.19f, 143.61f)),
        (P2ActionId.SecondConviction, true, [136.00f]),
        (P2ActionId.SecondConvictionTower, true, Each(8, 136.00f)),
        (ActionId.FaithUnmoving, true, [140.05f]),
        (P2ActionId.ThordanReappears, false, [151.47f]),
        (P2ActionId.UltimateEnd, false, [156.54f]),
        (P2ActionId.UltimateEndHit, false, [164.95f]),
        (P2ActionId.ThordanWalks, false, [170.72f]),
        (P2ActionId.BroadSwingRight, true, [174.40f]),
        (P2ActionId.BroadSwingLeft, true, [182.82f]),
        (P2ActionId.BroadSwingHit, false, [178.23f, 179.17f, 180.19f, 186.65f, 187.59f, 188.61f]),
    ];

    private static readonly (uint Action, float[] At)[] Hits =
    [
        (P2ActionId.AscalonsMercyConcealedHit, Each(8, 13.78f, 49.05f)),
        (P2ActionId.SpiralThrust, Each(3, 42.37f)),
        (ActionId.HeavyImpactHit, [42.37f]),
        (P2ActionId.DimensionalCollapsePool, Each(8, 58.44f)),
        (P2ActionId.ConvictionTower, Each(6, 62.23f)),
        (ActionId.AncientQuaga, [69.99f]),
        (ActionId.HeavenlyHeel, [80.17f]),
        (ActionId.BrightFlare, Spheres(0f)),
        (P2ActionId.FirstConvictionTower, Each(8, 133.63f)),
        (P2ActionId.HeavensStakeCircle, Each(4, 129.22f)),
        (P2ActionId.HeavensStakeDonut, [129.22f]),
        (P2ActionId.SecondConvictionTower, Each(8, 146.97f)),
        (ActionId.FaithUnmoving, [144.02f]),
    ];

    [Test]
    public void EveryCastAndHitComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.07f), $"{action:X}");
            foreach (var (action, at) in Hits)
                Assert.That(Times(run, "ability", action), Is.EqualTo(at).Within(0.09f), $"{action:X} hits");
            Assert.That(Times(run, "ability", P2ActionId.EternalConviction), Is.Empty, "every tower is soaked");
            Assert.That(Times(run, "ability", P2ActionId.HolyImpact), Is.Empty, "no two comets link");
            var known = Casts.Select(cast => cast.Action).ToHashSet();
            Assert.That(run.Rows.Where(r => r["kind"] is "cast" or "ability" && !run.Seats.ContainsKey(r["actor"])).Select(r => uint.Parse(r["id"])).Where(id => !known.Contains(id)).Distinct(), Is.Empty,
                "nothing else is cast");
        });
    }

    // The short dance is three hits from Ser Adelphel and four from Ser Janlenoux, and starts sooner.
    [Test]
    public void TheShortBladedanceStartsSoonerAndHitsSevenTimes()
    {
        var run = Play(DsrP2KingThordanPart.SkywardLeap, Random.Shared.Next(), o => o.Bladedance = DsrP2Bladedance.Short);
        Assert.That(Times(run, "ability", ActionId.HolyBladedanceHit).Select(at => at + 47.5f), Is.EqualTo(new[]
            { 61.88f, 61.88f, 62.33f, 62.33f, 62.78f, 62.78f, 63.23f }).Within(0.08f));
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.LightningResistanceDownII, 42.55f, 3f, 8),
        (P2StatusId.AreaOfInfluenceUp, 52.40f, 7f, 8),
        (StatusId.PhysicalVulnerabilityUp, 58.51f, 6f, 3),
        (StatusId.MagicVulnerabilityUp, 58.51f, 3f, 3),
        (StatusId.DownForTheCount, 58.86f, 6f, 2),
        (StatusId.SlashingResistanceDown, 81.05f, 15f, 1),
        (StatusId.PhysicalVulnerabilityUp, 111.96f, 2f, 4),
        (StatusId.PhysicalVulnerabilityUp, 113.74f, 2f, 4),
        (StatusId.PhysicalVulnerabilityUp, 115.52f, 2f, 4),
        (StatusId.PhysicalVulnerabilityUp, 117.31f, 2f, 4),
        (P2StatusId.Prey, 121.59f, 23f, 2),
        (StatusId.IceResistanceDownII, 129.37f, 3f, 8),
        (P2StatusId.Discomposed, 168.54f, 0f, 1),
    ];

    [Test]
    public void EveryStatusComesAtItsTimeForAsLong()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var gains = run.Rows.Where(r => r["kind"] == "status_gain").ToList();

        Assert.Multiple(() =>
        {
            foreach (var (status, at, lasts, holders) in Statuses)
            {
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.09f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at}, given at {string.Join(" ", gains.Where(r => r["id"] == $"{status}").Select(Time))}");
                Assert.That(given.Select(Lasts), Has.All.EqualTo(lasts).Within(0.1f), $"{status} at {at}");
            }
            Assert.That(gains.Where(r => r["id"] == $"{StatusId.DownForTheCount}").Select(r => r["detail"]), Has.All.Contains("param=3783"), "floored, not merely stunned");
            foreach (var mistake in new[] { StatusId.DamageDown, StatusId.Hysteria, StatusId.Heavy, StatusId.Paralysis, StatusId.Stun, StatusId.Burns, StatusId.Frostbite })
                Assert.That(gains.Where(r => r["id"] == $"{mistake}"), Is.Empty, $"{mistake}");
        });
    }

    [Test]
    public void TheMarkersAndTethersComeAtTheirTimes()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            Assert.That(Marks(run, P2LockonId.SkywardLeap), Is.EqualTo(new[] { (49.39f, MeleeDpsA), (49.39f, MeleeDpsB), (49.39f, PhysRangedDps) }).Using<(float, PartyRole)>(Same));
            Assert.That(Marks(run, P2LockonId.FirstSword), Is.EqualTo(new[] { (103.14f, MainTank) }).Using<(float, PartyRole)>(Same));
            Assert.That(Marks(run, P2LockonId.SecondSword), Is.EqualTo(new[] { (103.14f, OffTank) }).Using<(float, PartyRole)>(Same));
            Assert.That(Marks(run, P2LockonId.Prey), Is.EqualTo(new[] { (121.59f, PhysRangedDps), (121.59f, CasterDps) }).Using<(float, PartyRole)>(Same));
            var tethers = Tethers(run, P2TetherId.HolyShieldBash);
            Assert.That(tethers.Take(2).Select(t => t.At), Has.All.EqualTo(53.75f).Within(0.07f));
            Assert.That(tethers.Take(2).Select(t => t.To), Is.EquivalentTo(new PartyRole?[] { RegenHealer, ShieldHealer }));
            Assert.That(tethers.GroupBy(t => t.From).Select(own => own.Last().To), Is.EquivalentTo(new PartyRole?[] { MainTank, OffTank }), "a tank ends with each");
        });

        static bool Same((float At, PartyRole Role) a, (float At, PartyRole Role) b) => MathF.Abs(a.At - b.At) < 0.07f && a.Role == b.Role;
    }

    [Test]
    public void HisHealthGoesDownAsAClearTakesIt()
    {
        var shares = new Dictionary<float, float>();
        Play(null, Random.Shared.Next(), probe: p =>
        {
            foreach (var at in new[] { 1f, 24f, 65f, 89f, 152f, 189f })
                if (p.Crossed(at)) shares[at] = ShareOf(Scenario(p).LastState!.Thordan!);
        });
        Assert.That(shares.OrderBy(one => one.Key).Select(one => one.Value), Is.EqualTo(new[] { 1f, 0.71f, 0.62f, 0.42f, 0.31f, 0.01f }).Within(0.02f));
    }

    private static float ShareOf(SimEnemy enemy) => enemy.Proxy!.Health / (float)enemy.Proxy.MaxHealth;

    [Test]
    public void TheMusicStartsOnceHeIsPulledAndPlaysOnFromThereOnALaterStart()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Switches(Play(null, Random.Shared.Next(), stopAt: 5f)), Is.EqualTo(new[] { (0f, 1), (1.12f, (int)BgmId.KnightsOfTheRound) }).Using<(float, int)>(
                (a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.07f && a.Item2 == b.Item2));
            Assert.That(Switches(Play(DsrP2KingThordanPart.StrengthOfTheWard, Random.Shared.Next(), stopAt: 5f)), Is.Empty);
        });

        static List<(float, int)> Switches(Played run)
            => run.Rows.Where(r => r["kind"] == "bgm" && r["detail"] == "switch").Select(r => (Time(r), int.Parse(r["id"]))).ToList();
    }

    // Where each stands, on a run's own rolls.
    [Test]
    public void EveryKnightStandsWhereHeShould()
    {
        var seen = new Dictionary<string, (Vector2 At, float Facing)>();
        var run = Play(null, Random.Shared.Next(), probe: p =>
        {
            foreach (var at in new[] { 25f, 36f, 47f, 51f, 63f, 103f, 105f, 118.5f, 135f, 155f, 160f, 174f })
                if (p.Crossed(at))
                    foreach (var enemy in Enemies(p).Where(enemy => enemy.BNpcBaseId is > 12590 and < 12640)) seen.TryAdd($"{enemy.BNpcBaseId} {at:0}", (Flat(enemy.Position), enemy.Rotation));
        });
        var state = run.State;

        Assert.Multiple(() =>
        {
            for (var i = 0; i < 8; i++)
            {
                Stands(StrengthKnights[i], 25, At(i * 45f, 8f));
            }
            Stands(DsrKnights.Ignasse, 36, At(state.Divers[0], 23f));
            Stands(DsrKnights.Paulecrain, 36, At(state.Divers[1], 23f));
            Stands(DsrKnights.Vellguine, 36, At(state.Divers[2], 23f));
            Stands(DsrKnights.Guerrique, 36, At(state.GuerriqueAt, 7f));
            Stands(DsrKnights.Adelphel, 47, At(state.AdelphelAt, 10f));
            Stands(DsrKnights.Janlenoux, 47, At(state.JanlenouxAt, 10f));
            Stands(DsrKnights.Grinnaux, 47, At(state.GrinnauxAt, 15f));
            Stands(DsrKnights.Hermenost, 47, At(state.HermenostAt, 23f));
            Stands(DsrKnights.KingThordan, 51, At(state.LandsAt, 23f));
            Stands(DsrKnights.KingThordan, 63, Vector3.Zero, RotationOf(state.HermenostAt));
            Stands(DsrKnights.Zephirin, 103, At(state.ZephirinAt, 15f));
            Stands(DsrKnights.Janlenoux, 103, new(-5f * state.BladesTurn, 0f, 0f), MathF.PI);
            Stands(DsrKnights.Adelphel, 103, new(5f * state.BladesTurn, 0f, 0f), 0f);
            Stands(DsrKnights.KingThordan, 105, At(state.GazeAt, 25f));
            Stands(DsrKnights.Charibert, 118.5f, new(0f, 0f, -6f));
            Stands(DsrKnights.Noudenet, 118.5f, new(6f, 0f, 0f));
            Stands(DsrKnights.Hermenost, 118.5f, new(0f, 0f, 6f));
            Stands(DsrKnights.Haumeric, 118.5f, new(-6f, 0f, 0f));
            Stands(DsrKnights.Grinnaux, 135, Vector3.Zero, 0f);
            Stands(DsrKnights.KingThordan, 155, new(0f, 0f, -19f), 0f);
            foreach (var (knight, stands) in UltimateEndKnights) Stands(knight, 160, stands);
            Assert.That(Vector2.Distance(seen["12604 174"].At, new(0f, -9f)), Is.LessThan(0.05f));
        });

        // Facing the middle unless it says otherwise.
        void Stands(DsrActor knight, float at, Vector3 spot, float? facing = null)
        {
            var key = $"{knight.BNpcBaseId} {at:0}";
            Assert.That(seen, Contains.Key(key), knight.Name);
            Assert.That(Vector2.Distance(seen[key].At, Flat(spot)), Is.LessThan(0.05f), $"{knight.Name} at {at}: {seen[key].At} for {spot}");
            var faces = facing ?? MathF.Atan2(-spot.X, -spot.Z);
            Assert.That(MathF.Abs(MathF.IEEERemainder(seen[key].Facing - faces, MathF.Tau)), Is.LessThan(0.05f), $"{knight.Name} faces wrong at {at}");
        }
    }

    // The boss can be hit and is listed until Strength, from Quaga to Sanctity and again from Ultimate End.
    [Test]
    public void KingThordanIsThereToHitWhenHeShouldBe()
    {
        var changes = new List<(float At, bool Targetable)>();
        Play(null, Random.Shared.Next(), Rolled, probe: p =>
        {
            var targetable = Scenario(p).LastState?.Thordan is { Targetable: true, InEnemyList: true };
            if (changes.Count == 0 || changes[^1].Targetable != targetable) changes.Add((p.Time, targetable));
        });
        Assert.That(changes.SkipWhile(change => !change.Targetable).Select(change => change.At), Is.EqualTo(new[] { 0f, 32.76f, 63.92f, 100.73f, 151.38f }).Within(0.12f));
    }

    [Test]
    public void TheEyeThePuddlesAndTheCheckpointsShow()
    {
        var puddles = new Dictionary<string, (float First, float Last, int Most)>();
        var run = Play(null, Random.Shared.Next(), Rolled, probe: p =>
        {
            foreach (var kind in p.World.Children.OfType<SimEventObject>().Where(o => o.IsAlive).GroupBy(o => $"{o.EObjRowId}"))
                puddles[kind.Key] = puddles.TryGetValue(kind.Key, out var before) ? (before.First, p.Time, Math.Max(before.Most, kind.Count())) : (p.Time, p.Time, kind.Count());
        });

        Assert.Multiple(() =>
        {
            Assert.That(puddles, Has.Count.EqualTo(2));
            Assert.That((puddles[$"{P2EObjId.FirePuddle}"].First, puddles[$"{P2EObjId.IcePuddle}"].First), Is.EqualTo((129.11f, 129.30f)).Using<(float, float)>(Close));
            Assert.That((puddles[$"{P2EObjId.FirePuddle}"].Last, puddles[$"{P2EObjId.IcePuddle}"].Last), Is.EqualTo((146.30f, 146.47f)).Using<(float, float)>(Close));
            Assert.That(puddles.Values.Select(kind => kind.Most), Has.All.EqualTo(4));
            Assert.That(Director(run), Is.EqualTo(new[] { (21.26f, "0x25"), (89.23f, "0x2F"), (151.30f, "0x39") }).Using<(float At, string Step)>((a, b) => MathF.Abs(a.At - b.At) < 0.07f && a.Step == b.Step));
            Assert.That(EyeEffects(run).Select(effect => effect.At), Is.EqualTo(new[] { 101.95f, 111.40f, 112.35f }).Within(0.07f));
            Assert.That(EyeEffects(run).Select(effect => (effect.Slot, effect.Flags)), Is.EqualTo(new[] { ("4", "flags=0x20001"), ("4", "flags=0x100001"), ("4", "flags=0x400020") }));
        });

        static bool Close((float, float) a, (float, float) b) => MathF.Abs(a.Item1 - b.Item1) < 0.08f && MathF.Abs(a.Item2 - b.Item2) < 0.08f;
    }

    private static IEnumerable<(float At, string Step)> Director(Played run)
        => run.Rows.Where(r => r["kind"] == "director" && r["id"] == "0x80000016").Select(r => (Time(r), r["p"].Split(',')[2]));

    private static IEnumerable<(float At, string Slot, string Flags)> EyeEffects(Played run)
        => run.Rows.Where(r => r["kind"] == "map_effect" && Time(r) > 1f).Select(r => (Time(r), r["id"], r["detail"].Split(' ')[^1]));

    // ---- what each mechanic punishes, one mistake at a time

    // He turned to north by then, so the group stands south of him and the main tank north.
    [Test]
    public void StayingInTheStackKillsInAscalonsMercy()
        => Phase(CasterDps).FreezeAt(12.2f).ShouldKill(P2ActionId.AscalonsMercyConcealedHit, CasterDps).ShouldKillNoOneElse();

    [Test]
    public void StandingBesideTheTankInAscalonsMightKills()
        => Kills(ActionId.AscalonsMight, CasterDps, Broken(CasterDps, new Takeover(14.9f, null), 17f, at: [(15.2f, p => Beside(p, CasterDps, MainTank))]), CasterDps);

    // Both cones reach 45 degrees to either side of his tank.
    [TestCase(40f, true)]
    [TestCase(-40f, true)]
    [TestCase(50f, false)]
    public void AscalonsMightAndHisSwingReachFortyFiveDegreesToEitherSide(float off, bool reached)
    {
        void Aside(ScenarioProbe p) => Put(p, CasterDps, OffHisTank(p, off));
        var might = Broken(CasterDps, new Takeover(14.9f, null), 16.5f, at: [(15.2f, Aside)]);
        var swing = Broken(CasterDps, new Takeover(6.5f, null), 8.5f, at: [.. Pinned(7f, 7.2f, Aside)]);
        Assert.Multiple(() =>
        {
            Assert.That(might.Deaths.Select(d => (d.Role, d.ActionId)), reached ? Is.EqualTo(new[] { (CasterDps, (uint?)ActionId.AscalonsMight) }) : Is.Empty, might.ToString);
            Assert.That(swing.MechanicFailures.Select(f => f.Reason), reached ? Has.Some.Contains("in front of King Thordan") : Is.Empty, swing.ToString);
        });
    }

    // One swing leaves a non-tank alive and fails the run; the next one kills.
    [TestCase(7.1f, false)]
    [TestCase(3.98f, true)]
    public void StandingInFrontOfHisAutoAttacksKillsAtTheSecond(float from, bool kills)
    {
        var run = Broken(CasterDps, new Takeover(3.9f, null), 9f, at: [.. Pinned(from, 7.2f, p => Beside(p, CasterDps, MainTank))]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), kills ? Is.EqualTo(new[] { (CasterDps, (uint?)ActionId.ThordanAttack) }) : Is.Empty, run.ToString);
            Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.Some.Contains("in front of King Thordan"), run.ToString);
        });
    }

    // One cone more than its own reaches it, or two.
    [TestCase(1)]
    [TestCase(2)]
    public void OnlyASecondConeOfAscalonsMercyKillsATank(int cones)
    {
        var weak = false;
        var run = Broken(MainTank, new Takeover(12.1f, null), 14.6f, at:
        [
            (12.24f, p =>
            {
                var state = Scenario(p).LastState!;
                var from = Degrees(Flat(p.Member(MainTank)!.Position) - Flat(state.Thordan!.Position));
                state.LockedCones.Clear();
                state.LockedCones.AddRange(Enumerable.Repeat(from, cones));
            }),
            (14.55f, p => weak = p.Member(MainTank)!.HasStatus(StatusId.DamageDown)),
        ]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), cones == 1 ? Is.Empty : Is.EqualTo(new[] { (MainTank, (uint?)P2ActionId.AscalonsMercyConcealedHit) }), run.ToString);
            if (cones == 1) Assert.That(weak, "a Damage Down at least");
        });
    }

    [Test]
    public void AHumanTankTakesAscalonsMightWithSomethingUp()
        => Phase(MainTank).FreezeAt(14.5f).WithMitigationChecks().ShouldKill(ActionId.AscalonsMight, MainTank);

    // On the diver's own line, 23 y in front of him.
    [Test]
    public void StandingInASpiralThrustKills()
        => Phase(MeleeDpsA).TeleportAt(41.8f, to: new(13f, -13f)).ShouldKill(P2ActionId.SpiralThrust, MeleeDpsA).ShouldKillNoOneElse();

    // Hallowed Ground takes the hit and not the throw.
    [Test]
    public void AnInvulnerableTankInASpiralThrustIsThrownOverTheEdge()
    {
        var run = Broken(MainTank, new Takeover(41.8f, new(13f, -13f)), 45f, at: [(41.9f, p => p.Member(MainTank)!.AddStatus(82, 10f))]);
        Assert.That(run.Deaths.Select(d => (d.Role, d.Cause)), Has.One.Items.And.All.Matches<(PartyRole Role, string Cause)>(
            d => d.Role == MainTank && d.Cause.Contains("thrown into the wall by a Spiral Thrust")), run.ToString);
    }

    // Out of Lightning Storm's way by then: only the ring reaches there. The first of them comes while the storm's hit still
    // tells, which only a tank lives through.
    [Test]
    public void AHeavyImpactRingOnTopOfLightningStormKillsAllButATank()
        => Phase(MeleeDpsA).TeleportAt(43.5f, to: new(9f, -9f)).ShouldKill(ActionId.HeavyImpactRings[0], MeleeDpsA).ShouldKillNoOneElse();

    [TestCase(OffTank, 43.5f, 9f, -9f, 44.29f)]
    [TestCase(MeleeDpsA, 45.5f, -7.5f, 0f, 46.16f)]
    public void AHeavyImpactRingFloorsAndWeakens(PartyRole seat, float moves, float x, float z, float hits)
    {
        var held = new List<ushort>();
        var run = Broken(seat, new Takeover(moves, new(x, z)), hits + 1.2f, at: [(hits + 1.1f, p => held.AddRange(p.Member(seat)!.ActiveStatusSnapshot.Select(s => s.StatusId)))]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty, run.ToString);
            Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.Some.Contains("Heavy Impact"), run.ToString);
            Assert.That(held, Has.Member(StatusId.Stun).And.Member(StatusId.DamageDown));
        });
    }

    [Test]
    public void OverlappingLightningStormsKill()
        => Phase(MeleeDpsA).TeleportAt(42.45f, to: new(0f, 17.5f)).ShouldKillSomeone(ActionId.LightningStormHit);

    [Test]
    public void ALeapReachingAnotherMarkedPlayerKills()
        => Phase(MeleeDpsA).TeleportAt(58.4f, to: new(0f, 3f)).ShouldKillSomeone(P2ActionId.SkywardLeap);

    // A leap leaves its player vulnerable, so one who joins the stack dies in it.
    [Test]
    public void TheDragonsRageKillsWhoeverALeapHasJustHit()
        => Kills(P2ActionId.DragonsRageHit, MeleeDpsA, Broken(MeleeDpsA, new Takeover(58.62f, new(0f, -20f)), 60.5f), MeleeDpsA);

    [Test]
    public void TheDragonsRageNeedsFourToShareIt()
        => Phase(CasterDps)
            .TeleportAt(58.9f, to: new(-14f, 14f))
            .MoveBotAt(58.6f, RegenHealer, new(0f, 6f))
            .ShouldKillSomeone(P2ActionId.DragonsRageHit);

    // Reached by one leap there, which nobody dies to.
    [Test]
    public void ADimensionalCollapsePoolSlowsAndWeakensOutToNineYalms()
    {
        var held = new List<ushort>();
        var run = Broken(CasterDps, new Takeover(57.9f, new(12.7f, -12.7f)), 59.5f, at: [(59.4f, p => held.AddRange(p.Member(CasterDps)!.ActiveStatusSnapshot.Select(s => s.StatusId)))]);
        Assert.Multiple(() =>
        {
            Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.Some.Contains("Dimensional Collapse"), run.ToString);
            Assert.That(held, Has.Member(StatusId.Heavy).And.Member(StatusId.DamageDown));
        });
    }

    // Both tanks fetch them; with the main tank already at its end one stays on a healer.
    [Test]
    public void ABashOnWhoeverIsNoTankKills()
        => Phase(MainTank).TeleportAt(53f, to: new(5.9f, -19.3f)).ShouldKillSomeone(ActionId.HolyShieldBash);

    // The other tether's holder stands in the line a hair in front of this one's, as two who stand under him do.
    [Test]
    public void ATankTakesATetherPastWhoeverHoldsTheOther()
    {
        PartyRole? holder = null;
        var stand = new Vector2(0f, -20f);
        var hairAhead = stand + 0.3f * Vector2.Normalize(new Vector2(8.66f, 5f) - stand);
        var pinned = Enumerable.Range(0, 50).Select(i => (53.6f + 0.02f * i, (Action<ScenarioProbe>)(p =>
        {
            Put(p, RegenHealer, stand);
            Put(p, ShieldHealer, hairAhead);
        })));
        var run = Broken(CasterDps, new Takeover(53.5f, new(0f, 6f)), 55f,
            at: [.. pinned, (54.7f, p => holder = PerRole.All.First(role => p.Member(role) == Scenario(p).LastState!.AdelphelsTether!.B))]);
        Assert.That(holder, Is.EqualTo(OffTank), run.ToString);
    }

    // Taken by King Thordan and not run across: 22 y long.
    [Test]
    public void ABashUnderTwentyFourYalmsKillsATankWithNothingUp()
        => Kills(ActionId.HolyShieldBash, MainTank, Broken(MainTank, new Takeover(53.95f, null), 60f), MainTank);

    [Test]
    public void AShortBashSparesATankUnderItsInvulnerability()
    {
        var run = Broken(MainTank, new Takeover(53.95f, null), 60f, at: [(57f, p => p.Member(MainTank)!.AddStatus(82, 10f))]);
        Assert.That(run.Deaths.Select(d => d.Role), Does.Not.Contain(MainTank), run.ToString);
    }

    [Test]
    public void StandingBesideTheBashedTankKills()
        => Kills(ActionId.HolyShieldBashCone, CasterDps, Broken(CasterDps, new Takeover(59.3f, null), 61f, at: [(59.45f, p => Beside(p, CasterDps, MainTank))]), CasterDps);

    [Test]
    public void AnUnsoakedTowerKillsAllButTheTanksAndParalysesAndWeakensThem()
    {
        var held = new List<PartyRole>();
        var weak = new List<PartyRole>();
        var run = Broken(PhysRangedDps, new Takeover(59.3f, null), 65f, at:
        [
            (64.8f, p =>
            {
                held.AddRange(Holding(p, StatusId.Paralysis));
                weak.AddRange(Holding(p, StatusId.DamageDown));
            }),
        ]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)),
                Is.EquivalentTo(PerRole.All.Where(role => !role.IsTank()).Select(role => (role, (uint?)P2ActionId.EternalConviction))), run.ToString);
            Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.Some.Contains("Conviction tower"), run.ToString);
            Assert.That(held, Is.SupersetOf(new[] { MainTank, OffTank }));
            Assert.That(weak, Is.SupersetOf(new[] { MainTank, OffTank }));
        });
    }

    // Nobody takes him back from the off tank, and the first Might meets the slashing resistance the Heel took.
    [Test]
    public void AscalonsMightKillsTheTankWhoTookHeavenlyHeel()
        => Kills(ActionId.AscalonsMight, MainTank, Broken(MainTank, new Takeover(81f, null), 84.5f), OffTank);

    // The off tank never provokes: the Heel lands on the main tank, who dies to the Might after it.
    [Test]
    public void ATankWhoKeepsHimThroughBothDies()
        => Kills(ActionId.AscalonsMight, OffTank, Broken(OffTank, new Takeover(74.5f, null), 84.5f), MainTank);

    [Test]
    public void TheHeelLeavesTheTankAliveUnderItsInvulnerabilityThroughTheMights()
    {
        var run = Broken(OffTank, new Takeover(74.5f, null), 89f, at: [(83f, p => p.Member(MainTank)!.AddStatus(82, 10f))]);
        Assert.That(run.Passed, run.ToString);
    }

    // Facing him in the north, facing the eye in the south, and facing neither.
    [TestCase(-25f, "King Thordan")]
    [TestCase(40f, "the eye")]
    [TestCase(null, null)]
    public void LookingAtEitherGazeCostsHysteria(float? facesTheOneAt, string? caught)
    {
        var held = false;
        var run = Broken(CasterDps, new Takeover(111.0f, null), 113.2f, at:
        [
            (111.3f, p =>
            {
                var caster = p.Member(CasterDps)!;
                caster.SetRotation(facesTheOneAt is { } south ? MathF.Atan2(-caster.Position.X, south - caster.Position.Z) : RotationOf(90f));
            }),
            (113.1f, p => held = p.Member(CasterDps)!.ActiveStatusSnapshot.Any(s => s.StatusId == StatusId.Hysteria)),
        ]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty, run.ToString);
            Assert.That(held, Is.EqualTo(caught is not null));
            if (caught is not null) Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.Some.Contains(caught), run.ToString);
        });
    }

    // The first group's caster on the other side: hit by the second group's Severs as well as his own at once.
    [Test]
    public void StandingWithTheOtherGroupForBothSeversKills()
        => Kills(P2ActionId.SacredSever, MeleeDpsA, Broken(MeleeDpsA, new Takeover(112.2f, null), 114.5f, at: [(112.5f, p => Beside(p, MeleeDpsA, OffTank))]), MeleeDpsA);

    [Test]
    public void ASeverSharedByTwoKills()
        => Phase(MeleeDpsA)
            .TeleportAt(111f, to: new(-14f, -14f))
            .MoveBotAt(109.0f, RegenHealer, new(-10f, 6.5f))
            .ShouldKillSomeone(P2ActionId.SacredSever);

    // Clear of every sphere yet on the way of the first charge.
    [Test]
    public void StandingInShiningBladesWayKills()
        => Phase(MeleeDpsA).TeleportAt(111.31f, to: new(-1f, -16f)).ShouldKillSomeone(P2ActionId.ShiningBlade);

    [Test]
    public void StandingInABrightspheresBurstKills()
        => Phase(MeleeDpsA).TeleportAt(113.2f, to: new(-5f, 4f)).ShouldKill(ActionId.BrightFlare, MeleeDpsA);

    [Test]
    public void ATankUnderItsInvulnerabilityLivesThroughACornerCircle()
    {
        var run = Broken(MainTank, new Takeover(128.6f, new(8.5f, -8.5f)), 129.65f, at: [(128.7f, p => p.Member(MainTank)!.AddStatus(82, 10f))]);
        Assert.That(run.Deaths.Select(d => d.Role), Does.Not.Contain(MainTank), run.ToString);
    }

    [Test]
    public void TheCornerCirclesKill()
        => Phase(CasterDps).TeleportAt(128.6f, to: new(8.5f, -8.5f)).ShouldKill(P2ActionId.HeavensStakeCircle, CasterDps);

    [Test]
    public void TheOuterRingKills()
        => Phase(CasterDps).TeleportAt(128.6f, to: new(0f, 16.5f)).ShouldKill(P2ActionId.HeavensStakeDonut, CasterDps);

    [Test]
    public void HiemalStormAloneKills()
        => Phase(CasterDps).TeleportAt(129.3f, to: new(0f, 0f)).ShouldKillSomeone(P2ActionId.HiemalStormHit);

    [TestCase(8.5f, -8.5f, StatusId.Burns, "the fire")]
    [TestCase(0f, 10.9f, StatusId.Frostbite, "the ice")]
    public void StandingInAPuddleBurnsOrFreezes(float x, float z, ushort status, string why)
    {
        var held = false;
        var run = Broken(OffTank, new Takeover(131f, new(x, z)), 132.5f, at: [(132.4f, p => held = p.Member(OffTank)!.HasStatus(status))]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty, run.ToString);
            Assert.That(held, Is.True);
            Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.Some.Contains(why), run.ToString);
        });
    }

    // Out of it before it hurts.
    [Test]
    public void LeavingTheIceAtOnceIsFine()
    {
        var run = Broken(OffTank, new Takeover(129.4f, new(0f, 10.9f)), 132.5f, takeovers: [new Takeover(131f, new(0f, 1f))]);
        Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.None.Contains("the ice"), run.ToString);
    }

    // The runner stands still for one drop: both comets burst, and a tank lives through one alone.
    [Test]
    public void TwoCometsOnOneSpotBurstAndKillEveryone()
    {
        SimTimeline? timeline = null;
        var run = Broken(PhysRangedDps, new Takeover(134.2f, null), 140.5f, takeovers: [new Takeover(135.4f, new(16f, -11f))], at: [(134f, p => timeline = p.Fake.Timeline)]);
        var bursts = timeline!.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{P2ActionId.HolyImpact}").Select(Time).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), Is.EquivalentTo(PerRole.All.Select(role => (role, (uint?)P2ActionId.HolyImpact))), run.ToString);
            Assert.That(bursts, Is.EqualTo(new[] { 138.55f, 138.55f }).Within(0.09f));
        });
    }

    // Together they drop both of a wave's comets on one spot.
    [Test]
    public void BothPreysTogetherLinkTheirOwnComets()
    {
        var run = Broken(PhysRangedDps, new Takeover(133.0f, null), 138.5f, at: [.. Pinned(133.7f, 134.0f, p => Beside(p, PhysRangedDps, CasterDps))]);
        Assert.That(run.Deaths.Select(d => d.ActionId), Has.Some.EqualTo((uint?)P2ActionId.HolyImpact), run.ToString);
    }

    // 5.4 y a step is enough, and 4.6 is not.
    [TestCase(5.4f, true)]
    [TestCase(4.6f, false)]
    public void CometsLinkWithinFiveYalms(float step, bool clean)
    {
        var from = Vector2.Zero;
        var run = Broken(PhysRangedDps, new Takeover(133.7f, null), 139.6f, at:
        [
            (133.8f, p => from = Flat(p.Member(PhysRangedDps)!.Position)),
            (134.6f, p => Put(p, PhysRangedDps, from * ((from.Length() - step) / from.Length()))),
        ]);
        Assert.That(run.Deaths.Any(d => d.ActionId == P2ActionId.HolyImpact), Is.EqualTo(!clean), run.ToString);
    }

    // M1 keeps the west with Prey while R1 has it in the north.
    [Test]
    public void PreysWhoBeganBesideEachOtherAreToldToSwap()
    {
        var (run, _) = DsrP2KingThordanHuman.Play(new DsrP2HumanPlay(MeleeDpsA, DsrP2HumanPace.Walking, 0f, StaysHome: true), 7, o =>
        {
            o.Prey[MeleeDpsA] = true;
            o.Prey[PhysRangedDps] = true;
            o.Parts = DsrP2KingThordanPart.PreyAndComets;
        });
        Assert.That(run.Deaths.Select(d => d.Cause).Concat(run.MechanicFailures.Select(f => f.Reason)), Has.Some.Contains("changes places with the north or south"), run.ToString);
    }

    // The status ids of each set, as they stand on the last hit: a shield and the 4 s halves are spent on the first.
    private static readonly TestCaseData[] LpdusTankSheet =
    [
        new TestCaseData(P2Mitigation.AscalonsMercy, new ushort[] { 1191, 77, 2674 }).SetName("{m}(The first Mights on Rampart, Bulwark and Holy Sheltron)"),
        new TestCaseData(P2Mitigation.AscalonsMercy, new ushort[] { 1191, 2682 }).SetName("{m}(The first Mights on Rampart, The Blackest Night and Oblation)"),
        new TestCaseData(P2Mitigation.AscalonsMercy, new ushort[] { 1191, 1832, 2683 }).SetName("{m}(The first Mights on Rampart, Camouflage and Heart of Corundum)"),
        new TestCaseData(P2Mitigation.HolyShieldBash, new ushort[] { 1191, 2678, 2679, 2680, 87 }).SetName("{m}(Holy Shield Bash on Rampart, Bloodwhetting and Thrill of Battle)"),
        new TestCaseData(P2Mitigation.HolyShieldBash, new ushort[] { 3829, 2674, 2675 }).SetName("{m}(Holy Shield Bash on Sentinel and Holy Sheltron)"),
        new TestCaseData(P2Mitigation.HolyShieldBash, new ushort[] { 3835, 1178, 2682 }).SetName("{m}(Holy Shield Bash on Shadow Wall, The Blackest Night and Oblation)"),
        new TestCaseData(P2Mitigation.HolyShieldBash, new ushort[] { 3838, 2683, 2684 }).SetName("{m}(Holy Shield Bash on Nebula and Heart of Corundum)"),
        new TestCaseData(DsrActions.HeavenlyHeelMitigation, new ushort[] { 1191, 77, 2674, 2675 }).SetName("{m}(Heavenly Heel on Rampart, Bulwark and Holy Sheltron)"),
        new TestCaseData(DsrActions.HeavenlyHeelMitigation, new ushort[] { 1191, 1178, 2682 }).SetName("{m}(Heavenly Heel on Rampart, The Blackest Night and Oblation)"),
        new TestCaseData(DsrActions.HeavenlyHeelMitigation, new ushort[] { 1191, 1832, 2683, 2684 }).SetName("{m}(Heavenly Heel on Rampart, Camouflage and Heart of Corundum)"),
        new TestCaseData(DsrActions.AscalonsMightMitigation, new ushort[] { 3832, 2678 }).SetName("{m}(The Mights after it on Vengeance and Bloodwhetting)"),
        new TestCaseData(DsrActions.AscalonsMightMitigation, new ushort[] { 1191, 2682 }).SetName("{m}(The Mights after it on Rampart, The Blackest Night and Oblation)"),
        new TestCaseData(DsrActions.AscalonsMightMitigation, new ushort[] { 1191, 1832, 2683 }).SetName("{m}(The Mights after it on Rampart, Camouflage and Heart of Corundum)"),
    ];

    [TestCaseSource(nameof(LpdusTankSheet))]
    public void EachSetOfLpdusTankSheetLivesThroughItsBuster(float asked, ushort[] up)
        => Assert.That(Mitigation.Effective(up, new DamageType(1, 0)), Is.GreaterThan(asked));

    // At the wall with nothing up against the push: over the edge.
    [TestCase(false)]
    [TestCase(true)]
    public void TheKnockbackThrowsWhoeverHasNothingUpOverTheEdge(bool armsLength)
    {
        var run = Broken(OffTank, new Takeover(142.5f, null), 146f, at: [(143f, p =>
        {
            Put(p, OffTank, new Vector2(-13.8f, 13.8f));
            if (armsLength) p.Member(OffTank)!.AddStatus(1209, 6f);
        })]);
        Assert.That(run.Deaths.Where(d => d.Role == OffTank).Select(d => d.Cause), armsLength ? Is.Empty : Has.One.Contains("Faith Unmoving pushes 16y"), run.ToString);
    }

    // Each runner has the one Sprint for its last stretch. The player's own presses go out another way, so it is neither.
    [Test]
    public void ABotPressesSprintOnceAfterItsComets()
    {
        var run = Play(DsrP2KingThordanPart.PreyAndComets, Random.Shared.Next(), Rolled, player: MainTank);
        var presses = run.Rows.Where(r => r["kind"] == "ability" && r["id"] == "3" && run.Seats.ContainsKey(r["actor"])).Select(r => run.Seats[r["actor"]]).ToList();
        Assert.That(presses, Is.EquivalentTo(new[] { PhysRangedDps, CasterDps }));
    }

    // R1 took the side R2 had left it, and stays there once R2 is dead.
    [Test]
    public void ABotKeepsTheSideItsPartnerLeftItOnceTheyDie()
    {
        Vector2 before = default, after = default;
        var state = (DsrP2KingThordanState?)null;
        Broken(CasterDps, new Takeover(103.8f, null), 117f, at:
        [
            (104.5f, p => Put(p, CasterDps, Bearing(45f + 180f) * 14f)),
            (112.5f, p =>
            {
                state = Scenario(p).LastState;
                before = Flat(p.Member(PhysRangedDps)!.Position);
                p.Member(CasterDps)!.Die(SimCharacterDeathExtensions.Environment, "the test");
            }),
            (116.9f, p => after = Flat(p.Member(PhysRangedDps)!.Position)),
        ]);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Dot(before, Bearing(45f)), Is.GreaterThan(0f), "with Ser Zephirin, where R2 should have been");
            Assert.That(Vector2.Dot(after, Bearing(45f)), Is.GreaterThan(0f), "still there");
        });
    }

    [Test]
    public void TheCometsLieThereUntilHeIsBack()
    {
        var counts = new Dictionary<DsrP2KingThordanPart, List<int>>();
        foreach (var part in new[] { DsrP2KingThordanPart.PreyAndComets, DsrP2KingThordanPart.UltimateEnd })
            Play(part, Random.Shared.Next(), probe: p =>
            {
                foreach (var at in new[] { 151.2f, 152.0f, 152.15f })
                    if (p.Crossed(at - DsrP2KingThordanParts.FightClock(part)))
                        (counts.TryGetValue(part, out var seen) ? seen : counts[part] = []).Add(Enemies(p).Count(enemy => enemy.BNpcBaseId == P2BNpcBaseId.HolyComet && enemy.IsActive));
            });
        Assert.That(counts.Values, Has.Count.EqualTo(2).And.All.EqualTo(new[] { 14, 14, 0 }));
    }

    // Off everyone's list at the north edge, from where he went to well after he is back, whichever part a run starts at.
    [TestCase(DsrP2KingThordanPart.PreyAndComets)]
    [TestCase(DsrP2KingThordanPart.UltimateEnd)]
    public void AnotherStandsWhereHeWentUntilHeCastsAgain(DsrP2KingThordanPart part)
    {
        List<(float At, Vector2 Stands, bool Listed)> seen = [];
        var looks = new[] { 120.5f, 121.5f, 140f, 151.2f, 156.3f, 156.6f }.Where(at => at > DsrP2KingThordanParts.FightClock(part)).ToList();
        Play(part, Random.Shared.Next(), probe: p =>
        {
            foreach (var at in looks.Where(at => p.Crossed(at - DsrP2KingThordanParts.FightClock(part))))
                foreach (var enemy in Enemies(p).Where(enemy => enemy.BNpcBaseId == P2BNpcBaseId.TakesThordansPlace && enemy.IsActive))
                    seen.Add((at, Flat(enemy.Position), enemy.InEnemyList));
        });
        Assert.Multiple(() =>
        {
            Assert.That(seen.Select(look => look.At), Is.EqualTo(looks.Where(at => at is > 121f and < 156.4f)));
            Assert.That(seen.Select(look => (look.Stands, look.Listed)), Is.All.EqualTo((new Vector2(0f, -19f), false)));
        });
    }

    // The ride from 2.3 y ends on the tower, and the puddles under it no longer hurt.
    [Test]
    public void RidingTheKnockbackLandsOnTheTower()
    {
        Vector2? landed = null;
        var run = Broken(OffTank, new Takeover(142.5f, new(1.63f, 1.63f)), 146.2f, at: [(146f, p => landed = Flat(p.Member(OffTank)!.Position))]);
        Assert.Multiple(() =>
        {
            Assert.That(landed!.Value.Length(), Is.EqualTo(18.3f).Within(0.3f));
            Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.None.Contains("fire").And.None.Contains("ice"), run.ToString);
        });
    }

    // He faces the main tank at A, so either side throws over the edge and only his back throws across the arena.
    [TestCase(177.8f, 60f, false)]
    [TestCase(178.8f, -60f, false)]
    [TestCase(179.8f, 180f, true)]
    public void ABroadSwingThrowsAndWeakens(float moves, float side, bool stays)
    {
        var held = new List<ushort>();
        var from = Vector2.Zero;
        var ends = Vector2.Zero;
        var run = Broken(CasterDps, new Takeover(moves, null), moves + 2f, at:
        [
            (moves + 0.05f, p =>
            {
                var thordan = Scenario(p).LastState!.Thordan!;
                var bearing = 180f - thordan.Rotation * 180f / MathF.PI + side;
                from = Flat(thordan.Position) + Bearing(bearing) * 3f;
                Put(p, CasterDps, from);
            }),
            (moves + 1.95f, p =>
            {
                ends = Flat(p.Member(CasterDps)!.Position);
                held.AddRange(p.Member(CasterDps)!.ActiveStatusSnapshot.Select(s => s.StatusId));
            }),
        ]);
        Assert.Multiple(() =>
        {
            Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.Some.Contains("Broad Swing"), run.ToString);
            Assert.That(run.Deaths.Select(d => d.Role), stays ? Is.Empty : Is.EqualTo(new[] { CasterDps }), run.ToString);
            if (stays) Assert.That(held, Has.Member(StatusId.DamageDown));
            else Assert.That(run.Deaths.Select(d => d.Cause), Has.All.Contains("thrown into the wall by a Broad Swing"));
            Assert.That(Vector2.Distance(from, ends), Is.GreaterThan(10f));
        });
    }

    // Its hit stays and its push goes.
    [TestCase(false)]
    [TestCase(true)]
    public void ArmsLengthHoldsAPlayerThroughABroadSwing(bool pressed)
    {
        Vector2 from = default, ends = default;
        var run = Broken(MeleeDpsA, new Takeover(177.8f, null), 180f, at:
        [
            (177.85f, p =>
            {
                Put(p, MeleeDpsA, OffHisTank(p, -60f));
                from = Flat(p.Member(MeleeDpsA)!.Position);
                if (pressed) p.Member(MeleeDpsA)!.AddStatus(1209, 6f);
            }),
            (179.95f, p => ends = Flat(p.Member(MeleeDpsA)!.Position)),
        ]);
        Assert.Multiple(() =>
        {
            Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.Some.Contains("Broad Swing"), run.ToString);
            Assert.That(Vector2.Distance(from, ends), pressed ? Is.LessThan(0.1f) : Is.GreaterThan(5f));
        });
    }

    // ---- later starts

    private static readonly DsrP2KingThordanPart[] LaterParts = [.. DsrP2KingThordanParts.All.Skip(1)];

    // A later start on the same seed rolls the same phase, and finds the knights, the party and the statuses within a few
    // steps of where the whole run has them then. A party still on its way as the part begins is looked at once it is there.
    [Test]
    public void ALaterStartIsSetUpAsTheWholeRunIsByThen([ValueSource(nameof(LaterParts))] DsrP2KingThordanPart part)
    {
        var seed = Random.Shared.Next();
        var starts = DsrP2KingThordanParts.FightClock(part);
        var there = part is DsrP2KingThordanPart.QuagaAndHeel or DsrP2KingThordanPart.PreyAndComets or DsrP2KingThordanPart.UltimateEnd ? 6f : 0.3f;
        Stood? whole = null, later = null, wholeThere = null, laterThere = null;
        var wholeRun = Play(null, seed, stopAt: starts + there + 0.1f, probe: p =>
        {
            if (p.Crossed(starts + 0.3f)) whole = Look(p);
            if (p.Crossed(starts + there)) wholeThere = Look(p);
        });
        var laterRun = Play(part, seed, probe: p =>
        {
            if (p.Crossed(0.3f)) later = Look(p);
            if (p.Crossed(there)) laterThere = Look(p);
        });

        Assert.Multiple(() =>
        {
            Assert.That(Rolls(laterRun.State), Is.EqualTo(Rolls(wholeRun.State)));
            Assert.That(later!.Boss, Is.EqualTo(whole!.Boss), "whether he can be targeted, and whom he is on");
            Assert.That(later.Health, Is.EqualTo(whole.Health).Within(0.02f), "his health");
            Assert.That(later.Knights.Keys, Is.EquivalentTo(whole.Knights.Keys));
            foreach (var (who, spot) in whole.Knights) Assert.That(Vector2.Distance(later.Knights[who], spot), Is.LessThan(1.5f), $"{who} at {later.Knights[who]} for {spot}");
            // Until he lands, the way he jumped to the middle, which hangs on where his tank held him: north, from a hair south of it.
            if (part is DsrP2KingThordanPart.SkywardLeap or DsrP2KingThordanPart.QuagaAndHeel or DsrP2KingThordanPart.PreyAndComets)
                Assert.That(MathF.Abs(MathF.IEEERemainder(later.Facing - (part == DsrP2KingThordanPart.SkywardLeap ? MathF.PI : whole.Facing), MathF.Tau)), Is.LessThan(0.1f), "the way he faces");
            if (part == DsrP2KingThordanPart.QuagaAndHeel)
                foreach (var role in PerRole.All.Where(role => !role.IsTank()))
                    Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(7f), $"{role} at {later.Party[role]} for {whole.Party[role]} as it starts");
            foreach (var role in PerRole.All)
                Assert.That(Vector2.Distance(laterThere!.Party[role], wholeThere!.Party[role]), Is.LessThan(5f), $"{role} at {laterThere.Party[role]} for {wholeThere.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses), "statuses");
        });
    }

    // Every cast of a later start comes at the whole phase's time for it. A start on the leaps leaves out the Mercy and the
    // rings already under way.
    [Test]
    public void ALaterStartPlaysOnTheWholePhasesTimes([ValueSource(nameof(LaterParts))] DsrP2KingThordanPart part)
    {
        var starts = DsrP2KingThordanParts.FightClock(part);
        uint[] leftOut = part == DsrP2KingThordanPart.SkywardLeap
            ? [P2ActionId.AscalonsMercyConcealedHit, .. ActionId.HeavyImpactRings] : part == DsrP2KingThordanPart.QuagaAndHeel ? [ActionId.HolyBladedanceHit] : [];
        var run = Play(part, Random.Shared.Next(), Rolled);
        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts && !leftOut.Contains(action))).Within(0.08f),
                    $"{action:X}");
        });
    }

    private const ushort Sprint = 50;

    private sealed record Stood(string Boss, float Facing, float Health, Dictionary<string, Vector2> Knights, Dictionary<PartyRole, Vector2> Party, List<string> Statuses);

    // The knights in sight; one the client still hides stands wherever he left. A Sprint, a tank's invulnerability and what
    // the leaps and the bashes leave are not carried over.
    private static Stood Look(ScenarioProbe p)
    {
        var boss = Scenario(p).LastState!.Thordan;
        return new Stood(
            boss is null ? "gone" : $"{boss.Targetable} {(boss.Targetable ? (boss.Target as ISimPartyMember)?.Role : null)}",
            boss?.Rotation ?? 0f,
            boss is null ? 0f : ShareOf(boss),
            Enemies(p).Where(enemy => enemy.BNpcBaseId is > 12590 and < 12640 && enemy.InEnemyList).ToDictionary(enemy => enemy.DisplayName, enemy => Flat(enemy.Position)),
            PerRole.All.ToDictionary(role => role, role => Flat(p.Member(role)!.Position)),
            PerRole.All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Where(s => s.StatusId is not (StatusId.DownForTheCount or StatusId.PhysicalVulnerabilityUp or Sprint or 82 or 409 or 810 or 811 or 1836))
                .Select(s => $"{role} {s.StatusId}")).Order().ToList());
    }

    private static string Rolls(DsrP2KingThordanState s)
        => $"{s.SafeLine} {s.HeavyImpact} {string.Join(" ", s.Divers)} {s.LeapSide} {string.Join(" ", s.Leapt.Order())} {s.AdelphelTether} {s.JanlenouxTether} {s.Bladedance} "
            + $"{s.GazeSide} {s.Eye} {s.Zephirin} {s.Blades} {s.FirstSword} {s.SecondSword} {string.Join(" ", s.Prey.Order())} {s.HiemalOn} {string.Join(" ", s.Towers)} {s.FirstSwing} {s.SecondSwing}";

    // ---- helpers

    private sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, DsrP2KingThordanState State);

    private static Played Play(DsrP2KingThordanPart? part, int seed, Action<DsrP2KingThordanStateOverrides>? set = null, Action<ScenarioProbe>? probe = null,
        float? stopAt = null, PartyRole? player = null)
    {
        SimTimeline? timeline = null;
        DsrP2KingThordanState? state = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(DsrP2KingThordanScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            StopAt = stopAt,
            Overrides = overrides =>
            {
                var o = (DsrP2KingThordanStateOverrides)overrides;
                set?.Invoke(o);
                o.StartFrom = part;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                state ??= Scenario(p).LastState;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return new Played(timeline!.Rows, seats, state!);
    }

    // One seat taken off the strat and put wrong, with the rest of the run as `Rolled`.
    private static ScenarioRun Broken(PartyRole seat, Takeover first, float until, IReadOnlyList<Takeover>? takeovers = null, bool checks = false,
        IReadOnlyList<(float At, Action<ScenarioProbe> Do)>? at = null, Action<DsrP2KingThordanStateOverrides>? tweak = null)
        => ScenarioRun.Execute(typeof(DsrP2KingThordanScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            StopAt = until,
            UserActionsEnabled = checks,
            Overrides = overrides =>
            {
                var o = (DsrP2KingThordanStateOverrides)overrides;
                Rolled(o);
                tweak?.Invoke(o);
            },
            Takeovers = [.. new[] { first }.Concat(takeovers ?? []).OrderBy(t => t.At)],
            Probe = p =>
            {
                foreach (var (time, act) in at ?? [])
                    if (p.Crossed(time)) act(p);
            },
        });

    private static IEnumerable<(float At, Action<ScenarioProbe> Do)> Pinned(float from, float until, Action<ScenarioProbe> act)
        => Enumerable.Range(0, (int)((until - from) / 0.02f) + 1).Select(i => (from + 0.02f * i, act));

    // `dead` and nobody else die, `by` this action.
    private static void Kills(uint by, PartyRole human, ScenarioRun run, params PartyRole[] dead)
        => Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), Is.EquivalentTo(dead.Select(role => (role, (uint?)by))), $"{human} out of place: {run}");

    // `degrees` round King Thordan from the way he faces, clockwise as seen from above.
    private static Vector2 OffHisTank(ScenarioProbe p, float degrees)
    {
        var thordan = Scenario(p).LastState!.Thordan!;
        return Flat(thordan.Position) + Bearing(180f - thordan.Rotation * 180f / MathF.PI + degrees) * 3f;
    }

    private static void Beside(ScenarioProbe p, PartyRole mover, PartyRole other) => Put(p, mover, Flat(p.Member(other)!.Position) + new Vector2(0.3f, 0.2f));

    private static void Put(ScenarioProbe p, PartyRole role, Vector2 spot) => p.Member(role)!.SetPosition(new Vector3(spot.X, 0f, spot.Y));

    private static DsrP2KingThordanScenario Scenario(ScenarioProbe p) => (DsrP2KingThordanScenario)p.Game.ActiveScenario!;

    private static IEnumerable<SimEnemy> Enemies(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>();

    private static IEnumerable<PartyRole> Holding(ScenarioProbe p, ushort status)
        => PerRole.All.Where(role => p.Member(role)!.ActiveStatusSnapshot.Any(s => s.StatusId == status));

    private static List<float> Times(Played run, string kind, uint actionId)
        => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    // Each marker 0x22 puts up: when, and on whom.
    private static List<(float At, PartyRole Role)> Marks(Played run, uint icon)
        => run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x22" && r["p"].StartsWith($"0x{icon:X},"))
            .Select(r => (Time(r), run.Seats[r["actor"]])).OrderBy(mark => mark.Item1).ThenBy(mark => mark.Item2).ToList();

    // Each tether 0x23 draws: when, and to whom.
    private static List<(float At, string From, PartyRole? To)> Tethers(Played run, uint tether)
        => run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x23" && r["p"].Split(',')[1] == $"0x{tether:X}")
            .Select(r => (Time(r), r["actor"], run.Seats.TryGetValue(r["p"].Split(',')[2][2..], out var role) ? role : (PartyRole?)null)).ToList();

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static Vector2 Bearing(float degrees) => Flat(At(degrees, 1f));

    private static float Degrees(Vector2 spot) => DegreesOf(new Vector3(spot.X, 0f, spot.Y));
}
