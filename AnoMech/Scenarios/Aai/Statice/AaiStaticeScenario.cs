using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

// The whole of Statice on the fight's clock, from the pull to her last swing before her enrage.
public sealed partial class AaiStaticeScenario : IScenario, IStartsFromAPart
{
    public string Name => "Statice";
    public IPhase Phase => AaiZone.Statice;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AaiStaticeParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AaiStaticeSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AaiStaticePartyFinderEuAi(), new AaiStaticePartyFinderNaAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];

    private const float RunsAt = 8f;
    private const float BarsHoldHer = 1.1f;
    private const float SetsOffAtThePull = 1.1f;
    private const float StandsBeforeSheGoes = 0.75f, GoesFor = 0.45f, TurnsNorthAfter = 1.75f;

    private static readonly Placement WaitsForThePull = new(new Vector3(0f, 0f, -5f), Geometry.South);
    private static readonly Placement InTheMiddle = new(Vector3.Zero, Geometry.North);

    private static readonly float[] Swings =
    [
        3.8f, 6.8f, 14.85f, 17.9f, 51.4f, 57.4f, 60.5f, 63.5f, 66.5f, 73.6f, 76.7f, 79.7f, 109.2f, 112.2f, 115.2f, 122.3f, 125.3f, 128.4f, 131.4f,
        175.1f, 178.1f, 213.1f, 216.1f, 219.1f, 225.2f, 231.2f, 234.2f, 237.3f, 240.3f, 243.3f, 246.4f, 254.8f, 257.8f, 320.0f, 328.1f, 336.1f,
    ];

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AaiStaticeState state = null!;
    private Mistakes mistakes = null!;
    private SimEnemy? statice;
    private bool follows;

    internal AaiStaticeState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AaiStaticeState(world.Rng.Fork("aai-statice"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AaiStaticeActions.DamageDownLasts);

        statice = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Statice, NameId: BNpcNameId.Statice, Level: Level, Targetable: true,
            Placement: state.StartsWith == AaiStaticePart.Pull ? WaitsForThePull : InTheMiddle));
        state.Statice = statice;
        if (selectedAi is { } strat) ((IScenarioAi<AaiStaticeState>)AiStrats[strat]).Run(state, world);

        world.Events.Add(0f, () =>
        {
            world.Map.AddEffect(MapEffect.Appears, MapEffect.Edge);
            statice?.SetTarget(Tank, follow: false);
            TurnToTheTank();
        });
        world.Events.Add(state.StartsWith == AaiStaticePart.Pull ? SetsOffAtThePull : 0f, Follow);
        if (state.StartsWith == AaiStaticePart.Balloons) world.Events.Add(1f, TellTheMisloads);
        foreach (var swing in Swings) clock.Add(swing, Swing);

        Bar(8.90f, AaiStaticeActions.AeroIV);
        ToTheMiddle(18.07f);
        TrickReload(state.Guns[0], bar: 19.50f, first: 25.57f);
        Trapshooting(0, ActionId.FirstTrapshooting, bar: 34.19f, hit: 42.27f);
        TriggerHappy(state.Guns[0], numbers: 44.22f, bar: 44.31f);
        clock.Add(51.3f, Follow);
        RingARingOExplosions(state.FirstBombs, bar: 53.47f, burst: 73.13f);
        Trapshooting(1, ActionId.SecondTrapshooting, bar: 66.60f, hit: 74.67f);

        ToTheMiddle(81.78f);
        TrickReload(state.Guns[1], bar: 83.39f, first: 89.43f);
        RingARingOExplosions(state.TurningBombs, bar: 98.03f, burst: 120.24f, turns: [107.17f, 108.27f, 109.39f, 110.45f]);
        DancingExplosives(bar: 103.16f, bullsEyes: 106.72f, land: 124.96f);
        clock.Add(109.1f, Follow);
        Trapshooting(2, ActionId.FirstTrapshooting, bar: 115.84f, hit: 124.06f);

        ToTheMiddle(131.99f);
        SurpriseBalloon(bar: 133.41f, comes: 137.4f, needles: [148.13f, 149.74f, 151.31f, 152.90f], pops: [148.13f, 152.90f]);
        BeguilingGlitter(bar: 140.56f, statuses: 145.0f, state.FirstMarches.Select(march => (march.Key, march.Value, SetsOff: 160.98f)).ToList());
        TriggerHappy(state.Guns[1], numbers: 147.60f, bar: 147.69f);
        Trapshooting(3, ActionId.SecondTrapshooting, bar: 155.83f, hit: 163.91f);
        Bar(167.01f, AaiStaticeActions.AeroIV);

        clock.Add(179.13f, () => statice?.SetTargetable(false));
        ToTheMiddle(179.22f);
        RingARingOExplosions(state.PresentsBombs, bar: 180.65f, burst: 202.32f);
        PresentBox(bar: 185.78f, tethers: 190.37f, rings: 192.99f, setOff: 194.5f, chasers: true);
        Fireworks(bar: 190.90f, chainMarks: 194.45f, pairMark: 195.45f, chains: 198.45f, pair: 203.56f, spreads: 203.58f, state.FirstChained, state.FirstPairOn);
        clock.Add(205.97f, () => statice?.SetTargetable(true));
        ShockingAbandon(207.20f);
        clock.Add(213.0f, Follow);

        PinwheelingDartboard(bar: 219.44f, bullsEyes: 223.01f, armsMark: 224.85f, arms: 224.97f,
            [234.07f, 235.18f, 236.29f, 237.36f, 238.47f, 239.57f, 240.64f, 241.75f, 242.85f, 243.92f, 245.03f], land: 241.30f);
        Fireworks(bar: 228.13f, chainMarks: 231.60f, pairMark: 232.65f, chains: 235.68f, pair: 240.80f, spreads: 240.80f, state.LastChained, state.LastPairOn);
        Bar(248.31f, AaiStaticeActions.AeroIV);

        ToTheMiddle(260.5f);
        BeguilingGlitter(bar: 262.1f, statuses: 266.5f, state.LastTimers.Select(timer => (timer.Key, state.LastMarch(timer.Key), SetsOff: MarchesAt(timer.Value))).ToList());
        TrickReload(state.Guns[2], bar: 269.2f, first: 275.3f);
        Trapshooting(4, ActionId.FirstTrapshooting, bar: 283.9f, hit: 292.0f);
        PresentBox(bar: 292.03f, tethers: 0f, rings: 298.73f, setOff: 0f, chasers: false);
        RingARingOExplosions(state.LastBombs, bar: 298.67f, burst: 318.38f);
        TriggerHappy(state.Guns[2], numbers: 304.74f, bar: 304.84f);
        Trapshooting(5, ActionId.SecondTrapshooting, bar: 311.98f, hit: 320.07f);
        clock.Add(319.9f, Follow);
        Bar(322.12f, AaiStaticeActions.AeroIV);
        Bar(330.27f, AaiStaticeActions.AeroIV);
    }

    internal static float MarchesAt(AaiTimer timer) => timer == AaiTimer.Short ? 306.53f : 317.55f;

    // -- Herself --

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private void Follow()
    {
        follows = true;
        statice?.SetTarget(Tank, follow: true, RunsAt);
        statice?.KeepFacing(Tank);
    }

    // Keeps her target, and stops walking after it.
    private void StandStill()
    {
        follows = false;
        statice?.SetTarget(Tank, follow: false);
        statice?.Follow(null);
        statice?.StopMoving();
        statice?.KeepFacing(null);
    }

    private void TurnToTheTank() => statice?.KeepFacing(Tank);

    private void ToTheMiddle(float at)
    {
        clock.Add(at, () =>
        {
            StandStill();
            statice?.Cast(ActionId.ToTheMiddle, InTheMiddle.Position);
        });
        clock.Add(at + StandsBeforeSheGoes, () =>
        {
            if (statice is { } her && her.Position.FlatDistance(InTheMiddle.Position) is > 0.05f and var far) her.MoveTo(InTheMiddle.Position, far / GoesFor);
        });
        clock.Add(at + TurnsNorthAfter, () => statice?.TurnTo(InTheMiddle.Rotation));
    }

    private void Bar(float at, uint actionId) => clock.Add(at, () => statice?.Cast(actionId, animationLock: BarsHoldHer));

    private void Bar(float at, EnemyAction action) => clock.Add(at, () => statice?.Cast(action));

    private void Swing()
    {
        if (statice is not { Targetable: true, Target: { } target } || !target.IsAlive()) return;
        if (statice.Position.FlatDistance(target.Position) <= statice.HitboxRadius + BossAutoAttacks.ReachPastHitbox) statice.Cast(AaiStaticeActions.Attack, target);
    }

    private IReadOnlyList<SimCharacter> TheLiving => world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    private void ShockingAbandon(float bar) => clock.Add(bar, () =>
    {
        if (Tank is not { } tank) return;
        tank.AttachLockonVfx(LockonId.TankBuster);
        TurnToTheTank();
        statice?.Cast(AaiStaticeActions.ShockingAbandon, tank);
    });

    // -- What she brings --

    // UNVERIFIED: how long before its first mark or bar each stands there, and how long after its last it goes.
    private const float StandsThereBefore = 1.7f, GoesAfter = 1.5f;

    private SimEnemy? Bring(uint baseId, uint nameId, Placement stands) => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: baseId, NameId: nameId, Level: Level,
        EnemyList: EnemyListMode.Never, Placement: stands));

    private SimEventObject? SpawnProp(uint baseId, Placement stands) =>
        world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = baseId, Placement = stands });

    // -- The gun --

    private const float FromRoundToRound = 1.07f;

    private void TrickReload(AaiGun gun, float bar, float first)
    {
        Bar(bar, ActionId.TrickReload);
        for (var round = 1; round <= AaiGun.Rounds; round++)
        {
            var goesIn = gun.Misloads(round) ? ActionId.Misloaded : ActionId.Loaded;
            clock.Add(first + (round - 1) * FromRoundToRound, () => statice?.Cast(goesIn));
        }
    }

    // A start between a reload and what it was read for has to say it.
    private void TellTheMisloads()
    {
        var rounds = Enumerable.Range(1, AaiGun.Rounds).Where(state.Guns[1].Misloads);
        world.Announce($"Trick Reload misloaded rounds {string.Join(" and ", rounds)}.");
    }

    private void Trapshooting(int which, uint barId, float bar, float hit)
    {
        Bar(bar, barId);
        clock.Add(hit, () =>
        {
            if (state.Trap(which) == AaiTrap.Stack)
            {
                if (world.Party.FirstLiving(state.StackGoesAt(which)) is { } target) statice?.CastFromHelper(AaiStaticeActions.TrapStack, target);
            }
            else
            {
                foreach (var member in TheLiving) statice?.CastFromHelper(AaiStaticeActions.TrapSpread, member);
            }
        });
    }

    private const float NumbersStandOut = 11f;
    private const float FromTheBarToTheSlices = 5f;

    private void TriggerHappy(AaiGun gun, float numbers, float bar)
    {
        var markers = new List<SimEnemy?>();
        var slices = Enum.GetValues<AaiSlice>();
        clock.Add(numbers - StandsThereBefore, () => markers.AddRange(slices.Select(slice =>
            Bring(BNpcBaseId.Number, 0, Geometry.Outward(AaiGun.Bearing(slice), NumbersStandOut)))));
        clock.Add(numbers, () =>
        {
            for (var number = 0; number < markers.Count; number++) markers[number]?.AttachLockonVfx(LockonId.FirstNumber + (uint)number);
        });
        clock.Add(bar, () =>
        {
            statice?.Cast(ActionId.TriggerHappy, animationLock: BarsHoldHer);
            foreach (var slice in slices)
                if (slice == gun.Blank) statice?.CastFromHelper(ActionId.BlankSlice, at: AaiGun.Aim(slice));
                else statice?.CastFromHelper(AaiStaticeActions.LoadedSlice, at: AaiGun.Aim(slice));
        });
        clock.Add(bar + FromTheBarToTheSlices + GoesAfter, () => markers.ForEach(marker => marker?.FadeOut()));
    }

    // -- Ring a Ring o' Explosions --

    // UNVERIFIED: every one of them, and that the links stay until the bombs go off or first turn.
    private const float FromTheRingToItsBombs = 3.4f, FromTheRingToItsLinks = 4.6f;
    private const byte FuseSlot = 0, FuseBurns = 1;
    private const float BombsMoveAt = 20f;
    private const float FromTheBarToTheBurst = 1.5f;

    private void RingARingOExplosions(AaiBombs lit, float bar, float burst, IReadOnlyList<float>? turns = null)
    {
        var bombs = new List<SimEnemy?>();
        var links = new List<SimTether>();
        Bar(bar, ActionId.RingARingOExplosions);
        clock.Add(bar + FromTheRingToItsBombs, () => bombs.AddRange(Enumerable.Range(0, AaiBombs.Outer + 1).Select(bomb =>
            Bring(BNpcBaseId.Bomb, BNpcNameId.Bomb, new Placement(AaiBombs.Spot(bomb).OnTheFloor(), Geometry.South)))));
        clock.Add(bar + FromTheRingToItsLinks, () =>
        {
            links.AddRange(Link(lit.Lit, TetherId.LitBombs));
            links.AddRange(Link(lit.Unlit, TetherId.Bombs));
            foreach (var bomb in lit.Lit) bombs[bomb]?.SetAnimationState(FuseSlot, FuseBurns);
        });
        var steps = turns is null ? 0 : state.RingSteps;
        for (var step = 1; step <= steps; step++)
        {
            var on = step;
            clock.Add(turns![step - 1], () =>
            {
                Unlink();
                for (var bomb = AaiBombs.North; bomb < bombs.Count; bomb++)
                {
                    bombs[bomb]?.Cast(ActionId.BombMovesOn, animationLock: 0f);
                    bombs[bomb]?.MoveTo(AaiBombs.Spot(bomb, on).OnTheFloor(), BombsMoveAt);
                }
            });
        }
        clock.Add(burst, () =>
        {
            foreach (var bomb in lit.Lit) bombs[bomb]?.Cast(AaiStaticeActions.Burst);
        });
        clock.Add(burst + FromTheBarToTheBurst, Unlink);
        clock.Add(burst + FromTheBarToTheBurst + GoesAfter, () => bombs.ForEach(bomb => bomb?.FadeOut()));

        IEnumerable<SimTether> Link(IReadOnlyList<int> three, ushort tether) =>
            three.Select((bomb, which) => world.Tether(bombs[bomb], bombs[three[(which + 1) % three.Count]], tether)).ToList();

        void Unlink()
        {
            links.ForEach(link => link.Despawn());
            links.Clear();
        }
    }

    public void Tick(float delta, float elapsed)
    {
        // With her target down she turns on the next.
        if (statice is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else statice.SetTarget(Tank, follow: false);
        }
        mistakes.Tick();
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    public void OnTetherEnded(TetherEnded ended) => PunishAnUnbrokenChain(ended);
}
