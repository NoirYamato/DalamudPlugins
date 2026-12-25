using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP4Constants;
using Actions = AnoMech.Scenarios.Top.TopP4Actions;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

// The whole phase, from just before Omega shuts down at P3's end to his Blue Screen. The sim has no health, so what the
// Blue Screen asks of the party is the melee limit break 3 it owes him from his reboot on. A mistake kills whoever made
// it on the spot, with the reason.
public sealed class TopP4BlueScreenScenario : IScenario
{
    public string Name => "Blue Screen";
    public IPhase Phase => TopZone.P4;

    // P3's track plays on.
    public float BgmSecondsAtStart => 159.5f;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TopP4BlueScreenSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP4BlueScreenLpduAi()];

    private const string TwoBeams = "Hit by two Wave Cannon beams: each player's beam hits everyone in its line";
    private const string BothLineStacks = "Hit by both line stacks";
    private const string OwesHimALimitBreak =
        "Omega took no melee limit break 3 before his Blue Screen: press it on him as soon as he is back from his reboot";

    private const float OmegaIsBack = 10.1f;
    private const float BlueScreenGoesOff = 65.1f;
    // How long the party takes to fill an empty gauge.
    private const float GaugeFullAfter = 409f;

    // He turns to it as he teleports, for the rest of the phase; he has no auto-attacks here.
    private static readonly Placement OmegaSpot = new(Vector3.Zero, MathF.PI);

    private SimWorld world = null!;
    private SimParty party = null!;
    private TopP4BlueScreenState state = null!;

    private SimEnemy? omega;
    private SimEnemy? ringHelper;
    private readonly Dictionary<PartyRole, SimEnemy?> repeatHelpers = [];
    private readonly Dictionary<PartyRole, SimEnemy?> beamHelpers = [];
    private readonly List<SimEnemy?> stackHelpers = [];
    private readonly List<SimEnemy?> markHelpers = [];
    private readonly List<PartyRole> aimedAt = [];
    private TopP6LimitBreaks? limitBreaks;

    internal TopP4BlueScreenState State => state;
    internal TopP6LimitBreaks? LimitBreaks => limitBreaks;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        state = new TopP4BlueScreenState(world.Rng, party, settingsWindow.Overrides);
        omega = ringHelper = null;
        repeatHelpers.Clear();
        beamHelpers.Clear();
        stackHelpers.Clear();
        markHelpers.Clear();
        aimedAt.Clear();
        limitBreaks?.Dispose();
        limitBreaks = state.LimitBreaks = new TopP6LimitBreaks(world);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP4BlueScreenState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnOmegaAndHelpers);
        world.Events.Add(0f, FillTheGauge);
        world.Events.Add(3f, OmegaShutsDown);
        world.Events.Add(3.1f, () => omega?.Cast(P4ActionId.ShutsDown, animationLock: 7.1f));
        world.Events.Add(3.9f, () => omega?.SetModelState(OmegaModelState.ShutDown));
        world.Events.Add(5f, () => world.Map.AddEffect(ArenaMapEffect.ShellFadesIn, ArenaMapEffect.Shell));
        world.Events.Add(7.5f, () => world.Map.SetWeather(RebootedWeather));
        world.Events.Add(OmegaIsBack, OmegaReboots);
        world.Events.Add(10.2f, () => omega?.Cast(P4ActionId.Reboots, animationLock: 8.1f));
        world.Events.Add(11f, () => omega?.SetModelState(OmegaModelState.Rebooted));
        world.Events.Add(18.3f, OmegaTakesTheMiddle);
        world.Events.Add(19.4f, () => omega?.BattleTalk(P4BattleTalkId.DefeatUnacceptable, 6000));
        world.Events.Add(19.5f, () => omega?.Cast(P4ActionId.WaveCannonCast, animationLock: P4Duration.OmegasLock));
        world.Events.Add(22.1f, () => MarkStackTargets(0));
        world.Events.Add(24.5f, AimEveryonesLine);
        world.Events.Add(25.1f, FireBeams);
        world.Events.Add(27.5f, () => ringHelper?.Cast(Actions.WaveRepeater, Vector3.Zero));
        world.Events.Add(29.8f, () => omega?.Cast(P4ActionId.WaveCannonVisual, animationLock: P4Duration.OmegasLock));
        world.Events.Add(30.1f, () => FireLineStacks(0));
        world.Events.Add(32.2f, () => MarkStackTargets(1));
        world.Events.Add(34.6f, () => ringHelper?.Cast(Actions.WaveRepeaterRing2));
        // Aims 2 and 3 each land with one of Omega's visuals.
        world.Events.Add(34.78f, AimEveryonesLine);
        world.Events.Add(34.78f, () => omega?.Cast(P4ActionId.WaveCannonVisual, animationLock: P4Duration.OmegasLock));
        world.Events.Add(35.32f, FireBeams);
        world.Events.Add(36.6f, () => ringHelper?.Cast(Actions.WaveRepeaterRing3));
        world.Events.Add(38.6f, () => ringHelper?.Cast(Actions.WaveRepeaterRing4));
        world.Events.Add(39.9f, () => omega?.Cast(P4ActionId.WaveCannonVisual2, animationLock: P4Duration.OmegasLock));
        world.Events.Add(40.21f, () => FireLineStacks(1));
        world.Events.Add(40.6f, () => omega?.SetModelState(OmegaModelState.Second));
        world.Events.Add(42.44f, () => MarkStackTargets(2));
        world.Events.Add(44.9f, () => omega?.BattleTalk(P4BattleTalkId.StructuralLimitations, 4000));
        world.Events.Add(45.03f, AimEveryonesLine);
        world.Events.Add(45.03f, () => ringHelper?.Cast(Actions.WaveRepeater, Vector3.Zero));
        world.Events.Add(45.03f, () => omega?.Cast(P4ActionId.WaveCannonVisual3, animationLock: P4Duration.OmegasLock));
        world.Events.Add(45.56f, FireBeams);
        world.Events.Add(50.15f, () => omega?.Cast(P4ActionId.WaveCannonVisual4, animationLock: P4Duration.OmegasLock));
        world.Events.Add(50.46f, () => FireLineStacks(2));
        world.Events.Add(50.8f, () => omega?.SetModelState(OmegaModelState.Third));
        world.Events.Add(52.15f, () => ringHelper?.Cast(Actions.WaveRepeaterRing2));
        world.Events.Add(54.2f, () => ringHelper?.Cast(Actions.WaveRepeaterRing3));
        world.Events.Add(56.25f, () => ringHelper?.Cast(Actions.WaveRepeaterRing4));
        world.Events.Add(57f, () => omega?.BattleTalk(P4BattleTalkId.StructuralFailure, 6000));
        world.Events.Add(57.1f, () => omega?.Cast(Actions.BlueScreen));
        world.Events.Add(BlueScreenGoesOff, OmegaIsSpent);
        world.Events.Add(65.2f, () => ringHelper?.Cast(Actions.BlueScreenHit));
        world.Events.Add(66.2f, BlueScreenHitsTheParty);
        world.Events.Add(67.1f, () => world.Map.AddEffect(ArenaMapEffect.ShellFadesOut, ArenaMapEffect.Shell));
        world.Events.Add(67.1f, () => omega?.BattleTalk(P4BattleTalkId.MustEvolve, 5000));
    }

    public void Tick(float delta, float elapsed) => limitBreaks?.Tick();

    // Full, as Omega's fall in P3 finds it, and the party fills it again from the reboot on.
    private void FillTheGauge()
    {
        limitBreaks?.Rebuild(OmegaIsBack, OmegaIsBack + GaugeFullAfter);
        limitBreaks?.SetGauge(TopP6LimitBreaks.Bars);
    }

    private void OmegaShutsDown()
    {
        omega?.BattleTalk(P4BattleTalkId.CriticalDamage, 5000);
        omega?.SetTargetable(false);
        omega?.ShowHealth(FightSoFar.LastPointOf(omega));
    }

    private void OmegaReboots()
    {
        omega?.BattleTalk(P4BattleTalkId.SystemReboot, 6000);
        omega?.AddStatus(InfiniteLimit);
        omega?.ShowHealth(1f);
        omega?.SetTargetable(true);
    }

    private void OmegaTakesTheMiddle()
    {
        omega?.KeepFacing(null);
        omega?.Cast(P4ActionId.TakesTheMiddle, animationLock: 1.1f);
        omega?.TeleportTo(OmegaSpot);
    }

    private void OmegaIsSpent()
    {
        omega?.SetTargetable(false);
        world.SwitchBgm(NoBgm);
    }

    // UNVERIFIED: that the Blue Screen kills everyone while he still has health; no clear shows it.
    private void BlueScreenHitsTheParty()
    {
        if (limitBreaks is null || omega is not { } him) return;
        limitBreaks.CatchUp();
        var target = (ulong)him.GameObjectId;
        if (limitBreaks.Presses.Any(press => press.LandsAMeleeLimitBreak3On(target, OmegaIsBack, BlueScreenGoesOff) && press.ResolvedAt is not null)) return;
        var verdicts = new Verdicts();
        foreach (var member in party.ActiveMembers())
            verdicts.Kill(member, P4ActionId.BlueScreenHit, OwesHimALimitBreak + (limitBreaks.StarvedOfGauge ? TopP6LimitBreaks.GaugeWasShort : ""));
        verdicts.Deal();
    }

    // Casts on an actor spawned the same frame play no animation, so everything that casts exists from the
    // start. A beam and a repeat each get their own helper: an instant cast from a helper whose own bar is
    // running is untested.
    private void SpawnOmegaAndHelpers()
    {
        omega = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: TopP3Constants.OmegaP3,
            NameId: BNpcNameId.OmegaFinal,
            Level: 90,
            Placement: OmegaSpot));
        omega?.SetTarget(party.Get(PartyRole.MainTank), follow: false);
        omega?.KeepFacing(party.Get(PartyRole.MainTank));
        state.Omega = omega;
        TopFightSoFar.After(world, TopFightSoFar.Omega, TopFightSoFar.OmegaMAndF).Show([omega], then: () => omega?.SetTargetable(true));
        ringHelper = SpawnHelper();
        foreach (var role in PerRole.All)
        {
            repeatHelpers[role] = SpawnHelper();
            beamHelpers[role] = SpawnHelper();
        }
        for (var i = 0; i < TopP4BlueScreenState.TargetsPerSet; i++)
        {
            stackHelpers.Add(SpawnHelper());
            markHelpers.Add(SpawnMarkHelper());
        }
    }

    private SimEnemy? SpawnHelper()
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: OmegaHelper,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.InvisibleHelper,
            Placement: new Placement(Vector3.Zero, 0f)));

    // The stack marker runs from its caster's body to its target, and none of it shows from a helper without one.
    private SimEnemy? SpawnMarkHelper()
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: OmegaHelper,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            ModelCharaId: EnemySpawnConfig.UnseenBody,
            Placement: new Placement(Vector3.Zero, 0f)));

    private void MarkStackTargets(int set)
    {
        var targets = state.StackTargets(set).List;
        for (var i = 0; i < targets.Length; i++)
            if (party.Get(targets[i]) is { } target && target.IsAlive())
                markHelpers[i]?.Cast(P4ActionId.StackMarker, target, animationLock: P4Duration.StackMarkerLock);
    }

    // A directional cast at a character re-aims at it when it resolves, so each repeat's helper is turned to its
    // player and casts at nothing: the repeats keep the aim's lines.
    private void AimEveryonesLine()
    {
        aimedAt.Clear();
        foreach (var role in PerRole.All)
        {
            if (party.Get(role) is not { } member || !member.IsAlive()) continue;
            aimedAt.Add(role);
            repeatHelpers[role]?.SetPosition(LineFromCentreTo(member.Position));
            repeatHelpers[role]?.Cast(Actions.WaveCannonRepeat);
        }
    }

    // Each beam fires from the centre toward where its player stands as it fires, which can be off the line aimed
    // at it. Every line is taken before any death, and a player who died since the aim fires nothing (in game
    // that line lands on someone else, but the death already failed the run).
    private void FireBeams()
    {
        var firing = aimedAt.Where(role => party.Get(role).IsAlive())
                            .Select(role => (Role: role, Line: LineFromCentreTo(party.Get(role)!.Position)))
                            .ToList();
        var hitTwice = firing.SelectMany(beam => party.Find.InsideActionAoe(P4ActionId.WaveCannonBeam, beam.Line))
                             .GroupBy(m => m)
                             .Where(g => g.Count() >= 2)
                             .Select(g => g.Key)
                             .ToList();
        foreach (var member in hitTwice)
            member.Die(P4ActionId.WaveCannonBeam, TwoBeams);
        foreach (var (role, line) in firing)
        {
            beamHelpers[role]?.SetPosition(line);
            beamHelpers[role]?.Cast(Actions.WaveCannonBeam);
        }
    }

    // Each line runs from the centre toward its target where it stands now. UNVERIFIED: every rule below; the
    // game's damage is unknown.
    private void FireLineStacks(int set)
    {
        var targets = state.StackTargets(set).List;
        var stacks = Enumerable.Range(0, targets.Length)
            .Where(i => party.Get(targets[i]).IsAlive())
            .Select(i => (Helper: stackHelpers[i], Line: LineFromCentreTo(party.Get(targets[i])!.Position)))
            .Select(s => (s.Helper, s.Line, Hits: party.Find.InsideActionAoe(P4ActionId.LineStack, s.Line)))
            .ToList();

        foreach (var member in stacks.SelectMany(s => s.Hits).GroupBy(m => m).Where(g => g.Count() >= 2).Select(g => g.Key).ToList())
            member.Die(P4ActionId.LineStack, BothLineStacks);
        foreach (var (_, _, hits) in stacks.Where(s => s.Hits.Count < P4Rules.LineStackMinimum && !s.Hits.All(IsTank)))
            foreach (var member in hits)
                member.Die(P4ActionId.LineStack, TooFewInTheLine(hits.Count));

        foreach (var (helper, line, _) in stacks)
        {
            helper?.SetPosition(line);
            helper?.Cast(Actions.LineStack);
        }
    }

    private static string TooFewInTheLine(int count)
        => $"A line stack hit only {count} {(count == 1 ? "player" : "players")}: it needs {P4Rules.LineStackMinimum} to share it, or tanks alone";

    private static bool IsTank(SimCharacter member) => member is ISimPartyMember { Role: var role } && role.IsTank();

    private static Placement LineFromCentreTo(Vector3 position) => new Placement(Vector3.Zero, 0f).Face(position);
}
