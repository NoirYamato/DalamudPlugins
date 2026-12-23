using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// The whole of P2 on the phase's clock, from the pull: King Thordan with the twelve knights of the Heavens' Ward, who
// come for Strength of the Ward, Sanctity of the Ward and Ultimate End. It ends past the second Broad Swing, short of his
// enrage, since the sim holds no health.
public sealed partial class DsrP2KingThordanScenario : IScenario, IStartsFromAPart
{
    public string Name => "King Thordan";
    public IPhase Phase => DsrZone.P2;
    public float BgmSecondsAtStart => MathF.Max(0f, DsrP2KingThordanParts.FightClock(settingsWindow.Overrides.Part) - MusicStartsAt);

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly DsrP2KingThordanSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP2KingThordanLpduAi()];

    private const float MusicStartsAt = 1.12f;
    private const ushort NoBgm = 1;
    private const float ThordanRunsAt = 12f;
    // How long a jump or a charge takes to put its caster where it goes.
    private const float LandsAfter = 0.6f;
    private const float ListedAfterLanding = 0.11f;

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private DsrP2KingThordanState state = null!;
    private DsrMistakes mistakes = null!;
    private DsrP2Puddles puddles = null!;
    private HeardInvulnerabilities? invulnerabilities;
    private SimEnemy? thordan;
    private readonly Dictionary<string, SimEnemy> knights = [];
    private bool followsHisTarget;
    private bool keepsHisFacing;

    internal DsrP2KingThordanState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        invulnerabilities?.Dispose();
        state = new DsrP2KingThordanState(world.Rng.Fork("dsr-p2-king-thordan"), world.Party.PlayerRole, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new DsrMistakes(world);
        puddles = new DsrP2Puddles(world, mistakes);
        invulnerabilities = new HeardInvulnerabilities(world);
        knights.Clear();
        bashed.Clear();
        leapt.Clear();
        comets.Clear();
        (firstSword, secondSword) = (null, null);
        followsHisTarget = false;
        keepsHisFacing = false;
        preysBeganTooClose = false;
        thordan = null;

        SpawnThordan();
        if (selectedAi is { } strat) ((IScenarioAi<DsrP2KingThordanState>)AiStrats[strat]).Run(state, world);

        PickUpTheStart();
        Opening();
        StrengthOfTheWard();
        SkywardLeaps();
        QuagaAndHeel();
        SanctityOfTheWard();
        PreyAndComets();
        UltimateEnd();
        ShowHisHealth();
        clock.Add(DsrP2KingThordanParts.Ends, () => { });
    }

    // Silent until he is pulled.
    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        if (settingsWindow.Overrides.Part != DsrP2KingThordanPart.Pull) return;
        instanceWorld.Events.Add(0f, () => instanceWorld.SwitchBgm(NoBgm));
        instanceWorld.Events.Add(MusicStartsAt, () => instanceWorld.SwitchBgm(BgmId.KnightsOfTheRound));
    }

    // Where a run that starts here finds him: in the middle to fight, in the middle and out of reach, or at the north edge
    // on his way out. He is gone altogether before Ultimate End.
    private void SpawnThordan()
    {
        if (state.StartsWith == DsrP2KingThordanPart.UltimateEnd) return;
        var fights = state.StartsWith is DsrP2KingThordanPart.Pull or DsrP2KingThordanPart.StrengthOfTheWard or DsrP2KingThordanPart.SanctityOfTheWard;
        var at = state.StartsWith switch
        {
            DsrP2KingThordanPart.Pull => new Placement(Vector3.Zero, 0f),
            DsrP2KingThordanPart.QuagaAndHeel => BackInTheMiddle,
            DsrP2KingThordanPart.PreyAndComets => P2Geometry.ThordanAtTheEdge,
            _ => new Placement(Vector3.Zero, MathF.PI),
        };
        ThordanAppears(at, fights);
        thordan?.SetVisibleInEnemyList(true);
    }

    private void ThordanAppears(Placement at, bool fights)
    {
        thordan = P2Knights.Thordan.Spawn(world, at, SpawnVisibility.Visible, targetable: fights, EnemyListMode.Manual);
        thordan?.SetProvokable(true);
        state.Thordan = thordan;
    }

    // What a later start finds already going: him on his tank, the knights of Strength's second half at their places, the
    // resistance Heavenly Heel took off whoever stood for it, and the comets where the Preys ran.
    private void PickUpTheStart()
    {
        switch (state.StartsWith)
        {
            case DsrP2KingThordanPart.StrengthOfTheWard or DsrP2KingThordanPart.SanctityOfTheWard:
                world.Events.Add(0f, () => Hold(MainTank));
                break;
            case DsrP2KingThordanPart.SkywardLeap:
                foreach (var (knight, at) in LeapPlaces()) Stands(knight, at);
                break;
            case DsrP2KingThordanPart.QuagaAndHeel:
                foreach (var (knight, at) in PlacesAfterTheBash()) Stands(knight, at);
                break;
            case DsrP2KingThordanPart.PreyAndComets:
                foreach (var (knight, at) in MeteorPlaces()) Stands(knight, at);
                Comes(DsrKnights.Grinnaux, InTheMiddleFacingSouth);
                break;
            case DsrP2KingThordanPart.UltimateEnd:
                TheCometsStillLie();
                break;
        }
        if (state.StartsWith == DsrP2KingThordanPart.SanctityOfTheWard)
            world.Events.Add(0f, () => world.Party.Get(PartyRole.OffTank)?.AddStatus(P2StatusId.SlashingResistanceDown, SlashedUntil - clock.StartsAt));
    }

    private void Stands(DsrKnight knight, Placement at)
    {
        if (knight.Spawn(world, at, enemyList: EnemyListMode.Manual) is not { } here) return;
        here.SetVisibleInEnemyList(true);
        knights[knight.Name] = here;
    }

    private SimEnemy? Here(DsrKnight knight) => knights.GetValueOrDefault(knight.Name);

    private void Comes(DsrKnight knight, Placement at)
    {
        if (knight.Spawn(world, at, SpawnVisibility.HiddenUntilShown, enemyList: EnemyListMode.Manual) is { } here) knights[knight.Name] = here;
    }

    private void Moves(DsrKnight knight, Placement to) => Here(knight)?.SetPosition(to);

    // UNVERIFIED: that a knight nobody can target is listed while he stands there, as P5's are.
    private void WarpsIn(DsrKnight knight)
    {
        if (Here(knight) is not { } here) return;
        DsrKnights.WarpIn(world, here);
        world.Events.Add(ListedAfterLanding, () => here.SetVisibleInEnemyList(true));
    }

    private void WarpsOut(DsrKnight knight)
    {
        Here(knight)?.SetVisibleInEnemyList(false);
        DsrKnights.WarpOut(Here(knight));
    }

    private void Leaves(DsrKnight knight)
    {
        if (!knights.Remove(knight.Name, out var here)) return;
        here.CancelCast(CastCancelReason.Cancelled);
        here.SetVisibleInEnemyList(false);
        DsrKnights.Leaves(world, here);
    }

    // Eight of them at his side: hidden first, then rising together.
    private void Called(IReadOnlyList<DsrKnight> called, float at, float riseAt)
    {
        clock.Add(at, () =>
        {
            for (var i = 0; i < called.Count; i++) Comes(called[i], AtFacingTheMiddle(i * 45f, P2Geometry.KnightsCalled));
        });
        clock.Add(riseAt, () =>
        {
            foreach (var knight in called) DsrKnights.Rises(world, Here(knight));
        });
    }

    private void ThordanLeavesTheFight(float at, float warpsAt)
    {
        clock.Add(at, () =>
        {
            if (thordan is null) return;
            StandStill();
            thordan.CancelCast(CastCancelReason.Cancelled);
            thordan.KeepFacing(null);
            thordan.SetTargetable(false);
            thordan.SetVisibleInEnemyList(false);
        });
        clock.Add(warpsAt, () => DsrKnights.WarpOut(thordan));
    }

    private void ThordanWarpsIn()
    {
        DsrKnights.WarpIn(world, thordan);
        world.Events.Add(ListedAfterLanding, () => thordan?.SetVisibleInEnemyList(true));
    }

    private void ThordanJumps(float at, Func<Placement> lands, Action? then = null)
    {
        clock.Add(at, () =>
        {
            StandStill();
            thordan?.KeepFacing(null);
            thordan?.Cast(P2ActionId.ThordanJumps, lands().Position);
        });
        clock.Add(at + LandsAfter, () =>
        {
            thordan?.SetPosition(lands());
            then?.Invoke();
        });
    }

    private Placement BackInTheMiddle => new Placement(At(state.HermenostAt, 1f), 0f).Face(At(state.HermenostAt, 2f)) with { Position = Vector3.Zero };

    private SimCharacter? MainTank => FirstLiving([PartyRole.MainTank, PartyRole.OffTank]) ?? world.Party.Find.Closest(Vector3.Zero);

    // On `target` without walking after them.
    private void Hold(SimCharacter? target)
    {
        followsHisTarget = false;
        keepsHisFacing = false;
        thordan?.SetTarget(target, follow: false, ThordanRunsAt);
        thordan?.KeepFacing(target);
    }

    private void Follow(SimCharacter? target)
    {
        followsHisTarget = true;
        thordan?.KeepFacing(null);
        thordan?.SetTarget(target, follow: true, ThordanRunsAt);
    }

    // Keeps his target and stops walking after it, a Provoke's too.
    private void StandStill()
    {
        if (thordan is null) return;
        followsHisTarget = false;
        thordan.SetTarget(thordan.Target, follow: false, ThordanRunsAt);
        thordan.Follow(null);
        thordan.StopMoving();
    }

    private List<SimCharacter> Living() => world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    private SimCharacter? Living(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() ? member : null;

    private SimCharacter? FirstLiving(IEnumerable<PartyRole> order) => order.Select(Living).FirstOrDefault(member => member is not null);

    // With his tank down he turns on the other one, and with neither left on whoever is nearest.
    private void FindATankForThordan()
    {
        if (thordan is not { Targetable: true, Target: { } target } || target.IsAlive()) return;
        var next = FirstLiving([PartyRole.MainTank, PartyRole.OffTank]) ?? world.Party.Find.Closest(thordan.Position);
        if (next is null) return;
        if (followsHisTarget) Follow(next);
        else thordan.SetTarget(next, follow: false, ThordanRunsAt);
    }

    // A Provoke moves his target and not his facing while he stands.
    private void FaceHisTarget()
    {
        if (thordan is not { Targetable: true, Target: { } target } || followsHisTarget || !target.IsAlive()) return;
        thordan.KeepFacing(keepsHisFacing ? null : target);
    }

    public void Tick(float delta, float elapsed)
    {
        FindATankForThordan();
        FaceHisTarget();
        puddles.Tick();
        mistakes.Tick();
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        foreach (var tower in new[] { P2ActionId.ConvictionTower, P2ActionId.FirstConvictionTower })
            Towers.ResolveTower(world, resolved, tower, DsrP2Actions.EternalConviction, 1);
        Towers.ResolveTower(world, resolved, P2ActionId.SecondConvictionTower,
            preysBeganTooClose ? DsrP2Actions.EternalConvictionBetweenThePreys : DsrP2Actions.EternalConviction, 1);
        if (resolved.Action.ActionId == P2ActionId.Attack) TellWhoStoodInHisSwing(resolved);
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);
    public void OnStatusLost(StatusLost lost) { }
    public void OnTetherEnded(TetherEnded ended) { }
}
