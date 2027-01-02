using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Scenarios.Amt.Pari;

// The whole of Pari of Plenty on the fight's clock, from the pull to the last Spurning Flames before her enrage.
public sealed partial class AmtPariScenario : IScenario, IStartsFromAPart
{
    public string Name => "Pari of Plenty";
    public IPhase Phase => AmtZone.Pari;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AmtPariParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AmtPariSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AmtPariBraindeadAi(), new AmtPariCornerPuddlesAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];

    private const float RunsAt = 8f;
    private const float FirstSwing = 0.75f;
    private const float TheEdgeGlowsFrom = 14.8f, TheEdgeKillsFrom = 17.5f;

    private static readonly Placement InTheMiddle = new(Vector3.Zero, AmtPariPlaces.North);

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AmtPariState state = null!;
    private Mistakes mistakes = null!;
    private BossAutoAttacks swings = null!;
    private bool follows, looksAtTheTank;

    internal AmtPariState? LastState { get; private set; }

    private SimEnemy? Pari => state.Pari;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AmtPariState(world.Rng.Fork("amt-pari"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AmtPariActions.DamageDownLasts);
        swings = new BossAutoAttacks(world, () => state.Pari, AmtPariActions.Attack, firstSwingAfter: FirstSwing);

        state.Pari = SpawnHer(state.StartsWith == AmtPariPart.Pull ? InTheMiddle with { Rotation = AmtPariPlaces.South } : InTheMiddle);
        if (selectedAi is { } strat) ((IScenarioAi<AmtPariState>)AiStrats[strat]).Run(state, world);

        world.Events.Add(0f, state.StartsWith is AmtPariPart.LongNights or AmtPariPart.SpurningFlames or AmtPariPart.CharmedFlight ? StandStill : FaceTheTank);
        clock.Add(1.2f, Follow);
        Raidwide(8.90f, AmtPariActions.HeatBurst);
        world.LightsTheFloor(clock, EObjId.GlowingEdge, TheEdgeGlowsFrom);
        clock.Since(TheEdgeKillsFrom, () => world.EnforceArenaBoundary(AmtZone.ParisRoom.Arena, "past the edge of the floor"));
        NoSwings(22.0f, 48.17f);
        WarpAway(22.11f, new Vector2(0f, -Geometry.WallsStandOut));
        Fireflight();

        WarpAway(46.66f, Vector2.Zero);
        clock.Add(48.4f, Follow);
        Wheel();
        NoSwings(58.3f, 78.55f);
        Kindling(58.36f);
        clock.Add(68.75f, Follow);
        FireOfVictory(71.51f);

        WarpAway(81.71f, Vector2.Zero);
        NoSwings(82.0f, 117.87f);
        FourLongNights();
        clock.Add(115.2f, FaceTheTank);

        NoSwings(119.0f, 120.88f);
        Raidwide(121.02f, AmtPariActions.ParisCurse);
        ParisCurse();
        clock.Add(141.5f, Follow);
        NoSwings(157.0f, 161.47f);

        NoSwings(162.0f, 226.02f);
        WarpAway(163.63f, Vector2.Zero);
        Raidwide(165.43f, AmtPariActions.SpurningFlames);
        SpurningFlames();
        Raidwide(216.96f, AmtPariActions.ScouringScorn);
        clock.Add(226.43f, Follow);

        NoSwings(229.2f, 259.20f);
        Doubling();
        clock.Add(259.79f, Follow);
        NoSwings(259.5f, 270.36f);
        KindledFlame();
        clock.Add(268.75f, Follow);

        NoSwings(271.0f, 306.11f);
        WarpAway(271.52f, Vector2.Zero);
        CharmedFlight();
        clock.Add(306.7f, Follow);
        Raidwide(310.20f, AmtPariActions.HeatBurst);
        NoSwings(321.0f, float.PositiveInfinity);
        WarpAway(321.90f, Vector2.Zero);
        Raidwide(323.61f, AmtPariActions.LastSpurningFlames);
        clock.Add(331.34f, () => Pari?.AddStatus(StatusId.Fury, statusParam: StatusParam.Fury));
    }

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private IEnumerable<SimCharacter> Living => world.Party.ActiveMembers().Where(member => member.IsAlive());

    private SimEnemy? SpawnHer(Placement stands) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.Pari, NameId: BNpcNameId.Pari, Level: Level, Targetable: true, Placement: stands));

    // -- How she moves --

    // A warp turns her toward where it takes her and then slides her there.
    private const float SlidesAfterAWarp = 1.1f, AWarpHoldsHer = 0.9f, AWarpsSlideTakes = 0.4f;
    private const float SlidesAfterSettingOff = 0.76f, SettingOffHolds = 0.7f, ARidesSlideTakes = 0.28f;

    private void Follow()
    {
        follows = looksAtTheTank = true;
        Pari?.SetTarget(Tank, follow: true, RunsAt);
        Pari?.KeepFacing(Tank);
    }

    private void FaceTheTank()
    {
        StandStill();
        looksAtTheTank = true;
        Pari?.KeepFacing(Tank);
    }

    // Keeps her target and her facing, and stops walking after it.
    private void StandStill()
    {
        follows = looksAtTheTank = false;
        Pari?.SetTarget(Tank, follow: false);
        Pari?.Follow(null);
        Pari?.StopMoving();
        Pari?.KeepFacing(null);
    }

    private void Turns(float at, float faces) => clock.Add(at, () => Pari?.TurnTo(faces));

    private void WarpAway(float at, Vector2 to)
    {
        clock.Add(at, () =>
        {
            StandStill();
            if (Pari is not { } she) return;
            TurnToward(she, to);
            she.Cast(ActionId.WarpAway, to.OnTheFloor(), animationLock: AWarpHoldsHer);
        });
        clock.Add(at + SlidesAfterAWarp, () => Slide(Pari, to, AWarpsSlideTakes));
    }

    // Off she goes on her carpet, or one of her clones on its own.
    private void Rides(float at, Func<SimEnemy?> rider, AmtArm arm, Func<Vector2> to)
    {
        clock.Add(at, () => rider()?.Cast(ActionId.CarpetRide + (uint)arm, to().OnTheFloor(), animationLock: SettingOffHolds));
        clock.Add(at + SlidesAfterSettingOff, () => Slide(rider(), to(), ARidesSlideTakes));
    }

    private static void TurnToward(SimEnemy one, Vector2 to)
    {
        var way = to - one.Position.Flat();
        if (way.Length() > 0.1f) one.TurnTo(way.Facing());
    }

    private static void Slide(SimEnemy? one, Vector2 to, float takes)
    {
        var way = one is null ? 0f : Vector2.Distance(one.Position.Flat(), to);
        if (way > 0.1f) one!.MoveTo(to.OnTheFloor(), way / takes);
    }

    private void NoSwings(float from, float until)
    {
        if (until > state.StartsAt) clock.Since(from, () => swings.HoldUntil(clock.RunTime(until)));
    }

    private void Raidwide(float at, EnemyAction action) => clock.Add(at, () =>
    {
        if (!looksAtTheTank) Pari?.TurnTo(AmtPariPlaces.North);
        Pari?.Cast(action);
    });

    private void Bar(float at, uint actionId) => clock.Add(at, () => Pari?.Cast(actionId));

    private void FireOfVictory(float at) => clock.Add(at, () =>
    {
        if (Tank is not { } tank) return;
        tank.AttachLockonVfx(LockonId.TankBuster);
        Pari?.Cast(AmtPariActions.FireOfVictory, tank);
    });

    // -- What comes and goes --

    // UNVERIFIED, each: how long before its first attack a clone, a carpet or a bauble comes, and how long after its last it goes.
    private const float ABaubleGoesOutAfter = 0.45f;

    private SimEnemy? SpawnProp(uint baseId, uint nameId, Placement stands, SpawnVisibility visibility = SpawnVisibility.Visible) => world.SpawnEnemy(
        new EnemySpawnConfig(BNpcBaseId: baseId, NameId: nameId, Level: Level, EnemyList: EnemyListMode.Never, Placement: stands, Visibility: visibility));

    private SimEnemy? SpawnClone(Placement stands) => SpawnProp(BNpcBaseId.FalseFlame, BNpcNameId.FalseFlame, stands);

    private void GlowsWhileCutting(float from, float until, Func<IEnumerable<(SimEnemy? One, AmtArm Arm)>> who)
    {
        clock.Add(from, () =>
        {
            foreach (var (one, arm) in who()) one?.AddStatus(StatusId.Shows, statusParam: arm == AmtArm.Right ? StatusParam.CutsWithTheRight : StatusParam.CutsWithTheLeft);
        });
        clock.Add(until, () =>
        {
            foreach (var (one, _) in who()) one?.RemoveStatus(StatusId.Shows);
        });
    }

    private void SheGlows(float from, float until, AmtArm arm) => GlowsWhileCutting(from, until, () => [(Pari, arm)]);

    // Far enough apart that what goes off first is there first (UNVERIFIED: how far).
    private const float SetsComeApart = 0.2f;

    // Come and light up set by set and burn in that order.
    private void Baubles(float come, IReadOnlyList<(IReadOnlyList<Vector2> At, float Lit, float Bar)> sets)
    {
        var up = new Dictionary<Vector2, SimEnemy?>();
        for (var set = 0; set < sets.Count; set++)
        {
            var (spots, lit, bar) = sets[set];
            clock.Add(come + set * SetsComeApart, () =>
            {
                foreach (var at in spots) up[at] = SpawnProp(BNpcBaseId.FieryBauble, BNpcNameId.FieryBauble, new Placement(at.OnTheFloor(), 0f));
            });
            LightsUp(lit, () => spots.Select(at => up.GetValueOrDefault(at)));
            clock.Add(bar, () => Each(spots, one => one.Cast(AmtPariActions.BurningGleam)));
            clock.Add(bar + AmtPariActions.BurningGleam.ReleasesAfter() + ABaubleGoesOutAfter, () => Each(spots, one =>
            {
                one.RemoveStatus(StatusId.Shows);
                one.FadeOut();
            }));
        }

        void Each(IReadOnlyList<Vector2> spots, Action<SimEnemy> act)
        {
            foreach (var at in spots)
                if (up.GetValueOrDefault(at) is { } one) act(one);
        }
    }

    // The status that keeps it lit comes a moment after it lights up.
    private const float ItsStatusComesAfter = 0.4f;

    private void LightsUp(float statusAt, Func<IEnumerable<SimEnemy?>> who)
    {
        clock.Add(statusAt - ItsStatusComesAfter, () =>
        {
            foreach (var bauble in who()) bauble?.PlayActionTimeline(TimelineId.BaubleLightsUp);
        });
        clock.Add(statusAt, () =>
        {
            foreach (var bauble in who()) bauble?.AddStatus(StatusId.Shows, statusParam: StatusParam.Lit);
        });
    }

    // How long a stretch of rug lies where a ride will go (UNVERIFIED). Its ends are there well before the rug itself.
    private const float RugLiesFor = 3f, ItsEndsComeBefore = 1f;

    private void Rug(float at, Vector2 from, Vector2 to)
    {
        List<SimEnemy?> ends = [];
        clock.Add(at - ItsEndsComeBefore, () => ends.AddRange(new[] { from, to }
            .Select(end => SpawnProp(BNpcBaseId.RugsEnd, 0, new Placement(end.OnTheFloor(), 0f), SpawnVisibility.InvisibleHelper))));
        clock.Add(at, () =>
        {
            if (ends is [{ } one, { } other]) world.Tether(one, other, TetherId.Rug, RugLiesFor);
        });
        clock.Add(at + RugLiesFor, () => ends.ForEach(end => end?.Despawn()));
    }

    private void GoOffOn(EnemyAction action, IEnumerable<PartyRole> roles)
    {
        foreach (var role in roles)
            if (world.Party.Living(role) is { } member) state.Pari?.CastFromHelper(action, member);
    }

    public void Tick(float delta, float elapsed)
    {
        // With her target down she turns on the next.
        if (Pari is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else if (looksAtTheTank) FaceTheTank();
            else Pari.SetTarget(Tank, follow: false);
        }
        swings.Tick();
        OnThePillars();
        mistakes.Tick();
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    public void OnActionResolved(ActionResolved resolved)
        => Towers.ResolveTower(world, resolved, ActionId.Tower, AmtPariActions.TowerLeftEmpty, minSoakers: 1, delay: ATowerLeftEmptyBurstsAfter);

    public void OnStatusLost(StatusLost lost)
    {
        if (lost is { StatusId: StatusId.CurseOfImmolation, Reason: StatusLossReason.Expired }) BurnsOut(lost.Holder);
    }
}
