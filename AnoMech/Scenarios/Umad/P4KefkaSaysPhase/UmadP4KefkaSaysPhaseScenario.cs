using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P4KefkaSays;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P4KefkaSaysPhase;

// Dancing Mad P4, Kefka with Neo Exdeath and Chaos called back, from his appearing to his leaving. Its mechanics play in
// UmadP4KefkaSaysScenario on this one's Kefka, and the phase runs on the fight's clock.
public sealed class UmadP4KefkaSaysPhaseScenario : IScenario, IStartsFromAPart
{
    // He doesn't swing through his own casts.
    internal static readonly float[] SwingsAt =
    [
        2.05f, 5.08f, 13.14f, 21.20f, 24.23f, 27.26f, 35.31f, 38.35f, 41.38f, 44.41f, 52.47f, 71.86f, 77.92f, 85.98f, 94.05f,
        102.11f, 105.14f, 115.21f, 118.24f, 121.27f, 124.30f,
    ];

    // Where the mechanics' own clock starts.
    public const float MechanicsAt = 3.75f;

    // Each cast's bar, and when what it announces lands.
    public static readonly float[] MysteryMagicAt = [14.77f, 29.69f, 44.83f];
    public const float MagicLandsAfter = 5.0f;
    public static readonly float[] GrandCrossesAt = [15.12f, 30.05f, 45.01f];
    public static readonly float[] DebuffsAt = [24.11f, 39.03f, 55.42f];
    public static readonly float[] ChaosCastsAt = [20.26f, 35.18f];
    public const float FloodAt = 61.14f;
    public const float FloodLands = 66.65f;
    public static readonly float[] ElementsAt = [75.12f, 100.23f];
    public static readonly float[] BombsAt = [75.11f, 100.11f];
    public const float ThunderAt = 78.20f;
    public static readonly float[] ShrieksAt = [84.24f, 108.14f];
    public const float FlamesPlanted = 91.11f;
    public const float BlizzardAt = 96.16f;
    public const float SprayPlanted = 113.82f;
    public const float ReleaseAt = 107.38f;
    public const float ReleaseLands = 119.38f;
    private const float PlantLandsAfter = 5f;
    public const float FlamesLand = FlamesPlanted + PlantLandsAfter;
    public const float SprayLands = SprayPlanted + PlantLandsAfter;

    private const float RestsAt = 52.9f;
    private const float RisenAt = 70.9f;
    private const float SecondPoofAt = 125.73f;
    private const float LastUpsurgeAt = 127.15f;
    private const float LeavesAt = 132.15f;
    private const float EndsAt = 134.3f;

    public string Name => "Kefka Says";
    public IPhase Phase => UmadZone.P4;

    public float BgmSecondsAtStart
        => UmadP4KefkaSaysPhaseParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, UmadP4KefkaSaysPhaseParts.All));

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;

    private readonly UmadP4KefkaSaysPhaseSettingsWindow settingsWindow = new();
    private readonly IReadOnlyList<IScenarioAi> strats = [new UmadP4KefkaSaysPhaseLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private readonly UmadP4KefkaSaysScenario mechanics = new();
    private SimWorld world = null!;
    private UmadP4KefkaSaysPhaseState state = null!;
    private IScenarioAi<UmadP4KefkaSaysPhaseState>? strat;
    private UmadBoss kefka = null!;

    internal UmadP4KefkaSaysPhaseState? State => state;

    public void RunInstanceEvents(SimWorld instanceWorld) => mechanics.RunInstanceEvents(instanceWorld);

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UmadP4KefkaSaysPhaseState(world, settingsWindow.Overrides);
        var clock = new PhaseClock(world.Events, state.StartsAt);

        kefka = new UmadBoss(world, world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Kefka, NameId: BNpcNameId.Kefka, Level: 100, Targetable: true, EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.KefkaP4, Placement: new Placement(Vector3.Zero, 3.14f))),
            PartyRole.MainTank);
        state.Kefka = kefka.Enemy;
        if (state.StartsWith == UmadP4KefkaSaysPhasePart.Pull)
            world.Events.Add(0f, () => new FightSoFar(world, new PhaseBefore(BNpcBaseId.KefkaP3), new PhaseBefore(BNpcBaseId.GodKefka),
                new PhaseBefore(BNpcBaseId.ChaosP3, BNpcBaseId.Exdeath)).Show([kefka.Enemy]));

        strat = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<UmadP4KefkaSaysPhaseState>)AiStrats[idx] : null;
        strat?.Run(state, world);

        foreach (var at in SwingsAt) clock.Add(at, () => kefka.Swing(UmadActions.AutoAttack));
        clock.Add(RestsAt, () => kefka.Stance = UmadBossStance.Fixed);
        clock.Add(RisenAt, () => kefka.Stance = UmadBossStance.Stands);
        mechanics.Play(world, state.Rolls, null, kefka, state.StartsAt - MechanicsAt);

        clock.Add(SecondPoofAt, () => kefka.Enemy?.Cast(ActionId.KefkaPoof, animationLock: 1.1f));
        clock.Add(LastUpsurgeAt, () => kefka.Enemy?.Cast(UmadActions.UltimaUpsurge));
        // UNVERIFIED: how he leaves for the last phase.
        clock.Add(LeavesAt, () => kefka.Enemy?.SetTargetable(false));
        clock.Add(EndsAt, () => { });
    }

    public void Tick(float delta, float elapsed)
    {
        strat?.Tick(state, world, delta);
        kefka.Tick();
    }

    public void OnActionResolved(ActionResolved resolved) => mechanics.OnActionResolved(resolved);

    public void OnStatusLost(StatusLost lost) => mechanics.OnStatusLost(lost);
}
