using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P3Oracle.FruP3Constants;
using static AnoMech.Scenarios.Fru.P3Oracle.FruP3OracleState;
using P3Actions = AnoMech.Scenarios.Fru.P3Oracle.FruP3Actions;

namespace AnoMech.Scenarios.Fru.P3Oracle;

// The Oracle of Darkness's phase, from Junction to Memory's End: Hell's Judgment, Ultimate Relativity with Shell
// Crusher, Shockwave Pulsar and Black Halo, Apocalypse with Spirit Taker and Darkest Dance, the second Shockwave Pulsar,
// then Memory's End, which every clear lives through, and she turns untargetable. She swings at the main tank between
// her casts from Shell Crusher to Memory's End.
public sealed partial class FruP3OracleScenario : IScenario
{
    public string Name => "Oracle of Darkness";
    public IPhase Phase => FruZone.P3;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly FruP3OracleSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new FruP3OracleLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    public float BgmSecondsAtStart => FruP3OracleParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, FruP3OracleParts.All));

    private const float SwingEvery = 3.03f;
    private const float FirstSwing = 86.20f;
    public static readonly Vector3 OracleArrives = new(0f, 0f, 10f);
    private const float Targetable = 16.67f;
    private const float DashAt = 23.89f;
    // Retail puts a dashing actor on its spot ~0.67 s after the dash starts.
    private const float DashTakes = 0.67f;
    private const float PulsarVoiceAhead = 0.1f;
    public static readonly float[] PulsarsAt = [86.29f, 155.85f];
    public const float BlackHaloAt = 94.46f;
    public const float MemorysEndAt = 164.53f;
    public const float MemorysEndLands = 174.61f;
    public const float Untargetable = 178.08f;

    private SimWorld world = null!;
    private SimParty party = null!;
    private FruP3OracleState state = null!;
    private PhaseClock clock = null!;
    private BossAutoAttacks autos = null!;
    private SimEnemy? oracle;

    internal FruP3OracleState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new FruP3OracleState(world.Rng, settingsWindow.Overrides);
        oracle = null;
        ResetRelativity();
        ResetApocalypse();
        autos = new BossAutoAttacks(world, () => oracle, P3Actions.AutoAttack, SwingEvery, SwingEvery);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP3OracleState>)AiStrats[idx]).Run(state, world);

        clock = new PhaseClock(world.Events, state.StartsAt);
        world.Events.Add(0f, SpawnOracle);
        world.Events.Add(0f, () => autos.HoldUntil(clock.RunTime(FirstSwing)));
        if (state.StartsWith != FruP3OraclePart.Pull) world.Events.Add(0f, PickUpMidPhase);

        clock.Add(2.41f, () => oracle?.CastFromHelper(P3Actions.Junction, at: new Placement(Vector3.Zero, 0f)));
        clock.Add(Targetable, () => oracle?.SetTargetable(true));
        clock.Add(Targetable, TakesHerTarget);
        clock.Add(16.75f, () => oracle?.Cast(P3Actions.HellsJudgment));
        clock.Add(DashAt, () => oracle?.KeepFacing(null));
        clock.Add(DashAt, () => DashStart(oracle, Vector3.Zero));
        clock.Add(DashAt + DashTakes, () => DashArrive(oracle, Vector3.Zero));
        clock.Add(DashAt + DashTakes + 0.1f, () => oracle?.TurnTo(MathF.PI));

        UltimateRelativity();

        clock.Add(83.3f, TakesHerTarget);
        foreach (var at in PulsarsAt)
        {
            clock.Add(at - PulsarVoiceAhead, () => oracle?.VoiceLine(VoiceLineId.ShockwavePulsar));
            clock.Add(at, () => oracle?.Cast(P3Actions.ShockwavePulsar));
        }
        clock.Add(BlackHaloAt, BlackHalo);

        Apocalypse();

        clock.Add(MemorysEndAt, () => autos.HoldUntil(clock.RunTime(Untargetable + 1f)));
        clock.Add(MemorysEndAt, () => oracle?.Cast(P3Actions.MemorysEndCast));
        clock.Add(MemorysEndLands, () => oracle?.CastFromHelper(P3Actions.MemorysEnd, at: new Placement(Vector3.Zero, 0f)));
        clock.Add(Untargetable, () => oracle?.SetTargetable(false));
        clock.Add(Untargetable, () => oracle?.KeepFacing(null));
    }

    public void Tick(float delta, float elapsed) => autos.Tick();

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private List<SimCharacter> LivingMembers() => party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    // From the pull she stands south of the middle facing it, out of reach until Junction's scene is over. A later start
    // finds her in the middle on the main tank, facing north through Ultimate Relativity.
    // UNVERIFIED: when she shows during Junction's scene.
    private void SpawnOracle()
    {
        var pull = state.StartsWith == FruP3OraclePart.Pull;
        oracle = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OracleP3,
            NameId: BNpcNameId.Oracle,
            Level: Level,
            Targetable: !pull,
            EnemyList: EnemyListMode.Always,
            Placement: new Placement(pull ? OracleArrives : Vector3.Zero, MathF.PI),
            LayoutId: LayoutId.OracleP3,
            Appearance: Appearance.Oracle));
        if (state.StartsWith == FruP3OraclePart.Apocalypse) TakesHerTarget();
        else if (!pull) oracle?.SetTarget(Living(PartyRole.MainTank) ?? Living(PartyRole.OffTank), follow: false);
    }

    // A later start sets up her swings as they would come: the first after Shell Crusher, the next after Black Halo.
    private void PickUpMidPhase()
    {
        if (state.StartsWith == FruP3OraclePart.Apocalypse) autos.HoldUntil(clock.RunTime(102.33f));
    }

    private void TakesHerTarget()
    {
        if (oracle is null || (Living(PartyRole.MainTank) ?? Living(PartyRole.OffTank)) is not { } tank) return;
        oracle.Follow(null);
        oracle.SetTarget(tank, follow: false);
        oracle.KeepFacing(tank);
    }

    // A quarter-turn fan at her target, which both tanks share. Its marker goes on the Oracle herself.
    private void BlackHalo()
    {
        if (oracle is null) return;
        oracle.AttachLockonVfx(P3LockonId.BlackHalo);
        if (oracle.Target is { } target && target.IsAlive()) oracle.Cast(P3Actions.BlackHalo, target);
    }

    // Retail's move to a spot: the actor turns to it and plays the move's action aimed there, the server puts it on the
    // spot ~0.67 s later still facing the way it went, and it turns after.
    private static void DashStart(SimEnemy? who, Vector3 destination)
    {
        if (who is null) return;
        who.TurnTo(who.Placement().Face(destination).Rotation);
        who.Cast(ActionId.OracleReposition, destination, animationLock: 1.1f);
    }

    private static void DashArrive(SimEnemy? who, Vector3 destination)
        => who?.SetPosition(new Placement(destination, who.Rotation));
}
