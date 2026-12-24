using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amr.Moko;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amr.Moko.AmrMokoConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins every roll a mistake below stands by: each
// Triple Kasumi-giri orange ahead, blue to the right, orange behind; Fleeting at the ranged with its blade ahead, the safe corners
// north-west and then south-west, Flames first, Pyres on the tank and the melee; the tank's and the melee's shadows first, their
// claws east and west and their edge near, the others' north and south and far; the northern row welling up first; and the blue
// archer shooting the south-east.
public class AmrMokoScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AmrMokoStateOverrides o)
    {
        o.EveryTriple = [new(AmrForm.Orange, AmrBlade.Front), new(AmrForm.Blue, AmrBlade.Right), new(AmrForm.Orange, AmrBlade.Back)];
        (o.FleetingAt, o.FleetingBlade, o.FirstCorner, o.FirstDebuff) = (PhysRangedDps, AmrBlade.Front, AmrCorner.NorthWest, AmrDebuff.Flame);
        o.Debuffs[MainTank] = o.Debuffs[MeleeDpsA] = AmrDebuff.Pyre;
        (o.Twins[MainTank], o.Twins[MeleeDpsA], o.Twins[RegenHealer], o.Twins[PhysRangedDps]) =
            (AmrTwinPlace.FirstWest, AmrTwinPlace.FirstEast, AmrTwinPlace.SecondWest, AmrTwinPlace.SecondEast);
        (o.TwinBlades[MainTank], o.TwinBlades[MeleeDpsA], o.TwinBlades[RegenHealer], o.TwinBlades[PhysRangedDps]) =
            (AmrBlade.Back, AmrBlade.Right, AmrBlade.Left, AmrBlade.Back);
        (o.FirstClaws, o.FirstEdge, o.SecondClaws, o.SecondEdge) = (AmrClaws.EastAndWest, AmrEdge.Near, AmrClaws.NorthAndSouth, AmrEdge.Far);
        o.Upwells = [AmrLine.NorthRow, AmrLine.Falling, AmrLine.Rising, AmrLine.SouthRow];
        (o.BlueCorner, o.ArchersMirrored) = (AmrCorner.SouthEast, false);
        (o.SoldierBlades[MainTank], o.SoldierBlades[MeleeDpsA]) = (AmrBlade.Right, AmrBlade.Left);
    }

    // ---- the timeline

    private static float[] Times(int count, params float[] at) => [.. at.SelectMany(time => Enumerable.Repeat(time, count))];

    private static readonly (string What, uint[] Actions, bool Bar, float[] At)[] Casts =
    [
        ("Kenki Release", [ActionId.KenkiRelease], true, [11.40f, 123.65f, 184.19f, 248.89f, 316.40f, 334.95f]),
        ("a Triple's first cut", [.. Ids(AmrMokoActions.FirstCuts.Values)], true, [23.60f, 43.92f, 228.59f, 296.05f]),
        ("its later cuts", [.. Ids(AmrMokoActions.LaterCuts.Values)], true, [37.69f, 40.74f, 57.98f, 61.06f, 242.66f, 245.75f, 310.13f, 313.25f]),
        ("round his feet", [ActionId.UnboundSpirit, ActionId.AzureCoil], false,
            [35.69f, 38.78f, 41.83f, 56.01f, 59.07f, 62.15f, 240.68f, 243.75f, 246.84f, 308.14f, 311.22f, 314.34f]),
        ("he sheathes", [ActionId.SheathesAfterOrange, ActionId.SheathesAfterBlue], false, [64.20f, 257.03f, 324.54f]),
        ("Lateral Slice", [ActionId.LateralSlice], true, [66.31f, 326.64f]),
        ("he warps to the middle", [ActionId.WarpToTheMiddle], false, [77.78f, 135.86f, 197.44f, 227.34f, 262.22f, 294.72f]),
        ("Scarlet Auspice", [ActionId.ScarletAuspice], true, [79.10f]),
        ("Boundless Scarlet's lines", [ActionId.BoundlessScarlet], true, Times(4, 87.28f)),
        ("Explosion", [ActionId.Explosion], true, Times(2, 100.52f, 107.54f)),
        ("Invocation of Vengeance", [ActionId.InvocationOfVengeance], true, [93.77f]),
        ("Fleeting Iai-giri", [ActionId.Fleeting], true, [99.91f]),
        ("his jump", [ActionId.FleetingJump], false, [109.13f]),
        ("Vengeful Flame", [ActionId.VengefulFlame], false, Times(4, 112.65f)),
        ("Vengeful Pyre", [ActionId.VengefulPyre], false, Times(2, 120.68f)),
        ("Shadow-twin", [ActionId.ShadowTwin], true, [137.06f, 269.58f]),
        ("Moonless Night", [ActionId.MoonlessNight], true, [143.21f, 163.87f]),
        ("the shadows' Double Iai-giri", [ActionId.TwinsDoubleIai], true, [.. Times(2, 143.38f, 164.18f), .. Times(4, 275.85f)]),
        ("their jumps", [ActionId.TwinsJump], false, [.. Times(2, 155.57f, 176.40f), .. Times(4, 288.03f)]),
        ("Near or Far Edge", [ActionId.NearEdge, ActionId.FarEdge], true, [149.38f, 170.02f]),
        ("Accursed Edge", [ActionId.AccursedEdge], false, Times(2, 155.45f, 176.09f)),
        ("Clearout", [ActionId.Clearout], true, Times(2, 149.50f, 170.15f)),
        ("its second sweep", [ActionId.SecondClearout], false, Times(2, 158.11f, 178.75f)),
        ("its last sweep", [ActionId.LastClearout], false, Times(2, 160.17f, 180.80f)),
        ("Azure Auspice", [ActionId.AzureAuspice], true, [198.64f]),
        ("Boundless Azure's lines", [ActionId.BoundlessAzure], true, Times(4, 206.85f)),
        ("Upwell", [ActionId.Upwell], true, [213.90f, 216.92f, 219.89f, 222.93f]),
        ("Upwell's waves, one way alone past the first by the rows", [ActionId.UpwellsWave], false, [.. new[]
        {
            Times(2, 222.31f), [224.35f, 226.36f, 228.37f, 230.37f],
            Times(2, 225.34f, 227.38f, 229.39f, 231.40f, 233.40f),
            Times(2, 228.28f, 230.32f, 232.33f, 234.34f, 236.34f),
            Times(2, 231.35f), [233.39f, 235.40f, 237.41f, 239.41f],
        }.SelectMany(line => line).Order()]),
        ("Soldiers of Death", [ActionId.SoldiersOfDeath], true, [263.43f]),
        ("Iron Rain", [ActionId.IronRain], true, Times(4, 273.41f)),
        ("Iron Storm", [ActionId.IronStorm], true, [273.41f]),
        ("Iron Rain again", [ActionId.IronRainAgain], true, Times(4, 293.56f)),
        ("Iron Storm again", [ActionId.IronStormAgain], true, [293.56f]),
    ];

    private static IEnumerable<uint> Ids(IEnumerable<EnemyAction> actions) => actions.Select(action => action.ActionId);

    [Test]
    public void EveryCastComesAtItsTime([Values(0, 1)] int strat)
    {
        var run = Play(null, Random.Shared.Next(), FlamesFirst, strat: strat);

        Assert.Multiple(() =>
        {
            foreach (var (what, actions, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", actions), Is.EqualTo(at).Within(0.12f), what);
        });
    }

    private static void FlamesFirst(AmrMokoStateOverrides o)
        => (o.FirstDebuff, o.Upwells) = (AmrDebuff.Flame, [AmrLine.NorthRow, AmrLine.Falling, AmrLine.Rising, AmrLine.SouthRow]);

    // Turned from the way he jumped, which is north, to the way his player faces.
    [TestCase(180f, 110.24f, TestName = "He cuts soonest with no way to turn")]
    [TestCase(90f, 110.66f, TestName = "and later with a quarter and a little")]
    [TestCase(0f, 110.98f, TestName = "and last with half a turn")]
    public void HisCutWaitsForHimToTurn(float facing, float cuts)
    {
        var starts = AmrMokoParts.FightClock(AmrMokoPart.Scarlet);
        var run = Play(AmrMokoPart.Scarlet, 1, Rolled, PhysRangedDps, [new Takeover(108.9f - starts, new Vector2(0f, -15f), facing * MathF.PI / 180f)], 111.2f - starts, passes: false);
        Assert.That(Times(run, "cast", [.. Ids(AmrMokoActions.FleetingCuts.Values)]).Select(at => at + starts), Is.EqualTo(new[] { cuts }).Within(0.05f));
    }

    // The set together, and the second cuts as far behind the first in each.
    [Test]
    public void ASetOfShadowsWaitsForTheOneThatTurnsMost([Values(0, 1)] int strat)
    {
        var starts = AmrMokoParts.FightClock(AmrMokoPart.FirstTwins);
        float[] jumps = [155.57f, 176.40f, 288.03f];
        Dictionary<float, List<Placement>> from = [], landed = [];
        var run = Play(AmrMokoPart.FirstTwins, Random.Shared.Next(), strat: strat, probe: p =>
        {
            foreach (var jump in jumps)
            {
                if (p.Crossed(jump - 0.1f - starts)) from[jump] = Shadows(p);
                if (p.Crossed(jump + 0.8f - starts)) landed[jump] = Shadows(p);
            }
        });

        var firsts = jumps.SelectMany(jump => Times(from[jump].Count, jump + 1.11f + 0.0041f * from[jump].Zip(landed[jump]).Max(one => Turns(one.First, one.Second)) - starts)).ToList();
        Assert.That(Times(run, "cast", ActionId.TwinsFirstCut), Is.EqualTo(firsts).Within(0.05f));
        Assert.That(Times(run, "cast", [.. Ids(AmrMokoActions.TwinsSecondCuts.Values)]), Is.EqualTo(firsts.Select(at => at + 3.12f)).Within(0.08f));

        static List<Placement> Shadows(ScenarioProbe p) => [.. State(p).Shadows.OrderBy(one => one.Key).Select(one => one.Value.Placement())];

        static float Turns(Placement from, Placement landed)
        {
            var (way, faces) = (Vector2.Normalize(Flat(landed.Position) - Flat(from.Position)), new Vector2(MathF.Sin(landed.Rotation), MathF.Cos(landed.Rotation)));
            return MathF.Acos(Math.Clamp(Vector2.Dot(way, faces), -1f, 1f)) * 180f / MathF.PI;
        }
    }

    [Test]
    public void NoWaveOfAnUpwellStartsBeyondTheWall()
        => Assert.That(Times(Play(AmrMokoPart.Azure, Random.Shared.Next(), stopAt: 50f), "ability", ActionId.UpwellsWave), Has.Count.EqualTo(32));

    // What shows where a cut lands goes by the cast, not by the facing.
    [Test]
    public void EveryCutsCastGoesTheWayOfItsBlade()
    {
        var rows = Play(null, Random.Shared.Next()).Rows;
        var turned = Enum.GetValues<AmrBlade>().SelectMany(blade => rows.TurnedFromTheFacing([.. Ids(
                AmrMokoActions.FirstCuts.Concat(AmrMokoActions.LaterCuts).Where(cut => cut.Key.Blade == blade).Select(cut => cut.Value)
                    .Concat(AmrMokoActions.TwinsSecondCuts.Where(cut => cut.Key == blade).Select(cut => cut.Value)))])
            .Select(by => MathF.Cos(by - blade.Turn()))).ToList();

        Assert.That(turned, Has.Count.EqualTo(20), "four Triples and eight shadows");
        Assert.That(turned, Has.All.GreaterThan(0.999f));
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.VengefulFlame, 97.59f, 15.06f, 4),
        (StatusId.VengefulPyre, 97.59f, 23.09f, 2),
        (StatusId.RatAndMouse, 99.91f, 9.02f, 1),
        (StatusId.MagicVulnerabilityUp, 112.65f, 1.96f, 4),
        (StatusId.MagicVulnerabilityUp, 120.68f, 1.96f, 4),
        (StatusId.RatAndMouse, 143.38f, 11.99f, 2),
        (StatusId.MagicVulnerabilityUp, 155.45f, 1.96f, 2),
        (StatusId.Bind, 155.95f, 3f, 2),
        (StatusId.RatAndMouse, 164.18f, 12.02f, 2),
        (StatusId.MagicVulnerabilityUp, 176.09f, 1.96f, 2),
        (StatusId.Bind, 176.59f, 3f, 2),
        (StatusId.RatAndMouse, 275.85f, 11.98f, 4),
    ];

    [Test]
    public void EveryStatusComesAtItsTimeForAsLong([Values(0, 1)] int strat)
    {
        var run = Play(null, Random.Shared.Next(), FlamesFirst, strat: strat);
        var gains = run.Rows.Where(r => r["kind"] == "status_gain" && run.Seats.ContainsKey(r["actor"])).ToList();

        Assert.Multiple(() =>
        {
            foreach (var (status, at, lasts, holders) in Statuses)
            {
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.07f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at}");
                Assert.That(given.Select(Lasts), Has.All.EqualTo(lasts).Within(0.25f), $"{status} at {at}");
            }
            Assert.That(gains.Count(r => Statuses.Any(one => r["id"] == $"{one.Status}")), Is.EqualTo(Statuses.Sum(one => one.Holders)), "and no other");
        });
    }

    // With the Pyres first the two trade places on the clock.
    [Test]
    public void ThePyresCanGoFirst()
    {
        var run = Play(AmrMokoPart.Scarlet, Random.Shared.Next(), o => o.FirstDebuff = AmrDebuff.Pyre, stopAt: 45f);
        Assert.That(Times(run, "ability", ActionId.VengefulPyre), Is.EqualTo(Times(2, 112.65f - 76.3f)).Within(0.07f));
        Assert.That(Times(run, "ability", ActionId.VengefulFlame), Is.EqualTo(Times(4, 120.68f - 76.3f)).Within(0.07f));
    }

    // The blades over his head and over the shadows', each with its cut, and his swords' colours.
    [Test]
    public void TheBladesShowWhatIsToCome()
    {
        var shown = new List<(float At, ushort Status, ushort Param)>();
        var starts = AmrMokoParts.FightClock(AmrMokoPart.Soldiers);
        var last = new Dictionary<ushort, ushort?>();
        Play(AmrMokoPart.Soldiers, Random.Shared.Next(), Rolled, probe: p =>
        {
            foreach (var status in new[] { StatusId.Giri, StatusId.Swords })
            {
                var now = State(p).Moko!.FindStatus(status)?.StatusParam;
                if (now is { } param && now != last.GetValueOrDefault(status)) shown.Add((p.Time + starts, status, param));
                last[status] = now;
            }
        });

        Assert.Multiple(() =>
        {
            Assert.That(shown.Where(one => one.Status == StatusId.Giri).Select(one => one.Param), Is.EqualTo(new[] { 588, 593, 590 }), "orange ahead, blue right, orange behind");
            Assert.That(shown.Where(one => one.Status == StatusId.Giri).Select(one => one.At), Is.EqualTo(new[] { 296.05f, 299.58f, 303.10f }).Within(0.07f));
            Assert.That(shown.Where(one => one.Status == StatusId.Swords).Select(one => one.Param), Is.EqualTo(new[] { 614, 614, 614, 615, 616, 615, 614 }));
        });
    }

    // From the first Triple Kasumi-giri to Lateral Slice, at Fleeting, and through the third.
    [Test]
    public void HeDoesNotSwingAsHeCuts()
    {
        var swings = Times(Play(null, Random.Shared.Next()), "ability", ActionId.Attack);

        Assert.That(swings.Where(at => at is > 23.6f and < 66.1f or > 99.7f and < 113.4f or > 228.6f and < 256.9f or > 294.8f), Is.Empty);
        Assert.That(swings, Has.Some.InRange(4f, 5f).And.Some.InRange(71f, 77f).And.Some.InRange(116f, 123f).And.Some.InRange(189f, 197f).And.Some.InRange(275f, 294f));
        Assert.That(swings, Has.Some.EqualTo(256.96f).Within(0.05f));
        Assert.That(swings, Has.Some.InRange(184.09f, 184.18f).Or.Some.InRange(190.1f, 190.5f), "at once as he comes back, or after the bar that follows");
    }

    // At a tank that stays in his reach between the lines.
    [Test]
    public void HeSwingsRightAfterInvocationOfVengeance()
    {
        var starts = AmrMokoParts.FightClock(AmrMokoPart.Scarlet);
        var run = Play(AmrMokoPart.Scarlet, Random.Shared.Next(), Rolled, MainTank, [new Takeover(94f - starts, new Vector2(-8.5f, 0f))], 98f - starts);
        Assert.That(Times(run, "ability", ActionId.Attack).Select(at => at + starts), Has.Some.EqualTo(96.87f).Within(0.1f));
    }

    // As the first Kenki Release goes off, and as a later start begins.
    [Test]
    public void TheFloorChangesOnce([Values] AmrMokoPart part)
    {
        var floor = Play(part, Random.Shared.Next(), stopAt: 20f).Rows.Where(r => r["kind"] == "map_effect" && r["id"] == $"{MapEffect.Floor}").ToList();

        Assert.That(floor.Select(r => r["detail"].Split(' ')[^1]), Is.EqualTo(new[] { "flags=0x20001" }));
        Assert.That(floor.Select(Time), Is.EqualTo(new[] { part == AmrMokoPart.Pull ? 16.70f : 0f }).Within(0.05f));
    }

    private static readonly AmrMokoPart[] LaterParts = [.. AmrMokoParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AmrMokoPart part)
    {
        var starts = AmrMokoParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), FlamesFirst);

        Assert.Multiple(() =>
        {
            foreach (var (what, actions, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", actions).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.13f), what);
        });
    }

    // Six seconds in a later start stands as the whole fight does then: him, whom he is on, the party and what it carries.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AmrMokoPart part, [Values(0, 1)] int strat)
    {
        var seed = Random.Shared.Next();
        var at = AmrMokoParts.FightClock(part) + 6f;
        Stood? whole = null, later = null;
        Play(null, seed, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); }, strat: strat);
        Play(part, seed, stopAt: 6.1f, probe: p => { if (p.Crossed(6f)) later = Look(p); }, strat: strat);

        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(later!.Moko, whole!.Moko), Is.LessThan(1.5f), $"him at {later.Moko} for {whole.Moko}");
            Assert.That(later.Target, Is.EqualTo(whole.Target));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(1.5f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
        });
    }

    private sealed record Stood(Vector2 Moko, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses);

    private static Stood Look(ScenarioProbe p)
    {
        var him = State(p).Moko!;
        return new Stood(Flat(him.Position), (him.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => Flat(p.Member(role)!.Position)),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}"))
                .Concat(him.ActiveStatusSnapshot.Select(s => $"him {s.StatusId} {him.FindStatus(s.StatusId)?.StatusParam}")).Order().ToList());
    }

    internal static AmrMokoState State(ScenarioProbe p) => ((AmrMokoScenario)p.Game.ActiveScenario!).LastState!;

    // ---- what each jump and each edge goes by

    // Looking wherever its player did as he jumped.
    [Test]
    public void HeLandsBehindHisPlayerFacingAsItDoes([Values(0f, 1.3f, 3f, -2f)] float facing)
    {
        var starts = AmrMokoParts.FightClock(AmrMokoPart.Scarlet);
        Placement? him = null;
        Play(AmrMokoPart.Scarlet, 1, Rolled, PhysRangedDps, [new Takeover(108.9f - starts, new Vector2(-6f, -12f), facing)], 109.9f - starts,
            p => { if (p.Crossed(109.8f - starts)) him = State(p).Moko!.Placement(); });

        var ahead = new Vector2(MathF.Sin(facing), MathF.Cos(facing));
        Assert.That(Vector2.Distance(Flat(him!.Value.Position), new Vector2(-6f, -12f) - ahead * 3f), Is.LessThan(0.05f));
        Assert.That(MathF.Cos(him.Value.Rotation - facing), Is.GreaterThan(0.999f));
    }

    // A baiter can't leave for the three seconds.
    [Test]
    public void AnEdgeBindsItsTwoBaiters()
    {
        var starts = AmrMokoParts.FightClock(AmrMokoPart.FirstTwins);
        Dictionary<float, List<PartyRole>> bound = [];
        Play(AmrMokoPart.FirstTwins, 1, Rolled, stopAt: 160f - starts, probe: p =>
        {
            foreach (var at in new[] { 155.4f, 156.1f, 158.9f, 159.2f })
                if (p.Crossed(at - starts)) bound[at] = All.Where(role => p.Member(role)!.MovementLocked).ToList();
        });

        Assert.That(bound[155.4f], Is.Empty);
        Assert.That(bound[156.1f], Is.EquivalentTo(new[] { RegenHealer, PhysRangedDps }), "the two nearest, with the others tethered");
        Assert.That(bound[158.9f], Is.EquivalentTo(new[] { RegenHealer, PhysRangedDps }));
        Assert.That(bound[159.2f], Is.Empty);
    }

    // ---- what each mechanic punishes, one mistake at a time

    private static NegativeRun<AmrMokoScenario> Fight(PartyRole player, AmrMokoPart part, Action<AmrMokoStateOverrides>? tweak = null)
        => Negative<AmrMokoScenario>(player).Overrides<AmrMokoStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    private static NegativeRun<AmrMokoScenario> InsideThePart(PartyRole player, AmrMokoPart part, float at, Vector2 to)
        => Fight(player, part).TeleportAt(at - AmrMokoParts.FightClock(part), to);

    [Test]
    public void AnUncoveredLateralSliceKillsTheTank()
        => Fight(MainTank, AmrMokoPart.Soldiers).FreezeAt(326f - 260.8f).WithMitigationChecks().ShouldKill(ActionId.LateralSlice, MainTank);

    [Test]
    public void WhoeverStandsInTheTanksConeDies()
        => Fight(MeleeDpsA, AmrMokoPart.Soldiers).FreezeAt(330.5f - 260.8f)
            .At(330.8f - 260.8f, p => Stand(p, MeleeDpsA, Vector2.Lerp(Flat(State(p).Moko!.Position), Flat(p.Member(MainTank)!.Position), 1.5f)))
            .ShouldKill(ActionId.LateralSlice, MeleeDpsA);

    // In the north-east as the southern row and the rising line explode, with its own Flame to come half a second later.
    [Test]
    public void AnExplosionAndAFlameKill()
        => InsideThePart(PhysRangedDps, AmrMokoPart.Scarlet, 112f, new(15f, -15f)).ShouldKill(ActionId.VengefulFlame, PhysRangedDps);

    [Test]
    public void TwoFlamesTogetherKillBoth()
        => Fight(PhysRangedDps, AmrMokoPart.Scarlet).FreezeAt(112.3f - 76.3f)
            .At(112.4f - 76.3f, p => Stand(p, PhysRangedDps, Flat(p.Member(MeleeDpsA)!.Position) + new Vector2(0.5f, 0.5f)))
            .ShouldKill(ActionId.VengefulFlame, MeleeDpsA, PhysRangedDps);

    // The ranged leaves the melee's Pyre.
    [Test]
    public void APyreAloneKills()
        => InsideThePart(PhysRangedDps, AmrMokoPart.Scarlet, 120.3f, new(-18.5f, 18.5f)).ShouldKill(ActionId.VengefulPyre, MeleeDpsA);

    [Test]
    public void BothBaitersOnOneSpotDie()
        => Fight(PhysRangedDps, AmrMokoPart.FirstTwins).FreezeAt(155.25f - 134.4f)
            .At(155.3f - 134.4f, p => Stand(p, PhysRangedDps, Flat(p.Member(RegenHealer)!.Position) + new Vector2(0.5f, 0f)))
            .ShouldKill(ActionId.AccursedEdge, RegenHealer, PhysRangedDps);

    // The middle, where both claws reach, at the second set, whose edges fall far from it.
    [Test]
    public void BothClawsAtOnceKill()
        => InsideThePart(MeleeDpsA, AmrMokoPart.FirstTwins, 175.5f, Vector2.Zero).ShouldKill(ActionId.Clearout, MeleeDpsA);

    [Test]
    public void ATankLivesThroughBothClaws()
    {
        var starts = AmrMokoParts.FightClock(AmrMokoPart.FirstTwins);
        bool? lives = null;
        var run = Play(AmrMokoPart.FirstTwins, Random.Shared.Next(), Rolled, MainTank, [new Takeover(175.5f - starts, Vector2.Zero)], 177.8f - starts,
            p => { if (p.Crossed(177.7f - starts)) lives = p.Member(MainTank)!.IsAlive(); }, passes: false, godMode: false);
        Assert.That(lives, Is.True);
        Assert.That(run.Failures, Is.EqualTo(new[] { $"Tank: {AmrMokoActions.Clearout.DeathExplanation}" }));
    }

    // The tank and the healer back to back at the northern wall, so far from its middle each. Their shadows land a yalm behind them.
    private static void BackToBack(ScenarioProbe p, float fromTheMiddle)
    {
        Stand(p, MainTank, new(-fromTheMiddle, -19.3f), MathF.PI * 3f / 2f);
        Stand(p, RegenHealer, new(fromTheMiddle, -19.3f), MathF.PI / 2f);
    }

    [Test]
    public void TwoShadowsThatLandTooNearEachOtherKillEveryone()
        => Fight(MeleeDpsA, AmrMokoPart.Soldiers).At(287.95f - 260.8f, p => BackToBack(p, 3.95f)).ShouldKill(ActionId.TouchingShadowsRelease, All);

    // The bar comes as the others leave.
    [TestCase(3.95f, 2, TestName = "Shadows 5.9 y apart release their Kenki")]
    [TestCase(4.05f, 0, TestName = "Shadows 6.1 y apart leave")]
    public void OnlyShadowsWithinSixYalmsTouch(float fromTheMiddle, int release)
    {
        var starts = AmrMokoParts.FightClock(AmrMokoPart.Soldiers);
        var run = Play(AmrMokoPart.Soldiers, Random.Shared.Next(), Rolled, stopAt: 300f - starts, probe: p => { if (p.Crossed(287.95f - starts)) BackToBack(p, fromTheMiddle); },
            passes: release == 0);
        var secondCuts = Times(run, "cast", [.. Ids(AmrMokoActions.TwinsSecondCuts.Values)]);
        Assert.That(Times(run, "cast", ActionId.TouchingShadowsRelease), Is.EqualTo(Times(release, secondCuts[0] + 3.1f)).Within(0.05f));
    }

    private static void Stand(ScenarioProbe p, PartyRole role, Vector2 at, float facing = 0f) => p.Member(role)!.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), facing));

    // Who stands where the hit comes takes a Damage Down and nobody else does. A blank spot is wherever the strat had it stand.
    private static readonly TestCaseData[] LivedThrough =
    [
        // The last Triple starts from the middle facing north, its first cut ahead and its second to the east.
        Lived("in the cut", PhysRangedDps, AmrMokoPart.Soldiers, 307.4f, new(0f, -10f), 309f, AmrMokoActions.FirstCuts[new(AmrForm.Orange, AmrBlade.Front)]),
        Lived("behind it but by his feet", PhysRangedDps, AmrMokoPart.Soldiers, 307.4f, new(0f, 4f), 309f, AmrMokoActions.RoundHisFeet[AmrForm.Orange]),
        Lived("in the next cut", PhysRangedDps, AmrMokoPart.Soldiers, 310.5f, new(3f, 0f), 312.2f, AmrMokoActions.LaterCuts[new(AmrForm.Blue, AmrBlade.Right)]),
        Lived("behind it but not under him", PhysRangedDps, AmrMokoPart.Soldiers, 310.5f, new(-9f, 0f), 312.2f, AmrMokoActions.RoundHisFeet[AmrForm.Blue]),
        Lived("under Scarlet Auspice", PhysRangedDps, AmrMokoPart.Scarlet, 83.4f, new(0f, 3f), 85.1f, AmrMokoActions.ScarletAuspice),
        Lived("in one of the orange lines", PhysRangedDps, AmrMokoPart.Scarlet, 89.6f, new(0f, 10f), 91.3f, AmrMokoActions.BoundlessScarlet),
        Lived("where Fleeting found it", PhysRangedDps, AmrMokoPart.Scarlet, 109.2f, null, 112f, AmrMokoActions.FleetingCuts[AmrBlade.Front]),
        Lived("ahead of its shadow", MainTank, AmrMokoPart.FirstTwins, 155.7f, null, 158.9f, AmrMokoActions.TwinsFirstCut),
        Lived("behind its shadow again", MainTank, AmrMokoPart.FirstTwins, 157.4f, null, 162f, AmrMokoActions.TwinsSecondCuts[AmrBlade.Back]),
        Lived("in one claw's reach", MeleeDpsA, AmrMokoPart.FirstTwins, 154.9f, new(10f, -15f), 157.2f, AmrMokoActions.Clearout),
        Lived("outside Azure Auspice", PhysRangedDps, AmrMokoPart.Azure, 203f, new(0f, 10f), 204.6f, AmrMokoActions.AzureAuspice),
        Lived("in one of the blue lines", PhysRangedDps, AmrMokoPart.Azure, 209.2f, new(0f, 10f), 210.8f, AmrMokoActions.BoundlessAzure),
        Lived("in the line that wells up", PhysRangedDps, AmrMokoPart.Azure, 220.2f, new(3f, -10f), 221.9f, AmrMokoActions.Upwell),
        Lived("in its first wave", PhysRangedDps, AmrMokoPart.Azure, 222f, new(0f, -2.5f), 223.3f, AmrMokoActions.UpwellsWave),
        Lived("in Iron Rain", PhysRangedDps, AmrMokoPart.Soldiers, 287.7f, new(-5f, -5f), 289.4f, AmrMokoActions.FirstShots[AmrForm.Orange]),
        Lived("in Iron Storm", PhysRangedDps, AmrMokoPart.Soldiers, 287.7f, new(13f, 2f), 289.4f, AmrMokoActions.FirstShots[AmrForm.Blue]),
        Lived("in the second Iron Rain", PhysRangedDps, AmrMokoPart.Soldiers, 293.8f, new(-5f, -5f), 295.5f, AmrMokoActions.SecondShots[AmrForm.Orange]),
    ];

    private static TestCaseData Lived(string name, PartyRole player, AmrMokoPart part, float at, Vector2? to, float until, EnemyAction action)
        => new TestCaseData(player, part, at, to, until, action).SetArgDisplayNames(name);

    [TestCaseSource(nameof(LivedThrough))]
    public void AMistakeLivedThroughLeavesADamageDown(PartyRole player, AmrMokoPart part, float at, Vector2? to, float until, EnemyAction action)
    {
        var starts = AmrMokoParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled, player, [new Takeover(at - starts, to)], until - starts, passes: false);
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]).ToList(), Is.EqualTo(new[] { player }), "who takes a Damage Down");
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AmrMokoActions.DamageDownLasts).Within(0.1f));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"{SettingsGrid.RoleLabel(player, PartySeats.Light)}: {action.DeathExplanation}" }));
    }

    // ---- helpers

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<string> Failures);

    internal static Played Play(AmrMokoPart? part, int seed, Action<AmrMokoStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true, int strat = 0, bool? godMode = null)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AmrMokoScenario), strat, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = godMode ?? !passes,
            Overrides = overrides =>
            {
                var o = (AmrMokoStateOverrides)overrides;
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
        return new Played(timeline!.Rows, seats, [.. run.MechanicFailures.Select(failure => failure.Reason)]);
    }

    private static List<float> Times(Played run, string kind, params uint[] actionIds)
        => run.Rows.Where(r => r["kind"] == kind && actionIds.Any(id => r["id"] == $"{id}")).Select(Time).Order().ToList();

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
