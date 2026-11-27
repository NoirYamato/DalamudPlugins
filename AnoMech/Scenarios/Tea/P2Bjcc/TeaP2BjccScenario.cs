using System;
using System.Collections.Generic;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

// The phase's fight from J Kick to both bosses' fall, which the timeline brings: no health is played, so Photon is
// harmless and the kill comes on the clock. It plays in parts (TeaP2BjccParts), each on its own clock from its start,
// so a run can start from any part built. A mistake kills by the fight's own rule, with the reason.
//
// Neither boss's auto-attacks are played.
//
// The scenario reads the strat's plan (TeaP2BjccPlan), its only read of the strat, for the start's chat lines naming
// the human's duties. What a later start finds in place, the party's and both bosses' spots among it, the strat's own
// Run puts there through the piece.
public sealed class TeaP2BjccScenario : IScenario
{
    public string Name => "Brute Justice and Cruise Chaser";
    public IPhase Phase => TeaZone.P2;
    public float BgmSecondsAtStart => MathF.Max(0f, TeaP2BjccParts.FightClock(TeaP2BjccParts.From(settingsWindow.Overrides).First));

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TeaP2BjccSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP2BjccLpduAi()];

    private SimWorld world = null!;
    private TeaP2BjccState state = null!;
    private TeaP2BruteJusticeAndCruiseChaser fight = null!;
    private TeaP1Presses? presses;

    internal TeaP2BjccState? State => state;
    internal TeaP2BruteJusticeAndCruiseChaser? Fight => fight;
    internal TeaP1Presses? Presses => presses;

    private static readonly PartyRole[] Tanks = [PartyRole.MainTank, PartyRole.OffTank];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        presses?.Dispose();
        presses = new TeaP1Presses(world);
        fight = new TeaP2BruteJusticeAndCruiseChaser(world, presses);
        state = new TeaP2BjccState(world.Rng, world.Party, settingsWindow.Overrides) { Fight = fight };
        var parts = state.Parts;
        DiagnosticLog.Info($"[TeaP2Bjcc] Parts {parts.First} to {parts.Last}.");

        // Before the strat's Run, which stands them where a later start has them.
        fight.Spawn(P2Geometry.BruteJusticeAtJKick, P2Geometry.CruiseChaserAtJKick);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP2BjccState>)AiStrats[idx]).Run(state, world);

        foreach (var duties in state.Plan.ChatLines(parts.Plays)) world.Events.Add(0f, () => world.Announce(duties));
        // A start after J Kick finds the arena as J Kick left it, over the zone's own, and each boss on the tank it took
        // as both turned targetable.
        if (parts.First != Chakrams)
        {
            world.Map.AddEffect(P2MapEffect.JKick, P2MapEffect.JKickSlot);
            world.Events.Add(0.5f, fight.TakeTargets);
        }
        if (parts.Plays(SuperJump)) SuperJumpIntoTheKill(parts.Start(SuperJump));
    }

    public void Tick(float delta, float elapsed) => fight?.Tick();

    // From the fight's clock at P2Duration.SuperJumpPartStartsAt. UNVERIFIED, every time here: the part was never seen.
    private void SuperJumpIntoTheKill(float start)
    {
        fight.Photon(start + 2.0f, Tanks);
        fight.DoubleRocketPunch(start + 9.0f);
        fight.SuperJump(start + 16.0f);
        fight.ApocalypticRay(start + 22.6f);
        fight.BothFall(start + 28.3f);
    }
}
