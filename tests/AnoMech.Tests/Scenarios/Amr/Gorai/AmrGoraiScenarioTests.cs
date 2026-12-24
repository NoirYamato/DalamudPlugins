using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amr.Gorai;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amr.Gorai.AmrGoraiConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins what a player can pick and where the rocks and
// the lanes lie: red then blue; the tank and the ranged with every seal's stacks, the tank and the melee with Cloud to Ground's;
// the lone ball in the north-west; the tank and the healer first at the towers; spreads before stacks; numbers one to four going
// tank, healer, melee, ranged; the orange half in the north, two hands of each colour.
public class AmrGoraiScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AmrGoraiStateOverrides o)
    {
        (o.FirstRocks, o.FirstBallad, o.LastRocks, o.LastBallad) = (AmrRocks.First, AmrBallad.Red, AmrRocks.Second, AmrBallad.Blue);
        o.FirstSparks[MainTank] = o.FirstSparks[PhysRangedDps] = o.LastSparks[MainTank] = o.LastSparks[PhysRangedDps] = AmrSpark.Stack;
        o.LoneBall = AmrCorner.NorthWest;
        for (var seat = 0; seat < All.Length; seat++) (o.FirstHands[All[seat]], o.Numbers[All[seat]]) = ((AmrFirstHand)seat, (AmrNumber)seat);
        (o.Lanes, o.LanesMirrored, o.FirstToGoOff) = (AmrLanes.WestAndEast, false, AmrFirstSparks.Spreads);
        o.LaterSparks[MainTank] = o.LaterSparks[MeleeDpsA] = AmrSpark.Stack;
        (o.OrangeHalf, o.LastHandsMix) = (AmrSide.North, AmrHandsMix.Full);
        (o.LastHands[MainTank], o.LastHands[RegenHealer]) = (AmrLastHand.OrangeOrangeBlue, AmrLastHand.BlueBlueOrange);
        (o.LastHands[MeleeDpsA], o.LastHands[PhysRangedDps]) = (AmrLastHand.OrangeOrangeBlue, AmrLastHand.BlueBlueOrange);
    }

    // ---- the timeline

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (ActionId.Unenlightenment, true, [9.30f, 150.99f, 314.14f]),
        (ActionId.UnenlightenmentHit, false, [14.86f, 156.53f, 319.70f]),
        (ActionId.ToTheMiddle, false, [21.70f, 63.57f, 100.90f, 163.37f, 193.87f, 239.12f, 283.28f]),
        (ActionId.SealOfScurryingSparks, true, [24.05f, 165.59f, 285.51f]),
        (ActionId.TheSealTakesHold, false, [.. Times(2, 28.61f), .. Times(4, 170.16f), .. Times(2, 290.07f)]),
        (ActionId.FlameAndSulphur, true, [30.38f, 291.85f]),
        (ActionId.BrazenBalladRed, true, [39.77f]),
        (ActionId.GrownRock, false, Times(6, 47.81f)),
        (ActionId.WideFireSpread, false, Times(4, 47.81f)),
        (ActionId.StackOfFire, false, [.. Times(2, 48.28f), .. Times(2, 185.81f), .. Times(2, 309.65f)]),
        (ActionId.ImpurePurgation, true, [51.59f]),
        (ActionId.FirstImpureCone, false, Times(4, 55.75f)),
        (ActionId.SecondImpureCone, true, Times(4, 55.75f)),
        (ActionId.Thundercall, true, [65.79f]),
        (ActionId.HumbleHammer, true, [74.66f]),
        (ActionId.HumbleHammerHit, true, [74.66f]),
        (ActionId.ShockBar, true, Times(6, 76.66f)),
        (ActionId.Flintlock, false, [83.14f]),
        (ActionId.FlintlockLine, false, [83.72f]),
        (ActionId.SmallShock, false, [83.86f]),
        (ActionId.LargeShock, false, Times(5, 83.86f)),
        (ActionId.TorchingTorment, true, [89.49f, 227.70f]),
        (ActionId.TorchingTormentHit, false, [95.05f, 233.26f]),
        (ActionId.RousingReincarnation, true, [103.12f]),
        (ActionId.TheHandsTakeHold, false, Times(4, 108.68f)),
        (ActionId.MalformedPrayer, true, [110.46f, 248.68f]),
        (ActionId.PointedPurgation, true, [117.81f]),
        (ActionId.PointedPurgationAgain, false, [131.88f, 137.91f, 143.94f]),
        (ActionId.PurgationCone, false, [.. Times(2, 126.36f), .. Times(2, 132.45f), .. Times(2, 138.49f), .. Times(2, 144.52f)]),
        (ActionId.OrangeBurst, false, [126.50f, 132.53f, 138.55f, 144.57f, .. Times(2, 267.72f), .. Times(2, 270.22f), .. Times(2, 272.14f)]),
        (ActionId.BlueBurst, false, [126.50f, 132.53f, 138.55f, 144.57f, .. Times(2, 267.72f), .. Times(2, 270.22f), .. Times(2, 272.14f)]),
        (ActionId.CloudToGround, true, [171.94f]),
        (ActionId.FirstBolt, true, Times(8, 171.94f)),
        (ActionId.NextBolt, false, [.. Times(8, 180.03f), .. Times(8, 181.10f), .. Times(4, 182.17f), .. Times(4, 183.24f), .. Times(4, 184.31f), .. Times(4, 185.38f)]),
        (ActionId.SpreadOfFire, false, Times(4, 180.81f)),
        (ActionId.FightingSpirits, true, [196.09f]),
        (ActionId.FightingSpiritsHit, true, [196.09f]),
        (ActionId.WorldlyPursuitJump, false, [205.07f, 208.19f, 211.31f, 214.44f, 217.56f]),
        (ActionId.WorldlyPursuitCross, true, [205.07f, 208.19f, 211.31f, 214.44f, 217.56f]),
        (ActionId.MalformedReincarnation, true, [241.34f]),
        (ActionId.TheLastHandsTakeHold, false, Times(4, 246.89f)),
        (ActionId.FlickeringFlame, true, [262.85f]),
        (ActionId.FlickeringLine, true, [.. Times(8, 269.44f), .. Times(8, 271.47f)]),
        (ActionId.BrazenBalladBlue, true, [301.13f]),
        (ActionId.SplitRock, false, Times(6, 309.20f)),
        (ActionId.SplitFireSpread, false, Times(8, 309.20f)),
        (ActionId.OrangeDramaticBurst, false, []),
        (ActionId.BlueDramaticBurst, false, []),
    ];

    private static float[] Times(int count, float at) => [.. Enumerable.Repeat(at, count)];

    [Test]
    public void EveryCastComesAtItsTime([Values(0, 1)] int strat)
    {
        var run = Play(null, Random.Shared.Next(), Rolled, strat: strat);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.07f), $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    // What a bar releases comes when it is over, and the second hits of the pairs when the players expect them.
    [Test]
    public void EveryHitWithABarOfItsOwnComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, at) in new (uint, float[])[]
                     {
                         (ActionId.SecondImpureCone, Times(4, 57.45f)), (ActionId.HumbleHammerHit, [79.36f]), (ActionId.FirstBolt, Times(8, 178.64f)),
                         (ActionId.FightingSpiritsHit, [201.99f]), (ActionId.FlickeringLine, [.. Times(8, 272.64f), .. Times(8, 274.67f)]),
                     })
                Assert.That(Times(run, "ability", action), Is.EqualTo(at).Within(0.35f), $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.Burns, 15.49f, 12f, 4),
        (StatusId.LiveBrazier, 29.20f, 19f, 2),
        (StatusId.FireResistanceDown, 48.28f, 1.96f, 4),
        (StatusId.MagicVulnerabilityUp, 55.75f, 2.96f, 4),
        (StatusId.Minimum, 80.3f, 6f, 1),
        (StatusId.Burns, 95.67f, 12f, 1),
        .. Enumerable.Range(0, 4).SelectMany(wave => new (ushort, float, float, int)[]
        {
            ((ushort)(StatusId.FirstOrangeHand + wave), 108.81f, 20f + 6f * wave, 1), ((ushort)(StatusId.FirstBlueHand + wave), 108.81f, 20f + 6f * wave, 1),
        }),
        .. new[] { 126.36f, 132.45f, 138.49f, 144.52f }.Select(at => (StatusId.MagicVulnerabilityUp, at, 2.96f, 2)),
        (StatusId.Burns, 157.16f, 12f, 4),
        (StatusId.LiveCandle, 170.74f, 10f, 4),
        (StatusId.LiveBrazier, 170.74f, 15f, 2),
        (StatusId.FireResistanceDown, 180.81f, 1.96f, 4),
        (StatusId.FireResistanceDown, 185.81f, 1.96f, 4),
        .. new[] { 206.19f, 209.30f, 212.42f, 215.55f }.Select(at => (StatusId.BluntResistanceDown, at, 13f, 1)),
        (StatusId.Burns, 233.88f, 12f, 1),
        (StatusId.FirstOrangeHand, 247.03f, 23f, 2),
        (StatusId.FirstOrangeHand + 1, 247.03f, 25f, 2),
        (StatusId.FirstOrangeHand + 2, 247.03f, 27f, 2),
        (StatusId.FirstBlueHand, 247.03f, 23f, 2),
        (StatusId.FirstBlueHand + 1, 247.03f, 25f, 2),
        (StatusId.FirstBlueHand + 2, 247.03f, 27f, 2),
        (StatusId.OrangePrayer, 247.03f, 16f, 2),
        (StatusId.BluePrayer, 247.03f, 16f, 2),
        (StatusId.MagicVulnerabilityUp, 267.72f, 0.96f, 4),
        (StatusId.MagicVulnerabilityUp, 270.22f, 0.96f, 4),
        (StatusId.MagicVulnerabilityUp, 272.14f, 0.96f, 4),
        (StatusId.LiveBrazier, 290.65f, 19f, 2),
        (StatusId.FireResistanceDown, 309.65f, 1.96f, 4),
        (StatusId.Burns, 320.33f, 12f, 4),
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
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.08f && MathF.Abs(Lasts(r) - lasts) < 0.1f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at} for {lasts}: " + string.Join(", ", gains.Where(r => r["id"] == $"{status}").Select(r => $"{Time(r)} for {Lasts(r)}")));
            }
        });
    }

    // What he drinks makes him strong, not the party.
    [Test]
    public void DrunkWithPowerIsHisOwn()
    {
        var run = Play(AmrGoraiPart.FightingSpirits, Random.Shared.Next(), stopAt: 12f);
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DrunkWithPower}").ToList();

        Assert.That(given, Has.Count.EqualTo(1));
        Assert.That(run.Seats, Does.Not.ContainKey(given[0]["actor"]));
        Assert.That((Time(given[0]) + AmrGoraiParts.FightClock(AmrGoraiPart.FightingSpirits), Lasts(given[0])), Is.EqualTo((202.37f, 18f)).Within(0.08f));
    }

    // Each player's own reaches him, so that each shows: a source shows only the last tether it is given.
    [TestCase(AmrGoraiPart.FirstReincarnation, 104f)]
    [TestCase(AmrGoraiPart.LastReincarnation, 242f)]
    public void EveryPlayerIsTetheredToHim(AmrGoraiPart part, float at)
    {
        List<(PartyRole?, bool)> tethered = [];
        Play(part, Random.Shared.Next(), stopAt: at + 0.5f - AmrGoraiParts.FightClock(part), probe: p =>
        {
            if (p.Crossed(at - AmrGoraiParts.FightClock(part)))
                tethered = p.World.Children.OfType<SimTether>().Where(tether => tether.IsActive && tether.TetherId == TetherId.Reincarnation)
                    .Select(tether => ((tether.A as ISimPartyMember)?.Role, ReferenceEquals(tether.B, State(p).Gorai))).ToList();
        });

        Assert.That(tethered, Is.EquivalentTo(All.Select(role => ((PartyRole?)role, true))));
    }

    [Test]
    public void TheHammerSlowsTheHealersWalk()
    {
        var starts = AmrGoraiParts.FightClock(AmrGoraiPart.Thundercall);
        Vector2 from = default, to = default;
        Play(AmrGoraiPart.Thundercall, Random.Shared.Next(), Rolled, stopAt: 81f - starts, probe: p =>
        {
            if (p.Crossed(80.4f - starts)) from = At(p, RegenHealer);
            if (p.Crossed(80.9f - starts)) to = At(p, RegenHealer);
        });

        Assert.That(Vector2.Distance(from, to) / 0.5f, Is.EqualTo(AiManager.RunSpeed * 0.75f).Within(0.35f));
    }

    // A hand goes as its own tower's burst shows.
    [Test]
    public void AHandGoesWithItsTower()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            for (var wave = 0; wave < 4; wave++)
                foreach (var first in new[] { StatusId.FirstOrangeHand, StatusId.FirstBlueHand })
                {
                    float[] at = wave == 3 ? [145.22f] : [127.14f + new[] { 0f, 6.03f, 12.05f }[wave], .. Times(2, new[] { 268.36f, 270.86f, 272.78f }[wave])];
                    Assert.That(run.Rows.Where(r => r["kind"] == "status_lose" && r["id"] == $"{first + wave}").Select(Time), Is.EqualTo(at).Within(0.08f), $"{first + wave}");
                }
        });
    }

    // After the first Unenlightenment, and at once in a run that starts past it.
    [Test]
    public void TheFloorChangesOnce([Values] AmrGoraiPart part)
    {
        var run = Play(part, Random.Shared.Next(), stopAt: 20f);
        Assert.That(MapEffects(run, MapEffect.Floor), Is.EqualTo(new[] { (part == AmrGoraiPart.Pull ? 14.78f : 0f, MapEffect.FloorChanges) }).Using(SameBeat));
    }

    [Test]
    public void TheFirstSealsFlamesAndRocksAreGoneByTheLast()
    {
        var up = new List<int>();
        Play(null, Random.Shared.Next(), probe: p =>
        {
            if (p.Crossed(36f) || p.Crossed(294f) || p.Crossed(297f))
                up.Add(p.World.Children.OfType<SimEventObject>().Count(prop => prop is { IsAlive: true, EObjRowId: EObjId.Flame or EObjId.Rock }));
        });
        Assert.That(up, Is.EqualTo(new[] { up[0], 0, up[0] }).And.Not.EqualTo(new[] { 0, 0, 0 }));
    }

    // Each set tower comes up at its own place, and goes with its burst.
    [Test]
    public void TheArenaShowsEverySetTower()
    {
        AmrGoraiState? state = null;
        var run = Play(null, Random.Shared.Next(), probe: p => state ??= State(p));

        Assert.Multiple(() =>
        {
            foreach (var tower in state!.FirstTowers)
            {
                var place = tower.Takes.Colour == AmrColour.Orange ? Corner(tower.Spot) : 4 + Array.IndexOf([new(0f, -11f), new(-11f, 0f), new(11f, 0f), new Vector2(0f, 11f)], tower.Spot);
                var bursts = new[] { 126.50f, 132.53f, 138.55f, 144.57f }[tower.Takes.Wave];
                foreach (var slot in new[] { MapEffect.FirstTowerIcon, MapEffect.FirstTowerCircle })
                    Assert.That(MapEffects(run, slot + place), Has.Some.EqualTo((bursts - AmrGoraiScenario.TowersShowFor, MapEffect.Appears)).Using(SameBeat)
                        .And.Some.EqualTo((bursts, MapEffect.Goes)).Using(SameBeat), $"{tower}");
            }
            foreach (var tower in state.LastTowers)
            {
                var isOrange = tower.Takes.Colour == AmrColour.Orange;
                var first = tower.Takes.Wave == 0 ? isOrange ? MapEffect.InnerOrange : MapEffect.InnerBlue : isOrange ? MapEffect.CornerOrange : MapEffect.CornerBlue;
                Assert.That(MapEffects(run, first + Corner(tower.Spot)), Is.EqualTo(new[]
                {
                    (tower.Takes.Wave == 0 ? 254.7f : 255.0f, MapEffect.Appears), (tower.Takes.Wave == 0 ? 267.72f : 270.22f, MapEffect.Goes),
                }).Using(SameBeat), $"{tower}");
            }
        });

        static int Corner(Vector2 spot) => (spot.X, spot.Y) switch { (< 0f, < 0f) => 0, (> 0f, < 0f) => 1, (< 0f, _) => 2, _ => 3 };
    }

    private static List<(float At, uint Flags)> MapEffects(Played run, int slot) => run.Rows.Where(r => r["kind"] == "map_effect" && r["id"] == $"{slot}")
        .Select(r => (Time(r), Convert.ToUInt32(r["detail"].Split("flags=0x")[1], 16))).ToList();

    private static readonly Comparison<(float At, uint Flags)> SameBeat = (one, other) => one.Flags == other.Flags && MathF.Abs(one.At - other.At) < 0.07f ? 0 : 1;

    // Only while he is up and the tank is in his reach, which the bot is not at 80.6.
    [Test]
    public void HeSwingsOnHisBeat()
    {
        var swings = Times(Play(null, Random.Shared.Next(), Rolled), "ability", ActionId.Attack);

        Assert.That(swings, Is.EqualTo(new[]
        {
            4.18f, 7.21f, 16.55f, 19.57f, 22.60f, 29.65f, 35.70f, 38.73f, 60.47f, 63.49f, 69.55f, 72.56f, 84.6f, 87.7f, 96.7f, 99.7f, 148.8f, 158.2f, 161.2f,
            188.6f, 191.75f, 222.5f, 225.65f, 234.96f, 237.9f, 278.13f, 281.15f, 284.18f, 291.1f, 297.2f, 300.2f, 321.3f, 324.3f,
        }).Within(0.07f));
    }

    [Test]
    public void HeSwingsAtATankThatStaysByHimUnderTheHammer()
    {
        var starts = AmrGoraiParts.FightClock(AmrGoraiPart.Thundercall);
        var run = Play(AmrGoraiPart.Thundercall, Random.Shared.Next(), Rolled, MainTank, [new Takeover(75f - starts, new(0f, -6f))], 82f - starts, passes: false);
        Assert.That(Times(run, "ability", ActionId.Attack).Select(t => t + starts), Has.Some.EqualTo(80.6f).Within(0.07f));
    }

    // Before he goes after a tank that has walked away he only turns to it, and under the Humble Hammer he does neither.
    [TestCase(AmrGoraiPart.Pull, 49f, 51.4f, true)]
    [TestCase(AmrGoraiPart.Pull, 58.2f, 59.4f, true)]
    [TestCase(AmrGoraiPart.Thundercall, 75.5f, 82.2f, false)]
    [TestCase(AmrGoraiPart.Thundercall, 82.6f, 84.2f, true)]
    [TestCase(AmrGoraiPart.LastSeal, 309.6f, 314f, true)]
    public void HeTurnsToATankFarOffAndStaysWhereHeIs(AmrGoraiPart part, float from, float until, bool turns)
    {
        var starts = AmrGoraiParts.FightClock(part);
        var off = 0f;
        float? facing = null;
        Play(part, Random.Shared.Next(), Rolled, MainTank, [new Takeover(from - 0.3f - starts, new(-14f, 13f))], until + 0.1f - starts, p =>
        {
            if (!(p.Time + starts > from && p.Time + starts < until)) return;
            off = MathF.Max(off, State(p).Gorai!.Position.Flat().Length());
            facing = State(p).Gorai!.Rotation;
        }, passes: false);

        Assert.That(off, Is.LessThan(0.6f));
        Assert.That(facing!.Value, (turns ? Is.EqualTo(MathF.Atan2(-14f, 13f)) : Is.Not.EqualTo(MathF.Atan2(-14f, 13f))).Within(0.1f));
    }

    // He runs to the middle, facing the way he goes, and then turns back to the tank.
    [Test]
    public void HeDashesToTheMiddle()
    {
        var at = new Dictionary<float, (Vector2 Spot, float Facing)>();
        Play(AmrGoraiPart.Pull, Random.Shared.Next(), Rolled, MainTank, [new Takeover(12f, new(18f, 0f))], 24f, p =>
        {
            foreach (var when in new[] { 21.6f, 22.0f, 22.6f, 23.8f })
                if (p.Crossed(when)) at[when] = (State(p).Gorai!.Position.Flat(), State(p).Gorai!.Rotation);
        }, passes: false);

        Assert.Multiple(() =>
        {
            Assert.That(at[21.6f].Spot.X, Is.GreaterThan(6f));
            Assert.That(at[22.0f].Spot.X, Is.InRange(1f, at[21.6f].Spot.X - 2f));
            Assert.That(at[22.6f].Spot.Length(), Is.LessThan(0.1f));
            Assert.That(MathF.Sin(at[22.6f].Facing), Is.EqualTo(-1f).Within(0.05f));
            Assert.That(MathF.Sin(at[23.8f].Facing), Is.EqualTo(1f).Within(0.05f));
        });
    }

    private static readonly AmrGoraiPart[] LaterParts = [.. AmrGoraiParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AmrGoraiPart part)
    {
        var starts = AmrGoraiParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.08f),
                    $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    // Six seconds in, and before Cloud to Ground's Burns run out, a later start stands as the whole fight does then.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AmrGoraiPart part)
    {
        var seed = Random.Shared.Next();
        var at = AmrGoraiParts.FightClock(part) + 6f;
        Stood? whole = null, later = null;
        Play(null, seed, Rolled, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); });
        Play(part, seed, Rolled, stopAt: 6.1f, probe: p => { if (p.Crossed(6f)) later = Look(p); });

        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(later!.Gorai, whole!.Gorai), Is.LessThan(1.5f), $"him at {later.Gorai} for {whole.Gorai}");
            Assert.That(later.Target, Is.EqualTo(whole.Target));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(1.5f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
        });
    }

    private sealed record Stood(Vector2 Gorai, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses);

    private static Stood Look(ScenarioProbe p)
    {
        var him = State(p).Gorai!;
        return new Stood(him.Position.Flat(), (him.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => At(p, role)),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}")).Order().ToList());
    }

    internal static AmrGoraiState State(ScenarioProbe p) => ((AmrGoraiScenario)p.Game.ActiveScenario!).LastState!;

    internal static Vector2 At(ScenarioProbe p, PartyRole role) => p.Member(role)!.Position.Flat();

    // ---- the bots' clean run, whatever is rolled

    // He jumps to each number where it stands and back to the middle, and one cross hits each of them.
    [Test]
    public void HeJumpsAtTheNumbersInTurn([Values(0, 1)] int strat)
    {
        var starts = AmrGoraiParts.FightClock(AmrGoraiPart.FightingSpirits);
        float[] jumps = [205.07f, 208.19f, 211.31f, 214.44f, 217.56f];
        var stood = new Vector2[5];
        var landed = new Vector2[5];
        var run = Play(AmrGoraiPart.FightingSpirits, Random.Shared.Next(), strat: strat, stopAt: 221f - starts, probe: p =>
        {
            for (var jump = 0; jump < jumps.Length; jump++)
            {
                if (jump < 4 && p.Crossed(jumps[jump] - starts)) stood[jump] = At(p, State(p).Numbers.Single(held => held.Value == (AmrNumber)jump).Key);
                if (p.Crossed(jumps[jump] - starts + 0.4f)) landed[jump] = State(p).Gorai!.Position.Flat();
            }
        });

        Assert.Multiple(() =>
        {
            for (var jump = 0; jump < jumps.Length; jump++) Assert.That(Vector2.Distance(landed[jump], stood[jump]), Is.LessThan(0.3f), $"jump {jump + 1}");
            Assert.That(run.Rows.Count(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.BluntResistanceDown}"), Is.EqualTo(4));
        });
    }

    // ---- what each mechanic punishes, one mistake at a time

    private static NegativeRun<AmrGoraiScenario> Fight(PartyRole player, AmrGoraiPart part, Action<AmrGoraiStateOverrides>? tweak = null)
        => Negative<AmrGoraiScenario>(player).Overrides<AmrGoraiStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    private static NegativeRun<AmrGoraiScenario> InsideThePart(PartyRole player, AmrGoraiPart part, float at, Vector2 to, Action<AmrGoraiStateOverrides>? tweak = null)
        => Fight(player, part, tweak).TeleportAt(at - AmrGoraiParts.FightClock(part), to);

    // Beside whoever it is, from `at` on.
    private static NegativeRun<AmrGoraiScenario> Beside(PartyRole other, PartyRole player, AmrGoraiPart part, float at)
    {
        var starts = AmrGoraiParts.FightClock(part);
        return Fight(player, part).FreezeAt(at - 0.1f - starts).At(at - starts, p => Stand(p, player, At(p, other)));
    }

    [Test]
    public void TwoRocksAtOnceKill()
        => InsideThePart(PhysRangedDps, AmrGoraiPart.Pull, 47.5f, new(12f, 9f)).ShouldKill(ActionId.GrownRock, PhysRangedDps);

    [Test]
    public void AStackTakenAloneKills()
        => InsideThePart(PhysRangedDps, AmrGoraiPart.Pull, 48.1f, Vector2.Zero).ShouldKill(ActionId.StackOfFire, PhysRangedDps);

    [Test]
    public void BothStacksInOnePlaceKill()
        => Beside(MainTank, PhysRangedDps, AmrGoraiPart.Pull, 48.1f).ShouldKill(ActionId.StackOfFire, MainTank, MeleeDpsA, PhysRangedDps);

    [Test]
    public void TwoConesOfImpurePurgationOnOnePlayerKill()
        => Beside(MainTank, PhysRangedDps, AmrGoraiPart.Pull, 55.6f).ShouldKill(ActionId.FirstImpureCone, MainTank, PhysRangedDps);

    [Test]
    public void StandingStillInImpurePurgationKills()
        => Fight(PhysRangedDps, AmrGoraiPart.Pull).FreezeAt(55.6f).ShouldKill(ActionId.SecondImpureCone, PhysRangedDps);

    [Test]
    public void FlintlockKillsAHealerWithNoTankInFront()
        => InsideThePart(MainTank, AmrGoraiPart.Thundercall, 83.5f, new(-19f, 1f)).ShouldKill(ActionId.FlintlockLine, RegenHealer);

    // Behind the tank and the healer.
    [Test]
    public void FlintlockKillsAnyoneElseInItsLine()
        => InsideThePart(MeleeDpsA, AmrGoraiPart.Thundercall, 83.5f, new(-9.6f, -8.2f)).ShouldKill(ActionId.FlintlockLine, MeleeDpsA);

    [Test]
    public void TorchingTormentKillsWhoeverStandsByTheTank()
        => Beside(MainTank, MeleeDpsA, AmrGoraiPart.Thundercall, 94.9f).ShouldKill(ActionId.TorchingTormentHit, MeleeDpsA);

    [Test]
    public void AnUncoveredTorchingTormentKillsTheTank()
        => Fight(MainTank, AmrGoraiPart.Thundercall).FreezeAt(89f - AmrGoraiParts.FightClock(AmrGoraiPart.Thundercall)).WithMitigationChecks()
            .ShouldKill(ActionId.TorchingTormentHit, MainTank);

    // The tank's hand is orange one. It stands past its tower, out of both cones.
    [Test]
    public void ATowerLeftEmptyWipesTheParty()
        => Fight(MainTank, AmrGoraiPart.FirstReincarnation).FreezeAt(126.1f - AmrGoraiParts.FightClock(AmrGoraiPart.FirstReincarnation))
            .At(126.2f - AmrGoraiParts.FightClock(AmrGoraiPart.FirstReincarnation), p => Stand(p, MainTank, At(p, MainTank) * 1.6f)).ShouldKill(ActionId.OrangeDramaticBurst, All);

    [Test]
    public void TheWipeComesAMomentAfterTheEmptyTower()
    {
        var starts = AmrGoraiParts.FightClock(AmrGoraiPart.FirstReincarnation);
        var run = Play(AmrGoraiPart.FirstReincarnation, Random.Shared.Next(), Rolled, MainTank, [new Takeover(126.2f - starts, new(-18f, -18f))], 128f - starts, passes: false);
        var bursts = Times(run, "ability", ActionId.OrangeBurst).Concat(Times(run, "ability", ActionId.BlueBurst)).ToList();
        var wipes = Times(run, "ability", ActionId.OrangeDramaticBurst).Concat(Times(run, "ability", ActionId.BlueDramaticBurst)).ToList();
        Assert.That(wipes, Has.Count.GreaterThan(0));
        Assert.That(wipes, Has.All.EqualTo(bursts[0] + 0.62f).Within(0.05f));
    }

    // The melee stands in it with a hand that is due in the next, and with what its own cone has just left on it.
    [Test]
    public void AHandThatIsNotDueDoesNotTakeATower()
        => Fight(MainTank, AmrGoraiPart.FirstReincarnation).FreezeAt(126.1f - AmrGoraiParts.FightClock(AmrGoraiPart.FirstReincarnation))
            .At(126.4f - AmrGoraiParts.FightClock(AmrGoraiPart.FirstReincarnation), p =>
            {
                var tower = At(p, MainTank);
                Stand(p, MainTank, Vector2.Zero);
                Stand(p, MeleeDpsA, tower);
            }).ShouldKill(ActionId.OrangeBurst, MeleeDpsA).ShouldKill(ActionId.OrangeDramaticBurst, RegenHealer, PhysRangedDps, MainTank);

    // Whoever holds a tether stands with the healer in its tower.
    [Test]
    public void AConeOverATowerKillsItsHolder()
        => Fight(MeleeDpsA, AmrGoraiPart.FirstReincarnation).FreezeAt(126.1f - AmrGoraiParts.FightClock(AmrGoraiPart.FirstReincarnation))
            .At(126.2f - AmrGoraiParts.FightClock(AmrGoraiPart.FirstReincarnation), p => Stand(p, MeleeDpsA, At(p, RegenHealer))).ShouldKill(ActionId.BlueBurst, RegenHealer, MeleeDpsA);

    [Test]
    public void TwoSpreadsOnOnePlayerKill()
        => Beside(MainTank, RegenHealer, AmrGoraiPart.CloudToGround, 180.7f).ShouldKill(ActionId.SpreadOfFire, MainTank, RegenHealer);

    // Number four stands by number one and stays there.
    [Test]
    public void ASecondCrossKills()
        => Beside(MainTank, PhysRangedDps, AmrGoraiPart.FightingSpirits, 205.2f).ShouldKill(ActionId.WorldlyPursuitCross, PhysRangedDps);

    [Test]
    public void TwoDroppedTowersThatOverlapWipeTheParty()
        => Beside(MainTank, RegenHealer, AmrGoraiPart.LastReincarnation, 262.8f).ShouldKill(ActionId.OrangeDramaticBurst, All);

    // What a player still carries as it dies goes off at once on somebody else, and not again when it was due.
    [TestCase(ActionId.StackOfFire, StatusId.LiveBrazier, 40f, 48.28f)]
    [TestCase(ActionId.StackOfFire, StatusId.LiveBrazier, 176f, 185.81f)]
    [TestCase(ActionId.SpreadOfFire, StatusId.LiveCandle, 176f, 180.81f)]
    public void ADeadHoldersFireGoesOffOnAnother(uint fire, int carried, float dies, float due)
    {
        var part = dies < 63f ? AmrGoraiPart.Pull : AmrGoraiPart.CloudToGround;
        var starts = AmrGoraiParts.FightClock(part);
        PartyRole? holder = null;
        var run = Play(part, Random.Shared.Next(), Rolled, stopAt: MathF.Min(dies + 4f, due + 0.5f) - starts, dies: p =>
        {
            if (!p.Crossed(dies - starts)) return;
            holder = MeleeOr(p);
            p.Member(holder.Value)!.Die(TheEnvironment, "the test");
        });

        var fires = run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{fire}").ToList();
        Assert.That(fires, Has.Count.EqualTo(1));
        Assert.That(Time(fires[0]) + starts, Is.EqualTo(dies + 0.05f).Within(0.06f));
        Assert.That(run.Seats[fires[0]["target"]], Is.Not.EqualTo(holder));

        PartyRole MeleeOr(ScenarioProbe p) => All.Last(role => p.Member(role)!.HasStatus((ushort)carried));
    }

    // A cone needs somebody living: the tether of a player who dies goes on to one who holds none.
    [Test]
    public void ADeadHoldersTetherGoesOnToAnother()
    {
        var starts = AmrGoraiParts.FightClock(AmrGoraiPart.FirstReincarnation);
        PartyRole? died = null;
        List<PartyRole> holds = [];
        Play(AmrGoraiPart.FirstReincarnation, Random.Shared.Next(), Rolled, stopAt: 128f - starts, dies: p =>
        {
            if (p.Crossed(127f - starts))
            {
                died = Holders(p)[0];
                p.Member(died.Value)!.Die(TheEnvironment, "the test");
            }
            if (p.Crossed(127.3f - starts)) holds = Holders(p);
        });

        Assert.That(holds.Distinct().Count(), Is.EqualTo(2));
        Assert.That(holds, Has.No.Member(died!.Value));

        static List<PartyRole> Holders(ScenarioProbe p) =>
            State(p).Purgations.Select(AmrGoraiScenario.HolderOf).OfType<ISimPartyMember>().Select(member => member.Role).ToList();
    }

    private static void Stand(ScenarioProbe p, PartyRole role, Vector2 at) => p.Member(role)!.SetPosition(new Placement(at.OnTheFloor(), 0f));

    // Who stands where the hit comes takes a Damage Down and nobody else does.
    private static readonly TestCaseData[] LivedThrough =
    [
        Lived("a grown rock", PhysRangedDps, AmrGoraiPart.Pull, 47.5f, new(15f, 15f), 48.5f, AmrGoraiActions.GrownRock),
        Lived("a red flame's line", PhysRangedDps, AmrGoraiPart.Pull, 47.5f, new(-6f, 18f), 48.5f, AmrGoraiActions.WideFireSpread),
        Lived("a rock's ring", PhysRangedDps, AmrGoraiPart.LastSeal, 309f, new(8f, 17.5f), 309.9f, AmrGoraiActions.SplitRock),
        Lived("a blue flame's line", PhysRangedDps, AmrGoraiPart.LastSeal, 309f, new(17.5f, 2.5f), 309.9f, AmrGoraiActions.SplitFireSpread),
        Lived("the shrunken ball's shock", PhysRangedDps, AmrGoraiPart.Thundercall, 83.5f, new(-14f, -19f), 84.5f, AmrGoraiActions.SmallShock),
        Lived("a ball's shock", PhysRangedDps, AmrGoraiPart.Thundercall, 83.5f, new(19f, 15f), 84.5f, AmrGoraiActions.LargeShock),
        Lived("a bolt", PhysRangedDps, AmrGoraiPart.CloudToGround, 178.4f, new(6f, 0f), 179.9f, AmrGoraiActions.FirstBolt),
        Lived("a bolt further on", PhysRangedDps, AmrGoraiPart.CloudToGround, 179.4f, new(-16f, 15f), 180.7f, AmrGoraiActions.NextBolt),
    ];

    private static TestCaseData Lived(string name, PartyRole player, AmrGoraiPart part, float at, Vector2 to, float until, EnemyAction action)
        => new TestCaseData(player, part, at, to, until, action).SetArgDisplayNames(name);

    [TestCaseSource(nameof(LivedThrough))]
    public void AMistakeLivedThroughLeavesADamageDown(PartyRole player, AmrGoraiPart part, float at, Vector2 to, float until, EnemyAction action)
        => TakesADamageDown(Broken(player, part, at, to, until), player, action);

    // In a cell that only one of the first lines crosses.
    [Test]
    public void AFlickeringLineLeavesADamageDown()
    {
        var starts = AmrGoraiParts.FightClock(AmrGoraiPart.LastReincarnation);
        var run = Play(AmrGoraiPart.LastReincarnation, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(271.8f - starts, null)], 273.8f - starts, passes: false, probe: p =>
        {
            if (!p.Crossed(271.9f - starts)) return;
            var lines = State(p).Flicker.FirstLines;
            Stand(p, PhysRangedDps, new[] { -12.5f, -7.5f, -2.5f, 2.5f, 7.5f, 12.5f }.SelectMany(x => new[] { -12.5f, -7.5f, -2.5f, 2.5f, 7.5f, 12.5f }.Select(z => new Vector2(x, z)))
                .First(spot => lines.Count(line => MathF.Abs(MathF.Abs(MathF.Cos(line.Rotation)) > 0.5f ? spot.X - line.Position.X : spot.Y - line.Position.Z) < 2.5f) == 1));
        });
        TakesADamageDown(run, PhysRangedDps, AmrGoraiActions.FlickeringLine);
    }

    private static void TakesADamageDown(Played run, PartyRole player, EnemyAction action)
    {
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]).ToList(), Is.EqualTo(new[] { player }), "who takes a Damage Down");
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AmrGoraiActions.DamageDownLasts).Within(0.1f));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"{SettingsGrid.RoleLabel(player, PartySeats.Light)}: {action.DeathExplanation}" }));
    }

    // From more than four yalms off the middle it ends in the fire round the floor.
    [Test]
    public void FightingSpiritsThrowsSixteenYalms([Values(3f, 6f)] float from)
    {
        var starts = AmrGoraiParts.FightClock(AmrGoraiPart.FightingSpirits);
        var landed = Vector2.Zero;
        var run = Play(AmrGoraiPart.FightingSpirits, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(201f - starts, new(from, 0f))], 204.5f - starts, passes: from < 4f,
            probe: p => { if (p.Crossed(204.4f - starts)) landed = At(p, PhysRangedDps); });

        Assert.That(landed.X, Is.EqualTo(from + AmrGoraiActions.FightingSpiritsThrows).Within(0.1f));
        Assert.That(run.Failures, Is.EqualTo(from < 4f ? [] : new[] { "Ranged: burned in the fire round the floor" }));
    }

    // It kills nobody: it burns while stood in and for a while after, and the run is failed.
    [Test]
    public void TheFireRoundTheFloorBurnsWhoeverStandsInIt()
    {
        var run = Broken(PhysRangedDps, AmrGoraiPart.Pull, 6f, new(21f, 0f), 9f, back: 8f);
        List<float> Rows(string kind, ushort status) => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{status}").Select(Time).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(Rows("status_gain", StatusId.BurnsInTheFire), Is.EqualTo(new[] { 6f }).Within(0.1f));
            Assert.That(Rows("status_lose", StatusId.BurnsInTheFire), Is.EqualTo(new[] { 8f }).Within(0.1f));
            Assert.That(Rows("status_gain", StatusId.BurnsOutOfTheFire), Is.EqualTo(new[] { 8f }).Within(0.1f));
            Assert.That(run.Failures, Is.EqualTo(new[] { "Ranged: burned in the fire round the floor" }));
        });
    }

    // ---- helpers

    private static Played Broken(PartyRole player, AmrGoraiPart part, float at, Vector2 to, float until, float? back = null)
    {
        var starts = AmrGoraiParts.FightClock(part);
        List<Takeover> takeovers = [new Takeover(at - starts, to)];
        if (back is { } again) takeovers.Add(new Takeover(again - starts, new Vector2(3f, 8f)));
        return Play(part, Random.Shared.Next(), Rolled, player, takeovers, until - starts, passes: false);
    }

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<string> Failures);

    internal static Played Play(AmrGoraiPart? part, int seed, Action<AmrGoraiStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true, int strat = 0,
        Action<ScenarioProbe>? dies = null)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AmrGoraiScenario), strat, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = !passes,
            Overrides = overrides =>
            {
                var o = (AmrGoraiStateOverrides)overrides;
                set?.Invoke(o);
                o.StartFrom = part;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                foreach (var role in All)
                    if (p.Member(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
                dies?.Invoke(p);
            },
        });
        if (dies is not null) Assert.That(run.Passed, Is.False, "somebody dies");
        else if (passes) Assert.That(run.Passed, run.ToString);
        else Assert.That(run.Failure, Is.Null, run.ToString);
        return new Played(timeline!.Rows, seats, [.. run.MechanicFailures.Select(failure => failure.Reason)]);
    }

    internal static List<float> Times(Played run, string kind, uint actionId)
        => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    internal static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
