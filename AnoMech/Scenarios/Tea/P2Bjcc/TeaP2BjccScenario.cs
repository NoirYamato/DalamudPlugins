using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

// The phase's fight from J Kick to both bosses' fall, which the timeline brings: no health is played, so Photon is
// harmless and the kill comes on the clock. It plays in parts (TeaP2BjccParts), each on its own clock from its start: a
// player's run plays them all, and a headless run can start at a later one. A mistake kills by the fight's own rule,
// with the reason.
//
// Neither boss's auto-attacks are played.
//
// The scenario reads the strat's plan (TeaP2BjccPlan), its only read of the strat, for each part's chat lines naming
// the human's duties. What a later start finds in place, the party's and both bosses' spots among it, the strat's own
// Run puts there through the piece. One strat instance plays every run, ticked with the scenario.
public sealed class TeaP2BjccScenario : IScenario
{
    public string Name => "BJCC";
    public IPhase Phase => TeaZone.P2;
    public float BgmSecondsAtStart => MathF.Max(0f, TeaP2BjccParts.FightClock(TeaP2BjccParts.From(settingsWindow.Overrides).First));

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TeaP2BjccSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new TeaP2BjccLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private TeaP2BjccState state = null!;
    private TeaP2BruteJusticeAndCruiseChaser fight = null!;
    private TeaPresses? presses;
    private IScenarioAi<TeaP2BjccState>? ai;

    internal TeaP2BjccState? State => state;
    internal TeaP2BruteJusticeAndCruiseChaser? Fight => fight;
    internal TeaPresses? Presses => presses;

    private static readonly PartyRole[] Tanks = [PartyRole.MainTank, PartyRole.OffTank];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        presses?.Dispose();
        presses = new TeaPresses(world);
        fight = new TeaP2BruteJusticeAndCruiseChaser(world, presses);
        state = new TeaP2BjccState(world.Rng, world.Party, settingsWindow.Overrides) { Fight = fight };
        var parts = state.Parts;
        DiagnosticLog.Info($"[TeaP2Bjcc] Parts {parts.First} to {parts.Last}; the Nisi on the {state.NisiStartOn}: "
                           + string.Join(" ", state.FirstNisi.Select(nisi => $"{nisi.Seat}={nisi.Colour}"))
                           + $", water {string.Join(">", state.FirstWater)}, lightning {string.Join(">", state.FirstLightning)}, chakrams {state.Chakrams} "
                           + $"aimed {state.ChakramAims[0][0]} and {state.ChakramAims[1][0]}, the water moves to {string.Join(">", state.FirstWaterMovesTo)}; "
                           + $"the ice on {state.IceOn}, Enumeration on {string.Join(" and ", state.EnumerationOn)}.");

        // Before the strat's Run, which stands them where a later start has them.
        fight.Spawn(P2Geometry.BruteJusticeAtJKick, P2Geometry.CruiseChaserAtJKick, unseen: parts.First == Chakrams);
        ai = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<TeaP2BjccState>)AiStrats[idx] : null;
        ai?.Run(state, world);

        foreach (var part in Enum.GetValues<TeaP2BjccPart>().Where(parts.Plays))
            foreach (var duties in state.Plan.PartsLines(part, parts.Plays))
                world.Events.Add(parts.Start(part), () => world.Announce(duties));
        // A start after J Kick finds the arena as J Kick left it, over the zone's own, and each boss on the tank it took
        // as both turned targetable.
        if (parts.First != Chakrams)
        {
            world.Map.AddEffect(P2MapEffect.JKick, P2MapEffect.JKickSlot);
            world.Events.Add(0.5f, fight.TakeTargets);
        }
        if (parts.Plays(Chakrams)) JKickIntoTheFirstWater(parts.Start(Chakrams));
        if (parts.Plays(MissileCommand)) MissileCommandIntoVerdict(parts.Start(MissileCommand));
        if (parts.Plays(Verdict)) VerdictIntoGavel(parts.Start(Verdict));
        if (parts.Plays(SuperJump)) SuperJumpIntoTheKill(parts.Start(SuperJump));
    }

    public void Tick(float delta, float elapsed)
    {
        fight?.Tick();
        ai?.Tick(state, world, delta);
    }

    // From the fight's clock at P2Duration.ChakramsPartStartsAt, 2 s before J Kick.
    private void JKickIntoTheFirstWater(float start)
    {
        fight.JKick(start + 2.0f);
        fight.BothTurnTargetable(start + 5.0f);
        fight.Whirlwind(start + 10.2f);
        fight.JudgmentNisi(start + 13.2f, state.FirstNisi);
        fight.LinkUp(start + 20.3f, state.FirstWater, state.FirstLightning, state.Chakrams, state.ChakramAims);
        world.Events.Add(start + 24.1f, () => world.Announce(state.Plan.WallSpotLine(state.Chakrams)));
        fight.EyeOfTheChakram(start + 26.2f);
        fight.OpticalSight(start + 29.3f);
        fight.HawkBlasters(start + 31.5f);
        fight.Photon(start + 35.4f, PerRole.All);
        fight.SpinCrusher(start + 45.6f);
        fight.WaterAndLightningGoOff(start + 53.2f, state.FirstWaterMovesTo);
        if (!state.Parts.Plays(MissileCommand)) fight.EndsHere(start + 55.5f);
    }

    // From the fight's clock at P2Duration.MissileCommandPartStartsAt, 2 s before Missile Command's bar. UNVERIFIED: the
    // mines that are left going off at 20.2, never seen, and the part's end at 22.9, 2.3 s before Verdict's bar.
    private void MissileCommandIntoVerdict(float start)
    {
        fight.MissileCommand(start + 2.0f);
        fight.EarthMissiles(start + 6.16f);
        fight.TheMarkers(start + 8.08f, state.IceOn, state.EnumerationOn);
        world.Events.Add(start + 8.08f, () => world.Announce(state.Plan.EnumerationLine(state.EnumerationOn)));
        fight.HiddenMinefield(start + 8.17f);
        fight.EnumerationsAndTheIceMissile(start + 13.2f);
        fight.TheSmallIceFreezes(start + 15.5f);
        fight.TheIceGrows(start + 18.0f, leavesInThisRun: state.Parts.Plays(Verdict));
        fight.TheGrownIceFreezes(start + 19.45f);
        fight.TheMinesThatAreLeftGoOff(start + 20.2f);
        if (!state.Parts.Plays(Verdict)) fight.EndsHere(start + 22.9f);
    }

    // From the fight's clock at P2Duration.VerdictPartStartsAt: from the second water and lightning to Gavel's clearing.
    // The shield's breaking, Whirlwind, the third stacks, Propeller Wind and Gavel were each seen once; the shield is
    // judged at the moment its invincibility ended there.
    private void VerdictIntoGavel(float start)
    {
        DiagnosticLog.Info($"[TeaP2Bjcc] The Verdict: {string.Join(" ", state.Verdict.Select(judged => $"{judged.Seat}={judged.Colour}"))}, "
                           + $"the second water moves to {string.Join(">", state.SecondWaterMovesTo)}, the third to {string.Join(">", state.ThirdWaterMovesTo)}.");
        fight.Verdict(start + 2.3f, state.Verdict);
        fight.WaterAndLightningGoOff(start + 4.53f, state.SecondWaterMovesTo);
        world.Events.Add(start + 7.2f, () => world.Announce(state.Plan.JudgmentLine(state, Holds, TheThirdStacks())));
        fight.LimitCut(start + 9.42f);
        fight.Flarethrower(start + 9.44f);
        fight.ThePlasmaShieldIsJudged(start + 19.66f);
        fight.Whirlwind(start + 21.54f);
        fight.WaterAndLightningGoOff(start + 34.26f, state.ThirdWaterMovesTo);
        fight.PropellerWind(start + 46.69f);
        fight.Gavel(start + 49.81f);
        if (!state.Parts.Plays(SuperJump)) fight.EndsHere(start + (P2Duration.SuperJumpPartStartsAt - P2Duration.VerdictPartStartsAt));
    }

    private TeaP2NisiColour? Holds(PartyRole seat) => world.Party.Get(seat) is { } member && member.IsAlive() ? fight.Nisi.Held(member) : null;

    // As the second stacks have moved on: the lightning on the first water's healer, the second water's carrier under its
    // Resistance Down, the water on the third's carrier.
    private TeaP2BjccThirdStacks TheThirdStacks()
    {
        static PartyRole? Seat(SimCharacter? member) => (member as ISimPartyMember)?.Role;
        var compressed = fight.Compressed;
        var secondWater = world.Party.ActiveMembers().FirstOrDefault(member => compressed.HasResistanceDown(member, TeaP2Element.Water));
        return new TeaP2BjccThirdStacks(Seat(compressed.Carrier(TeaP2Element.Lightning)), Seat(secondWater), Seat(compressed.Carrier(TeaP2Element.Water)));
    }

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
