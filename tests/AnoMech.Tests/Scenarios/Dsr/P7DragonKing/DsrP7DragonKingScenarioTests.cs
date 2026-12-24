using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P7DragonKing;
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.P7DragonKing.DsrP7Constants;
using static AnoMech.Tests.NegativeRun;
using static AnoMech.Tests.TopP6HumanMitigation;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;
using StatusId = AnoMech.Scenarios.Dsr.DsrConstants.StatusId;

namespace AnoMech.Tests;

// The exaflares' layouts are the drill's tests'. The phase's clock is 11 s behind a whole run's. He faces north until the
// first Akh Morn's Edge is over and south until the second, so a spot given for a first Akh Morn is as he faces north.
//
//  4.01, 82.94, 162.92 Exaflare's Edge   25.23, 104.16, 184.14 Akh Morn's   49.7, 129.7 Gigaflare's   210.78 Morn Afah's
//  Akh Morn: towers at (-+6.9,-4) and (0,8), first hit at +6.7, then from +8.88 every 1.07
public class DsrP7DragonKingScenarioTests
{
    private const float WholeStartsAt = -11f;

    private static float StartOf(DsrP7DragonKingPart part) => DsrP7DragonKingParts.FightClock(part);

    private static UmadPlayed Played(Action<DsrP7DragonKingStateOverrides>? set = null, PartyRole? player = null, float? stopAt = null,
        Action<ScenarioProbe>? probe = null, int? seed = null)
        => UmadPlayed.Of<DsrP7DragonKingScenario, DsrP7DragonKingStateOverrides>(seed ?? Random.Shared.Next(), set, player, stopAt, probe);

    private static DsrP7DragonKingState StateOf(ScenarioProbe p) => ((DsrP7DragonKingScenario)p.Game.ActiveScenario!).State!;

    private static NegativeRun<DsrP7DragonKingScenario> From(DsrP7DragonKingPart part, PartyRole player, Action<DsrP7DragonKingStateOverrides>? set = null)
        => Negative<DsrP7DragonKingScenario>(player).Overrides<DsrP7DragonKingStateOverrides>(o =>
        {
            o.StartFrom = part;
            set?.Invoke(o);
        });

    private static float AkhMorn(float after) => 25.23f + after - StartOf(DsrP7DragonKingPart.FirstAkhMorn);
    private static float Gigaflare(float after) => 49.70f + after - StartOf(DsrP7DragonKingPart.FirstGigaflare);

    // ---- when it all happens

    private static readonly float[] SwordsAt = [11.14f, 32.01f, 58.84f, 90.08f, 110.94f, 138.84f, 170.05f, 190.92f];
    private static readonly float[] TrinityHitsAt =
        [19.22f, 23.26f, 43.70f, 47.74f, 76.94f, 80.98f, 98.16f, 102.19f, 123.69f, 127.74f, 156.91f, 160.95f, 178.14f, 182.18f, 204.76f, 208.79f];

    private static IEnumerable<TestCaseData> Bars()
    {
        yield return Row("Exaflare's Edge", 1, [4.01f, 82.94f, 162.92f], ActionId.ExaflaresEdge);
        yield return Row("the first blasts'", 3, [4.03f, 82.96f, 162.94f], ActionId.ExaflaresEdgeHit);
        yield return Row("Akh Morn's Edge", 1, [25.23f, 104.16f, 184.14f], 0x6D93);
        yield return Row("the towers'", 3, [25.23f, 104.16f, 184.14f], 0x730C, 0x730D, 0x730E);
        yield return Row("Gigaflare's Edge", 1, [49.70f, 129.70f], 0x6D99);
        yield return Row("the Gigaflares'", 3, [49.70f, 129.70f], 0x6D9A, 0x6DD2, 0x6DD3);
        yield return Row("Morn Afah's Edge and its towers", 4, [210.78f], 0x6E2E, 0x730F, 0x7310, 0x7311);

        static TestCaseData Row(string what, int each, float[] at, params uint[] actions) => new TestCaseData(actions, at, each).SetName($"{{m}}({what} bars)");
    }

    [TestCaseSource(nameof(Bars))]
    public void EveryBarStartsAtItsTime(uint[] actions, float[] at, int each)
        => AssertBeats(actions.SelectMany(action => Whole.Casts(action)), at, each);

    private static IEnumerable<TestCaseData> Hits()
    {
        yield return Row("Alternative End", 1, [-9.30f], 0x7438);
        yield return Row("an exaflare's first blasts", 3, [10.89f, 89.82f, 169.79f], ActionId.ExaflaresEdgeHit);
        yield return Row("the first three waves", 9, [12.81f, 14.68f, 16.55f, 91.74f, 93.61f, 95.49f, 171.71f, 173.59f, 175.46f], ActionId.ExaflaresEdgeFollowUp);
        yield return Row("the swords", 1, SwordsAt, ActionId.FlamesOfAscalon, ActionId.IceOfAscalon);
        yield return Row("the towers' first hits", 3, [31.91f, 110.83f, 190.81f], 0x730C, 0x730D, 0x730E);
        yield return Row("his swings at the towers", 1,
            [33.31f, 34.38f, 35.45f, 112.23f, 113.30f, 114.37f, 115.44f, 192.21f, 193.28f, 194.35f, 195.42f, 196.49f], 0x6D94);
        yield return Row("his last swings at them", 1, [36.52f, 116.52f, 197.56f], 0x6D95);
        yield return Row("the towers' further hits", 3,
            [34.11f, 35.18f, 36.25f, 37.32f, 113.03f, 114.11f, 115.18f, 116.25f, 117.32f, 193.02f, 194.08f, 195.15f, 196.22f, 197.29f, 198.36f], 0x6D96, 0x6D97);
        yield return Row("the Gigaflares", 1, [58.67f, 62.67f, 66.68f, 138.68f, 142.68f, 146.67f], 0x6D9A, 0x6DD2, 0x6DD3);
        yield return Row("Trinity's swings", 1, [18.15f, 22.19f, 42.63f, 46.67f, 75.86f, 79.91f, 97.08f, 101.12f,
            122.62f, 126.67f, 155.84f, 159.88f, 177.07f, 181.10f, 203.68f, 207.69f], 0x6D9E);
        yield return Row("Trinity's hits", 3, TrinityHitsAt, 0x6D9F, 0x6DA0, 0x6DA1);
        yield return Row("a Morn Afah he falls before", 4, [], 0x6E2E, 0x730F, 0x7310, 0x7311);

        static TestCaseData Row(string what, int each, float[] at, params uint[] actions) => new TestCaseData(actions, at, each).SetName($"{{m}}({what})");
    }

    [TestCaseSource(nameof(Hits))]
    public void EveryHitLandsAtItsTime(uint[] actions, float[] at, int each)
        => AssertBeats(actions.SelectMany(action => Whole.Abilities(action)).Where(row => actions[0] != ActionId.ExaflaresEdgeFollowUp || InTheFirstThreeWaves(row)), at, each);

    private static bool InTheFirstThreeWaves(Dictionary<string, string> row)
        => new[] { 4.01f, 82.94f, 162.92f }.Any(bar => FightTime(row) - bar is > 0f and < 13.5f);

    [Test]
    public void EveryExaflareRollsOnForFiveWaves()
        => Assert.That(Whole.Abilities(ActionId.ExaflaresEdgeFollowUp).Select(FightTime).Order().Distinct(), Is.EqualTo(new[]
        {
            12.81f, 14.68f, 16.55f, 18.42f, 20.30f, 91.74f, 93.61f, 95.49f, 97.36f, 99.23f, 171.71f, 173.59f, 175.46f, 177.34f, 179.21f,
        }).Within(0.1f));

    [Test]
    public void HisSwordGlowsFromTheSameMomentOfEveryEdge()
        => AssertBeats(Whole.Gains(StatusId.AscalonGlow), [4.95f, 26.16f, 50.64f, 83.87f, 105.09f, 130.64f, 163.86f, 185.08f], 1);

    private static UmadPlayed? whole;
    private static UmadPlayed Whole => whole ??= Played(seed: 11);

    private static float FightTime(Dictionary<string, string> row) => UmadPlayed.Time(row) + WholeStartsAt;

    private static void AssertBeats(IEnumerable<Dictionary<string, string>> rows, float[] at, int each)
    {
        var times = rows.Select(FightTime).Order().ToList();
        var expected = at.SelectMany(time => Enumerable.Repeat(time, each)).ToList();
        Assert.That(times, Has.Count.EqualTo(expected.Count), () => string.Join(" ", times.Select(t => t.ToString("F2", CultureInfo.InvariantCulture))));
        for (var i = 0; i < times.Count; i++) Assert.That(times[i], Is.EqualTo(expected[i]).Within(0.1f));
    }

    // Whichever way he faces: north for the first and third Akh Morn and the second Gigaflare, south for the others.
    [Test]
    public void TheTowersAndTheBlastsFaceSouth()
        => Assert.That(new uint[] { 0x730C, 0x730D, 0x730E, 0x6D96, 0x6D97, 0x6D9A, 0x6DD2, 0x6DD3, 0x730F, 0x7310, 0x7311 }
            .SelectMany(action => Whole.Casts(action).Concat(Whole.Abilities(action))).Select(row => row["rot"]).Distinct(), Is.EqualTo(new[] { "0.00" }));

    // ---- his arrival

    // The storm over the last phase's arena, with the king, Estinien and Alphinaud, all gone at the first flash.
    [Test]
    public void TheLastArenaAndItsThreeAreGoneWithTheWhiteFlash()
    {
        SimTimeline? timeline = null;
        List<int> there = [];
        Played(stopAt: 6f, probe: p =>
        {
            timeline ??= p.Fake.Timeline;
            foreach (var at in new[] { 1f, 1.9f, 4f })
                if (p.Crossed(at)) there.Add(p.World.Children.OfType<SimEnemy>().Count(e => e is { IsActive: true, BNpcBaseId: 12611 or 13119 or 13769, Position.Y: > -50f }));
        });
        var weathers = timeline!.Rows.Where(row => row["kind"] == "weather").ToList();
        Assert.Multiple(() =>
        {
            Assert.That(there, Is.EqualTo(new[] { 3, 3, 0 }));
            Assert.That(weathers.Select(row => row["id"]), Is.EqualTo(new[] { "47", "170", "47" }));
            Assert.That(weathers.Skip(1).Select(FightTime), Is.EqualTo(new[] { -11f, -9f }).Within(0.05f));
        });
    }

    // ---- him and the two he is on

    // The tanks pass him over on every Edge's bar but the first; six players bait him in turn.
    [Test]
    public void TheTrinitiesFallOnTheTanksInTurnAndSixBaiters()
    {
        var seats = new Dictionary<string, PartyRole>();
        var played = Played(probe: p =>
        {
            foreach (var seat in PerRole.All) seats.TryAdd(p.Member(seat)!.GameObjectId.ObjectId.ToString("X8"), seat);
        });
        PartyRole[] first = [MainTank, MainTank, OffTank, OffTank], baiters = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer];

        Assert.Multiple(() =>
        {
            Assert.That(On(P7ActionId.TrinityDark), Is.EqualTo(Enumerable.Range(0, 16).Select(i => first[i % 4])));
            Assert.That(On(P7ActionId.TrinityLight), Is.EqualTo(Enumerable.Range(0, 16).Select(i => first[(i + 2) % 4])));
            Assert.That(On(P7ActionId.TrinityNearest), Is.EqualTo(Enumerable.Range(0, 16).Select(i => baiters[i % 6])));
        });

        IEnumerable<PartyRole> On(uint action) => played.Abilities(action).Select(row => seats[row["target"]]);
    }

    [TestCase(null, "NNSSSNNN")]
    [TestCase(DsrP7Facing.AlwaysNorth, "NNNNNNNN")]
    [TestCase(DsrP7Facing.AlwaysSouth, "NNSSSSSS")]
    public void HeFacesAsThePartyTurnsHimAsEachBarStartsAndUntilItsLastHit(DsrP7Facing? facing, string expected)
    {
        var bars = DsrP7Timeline.Edges.Select(edge => edge.At).ToList();
        Played(o => o.Facing = facing, probe: p =>
        {
            for (var i = 0; i < bars.Count; i++)
            {
                var lastHit = DsrP7Timeline.Edges[i].Kind switch { DsrP7EdgeKind.AkhMorn => 12.1f, _ => 7f };
                if (p.Crossed(bars[i] + 0.1f - WholeStartsAt) || p.Crossed(bars[i] + lastHit - WholeStartsAt))
                    Assert.That(MathF.Cos(StateOf(p).Thordan!.Rotation), Is.EqualTo(expected[i] == 'N' ? -1f : 1f).Within(0.01f), $"Edge {i + 1}");
            }
        });
    }

    [Test]
    public void HeFollowsWhoeverHasHimBetweenHisSwings()
        => Played(player: MeleeDpsA, probe: p =>
        {
            foreach (var at in new[] { 1f, 24.5f, 42f, 75f, 122f, 203f })
            {
                if (!p.Crossed(at - WholeStartsAt)) continue;
                var (thordan, first) = (StateOf(p).Thordan!, StateOf(p).Enmity!.First!);
                var facing = new Vector2(MathF.Sin(thordan.Rotation), MathF.Cos(thordan.Rotation));
                Assert.That(Vector2.Dot(facing, Vector2.Normalize(new(first.Position.X, first.Position.Z))), Is.GreaterThan(0.99f), $"at {at}");
            }
        });

    // ---- its rolls and its settings

    [Test]
    public void EverySwordAndEveryGigaflareComesUp()
    {
        var swords = new HashSet<(int, bool)>();
        var gigaflares = new HashSet<(int, DsrP7Gigaflare)>();
        for (var seed = 0; seed < 300; seed++)
        {
            var state = new DsrP7DragonKingState(new Rng(seed), new());
            for (var i = 0; i < state.Flames.Count; i++) swords.Add((i, state.Flames[i]));
            for (var i = 0; i < state.Gigaflares.Count; i++) gigaflares.Add((i, state.Gigaflares[i]));
            Assert.That(state.Exaflares.Select(e => e.FlamesOfAscalon), Is.EqualTo(new[] { state.Flames[0], state.Flames[3], state.Flames[6] }));
        }
        Assert.That((swords.Count, gigaflares.Count), Is.EqualTo((16, 12)));
    }

    [Test]
    public void EveryPickIsKept([Values] bool flames, [Values] DsrP7Corner corner, [Values] bool clockwise)
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var state = new DsrP7DragonKingState(new Rng(seed), new()
            {
                ExaflareFlames = flames, AkhMornFlames = !flames, GigaflareFlames = flames,
                SafeExaflare = corner, GigaflareFirst = corner, GigaflareClockwise = clockwise,
            });
            Assert.Multiple(() =>
            {
                Assert.That(state.Flames, Is.EqualTo(new[] { flames, !flames, flames, flames, !flames, flames, flames, !flames }));
                Assert.That(state.Exaflares.Select(e => e.SafeCorner), Is.All.EqualTo(corner));
                Assert.That(state.Gigaflares, Is.All.EqualTo(new DsrP7Gigaflare(corner, clockwise)));
            });
        }
    }

    // As he faces north, by compass bearing: the first blast, then on round him 120 degrees at a time.
    [TestCase(DsrP7Corner.Rear, true, "180 300 60")]
    [TestCase(DsrP7Corner.Rear, false, "180 60 300")]
    [TestCase(DsrP7Corner.FrontRight, true, "60 180 300")]
    [TestCase(DsrP7Corner.FrontLeft, false, "300 180 60")]
    public void TheGigaflaresGoRoundHim(DsrP7Corner first, bool clockwise, string bearings)
    {
        var at = Enumerable.Range(0, 3).Select(blast => new DsrP7Gigaflare(first, clockwise).At(blast, MathF.PI)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(at.Select(spot => spot.Length()), Is.All.EqualTo(14f).Within(0.01f));
            Assert.That(string.Join(" ", at.Select(spot => MathF.Round(MathF.Atan2(spot.X, -spot.Z) * 180f / MathF.PI + 360f) % 360f)), Is.EqualTo(bearings));
        });
    }

    // ---- what a later start finds

    // Seconds left of Dark Resistance Down, Light Resistance Down and Physical Vulnerability Up as D, L and V.
    [TestCase(DsrP7DragonKingPart.FirstAkhMorn, "MT D2 36.9, OT L2 36.9, M1 D1 32.8 L1 32.8 V 55.8, M2 D1 36.9 L1 36.9 V 59.9")]
    [TestCase(DsrP7DragonKingPart.FirstGigaflare, "MT D2 12.4 L2 36.9, OT D2 36.9 L2 12.4, M1 D1 8.3 L1 8.3 V 31.3, M2 D1 12.4 L1 12.4 V 35.4, "
        + "R1 D1 32.8 L1 32.8 V 55.8, R2 D1 36.9 L1 36.9 V 59.9")]
    [TestCase(DsrP7DragonKingPart.SecondExaflare, "MT D2 36.9 L2 3.7, OT D2 3.7 L2 36.9, M2 V 2.2, R1 V 22.6, R2 D1 3.7 L1 3.7 V 26.7, "
        + "H1 D1 32.8 L1 32.8 V 55.8, H2 D1 36.9 L1 36.9 V 59.9")]
    [TestCase(DsrP7DragonKingPart.SecondAkhMorn, "MT D2 15.7 L2 36.9, OT D2 36.9 L2 15.7, R1 V 1.4, R2 V 5.5, H1 D1 11.7 L1 11.7 V 34.7, "
        + "H2 D1 15.7 L1 15.7 V 38.7, M1 D1 32.9 L1 32.9 V 55.9, M2 D1 36.9 L1 36.9 V 59.9")]
    [TestCase(DsrP7DragonKingPart.SecondGigaflare, "MT D2 36.8 L2 11.3, OT D2 11.3 L2 36.8, H1 V 9.1, H2 V 13.1, M1 D1 7.3 L1 7.3 V 30.3, "
        + "M2 D1 11.3 L1 11.3 V 34.3, R1 D1 32.8 L1 32.8 V 55.8, R2 D1 36.8 L1 36.8 V 59.8")]
    [TestCase(DsrP7DragonKingPart.ThirdExaflare, "MT D2 3.6 L2 36.9, OT D2 36.9 L2 3.6, M2 V 1.1, R1 V 22.6, R2 D1 3.6 L1 3.6 V 26.6, "
        + "H1 D1 32.8 L1 32.8 V 55.8, H2 D1 36.9 L1 36.9 V 59.9")]
    [TestCase(DsrP7DragonKingPart.ThirdAkhMorn, "MT D2 36.9 L2 15.7, OT D2 15.7 L2 36.9, R1 V 1.4, R2 V 5.4, H1 D1 11.6 L1 11.6 V 34.6, "
        + "H2 D1 15.7 L1 15.7 V 38.7, M1 D1 32.8 L1 32.8 V 55.8, M2 D1 36.9 L1 36.9 V 59.9")]
    public void ALaterStartFindsWhatTheTrinitiesHaveLeft(DsrP7DragonKingPart part, string expected)
    {
        Dictionary<string, PartyRole> seats = new()
        {
            ["MT"] = MainTank, ["OT"] = OffTank, ["H1"] = RegenHealer, ["H2"] = ShieldHealer, ["M1"] = MeleeDpsA, ["M2"] = MeleeDpsB,
            ["R1"] = PhysRangedDps, ["R2"] = CasterDps,
        };
        var wanted = expected.Split(", ").Select(seat => seat.Split(' ')).SelectMany(words => Enumerable.Range(0, words.Length / 2)
            .Select(i => (Seat: seats[words[0]], What: words[2 * i + 1], Seconds: float.Parse(words[2 * i + 2], CultureInfo.InvariantCulture)))).ToList();
        List<(PartyRole Seat, string What, float Seconds)>? held = null;
        Played(o => o.StartFrom = part, stopAt: 0.5f, probe: p =>
        {
            if (p.Time < 0.05f || held is not null) return;
            held = [.. from seat in PerRole.All
                from status in new (ushort Id, string Letter)[] { (P7StatusId.DarkResistanceDown, "D"), (P7StatusId.LightResistanceDown, "L"), (StatusId.PhysicalVulnerabilityUp, "V") }
                let found = p.Member(seat)!.FindStatus(status.Id)
                where found is not null
                select (seat, status.Letter + (status.Letter == "V" ? "" : $"{found.Stacks}"), found.RemainingTime)];
        });

        Assert.That(held!.Select(h => (h.Seat, h.What)), Is.EquivalentTo(wanted.Select(w => (w.Seat, w.What))));
        foreach (var (seat, what, seconds) in wanted)
            Assert.That(held!.Single(h => (h.Seat, h.What) == (seat, what)).Seconds, Is.EqualTo(seconds).Within(0.2f), $"{seat} {what}");
    }

    // The same roll from the same moment: every bar, hit and status at the same times, on the same players.
    [Test]
    public void ALaterStartGoesOnAsAWholeRunDoes([Range(1, 7)] int part)
    {
        var from = (DsrP7DragonKingPart)part;
        var played = Played(seed: 23);
        var later = Played(o => o.StartFrom = from, seed: 23);

        UmadPlayed.SameFrom(played, later, StartOf(from) - WholeStartsAt);
    }

    [Test]
    public void TheMusicIsWhereTheWholePhaseHasItByThen([Values] DsrP7DragonKingPart part)
    {
        var scenario = new DsrP7DragonKingScenario();
        ((DsrP7DragonKingStateOverrides)scenario.SettingsOverrides).StartFrom = part;
        Assert.That(scenario.BgmSecondsAtStart, Is.EqualTo(part == DsrP7DragonKingPart.FirstExaflare ? 0f : StartOf(part) + 0.47f).Within(0.001f));
    }

    // The last phase's track until the narrator speaks, silence, and his own as he can be targeted.
    [Test]
    public void HisTrackStartsAsHeArrives()
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, 1, new ScenarioRunOptions
        {
            StopAt = 12f, Configure = config => config.SuppressBgm = false, Probe = p => timeline ??= p.Fake.Timeline,
        });
        Assert.That(run.Passed, run.ToString);
        var tracks = timeline!.Rows.Where(row => row["kind"] == "bgm").Select(row => (row["id"], UmadPlayed.Time(row))).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(tracks.Select(track => track.Item1), Is.EqualTo(new[] { "907", "926", "1", "907" }));
            Assert.That(tracks.Skip(1).Select(track => track.Item2), Is.EqualTo(new[] { 0f, 7.49f, 10.53f }).Within(0.05f));
        });
    }

    // ---- what kills: his sword

    [Test]
    public void ARedSwordKillsWhoeverSoaksTheInnerHalfOfATower()
        => From(DsrP7DragonKingPart.FirstAkhMorn, RegenHealer, o => o.AkhMornFlames = true)
            .TeleportAt(AkhMorn(5f), to: new(-6f, -3.4f)).ShouldKill(ActionId.FlamesOfAscalon, RegenHealer);

    // It leaves whoever's invulnerability it meets with a Damage Down, and the run failed.
    [Test]
    public void ASwordCostsAnInvulnerableTankADamageDown([Values] bool flames)
    {
        var at = AkhMorn(6.78f);
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = at + 1.5f,
            WriteArtifactsOnFailure = false,
            Overrides = o => (((DsrP7DragonKingStateOverrides)o).StartFrom, ((DsrP7DragonKingStateOverrides)o).AkhMornFlames) = (DsrP7DragonKingPart.FirstAkhMorn, flames),
            Probe = p =>
            {
                if (p.Crossed(at - 1f)) PressNow(p.World, [Holmgang]);
                if (p.Crossed(at + 1f)) Assert.That(p.Member(MainTank)!.HasStatus(StatusId.DamageDown), Is.True);
            },
            Takeovers = [new Takeover(at - 1.5f, new(0f, flames ? 7f : 9f))],
        });

        Assert.That((run.Deaths.Count, run.MechanicFailures.Count), Is.EqualTo((0, 1)), run.ToString);
    }

    [Test]
    public void ABlueSwordKillsWhoeverSoaksTheOuterHalf()
        => From(DsrP7DragonKingPart.FirstAkhMorn, CasterDps, o => o.AkhMornFlames = false)
            .TeleportAt(AkhMorn(5f), to: new(7.8f, -4.5f)).ShouldKill(ActionId.IceOfAscalon, CasterDps);

    [Test]
    public void ABlueSwordKillsWhoeverKeepsFarFromAGigaflare()
        => From(DsrP7DragonKingPart.FirstGigaflare, CasterDps, o => (o.GigaflareFlames, o.GigaflareFirst) = (false, DsrP7Corner.Rear))
            .TeleportAt(Gigaflare(5f), to: new(0f, 10f)).ShouldKill(ActionId.IceOfAscalon, CasterDps).ShouldKillNoOneElse();

    // ---- an exaflare

    [Test]
    public void AnInvulnerableTankLivesThroughAnExaflare([Values] bool itsFirstBlast)
    {
        var at = 4.01f + (itsFirstBlast ? 6.88f : 8.80f) - WholeStartsAt;
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = at + 1f,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((DsrP7DragonKingStateOverrides)o).ExaflareFlames = true,
            Takeovers = [new Takeover(at - 1f, null)],
            Probe = p =>
            {
                if (p.Crossed(at - 0.9f)) PressNow(p.World, [Holmgang]);
                if (!p.Crossed(at - 0.3f)) return;
                var line = StateOf(p).Exaflares[0].ExaflaresFacing(MathF.PI)[(int)DsrP7Corner.Rear].Lines[0];
                p.Member(MainTank)!.SetPosition(new Placement(itsFirstBlast ? new(0f, 0f, 8.5f) : line.Steps[0], 0f));
            },
        });

        Assert.That(run.Passed, run.ToString);
    }

    // ---- Akh Morn's towers: whoever a thin one kills leaves it thinner still, and an empty one kills the rest

    [Test]
    public void AFrontTowerLeftToTwoKillsThem()
        => From(DsrP7DragonKingPart.FirstAkhMorn, CasterDps, o => o.AkhMornFlames = true)
            .TeleportAt(AkhMorn(5f), to: new(0f, -13f))
            .ShouldKill(P7ActionId.AkhMornsEdgeTower[DsrP7Corner.FrontRight], ShieldHealer, MeleeDpsB);

    [Test]
    public void LeavingAFrontTowerEarlyKillsTheOtherTwo()
        => From(DsrP7DragonKingPart.FirstAkhMorn, PhysRangedDps, o => o.AkhMornFlames = true)
            .TeleportAt(AkhMorn(9.4f), to: new(0f, -13f)).ShouldKill(P7ActionId.AkhMornsEdgeFront, RegenHealer, MeleeDpsA);

    [Test]
    public void TheRearTowerKillsATankAlone()
        => From(DsrP7DragonKingPart.FirstAkhMorn, OffTank, o => o.AkhMornFlames = true)
            .TeleportAt(AkhMorn(5f), to: new(0f, -13f)).ShouldKill(P7ActionId.AkhMornsEdgeTower[DsrP7Corner.Rear], MainTank);

    // The off tank is out of it for its first hit.
    [Test]
    public void AnInvulnerableTankHoldsTheRearTowerAlone()
    {
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = AkhMorn(8f),
            WriteArtifactsOnFailure = false,
            Overrides = o => (((DsrP7DragonKingStateOverrides)o).StartFrom, ((DsrP7DragonKingStateOverrides)o).AkhMornFlames) = (DsrP7DragonKingPart.FirstAkhMorn, true),
            Probe = p => { if (p.Crossed(AkhMorn(5.5f))) PressNow(p.World, [Holmgang]); },
            Takeovers = [new Takeover(AkhMorn(5f), new(0f, 9f)), new Takeover(AkhMorn(6.3f), new(0f, -13f), Bot: OffTank)],
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void AnEmptyTowerKillsEveryone()
        => From(DsrP7DragonKingPart.FirstAkhMorn, OffTank, o => o.AkhMornFlames = true)
            .TeleportAt(AkhMorn(5f), to: new(0f, -13f))
            .MoveBotAt(AkhMorn(6.3f), MainTank, to: new(2f, -13f))
            .ShouldKill(P7ActionId.AkhMornsEdgeEmpty, [.. PerRole.All]);

    // ---- Gigaflare

    // The first blast lands behind him, 14 y north as he faces south.
    [Test]
    public void AGigaflareKillsWithin19Yalms()
        => From(DsrP7DragonKingPart.FirstGigaflare, CasterDps, o => (o.GigaflareFlames, o.GigaflareFirst) = (true, DsrP7Corner.Rear))
            .TeleportAt(Gigaflare(5f), to: new(10f, 0f)).ShouldKill(P7ActionId.GigaflaresEdgeBlasts[0], CasterDps).ShouldKillNoOneElse();

    // 20 y from the first blast, which hurts more than it does across him and no worse.
    [Test]
    public void AHumanNearerAGigaflareThanAcrossHimNeedsNoMitigation([Values(MainTank, RegenHealer, CasterDps)] PartyRole seat)
    {
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = seat,
            StopAt = Gigaflare(10.5f),
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = true,
            Overrides = o =>
            {
                var overrides = (DsrP7DragonKingStateOverrides)o;
                (overrides.StartFrom, overrides.GigaflareFlames, overrides.GigaflareFirst) = (DsrP7DragonKingPart.FirstGigaflare, true, DsrP7Corner.Rear);
            },
            Takeovers = [new Takeover(Gigaflare(5f), new(10.5f, 3f))],
        });

        Assert.That(run.Passed, run.ToString);
    }

    // ---- Trinity

    [Test]
    public void ABaiterWhoStaysUnderHimDiesToTheNextOne()
        => Negative<DsrP7DragonKingScenario>(MeleeDpsA).TeleportAt(22.9f - WholeStartsAt, to: new(0f, 0.2f))
            .ShouldKill(P7ActionId.TrinityNearest, MeleeDpsA).ShouldKillNoOneElse();

    [Test]
    public void ABaiterWhoStandsByATankDiesToItsHit()
        => Negative<DsrP7DragonKingScenario>(MeleeDpsA).TeleportAt(22.9f - WholeStartsAt, to: new(1f, -10.2f))
            .ShouldKill(P7ActionId.TrinityDark, MeleeDpsA).ShouldKillNoOneElse();

    // The human whose turn it is stays behind him, so the hit falls in the party: on the melee whose turn is next, for one.
    // The first in the round it missed goes under him instead.
    [Test]
    public void ABaiterWhoHoldsTheVulnerabilityAlreadyIsStoodInFor()
    {
        List<PartyRole> before = [], after = [];
        IReadOnlyList<string> chat = [];
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsA,
            StopAt = 25f - WholeStartsAt,
            WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(17f - WholeStartsAt, new(-3f, 8f))],
            Probe = p =>
            {
                if (p.Crossed(19.8f - WholeStartsAt)) before = Hit(p);
                if (p.Crossed(23.8f - WholeStartsAt)) (after, chat) = (Hit(p), p.Chat.ToList());
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(before, Does.Contain(MeleeDpsB));
            Assert.That(after.Except(before), Is.EqualTo(new[] { PhysRangedDps }));
            Assert.That(chat.Count(line => line.Contains("This Trinity was")), Is.EqualTo(1));
        });

        static List<PartyRole> Hit(ScenarioProbe p) => [.. PerRole.All.Where(seat => p.Member(seat)!.HasStatus(StatusId.PhysicalVulnerabilityUp))];
    }

    // The run's messages name whose turn it was when somebody else takes it.
    [Test]
    public void ADeathToASkippedBaitNamesWhoSkippedIt()
    {
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, 3, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsB,
            WriteArtifactsOnFailure = false,
            Takeovers = [new Takeover(17f - WholeStartsAt, new(-3f, 8f))],
            Probe = p =>
            {
                if (p.Crossed(22f - WholeStartsAt)) p.Member(PhysRangedDps)!.AddStatus(StatusId.PhysicalVulnerabilityUp, 60f);
                if (p.Crossed(23.2f - WholeStartsAt)) p.Member(PhysRangedDps)!.SetPosition(new Placement(new Vector3(0f, 0f, 0.1f), 0f));
            },
        });

        var death = run.Deaths.First(death => death.ActionId == P7ActionId.TrinityNearest);
        Assert.That(death.Cause, Does.Contain("this one was M2's"));
    }

    // At once, and not of a turn passed on by someone who is down.
    [TestCase(false)]
    [TestCase(true)]
    public void ABaitTakenOutOfTurnIsToldAtOnce(bool takenOutOfTurn)
    {
        IReadOnlyList<string> chat = [];
        ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, 3, new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsB,
            WriteArtifactsOnFailure = false,
            Takeovers = takenOutOfTurn ? [new Takeover(17f - WholeStartsAt, new(-3f, 8f))] : [],
            Probe = p =>
            {
                if (!takenOutOfTurn && p.Crossed(20f - WholeStartsAt)) p.Member(MeleeDpsB)!.Die(SimCharacterDeathExtensions.Environment, "test");
                if (p.Crossed(23.6f - WholeStartsAt)) chat = p.Chat.ToList();
            },
        });

        Assert.That(chat.Where(line => line.Contains("This Trinity was")), takenOutOfTurn ? Has.One.Contains("M2's to take") : Is.Empty);
    }

    // Neither tank passes him over: the human needs a cooldown on its fifth hit and has none, the bot lives until its sixth.
    [Test]
    public void AnOffTankWhoNeverProvokesCostsBothTanks()
    {
        var (run, _) = DsrP7DragonKingHuman.Play(new DsrP7HumanPlay(OffTank, 0f, Provokes: false), 5);

        Assert.That(run.Deaths.Take(2).Select(death => (death.Role, death.ActionId)), Is.EqualTo(new (PartyRole, uint?)[]
            { (OffTank, P7ActionId.TrinityLight), (MainTank, P7ActionId.TrinityDark) }), run.ToString);
        Assert.That(run.Deaths.Take(2).Select(death => death.Time + WholeStartsAt), Is.EqualTo(new[] { 77.25f, 81.29f }).Within(0.4f));
    }

    [TestCase(3, false, true)]
    [TestCase(4, false, false)]
    [TestCase(4, true, true)]
    [TestCase(5, true, false)]
    [TestCase(4, false, true, JobId.WhiteMage)]
    [TestCase(5, false, false, JobId.WhiteMage)]
    public void AHumanTankNeedsMitigationOnFourStacksAndDiesOnFive(int stacks, bool mitigates, bool lives, JobId? job = null)
    {
        const float hitsAt = 43.70f;
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = hitsAt + 1f - StartOf(DsrP7DragonKingPart.FirstAkhMorn),
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = true,
            Overrides = o => ((DsrP7DragonKingStateOverrides)o).StartFrom = DsrP7DragonKingPart.FirstAkhMorn,
            Probe = p =>
            {
                if (!p.Crossed(hitsAt - 2f - StartOf(DsrP7DragonKingPart.FirstAkhMorn))) return;
                if (job is { } other) p.Fake.BattleCharas.Player.ClassJob = (byte)other;
                p.Member(MainTank)!.AddStatus(P7StatusId.LightResistanceDown, 37f, statusParam: (ushort)stacks);
                if (mitigates) PressNow(p.World, [Rampart]);
            },
            Takeovers = [new Takeover(hitsAt - 2f - StartOf(DsrP7DragonKingPart.FirstAkhMorn), null)],
        });

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(lives ? [] : new[] { MainTank }), run.ToString);
    }

    // A main tank out of the fight: the next seat alive takes the hit he would have.
    [Test]
    public void TheEnmityListPassesOverTheDead()
    {
        var enmity = new List<(PartyRole?, PartyRole?)>();
        ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), 0, 3, new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            GodMode = false,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Crossed(2f - WholeStartsAt)) p.Member(MainTank)!.Die(SimCharacterDeathExtensions.Environment, "test");
                if (p.Crossed(2.5f - WholeStartsAt))
                {
                    var list = StateOf(p).Enmity!;
                    enmity.Add(((list.First as ISimPartyMember)?.Role, (list.Second as ISimPartyMember)?.Role));
                }
            },
        });
        Assert.That(enmity, Is.EqualTo(new (PartyRole?, PartyRole?)[] { (OffTank, RegenHealer) }));
    }
}
