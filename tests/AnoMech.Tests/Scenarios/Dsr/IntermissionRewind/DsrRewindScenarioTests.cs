using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.IntermissionRewind;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The rewind on the clock that starts as P4's eyes fall; every time below is on it, and a run starts at 13.
//
//   phase           the strat and the fight
//   13.0 - 17.6     the party from the south-west corner to (-11, -1), the Planar Prison at 17.64
//   25.25           the main tank's limit break 3 (a Warrior), on Haurchefant at 26.45; the spear lands 27.62
//   33.50 on        Brightwings every 5.03: H1 H2, M1 M2, R1 R2, MT OT, puddles east, west, east and between the baits
//   53.64           Pure of Heart
//   55.65 - 67.0    the spear, Pierce's bar on it from 58.33
public class DsrRewindScenarioTests
{
    private const float StartsAt = 13f;
    private const uint Brightwing = 0x6319, Skyblind = 0x631A, PureOfHeart = 0x62E4, Ring = 0x63EC;
    private const uint Pierce = 0x695B, Freed = 0x6317, ShockwaveHeldUp = 0x6318, ShockwaveFalling = 0x62E3, SpearOfTheFury = 0x62E2;
    private const uint LandWaker = 4240, LastBastion = 199;

    private static NegativeRun<DsrRewindScenario> Rewind(PartyRole player, Action<DsrRewindStateOverrides>? tweak = null)
        => Negative<DsrRewindScenario>(player).Overrides<DsrRewindStateOverrides>(o => tweak?.Invoke(o));

    // ---- the timeline

    private static float[] Every(float from, float step, int count) => [.. Enumerable.Range(0, count).Select(i => from + i * step)];
    private static float[] Twice(params float[] at) => [.. at.SelectMany(t => new[] { t, t })];

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (0x62E1, false, [17.64f]),
        (0x6316, false, [17.64f]),
        (SpearOfTheFury, true, [17.64f]),
        (PureOfHeart, true, [18.18f]),
        (ShockwaveHeldUp, false, Every(29.45f, 1.069f, 27)),
        (Brightwing, false, Twice(33.51f, 38.54f, 43.57f, 48.60f)),
        (Skyblind, true, Twice(38.98f, 44.01f, 49.05f, 54.08f)),
        (Pierce, true, [58.33f]),
        (Freed, false, [67.1f]),
        (Ring, false, Every(19.60f, 31.01f / 87f, 88)),
    ];

    private static readonly (uint Action, float[] At)[] Hits =
    [
        (SpearOfTheFury, [27.62f]),
        (PureOfHeart, [53.66f]),
        (Skyblind, Twice(41.48f, 46.51f, 51.54f, 56.56f)),
        (Pierce, []),
        (ShockwaveFalling, []),
    ];

    [Test]
    public void EveryCastAndHitComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next());

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.07f), Natives.Data.ActionName(action) + $" {action:X}");
            foreach (var (action, at) in Hits)
                Assert.That(Times(run, "ability", action), Is.EqualTo(at).Within(0.09f), Natives.Data.ActionName(action) + $" {action:X} hits");
        });
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (149, 18.03f, 1f, 8),
        (2660, 18.44f, 33f, 1),
        (2664, 18.44f, 33f, 1),
        (863, 25.25f, 8f, 8),
        (863, 26.45f, 8f, 1),
        (2977, 28.38f, 60f, 1),
        (2278, 33.50f, 17.96f, 2),
        (2661, 33.90f, 5f, 2),
        (2278, 38.54f, 17.96f, 2),
        (2661, 38.94f, 5f, 2),
        (2278, 43.57f, 17.96f, 2),
        (2661, 43.97f, 5f, 2),
        (2278, 48.60f, 17.96f, 2),
        (2661, 49.00f, 5f, 2),
    ];

    [Test]
    public void EveryStatusComesAtItsTimeForAsLong()
    {
        var run = Play(null, Random.Shared.Next());
        var gains = run.Rows.Where(r => r["kind"] == "status_gain").ToList();

        Assert.Multiple(() =>
        {
            foreach (var (status, at, lasts, holders) in Statuses)
            {
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.07f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at}");
                Assert.That(given.Select(Lasts), Has.All.EqualTo(lasts).Within(0.1f), $"{status} at {at}");
            }
            // With no end of their own: the prison's shackles, Adelphel's bow, Haurchefant holding on, and his falter as
            // Pure of Heart lands.
            Assert.That(gains.Where(r => r["id"] == "2662").Select(Time), Is.EqualTo(Enumerable.Repeat(18.13f, 8)).Within(0.07f));
            Assert.That(run.Rows.Where(r => r["kind"] == "status_lose" && r["id"] == "2662").Select(Time), Is.EqualTo(Enumerable.Repeat(50.64f, 8)).Within(0.07f));
            Assert.That(gains.Where(r => r["id"] == "2056").Select(Time), Is.EqualTo(new[] { 18.40f, 54.6f }).Within(0.07f));
            Assert.That(gains.Where(r => r["id"] == "2193").Select(Time), Is.EqualTo(new[] { 28.38f }).Within(0.07f));
            Assert.That(run.Rows.Where(r => r["kind"] == "status_lose" && r["id"] == "2193").Select(Time), Is.EqualTo(new[] { 67.0f }).Within(0.07f));
            Assert.That(gains.Where(r => r["id"] is "2978" or "2659"), Is.Empty, "only Haurchefant falling gets these");
        });
    }

    [Test]
    public void EveryoneIsTetheredToGrinnauxInsideHisRingOfChains()
    {
        var run = Play(null, Random.Shared.Next());
        var tethers = run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x23" && r["p"].Split(',')[1] == "0x35").ToList();
        var chains = run.Rows.Single(r => r["kind"] == "eobj_spawn" && r["id"] == "2012801");

        Assert.Multiple(() =>
        {
            Assert.That(tethers.Select(r => run.Seats[r["actor"]]), Is.EquivalentTo(PerRole.All));
            Assert.That(tethers.Select(Time), Has.All.EqualTo(18.04f).Within(0.07f));
            Assert.That(Time(chains), Is.EqualTo(17.89f).Within(0.07f));
            Assert.That(Spot(chains), Is.EqualTo(new Vector2(-11f, 0f)).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f));
        });
    }

    // Where each of the six stands, and when each can be targeted.
    [Test]
    public void TheActorsStandWhereTheyShouldAndAreTargetableWhenTheyShould()
    {
        var seen = new Dictionary<uint, (Vector2 Spot, float Facing)>();
        var targetable = new Dictionary<uint, List<float>>();
        Play(null, Random.Shared.Next(), probe: p =>
        {
            foreach (var enemy in Enemies(p))
            {
                if (p.Crossed(32f - StartsAt)) seen[enemy.BNpcBaseId] = (new(enemy.Position.X, enemy.Position.Z), enemy.Rotation);
                var turns = targetable.TryGetValue(enemy.BNpcBaseId, out var had) ? had : targetable[enemy.BNpcBaseId] = [];
                if (enemy.Targetable != (turns.Count % 2 == 1)) turns.Add(p.Time + StartsAt);
            }
        });

        Assert.Multiple(() =>
        {
            Stands(12602, new(-11f, 0f), MathF.PI / 2f);
            Stands(12603, new(-11f, 5f), MathF.PI / 2f);
            Stands(12601, new(-11f, 11f), 0f);
            Stands(12592, new(22f, 0f), -MathF.PI / 2f);
            Stands(11810, new(1f, 0f), -MathF.PI / 2f);
            Stands(13117, new(0f, 0f), MathF.PI / 2f);
            Assert.That(targetable[12603], Is.EqualTo(new[] { 18.09f, 55.71f }).Within(0.07f), "Charibert");
            Assert.That(targetable[13117], Is.EqualTo(new[] { 26.73f }).Within(0.07f), "Haurchefant");
            Assert.That(targetable[11810][0], Is.EqualTo(55.65f).Within(0.07f), "the spear");
            foreach (var never in new uint[] { 12602, 12601, 12592 }) Assert.That(targetable[never], Is.Empty, $"{never}");
        });

        void Stands(uint id, Vector2 spot, float facing)
        {
            Assert.That(seen, Contains.Key(id));
            Assert.That(Vector2.Distance(seen[id].Spot, spot), Is.LessThan(0.05f), $"{id}");
            Assert.That(MathF.Abs(MathF.IEEERemainder(seen[id].Facing - facing, MathF.Tau)), Is.LessThan(0.05f), $"{id}");
        }
    }

    // When each comes, warps in, runs in, takes its pose and leaves: model controls (0x3F) and timelines (0x197).
    private static readonly (string Who, string Control, string What, float At)[] Looks =
    [
        ("Ser Grinnaux", "0x197", "0x1E43", 15.41f), ("Ser Charibert", "0x197", "0x1E43", 15.41f), ("Ser Adelphel", "0x197", "0x1E43", 15.41f),
        ("Ser Zephirin", "0x197", "0x11D2", 15.41f),
        ("Ser Adelphel", "0x3F", "0x5", 18.40f), ("Ser Adelphel", "0x3F", "", 50.65f),
        ("Haurchefant", "0x3F", "0x1B", 24.68f), ("Haurchefant", "0x197", "0x11D3", 24.77f), ("Haurchefant", "0x3F", "0x1C", 67.90f),
        ("Ser Grinnaux", "0x197", "0x11DD", 50.73f), ("Ser Adelphel", "0x197", "0x11DD", 50.73f), ("Ser Zephirin", "0x197", "0x11DD", 50.73f),
        ("Ser Charibert", "0x197", "0x11DD", 55.80f),
    ];

    [Test]
    public void EveryoneComesPosesAndLeavesAtTheirTimes()
    {
        var run = Play(null, Random.Shared.Next());
        var looks = run.Rows.Where(r => r["kind"] == "ac" && r["id"] is "0x3F" or "0x197" && !r["actor_name"].StartsWith("BNpc")).ToList();

        Assert.Multiple(() =>
        {
            foreach (var (who, control, what, at) in Looks)
                Assert.That(looks.Where(r => r["actor_name"] == who && r["id"] == control && r["p"] == what).Select(Time), Is.EqualTo(new[] { at }).Within(0.07f), $"{who} {control} {what}");
            Assert.That(looks, Has.Count.EqualTo(Looks.Length), "nothing else moves any of them");
            foreach (var (id, at) in new[] { (12601, 13.91f), (12602, 13.91f), (12603, 13.91f), (12592, 13.91f), (13117, 13.91f), (11810, 17.36f) })
                Assert.That(run.Rows.Where(r => r["kind"] == "spawn" && r["id"] == $"{id}").Select(Time), Is.EqualTo(new[] { at }).Within(0.07f), $"{id} comes");
        });
    }

    // The music of the phase before is over as the party comes back, and the rewind's own starts with the knights.
    [TestCase(null, new[] { 13f, 17.1f })]
    [TestCase(DsrRewindPart.Haurchefant, new float[0])]
    [TestCase(DsrRewindPart.Spear, new float[0])]
    public void TheMusicStartsWithTheKnights(DsrRewindPart? part, float[] changes)
    {
        var overrides = new DsrRewindScenario();
        ((DsrRewindStateOverrides)overrides.SettingsOverrides).StartFrom = part;
        var starts = DsrRewindParts.FightClock(part ?? DsrRewindPart.PlanarPrison);
        var run = Play(part, Random.Shared.Next());

        Assert.Multiple(() =>
        {
            Assert.That(overrides.BgmSecondsAtStart, Is.EqualTo(MathF.Max(0f, starts - 17.1f)).Within(0.001f));
            Assert.That(run.Rows.Where(r => r["kind"] == "bgm" && r["detail"] == "switch").Select(r => Time(r) + starts - StartsAt), Is.EqualTo(changes).Within(0.07f));
        });
    }

    // His bar drops with what hits him and comes back with the healing, and the spear's runs down until it breaks.
    [Test]
    public void TheirHealthGoesDownAndUpOnItsOwn()
    {
        var shares = new Dictionary<uint, List<(float At, float Share)>> { [13117] = [], [11810] = [] };
        Play(null, Random.Shared.Next(), probe: p =>
        {
            foreach (var enemy in Enemies(p).Where(e => shares.ContainsKey(e.BNpcBaseId) && e.Proxy is { Exists: true }))
                shares[enemy.BNpcBaseId].Add((p.Time + StartsAt, enemy.Proxy!.Health / (float)enemy.Proxy.MaxHealth));
        });

        Assert.Multiple(() =>
        {
            Assert.That(At(13117, 29f), Is.EqualTo(1f));
            Assert.That(At(13117, 44.5f), Is.InRange(0.65f, 0.75f));
            Assert.That(At(13117, 54.3f), Is.GreaterThan(0.85f));
            Assert.That(At(13117, 54.6f), Is.LessThan(0.5f));
            Assert.That(At(13117, 69f), Is.InRange(0.5f, 0.65f));
            Assert.That(At(11810, 55.7f), Is.EqualTo(1f));
            Assert.That(At(11810, 61.7f), Is.InRange(0.4f, 0.55f));
            Assert.That(At(11810, 66.9f), Is.LessThan(0.1f));
        });

        float At(uint id, float at) => shares[id].Last(point => point.At <= at).Share;
    }

    // ---- what each mechanic punishes, one mistake at a time

    [Test]
    public void LeavingThePlanarPrisonKills()
        => Rewind(CasterDps).TeleportAt(29f - StartsAt, to: new(-1.7f, 0f)).ShouldKill(Ring, CasterDps).ShouldKillNoOneElse();

    [Test]
    public void OnceThePrisonIsGoneNobodyIsHeldIn()
    {
        var run = Broken(RegenHealer, new Takeover(51f - StartsAt, new(4f, -6f)), until: 56f);
        Assert.That(run.Passed, run.ToString);
    }

    // H1, cut in the first wave, still nearest to Charibert at the second.
    [Test]
    public void ASecondBrightwingKills()
        => Rewind(RegenHealer).TeleportAt(38.3f - StartsAt, to: new(-11f, 3.4f)).ShouldKill(Brightwing, RegenHealer);

    // H1, whose own cut is over, on the melee's puddles.
    [Test]
    public void StandingInASkyblindPuddleKills()
        => Rewind(RegenHealer).TeleportAt(45.8f - StartsAt, to: new(-17f, 2.8f)).ShouldKill(Skyblind, RegenHealer).ShouldKillNoOneElse();

    // The tanks' last puddles lie where they stood; one who stays on them dies there.
    [Test]
    public void ATankStayingOnTheLastPuddlesDies()
        => Rewind(OffTank).FreezeAt(54f - StartsAt).ShouldKill(Skyblind, OffTank).ShouldKillNoOneElse();

    // ---- the limit break

    // Nothing pressed: he takes the spear's own shockwaves, falters at the fourth and falls at the seventh, and nothing of
    // the spear's end comes; Charibert plays on to his leave.
    [Test]
    public void WithoutATanksLimitBreakHaurchefantFalls()
    {
        var run = Failed(MainTank, press: null);

        Assert.Multiple(() =>
        {
            Assert.That(run.Result.Deaths, Is.Empty, run.Result.ToString);
            Assert.That(run.Result.MechanicFailures.Single().Reason, Does.Contain("Haurchefant fell").And.Contain("no tank limit break 3 was on him"));
            Assert.That(run.Result.MechanicFailures.Single().Time + StartsAt, Is.EqualTo(36.26f).Within(0.07f));
            Assert.That(Times(run.Rows, "ability", ShockwaveFalling), Is.EqualTo(Every(29.45f, 1.069f, 7)).Within(0.07f));
            Assert.That(Times(run.Rows, "ability", ShockwaveHeldUp), Is.Empty);
            Assert.That(Times(run.Rows, "ability", PureOfHeart), Has.Count.EqualTo(1));
            Assert.That(Times(run.Rows, "cast", Pierce).Concat(Times(run.Rows, "ability", Freed)), Is.Empty);
            Gained(run.Rows, 2978, 28.38f);
            Gained(run.Rows, 2659, 36.26f);
            Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] is "2977").ToList(), Is.Empty);
        });

        static void Gained(IReadOnlyList<Dictionary<string, string>> rows, ushort status, float at)
            => Assert.That(rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{status}").Select(r => Time(r)), Is.EqualTo(new[] { at }).Within(0.07f), $"{status}");
    }

    [TestCase(26.9f, "came too late")]
    [TestCase(30f, "no tank limit break 3 was on him")]
    [TestCase(18f, "before he had run in")]
    [TestCase(23.4f, "before he had run in")]
    public void ALimitBreakPressedAtTheWrongTimeLosesHaurchefant(float at, string why)
        => Assert.That(Failed(MainTank, press: at).Result.MechanicFailures.Single().Reason, Does.Contain(why));

    // Pressed by a seat that has none to press, the gauge is gone and the bot's press never comes.
    [Test]
    public void ALimitBreakOfAnotherKindSpendsTheGauge()
    {
        var run = Failed(CasterDps, press: 20f);
        Assert.That(run.Result.MechanicFailures.Single().Reason, Does.Contain("another limit break had spent the gauge"), run.Result.ToString);
    }

    // The tank who wasn't due presses first, and the one who was finds the gauge spent and Haurchefant held up.
    [Test]
    public void TheOtherTanksLimitBreakHoldsHimUpAsWell()
    {
        var run = Failed(OffTank, press: 24.5f);

        Assert.Multiple(() =>
        {
            Assert.That(run.Result.Passed, run.Result.ToString);
            Assert.That(Times(run.Rows, "ability", LandWaker), Is.Empty);
            Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == "196" && MathF.Abs(Time(r) - 25.7f) < 0.07f).ToList(), Has.Count.EqualTo(1), "on Haurchefant");
        });
    }

    [TestCase(null, LandWaker)]
    [TestCase(DsrRewindTank.MainTank, LandWaker)]
    [TestCase(DsrRewindTank.OffTank, LastBastion)]
    public void TheTankPickedPressesIt(DsrRewindTank? pick, uint limitBreak)
    {
        var run = Play(null, Random.Shared.Next(), o => o.LimitBreak = pick, player: CasterDps);
        Assert.Multiple(() =>
        {
            foreach (var action in new[] { LandWaker, LastBastion })
                Assert.That(Times(run, "ability", action), Is.EqualTo(action == limitBreak ? new[] { 25.25f } : []).Within(0.07f), $"{action}");
        });
    }

    // Down before the press, the tank who was due leaves it to the other.
    [Test]
    public void WithTheTankWhoWasDueDownTheOtherPresses()
    {
        var run = Broken(MainTank, new Takeover(22f - StartsAt, new(4f, 10f)), until: 40f);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MainTank }), run.ToString);
            Assert.That(run.MechanicFailures, Is.Empty, run.ToString);
        });
    }

    // The gauge is full until the press, and what the party alone gives it back never makes a second.
    [Test]
    public void TheGaugeIsSpentOnce()
    {
        var gauge = new Dictionary<float, float>();
        Play(null, Random.Shared.Next(), probe: p =>
        {
            foreach (var at in new[] { 14f, 25f, 25.5f, 60f })
                if (p.Crossed(at - StartsAt)) gauge[at] = Scenario(p).LimitBreaks!.Gauge;
        });
        Assert.Multiple(() =>
        {
            Assert.That((gauge[14f], gauge[25f]), Is.EqualTo((3f, 3f)));
            Assert.That(gauge[25.5f], Is.LessThan(0.01f));
            Assert.That(gauge[60f], Is.InRange(0.1f, 0.15f));
        });
    }

    // ---- the strat

    // Group one's player of each pair on the side picked, both puddles where the pair stood as Skyblind ran out.
    [Test]
    public void GroupOneBaitsOnTheSidePicked([Values] DsrRewindSide side)
    {
        var baits = new List<(int Wave, PartyRole Role, float X)>();
        var run = Play(null, Random.Shared.Next(), o => o.GroupOneBaits = side, probe: p =>
        {
            for (var wave = 0; wave < 4; wave++)
                if (p.Crossed(17.6f + DsrBrightwings.CutsAt[wave] - StartsAt))
                    foreach (var role in PerRole.All.Where(role => Vector3.Distance(p.Member(role)!.Position, DsrBrightwings.CharibertStands.Position) < 4f))
                        baits.Add((wave, role, p.Member(role)!.Position.X + 11f));
        });
        var puddles = run.Rows.Where(r => r["kind"] == "cast" && r["id"] == $"{Skyblind}").Select(Spot).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(baits.Select(bait => (bait.Wave, bait.Role)), Is.EquivalentTo(new[]
            {
                (0, RegenHealer), (0, ShieldHealer), (1, MeleeDpsA), (1, MeleeDpsB), (2, PhysRangedDps), (2, CasterDps), (3, MainTank), (3, OffTank),
            }));
            foreach (var (_, role, x) in baits)
                Assert.That(x, DsrLpdu.InGroupOne(role) == (side == DsrRewindSide.East) ? Is.InRange(1.2f, 2.4f) : Is.InRange(-2.4f, -1.2f), $"{role}");
            Vector2[] spots = [new(-4.4f, 0.1f), new(-17f, 2.8f), new(-4.4f, 0.1f), new(-11f, 7.3f)];
            for (var i = 0; i < 8; i++) Assert.That(Vector2.Distance(puddles[i], spots[i / 2]), Is.LessThan(0.5f), $"puddle {i} at {puddles[i]}");
        });
    }

    // ---- later starts

    private static readonly DsrRewindPart[] LaterParts = [.. DsrRewindParts.All.Skip(1)];

    // A later start finds everyone, what they hold and what they are in the middle of as the whole run has it by then.
    [Test]
    public void ALaterStartIsSetUpAsTheWholeRunIsByThen([ValueSource(nameof(LaterParts))] DsrRewindPart part)
    {
        var seed = Random.Shared.Next();
        var starts = DsrRewindParts.FightClock(part);
        Stood? whole = null, later = null;
        Play(null, seed, probe: p => { if (p.Crossed(starts - StartsAt + 0.3f)) whole = Look(p); }, stopAt: starts - StartsAt + 0.4f);
        Play(part, seed, probe: p => { if (p.Crossed(0.3f)) later = Look(p); });

        Assert.Multiple(() =>
        {
            Assert.That(later!.Actors.Keys, Is.EquivalentTo(whole!.Actors.Keys), "who is there");
            foreach (var (id, actor) in whole.Actors)
            {
                Assert.That(Vector2.Distance(later.Actors[id].Spot, actor.Spot), Is.LessThan(0.05f), $"{id}");
                Assert.That((later.Actors[id].Targetable, later.Actors[id].Casts), Is.EqualTo((actor.Targetable, actor.Casts)), $"{id}");
                Assert.That(later.Actors[id].BarLeft, Is.EqualTo(actor.BarLeft).Within(0.1f), $"{id}'s bar");
                Assert.That(later.Actors[id].Health, Is.EqualTo(actor.Health).Within(0.03f), $"{id}'s health");
                Same(later.Actors[id].Statuses, actor.Statuses, $"{id}");
            }
            foreach (var role in PerRole.All)
            {
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(1.5f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
                Same(later.Held[role], whole.Held[role], $"{role}");
            }
            Assert.That((later.Tethers, later.Rings), Is.EqualTo((whole.Tethers, whole.Rings)), "tethers and chains");
            Assert.That(later.Gauge, Is.EqualTo(whole.Gauge).Within(0.005f), "the limit break gauge");
        });

        static void Same(Dictionary<ushort, float> later, Dictionary<ushort, float> whole, string who)
        {
            Assert.That(later.Keys, Is.EquivalentTo(whole.Keys), $"{who}'s statuses");
            foreach (var (status, left) in whole) Assert.That(later.GetValueOrDefault(status), Is.EqualTo(left).Within(0.1f), $"what is left of {who}'s {status}");
        }
    }

    // Every cast of a later start comes at the whole intermission's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeIntermissionsTimes([ValueSource(nameof(LaterParts))] DsrRewindPart part)
    {
        var starts = DsrRewindParts.FightClock(part);
        var run = Play(part, Random.Shared.Next());
        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts.Where(cast => cast.Action is not (PureOfHeart or SpearOfTheFury)))
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts - StartsAt), Is.EqualTo(at.Where(t => t >= starts)).Within(0.08f),
                    Natives.Data.ActionName(action) + $" {action:X}");
            foreach (var (action, at) in Hits)
                Assert.That(Times(run, "ability", action).Select(t => t + starts - StartsAt), Is.EqualTo(at.Where(t => t >= starts)).Within(0.1f),
                    Natives.Data.ActionName(action) + $" {action:X} hits");
        });
    }

    private sealed record Actor(Vector2 Spot, bool Targetable, uint Casts, float BarLeft, float Health, Dictionary<ushort, float> Statuses);

    private sealed record Stood(Dictionary<uint, Actor> Actors, Dictionary<PartyRole, Vector2> Party, Dictionary<PartyRole, Dictionary<ushort, float>> Held,
        int Tethers, int Rings, float Gauge);

    private static Stood Look(ScenarioProbe p) => new(
        Enemies(p).Where(e => e.SpawnConfig.Visibility != SpawnVisibility.InvisibleHelper).ToDictionary(e => e.BNpcBaseId, e => new Actor(
            new(e.Position.X, e.Position.Z), e.Targetable, e.IsCasting ? e.CastActionId : 0u, e.IsCasting ? e.CastTotalSeconds * (1f - e.CastProgress) : 0f,
            e.Proxy!.Health / (float)e.Proxy.MaxHealth, Left(e))),
        PerRole.All.ToDictionary(role => role, role => new Vector2(p.Member(role)!.Position.X, p.Member(role)!.Position.Z)),
        PerRole.All.ToDictionary(role => role, role => Left(p.Member(role)!)),
        p.World.Children.OfType<SimTether>().Count(tether => tether.IsActive),
        p.World.Children.OfType<SimEventObject>().Count(ring => ring.IsAlive && ring.EObjRowId == 2012801 && p.Time > 0f && !Fading(p)),
        Scenario(p).LimitBreaks!.Gauge);

    // The chains fade for 3 s once the prison is over, which a start past it leaves out.
    private static bool Fading(ScenarioProbe p) => Scenario(p).LastState!.StartsAt + p.Time > 17.64f + DsrPlanarPrison.Lasts;

    private static Dictionary<ushort, float> Left(SimCharacter member)
        => member.ActiveStatuses.Where(status => !status.Hidden).ToDictionary(status => status.StatusId, status => status.RemainingTime);

    // ---- helpers

    private sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats);

    private static Played Play(DsrRewindPart? part, int seed, Action<DsrRewindStateOverrides>? set = null, Action<ScenarioProbe>? probe = null, float? stopAt = null,
        PartyRole? player = null)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(DsrRewindScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            StopAt = stopAt,
            PlayerRole = player,
            Overrides = overrides =>
            {
                var o = (DsrRewindStateOverrides)overrides;
                set?.Invoke(o);
                o.StartFrom = part;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return new Played(timeline!.Rows, seats);
    }

    // A human in `seat` whose limit break is its own to press, once at `press` or never, and who otherwise plays the strat.
    private static (ScenarioRun Result, IReadOnlyList<Dictionary<string, string>> Rows) Failed(PartyRole seat, float? press)
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(typeof(DsrRewindScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((DsrRewindStateOverrides)o).PlayerPressesItsOwnLimitBreak = true,
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                if (press is { } at && p.Crossed(at - StartsAt))
                    TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreakHandler.ActionId(((ISimPartyMember)p.Member(seat)!).ClassJob, 3));
            },
        });
        return (run, timeline!.Rows);
    }

    // One seat taken off the strat and put wrong.
    private static ScenarioRun Broken(PartyRole seat, Takeover first, float until)
        => ScenarioRun.Execute(typeof(DsrRewindScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            StopAt = until - StartsAt,
            Takeovers = [first],
        });

    private static DsrRewindScenario Scenario(ScenarioProbe p) => (DsrRewindScenario)p.Game.ActiveScenario!;

    private static IEnumerable<SimEnemy> Enemies(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>();

    private static List<float> Times(Played run, string kind, uint actionId) => Times(run.Rows, kind, actionId);

    private static List<float> Times(IReadOnlyList<Dictionary<string, string>> rows, string kind, uint actionId)
        => rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture) + StartsAt;

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);

    private static Vector2 Spot(Dictionary<string, string> row)
        => new(float.Parse(row["x"], CultureInfo.InvariantCulture) - 100f, float.Parse(row["z"], CultureInfo.InvariantCulture) - 100f);
}
