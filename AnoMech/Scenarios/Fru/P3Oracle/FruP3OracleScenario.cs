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

// The Oracle of Darkness's phase, from Ultimate Relativity to Memory's End: Ultimate Relativity with Shell Crusher,
// Shockwave Pulsar and Black Halo, Apocalypse with Spirit Taker and Darkest Dance, the second Shockwave Pulsar, then
// Memory's End, which every clear lives through, and she turns untargetable. Junction and Hell's Judgment before
// Ultimate Relativity aren't played: a run starts a moment before its cast does. She swings at the main tank between her casts from
// Shell Crusher to Memory's End.
public sealed partial class FruP3OracleScenario : IScenario, IStartsFromAPart
{
    public string Name => "Oracle of Darkness";
    public IPhase Phase => FruZone.P3;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly FruP3OracleSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new FruP3OracleLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    public float BgmSecondsAtStart => FruP3OracleParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, FruP3OracleParts.All));

    private const float SwingEvery = 3.03f;
    private const float FirstSwing = 86.20f;
    private const float PulsarVoiceAhead = 0.1f;
    public static readonly float[] PulsarsAt = [86.29f, 155.85f];
    public const float BlackHaloAt = 94.46f;
    public const float MemorysEndAt = 164.53f;
    public const float MemorysEndLands = 174.61f;
    public const float Untargetable = 178.08f;
    // The Usurper speaks from nowhere in the arena as the phase ends.
    public const float HerAwakeningIsIncompleteAt = 180.43f;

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
        world.Events.Add(0f, PickUpMidPhase);
        if (state.StartsWith == FruP3OraclePart.UltimateRelativity)
            world.Events.Add(0f, () => new FightSoFar(world, FruFightSoFar.ThroughTheUsurper).Show([oracle]));

        UltimateRelativity();

        clock.Add(83.3f, TakesHerTarget);
        for (var nth = 0; nth < PulsarsAt.Length; nth++)
        {
            var at = PulsarsAt[nth];
            var line = nth == 0 ? VoiceLineId.FirstShockwavePulsar : VoiceLineId.ShockwavePulsar;
            clock.Add(at - PulsarVoiceAhead, () => oracle?.VoiceLine(line));
            clock.Add(at, () => oracle?.Cast(P3Actions.ShockwavePulsar));
        }
        clock.Add(BlackHaloAt, BlackHalo);

        Apocalypse();

        clock.Add(MemorysEndAt, () => autos.HoldUntil(clock.RunTime(Untargetable + 1f)));
        clock.Add(MemorysEndAt, () => oracle?.Cast(P3Actions.MemorysEndCast));
        clock.Add(MemorysEndLands, () => oracle?.CastFromHelper(P3Actions.MemorysEnd, at: new Placement(Vector3.Zero, 0f)));
        clock.Add(Untargetable, () => oracle?.SetTargetable(false));
        clock.Add(Untargetable, () => oracle?.KeepFacing(null));
        clock.Add(HerAwakeningIsIncompleteAt, () => FruBattleTalk.Say(world, FruBattleTalk.Line.HerAwakeningIsIncomplete, UsurperBattleTalk));
    }

    public void Tick(float delta, float elapsed) => autos.Tick();

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private List<SimCharacter> LivingMembers() => party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    // She stands in the middle on the main tank, facing north through Ultimate Relativity.
    private void SpawnOracle()
    {
        oracle = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OracleP3,
            NameId: BNpcNameId.Oracle,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            LayoutId: LayoutId.OracleP3,
            Appearance: Appearance.Oracle));
        if (state.StartsWith == FruP3OraclePart.Apocalypse) TakesHerTarget();
        else oracle?.SetTarget(Living(PartyRole.MainTank) ?? Living(PartyRole.OffTank), follow: false);
    }

    // A start sets up her swings as they would come: the first after Shell Crusher, the next after Black Halo.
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
}
