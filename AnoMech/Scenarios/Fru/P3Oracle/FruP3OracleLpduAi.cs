using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P3Apocalypse;
using AnoMech.Scenarios.Fru.P3UltimateRelativity;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P3Oracle.FruP3OracleState;
using static AnoMech.Scenarios.Fru.P3UltimateRelativity.FruP3UltimateRelativityState;
using ApocalypseState = AnoMech.Scenarios.Fru.P3Apocalypse.FruP3ApocalypseState;

namespace AnoMech.Scenarios.Fru.P3Oracle;

public sealed class FruP3OracleLpduAi : IScenarioAi<FruP3OracleState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float FromSim = 1f / 2.358f;
    private const float AroundHerRing = 2f;
    private const float RelativityMiddle = 3f * FromSim;
    private const float FireRing = 32.5f * FromSim;
    private const float FireOnTheWay = 20.5f * FromSim;
    private const float BaitRing = 23f * FromSim;
    private const float BaitAside = 4.1f * FromSim;
    private const float ShortDpsEruptionRewind = 22f * FromSim;
    private const float EruptionRewind = 20.5f * FromSim;
    private const float ShellCrusherRing = 0.5f;
    // On the edge of her hitbox (7.04 y), where the clears' tanks take Black Halo.
    private const float TankFront = 7f;
    private const float TankAside = 1f;
    private const float BehindTheOracle = 4f;
    private const float NearBox = 8.5f;
    private const float FarBox = 17.5f;
    private const float FirstWaterRing = 9.5f;
    private const float FirstWaterBearing = 300f;
    private const float GroupStackRing = 4f;
    private const float NextSpoke = 45f;
    private const float DanceBaitRing = 16f;
    private const float KnockbackPrepRing = 2.5f;
    private const float KnockbackStandOff = 2f;
    private const float KnockbackAngle = 25f;
    private const float ReturnInward = 2f;
    private const float ReturnAside = 4f;

    private static readonly PartyRole[] DpsWestFirst = [PartyRole.PhysRangedDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.CasterDps];
    private static readonly PartyRole[] SupportsWestFirst = [PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.ShieldHealer];
    private static readonly float[] BoxBearings = [325f, 262.5f, 316.5f, 284.5f];
    private static readonly float[] BoxRings = [NearBox, NearBox, FarBox, FarBox];
    private static readonly (float Off, float Ring)[] EruptionSpots = [(-2f, 11.5f), (30f, 12.5f), (-11f, 18.5f), (15f, 18.5f)];
    private static readonly float[] LaneRings = [11f, 10.5f, 12.5f, 14f];
    private static readonly float[] OthersBearings = [110f, 138f, 166f, 194f, 222f, 250f];
    private static readonly PartyRole[] OthersClockwise =
    [
        PartyRole.CasterDps, PartyRole.MeleeDpsB, PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.RegenHealer, PartyRole.PhysRangedDps,
    ];

    private FruP3OracleState state = null!;
    private SimWorld world = null!;
    private readonly int[] slots = new int[8];

    internal sealed record Beat(float At, Func<Vector2?[]> Spots, float Jitter = 0.3f, float? ArriveBy = null);

    public void Run(FruP3OracleState s, SimWorld w)
    {
        Bind(s, w);
        var ai = new AiManager(world);
        var clock = new PhaseClock(world.Events, state.StartsAt);
        var startsAt = state.StartsAt;
        var beats = Beats();
        world.Events.Add(0f, () => PutEveryoneOn(LastSpots.Before(startsAt, beats.Select(beat => (beat.At, beat.Spots)))));
        foreach (var beat in beats.Where(beat => clock.Plays(beat.At)))
            ai.Move(clock.RunTime(beat.At), () => AiMove.Create(beat.Spots()).NaturalOrder(), beat.Jitter,
                beat.ArriveBy is { } by ? clock.RunTime(by) : null);
        clock.Add(RelativityAt + 51f, FaceOutwardForShadoweye);
    }

    internal void Bind(FruP3OracleState s, SimWorld w)
    {
        state = s;
        world = w;
        SwapForTheWaters();
    }

    internal IReadOnlyList<Beat> Beats()
    {
        const float ra = RelativityAt;
        const float aa = ApocalypseAt;
        var beats = new List<Beat>
        {
            new(0f, OnTheClockAroundHer),
            new(ra + AssignAt + 0.5f, () => ByRole(CenterSpot)),
            new(ra + 19.2f, () => ByRole(role => FireSpot(role, 0)), ArriveBy: ra + FireAt(0)),
            new(ra + 23.9f, () => ByRole(role => BaitSpot(role, 0)), Jitter: 0f, ArriveBy: ra + ReturnAt(earlyReturn: true)),
        };
        beats.AddRange(LeaveNowOthersArriveBy(ra + 28.6f, role => BaitedLaser(role, 0), role => FireSpot(role, 1, onTheWay: true), ra + 30.6f));
        beats.Add(new(ra + 30.6f, () => ByRole(role => FireSpot(role, 1)), Jitter: 0f, ArriveBy: ra + FireAt(1)));
        beats.AddRange(LeaveNowOthersArriveBy(ra + 34f, role => FireWave(Relativity.Debuff(role)) == 1, role => BaitSpot(role, 1), ra + ReturnAt(earlyReturn: false), jitter: 0f));
        beats.AddRange(LeaveNowOthersArriveBy(ra + 38.7f, role => BaitedLaser(role, 1), role => FireSpot(role, 2), ra + FireAt(2)));
        beats.Add(new(ra + 45f, () => ByRole(role => BaitSpot(role, 2)), Jitter: 0f, ArriveBy: ra + LaserHitAt(2, 0)));
        beats.AddRange(LeaveNowOthersArriveBy(ra + 49.1f, role => BaitedLaser(role, 2), CenterSpot, ra + 51f));
        beats.AddRange(
        [
            new(ra + StunEndAt + 0.1f, () => ByRole(ShellCrusherSpot), ArriveBy: 83.0f),
            new(83.5f, PulsarAndBlackHaloSpots),
            new(aa + 2.2f, () => Everyone(role => BoxSpot(role, swapped: false, tanking: true))),
            new(aa + ApocalypseState.WaterAppliedAt + 0.5f, () => Everyone(role => BoxSpot(role, swapped: true, tanking: true))),
            new(aa + 18.0f, () => Everyone(FirstWaterSpot), ArriveBy: aa + 22.6f),
            new(aa + 22.85f, () => Everyone(role => BoxSpot(role, swapped: true)), ArriveBy: aa + 24.6f),
            new(aa + 25.0f, () => Everyone(EruptionSpot), Jitter: 0.2f, ArriveBy: aa + ApocalypseState.WaveAt(0) - 0.3f),
            new(aa + 36.05f, () => Everyone(LaneSpot), Jitter: 0f),
            new(aa + 37.35f, () => Everyone(role => GroupStack(role, 0f))),
            new(aa + 39.35f, () => Everyone(role => GroupStack(role, NextSpoke))),
            new(aa + 41.85f, DanceBaitAndKnockbackPrep),
            new(aa + 45.15f, () => Everyone(KnockbackSpot), Jitter: 0f),
            new(aa + 48.25f, () => Everyone(ReturnStack)),
        ]);
        return beats.OrderBy(beat => beat.At).ToList();
    }

    private FruP3UltimateRelativityState Relativity => state.Relativity;
    private ApocalypseState Apocalypse => state.Apocalypse;

    private IEnumerable<Beat> LeaveNowOthersArriveBy(float at, Func<PartyRole, bool> leaveNow, Func<PartyRole, Vector2> spot, float arriveBy,
        float jitter = 0.3f)
    {
        yield return new(at, () => Some(role => leaveNow(role) ? spot(role) : null), jitter);
        yield return new(at, () => Some(role => leaveNow(role) ? null : spot(role)), jitter, arriveBy);
    }

    private void PutEveryoneOn(Vector2?[] spots)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private void FaceOutwardForShadoweye()
    {
        foreach (var role in PerRole.All)
            if (world.Party.Get(role) is { } member && member.IsAlive() && world.Party.IsBotDriven(member))
            {
                member.StopMoving();
                var outward = HourglassDirection(role) * 100f;
                member.Face(member.Position + new Vector3(outward.X, 0f, outward.Y));
            }
    }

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

    private static Vector2?[] ByRole(Func<PartyRole, Vector2> spot) => Everyone(spot);

    private static Vector2?[] OnTheClockAroundHer() => Everyone(seat => FruLpdu.Direction(FruLpdu.Clock(seat)) * AroundHerRing);

    private int HourglassClock(PartyRole role) => Relativity.Debuff(role) switch
    {
        RelativityDebuff.ShortDps => WestOfItsPair(role, DpsWestFirst) ? 5 : 3,
        RelativityDebuff.ShortSupport => 0,
        RelativityDebuff.MediumDps => 2,
        RelativityDebuff.MediumSupport => 6,
        RelativityDebuff.LongSupport => WestOfItsPair(role, SupportsWestFirst) ? 7 : 1,
        _ => 4,
    };

    private bool WestOfItsPair(PartyRole role, PartyRole[] westFirst)
        => westFirst.First(other => Relativity.Debuff(other) == Relativity.Debuff(role)) == role;

    private bool BaitedLaser(PartyRole role, int wave) => Wave(HourglassClock(role)) == wave;

    private Vector2 HourglassDirection(PartyRole role) => Flat(Relativity.Direction(HourglassClock(role)));

    private Vector2 OnTheHourglassClock(PartyRole role, float ring) => HourglassDirection(role) * ring;

    private Vector2 CenterSpot(PartyRole role) => OnTheHourglassClock(role, RelativityMiddle);

    private Vector2 LaserBait(PartyRole role)
    {
        var direction = HourglassDirection(role);
        var aside = new Vector2(-direction.Y, direction.X);
        return direction * BaitRing + aside * (Relativity.Clockwise(HourglassClock(role)) ? -1f : 1f) * BaitAside;
    }

    private Vector2 FireSpot(PartyRole role, int wave, bool onTheWay = false)
        => OnTheHourglassClock(role, Relativity.HasFire(role, wave) ? (onTheWay ? FireOnTheWay : FireRing) : RelativityMiddle);

    private Vector2 BaitSpot(PartyRole role, int wave)
    {
        if (BaitedLaser(role, wave)) return LaserBait(role);
        if (wave == 0 && Relativity.DarkEruption(role))
            return OnTheHourglassClock(role, Relativity.Debuff(role) == RelativityDebuff.ShortDps ? ShortDpsEruptionRewind : EruptionRewind);
        return CenterSpot(role);
    }

    private Vector2 ShellCrusherSpot(PartyRole role) => OnTheHourglassClock(role, ShellCrusherRing);

    private static Vector2?[] PulsarAndBlackHaloSpots() => Everyone(role => role switch
    {
        PartyRole.MainTank => new Vector2(-TankAside, -TankFront),
        PartyRole.OffTank => new Vector2(TankAside, -TankFront),
        _ => AtBearing(OthersBearings[Array.IndexOf(OthersClockwise, role)], BehindTheOracle),
    });

    private void SwapForTheWaters()
    {
        for (var i = 0; i < slots.Length; i++) slots[i] = i;
        var supports = WaterAdjusters(0);
        var dps = WaterAdjusters(4);
        for (var i = 0; i < supports.Count && i < dps.Count; i++)
            (slots[supports[i]], slots[dps[i]]) = (slots[dps[i]], slots[supports[i]]);
    }

    private List<int> WaterAdjusters(int first) => Enumerable.Range(first, 4)
        .Where(i => Enumerable.Range(first, 4).Any(other => other != i && Apocalypse.WaterDurations[other] == Apocalypse.WaterDurations[i])
            && Enumerable.Range(first, 4).First(other => Apocalypse.WaterDurations[other] == Apocalypse.WaterDurations[i]) == i)
        .ToList();

    private int Slot(PartyRole role, bool swapped = true) => swapped ? slots[(int)role] : (int)role;

    private bool InSupportGroup(PartyRole role, bool swapped = true) => Slot(role, swapped) < 4;

    private float GroupTurn(PartyRole role, bool swapped = true) => InSupportGroup(role, swapped) ? 0f : 180f;

    private Vector2 BoxSpot(PartyRole role, bool swapped, bool tanking = false)
    {
        var corner = Slot(role, swapped) % 4;
        var ring = tanking && role == PartyRole.MainTank ? NearBox : BoxRings[corner];
        return AtBearing(BoxBearings[corner] + GroupTurn(role, swapped), ring);
    }

    private Vector2 FirstWaterSpot(PartyRole role) => AtBearing(FirstWaterBearing + GroupTurn(role), FirstWaterRing);

    private int Turning => Apocalypse.Clockwise ? 1 : -1;

    private int SafeSpoke(PartyRole role)
    {
        var behindTheFirst = ((Apocalypse.Rotation - Turning) % 8 + 8) % 8;
        var opposite = (behindTheFirst + 4) % 8;
        var supportsSpoke = behindTheFirst is 5 or 6 or 7 or 0 ? behindTheFirst : opposite;
        return InSupportGroup(role) ? supportsSpoke : (supportsSpoke + 4) % 8;
    }

    private Vector2 OffTheSafeSpoke(PartyRole role, float off, float ring) => AtBearing(SafeSpoke(role) * 45f - Turning * off, ring);

    private Vector2 EruptionSpot(PartyRole role)
    {
        var (off, ring) = EruptionSpots[OnItsOwnSideFacingHer(Slot(role) % 4)];
        return OffTheSafeSpoke(role, off, ring);
    }

    private int OnItsOwnSideFacingHer(int corner) => Apocalypse.Clockwise ? corner : corner ^ 1;

    private Vector2 LaneSpot(PartyRole role) => OffTheSafeSpoke(role, 0f, LaneRings[Slot(role) % 4]);

    private Vector2 GroupStack(PartyRole role, float off) => OffTheSafeSpoke(role, off, GroupStackRing);

    private Vector2?[] DanceBaitAndKnockbackPrep() => Everyone(role => role == PartyRole.OffTank
        ? OffTheSafeSpoke(PartyRole.OffTank, NextSpoke, DanceBaitRing)
        : OffTheSafeSpoke(PartyRole.OffTank, NextSpoke, KnockbackPrepRing));

    private Vector2 OracleAt()
    {
        var oracle = world.Children.OfType<SimEnemy>().FirstOrDefault(enemy => enemy.BNpcBaseId == BNpcBaseId.OracleP3);
        return oracle is null ? Vector2.Zero : Flat(oracle.Position);
    }

    private static Vector2 Inward(Vector2 from) => from.LengthSquared() > 0.01f ? Vector2.Normalize(-from) : new Vector2(0f, 1f);

    private static Vector2 TurnedClockwise(Vector2 v, float degrees)
    {
        var angle = degrees * MathF.PI / 180f;
        return new Vector2(v.X * MathF.Cos(angle) - v.Y * MathF.Sin(angle), v.X * MathF.Sin(angle) + v.Y * MathF.Cos(angle));
    }

    private float KnockbackSide(PartyRole role) => InSupportGroup(role) ? 1f : -1f;

    private Vector2 KnockbackSpot(PartyRole role)
    {
        var oracle = OracleAt();
        return oracle + TurnedClockwise(Inward(oracle), KnockbackSide(role) * KnockbackAngle) * KnockbackStandOff;
    }

    private Vector2 ReturnStack(PartyRole role)
    {
        var oracle = OracleAt();
        var inward = Inward(oracle);
        return oracle + inward * ReturnInward + TurnedClockwise(inward, 90f) * KnockbackSide(role) * ReturnAside;
    }
}
