using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea;

// How a boss walks after its target: at Speed, once the target stands more than SetsOffPastTheHitboxes past their two
// hitboxes, until it is within StopsPastTheHitboxes.
public sealed record TeaBossWalk(float Speed, float StopsPastTheHitboxes, float SetsOffPastTheHitboxes);

// One boss of the fight. No enmity is played: it has the one target it was last given and faces it. It stands still
// while that target is in reach of its auto-attack, walks after it once it is not until it is well inside that reach
// again, and holds still while it casts. Its owner ticks it only while the fight plays, and asks where it stands every
// frame, so where it stood is known once it has gone.
public sealed class TeaBoss(SimWorld world, TeaBossWalk walk)
{
    private const float StopsWithin = 0.05f;

    private Vector3 lastSeenAt;
    private bool walksAfterItsTarget;
    private bool hasYetToBeShownItsTarget;
    private float walksNotBefore = float.NegativeInfinity;

    public SimEnemy? Enemy { get; private set; }

    public SimCharacter? Target { get; private set; }

    // From KeepItsFacing until TurnBackToItsTarget.
    public bool KeepsItsFacing { get; private set; }

    // How far from its target's centre it comes to rest after a walk, and how far it lets it stand before one.
    public float StopsFromItsTarget => Reach + walk.StopsPastTheHitboxes;

    public float SetsOffBeyond => Reach + walk.SetsOffPastTheHitboxes;

    private float Reach => (Enemy?.HitboxRadius ?? 0f) + (Target?.HitboxRadius ?? 0f);

    // As `config` has it, turned to a target it already has unless it is held. Listed by hand (EnemyListMode.Manual), it
    // is on the enemy list while it can be targeted: one spawned unseen and untargetable joins the list as it turns
    // targetable.
    public void Spawn(EnemySpawnConfig config)
    {
        Enemy = world.SpawnEnemy(config);
        lastSeenAt = config.Placement.Position;
        if (config.EnemyList == EnemyListMode.Manual) Enemy?.SetVisibleInEnemyList(config.Targetable);
        if (!KeepsItsFacing) TurnToItsTarget();
    }

    public void TurnTargetable()
    {
        if (Enemy is not { } enemy) return;
        enemy.SetTargetable(true);
        if (enemy.EnemyListMode == EnemyListMode.Manual) enemy.SetVisibleInEnemyList(true);
    }

    // The mirror of TurnTargetable: untargetable, and off the enemy list when listed by hand.
    public void TurnUntargetable()
    {
        if (Enemy is not { } enemy) return;
        enemy.SetTargetable(false);
        if (enemy.EnemyListMode == EnemyListMode.Manual) enemy.SetVisibleInEnemyList(false);
    }

    // Away: it keeps its spot and facing, turns untargetable and plays the warp's start, whose end hides the model. It
    // keeps its target, to turn back to as it comes back; a Provoke while away is not heard. UNVERIFIED for Perfect
    // Alexander that the timeline hides him: every other boss seen warping was hidden 0.75 to 2.32 s after it.
    public void WarpOut(ushort timeline = ActionTimelineId.WarpStart)
    {
        KeepItsFacing();
        TurnUntargetable();
        Enemy?.PlayActionTimeline(timeline);
    }

    // Back on `at`, facing as `at` has it, the warp's end played, which shows the model. Targetable, it turns back to its
    // target at its turn speed and walks after it only once `holdsItsWalkFor` has passed; otherwise it stays held.
    public void WarpIn(Placement at, bool targetable, float holdsItsWalkFor = 0f, ushort timeline = ActionTimelineId.WarpEnd)
    {
        Stand(at);
        walksNotBefore = world.Events.Elapsed + holdsItsWalkFor;
        if (targetable)
        {
            TurnTargetable();
            TurnBackToItsTarget();
        }
        Enemy?.PlayActionTimeline(timeline);
    }

    // Brought down without dying: it keeps its spot and facing, turns untargetable, leaves the enemy list and fades out.
    public void Leave()
    {
        KeepItsFacing();
        if (Enemy is not { IsActive: true } enemy) return;
        enemy.SetTargetable(false);
        if (enemy.EnemyListMode == EnemyListMode.Manual) enemy.SetVisibleInEnemyList(false);
        enemy.FadeOut();
    }

    // Where it stands; once it has left, where it last stood.
    public Vector3 Position()
    {
        if (Enemy is { IsActive: true } enemy) lastSeenAt = enemy.Position;
        return lastSeenAt;
    }

    // Stops it and puts it there: where it lands, or where a later start has it.
    public void Stand(Placement at)
    {
        walksAfterItsTarget = false;
        if (Enemy is not { } enemy) return;
        enemy.StopMoving();
        enemy.SetPosition(at);
        Position();
    }

    public void SetTarget(SimCharacter target)
    {
        Target = target;
        if (KeepsItsFacing) return;
        TurnToItsTarget();
    }

    // A Provoke aimed at it gives it to whoever pressed it, `takesHold` after the press, while `stillPlayed` holds. One
    // that can't be targeted hears none: the client lets nobody aim at it.
    public void Hear(TeaProvoke provoke, float takesHold, Func<bool> stillPlayed)
    {
        if (!stillPlayed() || Enemy is not { Targetable: true } enemy || !enemy.IsAlive() || (ulong)enemy.GameObjectId != provoke.TargetId) return;
        world.Events.Add(MathF.Max(0f, provoke.At + takesHold - world.Events.Elapsed), () =>
        {
            if (stillPlayed() && provoke.By.IsAlive()) SetTarget(provoke.By);
        });
    }

    // It keeps the facing and the spot it has, whatever its target does, until TurnBackToItsTarget.
    public void KeepItsFacing()
    {
        Enemy?.KeepFacing(null);
        Enemy?.StopMoving();
        walksAfterItsTarget = false;
        KeepsItsFacing = true;
    }

    public void TurnBackToItsTarget()
    {
        KeepsItsFacing = false;
        TurnToItsTarget();
    }

    public void Tick()
    {
        if (hasYetToBeShownItsTarget && !KeepsItsFacing && Enemy is { PacketSpawnPending: false }) TurnToItsTarget();
        WalkAfterATargetOutOfReach();
    }

    // The client has a spawned actor only some frames after its spawn and drops what is written to it before: a boss
    // turned to its target that early is shown it again once it is there.
    private void TurnToItsTarget()
    {
        if (Enemy is not { } enemy || !enemy.IsAlive() || Target is not { } target || !target.IsAlive()) return;
        hasYetToBeShownItsTarget = enemy.PacketSpawnPending;
        enemy.SetTarget(target, follow: false);
        enemy.KeepFacing(target);
    }

    // A boss the client does not have yet reads no hitbox, so its reach is not known.
    private void WalkAfterATargetOutOfReach()
    {
        if (Enemy is not { } enemy || !enemy.IsAlive() || enemy.PacketSpawnPending) return;
        if (KeepsItsFacing || Target is not { } target || !target.IsAlive())
        {
            if (walksAfterItsTarget) enemy.StopMoving();
            walksAfterItsTarget = false;
            return;
        }
        if (world.Events.Elapsed < walksNotBefore) return;
        var apart = TeaParty.Apart(enemy.Position, target.Position);
        if (!walksAfterItsTarget && apart <= SetsOffBeyond) return;
        var stop = StopsFromItsTarget;
        if (apart <= stop + StopsWithin)
        {
            if (walksAfterItsTarget) enemy.StopMoving();
            walksAfterItsTarget = false;
            return;
        }
        walksAfterItsTarget = true;
        var from = Vector3.Normalize(new Vector3(enemy.Position.X - target.Position.X, 0f, enemy.Position.Z - target.Position.Z));
        enemy.MoveTo(target.Position + from * stop, walk.Speed);
    }
}
