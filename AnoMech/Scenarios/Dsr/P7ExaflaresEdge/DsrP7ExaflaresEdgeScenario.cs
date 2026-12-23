using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

// DSR P7's first Exaflare's Edge: three exaflares erupt where they start, Flames or Ice of Ascalon
// goes off around Thordan, then the exaflares roll out across the arena. Trinity's autos are left out.
public sealed class DsrP7ExaflaresEdgeScenario : IScenario
{
    public string Name => "Exaflare's Edge";
    public IPhase Phase => DsrZone.P7;
    public bool SupportsSolo => true;

    public const float BarAt = 2f;

    private readonly IReadOnlyList<IScenarioAi<DsrP7ExaflaresEdgeState>> strats = [new DsrP7ExaflaresEdgeLpduAi(), new DsrP7ExaflaresEdgeAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP7ExaflaresEdgeSettingsWindow settingsWindow = new();

    private SimWorld world = null!;
    private DsrP7ExaflaresEdgeState state = null!;
    private SimEnemy? thordan;
    private IScenarioAi<DsrP7ExaflaresEdgeState>? ai;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP7ExaflaresEdgeState(world.Rng, settingsWindow.Overrides);
        ai = selectedAi is { } idx && idx < strats.Count ? strats[idx] : null;
        ai?.Run(state, world);

        world.Events.Add(0.00f, SpawnThordan);
        world.Events.Add(1.93f, () => thordan?.BattleTalk(BattleTalkId.ExaflaresEdge, 4000));
        world.Events.Add(BarAt, () => DsrP7ExaflaresEdgePlay.Play(world, thordan, state));
    }

    public void Tick(float delta, float elapsed) => ai?.Tick(state, world, delta);

    private void SpawnThordan()
    {
        thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.DragonKingThordan,
            NameId: BNpcNameId.DragonKingThordan,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, DsrP7ExaflaresEdgeState.RotationOf(DsrP7ExaflaresEdgeState.ThordanFacing)),
            LayoutId: LayoutId.DragonKingThordan));
    }
}
