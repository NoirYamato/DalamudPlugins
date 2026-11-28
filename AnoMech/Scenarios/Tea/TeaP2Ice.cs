using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea;

// The ice the Ice Missile leaves where it landed, and the bots' way round it: a small puddle P2Duration.IcePuddleAfterTheMissile
// after the hit, which grows once into a second, larger one on the same centre, the two standing together until the small
// one fades. Whoever stays inside the larger one standing P2Duration.IceKillsAfter dies of it, once a stay, short of a
// tank's invulnerability (UNVERIFIED: nobody was seen in either). Its owner reads where it landed to freeze a tornado.
// UNVERIFIED: that the puddles are drawn spawned with an id and a placement only.
public sealed class TeaP2Ice(SimWorld world)
{
    internal const string StoodInTheIce = "Stood in the ice: the puddle the Ice Missile leaves grows once, and whoever stays in it dies";

    private const float BotsKeepClearBy = 0.2f;
    private const float FadesFor = 1.3f;

    private (SimEventObject? Puddle, CircleObstacle Obstacle)? small;
    private (SimEventObject? Puddle, CircleObstacle Obstacle)? grown;
    private readonly Dictionary<SimCharacter, float> inSince = [];
    private readonly HashSet<SimCharacter> dealt = [];

    // Where the Ice Missile landed, from its hit on.
    public Vector3? LandedOn { get; private set; }

    public bool SmallStands => small is not null;

    public bool GrownStands => grown is not null;

    // How far from where it landed the ice standing now holds a player: none, the small puddle's, then the grown one's.
    public float Radius => GrownStands ? P2Geometry.GrownIceRadius : SmallStands ? P2Geometry.SmallIceRadius : 0f;

    // The small puddle settles there P2Duration.IcePuddleAfterTheMissile later, and fades P2Duration.SmallIceLasts after
    // it settled.
    public void Lands(Vector3 at)
    {
        var centre = new Vector3(at.X, 0f, at.Z);
        LandedOn = centre;
        world.Events.Add(P2Duration.IcePuddleAfterTheMissile, () =>
        {
            small = Spawn(P2EObjId.SmallIce, centre, P2Geometry.SmallIceRadius);
            world.Events.Add(P2Duration.SmallIceLasts, () => Leave(ref small));
        });
    }

    // The grown puddle on the same centre; with `leaves`, it fades P2Duration.GrownIceLasts later, else it stands until the
    // run ends. Nothing grows where no ice landed.
    public void Grows(bool leaves)
    {
        if (LandedOn is not { } centre || GrownStands) return;
        grown = Spawn(P2EObjId.LargeIce, centre, P2Geometry.GrownIceRadius);
        if (leaves) world.Events.Add(P2Duration.GrownIceLasts, () => Leave(ref grown));
    }

    // Where a later start finds the grown puddle, `secondsLeft` before it fades.
    public void LayTheGrown(Vector3 at, float secondsLeft)
    {
        if (GrownStands) return;
        var centre = new Vector3(at.X, 0f, at.Z);
        LandedOn = centre;
        grown = Spawn(P2EObjId.LargeIce, centre, P2Geometry.GrownIceRadius);
        world.Events.Add(secondsLeft, () => Leave(ref grown));
    }

    // Whether `point` lies within `within` of where the ice landed.
    public bool Reaches(Vector3 point, float within) => LandedOn is { } centre && TeaParty.Apart(point, centre) <= within;

    private (SimEventObject? Puddle, CircleObstacle Obstacle) Spawn(uint eobjId, Vector3 centre, float radius)
    {
        var puddle = world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = eobjId, Placement = new Placement(centre, 0f) });
        var obstacle = world.Obstacles.Add(new CircleObstacle(new Vector2(centre.X, centre.Z), radius + BotsKeepClearBy));
        return (puddle, obstacle);
    }

    private void Leave(ref (SimEventObject? Puddle, CircleObstacle Obstacle)? ice)
    {
        if (ice is not { } leaving) return;
        ice = null;
        world.Obstacles.Remove(leaving.Obstacle);
        if (leaving.Puddle is not { } puddle) return;
        puddle.FadeOut();
        world.Events.Add(FadesFor, puddle.Despawn);
    }

    internal void Tick()
    {
        var now = world.Events.Elapsed;
        var radius = Radius;
        var inside = LandedOn is { } centre && radius > 0f
            ? world.Party.ActiveMembers().Where(member => TeaParty.Apart(member.Position, centre) <= radius).ToHashSet()
            : new HashSet<SimCharacter>();
        foreach (var member in inSince.Keys.Where(member => !inside.Contains(member)).ToList())
        {
            inSince.Remove(member);
            dealt.Remove(member);
        }
        var verdicts = new Verdicts();
        foreach (var member in inside)
        {
            if (!inSince.TryGetValue(member, out var since)) inSince[member] = now;
            else if (now - since >= P2Duration.IceKillsAfter && !TeaParty.Invulnerable(member) && dealt.Add(member))
                verdicts.Kill(member, P2ActionId.EarthMissileIce, StoodInTheIce);
        }
        verdicts.Deal();
    }
}
