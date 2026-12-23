using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Multiplayer;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P3Nidhogg;

// DSR P3 from Nidhogg's arrival to his fall: Dive from Grace (three rounds of jumps, the towers they
// leave, and the Geirskogul lines each tower's clone aims at whoever is closest), the Drachenlance
// cleave, the four counted towers with the Soul Tether busters, then five swings, a second
// Drachenlance that always goes south, and the enrage he falls two seconds into.
public sealed class DsrP3NidhoggScenario : IMultiplayerReplayable, IStartsFromAPart
{
    public string Name => "Nidhogg";
    public IPhase Phase => DsrZone.P3;
    public bool SupportsMultiplayer => true;

    public IReadOnlyList<IScenarioAi> AiStrats =>
        [new DsrP3NidhoggAi(DsrP3NidhoggAi.ArrowFacing.East), new DsrP3NidhoggAi(DsrP3NidhoggAi.ArrowFacing.West)];

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly DsrP3NidhoggSettingsWindow settingsWindow = new();

    // His track begins this long before the run does, and stops as he falls.
    private const float MusicBeginsBefore = 0.84f;
    private const ushort NoMusic = 1;
    private float StartsAt => DsrP3NidhoggParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, DsrP3NidhoggParts.All));
    public float BgmSecondsAtStart => StartsAt + MusicBeginsBefore;

    private static readonly ushort[] OrderStatus = [StatusId.FirstInLine, StatusId.SecondInLine, StatusId.ThirdInLine];
    private static readonly uint[] OrderLockon = [LockonId.FirstInLine, LockonId.SecondInLine, LockonId.ThirdInLine];

    private SimWorld world = null!;
    private PhaseClock clock = null!;

    // The map effect that shows Hraesvelgr, lying in the background to the south from Nidhogg's arrival on, and the yell
    // Nidhogg gives with Dive from Grace's bar.
    private const byte Hraesvelgr = 8;
    private const uint HraesvelgrAppears = 0x00020001;
    private const uint HraesvelgrIsThere = 0x00010001;
    private const uint AllWillPerish = 13589;

    // Each clone turns to whoever is closest this long before its Geirskogul's bar, and for the last time this long before.
    private const float LinesTurnBefore = 1f;
    private const float LinesAimedBefore = 0.6f;

    private static readonly float[] SwingsAt =
        [10.13f, 13.25f, 16.37f, 65.68f, 68.80f, DsrP3NidhoggParts.LastSwingsAt, 95.43f, 98.56f, 101.68f, 104.80f];

    // When the burns of the last dive's towers and of the counted towers run out.
    private const float LastDiveBurnsUntil = 72.92f;
    private const float CountedTowersBurnUntil = 92.11f;

    private const float FallsAt = 115.15f;

    private const float DueSouth = 0f;
    // Out of sight 6.3 s after he falls. UNVERIFIED: how it looks.
    private const float CorpseFadesAfter = 4.6f;

    // Where the last dive's towers stand, and its clones after them, when a run starts past it.
    private static readonly Vector3[] LastDiveTowers = [new(-7.5f, 0f, 0f), new(0f, 0f, 7.5f), new(7.5f, 0f, 0f)];

    private const string ClippedByAJump = "clipped by someone else's jump and thrown into the wall; keep 5 y away from anyone jumping";

    private DsrP3NidhoggState state = null!;
    public DsrP3NidhoggState? LastState { get; private set; }
    // Edge-triggers BuildMidRunUpdateMessage.
    private int broadcastDiveTowerRounds;
    private DsrMistakes mistakes = null!;
    private HeardInvulnerabilities? heard;
    private DsrP3BackgroundBattle background = null!;
    private SimEnemy? nidhogg;
    private readonly List<SimEnemy> clones = new();
    private readonly Dictionary<PartyRole, SimEnemy> jumpClones = new();
    private readonly Dictionary<int, List<SimEnemy>> diveClones = new();
    private readonly List<SimEnemy> counterClones = new();

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP3NidhoggState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        clock = new PhaseClock(world.Events, state.StartsAt);
        LastState = state;
        mistakes = new DsrMistakes(world);
        heard?.Dispose();
        heard = new HeardInvulnerabilities(world);
        broadcastDiveTowerRounds = 0;
        background = new DsrP3BackgroundBattle(world);
        clones.Clear();
        jumpClones.Clear();
        diveClones.Clear();
        counterClones.Clear();
        world.EnforceArenaBoundary(new SquareArena(DsrConstants.Geometry.ArenaHalfWidth),
            who => who.HasStatus(StatusId.ThrownByAJump) ? ClippedByAJump : DsrZone.PastTheEdge);
        var strat = selectedAi is { } idx && idx < AiStrats.Count ? (DsrP3NidhoggAi)AiStrats[idx] : null;
        strat?.Run(state, world);
        if (state.StartsWith != DsrP3NidhoggPart.DiveFromGrace) world.Events.Add(0f, () => PickUpMidPhase(strat));

        clock.Add(0.00f, () => world.Map.BattleTalk(BNpcNameId.WanderingMinstrel, BattleTalkId.MinstrelBeforeNidhogg, 5000, style: BattleTalkStyle.Dark));
        clock.Add(0.50f, SpawnNidhogg);
        clock.Add(0.50f, () => SpawnClones([]));
        clock.Add(1.13f, () => world.Map.AddEffect(HraesvelgrAppears, Hraesvelgr));
        clock.Add(1.13f, background.Arrive);
        background.SwingUntil(clock, FallsAt);
        clock.Add(3.00f, () => nidhogg?.Cast(ActionId.FinalChorus, animationLock: 5.1f));
        clock.Add(3.00f, () => nidhogg?.SetVisibleInEnemyList(true));
        clock.Add(3.37f, () => nidhogg?.SetTarget(MainTank, follow: false));
        clock.Add(3.98f, () => nidhogg?.VoiceLine(VoiceLineId.NidhoggArrives));
        clock.Add(3.98f, () => nidhogg?.BattleTalk(BattleTalkId.NidhoggArrives, 4000));
        clock.Add(5.28f, () => nidhogg?.SetTargetable(true));
        clock.Add(5.32f, () => nidhogg?.CastFromHelper(Actions.FinalChorus));
        clock.Add(8.05f, () => nidhogg?.Face(MainTank));
        clock.Add(10.00f, () => nidhogg?.BattleTalk(BattleTalkId.NidhoggTaunt, 4000));
        foreach (var at in SwingsAt) clock.Add(at, AutoAttack);

        clock.Add(18.42f, () => nidhogg?.VoiceLine(VoiceLineId.DiveFromGrace));
        clock.Add(18.42f, () => NpcYells.Say(AllWillPerish, BNpcNameId.Nidhogg, "Nidhogg"));
        clock.Add(18.51f, () => nidhogg?.Cast(ActionId.DiveFromGrace, animationLock: 2.1f));
        clock.Add(18.51f, MarkOrders);
        clock.Add(24.27f, MarkJumps);
        clock.Add(25.65f, () => CastGnashAndLash(0));
        clock.Add(33.16f, () => PlaceJumpClones(1));
        clock.Add(33.32f, () => Jump(1));
        clock.Add(33.48f, () => EyeOfTheTyrant(1));
        clock.Add(36.94f, () => Wheel(0));
        clock.Add(37.28f, () => MoveDiveClonesToTowers(1));
        clock.Add(37.42f, () => RaiseDiveTowers(1));
        clock.Add(39.98f, () => Wheel(1));
        GeirskogulFrom(42.53f, () => diveClones[1]);
        clock.Add(43.23f, () => PlaceJumpClones(2));
        clock.Add(43.33f, () => Jump(2));
        clock.Add(47.15f, () => CastGnashAndLash(1));
        clock.Add(47.29f, () => MoveDiveClonesToTowers(2));
        clock.Add(47.43f, () => RaiseDiveTowers(2));
        clock.Add(49.13f, () => Hide(diveClones[1]));
        GeirskogulFrom(52.54f, () => diveClones[2]);
        clock.Add(54.22f, () => PlaceJumpClones(3));
        clock.Add(54.33f, () => Jump(3));
        clock.Add(54.99f, () => EyeOfTheTyrant(3));
        clock.Add(58.28f, () => MoveDiveClonesToTowers(3));
        clock.Add(58.42f, () => RaiseDiveTowers(3));
        clock.Add(58.46f, () => Wheel(2));
        clock.Add(59.14f, () => Hide(diveClones[2]));
        clock.Add(61.47f, () => Wheel(3));
        GeirskogulFrom(63.54f, () => diveClones[3]);

        clock.Add(64.63f, () => nidhogg?.KeepFacing(MainTank));
        clock.Add(69.88f, FaceFirstDrachenlanceTarget);
        clock.Add(DsrP3NidhoggParts.DrachenlanceAt, () => nidhogg?.Cast(ActionId.Drachenlance, animationLock: 2.1f));
        clock.Add(70.09f, () => Hide(diveClones[3]));
        clock.Add(70.17f, () => nidhogg?.CastFromHelper(Actions.DrachenlanceCleave));
        clock.Add(74.93f, PlaceCounterClones);
        clock.Add(75.11f, RaiseCounterTowers);
        clock.Add(75.20f, () => nidhogg?.KeepFacing(MainTank));
        clock.Add(80.05f, TetherSouls);
        clock.Add(81.72f, () => ListInEnemyList(counterClones));
        GeirskogulFrom(82.72f, UntetheredCounterClones);
        clock.Add(87.18f, SoulTether);
        clock.Add(89.25f, () => Hide(counterClones));

        clock.Add(108.00f, TurnSouth);
        clock.Add(108.09f, () => nidhogg?.Cast(ActionId.Drachenlance, animationLock: 2.1f));
        clock.Add(108.16f, () => nidhogg?.CastFromHelper(Actions.DrachenlanceCleaveDueSouth, at: new Placement(nidhogg.Position, DueSouth)));
        clock.Add(113.10f, () => nidhogg?.Cast(ActionId.RevengeOfTheHorde));
        clock.Add(FallsAt, () => nidhogg?.Defeat(CorpseFadesAfter));
    }

    // Each player's own client stops its music, on its own setting of where the run starts.
    public void RunInstanceEvents(SimWorld instanceWorld)
        => instanceWorld.Events.Add(FallsAt - StartsAt, () => instanceWorld.SwitchBgm(NoMusic));

    public void Tick(float delta, float elapsed) => mistakes.Tick();

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action.ActionId == ActionId.DarkdragonDive) TakeTower(resolved, needs: 1);
        else if (Array.IndexOf(ActionId.DarkdragonDiveForSoakers, resolved.Action.ActionId) is >= 0 and var i) TakeTower(resolved, needs: i + 1);
    }

    private void TakeTower(ActionResolved tower, int needs)
    {
        Towers.ResolveTower(world, tower, tower.Action.ActionId, Actions.DarkdragonDiveFail, needs);
        if (tower.Hits.Count < needs)
            world.Fail($"the {Side(tower.Origin.Position)} tower needed {needs} and had {(tower.Hits.Count == 0 ? "nobody" : tower.Hits.Count)} in it");
    }

    private static readonly string[] Sides = ["north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west"];

    private static string Side(Vector3 spot) => Sides[((int)MathF.Round(Compass.BearingOf(spot) / (MathF.PI / 4f)) + 8) % 8];

    // Start from (a NoirMech addition) past Dive from Grace: each seat where the strat's last move before the start sent
    // it, Nidhogg in and up on the main tank, facing it, his clones unseen but for the last dive's, which have yet to leave
    // their towers, and the burns not yet run out: of that dive's towers on who soaked them, or of the counted towers on
    // everybody.
    private void PickUpMidPhase(DsrP3NidhoggAi? strat)
    {
        var spots = strat?.StartSpots();
        foreach (var (role, slot) in PerRole.All.Select((role, slot) => (role, slot)))
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            member.TeleportTo(spots?[slot] is { } spot
                ? new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero)
                : new Placement(Vector3.Zero, MathF.PI));
        }
        world.Map.AddEffect(HraesvelgrIsThere, Hraesvelgr);
        background.Arrive();
        SpawnNidhogg();
        IReadOnlyList<Vector3> standing = state.StartsWith == DsrP3NidhoggPart.Drachenlance ? LastDiveTowers : [];
        SpawnClones(standing);
        foreach (var order in new[] { 1, 2, 3 }) diveClones[order] = order == 3 ? clones.Take(standing.Count).ToList() : [];
        ListInEnemyList(diveClones[3]);
        nidhogg?.SetVisibleInEnemyList(true);
        nidhogg?.SetTarget(MainTank, follow: false);
        nidhogg?.SetTargetable(true);
        nidhogg?.KeepFacing(MainTank);
        var (burning, until) = state.StartsWith == DsrP3NidhoggPart.LastStand
            ? (PerRole.All, CountedTowersBurnUntil)
            : (strat?.LastDiveSoakers() ?? [], LastDiveBurnsUntil);
        foreach (var role in burning)
            if (world.Party.Get(role) is { } member && member.IsAlive())
                member.AddStatus(StatusId.FireResistanceDownII, until - state.StartsAt);
    }

    // Hidden until Final Chorus's own animation brings him in; a later start (Start from) finds him in already.
    private void SpawnNidhogg()
    {
        var inAlready = state.StartsWith != DsrP3NidhoggPart.DiveFromGrace;
        var middle = new Placement(Vector3.Zero, DueSouth);
        nidhogg = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.NidhoggP3,
            NameId: BNpcNameId.Nidhogg,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Manual,
            Visibility: inAlready ? SpawnVisibility.Visible : SpawnVisibility.HiddenUntilShown,
            Placement: inAlready && MainTank is { } tank ? middle.Face(tank.Position) : middle,
            LayoutId: LayoutId.NidhoggP3,
            Appearance: Appearance.Nidhogg,
            Statuses: [new SpawnStatus(StatusId.HeartOfMan)]));
    }

    // Every jump and tower is one of these seven, teleported into place: the client drops what a
    // freshly spawned actor is sent. Each is seen only in its own actions' animations, but for one `standing` at a tower
    // already, whose line went off outwards.
    private void SpawnClones(IReadOnlyList<Vector3> standing)
    {
        for (var i = 0; i < 7; i++)
        {
            Vector3? at = i < standing.Count ? standing[i] : null;
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.NidhoggClone,
                    NameId: BNpcNameId.Nidhogg,
                    Level: Level,
                    Targetable: false,
                    EnemyList: EnemyListMode.Manual,
                    Visibility: at is null ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible,
                    Placement: at is { } tower ? new Placement(tower, 0f).Face(2f * tower) : new Placement(new Vector3(23f, 0f, 4f), 0f),
                    LayoutId: LayoutId.NidhoggClone,
                    Appearance: Appearance.Nidhogg)) is { } clone)
                clones.Add(clone);
        }
    }

    // The highest-numbered clone not already out, as retail picks them.
    private SimEnemy? FreeClone() => clones.LastOrDefault(clone =>
        !jumpClones.ContainsValue(clone) && !diveClones.Values.Any(round => round.Contains(clone)) && !counterClones.Contains(clone));

    private SimCharacter? MainTank => world.Party.Get(PartyRole.MainTank);

    private void AutoAttack()
    {
        if (MainTank is { } tank && tank.IsAlive()) nidhogg?.Cast(Actions.AutoAttack, tank);
    }

    private void MarkOrders()
    {
        foreach (var (role, order) in state.Order)
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            member.AddStatus(OrderStatus[order - 1]);
            member.AttachLockonVfx(OrderLockon[order - 1]);
        }
    }

    private void MarkJumps()
    {
        foreach (var (role, kind) in state.Jump)
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            member.AddStatus(JumpStatus(kind), state.Order[role] switch { 1 => 9f, 2 => 19f, _ => 30f });
        }
    }

    private static ushort JumpStatus(JumpKind kind) => kind switch
    {
        JumpKind.Forward => StatusId.SpineshatterDiveTarget,
        JumpKind.Backward => StatusId.ElusiveJumpTarget,
        _ => StatusId.HighJumpTarget,
    };

    private static EnemyAction JumpAction(JumpKind kind) => kind switch
    {
        JumpKind.Forward => Actions.DarkSpineshatterDive,
        JumpKind.Backward => Actions.DarkElusiveJump,
        _ => Actions.DarkHighJump,
    };

    private void CastGnashAndLash(int cast)
        => nidhogg?.Cast(state.OutFirst[cast] ? ActionId.GnashAndLash : ActionId.LashAndGnash, animationLock: 0.2f);

    // The jump lands where the jumper stands as its clone is placed, facing their way, or away from
    // them for Elusive Jump.
    private void PlaceJumpClones(int order)
    {
        foreach (var role in state.InOrder(order))
            if (world.Party.Get(role) is { } member && member.IsAlive() && FreeClone() is { } clone)
            {
                var turn = state.Jump[role] == JumpKind.Backward ? MathF.PI : 0f;
                clone.TeleportTo(new Placement(member.Position, member.Rotation + turn));
                jumpClones[role] = clone;
            }
    }

    // The jump's clone stays for its tower: where it landed, or 14y ahead of it for an arrow.
    private void Jump(int order)
    {
        var dives = diveClones[order] = new List<SimEnemy>();
        var towers = state.DiveTowers[order] = new List<Vector3>();
        foreach (var role in state.InOrder(order))
        {
            if (world.Party.Get(role) is not { } member) continue;
            member.RemoveStatus(OrderStatus[order - 1]);
            member.RemoveStatus(JumpStatus(state.Jump[role]));
            if (!jumpClones.Remove(role, out var clone) || !member.IsAlive()) continue;
            var kind = state.Jump[role];
            var offset = kind == JumpKind.High ? 0f : DsrP3NidhoggState.ArrowTowerOffset;
            var facing = new Vector3(MathF.Sin(clone.Rotation), 0f, MathF.Cos(clone.Rotation));
            towers.Add(clone.Position + offset * facing);
            dives.Add(clone);
            clone.Cast(JumpAction(kind), member);
        }
    }

    private void MoveDiveClonesToTowers(int order)
    {
        var dives = diveClones[order];
        for (var i = 0; i < dives.Count; i++)
            if (Vector3.Distance(dives[i].Position, state.DiveTowers[order][i]) > 0.1f)
                dives[i].TeleportTo(new Placement(state.DiveTowers[order][i], dives[i].Rotation));
    }

    private void RaiseDiveTowers(int order)
    {
        foreach (var clone in diveClones[order]) clone.Cast(Actions.DarkdragonDive);
    }

    // A random survivor outside the round's jumpers.
    private void EyeOfTheTyrant(int jumpers)
    {
        var candidates = state.Order.Where(e => e.Value != jumpers).Select(e => world.Party.Get(e.Key))
            .Where(m => m.IsAlive()).Cast<SimCharacter>().ToList();
        if (candidates.Count == 0) return;
        nidhogg?.Cast(Actions.EyeOfTheTyrant, candidates[world.Rng.Next(candidates.Count)]);
    }

    private void Wheel(int wheel)
    {
        var gnashing = (wheel % 2 == 0) == state.OutFirst[wheel / 2];
        nidhogg?.Cast(gnashing ? Actions.GnashingWheel : Actions.LashingWheel);
    }

    // Each line goes at whoever is closest to its clone as it takes aim, just before the bar.
    private void GeirskogulFrom(float bar, Func<IReadOnlyList<SimEnemy>> aimers)
    {
        clock.Add(bar - LinesTurnBefore, () =>
        {
            ListInEnemyList(aimers());
            FaceTheClosest(aimers());
        });
        clock.Add(bar - LinesAimedBefore, () => FaceTheClosest(aimers()));
        clock.Add(bar, () =>
        {
            foreach (var clone in aimers()) clone.Cast(Actions.Geirskogul);
        });
    }

    private void FaceTheClosest(IReadOnlyList<SimEnemy> aimers)
    {
        foreach (var clone in aimers)
            if (world.Party.Find.Closest(clone.Position) is { } bait) clone.Face(bait);
    }

    private static void ListInEnemyList(IEnumerable<SimEnemy> listed)
    {
        foreach (var clone in listed) clone.SetVisibleInEnemyList(true);
    }

    private static void Hide(List<SimEnemy> spent)
    {
        foreach (var clone in spent)
        {
            clone.SetVisibleInEnemyList(false);
            clone.PlayActionTimeline(ActionTimelineId.WarpStart);
        }
        spent.Clear();
    }

    private List<SimEnemy> UntetheredCounterClones() => counterClones.Where((_, i) => i != state.TetherTower).ToList();

    private void FaceFirstDrachenlanceTarget()
    {
        if (nidhogg is not { } boss || state.FirstDrachenlanceTargetIn(world.Party, boss.Position) is not { } target) return;
        boss.KeepFacing(null);
        boss.Face(target);
    }

    // The second Drachenlance goes south wherever the main tank stands.
    private void TurnSouth()
    {
        nidhogg?.KeepFacing(null);
        nidhogg?.TurnTo(DueSouth);
    }

    private void PlaceCounterClones()
    {
        for (var i = 0; i < 4; i++)
            if (FreeClone() is { } clone)
            {
                clone.TeleportTo(new Placement(DsrP3NidhoggState.CounterTower(i), 0f).Face(Vector3.Zero));
                counterClones.Add(clone);
            }
    }

    private void RaiseCounterTowers()
    {
        for (var i = 0; i < counterClones.Count; i++)
            counterClones[i].Cast(Actions.DarkdragonDiveForSoakers[state.CounterTowerSoakers[i] - 1]);
    }

    // They appear as the towers go off, on two players who are no tanks; tanks take them over by crossing.
    private void TetherSouls()
    {
        var first = DsrP3NidhoggState.TetheredIn(world.Party, state.NidhoggsTetherOn, null);
        var second = DsrP3NidhoggState.TetheredIn(world.Party, state.ClonesTetherOn, first);
        if (nidhogg is { } boss) state.SoulTethers.Add((boss, world.Tether(boss, End.Passable(first), TetherId.SoulTether)));
        if (counterClones.ElementAtOrDefault(state.TetherTower) is { } clone)
            state.SoulTethers.Add((clone, world.Tether(clone, End.Passable(second), TetherId.SoulTether)));
    }

    private void SoulTether()
    {
        foreach (var (source, tether) in state.SoulTethers)
        {
            if (tether.B is { } holder && holder.IsAlive()) source.Cast(Actions.SoulTether, holder);
            tether.Despawn();
        }
        state.SoulTethers.Clear();
    }

    public MpMessage? BuildReplayStateMessage()
        => LastState is { } s
            ? new DsrP3NidhoggAiReplayStateMessage(
                new Dictionary<PartyRole, int>(s.Order), new Dictionary<PartyRole, JumpKind>(s.Jump), s.OrdersWithArrows.ToArray(),
                s.OutFirst.ToArray(), s.CounterTowerSoakers.ToArray(), s.TetherTower)
            : null;

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not DsrP3NidhoggAiReplayStateMessage msg || aiIndex < 0 || aiIndex >= AiStrats.Count) return null;
        var shadowState = DsrP3NidhoggState.FromNetworkReplay(
            msg.Order, msg.Jump, msg.OrdersWithArrows, msg.OutFirst, msg.CounterTowerSoakers, msg.TetherTower,
            StartFromSetting.Of(settingsWindow.Overrides.StartFrom, DsrP3NidhoggParts.All));
        if (shadowState == null) return null;
        world = replayWorld;
        ((IScenarioAi<DsrP3NidhoggState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }

    public MpMessage? BuildMidRunUpdateMessage()
    {
        if (LastState is not { } s || s.DiveTowers.Count == broadcastDiveTowerRounds) return null;
        broadcastDiveTowerRounds = s.DiveTowers.Count;
        return new DsrP3NidhoggDiveTowersUpdateMessage(
            s.DiveTowers.ToDictionary(e => e.Key, e => e.Value.SelectMany(t => new[] { t.X, t.Y, t.Z }).ToArray()));
    }

    public void ApplyMidRunUpdate(object shadowStateObj, MpMessage message)
    {
        if (shadowStateObj is not DsrP3NidhoggState shadowState || message is not DsrP3NidhoggDiveTowersUpdateMessage update) return;
        foreach (var (order, coords) in update.Towers)
        {
            if (order is < 1 or > 3 || coords.Length % 3 != 0 || coords.Length > 3 * DsrP3NidhoggState.OrderSize(order) || !coords.All(float.IsFinite))
                continue;
            shadowState.DiveTowers[order] = coords.Chunk(3).Select(c => new Vector3(c[0], c[1], c[2])).ToList();
        }
    }

    // A peer's tethers are its own mirrors of the host's, so its Soul Tethers are read off the world.
    public void RefreshLiveHandles(object shadowStateObj, IReadOnlyDictionary<int, SimEnemy> peerEnemies)
    {
        if (shadowStateObj is not DsrP3NidhoggState shadowState) return;
        shadowState.SoulTethers.Clear();
        shadowState.SoulTethers.AddRange(world.Children.OfType<SimTether>()
            .Where(t => t.IsActive && t.TetherId == TetherId.SoulTether && t.A is SimEnemy)
            .Select(t => ((SimEnemy)t.A!, t))
            .OrderBy(t => t.Item1.BNpcBaseId == BNpcBaseId.NidhoggP3 ? 0 : 1));
    }
}
