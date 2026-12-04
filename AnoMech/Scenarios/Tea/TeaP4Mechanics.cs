using System;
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
// by a Provoke, and he falls on the timeline. Every P4 piece is made here and reaches the world, the presses, the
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
    }

    internal SimWorld World => world;

    internal TeaPresses Presses => presses;

    public TeaBoss Alexander { get; }

    public TeaP4Projections Projections { get; }

    public TeaP4Clones Clones { get; }

    public TeaP4Busters Busters { get; }

    // He has fallen: nothing decides or hits from then on.
    public bool Fallen { get; private set; }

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
    }

    // On the run's clock, whenever it is called.
    internal void At(float time, Action action, string file, int line)
        => world.Events.FromRunStart(() =>
        {
            world.Events.Add(time, action, file, line);
            return true;
        });
}
