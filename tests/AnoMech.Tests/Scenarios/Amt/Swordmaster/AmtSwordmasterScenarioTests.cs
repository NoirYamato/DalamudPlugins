using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amt.Swordmaster;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amt.Swordmaster.AmtSwordmasterConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins every roll a mistake below stands by.
public class AmtSwordmasterScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AmtSwordmasterStateOverrides o)
    {
        (o.FirstHeavenIsNear, o.FirstHeavenIsShared) = (true, false);
        Deal(o.FirstMarks, AmtMark.First, AmtMark.Second, AmtMark.Prey, AmtMark.Unmarked);
        (o.SecondHeavenIsNear, o.SecondHeavenIsShared) = (false, true);
        Deal(o.SecondMarks, AmtMark.Prey, AmtMark.Unmarked, AmtMark.First, AmtMark.Second);
        (o.ThirdHeavenIsNear, o.ThirdHeavenIsShared) = (true, true);
        Deal(o.ThirdMarks, AmtMark.Second, AmtMark.First, AmtMark.Prey, AmtMark.Unmarked);
        Deal(o.FirstHole, AmtSide.North, AmtSide.South, AmtSide.North, AmtSide.South);
        Deal(o.FirstTask, AmtFirstTask.Line, AmtFirstTask.Line, AmtFirstTask.Portent, AmtFirstTask.Portent);
        (o.FirstEcho, o.LastWounds) = (AmtEcho.Orbit, AmtSide.East);
        Deal(o.SecondHoles, AmtAxis.NorthAndSouth, AmtAxis.EastAndWest, AmtAxis.NorthAndSouth, AmtAxis.EastAndWest);
        Deal(o.SecondLine, AmtSide.East, AmtSide.North, AmtSide.West, AmtSide.South);
        o.SecondCones = o.ThirdCones = o.LastCones = AmtAxis.NorthAndSouth;
        Deal(o.ThirdHoles, AmtCorner.NorthWest, AmtCorner.SouthWest, AmtCorner.NorthEast, AmtCorner.SouthEast);
        Deal(o.KeptHole, AmtSide.North, AmtSide.West, AmtSide.East, AmtSide.South);
        o.SmallWaves = o.LargeWaves = AmtWave.All;
        (o.PlummetAt, o.RocksRunNorthWestToSouthEast, o.Bonds) = (AmtCorner.NorthWest, true, AmtBonds.TankWithHealer);
        Deal(o.LastHole, AmtSide.North, AmtSide.West, AmtSide.East, AmtSide.South);
        (o.FirstMawAt, o.SecondMawAt) = (RegenHealer, PhysRangedDps);
    }

    private static void Deal<T>(PerRoleSetting<T> seats, T tank, T healer, T melee, T ranged) where T : struct =>
        (seats[MainTank], seats[RegenHealer], seats[MeleeDpsA], seats[PhysRangedDps]) = (tank, healer, melee, ranged);

    // ---- the timeline

    private static float[] Times(int count, params float[] at) => [.. at.SelectMany(time => Enumerable.Repeat(time, count))];

    private static readonly (string What, uint[] Actions, bool Bar, float[] At)[] Casts =
    [
        ("Steelsbreath Release", [ActionId.SteelsbreathRelease], true, [9.80f, 296.24f]),
        ("Steelsbreath Release with the lava", [ActionId.SteelsbreathReleaseWithLava], true, [115.87f, 220.15f]),
        ("Near or Far from Heaven", [ActionId.NearAlone, ActionId.FarAlone, ActionId.NearShared, ActionId.FarShared], true, [21.96f, 76.78f, 151.80f]),
        ("his jump", [ActionId.JumpNearAlone, ActionId.JumpFarAlone, ActionId.JumpNearShared, ActionId.JumpFarShared], false, [27.20f, 82.02f, 157.10f]),
        ("the areas after it", [ActionId.HeavensCircle, ActionId.HeavensRing], false, [27.24f, 29.28f, 82.06f, 84.10f, 157.16f, 159.30f]),
        ("Malefic Quartering", [ActionId.MaleficQuartering], true, [31.33f, 124.01f, 162.25f, 256.63f, 320.17f]),
        ("a side shut", [.. AmtSideExtensions.All.Select(side => ActionId.FirstMaleficInfluence + (uint)side)], false,
            [.. Times(4, 35.28f, 36.31f, 37.33f), .. Times(2, 51.96f),
                .. Times(4, 127.97f, 129.0f, 166.22f, 167.24f, 197.11f, 205.86f, 260.59f, 261.62f, 262.61f, 324.16f, 325.18f, 326.16f, 327.19f)]),
        ("he dashes to the middle", [ActionId.Dash], false, [36.46f, 68.33f, 93.80f, 130.16f, 167.37f, 200.28f, 263.79f, 318.80f]),
        ("Shifting Horizon", [ActionId.ShiftingHorizon], true, [37.85f]),
        ("Steel Horizon", [ActionId.SteelHorizon], true, [131.41f]),
        ("Cardinal Horizons", [ActionId.CardinalHorizons], true, [168.76f, 265.10f]),
        ("Lash of Light", [ActionId.LashOfLight], true, Times(2, 37.85f, 131.41f, 133.44f, 168.76f, 170.77f, 265.10f, 267.10f)),
        ("Malefic Portent", [ActionId.MaleficPortentBar], true, [44.99f, 190.15f]),
        ("its hits", [ActionId.MaleficPortent], false, [.. Times(2, 51.96f), .. Times(4, 197.11f)]),
        ("Unyielding Will", [ActionId.UnyieldingWill], true, [.. Times(2, 45.35f), .. Times(4, 141.0f)]),
        ("a line's first leg", [ActionId.UnyieldingWillFirstLeg], false, [.. Times(2, 53.46f), .. Times(4, 149.02f)]),
        ("Echoing Orbit or Eight", [ActionId.EchoingOrbitBar, ActionId.EchoingEightBar], true, [59.19f, 243.43f]),
        ("Echoing Hush", [ActionId.EchoingHush], true, Times(4, 63.25f, 247.49f)),
        ("the rings", [ActionId.EchoingOrbit], true, Times(4, 67.31f)),
        ("the stars", [ActionId.EchoingEight], true, Times(8, 94.32f, 251.55f)),
        ("Waiting Wounds", [ActionId.WaitingWoundsBar], true, [69.67f]),
        ("the wounds", [ActionId.WaitingWounds], true, Times(3, 69.67f, 70.69f, 71.67f)),
        ("Silent Eight", [ActionId.SilentEight], true, [85.14f]),
        ("Silent Heat", [ActionId.SilentHeat], true, [140.56f]),
        ("Resounding Silence", [ActionId.ResoundingSilence], false, Times(4, 94.23f, 149.66f)),
        ("Maw of the Wolf", [ActionId.MawOfTheWolfBar], true, [95.37f, 175.47f]),
        ("its bite", [ActionId.MawOfTheWolf], true, [95.37f, 175.47f]),
        ("Fangs of the Underworld", [ActionId.FangsBar], true, [103.61f, 207.81f, 304.43f]),
        ("their lines", [ActionId.Fangs], false, [108.56f, 109.61f, 110.70f, 212.85f, 213.92f, 215.0f, 309.50f, 310.50f, 311.60f]),
        ("the swings between them", [ActionId.FangsSwing], false, [109.59f, 110.67f, 213.89f, 214.97f, 310.47f, 311.57f]),
        ("Will of the Underworld down the cubbies", [ActionId.WillOfTheUnderworldLong], true, Times(4, 140.93f)),
        ("Will of the Underworld", [ActionId.WillOfTheUnderworld], true, Times(4, 178.26f, 183.82f, 189.39f, 194.96f)),
        ("the large Will of the Underworld", [ActionId.LargeWillOfTheUnderworld], true, Times(4, 274.60f, 280.17f, 285.74f, 291.27f)),
        ("Malefic Alignment", [ActionId.MaleficAlignmentBar], true, [201.64f]),
        ("its four cones", [ActionId.MaleficAlignment], true, Times(4, 201.64f)),
        ("the largest rock", [ActionId.Plummet], true, [226.19f]),
        ("the small rocks", [ActionId.SmallPlummet], true, Times(4, 226.19f, 230.24f)),
        ("the large rocks", [ActionId.LargePlummet], true, Times(3, 227.21f, 231.26f)),
        ("the rocks that stay", [ActionId.FallingRock], true, Times(2, 235.18f)),
        ("Steelsbreath Bonds", [ActionId.SteelsbreathBonds], false, [237.80f]),
    ];

    private static void OrbitFirst(AmtSwordmasterStateOverrides o) => o.FirstEcho = AmtEcho.Orbit;

    [Test]
    public void EveryCastComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), OrbitFirst);

        Assert.Multiple(() =>
        {
            foreach (var (what, actions, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", actions), Is.EqualTo(at).Within(0.07f), what);
        });
    }

    // With Echoing Eight first, its stars go off as the rings would have.
    [Test]
    public void TheFirstEchoCanBeAnEight()
    {
        var starts = AmtSwordmasterParts.FightClock(AmtSwordmasterPart.Echoes);
        var run = Play(AmtSwordmasterPart.Echoes, Random.Shared.Next(), o => o.FirstEcho = AmtEcho.Eight, stopAt: 72f - starts);

        Assert.That(Times(run, "cast", ActionId.EchoingEightBar), Is.EqualTo(new[] { 59.19f - starts }).Within(0.05f));
        Assert.That(Times(run, "cast", ActionId.EchoingEight), Is.EqualTo(Times(8, 67.31f - starts)).Within(0.05f));
        Assert.That(Times(run, "cast", ActionId.EchoingOrbitBar, ActionId.EchoingOrbit), Is.Empty);
    }

    // What everybody or somebody always takes, as it shows on them.
    private static readonly (string What, uint[] Actions, float[] At)[] Hits =
    [
        ("Steelsbreath Release", [ActionId.SteelsbreathRelease, ActionId.SteelsbreathReleaseWithLava], [15.87f, 121.93f, 226.21f, 302.37f]),
        ("his jump", [ActionId.JumpNearAlone, ActionId.JumpFarAlone, ActionId.JumpNearShared, ActionId.JumpFarShared], [28.72f, 83.54f, 158.62f]),
        ("the circle", [ActionId.HeavensCircle], [27.73f, 84.59f, 157.65f]),
        ("Malefic Portent", [ActionId.MaleficPortent], [52.14f, 197.29f]),
        ("a line's last leg", [ActionId.UnyieldingWillLastLeg], [54.08f, 149.62f]),
        ("Resounding Silence", [ActionId.ResoundingSilence], [94.72f, 150.15f]),
        ("Fangs of the Underworld", [ActionId.Fangs], [108.92f, 109.97f, 111.06f, 213.21f, 214.28f, 215.36f, 309.86f, 310.86f, 311.96f]),
        ("Will of the Underworld down the cubbies", [ActionId.WillOfTheUnderworldLong], [149.40f]),
        ("Will of the Underworld", [ActionId.WillOfTheUnderworld], [182.71f, 188.28f, 193.85f, 199.42f]),
        ("Malefic Alignment", [ActionId.MaleficAlignment], [205.81f]),
        ("the large Will of the Underworld", [ActionId.LargeWillOfTheUnderworld], [279.57f, 285.16f, 290.70f, 296.25f]),
    ];

    [Test]
    public void EveryHitShowsAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (what, actions, at) in Hits)
                Assert.That(Together(Times(run, "impact", actions)), Is.EqualTo(at).Within(0.12f), what);
        });
    }

    // Each player's shut sides over the fight, as E, W, S and N.
    [Test]
    public void EachSideShutsAtItsTime()
    {
        var shown = All.ToDictionary(role => role, _ => new List<(float At, string Shut)>());
        Play(null, Random.Shared.Next(), Rolled, probe: p =>
        {
            foreach (var role in All)
            {
                var sides = AmtSides.Of(p.Member(role)!);
                var now = string.Concat(AmtSideExtensions.All.Where(sides.Shuts).Select(side => $"{side}"[0]));
                if (now != (shown[role].Count == 0 ? "" : shown[role][^1].Shut)) shown[role].Add((p.Time, now));
            }
        });

        float[] at =
        [
            35.77f, 36.80f, 37.82f, 52.45f, 55.77f, 128.46f, 129.49f, 150.44f, 166.71f, 167.73f, 197.60f, 206.35f, 208.82f,
            261.08f, 262.11f, 263.10f, 299.08f, 324.65f, 325.67f, 326.65f, 327.68f,
        ];
        (PartyRole Role, string Shut)[] all =
        [
            (MainTank, "E EW EWS - ... E EW ... E ES EWS EWSN ... E EW EWS ... E EW EWS EWSN"),
            (RegenHealer, "E EW EWN - ... S SN ... E EN ESN EWSN ... E ES ESN ... E EW EWS EWSN"),
            (MeleeDpsA, "E EW EWS EWSN ... E EW ... W WS WSN EWSN ... W WS WSN ... E EW EWS EWSN"),
            (PhysRangedDps, "E EW EWN EWSN ... S SN ... W WN EWN EWSN ... E EW EWN ... E EW EWS EWSN"),
        ];
        Assert.Multiple(() =>
        {
            foreach (var (role, shut) in all)
            {
                var steps = shut.Split(' ').Select(step => step == "..." ? "" : step).Zip(at).Where(step => step.First != "-").ToList();
                Assert.That(shown[role].Select(step => step.Shut), Is.EqualTo(steps.Select(step => step.First)), $"{role}");
                Assert.That(shown[role].Select(step => step.At), Is.EqualTo(steps.Select(step => step.Second)).Within(0.05f), $"{role}");
            }
        });
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.Bind, 52.0f, 3f, 2),
        (StatusId.Bind, 147.55f, 3f, 4),
        (StatusId.PhysicalVulnerabilityUp, 27.20f, 2.96f, 1),
        (StatusId.PhysicalVulnerabilityUp, 27.24f, 1.96f, 3),
        (StatusId.PhysicalVulnerabilityUp, 82.02f, 2.96f, 2),
        (StatusId.PhysicalVulnerabilityUp, 84.10f, 1.96f, 2),
        (StatusId.PhysicalVulnerabilityUp, 94.23f, 2.96f, 4),
        (StatusId.PhysicalVulnerabilityUp, 149.66f, 2.96f, 4),
        (StatusId.PhysicalVulnerabilityUp, 157.10f, 2.96f, 2),
        (StatusId.PhysicalVulnerabilityUp, 157.16f, 1.96f, 2),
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
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.035f && MathF.Abs(Lasts(r) - lasts) < 0.2f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at}");
            }
            Assert.That(gains.Count(r => Statuses.Any(one => r["id"] == $"{one.Status}")), Is.EqualTo(Statuses.Sum(one => one.Holders)), "and no other");
            Assert.That(gains.Where(r => r["id"] is "3077" or "3078" or "2911"), Is.Empty);
        });
    }

    private static readonly (string What, uint Marker, float[] At)[] Markers =
    [
        ("the first and the second", LockonId.First, [21.87f, 76.74f, 151.71f]),
        ("", LockonId.Second, [21.87f, 76.74f, 151.71f]),
        ("the Prey", LockonId.Prey, [21.87f, 76.74f, 151.71f]),
        ("Silent Eight and Silent Heat", LockonId.Silence, Times(4, 89.13f, 144.62f)),
        ("his fangs", LockonId.Fangs, [103.52f, 207.74f, 304.31f]),
        ("the bonds", LockonId.Bonds, Times(4, 237.80f)),
        ("a hit from an open side", LockonId.GoodSide, [.. Times(2, 52.15f, 54.09f), .. Times(4, 149.52f, 182.79f, 188.33f, 193.87f, 197.29f, 199.43f, 205.84f, 279.61f, 285.19f, 290.80f, 296.38f)]),
        ("a hit from a shut one", LockonId.BadSide, []),
    ];

    [Test]
    public void EveryMarkerComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (what, marker, at) in Markers)
                Assert.That(Marked(run, marker), Is.EqualTo(at).Within(0.2f), what);
        });
    }

    private static readonly (string What, ushort Tether, float[] At)[] Tethers =
    [
        ("the first Portents", TetherId.Portent(AmtSide.North), [44.90f, 190.06f]),
        ("", TetherId.Portent(AmtSide.South), [44.90f, 190.06f]),
        ("the second Portents alone", TetherId.Portent(AmtSide.East), [190.06f]),
        ("", TetherId.Portent(AmtSide.West), [190.06f]),
        ("a line to its joint", TetherId.UnyieldingWill, [.. Times(2, 45.26f), .. Times(4, 140.91f)]),
        ("the bonds", TetherId.Bonds, Times(2, 241.81f)),
    ];

    // A Portent that is taken over is a tether of its taker's.
    [Test]
    public void EveryTetherComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var given = run.Rows.Where(r => r["kind"] is "ac" or "ac_self" or "ac_target" && r["id"] == "0x23").ToList();

        Assert.Multiple(() =>
        {
            foreach (var (what, tether, at) in Tethers)
            {
                var starts = given.Where(r => Tether(r) == tether && (tether != TetherId.UnyieldingWill || Bound(run, r) is null)).Select(Time).Order().ToList();
                if (tether is 357 or 360) Assert.That(starts.RemoveAll(time => time is > 45f and < 51f), Is.EqualTo(1), "it is taken once");
                Assert.That(starts, Is.EqualTo(at).Within(0.07f), what);
            }
        });
    }

    private static ushort Tether(Dictionary<string, string> row) => Convert.ToUInt16(row["p"].Split(',')[1], 16);

    private static PartyRole? Bound(Played run, Dictionary<string, string> row) =>
        run.Seats.TryGetValue($"{Convert.ToUInt64(row["p"].Split(',')[2], 16):X8}", out var role) ? role : null;

    // From the joint to its player, who first is off its lane, then on it and then off it again.
    [Test]
    public void ALineShowsWhetherItWillTurn()
    {
        var run = Play(AmtSwordmasterPart.Pull, Random.Shared.Next(), Rolled, MainTank, [new Takeover(45f, null)], 56f, p =>
        {
            var lane = State(p).FirstLineOn(MainTank)!.Lane;
            foreach (var (at, off) in ((float, float)[])[(45.1f, 4f), (47f, 1.5f), (48.5f, 1.9f)])
                if (p.Crossed(at)) Stand(p, MainTank, new(5f, lane - MathF.Sign(lane) * off));
        }, passes: false, godMode: true);
        var toTheTank = run.Rows.Where(r => r["id"] == "0x23" && Tether(r) == TetherId.UnyieldingWill && Bound(run, r) == MainTank).ToList();
        var gone = run.Rows.Where(r => r["id"] == "0x2F" && r["actor"] == toTheTank[0]["actor"]).ToList();

        Assert.That(toTheTank.Select(Time), Is.EqualTo(new[] { 45.57f, 48.57f }).Within(0.07f));
        Assert.That(gone.Select(Time), Is.EqualTo(new[] { 47.07f, 53.77f }).Within(0.07f));
        Assert.That(Times(run, "ability", ActionId.UnyieldingWillLastLeg), Has.Count.EqualTo(2));
    }

    // As with every other line, for as long as the fight goes on.
    [Test]
    public void TheLastQuarteringsSidesNeverOpen()
    {
        var starts = AmtSwordmasterParts.FightClock(AmtSwordmasterPart.LargeSwords);
        var run = Play(AmtSwordmasterPart.LargeSwords, Random.Shared.Next());
        var shut = run.Rows.Where(r => r["kind"] == "status_gain" && run.Seats.ContainsKey(r["actor"]) && Time(r) > 320f - starts && int.Parse(r["id"]) is >= 4773 and <= 4787).ToList();

        Assert.That(shut.Select(Lasts), Is.EqualTo(Times(4, 600f, 598.98f, 598f, 596.97f)).Within(0.2f));
    }

    [Test]
    public void TheLavaTheHeatAndTheRocksComeAndGo()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var beats = run.Rows.Where(r => r["actor_name"] == $"EObj{EObjId.Lava}" && r["kind"] == "ac").ToList();
        List<float> BurnsOut(uint eObjId) => run.Rows.Where(r => r["actor_name"] == $"EObj{eObjId}" && r["id"] == "0x6A" && r["p"] == "0x7").Select(Time).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(run.Rows.Where(r => r["kind"] == "eobj_spawn" && r["id"] == $"{EObjId.Lava}").Select(Time), Is.EqualTo(new[] { 0f }).Within(0.05f));
            Assert.That(beats.Select(r => r["p"]), Is.EqualTo(new[] { "0x1,0x2", "0x4,0x8" }));
            Assert.That(beats.Select(Time), Is.EqualTo(new[] { 120.9f, 225.2f }).Within(0.05f));
            Assert.That(run.Rows.Where(r => r["kind"] == "eobj_spawn" && r["id"] == $"{EObjId.SilentHeat}").Select(Time), Is.EqualTo(Times(4, 149.66f)).Within(0.05f));
            Assert.That(run.Rows.Where(r => r["kind"] == "eobj_spawn" && r["id"] == $"{EObjId.FireUnderARock}").Select(Time), Is.EqualTo(Times(2, 238.16f)).Within(0.05f));
            Assert.That(BurnsOut(EObjId.SilentHeat), Is.EqualTo(Times(4, 195.1f)).Within(0.05f));
            Assert.That(BurnsOut(EObjId.FireUnderARock), Is.EqualTo(Times(2, 296.27f)).Within(0.1f));
        });
    }

    // A beat sent as an object spawns is lost on the client, so what burns by a later start is spawned burning.
    [TestCase(AmtSwordmasterPart.Pull, 19.1f, 120.9f)]
    [TestCase(AmtSwordmasterPart.Echoes, null, 120.9f)]
    [TestCase(AmtSwordmasterPart.Lava, null, 120.9f)]
    [TestCase(AmtSwordmasterPart.ThirdQuartering, null, null)]
    [TestCase(AmtSwordmasterPart.Plummets, null, null)]
    public void TheEdgeAndTheLavaBurnFromTheirTimeOn(AmtSwordmasterPart part, float? edgeFlaresUp, float? lavaFlaresUp)
    {
        var starts = AmtSwordmasterParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            Burns(EObjId.BurningEdge, edgeFlaresUp, null);
            Burns(EObjId.Lava, lavaFlaresUp, 225.2f);
            Assert.That(run.Rows.Where(r => r["kind"] == "map_effect"), Is.Empty, "the duty's slots are all in another room");
        });

        void Burns(uint eObjId, float? flaresUp, float? goesOut)
        {
            var spawn = run.Rows.Single(r => r["kind"] == "eobj_spawn" && r["id"] == $"{eObjId}");
            Assert.That(Time(spawn), Is.Zero.Within(0.05f));
            Assert.That(spawn["detail"], Does.Contain($"timeline_state={(flaresUp is null ? 1 : 4)} "));
            var beats = run.Rows.Where(r => r["actor_name"] == $"EObj{eObjId}" && r["kind"] == "ac").ToList();
            Assert.That(beats.Select(r => r["p"]), Is.EqualTo(new[] { flaresUp is null ? null : "0x1,0x2", goesOut is null ? null : "0x4,0x8" }.OfType<string>()));
            Assert.That(beats.Select(Time), Is.EqualTo(new[] { flaresUp, goesOut }.OfType<float>().Select(at => at - starts)).Within(0.05f));
        }
    }

    [Test]
    public void TheSwordsComeWellAheadOfTheirBars()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        List<float> Come(uint sword) => run.Rows.Where(r => r["kind"] == "spawn" && r["id"] == $"{sword}").Select(Time).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(Come(BNpcBaseId.SmallSword), Is.EqualTo((float[])[.. Times(4, 140.3f), .. Times(2, 173.56f, 175.46f), .. Times(4, 180.82f, 186.39f, 191.96f)]).Within(0.07f));
            Assert.That(Come(BNpcBaseId.LargeSword), Is.EqualTo((float[])[.. Times(2, 270.41f, 272.31f), .. Times(4, 277.68f, 283.25f, 288.78f)]).Within(0.07f));
        });
    }

    // The first two of a set stand where his first cones have just gone off.
    [Test]
    public void TheFirstTwoSwordsComeAlongHisFirstCones([Values] AmtAxis axis)
    {
        var run = Play(null, Random.Shared.Next(), o =>
        {
            Rolled(o);
            o.ThirdCones = o.LastCones = axis;
        });

        foreach (var sword in new[] { BNpcBaseId.SmallSword, BNpcBaseId.LargeSword })
        {
            var spawns = run.Rows.Where(r => r["kind"] == "spawn" && r["id"] == $"{sword}" && Time(r) > 160f).Take(4).ToList();
            var (across, other) = axis == AmtAxis.NorthAndSouth ? ("z", "x") : ("x", "z");
            Assert.That(Apart(spawns[0], spawns[1], across), Is.EqualTo(40f).Within(0.1f));
            Assert.That(Apart(spawns[2], spawns[3], other), Is.EqualTo(40f).Within(0.1f));
        }

        static float Apart(Dictionary<string, string> one, Dictionary<string, string> two, string along) =>
            MathF.Abs(float.Parse(one[along], CultureInfo.InvariantCulture) - float.Parse(two[along], CultureInfo.InvariantCulture));
    }

    // His cones and every large sword take some of a rock, and the last wave's second takes the rest.
    [Test]
    public void TheSwordsWearTheRocksDown()
    {
        var starts = AmtSwordmasterParts.FightClock(AmtSwordmasterPart.LargeSwords);
        var goes = new List<float>();
        var stood = 0;
        Play(AmtSwordmasterPart.LargeSwords, Random.Shared.Next(), Rolled, probe: p =>
        {
            var now = State(p).StandingRocks.Count;
            for (; stood > now; stood--) goes.Add(p.Time + starts);
            stood = now;
        });

        Assert.That(goes, Is.EqualTo(Times(2, 296.27f)).Within(0.1f));
    }

    // Whoever the lines go at, not himself, is what his sign names.
    [Test]
    public void TheFangsSignNamesTheHealer()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var signs = run.Rows.Where(r => r["kind"] is "ac" or "ac_self" or "ac_target" && r["id"] == "0x22" && Convert.ToUInt32(r["p"].Split(',')[0], 16) == LockonId.Fangs).ToList();

        Assert.That(signs.Select(r => run.Seats.GetValueOrDefault($"{Convert.ToUInt64(r["p"].Split(',')[1], 16):X8}")), Is.EqualTo(new[] { RegenHealer, RegenHealer, RegenHealer }));
    }

    // From the joint a sword of its own runs at the player.
    [Test]
    public void AnotherSwordRunsTheLastLeg()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var first = run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{ActionId.UnyieldingWillFirstLeg}").ToList();
        var last = run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{ActionId.UnyieldingWillLastLeg}").ToList();

        Assert.That(last, Is.Not.Empty);
        foreach (var leg in last)
            Assert.That(first.Where(r => MathF.Abs(Time(r) - Time(leg)) < 1f).Select(r => r["actor"]), Has.None.EqualTo(leg["actor"]));
    }

    // A rock can be hit, and so be picked out, but it is no enemy.
    [Test]
    public void ARockCanBeTargetedButIsNoEnemy()
    {
        List<(bool, bool)> rocks = [];
        Play(AmtSwordmasterPart.Plummets, Random.Shared.Next(), Rolled, stopAt: 25f, probe: p =>
        {
            if (p.Crossed(24f)) rocks.AddRange(State(p).StandingRocks.Select(rock => (rock.Targetable, rock.SpawnConfig.IsHostile)));
        });

        Assert.That(rocks, Is.EqualTo(new[] { (true, false), (true, false) }));
    }

    // As one clear's went: which swings land hangs on the tank's being in reach alone.
    [Test]
    public void HeSwingsBetweenHisCastsAlone()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var swings = Times(run, "ability", ActionId.Attack);

        Assert.That(swings, Has.Count.GreaterThan(35));
        Assert.That(swings.Where(at => at is > 21.0f and < 36f or > 57f and < 65f or > 66f and < 112f or > 148f and < 167f or > 221f and < 227f or > 297f and < 313f or > 317f), Is.Empty);
    }

    // ---- how he moves

    [Test]
    public void HeStandsAMomentAfterThePullAndThenRuns()
    {
        var at = Watched(null, 0f, 6f, Rolled, MainTank, [new Takeover(0f, new Vector2(12f, 9f))]);

        Assert.That(at.Where(one => one.Time < 1.05f).Select(one => one.Him.Position.Flat()), Has.All.EqualTo(new Vector2(0f, -7.5f)));
        Assert.That(Vector2.Distance(at.First(one => one.Time > 1.6f).Him.Position.Flat(), new(0f, -7.5f)), Is.GreaterThan(2f));
        Assert.That(Vector2.Distance(at[^1].Him.Position.Flat(), new(12f, 9f)), Is.LessThan(7f), "he has caught up with the tank");
        Assert.That(Off(at[^1].Him, new(12f, 9f)), Is.LessThan(5f), "and faces it");
    }

    // He sets off a moment after the cast and glides there.
    [TestCase(AmtSwordmasterPart.Pull, 36.46f)]
    [TestCase(AmtSwordmasterPart.Echoes, 68.33f)]
    [TestCase(AmtSwordmasterPart.Echoes, 93.80f)]
    [TestCase(AmtSwordmasterPart.ThirdQuartering, 200.28f)]
    [TestCase(AmtSwordmasterPart.LargeSwords, 263.79f)]
    public void HeGlidesToTheMiddle(AmtSwordmasterPart part, float dash)
    {
        var starts = AmtSwordmasterParts.FightClock(part);
        var at = Watched(part, dash - starts - 0.2f, dash - starts + 1f, Rolled, MainTank, [new Takeover(dash - starts - 4f, new Vector2(0f, -11f))]);

        var from = at.Last(one => one.Time + starts < dash).Him.Position.Flat();
        Assert.That(from.Length(), Is.GreaterThan(3f), "the tank had him away from it");
        Assert.That(at.Where(one => one.Time + starts > dash + 0.75f).Select(one => one.Him.Position.Flat().Length()), Has.All.LessThan(0.05f));
        Assert.That(at.First(one => one.Time + starts > dash + 0.4f).Him.Position.Flat().Length(), Is.InRange(from.Length() * 0.2f, from.Length() * 0.8f));
    }

    // Onto whom he jumped at, and turns to nobody for a while.
    [Test]
    public void HeGlidesOntoThePreyAndKeepsHisFacing()
    {
        var at = Watched(null, 26.5f, 32f, Rolled, MainTank);
        var before = at.Last(one => one.Time < 27.2f).Him;

        Assert.That(at.Where(one => one.Time is > 27.3f and < 28.3f).Select(one => Vector2.Distance(one.Him.Position.Flat(), before.Position.Flat())), Has.All.LessThan(0.05f));
        Assert.That(Vector2.Distance(at.First(one => one.Time > 28.9f).Him.Position.Flat(), new(0f, -6.9f)), Is.LessThan(0.8f));
        Assert.That(at.Where(one => one.Time is > 28.9f and < 30.4f).Select(one => one.Him.Rotation).Distinct().Count(), Is.EqualTo(1));
        Assert.That(at.First(one => one.Time > 31.4f).OffTheTank, Is.LessThan(5f), "he faces the tank by the next bar");
    }

    [TestCase(AmtSwordmasterPart.Pull, 45.0f)]
    [TestCase(AmtSwordmasterPart.Echoes, 64.0f)]
    [TestCase(AmtSwordmasterPart.Lava, 140.6f)]
    [TestCase(AmtSwordmasterPart.ThirdQuartering, 190.2f)]
    [TestCase(AmtSwordmasterPart.Plummets, 243.5f)]
    [TestCase(AmtSwordmasterPart.LargeSwords, 296.3f)]
    public void HeFacesTheTankAsABarBegins(AmtSwordmasterPart part, float at)
    {
        var starts = AmtSwordmasterParts.FightClock(part);
        var seen = Watched(part, at - starts - 0.1f, at - starts + 0.05f, Rolled, MeleeDpsA);
        Assert.That(seen[^1].OffTheTank, Is.LessThan(20f));
    }

    // What he casts from the middle: the tank's bearing off north, as far as he turns.
    [Test]
    public void FromTheMiddleHeTurnsLittleOffNorth([Values(37.85f, 69.67f, 131.41f, 168.76f, 201.64f, 265.1f, 320.17f)] float bar, [Values(-100f, -20f, 120f)] float tank)
    {
        var part = AmtSwordmasterParts.All.Last(part => AmtSwordmasterParts.FightClock(part) < bar - 5f);
        var starts = AmtSwordmasterParts.FightClock(part);
        var at = Watched(part, bar - starts + 0.1f, bar - starts + 1.5f, Rolled, MainTank, [new Takeover(bar - starts - 0.4f, OffNorth(tank) * 8f)]);

        var faces = bar == 320.17f ? 0f : Math.Clamp(tank, -32f, 32f);
        Assert.That(at.Select(one => Off(one.Him, OffNorth(faces) * 8f)), Is.Not.Empty.And.All.LessThan(1f));

        static Vector2 OffNorth(float degrees) => new(MathF.Sin(degrees * MathF.PI / 180f), -MathF.Cos(degrees * MathF.PI / 180f));
    }

    // At whomever he turns to as his bar begins, or the tank with that one down.
    [Test]
    public void HeBitesTheWayOneOfThemStands([ValueSource(nameof(All))] PartyRole at, [Values(95.37f, 175.47f)] float bar, [Values] bool isDown)
    {
        var part = bar < 100f ? AmtSwordmasterPart.Echoes : AmtSwordmasterPart.ThirdQuartering;
        var starts = AmtSwordmasterParts.FightClock(part);
        var off = new List<float>();
        Play(part, Random.Shared.Next(), o =>
        {
            Rolled(o);
            (o.FirstMawAt, o.SecondMawAt) = (at, at);
        }, stopAt: bar - starts + 1f, probe: p =>
        {
            if (isDown && p.Crossed(bar - starts - 0.3f)) Falls(p, at);
            if (State(p).BitesToward is not { } bites || off.Count > 0) return;
            var him = State(p).Boss!.Placement();
            Assert.That(him.Rotation, Is.EqualTo(bites).Within(0.01f));
            Assert.That(p.Time, Is.EqualTo(bar - starts).Within(0.05f));
            off.Add(Off(him, p.Member(!isDown ? at : at == MainTank ? MeleeDpsA : MainTank)!.Position.Flat()));
        }, passes: !isDown, godMode: false);

        Assert.That(off, Has.Count.EqualTo(1).And.All.LessThan(6f));
    }

    private static void Falls(ScenarioProbe p, PartyRole role) => p.Member(role)!.Die(SimCharacterDeathExtensions.Environment, "the test has it down");

    private sealed record Seen(float Time, Placement Him, float OffTheTank);

    private static List<Seen> Watched(AmtSwordmasterPart? part, float from, float until, Action<AmtSwordmasterStateOverrides> set, PartyRole player, IReadOnlyList<Takeover>? takeovers = null)
    {
        var seen = new List<Seen>();
        Play(part, Random.Shared.Next(), set, player, takeovers, until, p =>
        {
            if (p.Time >= from && State(p).Boss is { } him) seen.Add(new(p.Time, him.Placement(), Off(him.Placement(), p.Member(MainTank)!.Position.Flat())));
        }, passes: takeovers is null, godMode: takeovers is not null);
        return seen;
    }

    private static float Off(Placement him, Vector2 other)
    {
        var way = other - him.Position.Flat();
        return way.Length() < 1.5f ? 0f : MathF.Abs(MathUtil.NormalizeRotation(MathF.Atan2(way.X, way.Y) - him.Rotation)) * 180f / MathF.PI;
    }

    // ---- later starts

    private static readonly AmtSwordmasterPart[] LaterParts = [.. AmtSwordmasterParts.All.Skip(1)];

    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AmtSwordmasterPart part)
    {
        var starts = AmtSwordmasterParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), OrbitFirst);

        Assert.Multiple(() =>
        {
            foreach (var (what, actions, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", actions).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.07f), what);
        });
    }

    // Some seconds in a later start stands as the whole fight does then: him, whom he is on, the party and what it carries, and what
    // lies on the floor. The tank holds none of the first lines, as he comes out of the middle after one who runs far with it.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AmtSwordmasterPart part)
    {
        var seed = Random.Shared.Next();
        const float after = 4f;
        var at = AmtSwordmasterParts.FightClock(part) + after;
        Stood? whole = null, later = null;
        Play(null, seed, TheTankHoldsNoLine, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); });
        Play(part, seed, TheTankHoldsNoLine, stopAt: after + 0.1f, probe: p => { if (p.Crossed(after)) later = Look(p); });

        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(later!.Him, whole!.Him), Is.LessThan(3f), $"him at {later.Him} for {whole.Him}");
            Assert.That(later.Target, Is.EqualTo(whole.Target));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(1.5f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
            Assert.That(later.Heat, Is.EqualTo(whole.Heat));
            Assert.That(later.Rocks, Is.EqualTo(whole.Rocks));
        });

        static void TheTankHoldsNoLine(AmtSwordmasterStateOverrides overrides) => overrides.FirstTask[MainTank] = AmtFirstTask.Portent;
    }

    private sealed record Stood(Vector2 Him, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses, int Heat, List<Vector2> Rocks);

    private static Stood Look(ScenarioProbe p)
    {
        var state = State(p);
        return new Stood(state.Boss!.Position.Flat(), (state.Boss.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => p.Member(role)!.Position.Flat()),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}")).Order().ToList(), state.Heat.Count,
            state.StandingRocks.Select(rock => rock.Position.Flat()).ToList());
    }

    internal static AmtSwordmasterState State(ScenarioProbe p) => ((AmtSwordmasterScenario)p.Game.ActiveScenario!).LastState!;

    // ---- what each attack catches: who stands in its way is struck, who stands just out of it is not

    private const bool Kills = true, LeavesADamageDown = false;

    private static readonly TestCaseData[] InTheWay =
    [
        Struck("Heavens' ring", PhysRangedDps, AmtSwordmasterPart.Pull, 28.3f, _ => new(9.5f, 0f), _ => new(6.8f, 0f), 30.2f, ActionId.HeavensRing, LeavesADamageDown),
        Struck("Heavens' ring on the Prey", MeleeDpsA, AmtSwordmasterPart.Pull, 26.9f, _ => new(0f, -12f), _ => new(0f, -6.5f), 30.2f, ActionId.HeavensRing, Kills),
        Struck("Heavens' circle on the Prey", MainTank, AmtSwordmasterPart.Echoes, 82.6f, _ => new(0f, 1f), _ => new(0f, -3f), 85f, ActionId.HeavensCircle, Kills),
        Struck("Lash of Light", PhysRangedDps, AmtSwordmasterPart.Pull, 41.0f, _ => new(8f, -6f), _ => new(6f, -8f), 42.6f, ActionId.LashOfLight, LeavesADamageDown),
        Struck("the other Lash of Light", PhysRangedDps, AmtSwordmasterPart.Lava, 134.6f, _ => new(4f, 7f), _ => new(7f, 4f), 136.2f, ActionId.LashOfLight, LeavesADamageDown),
        Struck("Echoing Hush", PhysRangedDps, AmtSwordmasterPart.Echoes, 66.2f, _ => new(6.5f, 0f), _ => new(9.5f, 0f), 67.9f, ActionId.EchoingHush, Kills),
        Struck("Echoing Orbit", PhysRangedDps, AmtSwordmasterPart.Echoes, 69.0f, _ => new(9.5f, 0f), _ => new(6.5f, 0f), 71f, ActionId.EchoingOrbit, Kills),
        Struck("the first Waiting Wounds", PhysRangedDps, AmtSwordmasterPart.Echoes, 73.6f, _ => new(9f, 0f), _ => new(11f, 0f), 75.5f, ActionId.WaitingWounds, LeavesADamageDown),
        Struck("the last Waiting Wounds", PhysRangedDps, AmtSwordmasterPart.Echoes, 75.8f, _ => new(5f, 0f), _ => new(2f, 0f), 77.3f, ActionId.WaitingWounds, LeavesADamageDown),
        Struck("the stars of Silent Eight", PhysRangedDps, AmtSwordmasterPart.Echoes, 96.0f, _ => new(6f, 0f), _ => new(0f, 0.5f), 98.2f, ActionId.EchoingEight, Kills),
        Struck("Maw of the Wolf", PhysRangedDps, AmtSwordmasterPart.Echoes, 99.5f, s => AheadOfHisBite(s, 1f), s => AheadOfHisBite(s, -1f), 101f, ActionId.MawOfTheWolf, LeavesADamageDown),
        Struck("the lava", PhysRangedDps, AmtSwordmasterPart.Lava, 122.0f, _ => new(15f, 1f), _ => new(15f, -1f), 123.4f, TheEnvironment, Kills),
        Struck("a sword down a cubby", PhysRangedDps, AmtSwordmasterPart.Lava, 148.3f, _ => new(-8f, -18f), null, 149.5f, ActionId.WillOfTheUnderworldLong, Kills),
        Struck("a small sword", PhysRangedDps, AmtSwordmasterPart.ThirdQuartering, 181.4f, _ => new(-3f, -3f), _ => new(3f, 3f), 183f, ActionId.WillOfTheUnderworld, Kills),
        Struck("a small sword over half the way", PhysRangedDps, AmtSwordmasterPart.ThirdQuartering, 181.4f, _ => new(-1f, 3f), _ => new(1f, 3f), 183f, ActionId.WillOfTheUnderworld, Kills),
        Struck("Malefic Alignment", PhysRangedDps, AmtSwordmasterPart.ThirdQuartering, 204.9f, _ => new(4f, -3f), _ => new(3f, -4f), 206.2f, ActionId.MaleficAlignment, Kills),
        Struck("a small rock", PhysRangedDps, AmtSwordmasterPart.Plummets, 228.3f, s => Rock(s, 1), s => Rock(s, 1) * 1.87f, 229.9f, ActionId.SmallPlummet, LeavesADamageDown),
        Struck("a large rock", PhysRangedDps, AmtSwordmasterPart.Plummets, 230.3f, s => Rock(s, 7), s => Rock(s, 7) + AcrossFrom(Rock(s, 7)) * 10.6f, 231.9f, ActionId.LargePlummet, LeavesADamageDown),
        Struck("the largest rock", PhysRangedDps, AmtSwordmasterPart.Plummets, 235.7f, _ => new(4f, 4f), _ => new(5.5f, 5.5f), 237.2f, ActionId.Plummet, Kills),
        Struck("the largest rock, near a tank", MainTank, AmtSwordmasterPart.Plummets, 235.7f, _ => new(-3f, -3f), _ => new(0f, 0f), 237.2f, ActionId.Plummet, Kills),
        Struck("a rock that stays", PhysRangedDps, AmtSwordmasterPart.Plummets, 237.2f, _ => new(8.3f, 5.5f), _ => new(8.9f, 5.5f), 239f, ActionId.FallingRock, LeavesADamageDown),
        Struck("the fire under it", PhysRangedDps, AmtSwordmasterPart.Plummets, 239.2f, _ => new(7.7f, 5.5f), _ => new(8.3f, 5.5f), 240f, TheEnvironment, Kills),
        Struck("a large sword, beside the rock's shadow", PhysRangedDps, AmtSwordmasterPart.LargeSwords, 278.2f, _ => new(1.4f, 7.6f), _ => new(1.4f, 7.1f), 280f, ActionId.LargeWillOfTheUnderworld, Kills),
        Struck("a large sword, ahead of the rock", PhysRangedDps, AmtSwordmasterPart.LargeSwords, 278.2f, _ => new(9.6f, 5.5f), _ => new(1.4f, 5.5f), 280f, ActionId.LargeWillOfTheUnderworld, Kills),
    ];

    private static Vector2 AheadOfHisBite(AmtSwordmasterState state, float way) =>
        state.Boss!.Position.Flat() + new Vector2(MathF.Sin(state.BitesToward!.Value), MathF.Cos(state.BitesToward.Value)) * way * 2f;

    private static Vector2 Rock(AmtSwordmasterState state, int nth) => state.Plummets[nth].Falls;

    private static Vector2 AcrossFrom(Vector2 at) => MathF.Abs(at.Y) > MathF.Abs(at.X) ? Vector2.UnitX : Vector2.UnitY;

    private static TestCaseData Struck(string name, PartyRole player, AmtSwordmasterPart part, float at, Func<AmtSwordmasterState, Vector2> inside,
        Func<AmtSwordmasterState, Vector2>? outside, float until, uint action, bool kills)
        => new TestCaseData(player, part, at, inside, outside, until, action, kills).SetArgDisplayNames(name);

    [TestCaseSource(nameof(InTheWay))]
    public void WhoStandsInItsWayIsStruck(PartyRole player, AmtSwordmasterPart part, float at, Func<AmtSwordmasterState, Vector2> inside,
        Func<AmtSwordmasterState, Vector2>? outside, float until, uint action, bool kills)
    {
        var seed = Random.Shared.Next();
        var struck = Moved(player, part, at, inside, until, seed);

        if (kills) Assert.That(struck.Deaths.Select(death => (death.Role, death.ActionId)), Is.EqualTo(new[] { (player, (uint?)action) }), $"seed {seed}");
        else TakesADamageDown(struck, action, player);

        if (outside is null) return;
        var spared = Moved(player, part, at, outside, until, seed);
        Assert.That(spared.Deaths, Is.Empty, $"just outside, seed {seed}");
        Assert.That(spared.Failures, Is.Empty, $"just outside, seed {seed}");
    }

    private static Played Moved(PartyRole player, AmtSwordmasterPart part, float at, Func<AmtSwordmasterState, Vector2> to, float until, int seed)
    {
        var starts = AmtSwordmasterParts.FightClock(part);
        return Play(part, seed, Rolled, player, [new Takeover(at - starts - 0.05f, null)], until - starts,
            p => { if (p.Crossed(at - starts)) Stand(p, player, to(State(p))); }, passes: false, godMode: false);
    }

    private static void TakesADamageDown(Played run, uint action, params PartyRole[] who)
    {
        Assert.That(run.Deaths, Is.Empty);
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]), Is.EquivalentTo(who), "who takes a Damage Down");
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AmtSwordmasterActions.DamageDownLasts).Within(0.1f));
        Assert.That(Times(run, "impact", action).Any(at => given.Any(r => MathF.Abs(Time(r) - at) < 0.1f)), Is.True, "and from what");
        Assert.That(run.Failures, Is.Not.Empty);
    }

    // ---- what each mechanic punishes, one mistake at a time

    private static NegativeRun<AmtSwordmasterScenario> Fight(PartyRole player, AmtSwordmasterPart part, Action<AmtSwordmasterStateOverrides>? tweak = null)
        => Negative<AmtSwordmasterScenario>(player).Overrides<AmtSwordmasterStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    private static Played Mistaken(PartyRole player, AmtSwordmasterPart part, float at, Vector2 to, float until) => Moved(player, part, at, _ => to, until, Random.Shared.Next());

    [Test]
    public void TheEdgeTurnsDeadlyAWhileAfterThePull()
    {
        var run = Mistaken(PhysRangedDps, AmtSwordmasterPart.Pull, 16.5f, new(0f, 21f), 21f);
        Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), Is.EqualTo(new[] { (PhysRangedDps, (uint?)TheEnvironment) }));
        Assert.That(run.Deaths[0].Time, Is.EqualTo(19.1f).Within(0.05f));
    }

    // Struck down with a Damage Down on them: whoever stands in the one sword that is the Prey's alone, who takes nothing for it,
    // and whoever is alone under two, a tank as well.
    [TestCase(PhysRangedDps, AmtSwordmasterPart.Pull, 26.9f, 0.5f, -6.9f, 29.2f, ActionId.JumpNearAlone, PhysRangedDps)]
    [TestCase(PhysRangedDps, AmtSwordmasterPart.Lava, 156.5f, 6.5f, -3.4f, 159.2f, ActionId.JumpNearShared, MeleeDpsA)]
    [TestCase(RegenHealer, AmtSwordmasterPart.Echoes, 81.5f, 6.5f, -3.4f, 83.9f, ActionId.JumpFarShared, MainTank)]
    public void ASwordTooManyOrTooFewThrowsOneOff(PartyRole player, AmtSwordmasterPart part, float at, float x, float z, float until, uint jump, PartyRole dies)
    {
        var run = Mistaken(player, part, at, new(x, z), until);
        Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), Is.EqualTo(new[] { (dies, (uint?)jump) }));
        Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").Select(r => run.Seats[r["actor"]]), Is.EqualTo(new[] { dies }));
    }

    // The tank's Portent comes from the north, the ranged has the south open. It steps in between him and whoever has it.
    [Test]
    public void APortentKillsWhoeverHasItsSideShut()
        => Fight(PhysRangedDps, AmtSwordmasterPart.Pull).FreezeAt(45.3f)
            .At(50.5f, p => Stand(p, PhysRangedDps, State(p).Boss!.Position.Flat() + new Vector2(0f, 2f)))
            .At(51f, p =>
            {
                var tether = State(p).Portents.Single(portent => portent.Line.On == MainTank).Tether;
                Stand(p, PhysRangedDps, Vector2.Lerp(State(p).Boss!.Position.Flat(), tether.A!.Position.Flat(), 0.5f));
            })
            .ShouldKill(ActionId.MaleficPortent, PhysRangedDps);

    // With the holder of a line down before the tethers come, the other line's is still its own, and goes to the one it is meant for.
    [Test]
    public void TheOtherPortentKeepsToItsLineWithOneHolderDown([Values(0, 1)] int nth)
    {
        var checks = 0;
        Play(AmtSwordmasterPart.Pull, Random.Shared.Next(), stopAt: 49.3f, probe: p =>
        {
            var state = State(p);
            if (p.Crossed(44.7f)) Falls(p, state.FirstLines[nth].On);
            if (!p.Crossed(49.2f)) return;
            checks++;
            var (line, tether) = state.Portents.Single();
            var taker = ((ISimPartyMember)tether.A!).Role;
            Assert.That(line, Is.EqualTo(state.FirstLines[1 - nth]));
            Assert.That(taker, Is.Not.EqualTo(line.On));
            Assert.That(tether.TetherId, Is.EqualTo(TetherId.Portent(state.FirstHole[taker])).And.EqualTo(TetherId.Portent(state.FirstHole[line.On])));
        }, passes: false, godMode: false);
        Assert.That(checks, Is.EqualTo(1));
    }

    // Whoever has a line needs its side open for it, and the Portent it kept has shut that by then.
    [Test]
    public void WhoeverKeepsItsPortentDiesToItsLine()
        => Fight(MeleeDpsA, AmtSwordmasterPart.Pull).TeleportAt(45.2f, new(0f, -12f)).ShouldKill(ActionId.UnyieldingWillLastLeg, MainTank);

    // On the far side of its lane the line turns back at it.
    [Test]
    public void ALineThatBendsTheWrongWayKills()
        => Fight(MainTank, AmtSwordmasterPart.Pull).FreezeAt(51.6f).At(51.7f, OnTheWrongSideOfItsLane).ShouldKill(ActionId.UnyieldingWillLastLeg, MainTank);

    [Test]
    public void AnInvulnerableTankLivesThroughAShutSide()
    {
        var run = Play(AmtSwordmasterPart.Pull, Random.Shared.Next(), Rolled, MainTank, [new Takeover(51.6f, null)], 55f, p =>
        {
            if (p.Crossed(51.7f)) OnTheWrongSideOfItsLane(p);
            if (p.Crossed(52.5f)) p.Member(MainTank)!.AddStatus(TankPresses.InvulnerabilityStatuses.First(), 10f);
        }, passes: false, godMode: false);
        TakesADamageDown(run, ActionId.UnyieldingWillLastLeg, MainTank);
        Assert.That(Marked(run, LockonId.BadSide), Is.EqualTo(new[] { 54.08f }).Within(0.05f), "and is shown the side was shut");
    }

    private static void OnTheWrongSideOfItsLane(ScenarioProbe p)
    {
        var line = State(p).FirstLineOn(MainTank)!;
        Stand(p, MainTank, new(line.From.Way().X * 9f, line.Lane - 3.6f));
    }

    [Test]
    public void TwoCirclesOfSilentEightKillBoth()
        => Fight(PhysRangedDps, AmtSwordmasterPart.Echoes).TeleportAt(94.0f - 56f, new(7f, -11f)).ShouldKill(ActionId.ResoundingSilence, MeleeDpsA, PhysRangedDps);

    // They go at the healer, or at the tank with the healer down, who is hurt no more than that. Each stands in a line of its own.
    [Test]
    public void HisFangsKillTheHealerAlone([Values] bool isDown)
    {
        var run = Play(AmtSwordmasterPart.Echoes, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(107f - 56f, null)], 109.2f - 56f, p =>
        {
            if (isDown && p.Crossed(107.5f - 56f)) Falls(p, RegenHealer);
            if (!p.Crossed(108.5f - 56f)) return;
            foreach (var (role, nth) in All.Select((role, nth) => (role, nth))) Stand(p, role, State(p).Boss!.Position.Flat() + AmtSideExtensions.All[nth].Way() * 9f);
        }, passes: false, godMode: false);
        Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), Is.EqualTo(new[] { (RegenHealer, (uint?)(isDown ? TheEnvironment : ActionId.Fangs)) }));
    }

    [Test]
    public void StandingInTheHeatHurtsAtOnceAndGoesOnHurting()
    {
        const float starts = 161.6f;
        Dictionary<float, List<ushort>> carries = [];
        var run = Play(AmtSwordmasterPart.ThirdQuartering, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(163f - starts, new(-5f, -13f)), new Takeover(164.5f - starts, new(0f, 0f))], 181f - starts, p =>
        {
            foreach (var at in new[] { 163.2f, 165f, 180.2f })
                if (p.Crossed(at - starts)) carries[at] = [.. p.Member(PhysRangedDps)!.ActiveStatusSnapshot.Select(status => (ushort)status.StatusId).Where(id => id is 3077 or 3078)];
        }, passes: false, godMode: true);
        Assert.That(carries[163.2f], Is.EqualTo(new[] { StatusId.BleedsInTheHeat }));
        Assert.That(carries[165f], Is.EqualTo(new[] { StatusId.BleedsOutOfTheHeat }));
        Assert.That(carries[180.2f], Is.Empty);
        Assert.That(run.Failures, Has.Some.Contains("Silent Heat"));
    }

    [Test]
    public void StayingInTheHeatKills()
        => Fight(PhysRangedDps, AmtSwordmasterPart.ThirdQuartering).TeleportAt(163f - 161.6f, new(-5f, -13f)).ShouldKill(TheEnvironment, PhysRangedDps).ShouldKillNoOneElse();

    [Test]
    public void ABondThatHoldsScreams()
        => TakesADamageDown(Mistaken(RegenHealer, AmtSwordmasterPart.Plummets, 241.9f, new(0f, 0f), 250.6f), ActionId.SteelScream, MainTank, RegenHealer);

    // At once if its other end falls while they are bound, or as the bonds take if it fell before.
    [TestCase(240f, 241.81f)]
    [TestCase(245f, 245f)]
    public void WhoeverIsLeftOfABondIsScreamedAt(float falls, float screams)
    {
        const float starts = 217f;
        var run = Play(AmtSwordmasterPart.Plummets, Random.Shared.Next(), Rolled, RegenHealer, [new Takeover(239.5f - starts, new(0f, 0f))], 247.4f - starts, p =>
        {
            if (p.Crossed(falls - starts)) Falls(p, RegenHealer);
        }, passes: false, godMode: false);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { RegenHealer }));
        Assert.That(Times(run, "ability", ActionId.SteelScream), Is.EqualTo(new[] { screams - starts }).Within(0.05f));
        Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").Select(r => run.Seats[r["actor"]]), Is.EqualTo(new[] { MainTank }));
    }

    // Its star runs along the row the rock stands in.
    [Test]
    public void AStarThatRunsOverARockBreaksIt()
    {
        List<Vector2>? left = null;
        var fires = -1;
        Play(AmtSwordmasterPart.Plummets, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(247.3f - 217f, new(17f, 5.5f))], 255.5f - 217f, p =>
        {
            if (!p.Crossed(255.4f - 217f)) return;
            left = State(p).StandingRocks.Select(rock => rock.Position.Flat()).ToList();
            fires = p.Fake.Timeline.Rows.Count(r => r["kind"] == "eobj_spawn" && r["id"] == $"{EObjId.FireUnderARock}");
        }, passes: false, godMode: true);
        Assert.That(left, Is.EqualTo(new[] { new Vector2(-5.5f, -5.5f) }));
        Assert.That(fires, Is.EqualTo(2));
    }

    // A player nobody steers stands through everything with God mode on, and is left free to walk and with nothing on it.
    [Test]
    public void NobodyWhoLivesOnIsLeftLockedOrMarked()
    {
        var (locked, left) = (new List<float>(), new List<string>());
        Play(null, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(20f, new(3f, 4f))], probe: p =>
        {
            var me = p.Member(PhysRangedDps)!;
            foreach (var at in new[] { 21f, 56f, 111f, 151.5f, 209f, 250.8f, 300f, 319f, 328f }) if (p.Crossed(at) && me.MovementLocked) locked.Add(at);
            if (p.Crossed(319f))
                left.AddRange(me.ActiveStatusSnapshot.Select(status => $"{status.StatusId}").Where(id => id != $"{StatusId.DamageDown}"));
        }, passes: false, godMode: true);
        Assert.That(locked, Is.Empty);
        Assert.That(left, Is.Empty);
    }

    private static void Stand(ScenarioProbe p, PartyRole role, Vector2 at, float facing = 0f) => p.Member(role)!.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), facing));

    // ---- helpers

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<Death> Deaths, IReadOnlyList<string> Failures);

    internal static Played Play(AmtSwordmasterPart? part, int seed, Action<AmtSwordmasterStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true, bool? godMode = null)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AmtSwordmasterScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = godMode ?? !passes,
            Overrides = overrides =>
            {
                var o = (AmtSwordmasterStateOverrides)overrides;
                set?.Invoke(o);
                o.StartFrom = part;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                foreach (var role in All)
                    if (p.Member(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
            },
        });
        if (passes) Assert.That(run.Passed, run.ToString);
        else Assert.That(run.Failure, Is.Null, run.ToString);
        return new Played(timeline!.Rows, seats, run.Deaths, [.. run.MechanicFailures.Select(failure => failure.Reason)]);
    }

    private static List<float> Times(Played run, string kind, params uint[] actionIds)
        => run.Rows.Where(r => r["kind"] == kind && actionIds.Any(id => r["id"] == $"{id}")).Select(Time).Order().ToList();

    // The first of each lot that come together.
    private static List<float> Together(List<float> times) => times.Where((time, nth) => nth == 0 || time - times[nth - 1] > 0.5f).ToList();

    private static List<float> Marked(Played run, uint marker)
        => run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x22" && Convert.ToUInt32(r["p"].Split(',')[0], 16) == marker).Select(Time).Order().ToList();

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
