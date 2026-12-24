using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amr.Gorai.AmrGoraiConstants;

namespace AnoMech.Scenarios.Amr.Gorai;

// The whole of Gorai on the fight's clock, from the pull to his last swing before Living Hell, his enrage.
public sealed partial class AmrGoraiScenario : IScenario, IStartsFromAPart
{
    public string Name => "Gorai the Uncaged";
    public IPhase Phase => AmrZone.Gorai;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AmrGoraiParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AmrGoraiSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AmrGoraiPartyFinderEuAi(), new AmrGoraiPartyFinderNaAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];
    private static readonly PartyRole[] TheHealerFirst = [PartyRole.RegenHealer, PartyRole.PhysRangedDps, PartyRole.MeleeDpsA, PartyRole.MainTank];

    private const float RunsAt = 8f;
    private const float BarsHoldHim = 1.1f;

    private static readonly Placement WaitsForThePull = new(new Vector3(0f, 0f, -10f), Geometry.South);
    private static readonly Placement InTheMiddle = new(Vector3.Zero, Geometry.North);

    private static readonly float[] Swings =
    [
        4.18f, 7.21f, 16.55f, 19.57f, 22.60f, 29.65f, 35.70f, 38.73f, 60.47f, 63.49f, 69.55f, 72.56f, 80.6f, 84.6f, 87.7f, 96.7f, 99.7f,
        148.8f, 158.2f, 161.2f, 188.6f, 191.75f, 222.5f, 225.65f, 234.96f, 237.9f, 278.13f, 281.15f, 284.18f, 291.1f, 297.2f, 300.2f, 321.3f, 324.3f,
    ];

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AmrGoraiState state = null!;
    private Mistakes mistakes = null!;
    private SimEnemy? gorai;
    private bool follows;

    internal AmrGoraiState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AmrGoraiState(world.Rng.Fork("amr-gorai"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AmrGoraiActions.DamageDownLasts);

        gorai = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Gorai, NameId: BNpcNameId.Gorai, Level: Level, Targetable: true,
            Placement: state.StartsWith == AmrGoraiPart.Pull ? WaitsForThePull : InTheMiddle));
        state.Gorai = gorai;
        if (selectedAi is { } strat) ((IScenarioAi<AmrGoraiState>)AiStrats[strat]).Run(state, world);

        world.Events.Add(0f, Follow);
        CarryBurns();
        foreach (var swing in Swings) clock.Add(swing, Swing);

        Unenlightenment(bar: 9.30f, hit: 14.86f);
        ChangeTheFloor(at: 14.78f);
        ToTheMiddle(21.70f, turnsTill: 24.05f);
        Bar(24.05f, ActionId.SealOfScurryingSparks);
        clock.Add(28.61f, () => TheSealTakesHold(state.FirstSeal.Stacks));
        clock.Add(29.0f, Follow);
        clock.Add(29.20f, () => GiveStacks(state.FirstSeal, SealStacksLast));
        Bar(30.38f, ActionId.FlameAndSulphur);
        FlamesAndRocks(state.FirstSeal, come: 34.0f, ballad: 39.77f, goOff: 47.81f, stacks: 48.28f);
        TurnToTheTank(47.9f, till: 51.59f);
        ImpurePurgation(bar: 51.59f, first: 55.75f);
        TurnToTheTank(57.9f, till: 59.5f);
        clock.Add(59.5f, Follow);

        ToTheMiddle(63.57f, turnsTill: 65.79f);
        Bar(65.79f, ActionId.Thundercall);
        clock.Add(69.2f, Follow);
        Thundercall(come: 69.4f, hammer: 74.66f, shock: 76.66f, flintlock: 83.14f, line: 83.72f, goOff: 83.86f);
        TurnToTheTank(82.3f, till: 84.3f);
        clock.Add(84.3f, Follow);
        TorchingTorment(bar: 89.49f, hit: 95.05f);

        ToTheMiddle(100.90f, turnsTill: 103.12f);
        FirstReincarnation();
        clock.Add(148.0f, Follow);
        Unenlightenment(bar: 150.99f, hit: 156.53f);

        ToTheMiddle(163.37f, turnsTill: 165.59f);
        CloudToGround(seal: 165.59f, sparks: 170.74f, bolts: 171.94f, first: 180.81f, second: 185.81f);
        clock.Add(188.0f, Follow);

        ToTheMiddle(193.87f, turnsTill: 196.09f);
        FightingSpirits(numbers: 196.01f, bar: 196.09f, drunk: 202.37f, [205.07f, 208.19f, 211.31f, 214.44f, 217.56f]);
        clock.Add(222.0f, Follow);
        TorchingTorment(bar: 227.70f, hit: 233.26f);

        ToTheMiddle(239.12f, turnsTill: 241.34f);
        LastReincarnation();
        clock.Add(277.5f, Follow);

        ToTheMiddle(283.28f, turnsTill: 285.51f);
        Bar(285.51f, ActionId.SealOfScurryingSparks);
        clock.Add(290.07f, () => TheSealTakesHold(state.LastSeal.Stacks));
        clock.Add(290.65f, () => GiveStacks(state.LastSeal, SealStacksLast));
        clock.Add(290.7f, Follow);
        Bar(291.85f, ActionId.FlameAndSulphur);
        FlamesAndRocks(state.LastSeal, come: 295.4f, ballad: 301.13f, goOff: 309.20f, stacks: 309.65f);
        TurnToTheTank(309.3f, till: 314.14f);
        Unenlightenment(bar: 314.14f, hit: 319.70f);
        clock.Add(320.5f, Follow);
    }

    // -- Himself --

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private void Follow()
    {
        follows = true;
        gorai?.SetTarget(Tank, follow: true, RunsAt);
        gorai?.KeepFacing(Tank);
    }

    // Keeps his target and his facing, and stops walking after it.
    private void StandStill()
    {
        follows = false;
        gorai?.SetTarget(Tank, follow: false);
        gorai?.Follow(null);
        gorai?.StopMoving();
        gorai?.KeepFacing(null);
    }

    // Turns on the spot, however far off the tank is.
    private void TurnToTheTank(float from, float till)
    {
        clock.Add(from, () => gorai?.KeepFacing(Tank));
        clock.Add(till, () => gorai?.KeepFacing(null));
    }

    private const float DashLasts = 0.65f, FacesHisWayFor = 1.2f;

    private void ToTheMiddle(float at, float turnsTill)
    {
        clock.Add(at, () =>
        {
            StandStill();
            if (gorai is null) return;
            gorai.Cast(ActionId.ToTheMiddle, InTheMiddle.Position, animationLock: 0f);
            if (gorai.Position.FlatDistance(InTheMiddle.Position) is > 0.1f and var far) gorai.MoveTo(InTheMiddle.Position, far / DashLasts);
        });
        TurnToTheTank(at + FacesHisWayFor, turnsTill);
    }

    private void Bar(float at, uint actionId) => clock.Add(at, () => gorai?.Cast(actionId, animationLock: BarsHoldHim));

    private void Swing()
    {
        if (gorai is not { Targetable: true, Target: { } target } || !target.IsAlive()) return;
        if (gorai.Position.FlatDistance(target.Position) <= gorai.HitboxRadius + BossAutoAttacks.ReachPastHitbox) gorai.Cast(AmrGoraiActions.Attack, target);
    }

    private IEnumerable<SimCharacter> TheLiving => world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    private void Unenlightenment(float bar, float hit)
    {
        Bar(bar, ActionId.Unenlightenment);
        clock.Add(hit, () => gorai?.CastFromHelper(AmrGoraiActions.Unenlightenment));
    }

    // It stays so to the end of the fight.
    private void ChangeTheFloor(float at) =>
        world.Events.Add(MathF.Max(0f, clock.RunTime(at)), () => world.Map.AddEffect(MapEffect.FloorChanges, MapEffect.Floor));

    // Until when the Burns of a Torching Torment and of an Unenlightenment run past a later start.
    private const float FirstTormentBurnsTill = 107.67f, LastTormentBurnsTill = 245.84f, UnenlightenmentBurnsTill = 169.16f;

    private void CarryBurns()
    {
        switch (state.StartsWith)
        {
            case AmrGoraiPart.FirstReincarnation:
                Tank?.AddStatus(StatusId.Burns, clock.RunTime(FirstTormentBurnsTill));
                break;
            case AmrGoraiPart.CloudToGround:
                foreach (var member in TheLiving) member.AddStatus(StatusId.Burns, clock.RunTime(UnenlightenmentBurnsTill));
                break;
            case AmrGoraiPart.LastReincarnation:
                Tank?.AddStatus(StatusId.Burns, clock.RunTime(LastTormentBurnsTill));
                break;
        }
    }

    private void TorchingTorment(float bar, float hit)
    {
        SimCharacter? tank = null;
        clock.Add(bar, () =>
        {
            tank = Tank;
            tank?.AttachLockonVfx(LockonId.TorchingTorment);
            gorai?.Cast(ActionId.TorchingTorment, tank, animationLock: BarsHoldHim);
        });
        clock.Add(hit, () =>
        {
            if (tank is not null) gorai?.CastFromHelper(AmrGoraiActions.TorchingTorment, tank);
        });
    }

    // -- The seals --

    private const float SealStacksLast = 19f;

    private void GiveStacks(AmrSeal seal, float last)
    {
        foreach (var role in seal.Stacks) world.Party.Living(role)?.AddStatus(StatusId.LiveBrazier, last);
    }

    private void TheSealTakesHold(IEnumerable<PartyRole> on)
    {
        foreach (var role in on)
            if (world.Party.Living(role) is { } member) gorai?.CastFromHelper(ActionId.TheSealTakesHold, member);
    }

    private void GoOff(IEnumerable<PartyRole> holders, EnemyAction fire)
    {
        foreach (var role in holders)
            if (world.Party.Living(role) is { } holder) gorai?.CastFromHelper(fire, holder);
    }

    private const float ADeadHoldersFireGoesAfter = 0.05f;

    // A holder's death sets its fire off at once, on somebody else. UNVERIFIED: on whom.
    private void ADeadHoldersFire(StatusLost lost)
    {
        if (lost.Reason != StatusLossReason.Died || lost.StatusId is not (StatusId.LiveBrazier or StatusId.LiveCandle)) return;
        world.Events.Add(ADeadHoldersFireGoesAfter, () =>
        {
            if (world.Party.FirstLiving(TheHealerFirst) is { } other)
                gorai?.CastFromHelper(lost.StatusId == StatusId.LiveBrazier ? AmrGoraiActions.StackOfFire : AmrGoraiActions.SpreadOfFire, other);
        });
    }

    // UNVERIFIED: how long after they burn.
    private const float PropsLeaveAfter = 1.5f;
    private const float PropsFadeFor = 1f;

    private void FlamesAndRocks(AmrSeal seal, float come, float ballad, float goOff, float stacks)
    {
        var props = new List<SimEventObject?>();
        clock.Add(come, () =>
        {
            props.AddRange(seal.RockSpots.Select(rock => SpawnProp(EObjId.Rock, new Placement(rock.OnTheFloor(), 0f))));
            props.AddRange(AmrSeal.Flames.Select(flame => SpawnProp(EObjId.Flame, flame.MoveForward(Geometry.LinesStartAt - Geometry.Wall))));
        });
        clock.Add(ballad, () =>
        {
            StandStill();
            gorai?.Cast(seal.Ballad == AmrBallad.Red ? ActionId.BrazenBalladRed : ActionId.BrazenBalladBlue, animationLock: BarsHoldHim);
        });
        clock.Add(goOff, () =>
        {
            var (rock, line) = seal.Ballad == AmrBallad.Red
                ? (AmrGoraiActions.GrownRock, AmrGoraiActions.WideFireSpread)
                : (AmrGoraiActions.SplitRock, AmrGoraiActions.SplitFireSpread);
            foreach (var spot in seal.RockSpots) gorai?.CastFromHelper(rock, at: new Placement(spot.OnTheFloor(), 0f));
            foreach (var from in seal.Lines) gorai?.CastFromHelper(line, at: from);
        });
        clock.Add(stacks, () => GoOff(seal.Stacks, AmrGoraiActions.StackOfFire));
        clock.Add(goOff + PropsLeaveAfter, () => props.ForEach(prop => prop?.FadeOut()));
        // Faded out they are still there, and the last seal has its own.
        clock.Add(goOff + PropsLeaveAfter + PropsFadeFor, () => props.ForEach(prop => prop?.Despawn()));
    }

    private SimEventObject? SpawnProp(uint baseId, Placement stands) =>
        world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = baseId, Placement = stands });

    // A cone at each player, and the same four again two seconds later wherever they have gone.
    private void ImpurePurgation(float bar, float first)
    {
        Bar(bar, ActionId.ImpurePurgation);
        clock.Add(first, () =>
        {
            if (gorai is not { } caster) return;
            foreach (var aim in TheLiving.Select(member => caster.Placement().Face(member.Position)).ToList())
            {
                caster.CastFromHelper(AmrGoraiActions.FirstImpureCone, at: aim);
                caster.CastFromHelper(AmrGoraiActions.SecondImpureCone, at: aim);
            }
        });
    }

    // -- Thundercall --

    private void Thundercall(float come, float hammer, float shock, float flintlock, float line, float goOff)
    {
        var balls = new List<SimEnemy?>();
        SimCharacter? healer = null;
        clock.Add(come, () => balls.AddRange(state.BallsOfLevin.Select(spot => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.BallOfLevin,
            NameId: BNpcNameId.BallOfLevin, Level: Level, EnemyList: EnemyListMode.Never, Placement: new Placement(spot.OnTheFloor(), 0f))))));
        clock.Add(hammer, () =>
        {
            StandStill();
            healer = world.Party.FirstLiving(TheHealerFirst);
            if (healer is null) return;
            healer.AttachLockonVfx(LockonId.HumbleHammer);
            gorai?.Cast(ActionId.HumbleHammer, animationLock: BarsHoldHim);
            gorai?.CastFromHelper(AmrGoraiActions.HumbleHammer, healer);
        });
        clock.Add(shock, () => balls.ForEach(ball => ball?.Cast(ActionId.ShockBar)));
        clock.Add(flintlock, () => gorai?.Cast(ActionId.Flintlock));
        clock.Add(line, () =>
        {
            if (healer is not null) gorai?.CastFromHelper(AmrGoraiActions.Flintlock, healer);
        });
        clock.Add(goOff, () => balls.ForEach(ball => ball?.Cast(ball.HasStatus(StatusId.Shrunk) ? AmrGoraiActions.SmallShock : AmrGoraiActions.LargeShock)));
        clock.Add(goOff + PropsLeaveAfter, () => balls.ForEach(ball => ball?.FadeOut()));
    }

    // -- Cloud to Ground --

    private const float FirstSparksLast = 10f, SecondSparksLast = 15f;

    private void CloudToGround(float seal, float sparks, float bolts, float first, float second)
    {
        Bar(seal, ActionId.SealOfScurryingSparks);
        clock.Add(seal + 4.57f, () => TheSealTakesHold(world.Party.Seats.Roles));
        clock.Add(sparks, () =>
        {
            var (spreads, stacks) = state.SpreadsGoOffFirst ? (FirstSparksLast, SecondSparksLast) : (SecondSparksLast, FirstSparksLast);
            foreach (var member in TheLiving) member.AddStatus(StatusId.LiveCandle, spreads);
            foreach (var role in state.LaterStacks) world.Party.Living(role)?.AddStatus(StatusId.LiveBrazier, stacks);
        });
        Bar(bolts, ActionId.CloudToGround);
        if (clock.Plays(bolts))
            foreach (var lane in state.Bolts.Lanes)
                new ExaflareLane(new Placement(lane.From.OnTheFloor(), MathF.Atan2(lane.Way.X, lane.Way.Y)), AmrBolts.Advance, lane.Bolts, clock.RunTime(bolts),
                    AmrBolts.BetweenTheRest, AmrGoraiActions.FirstBolt, AmrGoraiActions.NextBolt, AmrBolts.FromTheFirstToTheNext).Schedule(world.Events, CastFromHelper);
        clock.Add(first, () => Sparks(state.SpreadsGoOffFirst));
        clock.Add(second, () => Sparks(!state.SpreadsGoOffFirst));
    }

    private void Sparks(bool areSpreads) =>
        GoOff(areSpreads ? world.Party.Seats.Roles : state.LaterStacks, areSpreads ? AmrGoraiActions.SpreadOfFire : AmrGoraiActions.StackOfFire);

    private void CastFromHelper(EnemyAction action, CastTarget target, Placement? at, byte animationVariation) =>
        gorai?.CastFromHelper(action, target, at, animationVariation);

    // -- Fighting Spirits --

    private const float DrunkFor = 18f;
    private const float GoesUpBeforeTheFirstJump = 0.13f, IsBackAfterTheLast = 3.04f;
    // UNVERIFIED: how long he is in the air.
    private const float LandsAfter = 0.3f;

    private void FightingSpirits(float numbers, float bar, float drunk, IReadOnlyList<float> jumps)
    {
        clock.Add(numbers, () =>
        {
            foreach (var (role, number) in state.Numbers) world.Party.Living(role)?.AttachLockonVfx(LockonId.FirstNumber + (uint)number);
        });
        clock.Add(bar, () =>
        {
            gorai?.Cast(ActionId.FightingSpirits, animationLock: BarsHoldHim);
            gorai?.CastFromHelper(AmrGoraiActions.FightingSpirits);
        });
        clock.Add(drunk, () => gorai?.AddStatus(StatusId.DrunkWithPower, DrunkFor));
        clock.Add(jumps[0] - GoesUpBeforeTheFirstJump, () => gorai?.SetTargetable(false));
        var stands = InTheMiddle;
        for (var jump = 0; jump < jumps.Count; jump++)
        {
            var number = (AmrNumber)jump;
            clock.Add(jumps[jump], () => stands = Jump(from: stands, to: LandsFor(number)));
        }
        clock.Add(jumps[^1] + IsBackAfterTheLast, () => gorai?.SetTargetable(true));
    }

    // Where the holder of `number` stands, and the middle for the jump after the fourth. UNVERIFIED: whom he goes at when that one is down.
    private Vector3 LandsFor(AmrNumber number)
    {
        if (!Enum.IsDefined(number)) return Vector3.Zero;
        var holder = state.Numbers.Single(held => held.Value == number).Key;
        return (world.Party.Living(holder) ?? Tank)?.Position ?? Vector3.Zero;
    }

    // The cross lies the way he jumped.
    private Placement Jump(Placement from, Vector3 to)
    {
        var lands = new Placement(to, from.Face(to).Rotation);
        gorai?.Cast(ActionId.WorldlyPursuitJump, to, animationLock: 0.1f);
        gorai?.CastFromHelper(AmrGoraiActions.WorldlyPursuit, at: lands);
        world.Events.Add(LandsAfter, () => gorai?.SetPosition(lands));
        return lands;
    }

    // -- The fire round the floor --

    private const float BurnsOutOfTheFireFor = 15f;

    private void TheEdge()
    {
        foreach (var member in world.Party.ActiveMembers().ToList())
        {
            var outside = AmrZone.GoraisRoom.Arena.IsOutside(member.Position);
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
        if (gorai is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else gorai.SetTarget(Tank, follow: false);
        }
        TheEdge();
        mistakes.Tick();
    }

    public void OnActionResolved(ActionResolved resolved) => PunishAnEmptyTower(resolved);

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    public void OnStatusLost(StatusLost lost) => ADeadHoldersFire(lost);

    public void OnTetherEnded(TetherEnded ended) => PassADeadHoldersTether(ended);
}
