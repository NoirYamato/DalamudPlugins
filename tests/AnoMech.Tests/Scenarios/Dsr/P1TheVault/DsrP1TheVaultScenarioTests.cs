using System.Globalization;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P1TheVault;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P1TheVault.DsrP1Constants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole of P1 from the pull, whose clock every time below is on. `Rolled` pins every roll: Adelphel's tether starts on
// M1 and Heavensblaze goes at R2; the first slash marks MT, H1, M1 and R1; he comes back north and dashes clockwise, so
// the safe corner is south-east and Execution lands east; the first knight down is Adelphel, after an Empty Dimension.
//
//   phase    the strat and the fight
//   18 - 28  MT north on (0, -3) with the tether, everyone else south on (0, 3.8)
//   44.68    the first set: MT, H1, M1, R1 west to east on the north spots, the rest on (0, 4.3)
//   51.77    the second set south, the first on (0, -4.8)
//   59.65    Faith Unmoving at (0, 5.2), Arm's Length up since 57.5
//   62.90 on the dashes north, east, west, south, north; the group south-east, OT east from 66.5
//   85.80    the second Faith Unmoving from the spokes; Heavensflame 88.43
//   109.50   Planar Prison; Brightwings 125.36, 130.40, 135.43, 140.46
public class DsrP1TheVaultScenarioTests
{
    internal static void Rolled(DsrP1TheVaultStateOverrides o)
    {
        o.TetherTarget = MeleeDpsA;
        o.HeavensblazeTarget = CasterDps;
        foreach (var role in PerRole.All) o.FirstBeams[role] = role is MainTank or RegenHealer or MeleeDpsA or PhysRangedDps;
        o.Wall = DsrP1Wall.North;
        o.Dashes = DsrP1Turn.Clockwise;
        o.Marker[MainTank] = PlaystationMarker.Square;
        o.Marker[RegenHealer] = PlaystationMarker.Cross;
        o.Marker[MeleeDpsA] = PlaystationMarker.Circle;
        o.Marker[MeleeDpsB] = PlaystationMarker.Circle;
        o.Marker[PhysRangedDps] = PlaystationMarker.Square;
        o.LastDimension = DsrP1Dimension.Empty;
        o.FirstToFall = DsrP1Knight.Adelphel;
    }

    private static NegativeRun<DsrP1TheVaultScenario> Vault(PartyRole player, Action<DsrP1TheVaultStateOverrides>? tweak = null)
        => Negative<DsrP1TheVaultScenario>(player).Overrides<DsrP1TheVaultStateOverrides>(o =>
        {
            Rolled(o);
            tweak?.Invoke(o);
        });

    // ---- the timeline

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (P1ActionId.HoliestOfHoly, true, [5.96f, 56.75f, 98.00f]),
        (ActionId.EmptyDimension, true, [18.08f, 99.00f]),
        (P1ActionId.Heavensblaze, true, [23.12f]),
        (ActionId.HolyShieldBash, false, [23.12f]),
        (ActionId.HolyShieldBashCone, false, [23.84f]),
        (ActionId.HolyBladedance, false, [25.22f]),
        (ActionId.HolyBladedanceHit, false, [26.15f, 26.61f, 27.07f, 27.52f, 27.98f, 28.42f]),
        (P1ActionId.GrinnauxLeaps, false, [36.39f]),
        (P1ActionId.HyperdimensionalSlash, true, [38.53f]),
        (P1ActionId.HyperdimensionalSlashLine, false, [44.68f, 44.68f, 44.68f, 44.68f, 51.75f, 51.75f, 51.75f, 51.75f]),
        (P1ActionId.HyperdimensionalSlashCone, false, [44.68f, 51.75f]),
        (P1ActionId.HyperdimensionalSlashAgain, false, [50.59f]),
        (ActionId.FaithUnmoving, true, [55.68f, 81.84f]),
        (P1ActionId.ShiningBlade, false, [62.90f, 63.96f, 65.03f, 66.10f]),
        (ActionId.BrightFlare, true, [64.27f, 64.58f, 64.94f, 65.39f, 65.70f, 66.06f, 66.46f, 66.77f, 67.53f, 67.84f, 68.19f]),
        (P1ActionId.Execution, false, [68.65f]),
        (P1ActionId.HoliestHallowing, true, [71.87f, 90.02f]),
        (ActionId.Heavensflame, true, [80.81f]),
        (ActionId.HeavensflameHit, false, [88.43f, 88.43f, 88.43f, 88.43f, 88.43f, 88.43f, 88.43f, 88.43f]),
        (P1ActionId.TheBullsSteel, true, [104.79f]),
        (0x62E1, false, [109.50f]),
        (0x6316, false, [109.50f]),
        (DsrHaurchefant.SpearOfTheFury.ActionId, true, [109.50f]),
        (0x62E4, true, [110.04f]),
        (DsrHaurchefant.Shockwave.ActionId, false, [121.31f, 122.38f, 123.45f, 124.51f, 125.58f, 126.65f, 127.72f]),
        (0x6319, false, [125.36f, 125.36f, 130.40f, 130.40f, 135.43f, 135.43f, 140.46f, 140.46f]),
        (0x631A, true, [130.84f, 130.84f, 135.88f, 135.88f, 140.91f, 140.91f, 145.94f, 145.94f]),
        (P1ActionId.AdelphelAttack, false, [3.82f, 10.86f, 13.89f, 31.27f, 34.30f, 70.66f, 77.85f, 80.90f, 83.96f, 88.00f, 95.98f, 103.02f]),
        (P1ActionId.GrinnauxAttack, false,
        [
            3.86f, 6.89f, 9.92f, 12.95f, 15.98f, 24.04f, 27.08f, 30.11f, 33.14f, 36.17f, 62.76f, 65.79f, 68.82f, 71.85f, 74.88f, 77.90f, 80.94f,
            89.00f, 92.03f, 95.06f, 98.09f,
        ]),
    ];

    private static readonly (uint Action, float[] At)[] Hits =
    [
        (P1ActionId.HoliestOfHoly, [9.93f, 60.71f, 101.96f]),
        (ActionId.EmptyDimension, [23.07f, 104.00f]),
        (P1ActionId.Heavensblaze, [28.11f]),
        (ActionId.FaithUnmoving, [59.65f, 85.80f]),
        (ActionId.BrightFlare, [65.25f, 65.57f, 65.92f, 66.37f, 66.68f, 67.04f, 67.44f, 67.75f, 68.50f, 68.82f, 69.17f]),
        (ActionId.Heavensflame, [87.80f]),
        (DsrHaurchefant.SpearOfTheFury.ActionId, [119.48f]),
        (0x62E4, [145.50f]),
        (0x631A, [133.34f, 133.34f, 138.37f, 138.37f, 143.40f, 143.40f, 148.43f, 148.43f]),
    ];

    [Test]
    public void EveryCastAndHitComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.07f), Natives.Data.ActionName(action) + $" {action:X}");
            foreach (var (action, at) in Hits)
                Assert.That(Times(run, "ability", action), Is.EqualTo(at).Within(0.09f), Natives.Data.ActionName(action) + $" {action:X} hits");
            Assert.That(Times(run, "ability", P1ActionId.HoliestHallowing), Is.Empty, "both heals are interrupted");
            Assert.That(Times(run, "ability", P1ActionId.TheBullsSteel), Is.Empty, "Ser Grinnaux falls before his Steel");
            Assert.That(Times(run, "ability", ActionId.HolyChain), Is.Empty, "the knockback broke every chain");
            var ring = Times(run, "ability", 0x63EC);
            Assert.That((ring.Count, ring[0], ring[^1]), Is.EqualTo((88, 111.46f, 142.47f)).Using<(int Count, float First, float Last)>(
                (a, b) => a.Count == b.Count && MathF.Abs(a.First - b.First) < 0.07f && MathF.Abs(a.Last - b.Last) < 0.07f));
        });
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.DownForTheCount, 23.12f, 5.95f, 1),
        (StatusId.MagicVulnerabilityUp, 44.68f, 3.96f, 8),
        (StatusId.MagicVulnerabilityUp, 51.75f, 3.96f, 8),
        (StatusId.BurningChains, 84.73f, 15f, 8),
        (StatusId.FireResistanceDownII, 88.43f, 2.96f, 8),
        (149, 109.89f, 1f, 8),
        (2278, 125.36f, 17.96f, 2),
        (2661, 125.76f, 5f, 2),
        (2278, 140.46f, 17.96f, 2),
        (2661, 140.86f, 5f, 2),
        (2660, 110.30f, 33f, 1),
        (2664, 110.30f, 33f, 1),
        (DsrHaurchefant.StatusId.HpRecoveryDown, 120.24f, 60f, 1),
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
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.07f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at}");
                Assert.That(given.Select(Lasts), Has.All.EqualTo(lasts).Within(0.1f), $"{status} at {at}");
            }
            Assert.That(gains.Where(r => r["id"] == $"{StatusId.DamageDown}"), Is.Empty);
            Assert.That(gains.Single(r => r["id"] == $"{StatusId.DownForTheCount}")["detail"], Does.EndWith("param=3783"));
            // Planar Imprisonment has no countdown and goes as the prison does.
            Assert.That(gains.Where(r => r["id"] == "2662").Select(Time), Is.EqualTo(Enumerable.Repeat(109.99f, 8)).Within(0.07f));
            Assert.That(run.Rows.Where(r => r["kind"] == "status_lose" && r["id"] == "2662").Select(Time), Is.EqualTo(Enumerable.Repeat(142.50f, 8)).Within(0.07f));
            // The second Faith Unmoving has parted every pair by 30 y more than they were bound at this late.
            Assert.That(run.Rows.Where(r => r["kind"] == "status_lose" && r["id"] == $"{StatusId.BurningChains}").Select(Time),
                Has.Exactly(8).Items.And.All.InRange(87.05f, 87.5f));
        });
    }

    [Test]
    public void TheMarkersTethersAndChainsComeAtTheirTimes()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            Assert.That(Marks(run, 0xEA), Is.EqualTo(new[] { (38.44f, MainTank), (38.44f, RegenHealer), (38.44f, MeleeDpsA), (38.44f, PhysRangedDps),
                (45.47f, OffTank), (45.47f, ShieldHealer), (45.47f, MeleeDpsB), (45.47f, CasterDps) }).Using<(float At, PartyRole Role)>(Same));
            Assert.That(Marks(run, 0x119), Is.EqualTo(new[] { (80.72f, MeleeDpsA), (80.72f, MeleeDpsB) }).Using<(float At, PartyRole Role)>(Same));
            Assert.That(Marks(run, 0x11A), Is.EqualTo(new[] { (80.72f, ShieldHealer), (80.72f, CasterDps) }).Using<(float At, PartyRole Role)>(Same));
            Assert.That(Marks(run, 0x11B), Is.EqualTo(new[] { (80.72f, MainTank), (80.72f, PhysRangedDps) }).Using<(float At, PartyRole Role)>(Same));
            Assert.That(Marks(run, 0x11C), Is.EqualTo(new[] { (80.72f, OffTank), (80.72f, RegenHealer) }).Using<(float At, PartyRole Role)>(Same));
            Assert.That(Tethers(run, 0x09).Select(t => t.At), Is.EqualTo(new[] { 84.73f, 84.73f, 84.73f, 84.73f }).Within(0.07f));
            Assert.That(Tethers(run, 0x35).Select(t => t.At).ToList(), Has.Count.EqualTo(8).And.All.EqualTo(109.90f).Within(0.07f));
        });

        static bool Same((float At, PartyRole Role) a, (float At, PartyRole Role) b) => MathF.Abs(a.At - b.At) < 0.07f && a.Role == b.Role;
    }

    // Rolled out of a stack of seven, the one it is on keeps it until the main tank steps out in front.
    [Test]
    public void TheTetherStaysOnItsPickUntilTheTankTakesIt([Values(RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps)] PartyRole pick)
    {
        var tethers = Tethers(Play(null, Random.Shared.Next(), o => o.TetherTarget = pick, stopAt: 24f), 0x54);

        Assert.Multiple(() =>
        {
            Assert.That(tethers.Select(tether => tether.To), Is.EqualTo(new PartyRole?[] { pick, MainTank }));
            Assert.That(tethers[0].At, Is.EqualTo(17.99f).Within(0.07f));
            Assert.That(tethers[^1].At, Is.InRange(18.4f, 21f));
        });
    }

    // Every wall and both ways round: the spheres on their eleven spots in their order, and the four dashes over them.
    [Test]
    public void TheSpheresAndTheDashesTurnWithAdelphelsWall([Values] DsrP1Wall wall, [Values] DsrP1Turn dashes)
    {
        var run = Play(null, Random.Shared.Next(), o =>
        {
            o.Wall = wall;
            o.Dashes = dashes;
        });
        Vector2 On(float bearing, float radius)
            => Bearing((int)wall * 90f + (dashes == DsrP1Turn.Clockwise ? bearing : -bearing)) * radius;

        var spheres = run.Rows.Where(r => r["kind"] == "spawn" && r["id"] == $"{BNpcBaseId.Brightsphere}").ToList();
        var landed = run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{P1ActionId.ShiningBlade}").ToList();

        Assert.Multiple(() =>
        {
            Assert.That(spheres.Select(Spot), Is.EqualTo(new[]
            {
                On(0, 22), On(45, 15.6f), On(90, 22), On(90, 7.5f), On(270, 7.5f), On(270, 22), On(225, 15.6f), On(180, 22), On(180, 7.5f),
                On(0, 7.5f), On(0, 22),
            }).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.05f));
            Assert.That(landed.Select(Spot), Is.EqualTo(new[] { On(0, 22), On(90, 22), On(270, 22), On(180, 22) })
                .Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.1f), "where each dash starts");
        });
    }

    // The clean spots of both sets: every tear over 9 y from the middle of its side and over 10 from the next.
    [Test]
    public void TheEightTearsStandClearOfTheCardinalsAndOfEachOther()
    {
        var run = Play(null, Random.Shared.Next());
        var spots = run.Rows.Where(r => r["kind"] == "spawn" && r["id"] == $"{P1BNpcBaseId.AetherialTear}").Select(Spot).ToList();
        var opened = run.Rows.Where(r => r["kind"] == "spawn" && r["id"] == $"{P1BNpcBaseId.AetherialTear}").Select(Time).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(opened, Is.EqualTo(new[] { 45.10f, 45.10f, 45.10f, 45.10f, 52.17f, 52.17f, 52.17f, 52.17f }).Within(0.07f));
            foreach (var spot in spots)
            {
                Assert.That(MathF.Max(MathF.Abs(spot.X), MathF.Abs(spot.Y)), Is.EqualTo(22f).Within(0.05f));
                Assert.That(MathF.Min(MathF.Abs(spot.X), MathF.Abs(spot.Y)), Is.GreaterThan(P1Geometry.TearReach + 0.5f));
                Assert.That(spots.Where(other => other != spot).Min(other => Vector2.Distance(spot, other)), Is.GreaterThan(P1Geometry.TearsLinkWithin + 1f));
            }
        });
    }

    // Both knights leave as they fall, and the three of the intermission show up on their spots.
    [Test]
    public void TheIntermissionsActorsStandWhereTheyShould()
    {
        var seen = new Dictionary<string, (Vector2 Spot, float Facing)>();
        Play(null, Random.Shared.Next(), Rolled, probe: p =>
        {
            if (!p.Crossed(120f)) return;
            foreach (var enemy in Enemies(p))
                seen.TryAdd($"{enemy.BNpcBaseId}", (Flat(enemy.Position), enemy.Rotation));
        });

        Assert.Multiple(() =>
        {
            Stands("12602", new(-11f, 0f), MathF.PI / 2f);
            Stands("12603", new(-11f, 5f), MathF.PI / 2f);
            Stands("12601", new(-11f, 11f), 0f);
            Stands("12592", new(22f, 0f), -MathF.PI / 2f);
            Stands("11810", new(1f, 0f), -MathF.PI / 2f);
            Stands("13117", new(0f, 0f), MathF.PI / 2f);
        });

        void Stands(string id, Vector2 spot, float facing)
        {
            Assert.That(seen, Contains.Key(id));
            Assert.That(Vector2.Distance(seen[id].Spot, spot), Is.LessThan(0.05f), id);
            Assert.That(MathF.Abs(MathF.IEEERemainder(seen[id].Facing - facing, MathF.Tau)), Is.LessThan(0.05f), id);
        }
    }

    // Each shockwave after the spear takes a share of Haurchefant, and the seventh all that is left.
    [Test]
    public void HaurchefantsHealthRunsOutWithTheSeventhShockwave()
    {
        List<(float At, float Share)> shares = [];
        Play(null, Random.Shared.Next(), probe: p =>
        {
            if (Enemies(p).FirstOrDefault(e => e.BNpcBaseId == DsrActors.Haurchefant.BNpcBaseId)?.Proxy is { Exists: true } proxy)
                shares.Add((p.Time, proxy.Health / (float)proxy.MaxHealth));
        });

        Assert.Multiple(() =>
        {
            Assert.That(At(121.2f), Is.EqualTo(1f));
            for (var wave = 0; wave < 6; wave++)
                Assert.That(At(121.31f + wave * 1.069f + 0.6f), Is.EqualTo(0.85f - wave * 0.15f).Within(0.01f), $"after shockwave {wave + 1}");
            Assert.That(At(128.4f), Is.Zero);
        });

        float At(float at) => shares.Last(share => share.At <= at).Share;
    }

    // ---- what each mechanic punishes, one mistake at a time

    [Test]
    public void ATetherNoTankTakesKillsWhoeverHoldsIt()
        => Vault(MainTank).FreezeAt(17.5f).ShouldKillSomeone(ActionId.HolyShieldBash);

    [Test]
    public void ATankOnTheTetherWithNothingUpDies()
        => Vault(MainTank).FreezeAt(21.8f).WithMitigationChecks().ShouldKill(ActionId.HolyShieldBash, MainTank);

    // Everything the job has for itself at level 90, a warrior's with Shake It Off.
    [TestCase(JobId.DarkKnight, new ushort[] { 1191, 747, 2682, 1178, 746, 1894 })]
    [TestCase(JobId.Gunbreaker, new ushort[] { 1191, 1834, 1832, 2683, 2684, 1839 })]
    [TestCase(JobId.Paladin, new ushort[] { 1191, 74, 77, 2674, 2675 })]
    [TestCase(JobId.Warrior, new ushort[] { 1191, 89, 2678, 2679, 2680, 87, 1457 })]
    public void ATanksWholeKitCarriesItThroughTheTether(JobId job, ushort[] kit)
        => Assert.That(Mitigation.Effective(kit, new DamageType(1, 0)), Is.GreaterThan(P1Mitigation.HolyShieldBash), $"{job}");

    [Test]
    public void ATankOnTheTetherUnderItsInvulnerabilityLives()
    {
        var run = Broken(MainTank, new Takeover(21.8f, null), 24f, checks: true,
            at: [(22f, p => p.Member(MainTank)!.AddStatus(82, 10f))]);
        Assert.That(run.Passed, run.ToString);
    }

    // He charges up to 4.5 y from whoever holds the tether, and strikes from where he is if he is nearer.
    [TestCase(-9f, 4.5f)]
    [TestCase(-3f, null)]
    public void AdelphelEndsHisChargeShortOfItsTarget(float tankZ, float? endsFrom)
    {
        Vector2 before = default, after = default, tank = default;
        var run = Broken(MainTank, new Takeover(22.9f, new(0f, tankZ)), 24.5f, at:
        [
            (23.0f, p =>
            {
                p.Member(MainTank)!.AddStatus(82, 10f);
                before = Flat(Adelphel(p).Position);
            }),
            (24.4f, p => (after, tank) = (Flat(Adelphel(p).Position), Flat(p.Member(MainTank)!.Position))),
        ]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty, run.ToString);
            if (endsFrom is { } apart) Assert.That(Vector2.Distance(after, tank), Is.EqualTo(apart).Within(0.05f));
            else Assert.That(Vector2.Distance(after, before), Is.LessThan(0.05f), $"from {before} to {after}, the tank at {tank}");
        });
    }

    // An invulnerability lives through a Dimension on the wrong side of it, weakened and slowed.
    [Test]
    public void AnInvulnerableTankOutsideEmptyDimensionIsSlowed()
    {
        ushort? slowed = null;
        var run = Broken(OffTank, new Takeover(22.5f, new(0f, -9f)), 24.5f, at:
        [
            (22.6f, p => p.Member(OffTank)!.AddStatus(82, 10f)),
            (24.4f, p => slowed = p.Member(OffTank)!.FindStatus(StatusId.Heavy)?.StatusParam),
        ]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty, run.ToString);
            Assert.That(slowed, Is.EqualTo(75));
        });
    }

    [Test]
    public void StandingBesideTheFlooredTankDies()
        => Vault(RegenHealer).TeleportAt(23.5f, to: new(0.3f, -4f)).ShouldKill(ActionId.HolyShieldBashCone, RegenHealer).ShouldKillNoOneElse();

    [Test]
    public void StandingInHolyBladedanceDies()
        => Vault(RegenHealer).TeleportAt(25.5f, to: new(0.5f, -5f)).ShouldKill(ActionId.HolyBladedanceHit, RegenHealer).ShouldKillNoOneElse();

    [Test]
    public void StandingOutsideEmptyDimensionDies()
        => Vault(RegenHealer).TeleportAt(22.5f, to: new(0f, 8f)).ShouldKill(ActionId.EmptyDimension, RegenHealer).ShouldKillNoOneElse();

    [Test]
    public void HeavensblazeOnFiveKillsAllFive()
        => Vault(RegenHealer)
            .TeleportAt(24.5f, to: new(6f, 0.5f))
            .MoveBotAt(24.5f, ShieldHealer, new(-6f, 0.5f))
            .ShouldKill(P1ActionId.Heavensblaze, AllBut(MainTank, RegenHealer, ShieldHealer))
            .ShouldKillNoOneElse();

    // M1 on H1's spot: both lines run over both of them.
    [Test]
    public void TwoSlashesOnOneSpotKillBoth()
        => Vault(MeleeDpsA)
            .TeleportAt(44.5f, to: new(-7.1f, -13.4f))
            .ShouldKill(P1ActionId.HyperdimensionalSlashLine, MeleeDpsA, RegenHealer);

    // M1 with the unmarked four: his line, then their cone, run over all five.
    [Test]
    public void AMarkedPlayerInTheUnmarkedStackKillsThemAll()
        => Vault(MeleeDpsA)
            .TeleportAt(44.5f, to: new(0f, 4.3f))
            .ShouldKill(P1ActionId.HyperdimensionalSlashCone, MeleeDpsA, OffTank, ShieldHealer, MeleeDpsB, CasterDps);

    // Two of the unmarked four walk off, and the cone goes at one of the four.
    [Test]
    public void ASlashConeSharedByTooFewKills()
        => Vault(OffTank)
            .TeleportAt(44.5f, to: new(-20f, 3f))
            .MoveBotAt(44.5f, ShieldHealer, new(20f, 3f))
            .ShouldKillSomeone(P1ActionId.HyperdimensionalSlashCone);

    [Test]
    public void TouchingAnAetherialTearKills()
        => Vault(ShieldHealer).TeleportAt(55.5f, to: new(15f, -9f)).ShouldKill(P1ActionId.DimensionalTorsion, ShieldHealer).ShouldKillNoOneElse();

    // In the corner between two tears, 9.4 y from the nearer.
    [Test]
    public void StandingJustOutOfATearsReachIsFine()
    {
        var run = Broken(ShieldHealer, new Takeover(55.5f, new(21.8f, -21.8f)), 59f);
        Assert.That(run.Passed, run.ToString);
    }

    // M1's line 10 degrees west of north, H1's own 28: their tears open under 10 y apart, and everyone dies.
    [Test]
    public void TwoTearsOpenedCloseTogetherKillEveryone()
        => Vault(MeleeDpsA)
            .TeleportAt(44.4f, to: new(-2.95f, -16.7f))
            .TeleportAt(45.6f, to: new(0f, -4.8f))
            .ShouldKill(P1ActionId.DimensionalPurgation, PerRole.All);

    // M1's tear 4 y from the middle of Adelphel's wall, where the first sphere appears: a Damage Down on everyone.
    [Test]
    public void ATearBesideABrightsphereWeakensEveryone()
    {
        var weakened = new List<PartyRole>();
        var run = Broken(MeleeDpsA, new Takeover(44.4f, new(3f, -16.7f)), 64.2f, takeovers: [new Takeover(45.3f, new(0f, -4.8f)), new Takeover(54.9f, new(0f, 5.2f))],
            at: [(58f, p => p.Member(MeleeDpsA)!.AddStatus(1209, 6f)), (64.1f, p => weakened.AddRange(Holding(p, StatusId.DamageDown)))]);

        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Is.Empty, run.ToString);
            Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.Some.Contains("Brightspheres"), run.ToString);
            Assert.That(run.MechanicFailures[0].Time, Is.EqualTo(63.28f).Within(0.1f));
            Assert.That(weakened, Is.EquivalentTo(PerRole.All));
        });
    }

    [Test]
    public void StandingInAdelphelsWayDies()
        => Vault(RegenHealer).TeleportAt(63.5f, to: new(0.5f, 1f)).ShouldKill(P1ActionId.ShiningBlade, RegenHealer).ShouldKillNoOneElse();

    [Test]
    public void StandingInABrightspheresBurstDies()
        => Vault(RegenHealer).TeleportAt(64.0f, to: new(8f, -11f)).ShouldKill(ActionId.BrightFlare, RegenHealer).ShouldKillNoOneElse();

    [Test]
    public void AHealerBesideExecutionsTankDies()
        => Vault(RegenHealer).TeleportAt(68.3f, to: new(10f, 1f)).ShouldKill(P1ActionId.Execution, RegenHealer).ShouldKillNoOneElse();

    // His swing has no name of its own on the sheet.
    [Test]
    public void ASwingPastTheTanksIsPutDownToTheirDeaths()
    {
        var run = Broken(CasterDps, new Takeover(9f, null), 14f, at: [(9.5f, p => p.DownWithBothTanks())]);
        Assert.That(run.Deaths.Where(death => death.ActionId is P1ActionId.AdelphelAttack or P1ActionId.GrinnauxAttack).Select(death => death.Cause),
            Is.Not.Empty.And.All.StartsWith("Ser ").And.All.Contains("swing goes at whoever is left once both tanks are down"), run.ToString);
    }

    [Test]
    public void ATankBesideExecutionsTankIsThrownIntoTheWall()
        => Vault(MainTank).TeleportAt(68.3f, to: new(10f, 1f)).ShouldKill(TheEnvironment, MainTank).Because("thrown into the wall by Execution").ShouldKillNoOneElse();

    [Test]
    public void ATankTakingExecutionWithNothingUpDies()
        => Vault(OffTank).TeleportAt(66.6f, to: new(11f, 0f)).WithMitigationChecks().ShouldKill(P1ActionId.Execution, OffTank).ShouldKillNoOneElse();

    // Nothing up against the push: 16 y out from 5.2, toward the south wall.
    [TestCase(false, 21.2f)]
    [TestCase(true, 5.2f)]
    public void TheFirstKnockbackThrowsWhoeverHasNothingUp(bool armsLength, float ends)
    {
        Vector2? stood = null;
        var run = Broken(RegenHealer, new Takeover(57f, new(0f, 5.2f)), 62f, at:
        [
            (58f, p => { if (armsLength) p.Member(RegenHealer)!.AddStatus(1209, 6f); }),
            (61.9f, p => stood = Flat(p.Member(RegenHealer)!.Position)),
        ]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(stood!.Value.Y, Is.EqualTo(ends).Within(0.3f));
        });
    }

    [Test]
    public void TheFirstKnockbackThrowsWhoeverStandsTooFarOutOverTheEdge()
        => Vault(RegenHealer).TeleportAt(57f, to: new(0f, 7f)).ShouldKill(TheEnvironment, RegenHealer).Because("Faith Unmoving pushes 16y from Ser Grinnaux").ShouldKillNoOneElse();

    // Everyone stays on their spoke for the 0.76 s after the cast, and is down 16 y farther out before the flames. The
    // player's own client slides it, on the harness from the cast.
    [Test]
    public void TheSecondPushComesAfterItsCastAndLandsBeforeTheFlames()
    {
        Dictionary<PartyRole, Vector2> cast = [], before = [], landed = [];
        PartyRole? player = null;
        Play(null, Random.Shared.Next(), Rolled, probe: p =>
        {
            player = p.World.Party.PlayerRole;
            foreach (var (at, stood) in new[] { (85.75f, cast), (86.5f, before), (87.39f, landed) })
                if (p.Crossed(at))
                    foreach (var role in PerRole.All) stood[role] = Flat(p.Member(role)!.Position);
        });
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                if (role != player) Assert.That(Vector2.Distance(before[role], cast[role]), Is.LessThan(0.05f), $"{role} before the push");
                Assert.That(Vector2.Distance(landed[role], cast[role]), Is.EqualTo(16f).Within(0.1f), $"{role} after it");
            }
        });
    }

    // The second push resisted: the chain holds, Holy Chain weakens both and Heavensflame kills them.
    [Test]
    public void AChainHeldThroughTheSecondKnockbackKillsThePair()
    {
        var run = Broken(MeleeDpsA, new Takeover(85f, null), 90f, at: [(85f, p => p.Member(MeleeDpsA)!.AddStatus(1209, 6f))]);
        Assert.Multiple(() =>
        {
            Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.Some.Contains("Burning Chains"), run.ToString);
            Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), Is.EquivalentTo(new (PartyRole, uint?)[]
                { (MeleeDpsA, ActionId.HeavensflameHit), (MeleeDpsB, ActionId.HeavensflameHit) }), run.ToString);
        });
    }

    // Bound well apart, the pair is thrown the usual 36 y apart and the chain still holds.
    [Test]
    public void AChainBoundFartherApartHasToStretchFarther()
    {
        var run = Broken(MeleeDpsA, new Takeover(84f, new(-9f, 0f)), 90f, takeovers: [new Takeover(85.5f, new(-2.4f, 0f))]);
        Assert.Multiple(() =>
        {
            Assert.That(run.MechanicFailures.Select(f => f.Reason), Has.Some.Contains("Burning Chains"), run.ToString);
            Assert.That(run.Deaths.Select(d => (d.Role, d.ActionId)), Is.EquivalentTo(new (PartyRole, uint?)[]
                { (MeleeDpsA, ActionId.HeavensflameHit), (MeleeDpsB, ActionId.HeavensflameHit) }), run.ToString);
        });
    }

    [Test]
    public void OverlappingHeavensflamesKillBoth()
        => Vault(MeleeDpsA).TeleportAt(88.2f, to: new(8f, -19f)).ShouldKillSomeone(ActionId.HeavensflameHit);

    [Test]
    public void StandingOutsideTheLastEmptyDimensionDies()
        => Vault(CasterDps).TeleportAt(102.5f, to: new(0f, 9f)).ShouldKill(ActionId.EmptyDimension, CasterDps).ShouldKillNoOneElse();

    [Test]
    public void StandingUnderFullDimensionDies()
        => Vault(CasterDps, o => o.LastDimension = DsrP1Dimension.Full)
            .TeleportAt(102.5f, to: new(0f, 3f))
            .ShouldKill(P1ActionId.FullDimension, CasterDps)
            .ShouldKillNoOneElse();

    [Test]
    public void LeavingThePlanarPrisonKills()
        => Vault(CasterDps).TeleportAt(115f, to: new(-1.7f, 0f)).ShouldKill(0x63EC, CasterDps).ShouldKillNoOneElse();

    [Test]
    public void StandingAtThePrisonsEdgeIsFine()
    {
        var run = Broken(CasterDps, new Takeover(115f, new(-2.2f, 0f)), 120f);
        Assert.That(run.Passed, run.ToString);
    }

    // H1, cut in the first wave, still nearest to Charibert at the second.
    [Test]
    public void ASecondBrightwingKills()
        => Vault(RegenHealer).TeleportAt(130.2f, to: new(-11f, 3.4f)).ShouldKill(0x6319, RegenHealer);

    [Test]
    public void StandingInASkyblindPuddleKills()
        => Vault(MainTank).TeleportAt(133f, to: new(-4.4f, 0.1f)).ShouldKill(0x631A, MainTank).ShouldKillNoOneElse();

    // ---- the heals

    // The human's own Interject at 73.0 stops the first heal; the press is all it takes, and nobody else presses for it.
    [TestCase(DsrP1Interrupts.Interject, OffTank, 71.6f, 72.6f, true)]
    [TestCase(DsrP1Interrupts.HeadGraze, PhysRangedDps, 89.8f, 91.0f, true)]
    [TestCase(DsrP1Interrupts.Interject, OffTank, 71.6f, 72.6f, false)]
    [TestCase(DsrP1Interrupts.HeadGraze, PhysRangedDps, 89.8f, 91.0f, false)]
    public void AHumansOwnInterruptStopsTheHealAndAMissedOneOnlySaysSo(uint action, PartyRole seat, float from, float press, bool presses)
    {
        List<string> chat = [];
        var casting = true;
        var run = Broken(seat, new Takeover(from, null), press + 4f, at:
        [
            (press, p =>
            {
                if (presses) p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, action, (ulong)Adelphel(p).GameObjectId));
            }),
            (press + 0.1f, p => casting = Adelphel(p).IsCasting),
            (press + 3.9f, p => chat.AddRange(p.Chat)),
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(casting, Is.EqualTo(!presses));
            Assert.That(chat.Any(line => line.Contains("Holiest Hallowing went through")), Is.EqualTo(!presses));
        });
    }

    // Aimed at the other knight, or some other button, it stops nothing.
    [TestCase(DsrP1Interrupts.Interject, false)]
    [TestCase(7533u, true)]
    public void AnInterruptElsewhereStopsNothing(uint action, bool atAdelphel)
    {
        var casting = false;
        Broken(OffTank, new Takeover(71.6f, null), 73f, at:
        [
            (72.6f, p => p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, action,
                (ulong)(atAdelphel ? Adelphel(p) : Scenario(p).LastState!.Grinnaux!).GameObjectId))),
            (72.8f, p => casting = Adelphel(p).IsCasting),
        ]);
        Assert.That(casting, Is.True);
    }

    // ---- later starts

    // A later start on the same seed rolls the same phase, and finds the knights, the party, the tears and the statuses
    // within a few steps of where the whole run has them then.
    [Test]
    public void ALaterStartIsSetUpAsTheWholeRunIsByThen([ValueSource(nameof(LaterParts))] DsrP1TheVaultPart part)
    {
        var seed = Random.Shared.Next();
        var starts = DsrP1TheVaultParts.FightClock(part);
        Stood? whole = null, later = null;
        var wholeRun = Play(null, seed, probe: p => { if (p.Crossed(starts + 0.4f)) whole = Look(p); }, stopAt: starts + 0.5f);
        var laterRun = Play(part, seed, probe: p => { if (p.Crossed(0.4f)) later = Look(p); });

        Assert.Multiple(() =>
        {
            Assert.That(Rolls(laterRun.State), Is.EqualTo(Rolls(wholeRun.State)));
            Assert.That(later!.Shown, Is.EqualTo(whole!.Shown), "who can be targeted");
            Assert.That(later.Targets, Is.EqualTo(whole.Targets), "whom the knights are on");
            foreach (var (who, spot) in whole.Knights) Assert.That(Vector2.Distance(later.Knights[who], spot), Is.LessThan(1.5f), $"{who} at {later.Knights[who]} for {spot}");
            if (part == DsrP1TheVaultPart.HyperdimensionalSlash) Assert.That(Vector2.Distance(later.Knights["Adelphel"], whole.Knights["Adelphel"]), Is.LessThan(0.3f));
            foreach (var role in PerRole.All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(3f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Tears.Count, Is.EqualTo(whole.Tears.Count));
            foreach (var tear in whole.Tears) Assert.That(later.Tears.Min(other => Vector2.Distance(other, tear)), Is.LessThan(1.5f), $"the tear at {tear}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses), "statuses");
        });
    }

    private static readonly DsrP1TheVaultPart[] LaterParts = [.. DsrP1TheVaultParts.All.Skip(1)];

    // Every cast of a later start comes at the whole phase's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholePhasesTimes([ValueSource(nameof(LaterParts))] DsrP1TheVaultPart part)
    {
        var starts = DsrP1TheVaultParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled);
        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.08f),
                    Natives.Data.ActionName(action) + $" {action:X}");
        });
    }

    private sealed record Stood(Dictionary<string, Vector2> Knights, Dictionary<string, bool> Shown, Dictionary<string, PartyRole?> Targets,
        Dictionary<PartyRole, Vector2> Party, List<Vector2> Tears, List<string> Statuses);

    private static Stood Look(ScenarioProbe p)
    {
        var state = Scenario(p).LastState!;
        var knights = new Dictionary<string, SimEnemy> { ["Adelphel"] = state.Adelphel!, ["Grinnaux"] = state.Grinnaux!, ["Charibert"] = state.Charibert! };
        return new Stood(
            // Out of sight he is wherever he left, and nobody sees where.
            knights.Where(k => k.Key == "Charibert" || k.Value.Targetable).ToDictionary(k => k.Key, k => Flat(k.Value.Position)),
            knights.ToDictionary(k => k.Key, k => k.Value.Targetable),
            knights.Where(k => k.Value.Targetable).ToDictionary(k => k.Key, k => (k.Value.Target as ISimPartyMember)?.Role),
            PerRole.All.ToDictionary(role => role, role => Flat(p.Member(role)!.Position)),
            Enemies(p).Where(e => e.BNpcBaseId == P1BNpcBaseId.AetherialTear).Select(e => Flat(e.Position)).ToList(),
            PerRole.All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}")).Order().ToList());
    }

    private static string Rolls(DsrP1TheVaultState s)
        => string.Join(" ", s.TetherOrder.Concat(s.HeavensblazeOrder).Concat(s.FirstBeams.Order()).Concat(s.ConeOrder)) + $" {s.Wall} {s.Dashes} "
            + string.Join(" ", PerRole.All.Select(role => s.Markers[role])) + $" {s.LastDimension} {s.FirstToFall}";

    // ---- helpers

    private sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, DsrP1TheVaultState State);

    private static Played Play(DsrP1TheVaultPart? part, int seed, Action<DsrP1TheVaultStateOverrides>? set = null, Action<ScenarioProbe>? probe = null,
        float? stopAt = null)
    {
        SimTimeline? timeline = null;
        DsrP1TheVaultState? state = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(DsrP1TheVaultScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            StopAt = stopAt,
            Overrides = overrides =>
            {
                var o = (DsrP1TheVaultStateOverrides)overrides;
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
        IReadOnlyList<(float At, Action<ScenarioProbe> Do)>? at = null, Action<DsrP1TheVaultStateOverrides>? tweak = null)
        => ScenarioRun.Execute(typeof(DsrP1TheVaultScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            StopAt = until,
            UserActionsEnabled = checks,
            Overrides = overrides =>
            {
                var o = (DsrP1TheVaultStateOverrides)overrides;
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

    private static DsrP1TheVaultScenario Scenario(ScenarioProbe p) => (DsrP1TheVaultScenario)p.Game.ActiveScenario!;

    private static IEnumerable<SimEnemy> Enemies(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>();

    private static SimEnemy Adelphel(ScenarioProbe p) => Scenario(p).LastState!.Adelphel!;

    private static IEnumerable<PartyRole> Holding(ScenarioProbe p, ushort status) => PerRole.All.Where(role => p.Member(role)?.HasStatus(status) == true);

    private static List<float> Times(Played run, string kind, uint actionId)
        => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    // Each marker 0x22 puts up: when, and on whom.
    private static List<(float At, PartyRole Role)> Marks(Played run, uint icon)
        => run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x22" && r["p"].StartsWith($"0x{icon:X},"))
            .Select(r => (Time(r), run.Seats[r["actor"]])).OrderBy(mark => mark.Item1).ThenBy(mark => mark.Item2).ToList();

    // Each tether 0x23 draws: when, and to whom.
    private static List<(float At, PartyRole? To)> Tethers(Played run, uint tether)
        => run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x23" && r["p"].Split(',')[1] == $"0x{tether:X}")
            .Select(r => (Time(r), run.Seats.TryGetValue(r["p"].Split(',')[2][2..], out var role) ? role : (PartyRole?)null)).ToList();

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);

    private static Vector2 Spot(Dictionary<string, string> row)
        => new(float.Parse(row["x"], CultureInfo.InvariantCulture) - 100f, float.Parse(row["z"], CultureInfo.InvariantCulture) - 100f);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }
}
