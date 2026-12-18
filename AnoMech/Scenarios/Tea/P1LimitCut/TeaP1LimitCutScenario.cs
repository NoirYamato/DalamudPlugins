using System.Collections.Generic;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Scenarios.Tea.P1LimitCut;

// The intermission after Living Liquid on its own (TeaP1LimitCut), from 8 s before the first Hawk Blaster, with the
// party in the middle and no boss up, until J Kick. Off the menu: P1 Living Liquid plays it after the Liquid falls, and
// from its Start from. Its tests hold the intermission's rules.
public sealed class TeaP1LimitCutScenario : IScenario
{
    public string Name => "Limit Cut";
    public IPhase Phase => TeaZone.P1;
    public float BgmSecondsAtStart => P1Duration.LimitCutIntoTheTrack;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TeaP1LimitCutSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP1LimitCutLpduAi()];

    private TeaPresses? presses;
    private TeaP1LimitCut? limitCut;

    internal int BusyHelperPeak => limitCut?.BusyHelperPeak ?? 0;

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = new TeaP1LimitCutState(world.Rng, world.Party, settingsWindow.Overrides);
        presses?.Dispose();
        presses = new TeaPresses(world);
        limitCut = new TeaP1LimitCut(world, state, presses);
        DiagnosticLog.Info($"[TeaP1LimitCut] Roll: {limitCut.Roll}.");
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP1LimitCutState>)AiStrats[idx]).Run(state, world);
        limitCut.SpawnActors();
        limitCut.Play(0f);
    }
}
