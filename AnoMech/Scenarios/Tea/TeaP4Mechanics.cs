using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Scenarios.Tea;

// Perfect Alexander and every attack of the phase, one per run. Each attack is scheduled from a time on the run's own
// clock, so a scenario's Run reads as the fight's timeline. No enmity and no health are played: his target changes only
// by a Provoke, and he falls on the timeline, in Temporal Prison's part. Every P4 piece is made here and reaches the world, the presses, the
// helper casts and the clock through this.
public sealed partial class TeaP4PerfectAlexander
{
    private readonly SimWorld world;
    private readonly TeaPresses presses;

    public TeaP4PerfectAlexander(SimWorld world, TeaPresses presses)
    {
        this.world = world;
        this.presses = presses;
        Alexander = new TeaBoss(world, P4Rules.NoWalk);
        presses.Provoked += provoke => Alexander.Hear(provoke, P4Duration.ProvokeTakesHold, () => Played);
        Ordained = new TeaP4Ordained(this);
        March = new TeaP4March(this);
        OpticalSight = new TeaP4OpticalSight(this);
        Projections = new TeaP4Projections(this);
        Clones = new TeaP4Clones(this);
        Busters = new TeaP4Busters(this);
        AutoAttacks = new TeaP4AutoAttacks(this);
        Judgment = new TeaP4Judgment(this);
        Prison = new TeaP4Prison(this);
        Plaints = new TeaPlaints(world, presses, CastFromHelper, () => Played);
    }

    internal SimWorld World => world;

    internal TeaPresses Presses => presses;

    public TeaBoss Alexander { get; }

    public TeaP4Projections Projections { get; }

    public TeaP4Clones Clones { get; }

    public TeaP4Busters Busters { get; }

    public TeaP4AutoAttacks AutoAttacks { get; }

    public TeaP4Judgment Judgment { get; }

    public TeaP4Prison Prison { get; }

    // He has fallen: nothing decides or hits from then on. Set in Temporal Prison's part, when he fell on the user's clear.
    public bool Fallen { get; private set; }

    internal void Fall()
    {
        Fallen = true;
        Alexander.Enemy?.Defeat();
    }

    // The run's timeline has ended before he fell: nothing decides from then on either.
    public bool Over { get; private set; }

    public bool Played => !Fallen && !Over;

    // Called as the run starts, before the strat's Run. In a run from the start the cutscene before the phase leaves him
    // untargetable; a later start has him targetable, which the spawn's own config carries, since the client drops a turn
    // sent before it has the actor. Listed by hand, he is on the enemy list while he can be targeted. UNVERIFIED: that he
    // needs no layout id to be drawn.
    public void Spawn(bool targetable) => Alexander.Spawn(new EnemySpawnConfig(
        BNpcBaseId: P4ActorId.PerfectAlexanderBase,
        NameId: P4ActorId.PerfectAlexanderName,
        Level: TeaConstants.Level,
        Targetable: targetable,
        EnemyList: EnemyListMode.Manual,
        Visibility: SpawnVisibility.Visible,
        Placement: P4Geometry.AlexanderInTheMiddle));

    // What P3 would have left on every living seat, with no timer.
    public void EnigmaCodex()
    {
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()))
            member.AddStatus(TeaConstants.StatusId.EnigmaCodex);
    }

    // He turns targetable, joins the enemy list and takes the main tank's seat.
    public void TurnsTargetable(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            AutoAttacks.FirstSwingAfterTurningTargetable(P4Duration.FirstAutoAttack);
            Alexander.TurnTargetable();
            TakeTarget(PartyRole.MainTank);
        }, file, line);

    // A later start's target, as the last Provoke before the part left him: no enmity is played.
    public void TakeTarget(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } member) Alexander.SetTarget(member);
    }

    // The helper takes his name, and stands on his spot unless `at` says otherwise.
    public void CastFromHelper(EnemyAction action, CastTarget target = default, Placement? at = null, byte animationVariation = 0)
        => Alexander.Enemy?.CastFromHelper(action, target, at, animationVariation);

    public void CastFromHelper(uint actionId, CastTarget target = default, Placement? at = null, float animationLock = 0.6f)
        => Alexander.Enemy?.CastFromHelper(actionId, target, at, animationLock);

    // A run pinned to end before the last part.
    public void EndsHere(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () => Over = true, file, line);

    // From the scenario's Tick.
    public void Tick()
    {
        presses.Tick();
        Alexander.Position();
        if (!Played) return;
        Alexander.Tick();
        AutoAttacks.Tick();
        March.Tick();
    }

    // On the run's clock, whenever it is called.
    internal void At(float time, Action action, string file, int line)
        => world.Events.FromRunStart(() =>
        {
            world.Events.Add(time, action, file, line);
            return true;
        });
}

// Fate Calibration alpha's casts on Perfect Alexander, and the Plaints it deals.
public sealed partial class TeaP4PerfectAlexander
{
    // Alpha's slots in its dealt order: 0-2 nothing, 3-5 Aggravated Assault, 6 the defamation, 7 Shared Sentence.
    private const int AlphasFirstAssault = 3, AlphasAssaults = 3, AlphasDefamation = 6, AlphasSharedSentence = 7;

    public TeaPlaints Plaints { get; }

    // On his own spot, at nobody, a little before each Fate Projection.
    // His auto-attacks end with it until he next turns targetable.
    public void AheadOfAFateProjection(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        CastOnHim(at, TeaP4Actions.AheadOfAFateProjection, file, line);
        At(at, AutoAttacks.Stop, file, line);
    }

    public void Says(float at, uint textId, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            world.Map.BattleTalk(P4ActorId.PerfectAlexanderName, textId, P4BattleTalkId.DurationMs, Alexander.Enemy?.EntityId ?? 0u);
        }, file, line);

    // He turns south as he casts it, and keeps that facing on his spot until he warps out.
    public void FateProjectionAlpha(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played || Alexander.Enemy is not { } alexander || !alexander.IsAlive()) return;
            Alexander.KeepItsFacing();
            alexander.TurnTo(P4Geometry.AlexanderFacesForAFateProjection);
            alexander.Cast(TeaP4Actions.FateProjectionAlpha);
        }, file, line);

    public void FateCalibrationAlpha(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOnHim(at, TeaP4Actions.FateCalibrationAlpha, file, line);

    // Recorded only: nothing is put on the players, whose roles their projections show. Each kind goes off at its own time.
    public void DealTheAlphaPlaints(float at, IReadOnlyList<PartyRole> order, float obloquyAt, float solidarityAt, float severityAt,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            void Mark(TeaPlaintKind kind, int slot, float judgedAt)
            {
                if (slot < order.Count && world.Party.Get(order[slot]) is { } holder && holder.IsAlive()) Plaints.Mark(kind, holder, judgedAt);
            }
            for (var slot = AlphasFirstAssault; slot < AlphasFirstAssault + AlphasAssaults; slot++) Mark(TeaPlaintKind.AggravatedAssault, slot, severityAt);
            Mark(TeaPlaintKind.Defamation, AlphasDefamation, obloquyAt);
            Mark(TeaPlaintKind.SharedSentence, AlphasSharedSentence, solidarityAt);
        }, file, line);

    // The arena's slots, as a Fate Calibration sets them.
    public void SetsTheFloor(float at, (uint State, byte Slot)[] effects, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            foreach (var (state, slot) in effects) world.Map.AddEffect(state, slot);
        }, file, line);

    public void TakesModelState(float at, byte state, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) Alexander.Enemy?.SetModelState(state);
        }, file, line);

    // Untargetable, then his warp-out's timeline P4Duration.WarpAfterTargetability later.
    public void WarpsOut(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(at, () =>
        {
            if (!Played) return;
            Alexander.KeepItsFacing();
            Alexander.TurnUntargetable();
        }, file, line);
        At(at + P4Duration.WarpAfterTargetability, () =>
        {
            if (Played) Alexander.WarpOut();
        }, file, line);
    }

    // Targetable again, with every Plaint of the Fate Calibration judged, and back in the middle on his target with his
    // warp-in's timeline P4Duration.WarpAfterTargetability later; his first swing `firstSwingAfter` he turns targetable.
    public void WarpsIn(float at, float firstSwingAfter, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(at, () =>
        {
            if (!Played) return;
            AutoAttacks.FirstSwingAfterTurningTargetable(firstSwingAfter);
            Alexander.TurnTargetable();
            Plaints.Clear();
        }, file, line);
        At(at + P4Duration.WarpAfterTargetability, () =>
        {
            if (Played) Alexander.WarpIn(P4Geometry.AlexanderInTheMiddle, targetable: true);
        }, file, line);
    }

    // Cast by a clone while he is away, for show: Ordained judges the player's seat.
    public void OrdainedAlpha(float at, TeaP4Order order, float fromClone, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(at, () =>
        {
            if (Played) Clones.On(fromClone)?.Cast(order == TeaP4Order.Motion ? TeaP4Actions.AlphaMotion : TeaP4Actions.AlphaStillness);
        }, file, line);
        Ordained.Resolve(at, order, file, line);
    }

    // Decided at the hit, from where everyone stands then; the deaths show TeaPlaintRules.DeathShowsAfter later.
    public void ThePlaints(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            var verdicts = new Verdicts();
            Plaints.Judge(at, verdicts);
            world.Events.Add(TeaPlaintRules.DeathShowsAfter, verdicts.Deal, file, line);
        }, file, line);

    private void CastOnHim(float at, EnemyAction action, string file, int line)
        => At(at, () =>
        {
            if (Played && Alexander.Enemy is { } alexander && alexander.IsAlive()) alexander.Cast(action);
        }, file, line);
}

// Fate Calibration beta's casts on Perfect Alexander, and the march, the Plaints and the Reprobation it deals.
public sealed partial class TeaP4PerfectAlexander
{
    // He turns south as he casts it, as for alpha's, and keeps that facing on his spot until he warps out.
    public void FateProjectionBeta(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played || Alexander.Enemy is not { } alexander || !alexander.IsAlive()) return;
            Alexander.KeepItsFacing();
            alexander.TurnTo(P4Geometry.AlexanderFacesForAFateProjection);
            alexander.Cast(TeaP4Actions.FateProjectionBeta);
        }, file, line);

    public void FateCalibrationBeta(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOnHim(at, TeaP4Actions.FateCalibrationBeta, file, line);

    // The light four march on the light beacon, the dark four on the dark one.
    public static IReadOnlyList<TeaP4MarchRole> BetaMarch(IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles)
        => PerRole.All.Where(roles.ContainsKey)
                  .Select(seat => new TeaP4MarchRole(seat, roles[seat].IsLight() ? TeaP4Colour.Light : TeaP4Colour.Dark,
                      roles[seat] is TeaP4BetaRole.LightBeacon or TeaP4BetaRole.DarkBeacon))
                  .ToList();

    // Recorded as the march is ordained, with the pairs' futures shown on the players, which the logs give with no timer:
    // House Arrest on the shorts, Restraining Order on the longs, each pair tethered from its light member; Shared
    // Sentence on the light one's holder is recorded only. The futures come off the living, and the tethers go, at
    // `offAt`. UNVERIFIED: that the tethers go with the statuses.
    public void BetaPlaints(float at, float offAt, float judgedAt, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var futures = new List<(SimCharacter First, SimCharacter Second, ushort Status, SimTether? Tether)>();
        At(at, () =>
        {
            if (!Played) return;
            void Pair(TeaPlaintKind kind, TeaP4BetaRole light, TeaP4BetaRole dark, ushort status, ushort tetherId)
            {
                if (Seat(light) is not { } first || Seat(dark) is not { } second) return;
                Plaints.Pair(kind, first, second, judgedAt);
                foreach (var member in new[] { first, second }.Where(member => member.IsAlive())) member.AddStatus(status);
                futures.Add((first, second, status, first.IsAlive() && second.IsAlive() ? world.Tether(first, second, tetherId) : null));
            }
            SimCharacter? Seat(TeaP4BetaRole role) => roles.SeatsOf(role).Select(world.Party.Get).FirstOrDefault();

            Pair(TeaPlaintKind.HouseArrest, TeaP4BetaRole.LightShort, TeaP4BetaRole.DarkShort, TeaPlaintIds.HouseArrest, TeaPlaintIds.HouseArrestTether);
            Pair(TeaPlaintKind.RestrainingOrder, TeaP4BetaRole.LightLong, TeaP4BetaRole.DarkLong, TeaPlaintIds.RestrainingOrder,
                TeaPlaintIds.RestrainingOrderTether);
            if (Seat(TeaP4BetaRole.LightSharedSentence) is { } holder && holder.IsAlive()) Plaints.Mark(TeaPlaintKind.SharedSentence, holder, judgedAt);
        }, file, line);
        At(offAt, () =>
        {
            foreach (var (first, second, status, tether) in futures)
            {
                foreach (var member in new[] { first, second }.Where(member => member.IsAlive())) member.RemoveStatus(status);
                tether?.Despawn();
            }
            futures.Clear();
        }, file, line);
    }

    // A spread on everyone, or the two stacks on the two beacons.
    public void BetaReprobation(float at, TeaP4OpticalSightKind kind, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (kind == TeaP4OpticalSightKind.Spread)
        {
            OpticalSight.Spread(at, file, line);
            return;
        }
        if (roles.SeatsOf(TeaP4BetaRole.LightBeacon).Select(world.Party.Get).FirstOrDefault() is { } light
            && roles.SeatsOf(TeaP4BetaRole.DarkBeacon).Select(world.Party.Get).FirstOrDefault() is { } dark)
            OpticalSight.Stack(at, light, dark, file, line);
    }
}
