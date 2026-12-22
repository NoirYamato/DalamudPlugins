// Rehomed from tools/parser.py --code output into the canonical scenario layout.
// Player id -> role (first-seen order inside the window):
//   1001875C MT, 10056A3A OT, 10019262 H1, 10018A1B H2,
//   10018BF0 M1, 10018DC8 M2, 100188C6 R1, 1004E71C C.

using AnoMech.Core.EnemyActions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using AnoMech.Multiplayer;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P3BlackHole;

public sealed class UmadP3BlackHoleScenario : IMultiplayerReplayable
{
    public string Name => "Black Hole";
    public IPhase Phase => UmadZone.P3;
    public bool SupportsMultiplayer => true;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public void DrawMultiplayerSettings() => settingsWindow.DrawThunderIIIPlan();
    private readonly UmadP3BlackHoleSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats =>
    [
        new UmadP3BlackHoleAi(UmadP3BlackHoleAi.TetherOrder.DpsSupportAccretion),
        new UmadP3BlackHoleAi(UmadP3BlackHoleAi.TetherOrder.SupportDpsAccretion),
    ];

    private UmadP3BlackHoleState state = null!;
    private SimWorld world = null!;
    private SimParty party = null!;
    private List<Vector3>[] BlackHolePositions = null!;
    private const float BlackSparkRadius = 2.2f;
    internal const float BlackHoleAvoidRadius = 2.3f;
    // Diagnostic: wider than the hit radius so a dump catches the approach.
    internal const float NearBlackHoleLogRadius = 3f;
    // Two crusts spent closer together than this wipe the party: the second cleanse hits everyone
    // still carrying the first one's vuln.
    private const float EarthResistanceDownDuration = 1.960f;

    private int PrimodialCrustsToResolve;
    private float CleanseCooldown;
    private SimEnemy? kefka;
    private PhaseClock clock = null!;

    // What the phase leaves standing as this part starts: Kefka, and both bosses on whichever tank holds them.
    internal sealed record Standing(SimEnemy? Kefka, UmadBoss Chaos, UmadBoss Exdeath);

    private Standing? standing;

    // Both bosses stop swinging for their own casts.
    private static readonly float[] ChaosAutoAt =
    [
        12.07f, 15.09f, 18.13f, 21.16f, 24.19f, 27.22f, 30.25f, 33.29f, 36.34f, 39.37f, 42.41f, 53.48f, 56.51f, 59.54f,
        80.90f, 83.94f, 86.97f, 90.00f, 93.02f, 124.41f, 141.47f, 144.50f, 152.53f, 155.57f,
    ];
    private static readonly float[] ExdeathAutoAt =
    [
        12.07f, 15.09f, 18.13f, 21.16f, 27.22f, 30.25f, 33.29f, 36.34f, 44.37f, 47.41f, 50.45f, 53.48f, 56.51f, 59.54f,
        77.78f, 85.85f, 88.89f, 91.91f, 122.45f, 125.48f, 141.51f,
    ];
    // The off tank is off him by then.
    private static readonly float[] LastExdeathAutoAt = [150.66f, 153.69f];

    // Where the earth crystal's cleanses come from.
    private static readonly Placement CleanseSpot = new(new Vector3(0.000f, 0.000f, 4.000f), 0.000f);

    // For the multiplayer replay-state broadcast.
    public UmadP3BlackHoleState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        AnoMech.Core.DiagnosticLog.Clear();
        Play(worldParam, new UmadP3BlackHoleState(worldParam, settingsWindow.Overrides),
            selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<UmadP3BlackHoleState>)AiStrats[idx] : null, null);
    }

    // Plays the part from `startsAt` on its own clock, from the moment it is called; without `standingParam` it sets its
    // own stage.
    internal void Play(SimWorld worldParam, UmadP3BlackHoleState rolled, IScenarioAi<UmadP3BlackHoleState>? ai, Standing? standingParam, float startsAt = 0f)
    {
        world = worldParam;
        party = worldParam.Party;
        state = rolled;
        LastState = state;
        standing = standingParam;
        kefka = standing?.Kefka;
        clock = new PhaseClock(world.Events, startsAt - world.Events.Elapsed);
        ai?.Run(state, world);

        PrimodialCrustsToResolve = 0;
        CleanseCooldown = 0f;

        BlackHolePositions = Enumerable.Range(0, 4).Select(GenerateBlackHolePositions).ToArray();
        
        Run_Chaos_4000414D();
        Run_Exdeath_4000414C();
        Run_Chaos_400040E9_1();
        Run_Kefka_40004141();
        Run_EventObj_1EC03D_40004163();
        Run_Kefka_400040E5_1();
        Run_Kefka_400040E6_1();
        Run_Kefka_400040E7_1();
        Run_Black_Hole_40004166();
        Run_Black_Hole_40004169();
        Run_BlackHoleObstacles();
        Run_Kefka_400040E9_6();
        Run_Exdeath_400040E2();
        Run_Chaos_400040E1();
        Run_Exdeath_400040D8_1();
        Run_Kefka_400040D6();
        Run_OtherDebuffs();
        Run_PlayerLockons();
    }

    // Fixed-time replays of the real director's messages with no dependency on this run's
    // rolls.
    public void RunInstanceEvents(SimWorld world)
    {
        // [5.88s] 33|800375D2|80000027|1B|02|1BDB|40004141|5fbef31e42584d90
        world.Events.Add(5.88f, () => PlayKefkaLine(0x1B));
        // [21.34s] 33|800375D2|80000027|1C|02|1BDB|40004141|e71e71b7e76b4bbe
        world.Events.Add(21.34f, () => PlayKefkaLine(0x1C));
        // [77.20s] 33|800375D2|80000027|1D|02|1BDB|40004141|86396579207228cc
        world.Events.Add(77.20f, () => PlayKefkaLine(0x1D));
        // [145.43s] 33|800375D2|80000027|1E|02|1BDB|40004141|1d765ff16920a4c5
        world.Events.Add(145.43f, () => PlayKefkaLine(0x1E));
        // [156.68s] 257|800375D2|00020001|22|||b09b1b24cd776e35
        world.Events.Add(156.68f, () => world.Map.AddEffect(packetFlags: 0x00020001U, index: (byte)0x22));
    }

    private void Run_OtherDebuffs()
    {
        // [8.37s] 26|644|Accretion|14.00|E0000000||10066D86|ShieldHealer|00|205177||b8d3fdddc1c1161c
        clock.Add(8.37f, () =>
        {
            state.Roles.Get(0)?.AddStatus(StatusId.FirstInLine);
            state.Roles.Get(0)?.AddStatus(StatusId.PrimordialCrust, 72);
            state.Roles.Get(1)?.AddStatus(StatusId.SecondInLine);
            state.Roles.Get(1)?.AddStatus(StatusId.PrimordialCrust, 106);
            state.Roles.Get(2)?.AddStatus(StatusId.ThirdInLine);
            state.Roles.Get(2)?.AddStatus(StatusId.PrimordialCrust, 139);
            state.Roles.Get(3)?.AddStatus(StatusId.FirstInLine);
            state.Roles.Get(3)?.AddStatus(StatusId.PrimordialCrust, 72);
            state.Roles.Get(3)?.AddStatus(StatusId.Accretion, 14.000f);
            state.Roles.Get(4)?.AddStatus(StatusId.FirstInLine);
            state.Roles.Get(4)?.AddStatus(StatusId.PrimordialCrust, 72);
            state.Roles.Get(5)?.AddStatus(StatusId.SecondInLine);
            state.Roles.Get(5)?.AddStatus(StatusId.PrimordialCrust, 106);
            state.Roles.Get(6)?.AddStatus(StatusId.ThirdInLine);
            state.Roles.Get(6)?.AddStatus(StatusId.PrimordialCrust, 139);
            state.Roles.Get(7)?.AddStatus(StatusId.SecondInLine);
            state.Roles.Get(7)?.AddStatus(StatusId.PrimordialCrust, 106);
            state.Roles.Get(7)?.AddStatus(StatusId.Accretion, 14.000f);
        });
        if (standing is not null) return;
        party.Get(PartyRole.MainTank)?.AddStatus(StatusId.EpicHero);
        party.Get(PartyRole.RegenHealer)?.AddStatus(StatusId.EpicHero);
        party.Get(PartyRole.MeleeDpsA)?.AddStatus(StatusId.EpicHero);
        party.Get(PartyRole.MeleeDpsB)?.AddStatus(StatusId.EpicHero);
        party.Get(PartyRole.OffTank)?.AddStatus(StatusId.FatedHero);
        party.Get(PartyRole.ShieldHealer)?.AddStatus(StatusId.FatedHero);
        party.Get(PartyRole.PhysRangedDps)?.AddStatus(StatusId.FatedHero);
        party.Get(PartyRole.CasterDps)?.AddStatus(StatusId.FatedHero);
    }

    private void Run_PlayerLockons()
    {
        clock.Add(147.09f, () => state.StackTargets.Get(0)?.AttachLockonVfx(LockonId.Stack));
        clock.Add(152.58f, () => state.StackTargets.Get(1)?.AttachLockonVfx(LockonId.Stack));
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        Towers.ResolveTower(world, resolved, ActionId.StompAMole, UmadActions.UnmitigatedImpact, minSoakers: 1);
        QueueCleansesForSpentCrusts(resolved);
    }

    public void OnStatusLost(StatusLost lost)
    {
        if (lost is not { StatusId: StatusId.PrimordialCrust, Reason: StatusLossReason.Expired }) return;
        lost.Holder.RemoveStatus(StatusId.FirstInLine);
        lost.Holder.RemoveStatus(StatusId.SecondInLine);
        lost.Holder.RemoveStatus(StatusId.ThirdInLine);
        world.Events.Add(0.09f, () => state.ScenarioObjects.Chaos?.CastFromHelper(UmadActions.StrayEarth, lost.Holder, at: CleanseSpot));
    }

    public void Tick(float delta, float elapsed)
    {
       CleanseCooldown -= delta;
       CleanseCooldown = float.Max(CleanseCooldown, 0f);
       if (CleanseCooldown == 0f && PrimodialCrustsToResolve > 0)
       {
           PrimodialCrustsToResolve--;
           CleanseCooldown = UmadActions.EarthquakeCleanse.Cast.AnimationLock;
           state.ScenarioObjects.Chaos?.CastFromHelper(UmadActions.EarthquakeCleanse, at: CleanseSpot);
       }
       
       int wave = clock.Now switch
       {
            >28.17f and <41.33f => 0,
            >58.79f and <75.07f => 1,
            >92.95f and <109.12f => 2,
            > 126.24f and <139.83f => 3,
            _ => -1
       };
       if (wave != -1)
       {
           foreach (var bh in BlackHolePositions[wave])
           {
               foreach(var player in party.ActiveMembers())
               {
                  var distSq = player.Placement().DistanceSq(bh);
                  // Diagnostic: a peer's position here is its last self-reported pose, so this
                  // records what the host believed at the moment that mattered.
                  if (distSq < NearBlackHoleLogRadius * NearBlackHoleLogRadius)
                  {
                      var role = (player as ISimPartyMember)?.Role.ToString() ?? "?";
                      AnoMech.Core.DiagnosticLog.Info(
                          $"[UmadP3BlackHoleScenario] Near black hole (wave {wave}): {role} at ({player.Position.X:F2},{player.Position.Z:F2}) is {MathF.Sqrt(distSq):F2}y from hole at ({bh.X:F2},{bh.Z:F2}).");
                  }
                  // Edge-triggered: 180s outlasts the fight.
                  if (!player.HasStatus(StatusId.DamageDown) && distSq < BlackSparkRadius * BlackSparkRadius)
                  {
                     var role = (player as ISimPartyMember)?.Role.ToString() ?? "?";
                     AnoMech.Core.DiagnosticLog.Info(
                         $"[UmadP3BlackHoleScenario] DamageDown triggered (wave {wave}): {role} at ({player.Position.X:F2},{player.Position.Z:F2}), {MathF.Sqrt(distSq):F2}y from hole at ({bh.X:F2},{bh.Z:F2}).");
                     player.AddStatus(StatusId.DamageDown, 180f);
                  }
               }
           }
       }
    }

    private void RunEdict(SimEnemy? enemy, float offset)
    {
        clock.Add(offset - 0.5f, () =>
        {
            if (standing is { } held) held.Chaos.Stance = UmadBossStance.Fixed;
            else enemy?.Follow();
            enemy?.Face(state.EdictTargets.Get(0));
        });
        clock.Add(offset, () => enemy?.Cast(UmadActions.DamningEdict));
        clock.Add(offset + 6, () =>
        {
            if (standing is { } held) held.Chaos.Stance = UmadBossStance.Follows;
            else enemy?.Follow(party.Get(PartyRole.MainTank));
        });
    }
    
    private void Run_Chaos_4000414D()
    {
        SimEnemy? chaos_4000414D = standing is { } left ? left.Chaos.Enemy : world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.ChaosP3, NameId: BNpcNameId.Chaos, Level: 100, Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.ChaosP3, Placement: new Placement(new Vector3(-8.000f, 0.000f, 0.000f), 0.000f), Statuses: [new SpawnStatus(StatusId.EpicVillain)]));
        state.ScenarioObjects.Chaos = chaos_4000414D;
        clock.Add(0.98f, () => chaos_4000414D?.Cast(ActionId.Earthquake, animationLock: 3.1f));
        if (standing is null)
        {
            clock.Add(1f, () => chaos_4000414D?.Follow(party.Get(PartyRole.MainTank)));
            foreach (var at in ChaosAutoAt)
                clock.Add(at, () => chaos_4000414D?.Cast(UmadActions.ChaosAutoAttack, party.Get(PartyRole.MainTank)));
        }
        clock.Add(32.40f, () => chaos_4000414D?.Cast(ActionId.Aetherlink_Chaos, animationLock: 3.1f));
        RunEdict(chaos_4000414D, 45.58f);
        RunEdict(chaos_4000414D, 72.87f);
        clock.Add(99.18f, () => chaos_4000414D?.Cast(ActionId.Aetherlink_Chaos, animationLock: 3.1f));
        // The shockwaves keep the facing Chaos casts Implosion with, not wherever it turns after.
        var implosionFrom = new Placement();
        clock.Add(113.38f, () =>
        {
            if (chaos_4000414D is null) return;
            implosionFrom = chaos_4000414D.Placement();
            chaos_4000414D.Cast(state.ImplosionAttack, animationLock: 6.1f);
        });
        clock.Add(147.09f, () => chaos_4000414D?.Cast(ActionId.KnockDown_Cast, animationLock: 3.1f));
        clock.Add(157.22f, () => chaos_4000414D?.Cast(ActionId.BigBang_Cast, animationLock: 3.1f));
        
        for (int i = 0; i < 2; i++)
        {
            var rotationAdjustment = i * MathF.PI + (state.ImplosionAttack == ActionId.LongitudinalImplosion ? 0 : MathF.PI / 2);
            clock.Add(119.09f, () => chaos_4000414D?.CastFromHelper(UmadActions.ImplosionShockwave, at: implosionFrom.AddToRotation(rotationAdjustment)));
            clock.Add(121.11f, () => chaos_4000414D?.CastFromHelper(UmadActions.ImplosionShockwave, at: implosionFrom.AddToRotation(rotationAdjustment + MathF.PI / 2)));
        }
    }
    
    private void RunThunder(int setNumber, float time, SimEnemy? exdeath)
    {
        clock.Add(time - 0.2f, () => ExdeathWalks(exdeath, false));
        clock.Add(time, () => exdeath?.CastFromHelper(UmadActions.ThunderIII, party.Find.Closest(exdeath.Position)));
        clock.Add(time + 3f, () => exdeath?.CastFromHelper(UmadActions.ThunderIII, party.Find.Closest(exdeath.Position)));
        clock.Add(time + 3.5f, () => ExdeathWalks(exdeath, true));
    }

    private void ExdeathWalks(SimEnemy? exdeath, bool walks)
    {
        if (standing is { } held) held.Exdeath.Stance = walks ? UmadBossStance.Follows : UmadBossStance.Stands;
        else exdeath?.Follow(walks ? party.Get(PartyRole.OffTank) : null);
    }

    private void Run_Exdeath_4000414C()
    {
        SimEnemy? exdeath_4000414C = standing is { } left ? left.Exdeath.Enemy : world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Exdeath, NameId: BNpcNameId.Exdeath, Level: 100, Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.Exdeath, Placement: new Placement(new Vector3(8.000f, 0.000f, 0.000f), 0.000f), Statuses: [new SpawnStatus(StatusId.FatedVillain)]));
        state.ScenarioObjects.Exdeath = exdeath_4000414C;
        if (standing is null)
        {
            clock.Add(1f, () => exdeath_4000414C?.Follow(party.Get(PartyRole.OffTank)));
            foreach (var at in ExdeathAutoAt)
                clock.Add(at, () => exdeath_4000414C?.Cast(UmadActions.ExdeathAutoAttack, party.Get(PartyRole.OffTank)));
            foreach (var at in LastExdeathAutoAt)
                clock.Add(at, () => exdeath_4000414C?.Cast(UmadActions.ExdeathAutoAttack, party.Get(PartyRole.RegenHealer)));
        }
        clock.Add(22.18f, () => exdeath_4000414C?.Cast(ActionId.BlackHole, animationLock: 3.1f));
        clock.Add(32.40f, () => exdeath_4000414C?.Cast(ActionId.Aetherlink_Exdeath, animationLock: 3.1f));
        clock.Add(37.59f, () => exdeath_4000414C?.Cast(ActionId.ThunderIII_Cast, animationLock: 3.1f));
        clock.Add(78.85f, () => exdeath_4000414C?.Cast(ActionId.ThunderIII_Cast, animationLock: 3.1f));
        clock.Add(99.18f, () => exdeath_4000414C?.Cast(ActionId.Aetherlink_Exdeath, animationLock: 3.1f));
        clock.Add(113.38f, () => exdeath_4000414C?.Cast(UmadActions.WhiteHole));
        clock.Add(143.61f, () => exdeath_4000414C?.Cast(ActionId.BlizzardIII_Cast, animationLock: 3.1f));
        clock.Add(157.13f, () =>
        {
            if (standing is not null) exdeath_4000414C?.Cast(UmadP3Actions.BlizzardIIIFreeze);
            else exdeath_4000414C?.Cast(ActionId.BlizzardIII_Raidwide, animationLock: 4.1f);
        });
        
        RunThunder(1, 42.63f, exdeath_4000414C);
        RunThunder(2, 83.94f, exdeath_4000414C);
    }

    private void Run_Chaos_400040E9_1()
    {
        var chaos = state.ScenarioObjects.Chaos;
        clock.Add(0.98f, () => chaos?.CastFromHelper(ActionId.Earthquake_Visual, at: new Placement(Vector3.Zero, 0f), animationLock: 1.1f));
        clock.Add(12.38f, () => state.Roles.Get(7)?.RemoveStatus(StatusId.Accretion));
        clock.Add(13.40f, () => chaos?.CastFromHelper(UmadActions.EarthquakeCleanse, state.Roles.Get(7), at: CleanseSpot));
        clock.Add(16.30f, () => state.Roles.Get(3)?.RemoveStatus(StatusId.Accretion));
        clock.Add(17.32f, () => chaos?.CastFromHelper(UmadActions.EarthquakeCleanse, state.Roles.Get(3), at: CleanseSpot));
    }

    private void Run_Kefka_40004141()
    {
        var kefkaPos = new Placement(new Vector3(0.000f, 0.000f, 0.000f), 0);
        if (standing is null) clock.Add(0f, () => kefka = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.KefkaP3, NameId: BNpcNameId.Kefka, Level: 100, Targetable: false, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.KefkaP3, Placement: new Placement(new Vector3(0.000f, 0.000f, 0.000f), 0.000f))));
        clock.Add(5.88f, () => kefka?.AddStatus(StatusId.Max, stacks: (ushort)506, overrideStacks: true));
        clock.Add(5.88f, () => kefka?.SetModelState((byte)0x05));
        clock.Add(5.88f, () => kefka?.SetPosition(kefkaPos));
        clock.Add(6.05f, () => kefka?.PlayActionTimeline(TimelineId.KefkaP3Show));
        
        clock.Add(12.21f, () => kefka?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        clock.Add(14.16f, () => kefka?.SetPosition(state.KefkaPosition[0].Apply(kefkaPos)));
        clock.Add(14.33f, () => kefka?.PlayActionTimeline(ActionTimelineId.WarpEnd2));
        
        clock.Add(16.39f, () => kefka?.Cast(state.SlapAttacks[0], animationLock: 6.1f));
        
        clock.Add(42.64f, () => kefka?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        clock.Add(44.60f, () => kefka?.SetPosition(state.KefkaPosition[1].Apply(kefkaPos)));
        clock.Add(44.76f, () => kefka?.PlayActionTimeline(ActionTimelineId.WarpEnd2));
        
        clock.Add(46.83f, () => kefka?.Cast(state.SlapAttacks[1], animationLock: 6.1f));
        
        clock.Add(70.06f, () => kefka?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        clock.Add(72.02f, () => kefka?.SetPosition(state.KefkaPosition[2].Apply(kefkaPos)));
        clock.Add(72.21f, () => kefka?.PlayActionTimeline(ActionTimelineId.WarpEnd2));
        
        clock.Add(74.25f, () => kefka?.Cast(ActionId.LookUponMeAndDespair, animationLock: 3.1f));
        clock.Add(79.38f, () => kefka?.SetModelState((byte)0x07));
        clock.Add(81.39f, () => kefka?.Cast(ActionId.StandUp_ToWall, animationLock: 4.1f));
        clock.Add(82.20f, () => kefka?.SetModelState((byte)0x05));
        
        clock.Add(106.61f, () => kefka?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        clock.Add(108.56f, () => kefka?.SetPosition(state.KefkaPosition[3].Apply(kefkaPos)));
        clock.Add(108.75f, () => kefka?.PlayActionTimeline(ActionTimelineId.WarpEnd2));
        
        clock.Add(114.81f, () => kefka?.Cast(state.SlapAttacks[2], animationLock: 6.1f));
        
        clock.Add(127.98f, () => kefka?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        clock.Add(130.02f, () => kefka?.SetPosition(state.KefkaPosition[4].Apply(kefkaPos)));
        clock.Add(130.18f, () => kefka?.PlayActionTimeline(ActionTimelineId.WarpEnd2));
        
        clock.Add(132.26f, () => kefka?.Cast(ActionId.LookUponMeAndDespair2, animationLock: 3.1f));
        clock.Add(137.40f, () => kefka?.SetModelState((byte)0x07));
        clock.Add(139.41f, () => kefka?.Cast(ActionId.StandUp_Levitate, animationLock: 4.1f));
        clock.Add(140.22f, () => kefka?.SetModelState((byte)0x06));
        
        clock.Add(145.52f, () => kefka?.Cast(ActionId.StompAMole_Cast, animationLock: 8.1f));
        clock.Add(152.13f, () => kefka?.SetModelState((byte)0x05));
    }

    private void Run_EventObj_1EC03D_40004163()
    {
        SimEventObject? eventObj_1EC03D_40004163 = null;
        clock.Add(6.04f, () => eventObj_1EC03D_40004163 = world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = EObjId.EarthCore, LayoutId = EObjId.EarthCoreLayoutId, TargetableStatus = 5, Arg2 = EObjId.EarthCoreArg2, Placement = new Placement(new Vector3(0f, 0f, 4f), 0.000f) }));
        clock.Add(140.13f, () => eventObj_1EC03D_40004163?.Despawn());
    }


    private void Run_Kefka_400040E5_1()
    {
        var center = new Placement(Vector3.Zero, 0f);
        clock.Add(23.25f, () => kefka?.CastFromHelper(UmadActions.SlapHappyFinalSlap, at: center));
        clock.Add(53.71f, () => kefka?.CastFromHelper(UmadActions.SlapHappyFinalSlap, at: center));
        clock.Add(121.69f, () => kefka?.CastFromHelper(UmadActions.SlapHappyFinalSlap, at: center));
    }

    private void RunSlapAttack(float time, int slapIndex, int kefkaIndex, int row)
    {
        var mul = state.SlapAttacks[slapIndex] == ActionId.SlapHappy_Left ? -1 : 1;
        var dir = state.KefkaPosition[kefkaIndex];
        var pos = dir.Apply(new Placement(new(10 * mul, 0, -10 + row*10), 0));
        clock.Add(time + row * 0.65f, () => kefka?.CastFromHelper(UmadActions.SlapHappySlap, at: pos));
    }

    private void Run_Kefka_400040E6_1()
    {
        for (int i = 0; i < 3; i++)
        {
            RunSlapAttack(22.14f, 0, 0, i);
            RunSlapAttack(52.59f, 1, 1, i);
            RunSlapAttack(120.57f, 2, 3, i);
        }
    }

    // From the centre, turned to the target as it fires.
    private void RunSlapCone(float time, int index, int row)
    {
        var targets = state.ConeTargets[index];
        if (row < targets.List.Length)
        {
            var target = targets.Get(row);
            var action = targets.List.Length == 1 ? UmadActions.ShockingImpact : UmadActions.ShockwaveCone;
            clock.Add(time, () => kefka?.CastFromHelper(action, LiveConeTarget(target), at: new Placement(Vector3.Zero, 0f)));
        }
    }

    // ConeTargets is rolled at start; if that pick has since died (usually to Implosion),
    // facing the corpse can sweep an unrelated live group. A boss never re-targets a corpse,
    // so retarget within the same role category, which shares the landing spot by design.
    private SimCharacter? LiveConeTarget(SimCharacter? target)
    {
        if (target is null || target.IsAlive() || target is not ISimPartyMember deadMember)
            return target;
        return party.ActiveMembers()
                    .FirstOrDefault(m => m is ISimPartyMember alive && SameRoleCategory(alive.Role, deadMember.Role))
               ?? target;
    }

    private static bool SameRoleCategory(PartyRole a, PartyRole b) => a.IsTank() == b.IsTank() && a.IsDps() == b.IsDps();
    
    private void Run_Kefka_400040E7_1()
    {
        for (int i = 0; i < 3; i++)
        {
            RunSlapCone(24.81f, 0, i);
            RunSlapCone(55.26f, 1, i);
            RunSlapCone(123.25f, 2, i);
        }
    }
    
    private List<Vector3> GenerateBlackHolePositions(int wave)
    {
        var inner = new Vector3(0f, 0f, -9f);
        var mid = new Vector3(state.MiniBlackHoleChirality * 5.17f, 0, 12.47f);
        var outer = new Vector3(0f, 0f, -17f);
        
        var passive = new List<Vector3>();
        var active = new List<Vector3>();
        for (int i = 0; i < 4; i++)
        {
            var dir = Direction.Cardinal[i].Rotate(state.MiniBlackHoleInitialAngle + wave);
            passive.Add(dir.Apply(inner));
            passive.Add(dir.Apply(mid));
               
            if (i > 0)
            {
                var activeDir = state.BlackHoleDirections[wave].Rotate(2*i);
                active.Add(activeDir.Apply(outer));
            }
        }
        return active.Concat(passive).ToList();
    }
    
    private void Run_Black_Hole_40004169()
    {
        for (int i = 0; i < 8; i++)
        {
            var index = i + 3; // skip active bh
            SimEnemy? black_Hole_40004169 = null;
            clock.Add(25.38f, () => black_Hole_40004169 = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.BlackHole, NameId: BNpcNameId.BlackHole, Level: 100, Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.BlackHole, Placement: FacingCentre(BlackHolePositions[0][index]))));
            clock.Add(40.41f, () => black_Hole_40004169?.FadeOut());
            
            clock.Add(55.86f, () => black_Hole_40004169 = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.BlackHole, NameId: BNpcNameId.BlackHole, Level: 100, Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.BlackHole, Placement: FacingCentre(BlackHolePositions[1][index]))));
            clock.Add(74.02f, () => black_Hole_40004169?.FadeOut());
            
            clock.Add(90.07f, () => black_Hole_40004169 = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.BlackHole, NameId: BNpcNameId.BlackHole, Level: 100, Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.BlackHole, Placement: FacingCentre(BlackHolePositions[2][index]))));
            clock.Add(108.27f, () => black_Hole_40004169?.FadeOut());
            
            clock.Add(123.83f, () => black_Hole_40004169 = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.BlackHole, NameId: BNpcNameId.BlackHole, Level: 100, Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.BlackHole, Placement: FacingCentre(BlackHolePositions[3][index]))));
            clock.Add(138.79f, () => black_Hole_40004169?.FadeOut());
        }
    }
    
    private void RunActiveBlackHole(Vector3 pos, float spawnTime, float tetherTime, float firstShotTime, int numberOfShots)
    {
        SimEnemy? black_Hole_40004166 = null;
        SimTether? tether = null;
        clock.Add(spawnTime, () => black_Hole_40004166 = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.BlackHole, NameId: BNpcNameId.BlackHole, Level: 100, Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.BlackHole, Placement: FacingCentre(pos))));
        clock.Add(tetherTime, () => tether = world.Tether(black_Hole_40004166!, End.Passable(), TetherId.GrabbyTether));
        
        var fadeOutDelay = 1.05f;
        var shootCooldown = 5.1f;
        for (int i = 0; i < numberOfShots; i++)
        {
            var shotTime = firstShotTime + i * shootCooldown;
            // A snap, not a turn: the beam follows the model's facing, and a turn at the boss rate
            // isn't done in 0.1 s.
            clock.Add(shotTime - 0.1f, () =>
            {
                if (black_Hole_40004166 is { } hole && tether?.B is { } holder)
                    hole.SetRotation(hole.Placement().Face(holder.Position).Rotation);
            });
            clock.Add(shotTime, () => ShootNothingness(black_Hole_40004166, tether?.B));
        }
        clock.Add(firstShotTime + shootCooldown * (numberOfShots - 1), () => tether?.Despawn());
        clock.Add(firstShotTime + shootCooldown * (numberOfShots - 1) + fadeOutDelay, () => black_Hole_40004166?.FadeOut());
    }

    private static Placement FacingCentre(Vector3 position) => new Placement(position, 0f).Face(Vector3.Zero);

    // A crust this shot spends queues a cleanse for Tick, which retail casts this long after the
    // shot. Whoever it left at Meanest Existence without a crust, and didn't kill, spent theirs.
    private const float CleanseDelayAfterSpentCrust = 1.55f;

    private static void ShootNothingness(SimEnemy? hole, SimCharacter? target) => hole?.Cast(UmadActions.Nothingness, target);

    private void QueueCleansesForSpentCrusts(ActionResolved resolved)
    {
        if (resolved.Action.ActionId != ActionId.Nothingness) return;
        var spent = resolved.Hits.Count(h => h.HasStatus(StatusId.MeanestExistence)
                                             && !h.HasStatus(StatusId.PrimordialCrust)
                                             && !resolved.Killed.Contains(h));
        if (spent > 0)
            world.Events.Add(CleanseDelayAfterSpentCrust, () => PrimodialCrustsToResolve += spent);
    }

    private void Run_Black_Hole_40004166()
    {
        RunActiveBlackHole(BlackHolePositions[0][2], 25.38f, 26.00f, 32.27f, 1);
        RunActiveBlackHole(BlackHolePositions[0][1], 25.38f, 32.27f, 39.33f, 1);
        RunActiveBlackHole(BlackHolePositions[0][0], 25.38f, 32.27f, 39.33f, 1);
        
        for (var i = 0; i < 3; i++)
        {
            RunActiveBlackHole(BlackHolePositions[1][i], 55.86f, 56.36f, 62.83f, 3);
            RunActiveBlackHole(BlackHolePositions[2][i], 90.07f, 90.77f, 97.12f, 3);
        }
        
        RunActiveBlackHole(BlackHolePositions[3][0], 123.83f, 124.33f, 130.60f, 1);
        RunActiveBlackHole(BlackHolePositions[3][1], 123.83f, 124.33f, 130.60f, 1);
        RunActiveBlackHole(BlackHolePositions[3][2], 123.83f, 130.60f, 137.67f, 1);
    }

    private void Run_BlackHoleObstacles()
    {
        // Black holes appear, then 1.5s later (1.5s before their damage window opens)
        // bots steer around them; obstacles clear when the wave despawns.
        RunBlackHoleObstacleWave(0, 26.67f, 41.33f);
        RunBlackHoleObstacleWave(1, 57.29f, 75.07f);
        RunBlackHoleObstacleWave(2, 91.45f, 109.12f);
        RunBlackHoleObstacleWave(3, 125.33f, 139.83f);
    }

    private void RunBlackHoleObstacleWave(int wave, float avoidStart, float avoidEnd)
    {
        clock.Add(avoidStart, () =>
        {
            foreach (var bh in BlackHolePositions[wave])
                world.Obstacles.Add(new CircleObstacle(new Vector2(bh.X, bh.Z), BlackHoleAvoidRadius));
        });
        clock.Add(avoidEnd, () => world.Obstacles.Clear());
    }


    private void Run_Kefka_400040E9_6()
    {
        // The caster stays at the centre, facing across the arena; the cast's ground location is
        // where the 100-long rect starts, half its length behind the caster.
        clock.Add(74.29f, () => kefka?.CastFromHelper(UmadActions.LookUponMeAndDespair, state.KefkaPosition[2].Apply(new Vector3(0.000f, 0.000f, -50.000f)),
            at: state.KefkaPosition[2].Apply(new Placement(Vector3.Zero, 0))));
        clock.Add(132.35f, () => kefka?.CastFromHelper(UmadActions.LookUponMeAndDespair, state.KefkaPosition[4].Apply(new Vector3(0.000f, 0.000f, -50.000f)),
            at: state.KefkaPosition[4].Apply(new Placement(Vector3.Zero, 0))));
    }

    private void RunBlizzard(Vector3 from, float offset, PartyRole role)
    {
        clock.Add(offset, () =>
        {
            if (party.Get(role) is { } member)
                state.ScenarioObjects.Exdeath?.CastFromHelper(UmadActions.BlizzardIII, member.Position, at: new Placement(from, 0f));
        });
    }

    private void Run_Exdeath_400040E2()
    {
        for (int i = 0; i < 8; i++)
            RunBlizzard(new Vector3(-9.900f, 0.000f, 9.900f), 146.68f, (PartyRole)i);
    }

    private void Run_Chaos_400040E1()
    {
        var from = new Placement(new Vector3(-4.452f, 0.200f, -5.299f), -2.220f);
        clock.Add(152.13f, () => state.ScenarioObjects.Chaos?.CastFromHelper(UmadActions.KnockDown, state.StackTargets.Get(0), at: from));
        clock.Add(157.67f, () => state.ScenarioObjects.Chaos?.CastFromHelper(UmadActions.KnockDown, state.StackTargets.Get(1), at: from));
    }


    private void Run_Exdeath_400040D8_1()
    {
        for(int i = 0; i < 8; i++)
            RunBlizzard(new Vector3(0.000f, 0.000f, -10.000f), 149.73f, (PartyRole)i);
    }

    private void RunStomp(float offset, int mul)
        => clock.Add(offset, () => kefka?.CastFromHelper(UmadActions.StompAMole, at: state.KefkaPosition[4].Apply(new Placement(new Vector3(mul * 10, 0, 0), 0))));

    private void Run_Kefka_400040D6()
    {
        RunStomp(150.71f, -1);
        RunStomp(152.00f, 1);
        RunStomp(153.29f, -1);
        RunStomp(154.63f, 1);
    }

    public MpMessage? BuildReplayStateMessage()
        => LastState is { } s ? new AiReplayStateMessage(
            s.Roles.List, s.StackTargets.List, s.SlapAttacks.ToArray(),
            s.KefkaPosition.Select(d => d.RadiansFromNorth).ToArray(), s.ImplosionAttack,
            s.ThunderSet1, s.ThunderSet2)
        : null;

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not AiReplayStateMessage msg) return null;
        var shadowState = UmadP3BlackHoleState.FromNetworkReplay(
            replayWorld, msg.Roles, msg.StackTargets, msg.SlapAttacks, msg.KefkaPositionRadians, msg.ImplosionAttack,
            msg.ThunderSet1, msg.ThunderSet2);
        ((IScenarioAi<UmadP3BlackHoleState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }

    // Chaos/Exdeath may not be replicated yet when StartReplay runs.
    public void RefreshLiveHandles(object shadowStateObj, IReadOnlyDictionary<int, SimEnemy> peerEnemies)
    {
        if (shadowStateObj is not UmadP3BlackHoleState shadowState) return;
        shadowState.ScenarioObjects.Chaos ??= peerEnemies.Values.FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.ChaosP3);
        shadowState.ScenarioObjects.Exdeath ??= peerEnemies.Values.FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.Exdeath);
    }

    // A peer's bot steers round the black holes its client shows, while they stand.
    public void RebuildPeerObstacles(ObstacleField obstacles, IReadOnlyDictionary<int, SimEnemy> peerEnemies, IReadOnlyDictionary<int, SimEventObject> peerEventObjects, SimCharacter? localPlayer)
    {
        foreach (var blackHole in peerEnemies.Values)
            if (blackHole.BNpcBaseId == BNpcBaseId.BlackHole)
                obstacles.Add(new CircleObstacle(new Vector2(blackHole.Position.X, blackHole.Position.Z), BlackHoleAvoidRadius));
    }

    // The battle talk names its speaker by entity id.
    private void PlayKefkaLine(uint line)
    {
        if (kefka is { } boss) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, BNpcNameId.Kefka, boss.EntityId);
    }
}
