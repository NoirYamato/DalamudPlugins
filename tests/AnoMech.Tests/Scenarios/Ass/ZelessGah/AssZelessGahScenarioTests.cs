using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ass.ZelessGah;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Ass.ZelessGah.AssZelessGahConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins what a player can pick: orange arrows in the
// south and blue in the north, both side balls to the middle row; the strikes on the tank and the ranged; the first fonts in
// the north, so the orange wires first, one to four going tank, healer, melee, ranged both times; the inner rods first; the
// middle font along its row; the last strikes on the healer and the melee.
public class AssZelessGahScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AssZelessGahStateOverrides o)
    {
        (o.SouthArrows, o.NorthArrows, o.SideBalls) = (AssArrows.Orange, AssArrows.Blue, AssSideBalls.BothToTheMiddle);
        (o.FirstStrikes[MainTank], o.FirstStrikes[PhysRangedDps]) = (AssStrike.First, AssStrike.Second);
        o.FirstFonts = AssFontSide.North;
        for (var number = 0; number < All.Length; number++) o.FirstNumbers[All[number]] = o.LastNumbers[All[number]] = (AssNumber)number;
        o.FirstRods = AssRodPair.Inner;
        (o.OwnPortals[MainTank], o.OwnPortals[MeleeDpsA]) = (AssOwnPortal.OuterNorth, AssOwnPortal.InnerNorth);
        (o.OwnPortals[RegenHealer], o.OwnPortals[PhysRangedDps]) = (AssOwnPortal.InnerSouth, AssOwnPortal.OuterSouth);
        o.MiddleFont = AssMiddleFont.AlongTheRow;
        (o.LastStrikes[RegenHealer], o.LastStrikes[MeleeDpsA]) = (AssStrike.First, AssStrike.Second);
    }

    private static void ToTheEnrage(AssZelessGahStateOverrides o)
    {
        Rolled(o);
        o.LastWires = AssLastWires.Played;
    }

    // ---- the timeline

    private const float HeFalls = 295.6f;

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (ActionId.ShowOfStrength, true, [10.90f, 124.36f, 238.55f, 321.30f]),
        (ActionId.InfernBrand, true, [24.10f, 77.03f, 137.58f, 198.86f, 251.74f]),
        (ActionId.CrypticPortal, true, [31.25f, 206.02f]),
        (ActionId.FiresteelStrike, true, [41.42f, 216.21f]),
        (ActionId.FirstStrike, false, [46.56f, 221.31f]),
        (ActionId.SecondStrike, false, [48.07f, 222.79f]),
        (ActionId.Burn, false, Times(4, 47.64f)),
        (ActionId.BlessedBeacon, true, [51.14f, 225.87f]),
        (ActionId.FirstBeacon, false, [56.48f, 231.15f]),
        (ActionId.SecondBeacon, false, [58.67f, 233.42f]),
        (ActionId.FiresteelFracture, true, [63.80f, 114.94f, 185.43f, 312.20f]),
        (ActionId.CrypticFlames, true, [84.19f, 268.10f]),
        (ActionId.WarpToTheMiddle, false, [99.35f, 152.89f, 297.47f]),
        (ActionId.CastShadow, true, [101.76f, 299.90f]),
        (ActionId.FirstShadow, true, [.. Times(6, 101.76f), .. Times(6, 299.90f)]),
        (ActionId.SecondShadow, true, [.. Times(6, 101.76f), .. Times(6, 299.90f)]),
        // Two of the northern wall's, three of the western, and the three the portals moved, each both ways.
        (ActionId.BlazingBenifice, false, [.. Times(2, 105.87f), .. Times(3, 117.84f), .. Times(6, 222.43f)]),
        (ActionId.InfernWave, true, [145.75f, 259.93f]),
        (ActionId.Banishment, true, [154.09f]),
        (ActionId.InfernWard, true, [162.27f]),
        (ActionId.LasersOn, false, [167.58f]),
        (ActionId.InfernWaveCone, false, [.. Times(4, 174.10f), .. Times(4, 182.08f), .. Times(2, 280.28f), .. Times(2, 290.25f), .. Times(2, 300.30f), .. Times(2, 310.30f)]),
        (ActionId.PureFire, true, [288.23f]),
        (ActionId.PureFirePuddle, true, Times(4, 292.03f)),
        (ActionId.TrespassersPyre, true, []),
        (ActionId.WireFailure, false, []),
        (ActionId.BigBurst, false, []),
        (ActionId.Brandfire, false, []),
    ];

    private static float[] Times(int count, float at) => [.. Enumerable.Repeat(at, count)];

    [Test]
    public void EveryCastComesAtItsTime([Values] AssLastWires last)
    {
        var run = Play(null, Random.Shared.Next(), last == AssLastWires.Played ? ToTheEnrage : Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at.Where(t => last == AssLastWires.Played || t < HeFalls)).Within(0.07f),
                    Natives.Data.ActionName(action) + $" {action}");
            Assert.That(Times(run, "ability", ActionId.CutAWire), Has.Count.EqualTo(last == AssLastWires.Played ? 16 : 8), "wires cut");
        });
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.ForbiddenPassage, 35.98f, 14f, 4),
        (StatusId.MagicVulnerabilityUp, 47.86f, 12f, 1),
        (StatusId.MagicVulnerabilityUp, 49.37f, 12f, 1),
        (StatusId.MagicVulnerabilityUp, 57.28f, 5f, 1),
        (StatusId.MagicVulnerabilityUp, 59.47f, 5f, 1),
        (StatusId.OwnPortal, 158.07f, 18f, 4),
        (StatusId.CallOfThePortal, 158.07f, 12f, 4),
        (StatusId.RiteOfPassage, 158.07f, 20f, 4),
        (StatusId.ForbiddenPassageFromTheStart, 169.46f, 3f, 4),
        (StatusId.MagicVulnerabilityUp, 174.10f, 2f, 4),
        (StatusId.Stun, 175.08f, 5.04f, 4),
        (StatusId.ForbiddenPassageFromTheStart, 178.11f, 3f, 4),
        (StatusId.MagicVulnerabilityUp, 182.08f, 2f, 4),
        (StatusId.ForbiddenPassage, 210.62f, 14f, 4),
        .. Enumerable.Range(0, 4).SelectMany(number => new (ushort, float, float, int)[]
        {
            ((ushort)(StatusId.FirstBrand + number), 84.10f, 11f, 1), ((ushort)(StatusId.FirstFlame + number), 95.11f, 22f, 1),
            ((ushort)(StatusId.FirstBrand + number), 268.02f, 11f, 1), ((ushort)(StatusId.FirstFlame + number), 279.02f, 37f, 1),
        }),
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
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.07f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at}");
                Assert.That(given.Select(Lasts), Has.All.EqualTo(lasts).Within(0.1f), $"{status} at {at}");
            }
        });
    }

    // A Forbidden Passage goes before it has run out, a struck player keeps the time it was struck with whatever hits it next, and
    // a rod's light goes with its wave.
    [Test]
    public void WhatGoesBeforeItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        List<float> Gone(ushort status, Func<string, bool> holder) => run.Rows.Where(r => r["kind"] == "status_lose" && r["id"] == $"{status}" && holder(r["actor"])).Select(Time).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(Gone(StatusId.ForbiddenPassage, run.Seats.ContainsKey), Is.EqualTo(new[] { 48.35f, 48.35f, 48.35f, 48.35f, 222.99f, 222.99f, 222.99f, 222.99f }).Within(0.07f));
            Assert.That(Gone(StatusId.MagicVulnerabilityUp, actor => run.Seats.GetValueOrDefault(actor, MeleeDpsA) == MainTank).First(), Is.EqualTo(59.86f).Within(0.07f), "the first struck");
            Assert.That(Gone(StatusId.MagicVulnerabilityUp, actor => run.Seats.GetValueOrDefault(actor, MeleeDpsA) == PhysRangedDps).First(), Is.EqualTo(61.37f).Within(0.07f), "the second");
            Assert.That(Gone(StatusId.InfernBrand, actor => !run.Seats.ContainsKey(actor)).Where(at => at is > 120f and < 182.3f), Is.EqualTo(new[] { 174.10f, 174.10f, 182.08f, 182.08f }).Within(0.07f), "the rods");
        });
    }

    // He stands in the middle for Cast Shadow and through Banishment, whoever is in reach.
    [Test]
    public void HeDoesNotSwingAsHeStandsInTheMiddle()
    {
        var swings = Times(Play(null, Random.Shared.Next(), Rolled), "ability", ActionId.Attack);

        Assert.That(swings.Where(at => at is > 99.35f and < 109.5f or > 152.89f and < 190.9f), Is.Empty);
        Assert.That(swings, Has.Some.InRange(109.5f, 114.9f).And.Some.InRange(191f, 198f));
    }

    private static readonly AssZelessGahPart[] LaterParts = [.. AssZelessGahParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AssZelessGahPart part)
    {
        var starts = AssZelessGahParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), ToTheEnrage);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.08f),
                    Natives.Data.ActionName(action) + $" {action}");
        });
    }

    // Six seconds in a later start stands as the whole fight does then: him, whom he is on, the party and what it carries.
    // Following the tank, he stands near it wherever he came from.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AssZelessGahPart part)
    {
        var seed = Random.Shared.Next();
        var at = AssZelessGahParts.FightClock(part) + 6f;
        Stood? whole = null, later = null;
        Play(null, seed, Rolled, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); });
        Play(part, seed, Rolled, stopAt: 6.1f, probe: p => { if (p.Crossed(6f)) later = Look(p); });

        Assert.Multiple(() =>
        {
            Assert.That(new[] { later!, whole! }.Select(stood => Vector2.Distance(stood.ZelessGah, stood.Party[MainTank])), Has.All.LessThan(13f), "him from the tank");
            Assert.That(later!.Target, Is.EqualTo(whole!.Target));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(1.5f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
        });
    }

    private sealed record Stood(Vector2 ZelessGah, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses);

    private static Stood Look(ScenarioProbe p)
    {
        var him = State(p).ZelessGah!;
        return new Stood(Flat(him.Position), (him.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => Flat(p.Member(role)!.Position)),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}")).Order().ToList());
    }

    internal static AssZelessGahState State(ScenarioProbe p) => ((AssZelessGahScenario)p.Game.ActiveScenario!).LastState!;

    // ---- the bots' clean run, whatever is rolled

    [Test]
    public void EachPlayerCutsTheTwoWiresOfItsNumber([Values] AssFontSide fonts)
    {
        var run = Play(AssZelessGahPart.SecondBrand, Random.Shared.Next(), o =>
        {
            Rolled(o);
            o.FirstFonts = fonts;
        }, stopAt: 45f);
        var cuts = run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{ActionId.CutAWire}").OrderBy(Time).ToList();

        Assert.That(cuts.Select(r => run.Seats[r["target"]]), Is.EqualTo(All.Concat(All)), "one to four, each colour");
        Assert.That(cuts.Take(4).Select(Time), Has.All.LessThan(105.87f - 75.4f), "the first colour before the first fonts");
        Assert.That(cuts.Skip(4).Select(Time), Has.All.LessThan(117.11f - 75.4f), "the other before the Flames run out");
    }

    // The catalog's sunny days play the settings as they come, where he falls before his last wires matter.
    [Test]
    public void ThePartyCutsItsLastWiresOnAnyRoll()
    {
        foreach (var _ in Enumerable.Range(0, Math.Max(10, TestContext.Parameters.Get("SunnySeeds", 0))))
            Play(AssZelessGahPart.FifthBrand, Random.Shared.Next(), o => o.LastWires = AssLastWires.Played);
    }

    // ---- what each mechanic punishes, one mistake at a time

    private static NegativeRun<AssZelessGahScenario> Fight(PartyRole player, AssZelessGahPart part, Action<AssZelessGahStateOverrides>? tweak = null)
        => Negative<AssZelessGahScenario>(player).Overrides<AssZelessGahStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    private static NegativeRun<AssZelessGahScenario> InsideThePart(PartyRole player, AssZelessGahPart part, float at, Vector2 to, Action<AssZelessGahStateOverrides>? tweak = null)
        => Fight(player, part, tweak).TeleportAt(at - AssZelessGahParts.FightClock(part), to);

    [Test]
    public void AnUncoveredFractureKillsTheTank()
        => Fight(MainTank, AssZelessGahPart.FirstBrand).FreezeAt(64f - 22.5f).WithMitigationChecks().ShouldKill(ActionId.FiresteelFracture, MainTank);

    // The healer leaves the ranged on its own.
    [Test]
    public void ABeaconWithNobodyInFrontKillsWhoeverHeJumpedOn()
        => Fight(RegenHealer, AssZelessGahPart.FirstBrand).FreezeAt(58.4f - 22.5f)
            .At(58.4f - 22.5f, p => Stand(p, RegenHealer, -Flat(p.Member(PhysRangedDps)!.Position))).ShouldKill(ActionId.SecondBeacon, PhysRangedDps);

    // Caught in the first strike, the melee is as vulnerable as the one he jumped on, whom it then stands in front of.
    [Test]
    public void WhoeverWasCaughtInAStrikeDoesNotLiveThroughABeacon()
    {
        var clearOfTheBalls = Vector2.Zero;
        Fight(MeleeDpsA, AssZelessGahPart.FirstBrand).FreezeAt(46f - 22.5f)
            .At(46.5f - 22.5f, p =>
            {
                clearOfTheBalls = Flat(p.Member(MeleeDpsA)!.Position);
                Stand(p, MeleeDpsA, Flat(p.Member(MainTank)!.Position) + new Vector2(0f, 6f));
            })
            .At(47f - 22.5f, p => Stand(p, MeleeDpsA, clearOfTheBalls))
            .At(56.3f - 22.5f, p => Stand(p, MeleeDpsA, Vector2.Lerp(Flat(State(p).ZelessGah!.Position), Flat(p.Member(MainTank)!.Position), 0.7f)))
            .ShouldKill(ActionId.FirstBeacon, MeleeDpsA);
    }

    // The melee and the healer both behind it.
    [Test]
    public void ATankInFrontOfBothBeaconsDies()
        => Fight(MainTank, AssZelessGahPart.FourthBrand).FreezeAt(231.1f - 197.3f)
            .At(231.1f - 197.3f, BothBehindTheTank).At(233.35f - 197.3f, BothBehindTheTank).ShouldKill(ActionId.SecondBeacon, MainTank);

    [Test]
    public void ATankUnderItsInvulnerabilityTakesBothBeacons()
        => Play(AssZelessGahPart.FourthBrand, Random.Shared.Next(), Rolled, MainTank, [new Takeover(231f - 197.3f, null)], 234.5f - 197.3f, probe: p =>
        {
            if (p.Crossed(231.1f - 197.3f)) p.Member(MainTank)!.AddStatus(TankPresses.InvulnerabilityStatuses[0], 10f);
            if (p.Crossed(231.1f - 197.3f) || p.Crossed(233.35f - 197.3f)) BothBehindTheTank(p);
        });

    private static void BothBehindTheTank(ScenarioProbe p)
    {
        var him = Flat(State(p).ZelessGah!.Position);
        var way = Vector2.Normalize(-him);
        foreach (var (role, far) in new[] { (MainTank, 7f), (MeleeDpsA, 10f), (RegenHealer, 11f), (PhysRangedDps, 14f) }) Stand(p, role, him + way * far);
    }

    [Test]
    public void ARodsTwoConesOnOnePlayerKill()
        => InsideThePart(PhysRangedDps, AssZelessGahPart.ThirdBrand, 173.8f, new(0.5f, 16f)).ShouldKill(ActionId.InfernWaveCone, RegenHealer, PhysRangedDps);

    // Whoever never rode the floor portal.
    [Test]
    public void ACallOfThePortalRunningOutKills()
        => InsideThePart(PhysRangedDps, AssZelessGahPart.ThirdBrand, 168f, new(0f, 14f)).ShouldKill(ActionId.Brandfire, PhysRangedDps);

    // The ranged's fourth wire ahead of everyone's.
    [Test]
    public void AWireOutOfOrderKillsEveryone()
        => Fight(PhysRangedDps, AssZelessGahPart.SecondBrand).FreezeAt(95.3f - 75.4f)
            .At(95.4f - 75.4f, p => Stand(p, PhysRangedDps, new(State(p).FirstWires.Single(wire => wire is { Colour: AssWireColour.Orange, Number: AssNumber.Fourth }).At, 0f)))
            .ShouldKill(ActionId.BigBurst, All);

    // The ranged never cuts its blue wire.
    [Test]
    public void AFlameRunningOutKillsEveryone()
        => Fight(PhysRangedDps, AssZelessGahPart.SecondBrand).FreezeAt(109.4f - 75.4f).ShouldKill(ActionId.BigBurst, All);

    private static void Stand(ScenarioProbe p, PartyRole role, Vector2 at) => p.Member(role)!.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), 0f));

    // Who stands where the hit comes takes a Damage Down and nobody else does.
    private static readonly TestCaseData[] LivedThrough =
    [
        // The southern upright portal's arrows are orange, so its ball ends by the eastern wall.
        Lived("a ball of fire", PhysRangedDps, AssZelessGahPart.FirstBrand, 47.5f, new(13f, 18f), 49f, AssZelessGahActions.Burn),
        Lived("Pure Fire's puddle", PhysRangedDps, AssZelessGahPart.FifthBrand, 294f, new(9f, 9f), 296.2f, AssZelessGahActions.PureFire),
    ];

    private static TestCaseData Lived(string name, PartyRole player, AssZelessGahPart part, float at, Vector2 to, float until, EnemyAction action)
        => new TestCaseData(player, part, at, to, until, action).SetArgDisplayNames(name);

    [TestCaseSource(nameof(LivedThrough))]
    public void AMistakeLivedThroughLeavesADamageDown(PartyRole player, AssZelessGahPart part, float at, Vector2 to, float until, EnemyAction action)
    {
        var run = Broken(player, part, at, to, until);
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]).ToList(), Is.EqualTo(new[] { player }), "who takes a Damage Down");
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AssZelessGahActions.DamageDownLasts).Within(0.1f));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"{SettingsGrid.RoleLabel(player, PartySeats.Light)}: {action.DeathExplanation}" }));
    }

    // The middle column, on the tank's own side of the blue wires.
    [Test]
    public void AFontsLineLeavesADamageDown()
    {
        var starts = AssZelessGahParts.FightClock(AssZelessGahPart.SecondBrand);
        var run = Play(AssZelessGahPart.SecondBrand, Random.Shared.Next(), Rolled, MainTank, [new Takeover(105.7f - starts, null)], 106.8f - starts, passes: false, probe: p =>
        {
            if (p.Crossed(105.8f - starts)) Stand(p, MainTank, new(0f, MathF.Sign(p.Member(MainTank)!.Position.Z) * 12f));
        });
        Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").Select(r => run.Seats[r["actor"]]), Is.EqualTo(new[] { MainTank }));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"Tank: {AssZelessGahActions.BlazingBenifice.DeathExplanation}" }));
    }

    [Test]
    public void WhoeverStandsByAFiresteelStrikeIsThrownIntoTheFire()
    {
        var landed = Vector2.Zero;
        var starts = AssZelessGahParts.FightClock(AssZelessGahPart.FirstBrand);
        var run = Play(AssZelessGahPart.FirstBrand, 1, Rolled, MeleeDpsA, [new Takeover(46f - starts, null)], 49.5f - starts, passes: false, probe: p =>
        {
            if (p.Crossed(46.5f - starts)) Stand(p, MeleeDpsA, Flat(p.Member(MainTank)!.Position) + new Vector2(0f, 6f));
            if (p.Crossed(49.4f - starts)) landed = Flat(p.Member(MeleeDpsA)!.Position);
        });
        Assert.That(run.Failures, Does.Contain($"Melee: {AssZelessGahActions.FirstStrike.DeathExplanation}"));
        Assert.That(MathF.Min(15f - MathF.Abs(landed.X), 20f - MathF.Abs(landed.Y)), Is.InRange(-0.6f, 0f), $"landed at {landed}");
        Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.BurnsInTheFire}").Select(r => run.Seats[r["actor"]]), Is.EqualTo(new[] { MeleeDpsA }));
        Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.MagicVulnerabilityUp}" && Time(r) < 47.9f - starts).Select(r => run.Seats[r["actor"]]),
            Is.EquivalentTo(new[] { MainTank, MeleeDpsA }));
    }

    // One Flame runs out, on the ranged who never cut its blue wire.
    [Test]
    public void AFlameThatRunsOutBurstsOnce()
    {
        var starts = AssZelessGahParts.FightClock(AssZelessGahPart.SecondBrand);
        var run = Play(AssZelessGahPart.SecondBrand, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(109.4f - starts, null)], 118.5f - starts, passes: false);
        Assert.That(Times(run, "ability", ActionId.BigBurst), Is.EqualTo(new[] { 117.11f - starts }).Within(0.1f));
    }

    [Test]
    public void ARedLaserStunsWhoeverTouchesIt()
    {
        var run = Broken(PhysRangedDps, AssZelessGahPart.ThirdBrand, 173f, new(5f, 10f), 173.5f);
        Assert.That(run.Rows.Where(r => r["kind"] == "cast" && r["id"] == $"{ActionId.TrespassersPyre}").Select(r => run.Seats[r["target"]]), Is.EqualTo(new[] { PhysRangedDps }));
        Assert.That(run.Failures, Is.EqualTo(new[] { "Ranged: touched a red laser" }));
    }

    // From its map effect on, which a later start finds sent.
    [TestCase(AssZelessGahPart.Pull, 16.4f)]
    [TestCase(AssZelessGahPart.ThirdBrand, 0f)]
    public void TheFireShowsOnce(AssZelessGahPart part, float at)
    {
        var run = Play(part, Random.Shared.Next(), Rolled, stopAt: 18f);
        Assert.That(run.Rows.Where(r => r["kind"] == "map_effect" && r["id"] == $"{MapEffect.Edge}" && r["detail"].EndsWith($"flags=0x{MapEffect.EdgeBurns:X}")).Select(Time),
            Is.EqualTo(new[] { at }).Within(0.05f));
    }

    [Test]
    public void TheEdgeDoesNothingBeforeItBurns()
        => Assert.That(Broken(PhysRangedDps, AssZelessGahPart.Pull, 6f, new(16f, 0f), 10f, back: 8f).Failures, Is.Empty);

    // The fire round the floor kills nobody: it burns while stood in and for a while after, and the run is failed.
    [Test]
    public void TheFireRoundTheFloorBurnsWhoeverStandsInIt()
    {
        var run = Broken(PhysRangedDps, AssZelessGahPart.Pull, 18f, new(16f, 0f), 22f, back: 20f);
        List<float> Rows(string kind, ushort status) => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{status}").Select(Time).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(Rows("status_gain", StatusId.BurnsInTheFire), Is.EqualTo(new[] { 18f }).Within(0.1f));
            Assert.That(Rows("status_lose", StatusId.BurnsInTheFire), Is.EqualTo(new[] { 20f }).Within(0.1f));
            Assert.That(Rows("status_gain", StatusId.BurnsOutOfTheFire), Is.EqualTo(new[] { 20f }).Within(0.1f));
            Assert.That(run.Failures, Is.EqualTo(new[] { "Ranged: burned in the fire round the floor" }));
        });
    }

    // ---- helpers

    private static Played Broken(PartyRole player, AssZelessGahPart part, float at, Vector2 to, float until, float? back = null)
    {
        var starts = AssZelessGahParts.FightClock(part);
        List<Takeover> takeovers = [new Takeover(at - starts, to)];
        if (back is { } again) takeovers.Add(new Takeover(again - starts, Vector2.Zero));
        return Play(part, Random.Shared.Next(), Rolled, player, takeovers, until - starts, passes: false);
    }

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<string> Failures);

    internal static Played Play(AssZelessGahPart? part, int seed, Action<AssZelessGahStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AssZelessGahScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = !passes,
            Overrides = overrides =>
            {
                var o = (AssZelessGahStateOverrides)overrides;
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

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
