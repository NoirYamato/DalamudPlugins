using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tfv;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.TfvScenarioTests;

namespace AnoMech.Tests;

// What the party finder strat's bots do beside a human that takes a spot the plan gives another.
public partial class TfvPartyFinderAiTests
{
    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];

    // The human off the strat from `from` on, walking to wherever `goes` says on the fight's clock.
    private static Played Beside(PartyRole human, TfvPart part, float from, float until, Func<ScenarioProbe, Vector2?> goes, Action<ScenarioProbe>? look = null,
        Action<TfvStateOverrides>? pins = null, int? seed = null, float pace = 6f, bool passes = true)
    {
        var starts = TfvParts.FightClock(part);
        return Play(part, seed ?? Random.Shared.Next(), pins, human, [new Takeover(from - starts, null)], until - starts, passes: passes, probe: p =>
        {
            look?.Invoke(p);
            if (p.Time < from - starts || p.Member(human) is not { } me || me.MovementLocked || State(p).Fight.Holds(me) || goes(p) is not { } to) return;
            var at = Flat(me.Position);
            var far = Vector2.Distance(at, to);
            if (far > 0.01f) Stand(p, human, at + (to - at) / far * MathF.Min(far, pace / 60f));
        });
    }

    private static bool IsAfter(ScenarioProbe p, float at) => State(p).Fight.Now >= at;

    [Test]
    public void ABotTakesTheTowerAHumanLeaves([ValueSource(nameof(Seats))] PartyRole human, [Values(0, 1, 2, 3)] int tower)
    {
        var towers = new[] { TfvTowers.NorthWest, TfvTowers.NorthEast, TfvTowers.SouthWest, TfvTowers.SouthEast };
        Beside(human, TfvPart.Pull, 42.2f, 47.5f, _ => towers[tower], look: p =>
        {
            // Straight there is through a pool of dark for some.
            if (p.Crossed(45.8f)) State(p).Fight.Vengeance.Give(p.Member(human)!, TfvColour.Light);
        });
    }

    private static readonly Vector2[] Uptime = [new(-10f, -13.5f), new(17f, -6.3f), new(-17f, 6.3f), new(10f, 13.5f)];
    private static readonly Vector2[] Safety = [new(-10.1f, 0f), new(8f, -6.4f), new(-18.1f, 13f), new(18f, -13f)];

    // On any spot of either set, mirrored too: whoever it is chained to and whatever the others were to take, both chains break
    // and no two crosses meet on anybody.
    [Test]
    public void EveryChainBreaksWhereverTheHumanGoes([ValueSource(nameof(Seats))] PartyRole human, [Values] TfvChainSpots plan, [Values] bool mirrored)
    {
        foreach (var spots in new[] { Uptime, Safety })
        foreach (var spot in spots)
        foreach (var chained in new[] { MeleeDpsA, PhysRangedDps })
            Beside(human, TfvPart.SearingChains, 74.15f, 80.5f, _ => mirrored ? spot with { X = -spot.X } : spot, pins: o => (o.ChainSpots, o.FirstChains) = (plan, chained));
    }

    private static readonly PartyRole[] AsSpotsAre = [MainTank, MeleeDpsA, RegenHealer, PhysRangedDps];

    // All the time there is, the third time too, which is played on the first's spots.
    private const float ChainsHoldFor = 3.6f;

    // Every spot of either set, and whoever the tank is chained to, has both chains broken with a few tenths to spare, the human
    // no farther than its spot and half a second after the others.
    [Test]
    public void AHumanHalfASecondLateStillBreaksItsChain([ValueSource(nameof(Seats))] PartyRole human, [Values] TfvChainSpots plan, [Values(MeleeDpsA, PhysRangedDps)] PartyRole chained)
    {
        foreach (var (part, tethers) in new[] { (TfvPart.SearingChains, 74f), (TfvPart.SecondTowers, 450.23f) })
            Assert.That(Longest(part, tethers, tethers + 0.6f, p => IsAfter(p, tethers + 0.65f) ? (plan == TfvChainSpots.Uptime ? Uptime : Safety)[Array.IndexOf(AsSpotsAre, human)] : At(p, human), 6f), Is.LessThan(ChainsHoldFor - 0.2f), $"{part}");

        // Out of Bounds of Sin at the beat and at a sprint, but slow to turn for its spot.
        for (var i = 0; i < 6; i++)
        {
            Vector2? exit = null;
            Assert.That(Longest(TfvPart.BoundsWithChains, 289.83f, 291.3f, p =>
            {
                exit ??= Vector2.Normalize(At(p, human)) * 10.8f;
                if (!IsAfter(p, 292f)) return exit;
                var spot = (plan == TfvChainSpots.Uptime ? Uptime : Safety)[Array.IndexOf(AsSpotsAre, human)];
                return RoundTheRing(At(p, human), spot);
            }, 7.8f), Is.LessThan(ChainsHoldFor - 0.1f), "out of Bounds of Sin");
        }

        float Longest(TfvPart part, float tethers, float from, Func<ScenarioProbe, Vector2?> goes, float pace)
        {
            var held = 0f;
            Beside(human, part, from, tethers + 5f, goes, look: p =>
            {
                if (IsAfter(p, tethers) && State(p).Fight.Chains.AreUp) held = State(p).Fight.Now - tethers;
            }, pins: o => (o.ChainSpots, o.FirstChains, o.SecondChains, o.ThirdChains) = (plan, chained, chained, chained), pace: pace);
            return held;
        }
    }

    // The tank's spot is on the far side of a pool of the other colour here, and the short way round it goes back through the
    // last icicle.
    [TestCase(RegenHealer, 410757726)]
    [TestCase(PhysRangedDps, 916239273)]
    public void TheWayRoundAPoolIsNotTakenWhileTheIciclesLand(PartyRole human, int seed)
    {
        Vector2? exit = null;
        Beside(human, TfvPart.BoundsWithChains, 291.3f, 294.83f, p =>
        {
            exit ??= Vector2.Normalize(At(p, human)) * 10.8f;
            return IsAfter(p, 292f) ? RoundTheRing(At(p, human), Uptime[Array.IndexOf(AsSpotsAre, human)]) : exit;
        }, pins: o => (o.ChainSpots, o.FirstChains, o.SecondChains, o.ThirdChains) = (TfvChainSpots.Uptime, MeleeDpsA, MeleeDpsA, MeleeDpsA), pace: 7.8f, seed: seed);
    }

    private static Vector2 At(ScenarioProbe p, PartyRole role) => Flat(p.Member(role)!.Position);

    // Where to go next for `to` with the ring's last walls in the way.
    private static Vector2 RoundTheRing(Vector2 at, Vector2 to)
    {
        var way = to - at;
        var nearest = way.Length() < 0.01f ? at : at + way * Math.Clamp(-Vector2.Dot(at, way) / way.LengthSquared(), 0f, 1f);
        if (nearest.Length() > 8.4f) return to;
        var angle = MathF.Atan2(at.Y, at.X);
        var turn = MathF.IEEERemainder(MathF.Atan2(to.Y, to.X) - angle, MathF.Tau);
        return 11f * new Vector2(MathF.Cos(angle + MathF.CopySign(0.5f, turn)), MathF.Sin(angle + MathF.CopySign(0.5f, turn)));
    }

    // West, east and the middle in any order: the others share the line where it is taken.
    [TestCase(0, 1, 2)]
    [TestCase(1, 0, 2)]
    [TestCase(2, 0, 1)]
    [TestCase(2, 1, 0)]
    public void TheBotsShareTheLineWhereverTheHumanTakesIt(int first, int second, int third)
    {
        foreach (var human in Seats)
        foreach (var marked in new[] { human, human == RegenHealer ? MeleeDpsA : RegenHealer })
        {
            var stands = human switch { MainTank => -4f, MeleeDpsA => 0.2f, RegenHealer => 1.6f, _ => 2.6f };
            var order = new[] { first, second, third };
            Vector2 At(int time) => new((order[time] - 1) * 13.6f, stands);
            Beside(human, TfvPart.SearingChains, 79.7f, 94.5f, _ => At(0), pins: o => o.FirstSpinelash = marked);
        }
    }

    // Tank and melee on the other's side of the room at Hellish Earth, and the ranged with them.
    [TestCase(MeleeDpsA)]
    [TestCase(PhysRangedDps)]
    public void WhoeverHasTheOtherSideOfTheGaolLeavesItsOwn(PartyRole human)
    {
        var other = human == MeleeDpsA ? PhysRangedDps : MeleeDpsA;
        var side = human == MeleeDpsA ? -1f : 1f;
        Vector2 stood = default;
        Beside(human, TfvPart.HellishEarth, 105f, 114f, _ => new(side * 19f, -13.4f), look: p => stood = Flat(p.Member(other)!.Position));
        Assert.That(stood.X * side, Is.LessThan(-15f), $"{other} at {stood}");
    }

    // In whichever corner the human leads the last Eruptions, somebody else goes to the one it leaves.
    [Test]
    public void NobodyLeadsTheEruptionsIntoTheHumansCorner([ValueSource(nameof(Seats))] PartyRole human, [Values(-1, 1)] int x, [Values(-1, 1)] int z)
    {
        Vector2[] spots = [new(x * 0.5f, z * 1.4f), new(x * 6.6f, z * 5.4f), new(x * 13f, z * 9.4f), new(x * 13.8f, z * 1.8f)];
        Beside(human, TfvPart.SecondTowers, 499f, 507.5f, p => spots[!IsAfter(p, 499.7f) ? 0 : !IsAfter(p, 501.7f) ? 1 : !IsAfter(p, 503.7f) ? 2 : 3]);
    }

    // Out of Bounds of Sin by the other of its two gaps, with whoever's ring it has to touch after it.
    [Test]
    public void TheBotsLeaveTheGapTheHumanTakes([ValueSource(nameof(Seats))] PartyRole human, [Values] bool theOther)
    {
        foreach (var arrows in Enum.GetValues<TfvWallArrows>())
        foreach (var _ in Enumerable.Range(0, 2))
        {
            Vector2? own = null;
            Beside(human, TfvPart.Pull, 37.07f, 43f, p =>
            {
                var gap = State(p).Bounds[0].LastGaps[0];
                var northAndSouth = MathF.Abs(gap.Y) > 0.5f;
                own ??= northAndSouth ? human is MainTank or MeleeDpsA ? -Vector2.UnitY : Vector2.UnitY : human is MainTank or PhysRangedDps ? -Vector2.UnitX : Vector2.UnitX;
                return own.Value * (theOther ? -1f : 1f) * (arrows == TfvWallArrows.Inward ? 11.4f : 2.6f);
            }, pins: o => o.FirstBounds = arrows);
        }
    }
}
