using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// A light or a dark ring round every player, each of which has to touch one of the other colour as they go off.
internal sealed class TfvRings(TfvFight fight)
{
    public const float GoOffAfter = 5.1f;
    // UNVERIFIED: how near is near enough.
    public const float TouchWithin = 2.5f;

    public static TfvColour RingOf(TfvState state, int time, PartyRole role) => TfvFight.IsSupport(role) == (state.SupportRings[time] == TfvColour.Light) ? TfvColour.Light : TfvColour.Dark;

    public void Play(int time, float icons)
    {
        fight.Clock.Add(icons, () =>
        {
            foreach (var (role, member) in fight.Living)
                member.AttachLockonVfx(RingOf(fight.State, time, role) == TfvColour.Light ? LockonId.LightRing : LockonId.DarkRing);
        });
        fight.Clock.Add(icons + GoOffAfter, () =>
        {
            var rings = fight.Living.Select(seat => (Colour: RingOf(fight.State, time, seat.Role), At: seat.Member.Position.Flat(), seat.Member)).ToList();
            foreach (var ring in rings)
                if (rings.Any(other => other.Colour != ring.Colour && Vector2.Distance(other.At, ring.At) <= TouchWithin)) ring.Member.ShowVfx(VfxId.RingsMet);
                else fight.Grief?.CastFromHelper(ring.Colour == TfvColour.Light ? TfvActions.LightRingFails : TfvActions.DarkRingFails, at: TfvFight.FacingSouth(ring.At));
        });
    }
}
