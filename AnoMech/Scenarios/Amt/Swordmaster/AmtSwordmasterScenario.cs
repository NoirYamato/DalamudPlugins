using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Swordmaster.AmtSwordmasterConstants;

namespace AnoMech.Scenarios.Amt.Swordmaster;

// The whole of the Lone Swordmaster on the fight's clock, from the pull to the last Malefic Quartering before his enrage.
public sealed partial class AmtSwordmasterScenario : IScenario, IStartsFromAPart
{
    public string Name => "Lone Swordmaster";
    public IPhase Phase => AmtZone.Swordmaster;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AmtSwordmasterParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AmtSwordmasterSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AmtSwordmasterPartyFinderAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];
    // UNVERIFIED: whom his fangs go at with the healer down.
    private static readonly PartyRole[] TheHealerFirst = [PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.PhysRangedDps, PartyRole.MeleeDpsA];

    private const float RunsAt = 8f;
    private const float BarsHoldHim = 1.1f;
    private const float SetsOffAfterThePull = 1.1f;

    private static readonly Placement WaitsForThePull = new(new Vector3(0f, 0f, -7.5f), 0f);
    private static readonly Placement InTheMiddle = new(Vector3.Zero, 0f);
    private static readonly Placement WhereThePreyWas = new(new Vector3(0f, 0f, -7f), 0f);

    private static readonly float[] Swings =
    [
        3.7f, 6.7f, 9.8f, 17.8f, 20.8f, 36.4f, 44.5f, 53.5f, 56.5f, 65.65f, 112.5f, 115.6f, 123.6f, 129.7f, 137.8f, 147.9f, 167.3f, 174.4f,
        184.0f, 187.0f, 190.0f, 200.1f, 207.2f, 217.3f, 220.3f, 227.6f, 230.7f, 233.7f, 236.8f, 241.25f, 250.7f, 253.7f, 256.8f, 262.8f,
        271.9f, 275.0f, 278.0f, 281.0f, 284.1f, 287.1f, 290.1f, 293.2f, 296.2f, 313.4f, 316.4f,
    ];

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AmtSwordmasterState state = null!;
    private Mistakes mistakes = null!;
    private SimEnemy? boss;
    private bool follows;

    internal AmtSwordmasterState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AmtSwordmasterState(world.Rng.Fork("amt-swordmaster"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AmtSwordmasterActions.DamageDownLasts);
        sidesShown.Clear();
        inTheHeatSince.Clear();

        boss = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Swordmaster, NameId: BNpcNameId.Swordmaster, Level: Level, Targetable: true,
            Placement: WhereHeStartsFrom()));
        state.Boss = boss;
        if (selectedAi is { } strat) ((IScenarioAi<AmtSwordmasterState>)AiStrats[strat]).Run(state, world);

        world.Events.Add(0f, state.StartsWith is AmtSwordmasterPart.Echoes or AmtSwordmasterPart.ThirdQuartering ? Follow : StandStill);
        foreach (var swing in Swings) clock.Add(swing, Swing);
        TheFloor();

        clock.Add(SetsOffAfterThePull, Follow);
        SteelsbreathRelease(9.80f, AmtSwordmasterActions.SteelsbreathRelease);
        FromHeaven(state.Heavens[0], marks: 21.87f, bar: 21.96f, jump: 27.20f, first: 27.24f, second: 29.28f);
        TurnToTheTank(30.6f, till: 31.33f);
        MaleficQuartering(31.33f, influences: [35.28f, 36.31f, 37.33f], till: FirstSidesHold, role => AmtSides.AllBut(state.FirstHole[role]));
        ToTheMiddle(36.46f);
        TurnNorthward(37.85f, offNorth: TurnsOffNorth);
        Bar(37.85f, ActionId.ShiftingHorizon);
        Lash(37.85f, state.FirstHole.Values.First().IsEastOrWest() ? AmtAxis.NorthAndSouth : AmtAxis.EastAndWest);
        TurnToTheTank(44.2f, till: 44.99f);
        FirstPortent(tethers: 44.90f, bar: 44.99f, hit: 51.96f);
        BentLines(state.FirstLines, come: 44.9f, tethers: 45.26f, bar: 45.35f, turns: 45.55f, bind: 52.0f, first: 53.46f, last: 53.77f);
        clock.Add(53.5f, Follow);

        clock.Add(59.19f, StandStill);
        Bar(59.19f, state.FirstEcho == AmtEcho.Orbit ? ActionId.EchoingOrbitBar : ActionId.EchoingEightBar);
        EchoingHush(63.25f, AmtSwordmasterActions.EchoingHush);
        TurnToTheTank(65.5f, till: 66.1f);
        clock.Add(66.1f, Follow);
        clock.Add(67.31f, () => GoOffFromTheEchoes(state.FirstEcho));
        ToTheMiddle(68.33f);
        TurnNorthward(69.67f, offNorth: TurnsOffNorth);
        Bar(69.67f, ActionId.WaitingWoundsBar);
        WaitingWounds([69.67f, 70.69f, 71.67f]);
        FromHeaven(state.Heavens[1], marks: 76.74f, bar: 76.78f, jump: 82.02f, first: 82.06f, second: 84.10f);
        SilentEight(bar: 85.14f, marks: 89.13f, goesOff: 94.23f, stars: 94.32f);
        TurnToTheTank(91.4f, till: 91.7f);
        clock.Add(91.7f, Follow);
        ToTheMiddle(93.80f);
        MawOfTheWolf(95.37f, state.MawsAt[0]);
        Fangs(mark: 103.52f, bar: 103.61f, lines: [108.56f, 109.61f, 110.70f]);
        TurnToTheTank(111.9f, till: 115.87f);

        SteelsbreathRelease(115.87f, AmtSwordmasterActions.SteelsbreathReleaseWithLava);
        MaleficQuartering(124.01f, influences: [127.97f, 129.0f], till: 150.44f, role => AmtSides.AllBut([.. state.SecondHoles[role].Sides()]));
        ToTheMiddle(130.16f);
        TurnNorthward(131.41f, offNorth: TurnsOffNorth);
        Bar(131.41f, ActionId.SteelHorizon);
        Lash(131.41f, state.SecondCones);
        Lash(133.44f, state.SecondCones.Other());
        TurnToTheTank(137.8f, till: 140.56f);
        SilentHeat(bar: 140.56f, marks: 144.62f, bind: 147.55f, goesOff: 149.66f);
        BentLines(state.SecondLines, come: 140.3f, tethers: 140.91f, bar: 141.0f, turns: 140.95f, bind: 147.55f, first: 149.02f, last: 149.31f);
        SwordsDownTheCubbies(come: 140.3f, bar: 140.93f);
        clock.Add(147.0f, Follow);
        FromHeaven(state.Heavens[2], marks: 151.71f, bar: 151.80f, jump: 157.10f, first: 157.16f, second: 159.30f);
        clock.Add(160.5f, Follow);

        MaleficQuartering(162.25f, influences: [166.22f, 167.24f], till: ThirdSidesHold, role => AmtSides.AllBut([.. state.ThirdHoles[role].Sides()]));
        ToTheMiddle(167.37f);
        TurnNorthward(168.76f, offNorth: TurnsOffNorth);
        Bar(168.76f, ActionId.CardinalHorizons);
        Lash(168.76f, state.ThirdCones);
        Lash(170.77f, state.ThirdCones.Other());
        MawOfTheWolf(175.47f, state.MawsAt[1]);
        TurnToTheTank(183.9f, till: 190.15f);
        SwordsWaveByWave(BNpcBaseId.SmallSword, Geometry.SmallSwordsStandAt, [178.26f, 183.82f, 189.39f, 194.96f], state.SmallWaves, state.ThirdCones, AmtSwordmasterActions.WillOfTheUnderworld);
        SecondPortent(tethers: 190.06f, bar: 190.15f, hit: 197.11f);
        clock.Add(198.7f, Follow);
        ToTheMiddle(200.28f);
        TurnNorthward(201.64f, offNorth: TurnsOffNorth);
        MaleficAlignment(201.64f, shuts: 205.86f);
        TurnToTheTank(206.9f, till: 207.81f);
        Fangs(mark: 207.74f, bar: 207.81f, lines: [212.85f, 213.92f, 215.0f]);
        TurnToTheTank(216.2f, till: 220.15f);

        SteelsbreathRelease(220.15f, AmtSwordmasterActions.SteelsbreathReleaseWithLava);
        clock.Add(229.0f, Follow);
        Plummets();
        Bonds(marks: 237.80f, take: 241.81f);
        clock.Add(243.43f, StandStill);
        Bar(243.43f, ActionId.EchoingEightBar);
        EchoingHush(247.49f, AmtSwordmasterActions.EchoingHush);
        TurnToTheTank(249.7f, till: 256.63f);
        clock.Add(251.55f, () => GoOffFromTheEchoes(AmtEcho.Eight));

        MaleficQuartering(256.63f, influences: [260.59f, 261.62f, 262.61f], till: 299.08f, role => AmtSides.AllBut(state.LastHole[role]));
        ToTheMiddle(263.79f);
        TurnNorthward(265.1f, offNorth: TurnsOffNorth);
        Bar(265.1f, ActionId.CardinalHorizons);
        Lash(265.1f, state.LastCones);
        Lash(267.1f, state.LastCones.Other());
        TurnToTheTank(271.4f, till: 275.0f);
        clock.Add(275.0f, Follow);
        SwordsWaveByWave(BNpcBaseId.LargeSword, Geometry.LargeSwordsStandAt, [274.60f, 280.17f, 285.74f, 291.27f], state.LargeWaves, state.LastCones, AmtSwordmasterActions.LargeWillOfTheUnderworld);
        clock.Add(296.24f, StandStill);
        SteelsbreathRelease(296.24f, AmtSwordmasterActions.SteelsbreathRelease);
        Fangs(mark: 304.31f, bar: 304.43f, lines: [309.50f, 310.50f, 311.60f]);
        TurnToTheTank(312.9f, till: 318.8f);
        ToTheMiddle(318.80f);
        TurnNorthward(320.17f, offNorth: 0f);
        MaleficQuartering(320.17f, influences: [324.16f, 325.18f, 326.16f, 327.19f], till: 924.65f, _ => AmtSides.All);
    }

    // -- Himself --

    private Placement WhereHeStartsFrom() => state.StartsWith switch
    {
        AmtSwordmasterPart.Pull => WaitsForThePull,
        AmtSwordmasterPart.ThirdQuartering => WhereThePreyWas,
        AmtSwordmasterPart.LargeSwords => new Placement(state.OffTheRocks.OnTheFloor(), 0f),
        _ => InTheMiddle,
    };

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private void Follow()
    {
        follows = true;
        boss?.SetTarget(Tank, follow: true, RunsAt);
        boss?.KeepFacing(Tank);
    }

    // Keeps his target and his facing, and stops walking after it.
    private void StandStill()
    {
        follows = false;
        boss?.SetTarget(Tank, follow: false);
        boss?.Follow(null);
        boss?.StopMoving();
        boss?.KeepFacing(null);
    }

    // Turns on the spot, however far off the tank is, and at once: a bar that starts with the turn would hold KeepFacing.
    private void TurnToTheTank(float from, float till)
    {
        if (clock.Plays(till)) clock.Since(from, () =>
        {
            if (Tank is { } tank) boss?.TurnTo(boss.Placement().Face(tank.Position).Rotation);
            boss?.KeepFacing(Tank);
        });
        clock.Add(till, () =>
        {
            if (!follows) boss?.KeepFacing(null);
        });
    }

    private const float TurnsOffNorth = 0.56f;

    // For what he casts from the middle he turns toward the tank, but no further off north than that.
    private void TurnNorthward(float at, float offNorth) => clock.Add(at, () =>
    {
        const float north = MathF.PI;
        if (boss is null) return;
        var off = Tank is { } tank ? MathUtil.NormalizeRotation(boss.Placement().Face(tank.Position).Rotation - north) : 0f;
        boss.KeepFacing(null);
        boss.TurnTo(north + Math.Clamp(off, -offNorth, offNorth));
    });

    private const float DashSetsOffAfter = 0.12f, DashLasts = 0.6f;

    private void ToTheMiddle(float at)
    {
        clock.Add(at, () =>
        {
            StandStill();
            boss?.Cast(ActionId.Dash, InTheMiddle.Position, animationLock: 0f);
        });
        Glide(at + DashSetsOffAfter, () => InTheMiddle.Position, DashLasts);
    }

    private void Glide(float at, Func<Vector3?> to, float lasts) => clock.Add(at, () =>
    {
        if (boss is null || to() is not { } there || boss.Position.FlatDistance(there) is not (> 0.1f and var far)) return;
        boss.MoveTo(there, far / lasts);
    });

    private void Bar(float at, uint actionId) => clock.Add(at, () => boss?.Cast(actionId, animationLock: BarsHoldHim));

    private void SteelsbreathRelease(float at, EnemyAction release) => clock.Add(at, () => boss?.Cast(release));

    private void Swing()
    {
        if (boss is not { Targetable: true, Target: { } target } || !target.IsAlive()) return;
        if (boss.Position.FlatDistance(target.Position) <= boss.HitboxRadius + BossAutoAttacks.ReachPastHitbox) boss.Cast(AmtSwordmasterActions.Attack, target);
    }

    private IReadOnlyList<SimCharacter> TheLiving => world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    private SimEnemy? SpawnProp(uint baseId, uint nameId, Placement stands, bool targetable = false, bool isHostile = true) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: baseId, NameId: nameId, Level: Level, Targetable: targetable, EnemyList: EnemyListMode.Never, Placement: stands, IsHostile: isHostile));

    // -- Near and Far from Heaven --

    private const float GlidesAfterAJump = 1.2f, GlidesFor = 0.35f;

    private void FromHeaven(AmtHeaven heaven, float marks, float bar, float jump, float first, float second)
    {
        SimCharacter? prey = null;
        Vector3? lands = null;
        clock.Add(marks, () =>
        {
            Mark(AmtMark.First, LockonId.First);
            Mark(AmtMark.Second, LockonId.Second);
            Mark(AmtMark.Prey, LockonId.Prey);
        });
        Bar(bar, (heaven.IsNear, heaven.IsShared) switch
        {
            (true, false) => ActionId.NearAlone,
            (false, false) => ActionId.FarAlone,
            (true, true) => ActionId.NearShared,
            _ => ActionId.FarShared,
        });
        clock.Add(jump, () =>
        {
            StandStill();
            // UNVERIFIED: whom he goes at when the Prey is down.
            prey = world.Party.Living(heaven.Holder(AmtMark.Prey)) ?? Tank;
            if (prey is null) return;
            lands = prey.Position;
            boss?.Cast((heaven.IsNear, heaven.IsShared) switch
            {
                (true, false) => AmtSwordmasterActions.JumpNearAlone,
                (false, false) => AmtSwordmasterActions.JumpFarAlone,
                (true, true) => AmtSwordmasterActions.JumpNearShared,
                _ => AmtSwordmasterActions.JumpFarShared,
            }, prey);
        });
        Glide(jump + GlidesAfterAJump, () => lands, GlidesFor);
        clock.Add(first, () => GoesOffOn(AmtMark.First, heaven.IsNear ? AmtSwordmasterActions.HeavensCircle : AmtSwordmasterActions.HeavensRing));
        clock.Add(second, () => GoesOffOn(AmtMark.Second, heaven.IsNear ? AmtSwordmasterActions.HeavensRing : AmtSwordmasterActions.HeavensCircle));

        void Mark(AmtMark mark, uint lockon) => world.Party.Living(heaven.Holder(mark))?.AttachLockonVfx(lockon);

        void GoesOffOn(AmtMark mark, EnemyAction area)
        {
            if (world.Party.Living(heaven.Holder(mark)) is { } holder) boss?.CastFromHelper(area, holder);
        }
    }

    // -- Maw of the Wolf and his fangs --

    // He bites the way `toward` stands as the bar begins, and keeps to it.
    private void MawOfTheWolf(float at, PartyRole toward) => clock.Add(at, () =>
    {
        if (boss is null) return;
        var bites = (world.Party.Living(toward) ?? Tank) is { } target ? boss.Placement().Face(target.Position) : boss.Placement();
        boss.KeepFacing(null);
        boss.TurnTo(bites.Rotation);
        boss.Cast(ActionId.MawOfTheWolfBar, animationLock: BarsHoldHim);
        boss.CastFromHelper(AmtSwordmasterActions.MawOfTheWolf, at: bites);
        state.BitesToward = bites.Rotation;
    });

    private const float SwingsAhead = 0.03f;

    private void Fangs(float mark, float bar, float[] lines)
    {
        clock.Add(mark, () => boss?.AttachLockonVfx(LockonId.Fangs, world.Party.FirstLiving(TheHealerFirst)));
        Bar(bar, ActionId.FangsBar);
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) clock.Add(lines[i] - SwingsAhead, () => boss?.Cast(ActionId.FangsSwing));
            clock.Add(lines[i], () =>
            {
                if (boss is null || world.Party.FirstLiving(TheHealerFirst) is not { } target) return;
                boss.CastFromHelper(AmtSwordmasterActions.Fangs, at: boss.Placement().Face(target.Position));
            });
        }
    }

    public void Tick(float delta, float elapsed)
    {
        // With his target down he turns on the next.
        if (boss is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else boss.SetTarget(Tank, follow: false);
        }
        TheHeat();
        TheFires();
        mistakes.Tick();
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    public void OnActionResolved(ActionResolved resolved)
    {
        ShowTheSides(resolved);
        WearTheRocksDown(resolved);
    }

    public void OnTetherEnded(TetherEnded ended)
    {
        if (ended.Tether.TetherId == TetherId.Bonds && ended.Reason != TetherEndReason.Stretched) Scream(ended.Tether.A, ended.Tether.B);
    }
}
