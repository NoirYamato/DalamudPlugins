using System;
using System.Numerics;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Motion;

// Bots and NPCs, which the server moves in retail: the sim owns the position, and the model
// follows it through SetPos/Move packets, trailing by however long the client takes to apply them.
internal sealed class SimulatedMotion : CharacterMotion, INavigated
{
    private readonly Func<IBattleCharaProxy?> proxy;
    private readonly Coordinates coordinates;
    private readonly ActorControl actorControl;
    private readonly ModelSync model;
    private readonly Navigator navigator;

    private Vector3 position;
    private float rotation;

    // The way the model faces while it looks at somebody (LookAt), in place of the sim's, which the mechanics go on reading.
    private float? shownRotation;

    // Where it stood as it looked. A look outlasts an order to where the character is already, a walk doesn't.
    private Vector3 lookedFrom;
    internal const float AStep = 0.05f;

    // Turned some way on purpose, rather than by the way it walked. A walk ends it.
    private bool aimed;

    // False until the sim gives the character a transform; the first tick with a model adopts
    // the model's instead, so a turn can't drag it to the origin.
    private bool placed;

    // A step went out since the last Halt, so the model may be aimed ahead of the sim.
    private bool stepping;
    private float stepSpeed;

    private Trajectory? forcedMove;

    // The forced move's packet animates the model itself (a server carry, an NPC knockback), so no
    // ActorMove may cut across it.
    private bool forcedByActorControl;
    private float forcedSpeed;
    private ActorMoveFlags forcedFlags = ActorMoveFlags.Knockback;

    // An NPC, which the server moves through a knockback with its own packet; a bot's knockback is
    // what its client reports, ActorMoves.
    private readonly bool npc;

    // Retail's Super Cyclone push of a Razor Plume (3-4y, row speed 40). UNVERIFIED whether the
    // server sends another duration for other pushes.
    private const float NpcKnockbackSeconds = 0.5f;

    public SimulatedMotion(Func<IBattleCharaProxy?> proxy, Coordinates coordinates, ActorControl actorControl, ObstacleField obstacles, float? turnSpeed, bool npc)
    {
        this.proxy = proxy;
        this.coordinates = coordinates;
        this.actorControl = actorControl;
        this.npc = npc;
        Obstacles = obstacles;
        model = new ModelSync(proxy, coordinates, turnSpeed);
        navigator = new Navigator(this);
    }

    public override Vector3 Position => position;
    public override float Rotation => rotation;
    public ObstacleField Obstacles { get; }
    public float HitboxRadius => proxy()?.HitboxRadius ?? 0f;
    public bool TurnsAlongPath => true;

    public override bool IsMoving => navigator.IsMoving || forcedMove != null;
    public override bool IsForcedMoving => forcedMove != null;
    public override Vector3? Destination => navigator.Destination ?? forcedMove?.End;
    public override bool IsIntercepting => navigator.IsIntercepting;

    public override float ModelDivergence => modelDivergence;
    public override float MaxModelDivergence => maxModelDivergence;
    private float modelDivergence;
    private float maxModelDivergence;

    public override void SetPosition(Vector3 newPosition)
    {
        placed = true;
        position = newPosition;
        model.SetPos(newPosition);
    }

    public override void SetPlacement(Placement placement)
    {
        placed = true;
        shownRotation = null;
        aimed = false;
        position = placement.Position;
        rotation = placement.Rotation;
        model.SetPos(placement.Position, placement.Rotation);
    }

    public override void Seed(Placement placement)
    {
        placed = true;
        position = placement.Position;
        rotation = placement.Rotation;
        model.Assume(placement.Position, placement.Rotation);
    }

    public override void ResendTransform() => model.SetPos(position);

    // The sim's turn takes effect at once, so a scenario that faces and fires in the same tick
    // still aims where it faced; only the model turns at the turn speed.
    public override void TurnTo(float newRotation)
    {
        aimed = true;
        Turn(newRotation);
    }

    private void Turn(float newRotation)
    {
        rotation = newRotation;
        shownRotation = null;
        model.Turn(newRotation);
    }

    void INavigated.Turn(float newRotation)
    {
        if (shownRotation is not null && !aimed && position.FlatDistance(lookedFrom) < AStep) rotation = newRotation;
        else Turn(newRotation);
    }

    public override void Face(Vector3 target)
    {
        aimed = true;
        navigator.Face(target);
    }

    // For show only (BotAttacks): the model turns, Rotation stays.
    internal void LookAt(Vector3 target)
    {
        var way = target - position;
        if (way.X * way.X + way.Z * way.Z < 1e-6f) return;
        lookedFrom = position;
        shownRotation = MathF.Atan2(way.X, way.Z);
        model.Turn(shownRotation.Value);
    }

    internal float ShownRotation => shownRotation ?? rotation;
    internal bool Aimed => aimed;

    public override void MoveTo(Vector3 target, float speed, float? finalRotation)
    {
        aimed = finalRotation is not null || aimed && position.FlatDistance(target) < AStep;
        navigator.MoveTo(target, speed, finalRotation);
    }

    public override void Follow(SimCharacter? target, float speed) => navigator.Follow(target, speed, forced: false);

    public void KeepFacing(SimCharacter? target) => navigator.KeepFacing(target);

    public override void Intercept(SimTether? tether, float margin) => navigator.Intercept(tether, margin);

    public override void Stop() => navigator.Stop();

    public override void Clear()
    {
        navigator.Clear();
        forcedMove = null;
    }

    public override void Force(ForcedMove move)
    {
        switch (move)
        {
            case ForcedMove.Knockback kb:
                SlideAway(kb.From, kb.Row.Distance, kb.Row.Speed > 0f ? kb.Row.Distance / kb.Row.Speed : 0f);
                break;
            case ForcedMove.PushAway away:
                SlideAway(away.From, away.Distance, away.DurationSeconds);
                break;
            case ForcedMove.Push push:
            {
                var to = position + new Vector3(MathF.Sin(push.Heading), 0f, MathF.Cos(push.Heading)) * push.Distance;
                Slide(to, push.DurationSeconds);
                break;
            }
            case ForcedMove.March march:
            {
                var to = position + new Vector3(MathF.Sin(march.Heading), 0f, MathF.Cos(march.Heading)) * march.Distance;
                Slide(to, march.DurationSeconds);
                if (npc) break;
                forcedMove = Trajectory.Walk(position, to, march.DurationSeconds);
                // The walk flag, for a walking animation: unflagged, the model was seen to slide (UNVERIFIED that the
                // flag animates it at the march's pace).
                forcedFlags = ActorMoveFlags.Walk;
                rotation = march.Heading;
                shownRotation = null;
                model.Face(march.Heading);
                break;
            }
            case ForcedMove.Carry carry:
                navigator.Clear();
                actorControl.CarryTo(coordinates.ToGlobal(carry.To), ShownRotation, carry.Timeline);
                forcedMove = Trajectory.Carry(position, carry.To);
                forcedByActorControl = true;
                model.Assume(carry.To);
                break;
            case ForcedMove.IceSlide slide:
            {
                navigator.Clear();
                var direction = slide.To - position;
                var heading = direction.LengthSquared() > 1e-6f ? MathF.Atan2(direction.X, direction.Z) : rotation;
                actorControl.Slide(coordinates.ToGlobal(slide.To), heading);
                forcedMove = Trajectory.Slide(position, slide.To, slide.DurationSeconds);
                forcedByActorControl = true;
                rotation = heading;
                shownRotation = null;
                model.Assume(slide.To, heading);
                break;
            }
            case ForcedMove.Teleport teleport:
                SetPlacement(teleport.To);
                break;
            case ForcedMove.Follow follow:
                navigator.Follow(follow.Target, follow.Speed, forced: true);
                break;
        }
    }

    // Placement.Face keeps the facing of a character standing on `from`, which is flung along it.
    private void SlideAway(Vector3 from, float distance, float duration)
        => Slide(new Placement(position, rotation).Face(from).MoveForward(-distance).Position, duration);

    // A knockback or push: an NPC's is one server packet, which the client slides out; a bot's
    // model follows it in ActorMove steps.
    private void Slide(Vector3 to, float duration)
    {
        navigator.Clear();
        if (npc)
        {
            forcedMove = Trajectory.Slide(position, to, NpcKnockbackSeconds);
            forcedByActorControl = true;
            model.NpcKnockback(to, NpcKnockbackSeconds);
            return;
        }
        forcedMove = Trajectory.Slide(position, to, duration);
        forcedByActorControl = false;
        forcedSpeed = duration > 0f ? Vector3.Distance(position, to) / duration : 0f;
        forcedFlags = ActorMoveFlags.Knockback;
    }

    // The model would walk on to the last step sent, up to a send interval off the sim's spot. A
    // move whose packet the client animates itself can't be stopped.
    public override void Settle()
    {
        if (!placed || (forcedMove is not null && forcedByActorControl)) return;
        model.Face(ShownRotation);
        if (forcedMove is not null) model.Glide(position, forcedFlags, forcedSpeed, now: true);
        else model.Glide(position, ActorMoveFlags.None, stepping ? stepSpeed : 0f, now: true);
        model.Flush(0f);
        stepping = false;
    }

    public override void Tick(float deltaSeconds, MotionGates gates)
    {
        if (proxy() is { Exists: true } native)
        {
            var modelPosition = coordinates.ToLocal(native.Position);
            if (!placed)
            {
                position = modelPosition;
                rotation = native.Rotation;
                model.Assume(modelPosition, native.Rotation);
                placed = true;
            }
            modelDivergence = Vector2.Distance(new Vector2(position.X, position.Z), new Vector2(modelPosition.X, modelPosition.Z));
            maxModelDivergence = MathF.Max(maxModelDivergence, modelDivergence);
        }

        if (forcedMove is not null && !gates.Alive && forcedFlags == ActorMoveFlags.Walk)
        {
            // A march is walked, not slid: whoever falls in it stops where it fell.
            forcedMove = null;
            model.Glide(position, forcedFlags, forcedSpeed, now: true);
        }

        if (forcedMove is { } trajectory)
        {
            trajectory.Advance(deltaSeconds);
            position = trajectory.Position;
            if (!forcedByActorControl)
            {
                stepping = true;
                model.Glide(trajectory.Ahead(ModelSync.LeadSeconds), forcedFlags, forcedSpeed, now: trajectory.Done);
            }
            if (trajectory.Done) forcedMove = null;
            else if (forcedByActorControl) return;
        }
        else if (!gates.Alive)
        {
            if (navigator.HasOrders) navigator.Clear();
        }
        else
        {
            if (gates.MovementLocked) navigator.DropUnforced();
            navigator.Tick(deltaSeconds, held: gates.AnimationLocked, gates.SpeedFactor);
        }

        model.Flush(deltaSeconds);
    }

    private void Step(Vector3 next, Vector3 glide, float speed, bool arrived)
    {
        stepping = true;
        stepSpeed = speed;
        position = next;
        model.Glide(glide, ActorMoveFlags.None, speed);
    }

    void INavigated.Step(Vector3 next, Vector3 glide, float speed, bool arrived) => Step(next, glide, speed, arrived);

    // The last throttled move left the model short of where the sim stopped; it walks the rest at
    // the walk's speed, since the ground controller moves at the speed byte.
    void INavigated.Halt()
    {
        if (!stepping) return;
        stepping = false;
        model.Glide(position, ActorMoveFlags.None, stepSpeed, now: true);
    }
}
