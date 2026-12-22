using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P3LimitCut;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.P3ExdeathChaos.UmadP3LpduSpots;
using static AnoMech.Scenarios.Umad.UmadBots;
using static AnoMech.Scenarios.Umad.UmadConstants;
using Fight = AnoMech.Scenarios.Umad.P3ExdeathChaos.UmadP3ExdeathChaosScenario;

namespace AnoMech.Scenarios.Umad.P3ExdeathChaos;

public class UmadP3ExdeathChaosLpduAi : IScenarioAi<UmadP3ExdeathChaosState>
{
    public virtual string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float ReadsIn = 0.6f;
    private const float SidesTaken = 3.4f;
    private const float ChaosGoesNorth = 27.5f;
    private const float ExdeathRooted = 34.9f;
    private const float LeavesTheCircle = Fight.ThunderCircleAt + ReadsIn;
    private const float FirstElementsDone = 42.95f;
    private const float FirstThunderHits = 50.99f;
    private const float FirstThunderDone = 54.25f;
    private const float ConesDone = 66.7f;
    private const float SecondElementsDone = 70f;
    private const float BaitGoes = 75.2f;
    private const float JumpCast = 79.12f;
    private const float LimitBreakAt = 85.64f;
    private const float FacesFor = 86f;
    private const float Landed = 88.4f;
    private const float CyclonesDone = 91.7f;
    private const float TanksLeaveTheMiddle = 95.6f;
    private const float ChargesDone = 103.55f;
    private const float SecondThunderHits = 109.47f;
    private const float SecondThunderDone = 112.75f;
    private const float TradesAt = 115f;
    private const float SidesTakenAgain = 117.65f;
    private const float ThirdThunderFrom = 121.6f;
    private const float ThirdThunderHits = 126.8f;
    private const float ThirdThunderDone = 130f;
    private const float InvulnerableBefore = 1f;

    private const float ExdeathOffCentre = 8.5f;

    private static readonly Vector2 ChaosAtTheCrystal = new(0f, -9.6f);
    private static readonly Vector2 ExdeathAtTheCrystal = new(0f, -10.7f);
    private static readonly Vector2 North = new(0f, -15.6f);
    private static readonly Vector2 NorthLate = new(0f, -14f);

    private static readonly Dictionary<PartyRole, Vector2> AtTheCrystal = new()
    {
        [RegenHealer] = new(-7.6f, -9.2f), [ShieldHealer] = new(-7.6f, -13f), [MeleeDpsA] = new(0.8f, -6.8f), [MeleeDpsB] = new(1.4f, -5.1f),
        [PhysRangedDps] = new(5.4f, -7.4f), [CasterDps] = new(4.5f, -6.2f),
    };

    private static readonly Dictionary<PartyRole, Vector2> Cyclones = new()
    {
        [MainTank] = new(0f, -1.2f), [OffTank] = new(0f, -0.6f), [RegenHealer] = new(-8.8f, -4.8f), [ShieldHealer] = new(-9.2f, -4f),
        [MeleeDpsA] = new(0.3f, -10.6f), [MeleeDpsB] = new(-0.3f, -10.2f), [PhysRangedDps] = new(10.6f, -5.8f), [CasterDps] = new(10f, -6.6f),
    };

    private readonly UmadP3ExdeathChaosLpduBlackHoleAi blackHole;
    private UmadP3ExdeathChaosState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private (Vector2 At, float Facing)? cones;
    private (Vector2 Chaos, Vector2 Exdeath)? parted;

    public UmadP3ExdeathChaosLpduAi() : this(new UmadP3ExdeathChaosLpduBlackHoleAi()) { }

    private protected UmadP3ExdeathChaosLpduAi(UmadP3ExdeathChaosLpduBlackHoleAi blackHole) => this.blackHole = blackHole;

    public void Run(UmadP3ExdeathChaosState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        cones = null;
        parted = null;
        blackHole.Run(state, world, clock);
        world.Events.Add(0f, () => Place(world, seat => Want(seat, clock.StartsAt)));
        clock.Add(Fight.ImplosionAt + 0.05f, () => cones = (Chaos, state.Chaos?.Rotation ?? 0f));
        clock.Add(LimitBreakAt, LimitBreakIfBothTanksAreBots);
        clock.Add(FacesFor, FaceForTheWave);
        clock.Add(SecondThunderDone, () => parted = (Chaos, Exdeath));
        InvulnerableFor(state.Thunders[1], SecondThunderHits);
        InvulnerableFor(state.Thunders[2], ThirdThunderHits);
        InvulnerableFor(state.Thunders[3], UmadP3ExdeathChaosLpduBlackHoleAi.FirstThunderHits + Fight.BlackHoleClock);
        InvulnerableFor(state.Thunders[4], UmadP3ExdeathChaosLpduBlackHoleAi.SecondThunderHits + Fight.BlackHoleClock);
        if (!clock.Plays(TradesAt)) return;
        var ai = new AiManager(world);
        ai.Provoke(clock.RunTime(TradesAt), state.ExdeathTank, () => state.Chaos);
        ai.Provoke(clock.RunTime(TradesAt), state.ChaosTank, () => state.Exdeath);
    }

    public void Tick(UmadP3ExdeathChaosState s, SimWorld w, float delta)
    {
        var now = clock.Now;
        if (now is >= FacesFor and < Landed) return;
        if (now >= ThirdThunderDone) blackHole.Look(now - Fight.BlackHoleClock);
        Drive(world, (seat, _) => Want(seat, now));
    }

    public Vector2 Want(PartyRole seat, float now) => now switch
    {
        < SidesTaken => AtItsBoss(seat),
        < ChaosGoesNorth => Gathered(seat),
        < FirstElementsDone => BeforeTheElements(seat, now),
        < FirstThunderDone => FirstThunder(seat, now),
        < Fight.ImplosionAt + ReadsIn => BeforeTheCones(seat),
        < ConesDone => Cones(seat, now),
        < SecondElementsDone => Elements(seat, SecondElement, late: true),
        < CyclonesDone => TheWave(seat, now),
        < TanksLeaveTheMiddle when seat.IsTank() => FromNorth(Cyclones[seat]),
        < ChargesDone => Flat(UmadP3LimitCutState.OnCircle(state.LimitCut.SafeHeading(state.LimitCut.NumberOf(seat) - 1), 19f)),
        < SecondThunderDone => Thunder(seat, state.Thunders[1], SecondHit(now, SecondThunderHits), Exdeath, Outer),
        < SidesTakenAgain => PartsAgain(seat, now),
        < ThirdThunderFrom => BringsThemBack(seat),
        < ThirdThunderDone => Thunder(seat, state.Thunders[2], SecondHit(now, ThirdThunderHits), Exdeath, Outer),
        _ => blackHole.Want(seat, now - Fight.BlackHoleClock),
    };

    private Vector2 Chaos => state.Chaos is { } it ? Flat(it.Position) : Vector2.Zero;
    private Vector2 Exdeath => state.Exdeath is { } it ? Flat(it.Position) : Vector2.Zero;
    private Vector2 Outer => Exdeath.Length() > 2f ? Vector2.Normalize(Exdeath) : Vector2.UnitX;
    private float FireSide => state.FireOnTheRight ? 1f : -1f;
    private UmadP3Element SecondElement => state.FirstElement == UmadP3Element.Fire ? UmadP3Element.Water : UmadP3Element.Fire;

    private Vector2 FromNorth(Vector2 spot) => Flat(state.WindNorth.Apply(Lift(spot)));

    private Vector2 AtItsBoss(PartyRole seat) => seat switch
    {
        _ when seat == state.ChaosTank => new(-5.4f, -2.4f),
        _ when seat == state.ExdeathTank => new(5.6f, -2.6f),
        RegenHealer => new(-8.7f, -2.2f),
        MeleeDpsA => new(-8.8f, 1.7f),
        MeleeDpsB => new(-5.4f, 1.5f),
        PhysRangedDps => new(5.3f, 1.2f),
        CasterDps => new(8.8f, 1.4f),
        _ => new(9f, -2.6f),
    };

    private Vector2 Gathered(PartyRole seat)
    {
        if (seat == state.ChaosTank) return Holds(Chaos, new(-1f, 0f), ChaosReach, new(-1.5f, -4.5f));
        if (seat == state.ExdeathTank) return Holds(Exdeath, new(1f, 0f), ExdeathReach, new(2.2f, -2.8f));
        return Shoulder(seat) * 6f;
    }

    private Vector2 BeforeTheElements(PartyRole seat, float now)
    {
        if (seat == state.ExdeathTank && now < ExdeathRooted) return Holds(Exdeath, Vector2.Zero, ExdeathReach, FromNorth(new(1f, -2.5f)), slack: 0.3f);
        if (seat != state.ChaosTank && seat != state.ExdeathTank && now < LeavesTheCircle) return Shoulder(seat) * 6f;
        return Elements(seat, state.FirstElement, late: false);
    }

    private Vector2 Elements(PartyRole seat, UmadP3Element element, bool late) => FromNorth(seat switch
    {
        PhysRangedDps or CasterDps => new Vector2(FireSide * 15.8f, -1.7f) + Shoulder(seat),
        RegenHealer => new(-FireSide * 15f, late ? -1.2f : 5f),
        ShieldHealer => late ? new(-FireSide * 4f, -0.4f) : new(-FireSide * 14.4f, -6f),
        _ => InTheNorth(seat, element, late ? NorthLate : North),
    });

    private Vector2 InTheNorth(PartyRole seat, UmadP3Element element, Vector2 stack)
    {
        if (element == UmadP3Element.Water || !Has(state.FireHolders, seat)) return stack + Shoulder(seat);
        return new((seat.IsTank() ? 5.6f : -5.6f) + stack.X, stack.Y + 0.7f);
    }

    private static bool Has(IReadOnlyList<PartyRole> holders, PartyRole seat) => holders[0] == seat || holders[1] == seat;

    private Vector2 FirstThunder(PartyRole seat, float now)
    {
        var second = SecondHit(now, FirstThunderHits);
        if (seat == (second ? state.ChaosTank : state.ExdeathTank)) return Exdeath + FromNorth(new(0f, -1.5f));
        if (seat == state.ChaosTank) return FromNorth(new(0.5f, -9.2f));
        return BeforeTheCones(seat);
    }

    private Vector2 BeforeTheCones(PartyRole seat)
    {
        if (seat == state.ChaosTank) return Holds(Chaos, FromNorth(ChaosAtTheCrystal), ChaosReach, FromNorth(new(-0.5f, -14.5f)));
        if (seat == state.ExdeathTank) return Holds(Exdeath, FromNorth(ExdeathAtTheCrystal), ExdeathReach, FromNorth(new(0.6f, -14.4f)));
        return seat is MeleeDpsA or MeleeDpsB ? FromNorth(new Vector2(-4.1f, -13.4f) + Shoulder(seat)) : Elements(seat, state.FirstElement, late: false);
    }

    private Vector2 Cones(PartyRole seat, float now)
    {
        var (at, facing) = cones ?? (Chaos, state.Chaos?.Rotation ?? 0f);
        var (towards, outBy) = seat switch
        {
            MainTank => (new Vector2(5f, -14.6f), 5.4f),
            OffTank => (new Vector2(5f, -14.6f), 6f),
            MeleeDpsA => (new Vector2(-5f, -14.6f), 5.4f),
            MeleeDpsB => (new Vector2(-5f, -14.6f), 6f),
            RegenHealer => (new Vector2(-FireSide * 10f, 0.4f), 15.2f),
            ShieldHealer => (new Vector2(-FireSide * 10f, 0.4f), 12.5f),
            PhysRangedDps => (new Vector2(FireSide * 10f, 0.4f), 16f),
            _ => (new Vector2(FireSide * 10f, 0.4f), 14f),
        };
        return BetweenTheCones(at, facing, state.Implosion == ActionId.LongitudinalImplosion, now < Fight.ShockwavesAt[0] + 0.1f ? 0 : 1, FromNorth(towards), outBy);
    }

    private Vector2 TheWave(PartyRole seat, float now)
    {
        if (now >= Landed) return FromNorth(Cyclones[seat]);
        if (now >= JumpCast + ReadsIn) return ForTheWave(seat);
        if (seat == state.LimitCut.BaitRole && now >= BaitGoes) return FromNorth(new(0f, 17.5f));
        if (seat == state.ChaosTank) return Holds(Chaos, FromNorth(ChaosAtTheCrystal), ChaosReach, FromNorth(new(-3.7f, -12.4f)));
        if (seat == state.ExdeathTank) return Holds(Exdeath, FromNorth(ExdeathAtTheCrystal), ExdeathReach, FromNorth(new(1f, -14.4f)));
        return FromNorth(AtTheCrystal[seat]);
    }

    private Vector2 ForTheWave(PartyRole seat)
    {
        var fromSouth = seat switch
        {
            MainTank or OffTank => -15f,
            MeleeDpsA or MeleeDpsB => 15f,
            RegenHealer or ShieldHealer => -50f,
            _ => 45f,
        } * MathF.PI / 180f;
        return Exdeath + FromNorth(Bearing(fromSouth) * 3.4f) + Shoulder(seat);
    }

    private Vector2 PartsAgain(PartyRole seat, float now)
    {
        var (chaos, exdeath) = parted ?? (Chaos, Exdeath);
        var between = exdeath - chaos;
        var towards = between.Length() > 2f ? Vector2.Normalize(between) : Outer;
        var traded = now >= TradesAt + 0.1f;
        var withChaos = seat is RegenHealer or MeleeDpsA or MeleeDpsB || seat == (traded ? state.ExdeathTank : state.ChaosTank);
        if (seat == (traded ? state.ChaosTank : state.ExdeathTank)) return exdeath + towards * 2f;
        return withChaos ? chaos - towards * 2.5f + Shoulder(seat) * 3f : chaos + towards * MathF.Max(between.Length() + 2f, 8f) + Shoulder(seat) * 3f;
    }

    private Vector2 BringsThemBack(PartyRole seat)
    {
        if (seat == state.ExdeathTank) return Holds(Chaos, Vector2.Zero, ChaosReach, -Outer * 4f);
        if (seat == state.ChaosTank) return Holds(Exdeath, Outer * ExdeathOffCentre, ExdeathReach, Outer * (ExdeathOffCentre + 1.5f));
        return -Outer * 3f + Shoulder(seat) * 4f;
    }

    private void InvulnerableFor(UmadP3Thunder plan, float firstHitAt)
    {
        if (!plan.Invulnerable) return;
        clock.Add(firstHitAt - InvulnerableBefore, () =>
        {
            if (world.Party.Get(plan.First) is { } tank && tank.IsAlive() && world.Party.IsBotDriven(tank)) TankPresses.Invulnerability(tank);
        });
    }

    private void LimitBreakIfBothTanksAreBots()
    {
        if (world.Party.Get(MainTank) is not { } first || world.Party.Get(OffTank) is not { } second) return;
        if (world.Party.IsBotDriven(first) && world.Party.IsBotDriven(second)) world.Party.UseLimitBreak(MainTank);
    }

    private void FaceForTheWave()
    {
        if (state.Exdeath is not { } exdeath) return;
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive() || !world.Party.IsBotDriven(member)) continue;
            var away = member.Position - exdeath.Position;
            member.Face(state.LimitCut.Winds[seat] == Wind.Headwind ? member.Position + away : exdeath.Position);
        }
    }
}
