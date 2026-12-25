using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Light and Dark Vengeance: everyone holds one of the two for a minute, and stepping into a pool on the floor gives its colour
// or renews it. Whoever lets it run out loses hold of itself.
internal sealed class TfvVengeance(SimWorld world)
{
    public const float Lasts = 60f;
    private const float RunOutLasts = 5f;

    private readonly HashSet<(SimCharacter Member, TfvPuddle Puddle)> inside = [];
    private bool looked;

    public static ushort StatusOf(TfvColour colour) => colour == TfvColour.Light ? StatusId.LightVengeance : StatusId.DarkVengeance;

    public static TfvColour? ColourOf(SimCharacter member) =>
        member.HasStatus(StatusId.LightVengeance) ? TfvColour.Light : member.HasStatus(StatusId.DarkVengeance) ? TfvColour.Dark : null;

    public static float Left(SimCharacter member) =>
        (member.FindStatus(StatusId.LightVengeance) ?? member.FindStatus(StatusId.DarkVengeance))?.RemainingTime ?? 0f;

    public void Give(SimCharacter member, TfvColour colour, float seconds = Lasts) => member.AddStatus(StatusOf(colour), seconds);

    public void Tick()
    {
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()))
        foreach (var puddle in TfvPuddle.All)
        {
            var key = (member, puddle);
            if (!puddle.Holds(member.Position.Flat())) inside.Remove(key);
            else if (inside.Add(key) && looked) Give(member, puddle.Colour);
        }
        looked = true;
    }

    public void Hear(StatusLost lost)
    {
        if (lost is not { Reason: StatusLossReason.Expired, Holder: ISimPartyMember member }) return;
        // UNVERIFIED: that Light turns its holder to stone; Dark's holder is seen to lose hold of itself.
        ushort? leaves = lost.StatusId switch
        {
            StatusId.LightVengeance => StatusId.Petrification,
            StatusId.DarkVengeance => StatusId.Hysteria,
            _ => null,
        };
        if (leaves is not { } status) return;
        lost.Holder.AddStatus(status, RunOutLasts);
        world.Fail($"{SettingsGrid.RoleLabel(member.Role, world.Party.Seats)}: let {(lost.StatusId == StatusId.LightVengeance ? "Light" : "Dark")} Vengeance run out; step into a pool of light or dark at least once a minute");
    }
}
