using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amr.Shishio;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amr.Shishio.AmrShishioConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins every roll the settings offer: one breath
// of clouds first, then three, with two before the last lines; Noble Pursuit east and up; the stack on the melee with the
// healer; spread, stack and spread first; the thralls on the cardinals first; the Eye and then the Vortex; the towers for the
// tank and the melee.
public class AmrShishioScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AmrShishioStateOverrides o)
    {
        o.FirstClouds = AmrBreaths.One;
        o.LastClouds = AmrBreaths.Three;
        o.LastLines = AmrBreaths.Two;
        o.NoblePursuit = AmrPursuit.EastThenUp;
        o.StackOn = MeleeDpsA;
        o.FirstWail = o.LastWail = AmrWail.SpreadFirst;
        o.SecondWail = AmrWail.StackFirst;
        o.Thralls = AmrThralls.CardinalsFirst;
        o.SecondVortex = AmrVortex.OutThenIn;
        o.LastVortex = AmrVortex.InThenOut;
        o.Souls[MainTank] = o.Souls[MeleeDpsA] = AmrSouls.Tower;
        o.Souls[RegenHealer] = o.Souls[PhysRangedDps] = AmrSouls.Aura;
    }

    // ---- the timeline

    private static readonly float[] PairsGo = [0f, 0.22f, 0.41f, 0.62f, 0.81f, 1.51f, 1.74f, 1.92f, 2.14f, 2.32f];
    private static readonly float[] VolleysGo = [0f, 0.54f, 1.02f, 1.56f];

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (ActionId.Enkyo, true, [7.00f, 77.20f, 176.76f]),
        (ActionId.Warp, false, [14.12f, 61.10f, 84.34f, 118.76f, 156.24f, 195.12f, 235.92f, 267.49f, 307.83f]),
        (ActionId.StormcloudSummons, true, [16.47f, 121.02f, 238.10f, 269.75f]),
        (ActionId.Smokeater, true, [21.59f, 126.14f, 243.22f, 274.87f]),
        (ActionId.SmokeaterAgain, false, [247.80f, 249.86f, 279.45f]),
        (ActionId.CloudEaten, false, [.. Times(4, 25.56f), .. Times(4, 130.11f), .. Times(5, 247.19f), .. Times(5, 249.28f), .. Times(5, 251.33f), .. Times(6, 278.84f), .. Times(6, 280.93f)]),
        (ActionId.RokujoRevel, true, [26.18f, 251.92f]),
        (ActionId.RokujoRevelAgain, false, [261.77f, 264.21f]),
        (ActionId.RokujoRevelHits, true, [26.16f, 251.90f, 254.44f, 256.98f]),
        (ActionId.LeapingLevinSmall, true, [.. Times(4, 34.23f), .. Times(4, 35.30f), .. Times(4, 36.37f), .. Times(2, 37.44f)]),
        (ActionId.LeapingLevinMedium, true, []),
        (ActionId.LeapingLevinLarge, true, [259.97f, 261.04f, 262.51f]),
        (ActionId.LightningBolt, true, [130.74f, 281.52f]),
        (ActionId.LightningBoltHits, true, [.. Times(20, 130.74f), .. Times(12, 281.52f)]),
        (ActionId.CloudToCloudThin, true, [.. Enumerable.Range(0, 6).SelectMany(round => PairsGo.SelectMany(pair => Times(2, 135.54f + round * 2.71f + pair)))]),
        (ActionId.CloudToCloudMedium, true, [.. Enumerable.Range(0, 4).SelectMany(round => VolleysGo.SelectMany(volley => Times(3, 286.32f + round * 5.09f + volley)))]),
        (ActionId.CloudToCloudWide, true, []),
        (ActionId.SplittingCry, true, [46.71f, 221.55f]),
        (ActionId.Slither, true, [53.90f, 228.77f]),
        (ActionId.NoblePursuit, true, [63.46f]),
        (ActionId.NoblePursuitAgain, false, [72.88f, 74.30f, 75.73f]),
        (ActionId.Levinburst, false, [.. Times(2, 72.27f), 73.69f, .. Times(2, 75.12f), .. Times(2, 76.54f)]),
        (ActionId.UnnaturalWail, true, [86.44f, 158.35f, 309.94f]),
        (ActionId.UnnaturalAilment, false, [.. Times(4, 107.32f), .. Times(4, 173.23f), .. Times(4, 320.82f)]),
        (ActionId.UnnaturalForce, false, [.. Times(2, 114.32f), .. Times(2, 169.23f), .. Times(2, 324.82f)]),
        (ActionId.HauntingCry, true, [91.57f, 186.96f]),
        (ActionId.RightSwipe, true, [.. Times(2, 96.59f), .. Times(2, 103.48f)]),
        (ActionId.LeftSwipe, true, [.. Times(2, 96.59f), .. Times(2, 103.48f)]),
        (ActionId.EyeOfTheThunderVortex, true, [163.40f]),
        (ActionId.EyeOfTheThunderVortexThen, false, [172.60f]),
        (ActionId.VortexOfTheThunderEye, true, [315.00f]),
        (ActionId.VortexOfTheThunderEyeThen, false, [324.20f]),
        (ActionId.Reisho, false, [.. Enumerable.Range(0, 8).SelectMany(reisho => Times(4, 195.89f + reisho * 2.05f))]),
        (ActionId.VengefulSouls, true, [197.35f]),
        (ActionId.VermilionAura, true, Times(2, 197.35f)),
        (ActionId.StygianAura, true, Times(2, 197.35f)),
        (ActionId.UnmitigatedExplosion, false, []),
        (ActionId.ThunderVortex, true, [214.43f]),
    ];

    private static float[] Times(int count, float at) => [.. Enumerable.Repeat(at, count)];

    [Test]
    public void EveryCastComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at.Order()).Within(0.08f), Natives.Data.ActionName(action) + $" {action}");
        });
    }

    // What shows where a cast hits goes by the cast, not by the facing.
    [Test]
    public void EveryCastGoesTheWayItHits()
    {
        var rows = Play(null, Random.Shared.Next(), Rolled).Rows;

        Assert.Multiple(() =>
        {
            Assert.That(rows.TurnedFromTheFacing(ActionId.Slither), Is.Not.Empty.And.All.EqualTo(MathF.PI).Within(0.01f));
            Assert.That(rows.TurnedFromTheFacing(ActionId.RightSwipe), Is.Not.Empty.And.All.EqualTo(-MathF.PI / 2f).Within(0.01f));
            Assert.That(rows.TurnedFromTheFacing(ActionId.LeftSwipe), Is.Not.Empty.And.All.EqualTo(MathF.PI / 2f).Within(0.01f));
        });
    }

    [Test]
    public void TheRingsComeInTheOrderHeRunsThroughThem()
    {
        AmrShishioState? state = null;
        var run = Play(AmrShishioPart.NoblePursuit, Random.Shared.Next(), stopAt: 25f, probe: p => state ??= StateOf(p));
        var rings = run.Rows.Where(r => r["kind"] == "spawn" && r["id"] == $"{BNpcBaseId.Rairin}").ToList();

        Assert.That(rings.GroupBy(Time).Select(dash => dash.Count()), Is.EqualTo(state!.NoblePursuit.Select(dash => dash.Rings.Count)));
    }

    private static readonly (ushort Status, float At, float Lasts, PartyRole[] Holders)[] Statuses =
    [
        (StatusId.ScatteredWailing, 90.32f, 17f, [.. PartySeats.Light.Roles]),
        (StatusId.IntensifiedWailing, 90.32f, 24f, [RegenHealer, MeleeDpsA]),
        (StatusId.MagicVulnerabilityUp, 107.32f, 3f, [.. PartySeats.Light.Roles]),
        (StatusId.MagicVulnerabilityUp, 114.32f, 3f, [.. PartySeats.Light.Roles]),
        (StatusId.ScatteredWailing, 162.23f, 11f, [.. PartySeats.Light.Roles]),
        (StatusId.IntensifiedWailing, 162.23f, 7f, [RegenHealer, MeleeDpsA]),
        (StatusId.MagicVulnerabilityUp, 169.23f, 3f, [.. PartySeats.Light.Roles]),
        (StatusId.MagicVulnerabilityUp, 173.23f, 3f, [.. PartySeats.Light.Roles]),
        (StatusId.MagicVulnerabilityUp, 212.38f, 3f, [.. PartySeats.Light.Roles]),
        (StatusId.ScatteredWailing, 313.82f, 7f, [.. PartySeats.Light.Roles]),
        (StatusId.IntensifiedWailing, 313.82f, 11f, [RegenHealer, MeleeDpsA]),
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
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.1f).ToList();
                Assert.That(given.Select(r => run.Seats[r["actor"]]), Is.EquivalentTo(holders), $"{status} at {at}, seen at {string.Join(" ", gains.Where(r => r["id"] == $"{status}").Select(Time).Distinct())}");
                Assert.That(given.Select(Lasts), Has.All.EqualTo(lasts).Within(0.1f), $"{status} at {at}");
            }
            Assert.That(gains.Where(r => r["id"] == $"{StatusId.DamageDown}"), Is.Empty);
        });
    }

    private static readonly (float From, float Until)[] SwingsWhile = [(3.8f, 14.1f), (36.0f, 61.1f), (83.0f, 84.3f), (96.4f, 118.8f), (135.7f, 156.3f), (174.6f, 195.2f), (214.3f, 236.0f), (266.4f, 267.5f), (286.5f, 307.9f)];

    // On the tank, 3.02 s apart but for his bars, and none between a warp and the end of what he does in the middle, which hangs
    // on how many clouds he ate.
    [Test]
    public void HeSwingsAtTheTankOnlyWhileHeFollowsIt()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var swings = Times(run, "ability", ActionId.Attack);

        Assert.Multiple(() =>
        {
            Assert.That(swings.Where(OutOfTurn), Is.Empty);
            foreach (var (from, until) in SwingsWhile)
            {
                var these = swings.Where(at => from <= at && at <= until).ToList();
                Assert.That(these, Is.Not.Empty);
                Assert.That(these.Zip(these.Skip(1), (one, next) => next - one), Has.All.InRange(3.0f, 14f), $"from {from}");
            }
        });
    }

    [Test]
    public void SplittingCryMarksTheTankAsItsBarStarts()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var marked = run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x22" && r["p"].Split(',')[0] == $"0x{LockonId.SplittingCry:X}").ToList();
        Assert.That(marked.Select(r => run.Seats[r["actor"]]), Is.EqualTo(new[] { MainTank, MainTank }));
        Assert.That(marked.Select(Time), Is.EqualTo(new[] { 46.71f, 221.55f }).Within(0.08f));
    }

    [Test]
    public void EveryDashRunsOverWhoStandsInItsWay([Values] AmrPursuit pursuit, [Values(0, 1, 2, 3)] int dash)
    {
        const float firstGoes = 71.46f, apart = 1.425f, showsAfter = 0.8f;
        var goes = firstGoes + dash * apart;
        Vector2 Middle(AmrShishioState state) => (state.NoblePursuit[dash].From + state.NoblePursuit[dash].To) / 2f;
        var run = Broken(PhysRangedDps, AmrShishioPart.NoblePursuit, dash == 0 ? goes - 0.6f : goes - 0.1f, Middle, goes + showsAfter + 0.4f, tweak: o => o.NoblePursuit = pursuit);
        Assert.That(run.Failures.Count(reason => reason.Contains(AmrShishioActions.NoblePursuit.DeathExplanation!)), Is.EqualTo(1));
    }

    private static bool OutOfTurn(float at) => !SwingsWhile.Any(stretch => stretch.From <= at && at <= stretch.Until);

    private static readonly (int Slot, uint Flags, float At)[] MapEffects =
    [
        (MapEffect.Edge, MapEffect.EdgeShows, 12.5f),
        (MapEffect.Floor, MapEffect.Round, 20.17f), (MapEffect.Floor, MapEffect.Square, 46.7f),
        (MapEffect.Floor, MapEffect.Round, 124.72f), (MapEffect.Floor, MapEffect.Square, 156.2f),
        (MapEffect.Floor, MapEffect.Round, 241.80f), (MapEffect.Floor, MapEffect.Square, 267.45f),
        (MapEffect.Floor, MapEffect.Round, 273.45f), (MapEffect.Floor, MapEffect.Square, 307.8f),
    ];

    [Test]
    public void TheFloorIsRoundWhileTheCloudsAreUp()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var seen = run.Rows.Where(r => r["kind"] == "map_effect" && Time(r) > 0.5f).Select(r => (r["id"], r["detail"].Split(' ')[^1], Time(r))).ToList();

        Assert.That(seen.Select(row => (row.Item1, row.Item2)), Is.EqualTo(MapEffects.Select(row => ($"{row.Slot}", $"flags=0x{row.Flags:X}"))));
        Assert.That(seen.Select(row => row.Item3), Is.EqualTo(MapEffects.Select(row => row.At)).Within(0.07f));
    }

    private static readonly AmrShishioPart[] LaterParts = [.. AmrShishioParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AmrShishioPart part)
    {
        var starts = AmrShishioParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts).Order()).Within(0.09f),
                    Natives.Data.ActionName(action) + $" {action}");
            Assert.That(Times(run, "ability", ActionId.Attack).Select(t => t + starts).Where(OutOfTurn), Is.Empty, "swings");
        });
    }

    [Test]
    public void ALaterStartHasTheEdgeFromItsFirstFrame()
    {
        var run = Play(AmrShishioPart.LastLines, Random.Shared.Next(), Rolled, stopAt: 1f);
        Assert.That(run.Rows.Where(r => r["kind"] == "map_effect" && r["id"] == $"{MapEffect.Edge}" && r["detail"].EndsWith($"flags=0x{MapEffect.EdgeShows:X}")).Select(Time),
            Is.EqualTo(new[] { 0f }).Within(0.05f));
    }

    // Six seconds in, a later start stands as the whole fight does then: Shishio, whom he is on, the party and what it carries.
    // Following the tank, he stands near it wherever he came from, and at the second Wail he keeps the way he came.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AmrShishioPart part)
    {
        var seed = Random.Shared.Next();
        var at = AmrShishioParts.FightClock(part) + 6f;
        Stood? whole = null, later = null;
        Play(null, seed, Rolled, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); });
        Play(part, seed, Rolled, stopAt: 6.1f, probe: p => { if (p.Crossed(6f)) later = Look(p); });

        Assert.Multiple(() =>
        {
            if (part is AmrShishioPart.NoblePursuit or AmrShishioPart.Ghosts)
                Assert.That(new[] { later!, whole! }.Select(stood => Vector2.Distance(stood.Shishio, stood.Party[MainTank])), Has.All.LessThan(10f), "Shishio from the tank");
            else
            {
                Assert.That(Vector2.Distance(later!.Shishio, whole!.Shishio), Is.LessThan(0.1f), $"Shishio at {later.Shishio} for {whole.Shishio}");
                if (part != AmrShishioPart.SecondWail)
                    Assert.That(MathF.Abs(MathF.IEEERemainder(later.Facing - whole.Facing, MathF.Tau)), Is.LessThan(0.1f), "his facing");
            }
            Assert.That(later!.Target, Is.EqualTo(whole!.Target));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(3f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
        });
    }

    private sealed record Stood(Vector2 Shishio, float Facing, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses);

    private static Stood Look(ScenarioProbe p)
    {
        var shishio = StateOf(p).Shishio!;
        return new Stood(shishio.Position.Flat(), shishio.Rotation, (shishio.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => p.Member(role)!.Position.Flat()),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}")).Order().ToList());
    }

    internal static AmrShishioState StateOf(ScenarioProbe p) => ((AmrShishioScenario)p.Game.ActiveScenario!).LastState!;

    // ---- what each mechanic punishes, one mistake at a time

    private static NegativeRun<AmrShishioScenario> Fight(PartyRole player, AmrShishioPart part, Action<AmrShishioStateOverrides>? tweak = null)
        => Negative<AmrShishioScenario>(player).Overrides<AmrShishioStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    private static NegativeRun<AmrShishioScenario> InsideThePart(PartyRole player, AmrShishioPart part, float at, Vector2 to, Action<AmrShishioStateOverrides>? tweak = null)
        => Fight(player, part, tweak).TeleportAt(at - AmrShishioParts.FightClock(part), to);

    [Test]
    public void AnUncoveredSplittingCryKillsTheTank()
        => Fight(MainTank, AmrShishioPart.NoblePursuit).FreezeAt(50.5f - 45f).WithMitigationChecks().ShouldKill(ActionId.SplittingCry, MainTank);

    [Test]
    public void SplittingCryKillsWhoeverStandsInFrontOfTheTank()
        => InsideThePart(PhysRangedDps, AmrShishioPart.NoblePursuit, 51f, new(0f, -12f)).ShouldKill(ActionId.SplittingCry, PhysRangedDps);

    // Both spreads catch the two of them.
    [Test]
    public void TwoTogetherAtTheSpreadKillEachOther()
        => InsideThePart(RegenHealer, AmrShishioPart.SecondWail, 172.7f, new(-4.5f, -4.5f)).MoveBotAt(172.7f - 156.2f, MainTank, new(-4.5f, -4.5f))
            .ShouldKill(ActionId.UnnaturalAilment, RegenHealer, MainTank);

    [Test]
    public void AStackOneShortKillsWhoTakesItAlone()
        => InsideThePart(PhysRangedDps, AmrShishioPart.SecondWail, 169.0f, new(17f, 0f)).ShouldKill(ActionId.UnnaturalForce, MeleeDpsA);

    [Test]
    public void AnEmptyTowerKillsEveryone()
        => InsideThePart(MeleeDpsA, AmrShishioPart.Ghosts, 211.4f, Vector2.Zero).ShouldKill(ActionId.UnmitigatedExplosion, All);

    // Standing past the round floor's edge, where the square one's corner was.
    [Test]
    public void TheCornersFallAwayWhileTheFloorIsRound()
        => InsideThePart(PhysRangedDps, AmrShishioPart.FirstClouds, 21f, new(18f, 18f)).ShouldKill(TheEnvironment, PhysRangedDps);

    [Test]
    public void TheCornersHoldWhileItIsSquare()
        => Assert.That(Broken(PhysRangedDps, AmrShishioPart.FirstClouds, 19f, _ => new(18f, 18f), 20f, passes: true).Failures, Is.Empty);

    // Who stands where the hit comes takes a Damage Down and nobody else does.
    private static readonly TestCaseData[] LivedThrough =
    [
        Lived("a red line", AmrShishioPart.FirstClouds, 33.6f, _ => Vector2.Zero, 34.85f, AmrShishioActions.RokujoRevel),
        Lived("a cloud gone off beside a line", AmrShishioPart.FirstClouds, 34.8f, BesideOneBlast, 35.9f, AmrShishioActions.LeapingLevin[AmrBreaths.One]),
        Lived("the lightning in front of a cloud", AmrShishioPart.FirstLines, 134.2f, state => state.FirstLines.Clouds.First(cloud => cloud.Eaten is null).Stands * 0.75f, 135.8f,
            AmrShishioActions.LightningBolt),
        Lived("a line of Cloud to Cloud", AmrShishioPart.LastLines, 291.8f, OnTheFirstLine, 292.9f, AmrShishioActions.CloudToCloud[AmrBreaths.Three],
            o => (o.LastLines, o.LastClouds) = (AmrBreaths.Three, AmrBreaths.Two)),
        Lived("behind him at Slither", AmrShishioPart.NoblePursuit, 55.3f, state => (state.Shishio!.Placement() with { Rotation = state.Shishio.Rotation + MathF.PI }).MoveForward(6f).Position.Flat(),
            57.2f, AmrShishioActions.Slither),
        Lived("in the way of Noble Pursuit", AmrShishioPart.NoblePursuit, 70.9f, _ => Vector2.Zero, 72.6f, AmrShishioActions.NoblePursuit),
        Lived("beside a ring he ran through", AmrShishioPart.NoblePursuit, 71.8f, _ => new(-12f, -13f), 72.8f, AmrShishioActions.Levinburst),
        Lived("on a thrall's arm", AmrShishioPart.FirstThralls, 106.0f, state => AmrRevel.Bearing(state.Thralls[0].Safe) * 16f + AmrRevel.Bearing(state.Thralls[0].Safe + 90f) * 9f, 107.75f,
            AmrShishioActions.LeftSwipe),
        Lived("near him at the Eye", AmrShishioPart.SecondWail, 167.9f, _ => new(0f, 11f), 169.9f, AmrShishioActions.Vortex[AmrVortex.OutThenIn].First),
        Lived("far from him after it", AmrShishioPart.SecondWail, 172.2f, _ => new(13f, 0f), 173.6f, AmrShishioActions.Vortex[AmrVortex.OutThenIn].Then),
        Lived("far from him at Thunder Vortex", AmrShishioPart.Ghosts, 218.8f, _ => new(0f, 12f), 220.6f, AmrShishioActions.ThunderVortex),
        Lived("another's ghost", AmrShishioPart.Ghosts, 195.6f, state => state.Ghosts[MainTank]!.Position.Flat(), 196.7f, AmrShishioActions.Reisho),
    ];

    // Clear of the first line and within the reach of one of the clouds it sets off.
    private static Vector2 BesideOneBlast(AmrShishioState state)
    {
        var reach = Geometry.LevinReaches[state.FirstClouds.Breaths];
        var first = state.FirstClouds.Blasts.Where(blast => blast.At < 1.5f).Select(blast => blast.Stands).ToList();
        return Enumerable.Range(0, 72).Select(way => AmrRevel.Bearing(way * 5f) * 16f).First(spot => AmrRevel.FromTheLine(spot, state.FirstClouds.Lines[0]) > 7.5f
            && first.Count(cloud => Vector2.Distance(cloud, spot) < reach - 0.5f) == 1 && first.Count(cloud => Vector2.Distance(cloud, spot) < reach + 0.5f) == 1);
    }

    private static Vector2 OnTheFirstLine(AmrShishioState state) => state.Aims.MinBy(aim => aim.At).From.MoveForward(17f).Position.Flat();

    private static TestCaseData Lived(string name, AmrShishioPart part, float at, Func<AmrShishioState, Vector2> to, float until, EnemyAction action, Action<AmrShishioStateOverrides>? tweak = null)
        => new TestCaseData(part, at, to, until, action, tweak).SetArgDisplayNames(name);

    [TestCaseSource(nameof(LivedThrough))]
    public void AMistakeLivedThroughLeavesADamageDown(AmrShishioPart part, float at, Func<AmrShishioState, Vector2> to, float until, EnemyAction action, Action<AmrShishioStateOverrides>? tweak)
    {
        var run = Broken(PhysRangedDps, part, at, to, until, tweak: tweak);
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]).ToList(), Is.EqualTo(new[] { PhysRangedDps }), "who takes a Damage Down");
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AmrShishioActions.DamageDownLasts).Within(0.1f));
        var hits = run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{action.ActionId}").Select(Time).ToList();
        Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.MagicVulnerabilityUp}" && hits.Any(hit => MathF.Abs(hit - Time(r)) < 0.1f)), Is.Empty, "a vulnerability the Wail would kill on");
        Assert.That(run.Failures, Is.EqualTo(new[] { $"Ranged: {action.DeathExplanation}" }));
    }

    // ---- helpers

    // The player is put there on the frame the clock passes `at`, and stands still from then on.
    private static Played Broken(PartyRole player, AmrShishioPart part, float at, Func<AmrShishioState, Vector2> to, float until, bool passes = false, Action<AmrShishioStateOverrides>? tweak = null)
    {
        var starts = AmrShishioParts.FightClock(part);
        return Play(part, Random.Shared.Next(), o => { Rolled(o); tweak?.Invoke(o); }, player, [new Takeover(at - starts - 0.02f, null)], until - starts, passes: passes,
            probe: p => { if (p.Crossed(at - starts)) p.Member(player)!.SetPosition(new Placement(to(StateOf(p)).OnTheFloor(), 0f)); });
    }

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<string> Failures);

    internal static Played Play(AmrShishioPart? part, int seed, Action<AmrShishioStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true, int strat = 0)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AmrShishioScenario), strat, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = !passes,
            Overrides = overrides =>
            {
                var o = (AmrShishioStateOverrides)overrides;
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

    internal static List<float> Times(Played run, string kind, uint actionId)
        => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    internal static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
