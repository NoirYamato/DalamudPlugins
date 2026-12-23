using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using AnoMech.Scenarios.Top;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5Constants;
using static AnoMech.Scenarios.Umad.UmadBots;
using Fight = AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5KingThordanScenario;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

public sealed class DsrP5KingThordanLpduAi : IScenarioAi<DsrP5KingThordanState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float ToTheMiddle = 20.5f;
    private const float TethersRead = 34.9f;
    private const float EastSettles = 39.3f;
    private const float OffTheTwisters = 41.32f;
    private const float ToTheCones = 42f;
    private const float ConesSettle = 45f;
    private const float ConesOver = 47.05f;
    private const float CauterizeFixed = 47.9f;
    private const float LiquidHeavenOver = 51.7f;
    private const float AltarFlareOver = 51.6f;
    private const float FirstPuddlePassed = 49.2f;
    private const float LightningReadUntil = 52.9f;
    private const float WrathOver = 55.6f;

    private const float PuddlesGone = 63.2f;

    private const float LineForms = 94.2f;
    private const float DoomsRead = 97.6f;
    private const float OrderSettles = 98.2f;
    private const float ToTheStorm = 98.7f;
    private const float StormRead = 100.2f;
    private const float StormDives = 105.7f;
    private const float OffTheNextTwisters = 106.87f;
    private const float ThirdRingOver = 108.15f;
    private const float SymbolsOut = 114.3f;
    private const float SymbolsRead = 114.8f;
    private const float SymbolsSettle = 116.9f;
    private const float KnockbackSettles = 118.2f;
    private const float LooksAway = 118.9f;
    private const float Landed = 120.54f;
    private const float SpreadsOver = 122.2f;
    private const float MeteorsRead = 124.2f;
    private const float MeteorPressUntil = 128f;

    private const float FirstInvulnerabilityAt = 70.4f;
    private const float FirstSwapAt = 73f;
    private const float LateSwapAt = 73.6f;
    private const float OffTankTakesOverAt = 79.6f;
    private const float SecondSwapAfter = 17.6f;

    private const float KnockbackRing = 2.1f;
    private const float RimSpot = 19.6f;
    private const float Level = 1f;

    private const float StrideSmoothing = 0.15f;
    private const float FasterThanAnyoneRuns = 12f;
    private const float Walking = 2.5f;
    private const float OnAPlace = 2.5f;
    private const float HeadedWithin = 45f, HeadedApart = 4f;

    private static readonly PartyRole[] EastOrder = [MainTank, OffTank, MeleeDpsA, MeleeDpsB, RegenHealer, ShieldHealer, CasterDps, PhysRangedDps];

    private static readonly Dictionary<PartyRole, Vector2> Arrival = new()
    {
        [MainTank] = new(0f, 5.3f), [OffTank] = new(3.4f, -4.1f), [MeleeDpsA] = new(-1.6f, -5f), [MeleeDpsB] = new(1.4f, -5f),
        [RegenHealer] = new(-3.6f, -6.4f), [ShieldHealer] = new(3.6f, -6.6f), [PhysRangedDps] = new(-1.9f, -8f), [CasterDps] = new(1.7f, -8f),
    };

    private static readonly Vector2 IgnasseSpot = new(-9.6f, 17.7f);
    private static readonly Vector2 VellguineSpot = new(9.8f, 17.6f);
    private static readonly Vector2 BlueSpot = new(-17.5f, -9.6f);
    private static readonly Vector2[] East = [new(17.3f, -9.5f), new(18.7f, -5.5f), new(18.7f, 0.1f), new(18.3f, 4.2f), new(16.7f, 8.9f)];
    private static readonly Vector2[] EastStep = [new(14.2f, -6.8f), new(15.4f, -3.2f), new(14.6f, 0.6f), new(14.4f, 4.4f), new(13.6f, 7.5f)];

    private static readonly Vector2 IgnasseCone = AtBearing(269f, 18.3f);
    private static readonly Vector2 VellguineCone = AtBearing(232f, 18.1f);
    private static readonly Vector2 BlueCone = AtBearing(313f, 18.9f);
    private static readonly Vector2[] EastCones = [AtBearing(45f, 18f), AtBearing(74f, 15f), AtBearing(103f, 14f), AtBearing(134f, 17f)];
    private static readonly Vector2 CauterizeCone = new(0f, -19.4f);

    private static readonly float[] LiquidHeavenAt = [46.99f, 48.14f, 49.34f, 50.44f, 51.64f];
    private static readonly Vector2[][] LiquidHeavenWalks =
    [
        [new(15.5f, -7.5f), new(16.5f, -2f), new(15.5f, 3.8f), new(10.5f, 6.5f)],
        [new(17.5f, 0.5f), new(17.5f, 5.5f), new(14f, 9.5f), new(9.8f, 6f)],
        [new(16.5f, -1.8f), new(15.2f, -7.6f), new(10.4f, -6.3f), new(8.6f, -1.1f)],
        [new(17f, 8.5f), new(18f, 3f), new(14.5f, -1.5f), new(9.8f, 2.7f)],
    ];
    private static readonly Vector2 AwayFromThePuddles = new(-4f, 0f);

    private static readonly float[] AltarFlareAt = [46.94f, 48.40f, 49.92f, 51.44f];
    private static readonly Vector2[] FlareFromTheRim = [new(0f, -13.5f), new(5f, -6f), new(-2f, -4.5f)];
    private static readonly Vector2[] FlareFromTheFarSide = [new(-15.5f, -7f), new(-12.5f, -1.2f), new(-8.5f, -0.2f)];
    private static readonly Vector2[] FlareFromTheWest = [new(-17.5f, -6f), new(-11.5f, -6.5f), new(-8.5f, -0.2f)];
    private static readonly Vector2[] FlareFromTheNearSide = [new(-16.5f, 5f), new(-12.5f, -0.8f), new(-8.5f, -0.2f)];

    private static readonly Vector2 InTheHole = new(0f, 5.9f);
    private static readonly Vector2 LightningSpot = new(3.8f, 11.9f);
    private static readonly Vector2 InsideTheFirstPuddle = new(4f, -2f);

    private static readonly float[] LineX = [-13.2f, -10.2f, -6.9f, -4f, 4.1f, 7.1f, 10.2f, 13.3f];
    private static readonly Vector2[] DoomStorm = [new(-13f, 0.3f), new(-12.4f, -15.6f), new(12.7f, -15.6f), new(13f, -0.1f)];
    private static readonly Vector2[] SparedStorm = [new(-20.1f, 0.1f), new(-12.5f, 15.6f), new(12.6f, 15.6f), new(20.1f, -0.1f)];
    private static readonly Vector2[] DoomBehindTheRing = [new(-6.9f, -5.5f), new(-7.1f, -15f), new(7.8f, -15.1f), new(7.1f, -4.4f)];
    private static readonly Vector2[] SparedBehindTheRing = [new(-13.3f, 7f), new(-6.5f, 11.7f), new(6.5f, 12f), new(12.8f, 7.6f)];
    private static readonly Vector2[] DoomMiddle = [new(-7.2f, -0.3f), new(-2.2f, 3.6f), new(3f, 3.4f), new(8.4f, -0.1f)];
    private static readonly Vector2[] SparedMiddle = [new(-5.1f, -5.2f), new(-1.5f, -5.1f), new(1.9f, -5f), new(5.4f, -5.2f)];
    private static readonly float[] AnchorRadius = [4.6f, 4.2f, 4.5f, 5.6f];

    private static readonly Vector2 MainTankHolds = new(0f, 5.3f);
    private static readonly Vector2 OffTankHolds = new(5.3f, 0f);

    private static readonly Vector2[] LimitBreakLines = [new(-15f, -12.6f), new(15f, -12.6f)];

    private DsrP5KingThordanState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private List<PartyRole> east = [];
    private List<PartyRole> cones = [];
    private List<PartyRole> lightning = [];
    private List<PartyRole> doomed = [];
    private List<PartyRole> spared = [];
    private readonly Dictionary<PartyRole, Vector2> rays = [];
    private bool pressed;
    private bool swapped;
    private int side;
    private Vector2? humanWasAt;
    private Vector2 humansStride;

    public void Run(DsrP5KingThordanState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        var wrath = state.Wrath;
        east = [.. EastOrder.Where(seat => !wrath.IsOuter(seat))];
        cones = [.. east.Where(seat => seat != wrath.Cauterize)];
        lightning = [.. wrath.Thunderstruck.OrderBy(seat => ConeOf(seat).X)];
        doomed = [.. state.Line.Where(state.Death.IsDoomed)];
        spared = [.. state.Line.Where(seat => !state.Death.IsDoomed(seat))];
        rays.Clear();
        pressed = false;
        swapped = false;
        side = 0;
        humanWasAt = null;
        humansStride = Vector2.Zero;
        if (state.StartsAt > SymbolsOut) ReadTheSymbols(AtTheMiddle);

        world.Events.Add(0f, () => Place(world, seat => Want(seat, state.StartsWith == DsrP5KingThordanPart.Meteors ? Landed : clock.StartsAt)));
        clock.Add(EastSettles, () => MakeRoom(east, East, InWrath));
        clock.Add(ConesSettle, () => MakeRoom(cones, EastCones, InWrath));
        clock.Add(ConesOver, () => lightning = [.. wrath.Thunderstruck.OrderBy(seat => Standing(seat) is { } at ? InWrath(at).X : ConeOf(seat).X)]);
        clock.Add(OrderSettles, SortTheLine);
        clock.Add(SymbolsOut, () => ReadTheSymbols(StandingInDeath));
        clock.Add(SymbolsSettle, RoomForTheHumansRay);
        clock.Add(KnockbackSettles, RoomForTheHumansRay);
        clock.Add(LooksAway, () => DsrP5DeathOfTheHeavensAi.FaceAwayFromBothGazes(world, state.King?.Enemy?.Position ?? Vector3.Zero, state.Death.Eye));

        clock.Add(FirstInvulnerabilityAt, () =>
        {
            if (state.TankPlan == DsrP5TankPlan.Invulnerability && Holder() is { } tank && Seat(tank).IsTank()) TankPresses.Invulnerability(tank, JobId.Paladin);
        });
        clock.Add(FirstSwapAt, () =>
        {
            if (state.TankPlan == DsrP5TankPlan.Swap) TakeOver();
        });
        clock.Add(LateSwapAt, () =>
        {
            if (Holder() is { } tank && TankPresses.InvulnerabilityUp(tank) || Holder()?.HasStatus(StatusId.SlashingResistanceDown) != true) return;
            TakeOver();
        });
        clock.Add(OffTankTakesOverAt, () =>
        {
            if (state.TankPlan == DsrP5TankPlan.Invulnerability) Provoke(OffTank);
        });
    }

    public void Tick(DsrP5KingThordanState s, SimWorld w, float delta)
    {
        var now = clock.Now;
        WatchTheHumansStride(delta);
        if (now is >= ConesOver and < LightningReadUntil) LeaveTheHumanItsLightning();
        if (now is >= StormRead and < StormDives)
        {
            LeaveTheHumanItsStorm(doomed, DoomStorm, now);
            LeaveTheHumanItsStorm(spared, SparedStorm, now);
        }
        SwapForTheLastMights(now);
        PressTheLimitBreak(now);
        if (now is >= LooksAway and < Landed) return;
        Drive(world, (seat, _) => Want(seat, now));
    }

    internal Vector2 SpotOf(PartyRole seat, float now) => Want(seat, now);

    internal Vector2 LightningPlace(int place) => Dive(Lightning(place));

    internal Vector2 StormPlace(PartyRole seat, int place) => War((state.Death.IsDoomed(seat) ? DoomStorm : SparedStorm)[place]);

    internal bool PressesTheLimitBreak(PartyRole seat, float now)
        => now is >= MeteorsRead and <= MeteorPressUntil && seat == LimitBreakSeat()
           && (seat != PhysRangedDps || Standing(seat) is { } at && Vector2.Distance(at, LimitBreakLine()) <= 1.5f);

    internal SimEnemy? LimitBreakTarget(PartyRole seat) => state.Meteors[seat != PhysRangedDps ? 0 : side < 0 ? 1 : 7];

    private Vector2 Want(PartyRole seat, float now) => now switch
    {
        < ToTheMiddle => Arrival[seat],
        < TethersRead => Shoulder(seat) * 3.4f,
        < WrathOver => Dive(InWrath(seat, now)),
        < PuddlesGone => CloseBy(AroundHim(seat)) + Dive(AwayFromThePuddles),
        < LineForms => AroundHim(seat),
        < SpreadsOver => War(InDeath(seat, now)),
        _ => state.ReturnedAt is null ? AtTheMeteors(seat, now) : AroundHim(seat),
    };

    private Vector2 InWrath(PartyRole seat, float now)
    {
        if (now < ToTheCones) return OffTheDive(seat, now);
        if (now < ConesOver) return ConeOf(seat);
        var wrath = state.Wrath;
        if (seat == wrath.LiquidHeaven && now < LiquidHeavenOver) return Dropping(seat, now);
        if (seat == wrath.AltarFlare && now < AltarFlareOver) return Chased(seat, now);
        if (seat == wrath.Cauterize && now < CauterizeFixed) return ConeOf(seat);
        var struck = lightning.IndexOf(seat);
        if (struck < 0) return TowardsGrinnaux(InTheHole) + Shoulder(seat);
        return now < FirstPuddlePassed && ComesPastLiquidHeaven(seat) ? TowardsGrinnaux(InsideTheFirstPuddle) : Lightning(struck);
    }

    private Vector2 OffTheDive(PartyRole seat, float now)
    {
        var wrath = state.Wrath;
        var steps = now >= OffTheTwisters;
        if (seat == wrath.IgnasseTether) return steps ? IgnasseCone : IgnasseSpot;
        if (seat == wrath.VellguineTether) return steps ? VellguineCone : VellguineSpot;
        if (seat == wrath.SkywardLeap) return steps ? BlueCone : BlueSpot;
        return (steps ? EastStep : East)[east.IndexOf(seat)];
    }

    private Vector2 ConeOf(PartyRole seat)
    {
        var wrath = state.Wrath;
        if (seat == wrath.IgnasseTether) return IgnasseCone;
        if (seat == wrath.VellguineTether) return VellguineCone;
        if (seat == wrath.SkywardLeap) return BlueCone;
        if (seat == wrath.Cauterize) return TowardsGrinnaux(CauterizeCone);
        return EastCones[cones.IndexOf(seat)];
    }

    private Vector2 Dropping(PartyRole seat, float now)
    {
        var walk = LiquidHeavenWalks[ConesFromTheFarSide(seat)];
        var next = LiquidHeavenAt.Count(at => at < now);
        return next == 0 ? ConeOf(seat) : TowardsGrinnaux(walk[Math.Min(next, walk.Length) - 1]);
    }

    private bool ComesPastLiquidHeaven(PartyRole seat) => cones.Contains(seat) && ConesFromTheFarSide(seat) < EastCones.Length / 2;

    private int ConesFromTheFarSide(PartyRole seat)
        => state.Wrath.GrinnauxNearVedrfolnir ? EastCones.Length - 1 - cones.IndexOf(seat) : cones.IndexOf(seat);

    private Vector2 Chased(PartyRole seat, float now)
    {
        if (seat == state.Wrath.Cauterize && now < CauterizeFixed) return ConeOf(seat);
        var next = AltarFlareAt.Count(at => at < now);
        if (next == 0) return ConeOf(seat);
        var walk = seat == state.Wrath.Cauterize ? FlareFromTheRim : TowardsGrinnaux(ConeOf(seat)).Y switch
        {
            < -6f => FlareFromTheFarSide,
            > 6f => FlareFromTheNearSide,
            _ => FlareFromTheWest,
        };
        return TowardsGrinnaux(walk[Math.Min(next, walk.Length) - 1]);
    }

    private Vector2 Lightning(int place) => TowardsGrinnaux(LightningSpot with { X = place == 0 ? -LightningSpot.X : LightningSpot.X });

    private Vector2 TowardsGrinnaux(Vector2 spot) => state.Wrath.GrinnauxNearVedrfolnir ? spot with { Y = -spot.Y } : spot;

    private Vector2 InDeath(PartyRole seat, float now)
    {
        var doom = state.Death.IsDoomed(seat);
        var place = Math.Max(0, (doom ? doomed : spared).IndexOf(seat));
        return now switch
        {
            < DoomsRead => new Vector2(LineX[IndexOf(state.Line, seat)], 0f),
            < ToTheStorm => new Vector2(LineX[IndexOf(state.Line, seat)], doom ? -3.6f : 3.3f),
            < OffTheNextTwisters => (doom ? DoomStorm : SparedStorm)[place],
            < ThirdRingOver => (doom ? DoomBehindTheRing : SparedBehindTheRing)[place],
            < SymbolsRead => (doom ? DoomMiddle : SparedMiddle)[place],
            < SymbolsSettle => Ray(seat) * AnchorOut(seat),
            < Landed => Ray(seat) * KnockbackRing,
            _ => doom ? OnThePuddle(seat) : Ray(seat) * RimSpot,
        };
    }

    private Vector2 AroundHim(PartyRole seat)
    {
        if (seat.IsTank()) return Holds(seat);
        var (main, off) = (StandsAt(MainTank), StandsAt(OffTank));
        var axis = Vector2.Normalize(main) + Vector2.Normalize(off);
        var away = Vector2.Normalize(axis.Length() < 0.4f ? new Vector2(-main.Y, main.X) : -axis);
        var aside = new Vector2(-away.Y, away.X);
        var (outward, across) = seat switch
        {
            MeleeDpsA => (4.6f, -1.2f),
            MeleeDpsB => (4.6f, 1.2f),
            RegenHealer => (6.2f, -1.9f),
            ShieldHealer => (6.2f, 1.9f),
            PhysRangedDps => (7.4f, -0.8f),
            _ => (7.4f, 0.8f),
        };
        return away * outward + aside * across;
    }

    private static Vector2 CloseBy(Vector2 spot) => spot * MathF.Min(1f, 4.3f / spot.Length());

    private Vector2 Holds(PartyRole tank)
    {
        var usual = tank == MainTank ? MainTankHolds : OffTankHolds;
        if (HumanBesideHim(tank == MainTank ? OffTank : MainTank) is not { } theirs) return usual;
        var at = Vector2.Normalize(theirs);
        Vector2[] beside = [new(-at.Y, at.X), new(at.Y, -at.X)];
        return beside.MinBy(way => Vector2.Distance(way * usual.Length(), usual)) * usual.Length();
    }

    private Vector2 StandsAt(PartyRole tank) => HumanBesideHim(tank) ?? Holds(tank);

    private Vector2? HumanBesideHim(PartyRole tank)
        => Human(tank) is { } human && Flat(human.Position) is var at && at.Length() is > 2f and < 9f ? at : null;

    private Vector2 AtTheMeteors(PartyRole seat, float now)
    {
        if (seat == PhysRangedDps && LimitBreakSeat() == PhysRangedDps && !Landing()) return LimitBreakLine();
        var next = Fight.MeteorOrder.FirstOrDefault(point => state.Meteors[point] is not null, now < Fight.MeteorsFallAt[^1] ? Fight.MeteorOrder[0] : Fight.MeteorOrder[Fight.MeteorsFallAt.Length - 1]);
        var towards = Flat(Direction.All[next].Apply(new Vector3(0f, 0f, -1f)));
        var aside = new Vector2(-towards.Y, towards.X);
        var (outward, across) = seat switch
        {
            MainTank => (11.3f, -1.5f),
            OffTank => (11.3f, 1.5f),
            MeleeDpsA => (11f, -0.5f),
            MeleeDpsB => (11f, 0.5f),
            RegenHealer => (5.5f, -1.5f),
            ShieldHealer => (5.5f, 1.5f),
            PhysRangedDps => (4f, -0.7f),
            _ => (4f, 0.7f),
        };
        return towards * outward + aside * across;
    }

    private Vector2 LimitBreakLine()
    {
        if (side == 0) side = Standing(PhysRangedDps) is { X: > 0f } ? 1 : -1;
        return LimitBreakLines[side < 0 ? 0 : 1];
    }

    private bool Landing() => state.LimitBreaks is { } limitBreaks && limitBreaks.Presses.Any(press => press.Level == TopP6LimitBreaks.Bars && press.ResolvedAt is not null);

    private void SortTheLine()
    {
        doomed = [.. WestToEast(doomed)];
        spared = [.. WestToEast(spared)];
    }

    private IEnumerable<PartyRole> WestToEast(IEnumerable<PartyRole> seats)
        => seats.OrderBy(seat => Standing(seat) is { } at ? InDeath(at).X : LineX[IndexOf(state.Line, seat)]);

    private Vector2 AtTheMiddle(PartyRole seat)
        => state.Death.IsDoomed(seat) ? DoomMiddle[Math.Max(0, doomed.IndexOf(seat))] : SparedMiddle[Math.Max(0, spared.IndexOf(seat))];

    private Vector2 StandingInDeath(PartyRole seat) => Standing(seat) is { } at ? InDeath(at) : AtTheMiddle(seat);

    private void ReadTheSymbols(Func<PartyRole, Vector2> stands)
    {
        rays.Clear();
        var symbols = state.Symbols.Count > 0 ? state.Symbols : state.Death.Markers([doomed[0], doomed[^1]]);
        var circles = doomed.Where(seat => symbols.GetValueOrDefault(seat) == PlaystationMarker.Circle).OrderBy(seat => stands(seat).X).ToList();
        var anchors = doomed.Except(circles).OrderBy(seat => stands(seat).X).ToList();
        for (var i = 0; i < circles.Count; i++) rays[circles[i]] = Ray(i == 0 ? 0 : 3);
        for (var i = 0; i < anchors.Count; i++) rays[anchors[i]] = Ray(i == 0 ? 1 : 2);
        foreach (var seat in spared) rays[seat] = Across(seat, symbols, stands);
    }

    private Vector2 Across(PartyRole seat, IReadOnlyDictionary<PartyRole, PlaystationMarker> symbols, Func<PartyRole, Vector2> stands)
    {
        if (!symbols.TryGetValue(seat, out var symbol)) return -Vector2.UnitY;
        var partner = symbols.Where(entry => entry.Value == symbol && entry.Key != seat).Select(entry => (PartyRole?)entry.Key).FirstOrDefault();
        if (partner is { } doom && state.Death.IsDoomed(doom)) return -rays[doom];
        if (partner is not { } other) return -Vector2.UnitY;
        var (mine, theirs) = (stands(seat), stands(other));
        var north = MathF.Abs(mine.Y - theirs.Y) > Level ? mine.Y < theirs.Y : mine.X < theirs.X;
        return north ? -Vector2.UnitY : Vector2.UnitY;
    }

    private void RoomForTheHumansRay()
    {
        if (Human() is not { } human || !rays.TryGetValue(human.Seat, out var theirs)) return;
        var at = InDeath(human.At);
        if (at.Length() is < 1f or > 9f) return;
        var dooms = state.Death.IsDoomed(human.Seat);
        if (!dooms && !IsCross(human.Seat)) return;
        var holder = (dooms ? doomed : spared.Where(IsCross)).Where(rays.ContainsKey).MaxBy(seat => Vector2.Dot(rays[seat], Vector2.Normalize(at)));
        if (holder == human.Seat) return;
        (rays[human.Seat], rays[holder]) = (rays[holder], theirs);
        foreach (var seat in spared.Where(seat => !IsCross(seat))) rays[seat] = Across(seat, state.Symbols, StandingInDeath);
    }

    private bool IsCross(PartyRole seat) => state.Symbols.TryGetValue(seat, out var symbol) && symbol == PlaystationMarker.Cross;

    private Vector2 Ray(int puddle) => Vector2.Normalize(PuddleBy(SparedStorm[puddle]));

    private Vector2 PuddleBy(Vector2 usual)
    {
        var near = state.Wings.Select(wing => InDeath(Flat(wing))).Where(wing => Vector2.Distance(wing, usual) < 9f).ToList();
        return near.Count == 0 ? usual : near.MinBy(wing => Vector2.Distance(wing, usual));
    }

    private Vector2 Ray(PartyRole seat) => rays.TryGetValue(seat, out var ray) ? ray : -Vector2.UnitY;

    private float AnchorOut(PartyRole seat)
    {
        var ray = Ray(seat);
        return AnchorRadius[Enumerable.Range(0, SparedStorm.Length).MaxBy(i => MathF.Abs(Vector2.Dot(ray, Vector2.Normalize(SparedStorm[i]))))];
    }

    private Vector2 OnThePuddle(PartyRole seat)
    {
        var usual = Ray(seat) * RimSpot;
        var live = world.Children.OfType<SimEventObject>().Where(o => o.IsAlive && o.EObjRowId == EObjId.WingsOfSalvationPuddle)
            .Select(o => InDeath(Flat(o.Position))).ToList();
        if (live.Count == 0 || world.Party.Get(seat)?.HasStatus(StatusId.Doom) != true) return PuddleBy(usual);
        return live.MinBy(puddle => Vector2.Distance(puddle, usual));
    }

    private void SwapForTheLastMights(float now)
    {
        if (swapped || state.ReturnedAt is not { } back || now < back + Fight.SecondQuagaAfterReturn + SecondSwapAfter) return;
        swapped = true;
        if (Holder() is { } tank && !TankPresses.InvulnerabilityUp(tank)) TakeOver();
    }

    private void TakeOver()
    {
        if (Holder() is { } tank) Provoke(Seat(tank) == MainTank ? OffTank : MainTank);
    }

    private void Provoke(PartyRole seat)
    {
        if (world.Party.Get(seat) is not { } tank || !tank.IsAlive() || state.King?.Enemy is not { } king || king.Target == tank) return;
        if (tank is ISimPartyMember member && !TankPresses.HasAnInvulnerability(member.ClassJob)) king.Provoke(tank);
        else (tank as ISimPartyMember)?.UseAction(JobActions.Provoke, king);
    }

    private SimCharacter? Holder() => state.King?.Target;

    private static PartyRole Seat(SimCharacter member) => member is ISimPartyMember { Role: var role } ? role : MainTank;

    private PartyRole LimitBreakSeat()
    {
        var first = state.MeteorLimitBreak == DsrP5MeteorLimitBreak.Caster ? CasterDps : PhysRangedDps;
        var second = first == CasterDps ? PhysRangedDps : CasterDps;
        return world.Party.Get(first)?.IsAlive() == true ? first : second;
    }

    private void PressTheLimitBreak(float now)
    {
        if (pressed || state.LimitBreaks is not { } limitBreaks) return;
        var seat = LimitBreakSeat();
        if (!PressesTheLimitBreak(seat, now) || world.Party.Get(seat) is not { } member || !member.IsAlive()) return;
        pressed = true;
        var job = JobOf(member, seat);
        var fits = Fits(seat, job);
        if (fits && member is SimPlayer && (state.PlayerPressesItsOwnLimitBreaks || !world.Party.IsBotDriven(member))) return;
        limitBreaks.Press(seat, fits ? job : BotJob(seat), LimitBreakTarget(seat), clock.RunTime(MeteorPressUntil));
    }

    private static uint JobOf(SimCharacter member, PartyRole seat) => member switch
    {
        SimPartyNpc bot => bot.ClassJob,
        SimPlayer => Natives.BattleCharas.LocalPlayer.ClassJob,
        _ => BotJob(seat),
    };

    private static uint BotJob(PartyRole seat) => PartyPresets.Standard[(int)seat].ClassJob;

    private static bool Fits(PartyRole seat, uint job)
        => TopP6LimitBreaks.KindOf(job) == TopP6LimitBreaks.KindOf(seat) && LimitBreakHandler.ActionId(job, TopP6LimitBreaks.Bars) != 0;

    private void MakeRoom(List<PartyRole> order, IReadOnlyList<Vector2> spots, Func<Vector2, Vector2> into, float onlyWithin = 7f)
    {
        if (Human() is not { } human || order.IndexOf(human.Seat) is var held && held < 0) return;
        var at = into(human.At);
        var nearest = Enumerable.Range(0, order.Count).MinBy(i => Vector2.Distance(spots[i], at));
        if (nearest == held || Vector2.Distance(spots[nearest], at) > onlyWithin) return;
        order.RemoveAt(held);
        order.Insert(nearest, human.Seat);
    }

    private void LeaveTheHumanItsLightning()
    {
        if (Human() is not { } human || lightning.IndexOf(human.Seat) is var held && held < 0) return;
        if (LightningHeadedFor(InWrath(human.At), InWrath(humansStride)) is { } place && place != held) lightning.Reverse();
    }

    private int? LightningHeadedFor(Vector2 at, Vector2 stride)
    {
        Vector2[] places = [Lightning(0), Lightning(1)];
        for (var place = 0; place < places.Length; place++)
            if (Vector2.Distance(places[place], at) < OnAPlace) return place;
        if (stride.Length() < Walking) return null;
        var (west, east) = (DegreesOff(stride, places[0] - at), DegreesOff(stride, places[1] - at));
        return MathF.Min(west, east) > HeadedWithin || MathF.Abs(west - east) < HeadedApart ? null : west < east ? 0 : 1;
    }

    private static float DegreesOff(Vector2 stride, Vector2 way)
        => MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(stride), Vector2.Normalize(way)), -1f, 1f)) * 180f / MathF.PI;

    private void LeaveTheHumanItsStorm(List<PartyRole> order, IReadOnlyList<Vector2> spots, float now)
    {
        if (Human() is not { } human || order.IndexOf(human.Seat) is var held && held < 0) return;
        var soon = InDeath(human.At + humansStride);
        var taken = Enumerable.Range(0, order.Count).MinBy(i => Vector2.Distance(spots[i], soon));
        if (taken == held || Vector2.Distance(spots[taken], soon) > 8f) return;
        var bots = order.Where(seat => seat != human.Seat).ToList();
        var (others, walk) = Orders(bots)
            .Select(others => (others, Walk: Enumerable.Range(0, others.Count).Max(i => Vector2.Distance(spots[i < taken ? i : i + 1], StandingInDeath(others[i])))))
            .MinBy(way => way.Walk);
        if (walk > (StormDives - now) * AiManager.SprintSpeed) return;
        order.Clear();
        order.AddRange(others);
        order.Insert(taken, human.Seat);
    }

    private static IEnumerable<List<PartyRole>> Orders(List<PartyRole> seats)
        => seats.Count == 0 ? [[]] : seats.SelectMany(first => Orders(seats.Where(seat => seat != first).ToList()).Select(rest => (List<PartyRole>)[first, .. rest]));

    private void WatchTheHumansStride(float delta)
    {
        if (Human() is not { } human)
        {
            (humanWasAt, humansStride) = (null, Vector2.Zero);
            return;
        }
        if (humanWasAt is { } before && delta > 0f)
        {
            var stride = (human.At - before) / delta;
            humansStride = stride.Length() > FasterThanAnyoneRuns ? Vector2.Zero : Vector2.Lerp(humansStride, stride, MathF.Min(1f, delta / StrideSmoothing));
        }
        humanWasAt = human.At;
    }

    private (PartyRole Seat, Vector2 At)? Human()
        => world.Party.Player is { } player && player.IsAlive() && !world.Party.IsBotDriven(player) ? (world.Party.PlayerRole, Flat(player.Position)) : null;

    private SimCharacter? Human(PartyRole seat)
        => world.Party.Get(seat) is SimPlayer player && player.IsAlive() && !world.Party.IsBotDriven(player) ? player : null;

    private Vector2? Standing(PartyRole seat) => world.Party.Get(seat) is { } member && member.IsAlive() ? Flat(member.Position) : null;

    private static int IndexOf(IReadOnlyList<PartyRole> line, PartyRole seat)
    {
        for (var i = 0; i < line.Count; i++)
            if (line[i] == seat) return i;
        return 0;
    }

    private Vector2 Dive(Vector2 spot) => Flat(state.Wrath.Vedrfolnir.Apply(Lift(spot)));

    private Vector2 War(Vector2 spot) => Flat(state.Death.Guerrique.Apply(Lift(spot)));

    private Vector2 InWrath(Vector2 spot) => Back(state.Wrath.Vedrfolnir, spot);

    private Vector2 InDeath(Vector2 spot) => Back(state.Death.Guerrique, spot);

    private static Vector2 Back(Direction north, Vector2 spot)
    {
        var east = Flat(north.Apply(Vector3.UnitX));
        var south = Flat(north.Apply(Vector3.UnitZ));
        return new Vector2(Vector2.Dot(spot, east), Vector2.Dot(spot, south));
    }

    private static Vector2 AtBearing(float degrees, float radius)
    {
        var angle = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(angle), -MathF.Cos(angle)) * radius;
    }
}
