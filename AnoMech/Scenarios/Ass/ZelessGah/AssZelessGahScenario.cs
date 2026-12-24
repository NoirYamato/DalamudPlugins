using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ass.ZelessGah.AssZelessGahConstants;

namespace AnoMech.Scenarios.Ass.ZelessGah;

// The whole of Zeless Gah on the fight's clock, from the pull to his fall in the fifth Infern Brand, or on through its last
// wires to where his enrage would start.
public sealed class AssZelessGahScenario : IScenario, IStartsFromAPart
{
    public string Name => "Shadowcaster Zeless Gah";
    public IPhase Phase => AssZone.ZelessGah;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AssZelessGahParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AssZelessGahSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AssZelessGahPartyFinderAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];

    private const float RunsAt = 8f;
    private const float FirstSwing = 3.8f;
    private const float BarsHoldHim = 1.1f;

    // UNVERIFIED: where he waits.
    private static readonly Placement WaitsForThePull = new(new Vector3(0f, 0f, -10f), AssPortal.South);
    private static readonly Placement InTheMiddle = new(Vector3.Zero, AssPortal.North);

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AssZelessGahState state = null!;
    private Mistakes mistakes = null!;
    private BossAutoAttacks swings = null!;
    private AssWires firstWires = null!, lastWires = null!;
    private AssLasers lasers = null!;
    private Dictionary<SimCharacter, float> carriedUntil = null!;
    private SimEnemy? zelessGah;
    private bool follows;

    internal AssZelessGahState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AssZelessGahState(world.Rng.Fork("ass-zeless-gah"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AssZelessGahActions.DamageDownLasts);
        swings = new BossAutoAttacks(world, () => zelessGah, AssZelessGahActions.Attack,
            firstSwingAfter: state.StartsWith == AssZelessGahPart.Pull ? FirstSwing : BossAutoAttacks.Every);

        zelessGah = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.ZelessGah, NameId: BNpcNameId.ZelessGah, Level: Level, Targetable: true,
            Placement: state.StartsWith == AssZelessGahPart.Pull ? WaitsForThePull : InTheMiddle));
        state.ZelessGah = zelessGah;
        firstWires = new AssWires(world, zelessGah, mistakes, state.FirstWires, state.FirstNumbers);
        lastWires = new AssWires(world, zelessGah, mistakes, state.LastWires, state.LastNumbers);
        lasers = new AssLasers(world, mistakes, IsCarried);
        carriedUntil = [];
        if (selectedAi is { } strat) ((IScenarioAi<AssZelessGahState>)AiStrats[strat]).Run(state, world);

        world.Events.Add(0f, Follow);
        ShowOfStrength(10.90f);
        clock.Since(TheEdgeBurnsAt, () => world.Map.AddEffect(MapEffect.EdgeBurns, MapEffect.Edge));

        Bar(24.10f, ActionId.InfernBrand);
        BallsOfFire(come: 28.4f, turn: 36.0f, carried: 47.4f, burst: 47.64f);
        Bar(31.25f, ActionId.CrypticPortal);
        ForbidPassage(35.98f);
        FiresteelStrike(state.FirstStrikes, bar: 41.42f, first: 46.56f, second: 48.07f);
        BlessedBeacon(state.FirstStrikes, bar: 51.14f, first: 56.48f, second: 58.67f);
        clock.Add(60.0f, Follow);
        FiresteelFracture(63.80f);

        Bar(77.03f, ActionId.InfernBrand);
        clock.Add(81.3f, firstWires.Come);
        clock.Add(84.10f, firstWires.ShowTheirNumbers);
        Bar(84.19f, ActionId.CrypticFlames);
        ArcaneFonts(state.FirstFonts, come: 84.2f, fire: 105.87f);
        clock.Add(95.11f, () => firstWires.Light(flamesLast: 22f));
        ArcaneFonts(state.FirstFonts == AssFontSide.North ? AssFontSide.West : AssFontSide.North, come: 96.2f, fire: 117.84f);
        WarpToTheMiddle(99.35f, swingsAgainAt: 109.6f);
        CastShadow(101.76f, state.ShadowsTurnBy[0]);
        FiresteelFracture(114.94f);
        clock.Add(117.5f, firstWires.Leave);
        clock.Add(120.3f, Follow);
        ShowOfStrength(124.36f);

        Bar(137.58f, ActionId.InfernBrand);
        clock.Add(141.9f, lasers.Come);
        clock.Add(143.43f, lasers.Show);
        FloorPortals(come: 141.9f, turn: 158.9f, carry: 169.46f);
        Bar(145.75f, ActionId.InfernWave);
        RodsOfTheThirdBrand(come: 141.9f, shown: 150.48f, firstWave: 174.10f, secondWave: 182.08f);
        WarpToTheMiddle(152.89f, swingsAgainAt: 191f);
        Bar(154.09f, ActionId.Banishment);
        clock.Add(158.07f, Banish);
        Bar(162.27f, ActionId.InfernWard);
        clock.Add(167.04f, lasers.LightUp);
        clock.Add(167.58f, () =>
        {
            zelessGah?.Cast(ActionId.LasersOn);
            lasers.TurnOn();
        });
        clock.Add(175.08f, StunBeforeTheirOwnPortals);
        clock.Add(178.11f, OwnPortalsCarry);
        clock.Add(182.40f, lasers.TurnOff);
        FiresteelFracture(185.43f);
        clock.Add(190.8f, Follow);

        Bar(198.86f, ActionId.InfernBrand);
        Bar(206.02f, ActionId.CrypticPortal);
        ForbidPassage(210.62f);
        MovedFonts(come: 203.2f, turn: 210.7f, carried: 222.2f, fire: 222.43f);
        FiresteelStrike(state.LastStrikes, bar: 216.21f, first: 221.31f, second: 222.79f);
        BlessedBeacon(state.LastStrikes, bar: 225.87f, first: 231.15f, second: 233.42f);
        clock.Add(234.8f, Follow);
        ShowOfStrength(238.55f);

        Bar(251.74f, ActionId.InfernBrand);
        clock.Add(256.0f, lastWires.Come);
        Bar(259.93f, ActionId.InfernWave);
        RodsOfTheFifthBrand(come: 256.0f, shown: 264.66f, [280.28f, 290.25f, 300.30f, 310.30f]);
        clock.Add(268.02f, lastWires.ShowTheirNumbers);
        Bar(268.10f, ActionId.CrypticFlames);
        clock.Add(279.02f, () => lastWires.Light(flamesLast: 37f));
        PureFire(bar: 288.23f, puddles: 292.03f);
        if (state.PlaysTheLastWires) ThroughTheLastWires();
        else Falls(295.6f);
    }

    private void ThroughTheLastWires()
    {
        WarpToTheMiddle(297.47f);
        CastShadow(299.90f, state.ShadowsTurnBy[1]);
        FiresteelFracture(312.20f);
        clock.Add(316.6f, lastWires.Leave);
        clock.Add(317.6f, Follow);
        ShowOfStrength(321.30f);
        Falls(331.0f);
    }

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private void Follow()
    {
        follows = true;
        zelessGah?.SetTarget(Tank, follow: true, RunsAt);
        zelessGah?.KeepFacing(Tank);
    }

    // Keeps his target and his facing, and stops walking after it.
    private void StandStill()
    {
        follows = false;
        zelessGah?.SetTarget(Tank, follow: false);
        zelessGah?.Follow(null);
        zelessGah?.StopMoving();
        zelessGah?.KeepFacing(null);
    }

    private void WarpToTheMiddle(float at, float? swingsAgainAt = null) => clock.Add(at, () =>
    {
        StandStill();
        if (swingsAgainAt is { } again) swings.HoldUntil(clock.RunTime(again));
        zelessGah?.Cast(ActionId.WarpToTheMiddle, InTheMiddle.Position);
        zelessGah?.SetPosition(InTheMiddle);
    });

    private void Bar(float at, uint actionId) => clock.Add(at, () => zelessGah?.Cast(actionId, animationLock: BarsHoldHim));

    private void ShowOfStrength(float at) => clock.Add(at, () => zelessGah?.Cast(AssZelessGahActions.ShowOfStrength));

    private void Falls(float at) => clock.Add(at, () =>
    {
        lastWires.GoOut();
        zelessGah?.Defeat();
    });

    private void FiresteelFracture(float at) => clock.Add(at, () =>
    {
        if (Tank is not { } tank) return;
        tank.AttachLockonVfx(LockonId.TankBuster);
        zelessGah?.Cast(AssZelessGahActions.FiresteelFracture, tank);
    });

    private SimEnemy? SpawnProp(uint baseId, uint nameId, Placement stands) => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: baseId, NameId: nameId,
        Level: Level, EnemyList: EnemyListMode.Never, Placement: stands));

    // -- Portals --

    // It goes before it has run out.
    private const float ForbiddenLasts = 14f, ForbiddenFor = 12.37f;

    private void ForbidPassage(float at)
    {
        clock.Add(at, () =>
        {
            foreach (var member in world.Party.ActiveMembers()) member.AddStatus(StatusId.ForbiddenPassage, ForbiddenLasts);
        });
        clock.Add(at + ForbiddenFor, () =>
        {
            foreach (var member in world.Party.ActiveMembers()) member.RemoveStatus(StatusId.ForbiddenPassage);
        });
    }

    // UNVERIFIED: when they go.
    private const float PortalsGoAfter = 1.2f;

    private void Portals(IReadOnlyList<AssPortal> portals, float come, float turn, float carry)
    {
        var props = new List<SimEventObject?>();
        clock.Add(come, () => props.AddRange(portals.Select(portal =>
            world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = EObjId.Portal, Placement = portal.Stands }))));
        clock.Add(come, () => Play(PortalBeat.Comes));
        clock.Add(turn, () =>
        {
            for (var i = 0; i < portals.Count; i++) Beat(props[i], portals[i].Clockwise ? PortalBeat.PointsClockwise : PortalBeat.PointsCounterclockwise);
        });
        clock.Add(carry, () => Play(PortalBeat.Carries));
        clock.Add(carry + PortalsGoAfter, () => Play(PortalBeat.Goes));

        void Play((uint, uint) beat) => props.ForEach(prop => Beat(prop, beat));
    }

    private static void Beat(SimEventObject? portal, (uint State, uint Mask) beat) => portal?.PlayBeat(beat.State, beat.Mask);

    // What stands on each portal's pivot is at its turned end once it carries.
    private void Carried(IReadOnlyList<AssPortal> portals, IReadOnlyList<SimEnemy?> props)
    {
        for (var i = 0; i < portals.Count; i++) props[i]?.SetPosition(portals[i].CarriesTo.OnTheFloor());
    }

    private const float PropsLeaveAfter = 2f;

    private void BallsOfFire(float come, float turn, float carried, float burst)
    {
        Portals(state.BallPortals, come, turn, carried);
        var balls = new List<SimEnemy?>();
        clock.Add(come, () => balls.AddRange(state.BallPortals.Select(portal =>
            SpawnProp(BNpcBaseId.BallOfFire, BNpcNameId.BallOfFire, new Placement(portal.Pivot.OnTheFloor(), 0f)))));
        clock.Add(carried, () => Carried(state.BallPortals, balls));
        clock.Add(burst, () => balls.ForEach(ball => ball?.Cast(AssZelessGahActions.Burn)));
        clock.Add(burst + PropsLeaveAfter, () => balls.ForEach(ball => ball?.FadeOut()));
    }

    private void ArcaneFonts(AssFontSide side, float come, float fire)
    {
        Placement[] stand = side == AssFontSide.North
            ? [AtTheNorthWall(0f), AtTheNorthWall(-state.SafeColumn)]
            : [AtTheWestWall(-5f), AtTheWestWall(5f), AtTheWestWall(-state.SafeRow)];
        var fonts = new List<SimEnemy?>();
        clock.Add(come, () => fonts.AddRange(stand.Select(place => SpawnProp(BNpcBaseId.ArcaneFont, BNpcNameId.ArcaneFont, place))));
        clock.Add(fire, () => fonts.ForEach(font => font?.Cast(AssZelessGahActions.BlazingBenifice)));
        clock.Add(fire + PropsLeaveAfter, () => fonts.ForEach(font => font?.FadeOut()));
    }

    private static Placement AtTheNorthWall(float column) => new(new Vector3(column, 0f, Geometry.NorthWall), AssPortal.South);
    private static Placement AtTheWestWall(float row) => new(new Vector3(Geometry.WestWall, 0f, row), AssPortal.East);

    // The portals move the fonts and leave them facing as they came, two along the rows and one along its column.
    private void MovedFonts(float come, float turn, float carried, float fire)
    {
        Portals(state.FontPortals, come, turn, carried);
        var fonts = new List<SimEnemy?>();
        clock.Add(come, () => fonts.AddRange(state.FontPortals.Select((portal, which) =>
            SpawnProp(BNpcBaseId.ArcaneFont, BNpcNameId.ArcaneFont, new Placement(portal.Pivot.OnTheFloor(), which < 2 ? AssPortal.East : AssPortal.North)))));
        clock.Add(carried, () => Carried(state.FontPortals, fonts));
        clock.Add(fire, () => fonts.ForEach(font =>
        {
            font?.Cast(AssZelessGahActions.BlazingBenifice);
            font?.CastFromHelper(AssZelessGahActions.BlazingBenificeBehind);
        }));
        clock.Add(fire + PropsLeaveAfter, () => fonts.ForEach(font => font?.FadeOut()));
    }

    // -- Firesteel Strike and Blessed Beacon --

    private const float LandsAfter = 0.9f;

    // UNVERIFIED: whom he goes at when one of the two is down.
    private SimCharacter? Struck(IReadOnlyList<PartyRole> strikes, int which) => world.Party.Living(strikes[which]) ?? Tank;

    private void FiresteelStrike(IReadOnlyList<PartyRole> strikes, float bar, float first, float second)
    {
        clock.Add(bar, () =>
        {
            StandStill();
            zelessGah?.Cast(ActionId.FiresteelStrike, animationLock: 0.1f);
        });
        Jump(first, 0, AssZelessGahActions.FirstStrike);
        Jump(second, 1, AssZelessGahActions.SecondStrike);

        void Jump(float at, int which, EnemyAction strike)
        {
            Vector3? lands = null;
            clock.Add(at, () =>
            {
                if (Struck(strikes, which) is not { } struck) return;
                lands = struck.Position;
                zelessGah?.Cast(strike, struck);
            });
            clock.Add(at + LandsAfter, () =>
            {
                if (lands is { } there) zelessGah?.SetPosition(there);
            });
        }
    }

    private void BlessedBeacon(IReadOnlyList<PartyRole> strikes, float bar, float first, float second)
    {
        Bar(bar, ActionId.BlessedBeacon);
        clock.Add(first, () => zelessGah?.Cast(AssZelessGahActions.FirstBeacon, Struck(strikes, 0)));
        clock.Add(second, () => zelessGah?.Cast(AssZelessGahActions.SecondBeacon, Struck(strikes, 1)));
    }

    private const int Cones = 6;

    private void CastShadow(float at, float turned) => clock.Add(at, () =>
    {
        if (zelessGah is not { } caster) return;
        caster.Cast(ActionId.CastShadow, animationLock: BarsHoldHim);
        for (var cone = 0; cone < Cones; cone++)
        {
            var first = caster.Placement() with { Rotation = turned + cone * MathF.PI / 3f };
            caster.CastFromHelper(AssZelessGahActions.FirstShadow, at: first);
            caster.CastFromHelper(AssZelessGahActions.SecondShadow, at: first.AddToRotation(MathF.PI / 6f));
        }
    });

    private void PureFire(float bar, float puddles)
    {
        Bar(bar, ActionId.PureFire);
        clock.Add(puddles, () =>
        {
            foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList())
                zelessGah?.CastFromHelper(AssZelessGahActions.PureFire, member.Position, new Placement(member.Position, 0f));
        });
    }

    // -- Rods --

    // UNVERIFIED: how a rod about to go off lights up.
    private const float LightsUpBeforeItsWave = 17.1f;
    private const float FirstLastRodLightsUp = 266.2f;

    private void RodsOfTheThirdBrand(float come, float shown, float firstWave, float secondWave)
    {
        Vector2[] inner = [new(0f, -5f), new(0f, 5f)], outer = [new(0f, -13f), new(0f, 13f)];
        var (first, second) = state.FirstRods == AssRodPair.Inner ? (inner, outer) : (outer, inner);
        Rods(first, come, shown, firstWave - LightsUpBeforeItsWave, firstWave, leave: secondWave + PropsLeaveAfter);
        Rods(second, come, shown, secondWave - LightsUpBeforeItsWave, secondWave, leave: secondWave + PropsLeaveAfter);
    }

    private void RodsOfTheFifthBrand(float come, float shown, IReadOnlyList<float> waves)
    {
        for (var i = 0; i < state.LastRods.Count; i++)
            if (state.PlaysTheLastWires || i < 2)
                Rods([state.LastRods[i]], come, shown, i == 0 ? FirstLastRodLightsUp : waves[i] - LightsUpBeforeItsWave, waves[i], leave: waves[i] + PropsLeaveAfter);
            else
                Rods([state.LastRods[i]], come, shown, waves[i] - LightsUpBeforeItsWave, wave: null, leave: null);
    }

    private void Rods(IReadOnlyList<Vector2> stand, float come, float shown, float lightUp, float? wave, float? leave)
    {
        var rods = new List<SimEnemy?>();
        clock.Add(come, () => rods.AddRange(stand.Select(spot => SpawnProp(BNpcBaseId.Rod, BNpcNameId.Rod, new Placement(spot.OnTheFloor(), 0f)))));
        clock.Add(shown, () => rods.ForEach(rod =>
        {
            rod?.AddStatus(StatusId.InfernBrand, statusParam: StatusParam.Rod);
            rod?.Cast(ActionId.LightUp);
        }));
        clock.Add(lightUp, () => rods.ForEach(rod => rod?.SetAnimationState(0, 1)));
        if (wave is { } goesOff)
            clock.Add(goesOff, () => rods.ForEach(rod =>
            {
                InfernWave(rod);
                rod?.RemoveStatus(StatusId.InfernBrand);
                rod?.SetAnimationState(0, 0);
            }));
        if (leave is { } leaves) clock.Add(leaves, () => rods.ForEach(rod => rod?.FadeOut()));
    }

    private const int ConesARod = 2;

    // A cone at each of the two nearest to it.
    private void InfernWave(SimEnemy? rod)
    {
        if (rod is null) return;
        var nearest = world.Party.ActiveMembers().Where(member => member.IsAlive())
            .OrderBy(member => member.Position.FlatDistance(rod.Position)).Take(ConesARod).ToList();
        foreach (var member in nearest) rod.CastFromHelper(AssZelessGahActions.InfernWave, member);
    }

    // -- Banishment --

    private const float OwnPortalLasts = 18f, CallLasts = 12f, RiteLasts = 20f, CarriedLasts = 3f, StunLasts = 5.04f;

    // Each own portal by the row its holder has to start on, and the way it carries once it has turned.
    private static readonly IReadOnlyDictionary<AssOwnPortal, (ushort Param, float Carries)> OwnPortalIds = new Dictionary<AssOwnPortal, (ushort, float)>
    {
        [AssOwnPortal.OuterNorth] = (0x1CE, -Geometry.PortalIsLong),
        [AssOwnPortal.InnerNorth] = (0x1D2, Geometry.PortalIsLong),
        [AssOwnPortal.InnerSouth] = (0x1CD, -Geometry.PortalIsLong),
        [AssOwnPortal.OuterSouth] = (0x1D3, Geometry.PortalIsLong),
    };

    private void Banish()
    {
        foreach (var (role, portal) in state.OwnPortals)
        {
            if (world.Party.Living(role) is not { } member) continue;
            member.AddStatus(StatusId.OwnPortal, OwnPortalLasts, OwnPortalIds[portal].Param);
            member.AddStatus(StatusId.CallOfThePortal, CallLasts);
            member.AddStatus(StatusId.RiteOfPassage, RiteLasts);
        }
    }

    private void FloorPortals(float come, float turn, float carry)
    {
        Portals(state.FloorPortals.Select(one => one.Portal).ToList(), come, turn, carry);
        clock.Add(carry, () =>
        {
            foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList())
                foreach (var (portal, isInward) in state.FloorPortals)
                {
                    if (StandsOn(member, portal.Pivot)) Carry(member, portal.CarriesTo);
                    else if (isInward && StandsOn(member, portal.CarriesTo)) Carry(member, portal.Pivot);
                    else continue;
                    member.RemoveStatus(StatusId.CallOfThePortal);
                    break;
                }
        });
    }

    private static bool StandsOn(SimCharacter member, Vector2 end) => Vector2.Distance(member.Position.Flat(), end) <= Geometry.StandsOnAPortalWithin;

    private const float ACarryTakes = 1f;
    private const float StopsShortOfTheWall = 0.5f;

    private bool IsCarried(SimCharacter member) => world.Events.Elapsed < carriedUntil.GetValueOrDefault(member, float.NegativeInfinity);

    private void Carry(SimCharacter member, Vector2 to)
    {
        var wall = Geometry.SouthWall - StopsShortOfTheWall;
        var lands = to with { Y = Math.Clamp(to.Y, -wall, wall) };
        carriedUntil[member] = world.Events.Elapsed + ACarryTakes;
        member.CarryTo(lands.OnTheFloor());
        member.AddStatus(StatusId.ForbiddenPassageFromTheStart, CarriedLasts);
        if (lands != to) mistakes.Tell([member], "rode a portal into the wall");
    }

    private void StunBeforeTheirOwnPortals()
    {
        foreach (var member in world.Party.ActiveMembers()) member.AddStatus(StatusId.Stun, StunLasts);
    }

    private void OwnPortalsCarry()
    {
        foreach (var (role, portal) in state.OwnPortals)
        {
            if (world.Party.Living(role) is not { } member) continue;
            member.RemoveStatus(StatusId.RiteOfPassage);
            Carry(member, member.Position.Flat() + new Vector2(0f, OwnPortalIds[portal].Carries));
        }
    }

    // -- The fire round the floor --

    private const float BurnsOutOfTheFireFor = 15f;
    private const float TheEdgeBurnsAt = 16.4f;

    private void TheEdge()
    {
        foreach (var member in world.Party.ActiveMembers().ToList())
        {
            var outside = clock.Now >= TheEdgeBurnsAt && AssZone.ZelessGahsRoom.Arena.IsOutside(member.Position);
            if (outside == member.HasStatus(StatusId.BurnsInTheFire)) continue;
            if (outside)
            {
                member.RemoveStatus(StatusId.BurnsOutOfTheFire);
                member.AddStatus(StatusId.BurnsInTheFire);
                mistakes.Tell([member], "burned in the fire round the floor");
            }
            else
            {
                member.RemoveStatus(StatusId.BurnsInTheFire);
                member.AddStatus(StatusId.BurnsOutOfTheFire, BurnsOutOfTheFireFor);
            }
        }
    }

    public void Tick(float delta, float elapsed)
    {
        // With his target down he turns on the next.
        if (zelessGah is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else zelessGah.SetTarget(Tank, follow: false);
        }
        swings.Tick();
        firstWires.Tick();
        lastWires.Tick();
        lasers.Tick();
        TheEdge();
        mistakes.Tick();
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action.ActionId is not (ActionId.FirstStrike or ActionId.SecondStrike)) return;
        // He lands on the one he jumps on, so that one is the nearest of those it hits.
        var thrown = resolved.Hits.OrderBy(hit => hit.Position.FlatDistance(resolved.Origin.Position)).Skip(1).ToList();
        if (thrown.Count > 0) mistakes.Tell(thrown, resolved.Action.DeathExplanation!);
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    public void OnStatusLost(StatusLost lost)
    {
        firstWires.Hear(lost);
        lastWires.Hear(lost);
        if (lost is { Reason: StatusLossReason.Expired, StatusId: StatusId.CallOfThePortal, Holder: ISimPartyMember })
            zelessGah?.CastFromHelper(AssZelessGahActions.Brandfire, lost.Holder);
    }
}
