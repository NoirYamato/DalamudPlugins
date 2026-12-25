using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Holds whoever is bound on its spot. The fight's Bind is one the client's sheet doesn't list as a lock (UNVERIFIED: whether
// the client holds the player by itself), so a member that walks off is put back.
internal sealed class TfvBinds(SimWorld world)
{
    private const float Slack = 0.35f;

    private readonly Dictionary<SimCharacter, Vector2> held = [];

    public bool Holds(SimCharacter member) => held.ContainsKey(member);

    public void Hold(SimCharacter member, float seconds, Vector2? at = null)
    {
        member.AddStatus(StatusId.Bind, seconds);
        HoldAt(member, at ?? member.Position.Flat());
    }

    public void HoldAt(SimCharacter member, Vector2 at)
    {
        member.StopMoving();
        held[member] = at;
    }

    public void Tick()
    {
        foreach (var (member, at) in held.ToList())
        {
            if (!member.IsAlive() || !member.HasStatus(StatusId.Bind)) held.Remove(member);
            else if (Vector2.Distance(member.Position.Flat(), at) > Slack && !member.ConfusedChaseHeld) member.TeleportTo(new Placement(at.OnTheFloor(), member.Rotation));
        }
    }
}
