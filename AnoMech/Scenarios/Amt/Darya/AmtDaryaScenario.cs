using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;

namespace AnoMech.Scenarios.Amt.Darya;

// The whole of Darya on the fight's clock, from the pull to her last Piercing Plunge before the enrage.
public sealed partial class AmtDaryaScenario : IScenario, IStartsFromAPart
{
    public string Name => "Darya the Sea-maid";
    public IPhase Phase => AmtZone.Darya;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AmtDaryaParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AmtDaryaSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AmtDaryaPartyFinderAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];

    private const float SetsOffAfterThePull = 1.05f, RunsAt = 7f;
    private const float BarsHoldHer = 1.1f;
    private const float TheWaterRisesAt = 13.8f, TheEdgeKillsFrom = 16.6f;

    private static readonly Placement WaitsForThePull = new(Vector3.Zero, Geometry.South);
    private static readonly Placement InTheMiddle = new(Vector3.Zero, Geometry.North);

    private static readonly float[] Swings =
    [
        0.74f, 3.76f, 6.79f, 14.86f, 17.89f, 63.16f, 66.19f, 73.23f, 91.96f, 97.33f, 100.35f, 121.85f, 124.88f, 127.92f, 135.97f, 139.00f,
        146.04f, 149.06f, 156.36f, 159.38f, 162.41f, 175.70f, 178.74f, 189.64f, 217.55f, 220.57f, 236.72f, 239.75f, 245.76f, 248.79f, 255.82f,
        258.85f, 261.88f, 273.78f, 276.81f, 291.19f, 294.22f, 299.25f, 302.27f, 308.38f, 311.42f, 314.46f,
    ];

    private enum Looks { North, AtTheTank, AsSheDid }

    // Once she is in the middle, but for the wall she turns to at Swimming in the Air. She turns north for a mechanic, whoever has her,
    // and back to the tank with a swing.
    private static readonly (float From, Looks Way)[] SheLooks =
    [
        (22.31f, Looks.North), (63.16f, Looks.AtTheTank), (92.0f, Looks.AtTheTank), (101.0f, Looks.North), (121.85f, Looks.AtTheTank), (150.29f, Looks.AsSheDid),
        (164.0f, Looks.North), (175.70f, Looks.AtTheTank), (182.3f, Looks.North), (189.64f, Looks.AtTheTank), (195.7f, Looks.North), (217.55f, Looks.AtTheTank),
        (263.1f, Looks.North), (273.78f, Looks.AtTheTank), (285.12f, Looks.AsSheDid), (291.19f, Looks.AtTheTank),
    ];

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AmtDaryaState state = null!;
    private Mistakes mistakes = null!;
    private SimEnemy? darya;
    private bool follows, turnsWithTheTank;

    internal AmtDaryaState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AmtDaryaState(world.Rng.Fork("amt-darya"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AmtDaryaActions.DamageDownLasts);

        var isAtThePull = state.StartsWith == AmtDaryaPart.Pull;
        darya = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Darya, NameId: BNpcNameId.Darya, Level: Level, Targetable: true,
            Placement: isAtThePull ? WaitsForThePull : InTheMiddle));
        state.Darya = darya;
        if (selectedAi is { } strat) ((IScenarioAi<AmtDaryaState>)AiStrats[strat]).Run(state, world);

        if (!isAtThePull) world.Events.Add(0f, () => Look(SheLooks.Last(one => one.From <= state.StartsAt).Way));
        clock.Add(0f, () => darya?.SetTarget(Tank, follow: false));
        clock.Add(SetsOffAfterThePull, Follow);
        foreach (var (from, way) in SheLooks) clock.Add(from, () => Look(way));
        foreach (var swing in Swings) clock.Add(swing, Swing);

        PiercingPlunge(7.90f);
        world.LightsTheFloor(clock, EObjId.WaterPastTheEdge, TheWaterRisesAt);
        clock.Since(TheEdgeKillsFrom, () => world.EnforceArenaBoundary(AmtZone.DaryasRoom.Arena));
        ToTheMiddle(20.11f);

        FamiliarCall(state.FirstCall, bar: 23.32f, shows: 26.3f, hits: [43.57f, 46.70f, 49.78f, 52.92f]);
        EchoedSerenade(state.FirstCall, bar: 31.48f);
        Hydrobullets(bar: 42.62f, marks: 43.78f);
        Hydrobullets(bar: 48.95f, marks: 50.12f);
        SurgingCurrent(state.FirstCones.Facing(), bar: 52.07f);

        AlluringOrder(state.FirstOrder, bar: 67.31f, statuses: 72.45f, marchesAfter: 18f, marksLast: 22f, tidalspout: 94.45f);
        SwimmingInTheAir(looks: 75.6f, bar: 76.68f, puddles: 80.7f, hydrofall: 93.31f);

        CeaselessCurrent(bar: 101.61f, first: 108.77f, next: [115.88f, 117.93f, 119.97f, 122.04f]);
        SurgingCurrent(state.WallsCones.Facing(), bar: 111.80f, last: AmtDaryaActions.SurgingCurrentAfterACross);
        CrossCurrent(marks: 111.80f, hit: 117.89f);
        PiercingPlunge(128.94f);

        AlluringOrder(state.SecondOrder, bar: 141.16f, statuses: 146.18f, marchesAfter: 20f, marksLast: 24f, tidalspout: 170.33f);
        SunkenTreasure(bar: 150.29f, shows: 153.3f, rings: RingsAt(12f), first: [BubbleAt(state.CrackedBubble)], last: [-BubbleAt(state.CrackedBubble)],
            bursts: 170.46f, lastBursts: 176.98f);
        SurgingCurrent(state.TreasuresCones.Facing(), bar: 164.60f);

        AquaSpear(bar: 182.97f, marks: 186.71f, hit: 192.82f);
        FamiliarCall(state.SecondCall, bar: 197.31f, shows: 200.3f, hits: [217.57f, 220.65f, 223.77f, 226.86f]);
        EchoedSerenade(state.SecondCall, bar: 205.47f);
        AquaBall(bar: 223.65f, drops: [226.68f, 228.68f, 230.70f]);
        CrossCurrent(marks: 226.68f, hit: 232.75f);

        if (state.StartsWith == AmtDaryaPart.EchoedReprise) ShowTheOrder(state.SecondCall, from: 236.1f, every: 1f);
        FamiliarCall(state.ThirdCall, bar: 240.78f, shows: 243.8f, hits: [257.55f, 260.65f, 263.73f, 266.86f]);
        Bar(249.94f, ActionId.EchoedReprise);
        SurgingCurrent(state.LastCones.Facing(), bar: 263.71f);

        SeaShackles(bar: 277.95f, ties: 283.1f, judges: 286.2f, hurts: 286.31f, until: 311.1f, hydrobullet: 305.13f);
        SunkenTreasure(bar: 285.12f, shows: 288.1f, rings: RingsAt(16f), first: BubblesOnThatSide(state.FirstBubbles, 1f), last: BubblesOnThatSide(state.FirstBubbles, -1f),
            bursts: 305.26f, lastBursts: 311.76f);
        AquaBall(bar: 296.32f, drops: [299.34f, 301.34f, 303.35f]);
        PiercingPlunge(316.52f);
    }

    // -- Herself --

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private IReadOnlyList<SimCharacter> TheLiving => world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    private void Follow()
    {
        follows = turnsWithTheTank = true;
        darya?.SetTarget(Tank, follow: true, RunsAt);
        darya?.KeepFacing(Tank);
    }

    // Keeps her target, and stops walking after it and turning to it.
    private void StandStill()
    {
        follows = turnsWithTheTank = false;
        darya?.SetTarget(Tank, follow: false);
        darya?.Follow(null);
        darya?.StopMoving();
        darya?.KeepFacing(null);
    }

    private void Look(Looks way)
    {
        StandStill();
        if (way == Looks.North) darya?.TurnTo(Geometry.North);
        if (way != Looks.AtTheTank) return;
        turnsWithTheTank = true;
        darya?.KeepFacing(Tank);
    }

    private const float StandsBeforeTheDash = 0.42f, DashesFor = 0.35f;

    // She gets there facing the way she went.
    private void ToTheMiddle(float at) => clock.Add(at, () =>
    {
        StandStill();
        darya?.Cast(ActionId.ToTheMiddle, InTheMiddle.Position, animationLock: StandsBeforeTheDash);
        if (darya is { } her && her.Position.FlatDistance(InTheMiddle.Position) is > 0.05f and var far) her.MoveTo(InTheMiddle.Position, far / DashesFor);
    });

    private void Bar(float at, uint actionId) => clock.Add(at, () => darya?.Cast(actionId, animationLock: BarsHoldHer));

    // However far off its target is.
    private void Swing()
    {
        if (darya is { Target: { } target } && target.IsAlive()) darya.Cast(AmtDaryaActions.Attack, target);
    }

    private void PiercingPlunge(float bar) => clock.Add(bar, () => darya?.Cast(AmtDaryaActions.PiercingPlunge));

    private void FromHelper(EnemyAction action, Placement at) => darya?.CastFromHelper(action, at: at);

    private void AtEachLiving(EnemyAction action)
    {
        foreach (var member in TheLiving) darya?.CastFromHelper(action, member);
    }

    private void MarkEachLiving(uint lockonId)
    {
        foreach (var member in TheLiving) member.AttachLockonVfx(lockonId);
    }

    public void Tick(float delta, float elapsed)
    {
        // With her target down she goes on to the next.
        if (darya is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else darya.SetTarget(Tank, follow: false);
            if (turnsWithTheTank) darya.KeepFacing(Tank);
        }
        KillOnTheDeadlyTiles();
        mistakes.Tick();
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);
}
