using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ass.Gladiator;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Ass.Gladiator.AssGladiatorConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins every roll: the mirages glow once and
// twice, west to east; the healer holds the stack and the melee the puddle, spreads first, two glows on the ring; the first
// heads, then the second; Gilded twice on the tank, Silvered twice on the healer; circles and towers start north and south;
// the tank and the melee are First in Line.
//
//   phase     the strat and the fight
//   28 - 41   the mirages from the north: ahead of them at 38.6, behind them at 40.6
//   67.6      Sculptor's Passion through the four in a line
//   101 - 115 the ring, the spreads at 111.0 and the stack with the puddle at 114.0
//   141 - 154 the first heads, the walls' lines at 151.3 and 153.3
//   173 - 189 the Fates, the flames at 185.7, the lines at 186.4 and 188.4
//   214 - 224 the chains and the circles
//   228 - 239 the towers and the Screams
public class AssGladiatorScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AssGladiatorStateOverrides o)
    {
        o.Specters1 = o.Specters2 = o.Specters3 = o.Specters4 = AssSpecterGlows.OneAndTwo;
        o.Curse[MainTank] = AssCurse.SpreadAlone;
        o.Curse[RegenHealer] = AssCurse.Stack;
        o.Curse[MeleeDpsA] = AssCurse.Puddle;
        o.Curse[PhysRangedDps] = AssCurse.SpreadAlone;
        o.SpreadsFirst = true;
        o.Ring = AssGlows.Two;
        o.Hateful = AssVisagesPick.First;
        o.Accursed = AssVisagesPick.Second;
        o.Fate[MainTank] = AssFate.GildedTwice;
        o.Fate[RegenHealer] = AssFate.SilveredTwice;
        o.Fate[MeleeDpsA] = o.Fate[PhysRangedDps] = AssFate.OneOfEach;
        o.FirstCircles = o.FirstTowers = AssAxis.NorthSouth;
        o.Line[MainTank] = o.Line[MeleeDpsA] = AssLine.First;
        o.Line[RegenHealer] = o.Line[PhysRangedDps] = AssLine.Second;
    }

    // ---- the timeline

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (ActionId.FlashOfSteel, true, [6.80f, 116.90f, 157.25f, 192.34f, 240.83f, 314.80f]),
        (ActionId.SpecterOfMight, true, [19.94f, 39.09f, 256.00f, 275.15f]),
        (ActionId.RushOfMightOneGlow, true, [28.11f, 47.26f, 264.15f, 283.39f]),
        (ActionId.RushOfMightTwoGlows, true, [28.11f, 47.26f, 264.15f, 283.39f]),
        (ActionId.RushOfMightAhead, true, [28.11f, 28.11f, 47.26f, 47.26f, 264.15f, 264.15f, 283.39f, 283.39f]),
        (ActionId.RushOfMightBehind, true, [28.11f, 28.11f, 47.26f, 47.26f, 264.15f, 264.15f, 283.39f, 283.39f]),
        (ActionId.PassionGoesAt, false, [62.25f, 298.40f]),
        (ActionId.SculptorsPassionBar, true, [62.31f, 298.46f]),
        (ActionId.SculptorsPassion, false, [67.57f, 303.72f]),
        (ActionId.MightySmite, true, [77.77f]),
        (ActionId.CurseOfTheFallen, true, [90.92f]),
        (ActionId.ToTheMiddle, false, [98.04f, 132.11f, 207.54f, 225.87f]),
        (ActionId.RingOfMightOutTwoGlows, true, [100.75f]),
        (ActionId.RingOfMightInTwoGlows, true, [100.80f]),
        (ActionId.EchoOfTheFallen, false, [110.99f, 110.99f, 110.99f, 110.99f]),
        (ActionId.ThunderousEcho, false, [113.99f]),
        (ActionId.LingeringEchoes, false, [113.99f, 115.06f, 116.13f, 117.20f, 118.27f]),
        (ActionId.HatefulVisage, true, [134.35f]),
        (ActionId.WrathOfRuin, true, [139.47f, 174.54f]),
        (ActionId.GoldenFlame, true, [141.52f, 141.52f, 141.52f, 141.52f, 176.58f, 176.58f, 176.58f, 176.58f]),
        (ActionId.SilverFlame, true, [141.52f, 141.52f, 141.52f, 141.52f, 176.58f, 176.58f, 176.58f, 176.58f]),
        (ActionId.RackAndRuin, true, [.. Eight(147.85f), .. Eight(149.85f), .. Eight(182.91f), .. Eight(184.92f)]),
        (ActionId.NothingBesideRemains, true, [148.12f, 148.12f, 148.12f, 148.12f, 183.19f, 183.19f, 183.19f, 183.19f]),
        (ActionId.AccursedVisage, true, [169.41f]),
        (ActionId.CurseOfTheMonument, true, [209.73f]),
        (ActionId.SunderedRemains, true, [214.90f, 215.53f, 215.53f, 216.11f, 216.11f, 216.73f, 216.73f, 217.31f, 217.31f]),
        (ActionId.ColossalWreck, true, [228.21f]),
        (ActionId.Explosion, true, [228.21f, 228.21f, 232.23f, 232.23f]),
        (ActionId.ScreamOfTheFallen, false, [233.87f, 233.87f, 237.87f, 237.87f]),
    ];

    private static float[] Eight(float at) => [.. Enumerable.Repeat(at, 8)];

    // What shows where a cast hits goes by the cast, not by the facing.
    [Test]
    public void WhatHitsBehindGoesOutThatWay()
        => Assert.That(Play(null, Random.Shared.Next()).Rows.TurnedFromTheFacing(ActionId.RushOfMightBehind, ActionId.SilverFlame),
            Is.Not.Empty.And.All.EqualTo(MathF.PI).Within(0.01f));

    [Test]
    public void EveryCastComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.07f), Natives.Data.ActionName(action) + $" {action}");
            Assert.That(Times(run, "ability", ActionId.MassiveExplosion), Is.Empty);
            Assert.That(Times(run, "ability", ActionId.ChainsOfResentment), Is.Empty);
        });
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.EchoOfTheFallen, 96.99f, 14f, 4),
        (StatusId.ThunderousEcho, 96.99f, 17f, 1),
        (StatusId.LingeringEchoes, 96.99f, 17f, 1),
        (StatusId.GildedFate, 173.50f, 17f, 3),
        (StatusId.SilveredFate, 173.50f, 17f, 3),
        (StatusId.ChainsOfResentment, 214.68f, 30f, 4),
        (StatusId.FirstInLine, 214.81f, 19f, 2),
        (StatusId.SecondInLine, 214.81f, 23f, 2),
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
        });
    }

    private static readonly AssGladiatorPart[] LaterParts = [.. AssGladiatorParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AssGladiatorPart part)
    {
        var starts = AssGladiatorParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.08f),
                    Natives.Data.ActionName(action) + $" {action}");
        });
    }

    // Two seconds in, a later start stands as the whole fight does then: the boss, whom he is on, the party and what it carries.
    // He starts it in the middle, where following the tank round leaves him a yalm or two off.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AssGladiatorPart part)
    {
        var seed = Random.Shared.Next();
        var at = AssGladiatorParts.FightClock(part) + 2f;
        Stood? whole = null, later = null;
        Play(null, seed, Rolled, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); });
        Play(part, seed, Rolled, stopAt: 2.1f, probe: p => { if (p.Crossed(2f)) later = Look(p); });

        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(later!.Boss, whole!.Boss), Is.LessThan(3f), $"the boss at {later.Boss} for {whole.Boss}");
            Assert.That(MathF.Abs(MathF.IEEERemainder(later.Facing - whole.Facing, MathF.Tau)), Is.LessThan(0.6f), "his facing");
            Assert.That(later.Target, Is.EqualTo(whole.Target));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(1.5f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
        });
    }

    private sealed record Stood(Vector2 Boss, float Facing, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses);

    private static Stood Look(ScenarioProbe p)
    {
        var boss = ((AssGladiatorScenario)p.Game.ActiveScenario!).LastState!.Gladiator!;
        return new Stood(Flat(boss.Position), boss.Rotation, (boss.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => Flat(p.Member(role)!.Position)),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}")).Order().ToList());
    }

    // ---- what each mechanic punishes, one mistake at a time

    private static NegativeRun<AssGladiatorScenario> Fight(PartyRole player, AssGladiatorPart part, Action<AssGladiatorStateOverrides>? tweak = null)
        => Negative<AssGladiatorScenario>(player).Overrides<AssGladiatorStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    // With one glow in the west and two in the east the halves ahead of the mirages meet at (-5.35, 3.55).
    [Test]
    public void ARushAheadOfItsMirageKillsAllButATank()
        => Fight(MeleeDpsA, AssGladiatorPart.Pull).TeleportAt(36f, new(-5f, 12f)).ShouldKill(ActionId.RushOfMightAhead, MeleeDpsA).ShouldKillNoOneElse();

    [Test]
    public void ARushBehindItsMirageKillsWhoStaysThere()
        => Fight(PhysRangedDps, AssGladiatorPart.Pull).TeleportAt(36f, new(-5.4f, -2f)).ShouldKill(ActionId.RushOfMightBehind, PhysRangedDps).ShouldKillNoOneElse();

    [Test]
    public void ATankTakesOneRushAndADamageDown()
        => TakesADamageDown(MainTank, AssGladiatorPart.Pull, 36f, new(-5f, 12f), until: 40f);

    [Test]
    public void APassionOneShortOfFourKills()
        => Fight(PhysRangedDps, AssGladiatorPart.Pull).TeleportAt(66f, new(12f, 0f)).ShouldKill(ActionId.SculptorsPassion, MainTank, RegenHealer, MeleeDpsA);

    [Test]
    public void APassionWithoutTheTankInFrontKillsWhoIs()
        => Fight(MainTank, AssGladiatorPart.Pull).FreezeAt(66f).At(67f, p =>
        {
            var from = Flat(((AssGladiatorScenario)p.Game.ActiveScenario!).LastState!.Gladiator!.Position);
            var healer = Flat(p.Member(RegenHealer)!.Position);
            p.Member(MainTank)!.SetPosition(new Placement((from + (healer - from) * 1.2f).OnTheFloor(), 0f));
        }).ShouldKill(ActionId.SculptorsPassion, MeleeDpsA);

    [Test]
    public void AnUncoveredSmiteKillsTheTank()
        => Fight(MainTank, AssGladiatorPart.Pull).FreezeAt(74f).WithMitigationChecks().ShouldKill(ActionId.MightySmite, MainTank);

    [Test]
    public void TheRingsFirstHitIsInsideItsReach()
        => InsideThePart(PhysRangedDps, AssGladiatorPart.CurseOfTheFallen, 104f, new(9f, 9f)).ShouldKill(ActionId.RingOfMightOutTwoGlows, PhysRangedDps);

    [Test]
    public void TheRingsSecondHitIsOutsideIt()
        => InsideThePart(PhysRangedDps, AssGladiatorPart.CurseOfTheFallen, 108f, new(11f, 11f)).ShouldKill(ActionId.RingOfMightInTwoGlows, PhysRangedDps);

    [Test]
    public void TwoSpreadsTogetherKillBoth()
        => InsideThePart(PhysRangedDps, AssGladiatorPart.CurseOfTheFallen, 110.7f, new(-6f, 6f)).ShouldKill(ActionId.EchoOfTheFallen, PhysRangedDps, RegenHealer).ShouldKillNoOneElse();

    // One flame with no Fate to lift is a Damage Down, two are a death.
    [Test]
    public void OneFlameWithoutAFateLeavesADamageDown()
        => TakesADamageDown(PhysRangedDps, AssGladiatorPart.HatefulVisage, 149f, SingleCell(AssVisagesPick.First, new(1f, 1f)), until: 152f);

    [Test]
    public void TwoFlamesWithoutAFateKill()
        => InsideThePart(PhysRangedDps, AssGladiatorPart.HatefulVisage, 149f, AssVisages.All[0].DoubleCell(new(-1f, -1f)) + new Vector2(2.5f, 2.5f))
            .ShouldKill(ActionId.GoldenFlame, PhysRangedDps);

    [Test]
    public void TwoStandingTogetherAtTheRemainsKillEachOther()
        => InsideThePart(PhysRangedDps, AssGladiatorPart.HatefulVisage, 152.6f, AssVisages.All[0].SafeCell(new(-1f, 1f)) - new Vector2(2f, 2f))
            .ShouldKill(ActionId.NothingBesideRemains, PhysRangedDps, RegenHealer).ShouldKillNoOneElse();

    [Test]
    public void ALineOfRackAndRuinLeavesADamageDown()
        => TakesADamageDown(PhysRangedDps, AssGladiatorPart.HatefulVisage, 153.2f, AssVisages.All[0].SafeCell(new(1f, 1f)) + new Vector2(2.5f, -2.5f), until: 155f);

    [Test]
    public void AFateNoFlameLiftsKills()
        => InsideThePart(PhysRangedDps, AssGladiatorPart.AccursedVisage, 184f, AssVisages.All[1].SafeCell(new(1f, 1f)) + new Vector2(2.5f, 2.5f))
            .TeleportAt(186.9f - AssGladiatorParts.FightClock(AssGladiatorPart.AccursedVisage), AssVisages.All[1].SafeCell(new(1f, 1f)) - new Vector2(2.5f, 2.5f))
            .ShouldDieOfStatus(StatusId.GildedFate, PhysRangedDps);

    // Nobody dies in godmode, so the melee can stand in the middle until the chains run out.
    [Test]
    public void AChainNobodyBreaksHitsBothAsItRunsOut()
    {
        var starts = AssGladiatorParts.FightClock(AssGladiatorPart.CurseOfTheMonument);
        var run = Play(AssGladiatorPart.CurseOfTheMonument, Random.Shared.Next(), Rolled, MeleeDpsA, [new Takeover(214.5f - starts, Vector2.Zero)], 246f - starts, passes: false);
        Assert.That(Times(run, "ability", ActionId.ChainsOfResentment), Is.EqualTo(new[] { 244.68f - starts, 244.68f - starts }).Within(0.07f));
    }

    [Test]
    public void ASunderedCircleLeavesADamageDown()
        => TakesADamageDown(MeleeDpsA, AssGladiatorPart.CurseOfTheMonument, 219f, new(0f, 0f), until: 222.5f);

    [Test]
    public void AnEmptyTowerKillsEveryone()
        => InsideThePart(RegenHealer, AssGladiatorPart.CurseOfTheMonument, 233f, new(12f, 12f)).ShouldKill(ActionId.MassiveExplosion, All);

    [Test]
    public void TwoScreamsTogetherKill()
        => InsideThePart(MeleeDpsA, AssGladiatorPart.CurseOfTheMonument, 233.5f, new(-12f, 0f)).ShouldKill(ActionId.ScreamOfTheFallen, MeleeDpsA, MainTank);

    // 14.2 y from both towers, its burst leaves its vulnerability on both soakers.
    [Test]
    public void SoakersCaughtByAScreamDieInTheirTowers()
        => InsideThePart(MeleeDpsA, AssGladiatorPart.CurseOfTheMonument, 233.5f, new(12f, 0f)).ShouldKill(ActionId.Explosion, RegenHealer, PhysRangedDps);

    // ---- helpers

    private static Vector2 SingleCell(AssVisagesPick heads, Vector2 side)
        => AssVisages.CellsOf(side).First(cell => AssVisages.All[(int)heads].FlamesOver(cell).Count == 1);

    private static NegativeRun<AssGladiatorScenario> InsideThePart(PartyRole player, AssGladiatorPart part, float at, Vector2 to)
        => Fight(player, part).TeleportAt(at - AssGladiatorParts.FightClock(part), to);

    private static void TakesADamageDown(PartyRole player, AssGladiatorPart part, float at, Vector2 to, float until)
    {
        var starts = AssGladiatorParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled, player, [new Takeover(at - starts, to)], until - starts, passes: false);
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]).ToList(), Is.EqualTo(new[] { player }), "who takes a Damage Down");
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AssGladiatorActions.DamageDownLasts).Within(0.1f));
    }

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, AssGladiatorState State);

    internal static Played Play(AssGladiatorPart? part, int seed, Action<AssGladiatorStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true)
    {
        SimTimeline? timeline = null;
        AssGladiatorState? state = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AssGladiatorScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = !passes,
            Overrides = overrides =>
            {
                var o = (AssGladiatorStateOverrides)overrides;
                set?.Invoke(o);
                o.StartFrom = part;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                state ??= ((AssGladiatorScenario)p.Game.ActiveScenario!).LastState;
                foreach (var role in All)
                    if (p.Member(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
            },
        });
        if (passes) Assert.That(run.Passed, run.ToString);
        else Assert.That(run.Failure, Is.Null, run.ToString);
        return new Played(timeline!.Rows, seats, state!);
    }

    internal static List<float> Times(Played run, string kind, uint actionId)
        => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    internal static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
