using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Lala.AaiLalaConstants;

namespace AnoMech.Scenarios.Aai.Lala;

// The whole of Lala on the fight's clock, from the pull to her last Inferno Theorem before the enrage.
public sealed partial class AaiLalaScenario : IScenario, IStartsFromAPart
{
    public string Name => "Lala";
    public IPhase Phase => AaiZone.Lala;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AaiLalaParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AaiLalaSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AaiLalaPartyFinderEuAi(), new AaiLalaPartyFinderNaAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];

    private const float RunsAt = 8f;
    private const float BarsHoldHer = 1.1f;

    private static readonly Placement WaitsForThePull = new(new Vector3(0f, 0f, -8f), Geometry.South);
    private static readonly Placement InTheMiddle = new(Vector3.Zero, Geometry.North);

    private static readonly float[] Swings =
    [
        3.67f, 11.73f, 29.33f, 64.28f, 67.31f, 75.39f, 78.42f, 86.45f, 103.62f, 106.64f, 115.70f, 123.77f, 126.77f, 129.78f,
        176.22f, 179.28f, 187.32f, 190.36f, 198.41f, 204.48f, 210.48f, 213.51f, 216.55f, 224.61f, 232.72f, 235.72f, 238.75f, 241.77f,
        249.86f, 257.90f, 260.95f, 263.98f, 299.43f, 302.46f, 310.52f, 318.56f,
    ];

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AaiLalaState state = null!;
    private Mistakes mistakes = null!;
    private SimEnemy? lala;
    private bool follows;

    internal AaiLalaState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AaiLalaState(world.Rng.Fork("aai-lala"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AaiLalaActions.DamageDownLasts);

        lala = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Lala, NameId: BNpcNameId.Lala, Level: Level, Targetable: true,
            Placement: state.StartsWith == AaiLalaPart.Pull ? WaitsForThePull : InTheMiddle));
        state.Lala = lala;
        if (selectedAi is { } strat) ((IScenarioAi<AaiLalaState>)AiStrats[strat]).Run(state, world);

        world.Events.Add(0f, TurnToTheTank);
        clock.Since(1.1f, Follow);
        foreach (var swing in Swings) clock.Add(swing, Swing);

        InfernoTheorem(5.80f);
        // UNVERIFIED: when it shows.
        clock.Since(11.2f, () => world.Map.AddEffect(MapEffect.Appears, MapEffect.Edge));
        ToTheMiddle(12.93f);
        AngularAddition(state.Blights[0], bar: 15.13f, counts: 18.93f, arrow: 20.17f, goes: 26.87f);
        ArcaneBlight(state.Blights[0], bar: 20.25f);
        clock.Since(29.4f, TurnToTheTank);

        ToTheMiddle(29.46f);
        Bar(31.64f, ActionId.Analysis);
        GiveUnseens(state.FirstAnalysis, at: 35.58f);
        Bar(36.78f, ActionId.ArcaneArray);
        Pulses(state.FirstAnalysis.Array, bar: 40.58f);
        Orbs(state.FirstAnalysis, bar: 40.58f);
        GiveSigns(state.FirstAnalysis, counts: 45.66f, arrows: 50.53f);
        AngularAddition(state.Blights[1], bar: 41.93f, counts: 45.71f, arrow: 46.96f, goes: 53.6f);
        ArcaneBlight(state.Blights[1], bar: 47.05f);
        TargetedLight(state.FirstAnalysis, tethers: 56.12f, bar: 56.21f, turns: 61.38f, goes: 62.75f);
        clock.Since(64.5f, TurnToTheTank);
        StrategicStrike(67.39f);

        PlanarTactics(bar: 80.58f, statuses: 86.49f, mines: 87.65f, arrows: 92.47f, march: 102.48f, markers: 103.46f, stacks: 108.56f);
        clock.Since(103.5f, Follow);
        InfernoTheorem(107.90f);
        StrategicStrike(118.06f);

        ToTheMiddle(131.29f);
        SpatialTactics(bar: 133.58f, statuses: 139.55f, array: 140.70f, pulses: 144.49f);
        AngularAddition(state.Blights[2], bar: 154.87f, counts: 158.7f, arrow: 159.91f, goes: 166.6f);
        ArcaneBlight(state.Blights[2], bar: 160.00f);
        InfernoTheorem(169.14f);
        clock.Since(175.5f, TurnToTheTank);
        InfernoTheorem(180.30f);

        SymmetricSurge(bar: 192.49f, vectors: 198.43f, figure: 199.62f, plot: 204.76f);
        clock.Since(210.0f, Follow);
        PowerfulLight(markers: 216.84f, bar: 216.93f, hit: 222.71f);
        Theorems(bar: 226.06f, markers: 230.39f, circles: 231.68f, stacks: 235.47f);
        clock.Add(TheBlueTilesGoAt, ClearTheBlueTiles);
        StrategicStrike(244.20f);
        InfernoTheorem(252.34f);

        ToTheMiddle(264.54f);
        Bar(266.87f, ActionId.Analysis);
        GiveUnseens(state.SecondAnalysis, at: 270.80f);
        Bar(272.00f, ActionId.ArcaneArray);
        Pulses(state.SecondAnalysis.Array, bar: 275.79f);
        Orbs(state.SecondAnalysis, bar: 275.79f);
        GiveSigns(state.SecondAnalysis, counts: 280.86f, arrows: 285.76f);
        AngularAddition(state.Blights[3], bar: 277.0f, counts: 280.9f, arrow: 282.17f, goes: 288.85f);
        ArcaneBlight(state.Blights[3], bar: 282.25f);
        TargetedLight(state.SecondAnalysis, tethers: 291.30f, bar: 291.39f, turns: 296.55f, goes: 297.9f);
        clock.Since(299.0f, Follow);
        StrategicStrike(302.56f);
        InfernoTheorem(312.73f);
    }

    // -- Herself --

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private IReadOnlyList<SimCharacter> TheLiving => world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    private void Follow()
    {
        follows = true;
        lala?.SetTarget(Tank, follow: true, RunsAt);
        lala?.KeepFacing(Tank);
    }

    // Keeps her target and her facing, and stops walking after it.
    private void StandStill()
    {
        follows = false;
        lala?.SetTarget(Tank, follow: false);
        lala?.Follow(null);
        lala?.StopMoving();
        lala?.KeepFacing(null);
    }

    private void TurnToTheTank()
    {
        StandStill();
        lala?.KeepFacing(Tank);
    }

    private const float StandsBeforeTheDash = 0.4f, DashesFor = 0.55f, TurnsNorthAfter = 2.1f;

    // She gets there facing the way she ran.
    private void ToTheMiddle(float at)
    {
        clock.Add(at, () =>
        {
            StandStill();
            lala?.Cast(ActionId.ToTheMiddle, InTheMiddle.Position, animationLock: StandsBeforeTheDash);
            lala?.MoveTo(InTheMiddle.Position, lala.Position.FlatDistance(InTheMiddle.Position) / DashesFor);
        });
        clock.Add(at + TurnsNorthAfter, () => lala?.SetPosition(InTheMiddle));
    }

    private void Bar(float at, uint actionId) => clock.Add(at, () => lala?.Cast(actionId, animationLock: BarsHoldHer));

    private void Swing()
    {
        if (lala is not { Target: { } target } || !target.IsAlive()) return;
        if (lala.Position.FlatDistance(target.Position) <= lala.HitboxRadius + BossAutoAttacks.ReachPastHitbox) lala.Cast(AaiLalaActions.Attack, target);
    }

    private void InfernoTheorem(float bar) => clock.Add(bar, () => lala?.Cast(AaiLalaActions.InfernoTheorem));

    private void StrategicStrike(float bar) => clock.Add(bar, () =>
    {
        lala?.Cast(AaiLalaActions.StrategicStrike, Tank);
        Tank?.AttachLockonVfx(LockonId.Buster);
    });

    // -- The turning signs and Arcane Blight --

    // Her status says how many quarters, and the arrow that comes with Arcane Blight's bar which way.
    private void AngularAddition(AaiLalaBlight blight, float bar, float counts, float arrow, float goes)
    {
        var turns = blight.Sign.IsFive ? StatusId.HersTimesFive : StatusId.HersTimesThree;
        Bar(bar, blight.Sign.IsFive ? ActionId.AngularAdditionFive : ActionId.AngularAdditionThree);
        clock.Add(counts, () => lala?.AddStatus(turns));
        clock.Add(arrow, () => lala?.AttachLockonVfx(blight.Sign.Arrow == AaiLalaTurn.Clockwise ? LockonId.SheTurnsClockwise : LockonId.SheTurnsCounterClockwise));
        clock.Add(goes, () => lala?.RemoveStatus(turns));
    }

    private void ArcaneBlight(AaiLalaBlight blight, float bar) => clock.Add(bar, () =>
    {
        lala?.Cast(BarThatOpens(blight.Opens), animationLock: BarsHoldHer);
        lala?.CastFromHelper(AaiLalaActions.ArcaneBlight, at: lala.Placement().AddToRotation(blight.Leaves.FromTheFacing() + MathF.PI));
    });

    private static uint BarThatOpens(AaiLalaSide side) => side switch
    {
        AaiLalaSide.Front => ActionId.BlightFromInFront,
        AaiLalaSide.Right => ActionId.BlightFromTheRight,
        AaiLalaSide.Back => ActionId.BlightFromBehind,
        _ => ActionId.BlightFromTheLeft,
    };

    private static ushort StatusOf(AaiLalaSign sign) => sign.IsFive ? StatusId.TimesFive : StatusId.TimesThree;

    private static void ShowItsArrow(SimCharacter member, AaiLalaSign sign) =>
        member.AttachLockonVfx(sign.Arrow == AaiLalaTurn.Clockwise ? LockonId.TurnsClockwise : LockonId.TurnsCounterClockwise);

    private void Mark(IEnumerable<SimCharacter?> members, uint lockonId)
    {
        foreach (var member in members) member?.AttachLockonVfx(lockonId);
    }

    // -- Analysis --

    private void EachLiving<T>(IReadOnlyDictionary<PartyRole, T> held, Action<SimCharacter, T> action)
    {
        foreach (var (role, what) in held)
            if (world.Party.Living(role) is { } member) action(member, what);
    }

    private void GiveUnseens(AaiLalaAnalysis analysis, float at) =>
        clock.Add(at, () => EachLiving(analysis.Unseens, (member, unseen) => member.HideTheSide(unseen.Side)));

    private void GiveSigns(AaiLalaAnalysis analysis, float counts, float arrows)
    {
        clock.Add(counts, () => EachLiving(analysis.Unseens, (member, unseen) => member.AddStatus(StatusOf(unseen.Sign))));
        clock.Add(arrows, () => EachLiving(analysis.Unseens, (member, unseen) => ShowItsArrow(member, unseen.Sign)));
    }

    // UNVERIFIED: that the tethers end as it goes off.
    private void TargetedLight(AaiLalaAnalysis analysis, float tethers, float bar, float turns, float goes)
    {
        clock.Add(tethers, () =>
        {
            foreach (var member in TheLiving) world.Tether(member, lala, TetherId.TargetedLight, turns - tethers);
        });
        clock.Add(bar, () =>
        {
            lala?.Cast(ActionId.TargetedLightBar, animationLock: BarsHoldHer);
            foreach (var member in TheLiving) lala?.CastFromHelper(AaiLalaActions.TargetedLight, member, at: InTheMiddle);
        });
        clock.Add(turns, () => EachLiving(analysis.Unseens, (member, unseen) =>
        {
            member.RemoveStatus(unseen.Side.Unseen());
            member.RemoveStatus(StatusOf(unseen.Sign));
            member.HideTheSide(unseen.Turned);
        }));
        clock.Add(goes, () => EachLiving(analysis.Unseens, (member, unseen) => member.RemoveStatus(unseen.Turned.Unseen())));
    }

    private const float MarksComeAfter = 0.58f;

    // Over each player, whether it took it on the side that is Unseen.
    private void MarkHowItWasTaken(ActionResolved resolved)
    {
        if (resolved.Action != AaiLalaActions.Radiance && resolved.Action != AaiLalaActions.TargetedLight) return;
        foreach (var hit in resolved.Hits)
        {
            var mark = AaiLalaSides.HidesFrom(hit, resolved.Caster.Position) ? LockonId.TookItOnTheUnseenSide : LockonId.TookItOnAnother;
            world.Events.Add(resolved.ReleaseDelay + MarksComeAfter, () =>
            {
                if (hit.IsAlive()) hit.AttachLockonVfx(mark);
            });
        }
    }

    private void Orbs(AaiLalaAnalysis analysis, float bar)
    {
        foreach (var (tile, beat) in new[] { (analysis.FirstOrb, AaiLalaAnalysis.FirstOrbsBeat), (analysis.LastOrb, analysis.LastOrbsBeat) })
            GoesOffWithItsTile(BNpcBaseId.ArcaneGlobe, BNpcNameId.ArcaneGlobe, tile, bar, PulseAt(bar, beat), AaiLalaActions.Radiance);
    }

    // -- The runs of pulses --

    private const float FromTheBarToTheSecondPulse = 6.17f, BetweenPulses = 1.204f, AnOrbGoesOffAfterItsPulse = 0.17f;
    // 4.6 s before the first pulses go off. UNVERIFIED: that the orbs and cubes come with the arrows, and how long after they go off
    // all of them leave.
    private const float PropsShowAfterTheBar = 0.4f, PropsLeaveAfter = 1.5f;

    // The first pulses come out of the bar itself.
    internal static float PulseAt(float bar, int beat) => bar + FromTheBarToTheSecondPulse + BetweenPulses * (beat - 1);

    private void Pulses(AaiLalaRuns runs, float bar, bool leavesThemBlue = false)
    {
        var arrows = new List<SimEventObject?>();
        clock.Add(bar + PropsShowAfterTheBar, () => arrows.AddRange(runs.Arrows.Select(arrow => world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = arrow.Bright ? EObjId.BrightArrow : EObjId.DimArrow,
            Placement = arrow.Stands.Placement with { Rotation = arrow.Points },
        }))));
        clock.Add(bar, () => Pulse(runs.At(0), AaiLalaActions.FirstPulse));
        for (var beat = 1; beat < runs.Beats; beat++)
        {
            var tiles = runs.At(beat);
            clock.Add(PulseAt(bar, beat), () => Pulse(tiles, AaiLalaActions.NextPulse));
        }
        if (leavesThemBlue)
            for (var beat = 0; beat < runs.Beats; beat++)
            {
                var tiles = runs.At(beat);
                clock.Add(PulseAt(bar, beat), () => TurnBlue(tiles));
            }
        clock.Add(PulseAt(bar, runs.Beats - 1) + PropsLeaveAfter, () => arrows.ForEach(arrow => arrow?.FadeAway()));
    }

    private void Pulse(IEnumerable<AaiLalaTile> tiles, EnemyAction pulse)
    {
        foreach (var tile in tiles) lala?.CastFromHelper(pulse, at: tile.Placement);
    }

    private void GoesOffWithItsTile(uint baseId, uint nameId, AaiLalaTile tile, float bar, float pulse, EnemyAction action)
    {
        SimEnemy? prop = null;
        clock.Add(bar + PropsShowAfterTheBar, () => prop = SpawnProp(baseId, nameId, tile.Placement));
        clock.Add(pulse + AnOrbGoesOffAfterItsPulse, () => prop?.Cast(action));
        clock.Add(pulse + AnOrbGoesOffAfterItsPulse + PropsLeaveAfter, () => prop?.FadeOut());
    }

    private SimEnemy? SpawnProp(uint baseId, uint nameId, Placement stands) => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: baseId, NameId: nameId,
        Level: Level, EnemyList: EnemyListMode.Never, Placement: stands));

    public void Tick(float delta, float elapsed)
    {
        // With her target down she turns on the next.
        if (lala is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else lala.SetTarget(Tank, follow: false);
        }
        SetOffMines();
        BurnOnTheBlueTiles();
        mistakes.Tick();
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        TakeAStack(resolved);
        MarkHowItWasTaken(resolved);
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    public void OnStatusLost(StatusLost lost) => PunishAStackLeft(lost);
}
