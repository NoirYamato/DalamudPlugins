using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea;

// Alexander Prime, Brute Justice and Cruise Chaser, and every attack of the phase from Temporal Stasis on, one per run.
// Each attack is scheduled from a time on the run's own clock, so a scenario's Run reads as the fight's timeline. No
// enmity and no health are played: his target changes only by a Provoke. Every P3 piece is made here and reaches the
// world, the presses, the helper casts and the clock through this.
public sealed partial class TeaP3AlexanderPrime
{
    private readonly SimWorld world;
    private readonly TeaPresses presses;

    public TeaP3AlexanderPrime(SimWorld world, TeaPresses presses)
    {
        this.world = world;
        this.presses = presses;
        Alexander = new TeaBoss(world, P3Rules.NoWalk);
        BruteJustice = new TeaBoss(world, P3Rules.NoWalk);
        CruiseChaser = new TeaBoss(world, P3Rules.NoWalk);
        presses.Provoked += provoke => Alexander.Hear(provoke, P3Duration.ProvokeTakesHold, () => Played);
        AlexandersCone = new TeaBossCone(world, Alexander);
        BruteJusticesCone = new TeaBossCone(world, BruteJustice);
        CruiseChasersCone = new TeaBossCone(world, CruiseChaser);
        Plaints = new TeaPlaints(world, presses, CastFromHelper, () => Played);
        Stasis = new TeaP3Stasis(this);
        Busters = new TeaP3Busters(this);
        AutoAttacks = new TeaP3AutoAttacks(this);
    }

    internal SimWorld World => world;

    internal TeaPresses Presses => presses;

    public TeaBoss Alexander { get; }
    public TeaBoss BruteJustice { get; }
    public TeaBoss CruiseChaser { get; }

    public TeaBossCone AlexandersCone { get; }
    public TeaBossCone BruteJusticesCone { get; }
    public TeaBossCone CruiseChasersCone { get; }

    public TeaPlaints Plaints { get; }

    public TeaP3Stasis Stasis { get; }

    public TeaP3Busters Busters { get; }

    public TeaP3AutoAttacks AutoAttacks { get; }

    // He has fallen: nothing decides or hits from then on. Nothing sets it yet: his fall is Divine Judgment's, not built.
    public bool Fallen { get; private set; }

    // The run's timeline has ended before he fell: nothing decides from then on either.
    public bool Over { get; private set; }

    public bool Played => !Fallen && !Over;

    // Called as the run starts, before the strat's Run. From the stasis he stands north, untargetable and off the enemy
    // list, and the robots are spawned unseen; a later start has him targetable in the middle, which the spawn's own config
    // carries, since the client drops a turn sent before it has the actor. Listed by hand, each is on the enemy list while
    // it can be targeted.
    public void Spawn(bool fromTheStasis)
    {
        Alexander.Spawn(new EnemySpawnConfig(
            BNpcBaseId: P3ActorId.AlexanderPrimeBase,
            NameId: P3ActorId.AlexanderPrimeName,
            Level: TeaConstants.Level,
            Targetable: !fromTheStasis,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.Visible,
            Placement: fromTheStasis ? P3Geometry.AlexanderPrimeForTheStasis : P3Geometry.AlexanderPrimeInTheMiddle,
            LayoutId: P3ActorId.AlexanderPrimeLayout,
            ModelState: P3ActorId.AlexanderPrimeModelState));
        if (!fromTheStasis) return;
        BruteJustice.Spawn(Robot(P3ActorId.BruteJusticeBase, P3ActorId.BruteJusticeName, P3ActorId.BruteJusticeLayout));
        CruiseChaser.Spawn(Robot(P3ActorId.CruiseChaserBase, P3ActorId.CruiseChaserName, P3ActorId.CruiseChaserLayout));
    }

    private static EnemySpawnConfig Robot(uint bnpcBaseId, uint nameId, uint layoutId) => new(
        BNpcBaseId: bnpcBaseId,
        NameId: nameId,
        Level: TeaConstants.Level,
        Targetable: false,
        EnemyList: EnemyListMode.Manual,
        Visibility: SpawnVisibility.HiddenUntilShown,
        Placement: P3Geometry.AlexanderPrimeInTheMiddle,
        LayoutId: layoutId);

    // What the True Heart's gift leaves on every living seat from Inception on, with no timer.
    public void EnigmaCodex()
    {
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()))
            member.AddStatus(TeaConstants.StatusId.EnigmaCodex);
    }

    // A later start's target, as the last Provoke before the part left him: no enmity is played.
    public void TakeTarget(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } member) Alexander.SetTarget(member);
    }

    // The helper takes his name, and stands on his spot unless `at` says otherwise.
    public void CastFromHelper(EnemyAction action, CastTarget target = default, Placement? at = null, byte animationVariation = 0)
        => Alexander.Enemy?.CastFromHelper(action, target, at, animationVariation);

    // A run pinned to end before the last part.
    public void EndsHere(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () => Over = true, file, line);

    // From the scenario's Tick.
    public void Tick()
    {
        presses.Tick();
        Alexander.Position();
        BruteJustice.Position();
        CruiseChaser.Position();
        if (!Played) return;
        Alexander.Tick();
        BruteJustice.Tick();
        CruiseChaser.Tick();
        AutoAttacks.Tick();
    }

    // For a boss's model, which shows a turn a flush late: on its spot, turned to `at`.
    public static void Turn(TeaBoss boss, Vector3 at)
    {
        if (boss.Enemy is not { } enemy || !enemy.IsAlive() || TeaParty.Apart(enemy.Position, at) < 0.01f) return;
        enemy.SetPosition(enemy.Placement().Face(at));
    }

    // On the run's clock, whenever it is called.
    internal void At(float time, Action action, string file, int line)
        => world.Events.FromRunStart(() =>
        {
            world.Events.Add(time, action, file, line);
            return true;
        });

    private void CastOnHim(float at, EnemyAction action, string file, int line)
        => At(at, () =>
        {
            if (Played && Alexander.Enemy is { } alexander && alexander.IsAlive()) alexander.Cast(action);
        }, file, line);
}

// Temporal Stasis's casts and the bosses' comings and goings around it.
public sealed partial class TeaP3AlexanderPrime
{
    // The track BJCC's fall leaves playing, from the run's start.
    public void BeforeTheStasis(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () => world.SwitchBgm(P3Bgm.BeforeTheStasis), file, line);

    // His bar, cast facing south from his spot north of the middle, which he keeps until he warps out.
    public void TemporalStasis(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played || Alexander.Enemy is not { } alexander || !alexander.IsAlive()) return;
            Alexander.KeepItsFacing();
            alexander.Cast(TeaP3Actions.TemporalStasis);
        }, file, line);

    // Brute Justice on one cardinal of west and east, Cruise Chaser on the other, each facing the middle, untargetable and
    // off the enemy list.
    public void TheRobotsShow(float at, bool bruteJusticeWest, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            var west = new Placement(new Vector3(-P3Geometry.RobotsOutForTheStasis, 0f, 0f), MathF.PI / 2f);
            var east = new Placement(new Vector3(P3Geometry.RobotsOutForTheStasis, 0f, 0f), -MathF.PI / 2f);
            BruteJustice.KeepItsFacing();
            CruiseChaser.KeepItsFacing();
            BruteJustice.WarpIn(bruteJusticeWest ? west : east, targetable: false);
            CruiseChaser.WarpIn(bruteJusticeWest ? east : west, targetable: false);
        }, file, line);

    // Both robots go once their cones are spent, and he leaves his spot north for the middle.
    public void TheRobotsLeave(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            BruteJustice.WarpOut();
            CruiseChaser.WarpOut();
        }, file, line);

    public void WarpsOut(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(at, () =>
        {
            if (!Played) return;
            Alexander.KeepItsFacing();
            Alexander.TurnUntargetable();
        }, file, line);
        At(at + P3Duration.WarpAfterTargetability, () =>
        {
            if (Played) Alexander.WarpOut();
        }, file, line);
    }

    // Targetable in the middle, on `seat`, his warp-in's timeline played.
    public void WarpsIn(float at, PartyRole seat, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            TakeTarget(seat);
            Alexander.WarpIn(P3Geometry.AlexanderPrimeInTheMiddle, targetable: true);
        }, file, line);

    public void InceptionFormation(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOnHim(at, TeaP3Actions.InceptionFormation, file, line);
}
