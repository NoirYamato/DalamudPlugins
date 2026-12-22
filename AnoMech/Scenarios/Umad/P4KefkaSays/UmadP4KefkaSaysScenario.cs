using AnoMech.Core.EnemyActions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using AnoMech.Multiplayer;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P4KefkaSays;

// Auto-generated body from tools/parser.py --code, rehomed into the canonical layout.
// Player id -> role (first-seen order in the window):
//   10066D86 MT, 100AC8F1 OT, 100AE96C H1, 100702A3 H2,
//   10018AEA M1, 100AF82E M2, 100A7A8F R1, 1009061B C.
public sealed class UmadP4KefkaSaysScenario : IMultiplayerReplayable
{
    public string Name => "Kefka Says";
    public IPhase Phase => UmadZone.P4;
    public bool SupportsMultiplayer => true;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly UmadP4KefkaSaysSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats =>
    [
        new UmadP4KefkaSaysAi(UmadP4KefkaSaysAi.GazeLayout.SupportsNorthDpsSouth),
        new UmadP4KefkaSaysAi(UmadP4KefkaSaysAi.GazeLayout.CentreLane),
    ];

    private static readonly float[] AutosAt = [1.36f, 9.41f, 17.45f, 20.49f, 23.53f, 31.57f, 34.61f, 37.64f, 40.68f, 48.76f, 73.20f, 81.24f, 84.28f, 100.41f, 103.45f, 113.51f, 116.51f, 119.54f];

    private UmadP4KefkaSaysState state = null!;
    private SimWorld world = null!;
    private SimParty party = null!;
    private SimEnemy? kefka, neoExdeath, chaos;
    private PhaseClock clock = null!;
    private readonly HashSet<PartyRole> struckByTheOtherLight = [];

    // A whole phase has Kefka standing already and swings him itself, and he doesn't end on his enrage.
    private UmadBoss? standing;

    // The current run's randomized per-run assignments, exposed so
    // MultiplayerManager can read them after a host Start and broadcast them --
    // lets a peer's local "debug: bot controls my character" mode replay the
    // same choreography a host-side bot in that role would produce. Mirrors
    // UmadP3BlackHoleScenario.LastState.
    public UmadP4KefkaSaysState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
        => Play(worldParam, new UmadP4KefkaSaysState(worldParam.Rng, worldParam.Party, settingsWindow.Overrides),
            selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<UmadP4KefkaSaysState>)AiStrats[idx] : null, null);

    // Plays from the moment it is called, `startsAt` being where on its own clock that is; without `standingParam` it sets
    // its own stage.
    internal void Play(SimWorld worldParam, UmadP4KefkaSaysState rolled, IScenarioAi<UmadP4KefkaSaysState>? ai, UmadBoss? standingParam, float startsAt = 0f)
    {
        world = worldParam;
        party = worldParam.Party;
        state = rolled;
        LastState = state;
        standing = standingParam;
        clock = new PhaseClock(world.Events, startsAt);
        struckByTheOtherLight.Clear();
        ai?.Run(state, world);

        Run_Kefka_40004142();
        Run_Neo_Exdeath_400041A4();
        Run_Chaos_400041A5();
        Run_Kefka_400040E5_1();
        Run_Kefka_400040E6_1();
        Run_Chaos_400040E3_1();
        Run_Neo_Exdeath_400040E7_1();
        Run_Neo_Exdeath_400040E8_2();
        Run_Neo_Exdeath_400040E9_2();
        Run_Chaos_400040E2_2();
        Run_Neo_Exdeath_400040E9_5();
        Run_InstanceEvents();
        Run_OtherDebuffs();
        Run_AccelerationBomb();
    }

    private void At(float time, Action action) => clock.Add(time, action);

    // Scheduled by host and peer alike, so each client fakes its own tank's LB3 gauge.
    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        instanceWorld.Party.LimitBreak.Set(3f);
    }

    private void Run_InstanceEvents()
    {
        // [1.36s] 33|800375D2|80000027|1F|02|1BDB|40004142|5f5214a2bc97cd97
        At(1.45f, () => PlayKefkaLine(0x1F));
        // [9.50s] 33|800375D2|80000027|20|02|1BDB|40004142|f8e7da06e555fe6f
        At(9.50f, () => PlayKefkaLine(0x20));
        // [103.36s] 33|800375D2|80000027|04|02|1BDB|40004142|33182e2038e021ee
        At(103.36f, () => PlayKefkaLine(0x4));
    }

    private void Run_OtherDebuffs()
    {
        ushort[] debuffs = [StatusId.AccelerationBomb, StatusId.AccelerationBomb, StatusId.ForkedLightning, StatusId.CompressedWater];

        foreach (var (wave, at, bombs, elements, shriek) in new[]
        {
            (state.Wave1, 20.36f, new[] { 51f, 76f }, state.Wave1First ? 51f : 76f, 60f),
            (state.Wave2, 35.28f, new[] { 61f, 36f }, state.Wave1First ? 61f : 36f, 69f),
        })
        {
            for (var i = 0; i < 8; i++)
            {
                var (holder, slot) = (i, i % 4);
                Give(at, slot < 2 ? bombs[slot] : elements, lasts => wave.Get(holder)?.AddStatus(debuffs[slot], lasts));
                if (slot == 0) Give(at, shriek, lasts => wave.Get(holder)?.AddStatus(StatusId.CursedShriek, lasts));
            }
        }

        var chaosCasts = state.ChaosMysteries;
        Give(27.28f, chaosCasts[0].Cast.DurationFirst, lasts => party.ForEachActive(c => c.AddStatus(chaosCasts[0].Cast.Status, lasts)));
        Give(40.99f, chaosCasts[1].Cast.DurationSecond, lasts => party.ForEachActive(c => c.AddStatus(chaosCasts[1].Cast.Status, lasts)));

        ushort[] debuffsw3 = [state.ShownBeyondDeath, StatusId.AllaganField];
        float[] durationw3 = [state.Wave3True ? 14f : 15f, 15f];
        At(51.67f, () => state.Wave3.ForEach((i, c) => c.AddStatus(debuffsw3[i%2], durationw3[i%2])));
        At(51.67f, () => state.Wave3.ForEach((i, c) => c.AddStatus(state.Wound(i))));
        At(66.64f, () => party.ForEachActive(c => c.RemoveStatus(StatusId.WhiteWound)));
        At(66.64f, () => party.ForEachActive(c => c.RemoveStatus(StatusId.BlackWound)));
    }

    // A run that starts once a debuff is out gives what is left of it.
    private void Give(float at, float lasts, Action<float> give)
    {
        if (clock.Plays(at)) At(at, () => give(lasts));
        else if (at + lasts > clock.StartsAt) At(clock.StartsAt, () => give(at + lasts - clock.StartsAt));
    }

    private void Run_AccelerationBomb()
    {
        // Acceleration Bomb is a "don't move" debuff, but Kefka Says: that wave's lie can flip it
        // to "must move". At detonation the local player dies if they did the wrong thing. The
        // player's bomb is from whichever wave tagged their role at an AccelerationBomb slot
        // (debuffs[0]/[1]); Wave2 (35.28) re-stamps over Wave1 (20.36), so Wave2 wins. Each bomb's
        // lie is its source wave's truth (Wave1 -> Wave1True, Wave2 -> Wave2True). Times mirror
        // Run_OtherDebuffs (apply + duration).
        int w1 = Array.IndexOf(state.Wave1.List, party.PlayerRole) % 4;
        int w2 = Array.IndexOf(state.Wave2.List, party.PlayerRole) % 4;

        if (w2 == 0)      At(96.28f, () => ResolveAccelerationBomb(state.Wave2True)); // 35.28+61
        else if (w2 == 1) At(71.28f, () => ResolveAccelerationBomb(state.Wave2True)); // 35.28+36
        else if (w1 == 0) At(71.36f, () => ResolveAccelerationBomb(state.Wave1True)); // 20.36+51
        else if (w1 == 1) At(96.36f, () => ResolveAccelerationBomb(state.Wave1True)); // 20.36+76
    }

    private void ResolveAccelerationBomb(bool real)
    {
        var player = party.Player;
        if (player == null || !player.IsAlive()) return;
        // Unconditional so a survival shows up in the dump too -- otherwise there's
        // no way to tell "the fix worked" from "this run's bomb never resolved".
        DiagnosticLog.Info($"[AccelerationBomb] real={real} IsActing={player.IsActing} IsMoving={player.IsMoving} role={player.Role} pos=({player.Position.X:F1},{player.Position.Z:F1}).");
        // real (honest) -> must be still, die if acting; fake (lie) -> must move, die if still.
        if (real ? player.IsActing : !player.IsActing)
            neoExdeath?.CastFromHelper(UmadActions.DeathBomb, player);
    }

    // UNVERIFIED: a debuff left uncleansed, and either one lost to its holder's death.
    private void ResolveBeyondDeathAndAllaganField(StatusLost lost)
    {
        if (lost.StatusId == state.BeyondDeathStatus && lost.Reason == StatusLossReason.Expired)
        {
            if (lost.Holder is not ISimPartyMember member || !struckByTheOtherLight.Contains(member.Role))
                lost.Holder.DieOfStatus(lost.StatusId, "not cleansed");
        }
        else if (lost.StatusId == state.AllaganFieldStatus && lost.Reason != StatusLossReason.Removed)
            Surge(lost.Holder, wipes: lost.Reason == StatusLossReason.Died);
    }

    private void Surge(SimCharacter holder, bool wipes)
    {
        if (holder is not ISimPartyMember member || !state.Wave3.List.Contains(member.Role)) return;
        var at = new Placement(holder.Position, 0f);
        var surge = (state.Wave3True, wipes) switch
        {
            (true, false) => UmadActions.DeathSurge,
            (true, true) => UmadActions.DeathSurgeWipe,
            (false, false) => UmadActions.DeathSurgeLie,
            (false, true) => UmadActions.DeathSurgeLieWipe,
        };
        world.Events.Add(0.1f, () => neoExdeath?.CastFromHelper(surge, at: at));
    }

    // Under a lying Grand Cross nothing shows on a holder that they have been struck.
    public void OnActionResolved(ActionResolved resolved)
    {
        if (state.Wave3True || resolved.Action.ActionId is not (ActionId.WhiteAntilight or ActionId.BlackAntilight)) return;
        var white = resolved.Action.ActionId == ActionId.WhiteAntilight;
        foreach (var member in resolved.Hits.OfType<ISimPartyMember>())
            if (state.Wounds[Array.IndexOf(state.Wave3.List, member.Role)] != white) struckByTheOtherLight.Add(member.Role);
    }

    public void OnStatusLost(StatusLost lost) => ResolveBeyondDeathAndAllaganField(lost);

    public void Tick(float delta, float elapsed)
    {
    }

    private void Run_Kefka_40004142()
    {
        if (standing is null) StandAlone();
        else kefka = standing.Enemy;
        At(1.45f, () => kefka?.Cast(ActionId.KefkaSays, animationLock: 3.1f));
        At(9.59f, () => kefka?.Cast(ActionId.KefkaPoof, animationLock: 1.1f));
        At(10.93f, () => kefka?.AttachLockonVfx(state.Mystery[0].Blizzard.Lockon));
        At(10.93f, () => kefka?.AttachLockonVfx(state.Mystery[0].Lightning.Lockon));
        At(11.02f, () => kefka?.Cast(ActionId.MysteryMagic, animationLock: 3.1f));
        At(25.85f, () => kefka?.AttachLockonVfx(state.Mystery[1].Blizzard.Lockon));
        At(25.85f, () => kefka?.AttachLockonVfx(state.Mystery[1].Lightning.Lockon));
        At(25.94f, () => kefka?.Cast(ActionId.MysteryMagic, animationLock: 3.1f));
        At(40.99f, () => kefka?.AttachLockonVfx(state.Mystery[2].Blizzard.Lockon));
        At(40.99f, () => kefka?.AttachLockonVfx(state.Mystery[2].Lightning.Lockon));
        At(41.08f, () => kefka?.Cast(ActionId.MysteryMagic, animationLock: 3.1f));
        
        At(49.25f, () => kefka?.Cast(ActionId.KefkaRest, animationLock: 2.1f));
        At(53.05f, () => kefka?.SetModelState((byte)0x04));
        At(66.10f, () => kefka?.Cast(ActionId.KefkaUnrest, animationLock: 2.1f));
        At(66.91f, () => kefka?.SetModelState((byte)0x00));
        
        At(68.20f, () => kefka?.Cast(ActionId.ManaCharge, animationLock: 3.1f));
        At(72.00f, () => kefka?.AddStatus(StatusId.ManaCharge));
        
        At(74.37f, () => kefka?.AddStatus(StatusId.ThunderCharged));
        At(74.37f, () => kefka?.AttachLockonVfx(state.Mystery[3].Lightning.Lockon));
        At(74.45f, () => kefka?.Cast(ActionId.ThrummingThunderIII_Cast, animationLock: 3.1f));
        At(84.60f, () => kefka?.Cast(UmadActions.UltimaUpsurge));
        
        At(92.33f, () => kefka?.AddStatus(StatusId.BlizzardCharged));
        At(92.33f, () => kefka?.AttachLockonVfx(state.Mystery[3].Blizzard.Lockon));
        At(92.41f, () => kefka?.Cast(ActionId.BlizzardIIIBlowout_Cast, animationLock: 3.1f));
        At(98.13f, () => kefka?.RemoveStatus(StatusId.ManaCharge));
        
        At(103.54f, () => kefka?.AttachLockonVfx(state.ManaReleaseBlizzardLockon));
        At(103.54f, () => kefka?.AttachLockonVfx(state.ManaReleaseLightningLockon));
        At(103.63f, () => kefka?.Cast(ActionId.ManaRelease, animationLock: 3.1f));
        At(111.56f, () => kefka?.RemoveStatus(StatusId.BlizzardCharged));
        At(111.56f, () => kefka?.RemoveStatus(StatusId.ThunderCharged));
    }

    private void StandAlone()
    {
        At(0f, () => kefka = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Kefka, NameId: BNpcNameId.Kefka, Level: 100, Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.KefkaP4, Placement: new Placement(new Vector3(0.000f, 0.000f, 0.000f), 3.140f))));
        foreach (var at in AutosAt) At(at, () => kefka?.Cast(UmadActions.AutoAttack, party.Get(PartyRole.MainTank)));
        At(119.90f, () => kefka?.SetTargetable(false));
        At(119.94f, () => PlayKefkaLine(0x21));
        At(120.03f, () => kefka?.Cast(ActionId.LightOfJudgment_Enrage, animationLock: 3.1f));
    }

    private void Run_Neo_Exdeath_400041A4()
    {
        var shown = clock.StartsAt > 6.46f;
        At(MathF.Max(0f, clock.StartsAt), () => neoExdeath = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.NeoExdeath, NameId: BNpcNameId.NeoExdeath, Level: 100, Targetable: false, EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: shown ? SpawnVisibility.Visible : SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.NeoExdeath, Placement: shown ? new Placement(new Vector3(14.142f, 0.000f, -14.142f), -0.785f) : new Placement(new Vector3(20.000f, 0.000f, 0.000f), -1.570f))));
        At(6.32f, () => neoExdeath?.SetPosition(new Placement(new Vector3(14.142f, 0.000f, -14.142f), -0.785f)));
        At(6.46f, () => neoExdeath?.PlayActionTimeline(TimelineId.NeoExdeathShow));
        
        At(11.28f, () => neoExdeath?.AddStatus(StatusId.KefkaLiesVfx, stacks: state.Wave1TrueVal, overrideStacks: true));
        At(11.37f, () => neoExdeath?.Cast(UmadActions.GrandCross));
        At(21.82f, () => neoExdeath?.RemoveStatus(StatusId.KefkaLiesVfx));
        At(26.21f, () => neoExdeath?.AddStatus(StatusId.KefkaLiesVfx, stacks: state.Wave2TrueVal, overrideStacks: true));
        At(26.30f, () => neoExdeath?.Cast(UmadActions.GrandCross));
        At(36.81f, () => neoExdeath?.RemoveStatus(StatusId.KefkaLiesVfx));
        // The Flood's start is inside this cast, whose truth has to show there too.
        At(MathF.Max(41.17f, clock.StartsAt + 0.4f), () => neoExdeath?.AddStatus(StatusId.KefkaLiesVfx, stacks: state.Wave3TrueVal, overrideStacks: true));
        At(41.26f, () => neoExdeath?.Cast(UmadActions.GrandCross));
        At(51.76f, () => neoExdeath?.RemoveStatus(StatusId.KefkaLiesVfx));
        
        At(53.28f, () => neoExdeath?.PlayActionTimeline(ActionTimelineId.WarpStart));
        At(55.25f, () => neoExdeath?.SetPosition(state.NeoExdeathDirection.Apply(new Placement(new Vector3(0, 0, -20), 0))));
        At(55.58f, () => neoExdeath?.PlayActionTimeline(TimelineId.NeoExdeathShow));
        
        At(57.30f, () => neoExdeath?.AddStatus(StatusId.KefkaLiesVfx, stacks: state.Wave4TrueVal, overrideStacks: true));
        At(57.39f, () => neoExdeath?.Cast(state.Antilights[0].ResolveFloodAction, animationLock: 3.1f));
        
        At(63.10f, () => neoExdeath?.RemoveStatus(StatusId.KefkaLiesVfx));
        At(65.52f, () => neoExdeath?.PlayActionTimeline(ActionTimelineId.WarpStart));
    }

    private void Run_Chaos_400041A5()
    {
        At(MathF.Max(0f, clock.StartsAt), () => chaos = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Chaos, NameId: BNpcNameId.Chaos, Level: 100, Targetable: false, EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.ChaosP4, Placement: new Placement(new Vector3(-18.000f, 0.000f, 0.000f), 1.570f))));
        At(6.37f, () => chaos?.SetPosition(new Placement(new Vector3(-12.728f, 0.000f, -12.728f), 0.785f)));
        At(6.46f, () => chaos?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        
        At(16.42f, () => chaos?.AddStatus(StatusId.KefkaLiesVfx, stacks: state.ChaosMysteries[0].StatusValue, overrideStacks: true));
        At(16.51f, () => chaos?.Cast(state.ChaosMysteries[0].Cast.Action, animationLock: 3.0f));
        At(26.24f, () => chaos?.RemoveStatus(StatusId.KefkaLiesVfx));
        At(31.35f, () => chaos?.AddStatus(StatusId.KefkaLiesVfx, stacks: state.ChaosMysteries[1].StatusValue, overrideStacks: true));
        At(31.43f, () => chaos?.Cast(state.ChaosMysteries[1].Cast.Action, animationLock: 3.0f));
        
        At(41.20f, () => chaos?.RemoveStatus(StatusId.KefkaLiesVfx));
        At(43.49f, () => chaos?.PlayActionTimeline(ActionTimelineId.WarpStart));
    }

    private void Run_Kefka_400040E5_1()
    {
        
        Placement[] placements = [
            new(new(24.75f,0f, -3.54f), -MathF.PI/4), 
            new(new(17.68f, 0f, -10.61f), -MathF.PI/4),
            new(new(10.61f, 0f, -17.68f), -MathF.PI/4),
            new(new(3.54f, 0, -24.75f), -MathF.PI/4)
        ];
        
        
        for (int i = 0; i < 4; i++)
        {
            float[] lightTiming = [11.02f, 25.94f, 41.08f, 74.45f, 110.63f];
            for (int k = 0; k < 5; k++)
            {
                var mystery = state.Mystery[k];
                var real = (i + mystery.LightningOffset) % 2 == 0;

                var location = placements[i].MulX(mystery.LightningOrientation).MulRot(mystery.LightningOrientation);
                if (real)
                    At(lightTiming[k], () => kefka?.CastFromHelper(mystery.Lightning.Damage, at: location));
                else if (mystery.Lightning.OmenAction != 0)
                    At(lightTiming[k], () => kefka?.CastFromHelper(mystery.Lightning.OmenAction, at: location, animationLock: 1.1f));
            }
        }
    }

    private void Run_Kefka_400040E6_1()
    {
        for (int i = 0; i < 4; i++)
        {
            var from = new Placement(Vector3.Zero, MathF.PI / 2 * i + MathF.PI / 4);
            float[] blizzTiming = [11.02f, 25.94f, 41.08f, 92.41f, 110.63f];
            for (int k = 0; k < 5; k++)
            {
                var mystery = state.Mystery[k];
                var real = (i + mystery.BlizzardOffset) % 2 == 0;
                if (real)
                    At(blizzTiming[k], () => kefka?.CastFromHelper(mystery.Blizzard.Damage, at: from));
                else if (mystery.Blizzard.OmenAction != 0)
                    At(blizzTiming[k], () => kefka?.CastFromHelper(mystery.Blizzard.OmenAction, at: from, animationLock: 1.1f));
            }
        }
    }

    private void Run_Chaos_400040E3_1()
    {
        var center = new Placement(Vector3.Zero, 0f);
        At(16.51f, () => chaos?.CastFromHelper(state.ChaosMysteries[0].Cast.Raidwide, at: center));
        At(31.43f, () => chaos?.CastFromHelper(state.ChaosMysteries[1].Cast.Raidwide, at: center));
    }


    private void Run_Neo_Exdeath_400040E7_1()
    {
        At(57.39f, () => neoExdeath?.CastFromHelper(UmadActions.EdgeOfDeath, at: state.NeoExdeathDirection.Apply(new Placement(new Vector3(0, 0, -20), 0))));
    }

    private void ResolveAntilight(MysteryAntilight mystery, float offset)
        => At(57.39f, () => neoExdeath?.CastFromHelper(mystery.Action,
            at: state.NeoExdeathDirection.Apply(new Placement(new Vector3(offset, 0.000f, -20f), 0f))));

    private void Run_Neo_Exdeath_400040E8_2() => ResolveAntilight(state.Antilights[0], -9.5f);

    private void Run_Neo_Exdeath_400040E9_2() => ResolveAntilight(state.Antilights[1], 9.5f);

    private void Run_Chaos_400040E2_2()
    {
        for (int i = 0; i < 8; i++)
        {
            PartyRole role = (PartyRole)i;
            At(87.36f, () => chaos?.CastFromHelper(state.InfernoMystery.Solution, at: party.Get(role)!.Placement()));
            At(110.07f, () => chaos?.CastFromHelper(state.TsunamiMystery.Solution, at: party.Get(role)!.Placement()));
        }
    }

    private void Run_Neo_Exdeath_400040E9_5()
    {
        for (int i = 0; i < 4; i++)
        {
            var targetId = i * 2 + 1 + (i+1) % 2;
            var shriekTargetId = i * 4;
            
            var bolt = i % 2 == 0;
            var first = DeathElement(bolt, stack: bolt ^ state.ElemTrue[0]);
            var second = DeathElement(bolt, stack: bolt ^ state.ElemTrue[1]);

            At(71.37f, () => neoExdeath?.CastFromHelper(first, state.ElemRoles[0].Get(targetId), at: state.ElemRoles[0].Get(targetId)!.Placement()));
            if (i < 2)
                At(80.49f, () => neoExdeath?.CastFromHelper(DeathShriek(state.Wave1True), at: new Placement(state.Wave1.Get(shriekTargetId)!.Position, 0f)));
            At(96.48f, () => neoExdeath?.CastFromHelper(second, state.ElemRoles[1].Get(targetId), at: new Placement(state.ElemRoles[1].Get(targetId)!.Position, 0f)));
            if (i < 2)
                At(104.39f, () => neoExdeath?.CastFromHelper(DeathShriek(state.Wave2True), at: new Placement(state.Wave2.Get(shriekTargetId)!.Position, 0f)));
        }
    }

    private static EnemyAction DeathElement(bool bolt, bool stack) => (bolt, stack) switch
    {
        (true, true) => UmadActions.DeathBoltStack,
        (true, false) => UmadActions.DeathBoltSpread,
        (false, true) => UmadActions.DeathWaveStack,
        (false, false) => UmadActions.DeathWaveSpread,
    };

    private static EnemyAction DeathShriek(bool real) => real ? UmadActions.DeathShriekLookAway : UmadActions.DeathShriekLookAt;

    public MpMessage? BuildReplayStateMessage()
        => LastState is { } s ? new P4AiReplayStateMessage(
            s.Mystery.Select(m => m.BlizzardOffset).ToArray(),
            s.Mystery.Select(m => m.LightningOffset).ToArray(),
            s.Mystery.Select(m => m.LightningOrientation).ToArray(),
            s.Wave1First, s.Wave1.List, s.Wave1True,
            s.Wave2.List, s.Wave2True,
            s.InfernoMystery.IsTrue, s.TsunamiMystery.IsTrue,
            s.Wave3.List, s.Wounds,
            s.Antilights[0].Antilight == Antilight.White,
            s.NeoExdeathDirection.RadiansFromNorth)
        : null;

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not P4AiReplayStateMessage msg) return null;
        var shadowState = UmadP4KefkaSaysState.FromNetworkReplay(
            replayWorld.Party, msg.MysteryBlizzardOffset, msg.MysteryLightningOffset, msg.MysteryLightningOrientation,
            msg.Wave1First, msg.Wave1, msg.Wave1True, msg.Wave2, msg.Wave2True,
            msg.InfernoIsTrue, msg.TsunamiIsTrue, msg.Wave3, msg.Wounds,
            msg.Antilight0IsWhite, msg.NeoExdeathDirectionRadians);
        ((IScenarioAi<UmadP4KefkaSaysState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }

    // The battle talk names its speaker by entity id.
    private void PlayKefkaLine(uint line)
    {
        if (kefka is { } boss) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, BNpcNameId.Kefka, boss.EntityId);
    }
}
