using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P2DiamondDust;
using AnoMech.Scenarios.Fru.P2LightRampant;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2DiamondDust.FruP2DiamondDustState;
using static AnoMech.Scenarios.Fru.P2LightRampant.FruP2LightRampantState;
using static AnoMech.Scenarios.Fru.P2Usurper.FruP2UsurperScenario;

namespace AnoMech.Scenarios.Fru.P2Usurper;

public sealed class FruP2UsurperLpduAi : IScenarioAi<FruP2UsurperState>, IFruP2LightRampantChainRing
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    public IReadOnlyList<PartyRole> ClockwiseRing { get; } =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.MeleeDpsB, PartyRole.MeleeDpsA, PartyRole.CasterDps, PartyRole.PhysRangedDps,
    ];

    private const float MainTankReach = 3f;
    private const float UptimeRing = 6f;
    private const float HallowedRayFront = 1.2f;
    private const float HallowedRayBack = 1.2f;
    private const float UnderTheUsurper = 2.5f;
    private const float BesideTheMirror = 2.8f;
    private const float MirrorWall = 75f;
    private const float MirrorMiddle = 0f;
    private const float MirrorBetween = 40f;
    private const float BlueMirrorHealer = 40f;
    private const float BlueMirrorDps = 70f;
    private const float FirstBanishPairRing = 15f;
    private const float FirstBanishPairSpread = 16f;
    private const float FirstBanishOuterRing = 17f;
    private const float FirstBanishOuterSpread = 11f;
    private const float FirstBanishInnerRing = 10f;
    private const float FirstBanishInnerSpread = 19f;
    private const float LightRampantRing = 7.6f;
    private const float TowerEdge = 18.5f;
    private const float HammerRing = 10f;
    private const float HammerStep = 32f;
    private const float HammerExitRing = 17.5f;
    private const float HammerExitStep = 27f;
    private const float FromSim = 1f / 2.358f;
    private const float SecondBanishPairRing = 8f;
    private const float SecondBanishSpreadRing = 8.5f;
    private const float HouseOfLightRing = 4.7f;
    private const float SwellingFrostRing = 2.5f;
    private const float LightCrystalSide = 18.5f;
    private const float LightCrystalSideStep = 15f;
    private const float SinboundBlizzardBaitRing = 10.5f;
    private const float SinboundBlizzardSidestep = 2f;
    private const float SinboundBlizzardSeen = 0.6f;
    private const float SinboundBlizzardGone = 3.3f;
    private const float HiemalStormGone = 3.1f;
    private const float ClearOfAHiemalStorm = 7.6f;
    private const float AtTheVeil = 4f;

    private static readonly int[] TowerOfPosition = [2, 1, 0, 5, 4, 3];
    private static readonly PartyRole[] WestToEast =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB,
    ];
    private static readonly PartyRole[] HallowedRayRows =
    [
        PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    private FruP2UsurperState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;
    private PhaseClock clock = null!;
    private readonly List<(int Wave, Vector3 Position)> holyPuddles = [];
    private readonly List<Vector2> hiemalStorms = [];

    internal sealed record Beat(float At, Func<Vector2?[]> Spots, float Jitter = 0.3f, float? ArriveBy = null);

    public void Run(FruP2UsurperState s, SimWorld w)
    {
        Bind(s, w);
        ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        holyPuddles.Clear();
        hiemalStorms.Clear();
        var startsAt = state.StartsAt;
        var beats = Beats();
        world.Events.Add(0f, () => PutEveryoneOn(startsAt > 0f
            ? LastSpots.Before(startsAt, beats.Select(beat => (beat.At, beat.Spots)))
            : ThePull()));
        foreach (var beat in beats.Where(beat => clock.Plays(beat.At)))
            ai.Move(clock.RunTime(beat.At), () => AiMove.Create(beat.Spots()).NaturalOrder(), beat.Jitter,
                beat.ArriveBy is { } by ? clock.RunTime(by) : null);
        DiamondDustSlides();
        WatchHiemalStorms();
    }

    internal void Bind(FruP2UsurperState s, SimWorld w)
    {
        state = s;
        world = w;
    }

    internal IReadOnlyList<Beat> Beats()
    {
        var beats = new List<Beat>
        {
            new(24.0f, MainTankUnderTheOpeningSpot, ArriveBy: 25.2f),
            new(DiamondDustAt + 15.3f, () => ByRole(KickSpot), ArriveBy: DiamondDustAt + 20.6f),
            new(DiamondDustAt + 20.7f, () => ByRole(StoneSpot), ArriveBy: DiamondDustAt + 23.3f),
            new(DiamondDustAt + 23.35f, () => ByRole(KnockbackSpot), Jitter: 0f, ArriveBy: DiamondDustAt + 27.4f),
            new(DiamondDustAt + 29.05f, () => ByRole(NeedleSafeEdgeSpot), Jitter: 0f, ArriveBy: DiamondDustAt + 30.05f),
            new(DiamondDustAt + 30.1f, () => ByRole(role => HolyDropSpot(role, 0)), ArriveBy: DiamondDustAt + HolyAt(0)),
        };
        for (var wave = 0; wave < HolyWaves; wave++)
        {
            var next = wave + 1;
            beats.Add(new(DiamondDustAt + HolyAt(wave), () => ByRole(role => HolyDropSpot(role, next)), ArriveBy: DiamondDustAt + HolyAt(next)));
        }
        beats.Add(new(DiamondDustAt + HolyAt(HolyWaves), () => ByRole(PreIceSpot), ArriveBy: DiamondDustAt + 39.9f));
        beats.AddRange(
        [
            new(DiamondDustAt + IceEnd + 0.3f, () => MainTankOnly(HallowedRayLine())),
            new(DiamondDustAt + IceEnd + 0.3f, () => AllButTheMainTank(HallowedRayLine()), ArriveBy: 83.4f),
            new(91.5f, FirstMirrors, ArriveBy: 99.0f),
            new(108.0f, SecondMirrors, ArriveBy: 116.5f),
            new(117.9f, FirstBanishSpots, ArriveBy: 122.8f),
            new(124.2f, LightRampantLineUp, ArriveBy: 126.5f),
            new(134.0f, TowersAndFirstPuddles, ArriveBy: 140.0f),
        ]);
        for (var wave = 0; wave < HammerWaves - 1; wave++)
        {
            var dropped = wave + 1;
            beats.Add(new(HammerSnapshotAt(wave) + 0.05f, () => Baiters(baiter => PuddleSpot(baiter, dropped)), Jitter: 0f,
                ArriveBy: HammerSnapshotAt(wave + 1)));
        }
        beats.AddRange(
        [
            new(LightRampantAt + TowerAt + 0.15f, () => Tethered(AlongTheRimToTheStack), ArriveBy: 146.3f),
            new(146.35f, () => Tethered(StackSpot), ArriveBy: 148.5f),
            new(HammerSnapshotAt(HammerWaves - 1) + 0.05f, () => Baiters(PastTheLastPuddle), Jitter: 0f, ArriveBy: 148.1f),
            new(148.1f, () => Baiters(StackSpot), ArriveBy: LightRampantAt + PowerfulLightAt - 0.1f),
            new(LightRampantAt + PowerfulLightAt + 0.15f, () => ByRole(role => OrbSafeSpot(role, first: true)), Jitter: 0f, ArriveBy: 152.0f),
            new(152.35f, () => ByRole(role => OrbSafeSpot(role, first: false)), Jitter: 0f, ArriveBy: 155.0f),
            new(155.3f, CenterTowerOrWait, ArriveBy: 158.4f),
            new(158.7f, SecondBanishSpots, ArriveBy: 161.7f),
            new(162.0f, () => Everyone(seat => OnTheClock(FruLpdu.Clock(seat), HouseOfLightRing)), ArriveBy: 164.6f),
            new(171.0f, () => Everyone(seat => AtBearing(SwellingFrostBearing(seat), SwellingFrostRing)), ArriveBy: 191.8f),
            new(209.0f, RangedBehindTheirCrystals, Jitter: 0f, ArriveBy: 213.0f),
            new(209.0f, () => MeleeSide(-1), ArriveBy: 220.6f),
            new(222.05f, () => MeleeSide(+1), ArriveBy: 224.0f),
            new(225.35f, () => MeleeSide(-1), ArriveBy: 228.3f),
            new(229.75f, () => MeleeSide(+1), ArriveBy: 231.6f),
            new(231.97f, () => MeleeSide(-1), ArriveBy: 234.8f),
            new(235.3f, MeleeToTheVeil, ArriveBy: 239.0f),
        ]);
        foreach (var bait in SinboundBlizzardsAt)
        {
            beats.Add(new(bait + SinboundBlizzardSeen, RangedAsideTheirFans));
            beats.Add(new(bait + SinboundBlizzardGone, RangedBehindTheirCrystals, Jitter: 0f));
        }
        return beats.OrderBy(beat => beat.At).ToList();
    }

    private void DiamondDustSlides()
    {
        for (var wave = 0; wave < HolyWaves; wave++)
        {
            var w = wave;
            clock.Add(DiamondDustAt + HolyAt(w) - FruHolyPuddles.SnapshotBeforeHit, () => RememberHolyPuddles(w));
        }
        clock.Add(DiamondDustAt + 39.9f, FaceAwayFromGaze);
        clock.Add(DiamondDustAt + IceStart + 0.2f, SlideInFrontWhenBesideTheMirror);
        clock.Add(DiamondDustAt + FirstTwinSlideAt, () => SlideAcrossTheMirror(behind: Dust.Stillness));
        clock.Add(DiamondDustAt + SecondTwinSlideAt, () => SlideAcrossTheMirror(behind: !Dust.Stillness));
        clock.Add(DiamondDustAt + IceEnd, holyPuddles.Clear);
    }

    private FruP2DiamondDustState Dust => state.DiamondDust;
    private FruP2LightRampantState Rampant => state.LightRampant;

    private void PutEveryoneOn(Vector2?[] spots)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private static Vector2 OnTheClock(float eighths, float ring) => FruLpdu.Direction(eighths) * ring;

    private static Vector2 AtBearing(float degrees, float ring) => FruLpdu.Bearing(degrees * MathF.PI / 180f) * ring;

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

    private static Vector2?[] Everyone(Func<PartyRole, Vector2> spot)
    {
        var spots = new Vector2?[8];
        foreach (var seat in PerRole.All) spots[(int)seat] = spot(seat);
        return spots;
    }

    private static Vector2?[] Some(Func<PartyRole, Vector2?> spot)
    {
        var spots = new Vector2?[8];
        foreach (var seat in PerRole.All) spots[(int)seat] = spot(seat);
        return spots;
    }

    private static Vector2?[] MainTankOnly(Vector2?[] spots) => Some(seat => seat == PartyRole.MainTank ? spots[(int)seat] : null);

    private static Vector2?[] AllButTheMainTank(Vector2?[] spots) => Some(seat => seat == PartyRole.MainTank ? null : spots[(int)seat]);

    private static Vector2?[] ByRole(Func<PartyRole, Vector3?> at) => Some(role => at(role) is { } p ? Flat(p) : null);

    private static Vector2?[] ThePull() => Everyone(seat => seat == PartyRole.MainTank
        ? OnTheClock(0, MainTankReach)
        : OnTheClock(FruLpdu.Clock(seat), UptimeRing));

    private static Vector2?[] MainTankUnderTheOpeningSpot() => Some(seat => seat == PartyRole.MainTank
        ? new Vector2(0f, 5f - MainTankReach)
        : null);

    private static bool GroupOne(PartyRole role) => FruLpdu.InGroupOne(role);

    private int Clock(PartyRole role)
    {
        var original = FruLpdu.Clock(role);
        var requiredParity = (Dust.FirstIcicle + (Dust.Marked(role) ? 1 : 0)) & 1;
        return (original + ((original & 1) == requiredParity ? 0 : (int)role < 4 ? 7 : 1)) % 8;
    }

    private Vector3? KickSpot(PartyRole role) => Point(Clock(role), (Dust.Axe ? 16 : 0) + (Dust.Marked(role) ? 3 : 1));

    private Vector3? StoneSpot(PartyRole role)
        => Point(Clock(role), Dust.Marked(role) ? Dust.Axe ? 19 : 8 : Dust.Axe ? 4 : 1);

    private int KnockbackOctant(PartyRole role)
    {
        var groupOne = Dust.FirstIcicle == 0 ? 0 : Dust.FirstIcicle + 4;
        return (groupOne + (GroupOne(role) ? 0 : 4)) % 8;
    }

    private Vector3? KnockbackSpot(PartyRole role) => Point(NeedleSafeEdgeOctant(role), 3);

    private Vector3? NeedleSafeEdgeSpot(PartyRole role) => Point(NeedleSafeEdgeOctant(role), NeedleEdge);

    private const float NeedleEdge = 19f;
    private const float NeedleSearchOctants = 25f / 45f;
    private const float NeedleCircleRadius = 5f;
    private const float NeedleLineHalfWidth = 2.5f;

    private float NeedleSafeEdgeOctant(PartyRole role)
    {
        var preferred = KnockbackOctant(role);
        var stars = Enum.GetValues<PartyRole>().Where(Dust.Marked).Select(r => StoneSpot(r)!.Value).ToList();
        return Enumerable.Range(-50, 101)
            .Select(step => preferred + step / 50f * NeedleSearchOctants)
            .OrderByDescending(octant => NeedleClearance(Point(octant, NeedleEdge), stars))
            .ThenBy(octant => MathF.Abs(octant - preferred))
            .First();
    }

    private static float NeedleClearance(Vector3 spot, List<Vector3> stars)
    {
        var clearance = float.PositiveInfinity;
        foreach (var star in stars)
        {
            var offset = spot - star;
            clearance = MathF.Min(clearance, offset.Length() - NeedleCircleRadius);
            for (var line = 0; line < 4; line++)
            {
                var along = Point(line, 1);
                var across = MathF.Abs(offset.X * along.Z - offset.Z * along.X);
                clearance = MathF.Min(clearance, across - NeedleLineHalfWidth);
            }
        }
        return clearance;
    }

    private int OctantsAroundTheRimForHoly(PartyRole role)
        => (((Dust.MirrorOctant - KnockbackOctant(role)) % 8 + 8) % 8) switch
        {
            1 => -2,
            2 or 5 or 6 => 2,
            _ => 3,
        };

    private Vector3 HolyDropSpot(PartyRole role, int step)
        => Point(KnockbackOctant(role) + OctantsAroundTheRimForHoly(role) * step / (float)HolyWaves, HolyRimRadius);

    private Vector3? PreIceSpot(PartyRole role) => Point(KnockbackOctant(role) + OctantsAroundTheRimForHoly(role), PreIceRadius);

    private const float HolyRimRadius = 18f;
    private const float PreIceRadius = 17f;
    private const float FirstTwinSlideAt = 45.05f;
    private const float SecondTwinSlideAt = 47.4f;
    private const float SlideDistance = 32f;
    private const float SlideSeconds = 1f;
    private const float HolyPuddleRadius = 6f;

    private void RememberHolyPuddles(int wave)
    {
        foreach (var healer in new[] { PartyRole.RegenHealer, PartyRole.ShieldHealer })
            if (world.Party.Get(healer) is { } member && member.IsAlive()) holyPuddles.Add((wave, member.Position));
    }

    private IEnumerable<Vector3> HolyPuddlesLiveAt(float time)
        => holyPuddles.Where(p => clock.RunTime(DiamondDustAt + PuddleFadesAt(p.Wave)) > time).Select(p => p.Position);

    private IEnumerable<SimCharacter> Bots()
        => world.Party.ActiveMembers().Where(world.Party.IsBotDriven).ToList();

    private void FaceAwayFromGaze()
    {
        foreach (var bot in Bots())
        {
            bot.StopMoving();
            bot.Face(2 * bot.Position - Dust.GazePosition);
        }
    }

    private void SlideInFrontWhenBesideTheMirror()
    {
        var now = world.Events.Elapsed;
        var slideBackAt = clock.RunTime(DiamondDustAt + (Dust.Stillness ? FirstTwinSlideAt : SecondTwinSlideAt));
        foreach (var bot in Bots())
        {
            if (!IsBesideTheMirrorButNotBehind(bot.Position)
                || SlideDestination(bot.Position, behind: false, now, slideBackAt) is not { } destination) continue;
            bot.IceSlideTo(destination, SlideSeconds);
        }
    }

    private bool IsBesideTheMirrorButNotBehind(Vector3 position)
        => Vector3.Dot(position, Dust.MirrorPosition) > 0 && !BehindMirror(position);

    private void SlideAcrossTheMirror(bool behind)
    {
        foreach (var bot in Bots())
        {
            if (BehindMirror(bot.Position) == behind
                || SlideDestination(bot.Position, behind, world.Events.Elapsed) is not { } destination) continue;
            bot.IceSlideTo(destination, SlideSeconds);
        }
    }

    private bool BehindMirror(Vector3 position)
    {
        var offset = position - Dust.MirrorPosition;
        return offset.LengthSquared() > 0.001f
            && Vector3.Dot(Vector3.Normalize(offset), Vector3.Normalize(Dust.MirrorPosition)) > MathF.Sqrt(0.5f);
    }

    private Vector3? SlideDestination(Vector3 from, bool behind, float puddlesAt, float? slideBackAt = null)
    {
        Vector3? best = null;
        var bestMargin = float.NegativeInfinity;
        var live = HolyPuddlesLiveAt(puddlesAt).ToList();
        for (var degree = 0; degree < 720; degree++)
        {
            var end = from + Point(degree / 90f, SlideDistance);
            if (end.Length() > 19 || BehindMirror(end) != behind) continue;
            var clearance = live.Select(p => DistanceToSegment(p, from, end) - HolyPuddleRadius).DefaultIfEmpty(20).Min();
            if (clearance < 0.35f) continue;
            var relative = end - Dust.MirrorPosition;
            var backDot = Vector3.Dot(Vector3.Normalize(relative), Vector3.Normalize(Dust.MirrorPosition));
            var coneMargin = (behind ? backDot - MathF.Sqrt(0.5f) : MathF.Sqrt(0.5f) - backDot) * relative.Length();
            var margin = MathF.Min(MathF.Min(20 - end.Length(), clearance), coneMargin);
            if (margin > bestMargin && (slideBackAt is not { } next || SlideDestination(end, true, next) != null))
            {
                bestMargin = margin;
                best = end;
            }
        }
        return best;
    }

    private static float DistanceToSegment(Vector3 point, Vector3 from, Vector3 to)
    {
        var line = to - from;
        var t = line.LengthSquared() > 0 ? Math.Clamp(Vector3.Dot(point - from, line) / line.LengthSquared(), 0, 1) : 0;
        return Vector3.Distance(point, from + t * line);
    }

    private static Vector3 Point(float octant, float radius) => FruP2DiamondDustState.Point(octant, radius);

    private Vector2?[] HallowedRayLine()
    {
        var waymark = HallowedRayWaymark();
        var along = Vector2.Normalize(waymark);
        var across = new Vector2(-along.Y, along.X);
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = waymark - along * HallowedRayFront;
        float[] secondRow = [-1f, 0f, 1f];
        float[] thirdRow = [-1.2f, -0.4f, 0.4f, 1.2f];
        for (var i = 0; i < HallowedRayRows.Length; i++)
            spots[(int)HallowedRayRows[i]] = i < secondRow.Length
                ? waymark + across * secondRow[i]
                : waymark + along * HallowedRayBack + across * thirdRow[i - secondRow.Length];
        return spots;
    }

    private Vector2 HallowedRayWaymark()
    {
        var party = clock.Plays(DiamondDustAt)
            ? world.Party.ActiveMembers().Where(member => member.IsAlive()).Select(member => Flat(member.Position)).ToList()
            : [];
        var toward = party.Count > 0
            ? party.Aggregate(Vector2.Zero, (sum, at) => sum + at) / party.Count
            : Flat(Point(Dust.Stillness ? Dust.MirrorOctant + 4 : Dust.MirrorOctant, 1));
        if (toward.LengthSquared() < 1e-6f) toward = FruLpdu.WaymarkOne;
        var markers = FruLpdu.Waymarks.Markers.Select(mark => Flat(mark.Offset));
        return markers.MaxBy(mark => Vector2.Dot(Vector2.Normalize(mark), Vector2.Normalize(toward)));
    }

    private static float BearingOf(int eighth) => eighth * 45f;

    private static Vector2 Beside(Vector2 anchor, float bearing, float distance) => anchor + AtBearing(bearing, distance);

    private static bool Clockwise(int from, int to) => (to - from + 8) % 8 == 2;

    private int MeleeMirror()
    {
        var stand = (state.BlueMirror + 4) % 8;
        return state.RedMirrorOctants
            .OrderBy(red => Math.Min((red - stand + 8) % 8, (stand - red + 8) % 8))
            .ThenBy(red => (red - stand + 8) % 8)
            .First();
    }

    private int RangedMirror()
    {
        var melee = MeleeMirror();
        return state.RedMirrorOctants.First(red => red != melee);
    }

    private bool GroupOneTowardTheMelee() => Clockwise(RangedMirror(), MeleeMirror());

    private Vector2?[] FirstMirrors()
    {
        var stand = (state.BlueMirror + 4) % 8;
        var usurper = Flat(UsurpersStand(state.BlueMirror));
        var outward = BearingOf(stand);
        var blue = Flat(Point(state.BlueMirror, FruP2UsurperState.MirrorRing));
        var inward = BearingOf(state.BlueMirror) + 180f;
        return Everyone(seat => seat switch
        {
            PartyRole.MainTank => Beside(usurper, outward - 30f, UnderTheUsurper),
            PartyRole.OffTank => Beside(usurper, outward + 30f, UnderTheUsurper),
            PartyRole.MeleeDpsA => Beside(usurper, outward - 90f, UnderTheUsurper),
            PartyRole.MeleeDpsB => Beside(usurper, outward + 90f, UnderTheUsurper),
            PartyRole.RegenHealer => Beside(blue, inward - BlueMirrorHealer, BesideTheMirror),
            PartyRole.PhysRangedDps => Beside(blue, inward - BlueMirrorDps, BesideTheMirror),
            PartyRole.ShieldHealer => Beside(blue, inward + BlueMirrorHealer, BesideTheMirror),
            _ => Beside(blue, inward + BlueMirrorDps, BesideTheMirror),
        });
    }

    private static Vector2 AtTheMirror(int mirror, int other, float towardTheOther)
    {
        var toward = Clockwise(mirror, other) ? -1f : 1f;
        return Beside(Flat(Point(mirror, FruP2UsurperState.MirrorRing)), BearingOf(mirror) + 180f + toward * towardTheOther, BesideTheMirror);
    }

    private bool TowardTheMeleeGroup(PartyRole seat) => FruLpdu.InGroupOne(seat) == GroupOneTowardTheMelee();

    private Vector2?[] SecondMirrors()
    {
        var melee = MeleeMirror();
        var ranged = RangedMirror();
        return Everyone(seat => seat switch
        {
            PartyRole.MainTank => AtTheMirror(melee, ranged, MirrorWall),
            PartyRole.MeleeDpsA => AtTheMirror(melee, ranged, MirrorMiddle),
            PartyRole.MeleeDpsB => AtTheMirror(melee, ranged, -MirrorBetween),
            PartyRole.OffTank => AtTheMirror(melee, ranged, -MirrorWall),
            _ when TowardTheMeleeGroup(seat) => AtTheMirror(ranged, melee, seat.IsDps() ? MirrorWall : MirrorMiddle),
            _ => AtTheMirror(ranged, melee, seat.IsDps() ? -MirrorWall : -MirrorBetween),
        });
    }

    private static Vector2 AroundTheMirror(int mirror, int other, float degreesTowardTheOther, float ring)
    {
        var toward = Clockwise(mirror, other) ? 1f : -1f;
        return AtBearing(BearingOf(mirror) + toward * degreesTowardTheOther, ring);
    }

    private Vector2?[] FirstBanishSpots()
    {
        var melee = MeleeMirror();
        var ranged = RangedMirror();
        if (state.FirstBanish == FruP2Banish.Pairs)
            return Everyone(seat => seat switch
            {
                PartyRole.MainTank or PartyRole.MeleeDpsB => AroundTheMirror(melee, ranged, FirstBanishPairSpread, FirstBanishPairRing),
                PartyRole.OffTank or PartyRole.MeleeDpsA => AroundTheMirror(melee, ranged, -FirstBanishPairSpread, FirstBanishPairRing),
                _ when TowardTheMeleeGroup(seat) => AroundTheMirror(ranged, melee, FirstBanishPairSpread, FirstBanishPairRing),
                _ => AroundTheMirror(ranged, melee, -FirstBanishPairSpread, FirstBanishPairRing),
            });
        return Everyone(seat => seat switch
        {
            PartyRole.MainTank => AroundTheMirror(melee, ranged, FirstBanishOuterSpread, FirstBanishOuterRing),
            PartyRole.OffTank => AroundTheMirror(melee, ranged, -FirstBanishOuterSpread, FirstBanishOuterRing),
            PartyRole.MeleeDpsA => AroundTheMirror(melee, ranged, FirstBanishInnerSpread, FirstBanishInnerRing),
            PartyRole.MeleeDpsB => AroundTheMirror(melee, ranged, -FirstBanishInnerSpread, FirstBanishInnerRing),
            _ when TowardTheMeleeGroup(seat) => seat.IsDps()
                ? AroundTheMirror(ranged, melee, FirstBanishOuterSpread, FirstBanishOuterRing)
                : AroundTheMirror(ranged, melee, FirstBanishInnerSpread, FirstBanishInnerRing),
            _ => seat.IsDps()
                ? AroundTheMirror(ranged, melee, -FirstBanishOuterSpread, FirstBanishOuterRing)
                : AroundTheMirror(ranged, melee, -FirstBanishInnerSpread, FirstBanishInnerRing),
        });
    }

    private static float LightRampantBearing(PartyRole seat) => seat switch
    {
        PartyRole.RegenHealer => 292.5f,
        PartyRole.ShieldHealer => 337.5f,
        PartyRole.MainTank => 22.5f,
        PartyRole.OffTank => 67.5f,
        PartyRole.MeleeDpsB => 112.5f,
        PartyRole.MeleeDpsA => 157.5f,
        PartyRole.CasterDps => 202.5f,
        _ => 247.5f,
    };

    private static Vector2?[] LightRampantLineUp() => Everyone(seat => AtBearing(LightRampantBearing(seat), LightRampantRing));

    private bool BothBaitersSupports => Rampant.HammerBaiters.All(baiter => !baiter.IsDps());

    private int TetherPosition(PartyRole seat) => (Rampant.Index(seat) + (BothBaitersSupports ? 1 : 0)) % 6;

    private Vector2 TowerSpot(PartyRole seat)
    {
        var tower = Tower(TowerOfPosition[TetherPosition(seat)]);
        return Flat(Vector3.Normalize(tower) * TowerEdge);
    }

    private PartyRole NorthStarter()
    {
        var baiters = Rampant.HammerBaiters.ToList();
        if (baiters[0].IsDps() != baiters[1].IsDps()) return baiters.First(baiter => !baiter.IsDps());
        return baiters.MinBy(baiter => Array.IndexOf(WestToEast, baiter));
    }

    private float FirstPuddleBearing(PartyRole baiter) => baiter == NorthStarter() ? 0f : 180f;

    private Vector2 PuddleSpot(PartyRole baiter, int dropped) => AtBearing(FirstPuddleBearing(baiter) + HammerStep * dropped, HammerRing);

    private Vector2 PastTheLastPuddle(PartyRole baiter)
        => AtBearing(FirstPuddleBearing(baiter) + HammerStep * (HammerWaves - 1) + HammerExitStep, HammerExitRing);

    private bool NorthSide(PartyRole seat) => Rampant.BaitsHammer(seat)
        ? seat != NorthStarter()
        : TetherPosition(seat) % 2 == 0;

    private Vector2?[] TowersAndFirstPuddles()
        => Everyone(seat => Rampant.BaitsHammer(seat) ? PuddleSpot(seat, 0) : TowerSpot(seat));

    private Vector2?[] Baiters(Func<PartyRole, Vector2> spot) => Some(seat => Rampant.BaitsHammer(seat) ? spot(seat) : null);

    private Vector2?[] Tethered(Func<PartyRole, Vector2> spot) => Some(seat => Rampant.BaitsHammer(seat) ? null : spot(seat));

    private static float HammerSnapshotAt(int wave) => LightRampantAt + HammerAt(wave) - FruHolyPuddles.SnapshotBeforeHit;

    private static Vector2 Sim(float north, float east) => new(east * FromSim, -north * FromSim);

    private Vector2 StackSpot(PartyRole seat) => Sim(43f, 10.8f) * (NorthSide(seat) ? 1f : -1f);

    private Vector2 AlongTheRimToTheStack(PartyRole seat)
    {
        var from = BearingOf(TowerSpot(seat));
        var to = BearingOf(StackSpot(seat));
        var turn = ((to - from) % 360f + 540f) % 360f - 180f;
        return AtBearing(from + turn / 2f, TowerEdge);
    }

    private static float BearingOf(Vector2 spot) => MathF.Atan2(spot.X, -spot.Y) * 180f / MathF.PI;

    private Vector2 OrbSafeSpot(PartyRole seat, bool first)
    {
        var wideNorth = first == Rampant.NorthOrbsFirst;
        return NorthSide(seat)
            ? Sim(wideNorth ? 36.2f : 42f, wideNorth ? 26.6f : 16.7f)
            : Sim(wideNorth ? -42f : -36.2f, wideNorth ? -16.7f : -26.6f);
    }

    private Vector2?[] ByRole(Func<PartyRole, Vector2> spot) => Everyone(spot);

    private int Stacks(PartyRole seat) => world.Party.Get(seat)?.FindStatus(StatusId.Lightsteeped)?.Stacks ?? 0;

    private Vector2 MiddleWait(PartyRole seat) => NorthSide(seat)
        ? Rampant.NorthOrbsFirst ? Sim(16.1f, 0f) : Sim(7f, 12f)
        : Rampant.NorthOrbsFirst ? Sim(-7f, -12f) : Sim(-16.1f, 0f);

    private Vector2?[] CenterTowerOrWait() => Everyone(seat => Stacks(seat) == 2 ? Vector2.Zero : MiddleWait(seat));

    private static float PairEighths(PartyRole seat) => FruLpdu.Clock(seat.IsDps() ? FruLpdu.Partner(seat) : seat) - 0.5f;

    private Vector2?[] SecondBanishSpots() => Rampant.Pairs
        ? Everyone(seat => OnTheClock(PairEighths(seat), SecondBanishPairRing))
        : Everyone(seat => OnTheClock(FruLpdu.Clock(seat), SecondBanishSpreadRing));

    private static float SwellingFrostBearing(PartyRole seat) => seat switch
    {
        PartyRole.MainTank => 0f,
        PartyRole.CasterDps => 45f,
        PartyRole.OffTank => 90f,
        PartyRole.ShieldHealer => 135f,
        PartyRole.MeleeDpsB => 180f,
        PartyRole.RegenHealer => 225f,
        PartyRole.MeleeDpsA => 270f,
        _ => 315f,
    };

    private static bool Melee(PartyRole seat) => seat is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    private static Vector2?[] MeleeSide(int side) => Some(seat => Melee(seat)
        ? AtBearing(SwellingFrostBearing(seat) + side * LightCrystalSideStep, LightCrystalSide)
        : null);

    private static Vector2 BehindItsCrystal(PartyRole seat) => AtBearing(SwellingFrostBearing(seat), SinboundBlizzardBaitRing);

    private Vector2 AsideItsFan(PartyRole seat)
    {
        var clockwise = AtBearing(SwellingFrostBearing(seat) + 90f, SinboundBlizzardSidestep);
        return new[] { BehindItsCrystal(seat) + clockwise, BehindItsCrystal(seat) - clockwise }
            .MaxBy(spot => MathF.Min(ClearOfAHiemalStorm, FromTheNearestHiemalStorm(spot)));
    }

    private float FromTheNearestHiemalStorm(Vector2 spot)
        => hiemalStorms.Select(storm => Vector2.Distance(storm, spot)).DefaultIfEmpty(float.PositiveInfinity).Min();

    private void WatchHiemalStorms()
    {
        foreach (var storm in HiemalStormsAt)
        {
            clock.Add(storm, () => hiemalStorms.AddRange(PerRole.All.Where(Melee).Select(world.Party.Get).OfType<SimCharacter>().Select(melee => Flat(melee.Position))));
            clock.Add(storm + HiemalStormGone, hiemalStorms.Clear);
        }
    }

    private static Vector2?[] RangedBehindTheirCrystals() => Some(seat => Melee(seat) ? null : BehindItsCrystal(seat));

    private Vector2?[] RangedAsideTheirFans() => Some(seat => Melee(seat) ? null : AsideItsFan(seat));

    private static Vector2?[] MeleeToTheVeil() => Some(seat => Melee(seat) ? AtBearing(SwellingFrostBearing(seat), AtTheVeil) : null);
}
