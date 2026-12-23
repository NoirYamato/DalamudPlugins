using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea;

// The sludge each Earth Missile leaves where it landed, from its appearing until it fades, and the bots' way round it.
// Whoever stands in one carries Sludge and Heavy, as the fight gives them, both taken off as it leaves, dies or the
// sludge fades round it; whoever stays in sludge P2Duration.SludgeKillsAfter dies of it, once a stay, short of a tank's
// invulnerability (UNVERIFIED: the fight hurts over time, and nobody was seen to die of one). Kept here, who has stood in
// it since when, since its owner ticks it only while the fight plays. UNVERIFIED: that the client slows a player for the
// sim's Heavy, and that the sludge is drawn spawned with an id and a placement only.
public sealed class TeaP2Sludge(SimWorld world)
{
    internal const string StoodInSludge = "Stood in the sludge an Earth Missile leaves: it burns whoever stays in it";

    private const float BotsKeepClearBy = 0.2f;
    private const float FadesFor = 1.3f;

    private readonly List<(Vector3 Centre, SimEventObject? Puddle, CircleObstacle Obstacle)> standing = [];
    private readonly Dictionary<SimCharacter, float> inSince = [];
    private readonly HashSet<SimCharacter> dealt = [];

    // The centres of the sludge standing now.
    public IReadOnlyList<Vector3> Standing => standing.Select(sludge => sludge.Centre).ToList();

    // It fades P2Duration.SludgeLasts later, and is despawned once it has faded.
    public void Lay(Vector3 at)
    {
        var centre = new Vector3(at.X, 0f, at.Z);
        var puddle = world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = P2EObjId.Sludge, Placement = new Placement(centre, 0f) });
        var obstacle = world.Obstacles.Add(new CircleObstacle(new Vector2(centre.X, centre.Z), P2Geometry.SludgeRadius + BotsKeepClearBy));
        var sludge = (centre, puddle, obstacle);
        standing.Add(sludge);
        world.Events.Add(P2Duration.SludgeLasts, () =>
        {
            if (!standing.Remove(sludge)) return;
            world.Obstacles.Remove(obstacle);
            if (puddle is null) return;
            puddle.FadeOut();
            world.Events.Add(FadesFor, puddle.Despawn);
        });
    }

    internal void Tick()
    {
        var now = world.Events.Elapsed;
        var inside = world.Party.ActiveMembers()
            .Where(member => standing.Any(sludge => TeaParty.Apart(member.Position, sludge.Centre) <= P2Geometry.SludgeRadius))
            .ToHashSet();
        foreach (var member in inSince.Keys.Where(member => !inside.Contains(member)).ToList())
        {
            inSince.Remove(member);
            dealt.Remove(member);
            member.RemoveStatus(P2StatusId.Sludge);
            member.RemoveStatus(P2StatusId.Heavy);
        }
        var verdicts = new Verdicts();
        foreach (var member in inside)
        {
            if (!inSince.TryGetValue(member, out var since))
            {
                inSince[member] = now;
                member.AddStatus(P2StatusId.Sludge);
                member.AddStatus(P2StatusId.Heavy, statusParam: P2Rules.SludgeSlowsBy);
            }
            else if (now - since >= P2Duration.SludgeKillsAfter && !TeaParty.Invulnerable(member) && dealt.Add(member))
                verdicts.Kill(member, P2ActionId.EarthMissile, StoodInSludge);
        }
        verdicts.Deal();
    }
}
