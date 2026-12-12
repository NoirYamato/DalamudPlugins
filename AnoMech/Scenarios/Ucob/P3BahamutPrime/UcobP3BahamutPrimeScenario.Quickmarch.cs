using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

// Quickmarch: he lines up on a rolled rim spot, Nael 10 y on his left and Twintania 10 y on his right, all three facing
// the middle, and the three dive across together. Twisters under four players; Megaflare's markers on three DPS, its
// puddles where four players stand, then its bursts on both healers and two of the marked; he comes back to the middle;
// Earth Shaker's markers on both healers and the unmarked DPS, Tempest Wing's two tethers, Megaflare's stack on one of
// the marked, the shakers' cones from the middle through their players, and his wing on each tether's holder.
public sealed partial class UcobP3BahamutPrimeScenario
{
    public const float QuickmarchDiveBarsAt = Q + 8.36f;
    public const float QuickmarchTwistersAt = Q + 13.20f;
    public const float QuickmarchMarkersAt = Q + 15.28f;
    public const float QuickmarchPuddleBarsAt = Q + 15.38f;
    public const float QuickmarchSpreadsAt = Q + 16.40f;
    public const float QuickmarchTargetable = Q + 17.58f;
    public const float QuickmarchShakerMarkersAt = Q + 17.62f;
    public const float QuickmarchTethersAt = Q + 18.66f;
    public const float QuickmarchStackAt = Q + 20.40f;
    public const float QuickmarchShakersAt = Q + 22.74f;
    public const float QuickmarchTempestWingAt = Q + 24.76f;

    // UNVERIFIED: when Nael and Twintania leave.
    private const float QuickmarchTheyLeaveAt = Q + 15.5f;

    public const float QuickmarchBesideHim = 10f;

    private void Quickmarch()
    {
        var bearing = 45f * (int)state.QuickmarchSpot;
        Trio(Q, ActionId.QuickmarchTrio, () => QuickmarchSpots(bearing), QuickmarchTheyLeaveAt);
        world.Events.Add(QuickmarchDiveBarsAt, () =>
        {
            bahamut?.Cast(Actions.MegaflareDive);
            nael?.Cast(Actions.LunarDive);
            twintania?.Cast(Actions.TwistingDive);
        });
        world.Events.Add(QuickmarchTwistersAt, () => twisters.Drop(world, Living(state.QuickmarchTwistersOn)));
        world.Events.Add(QuickmarchMarkersAt, () => Lockon(state.QuickmarchMarked, LockonId.MegaflareStack));
        world.Events.Add(QuickmarchPuddleBarsAt, () => MegaflarePuddles(state.QuickmarchSpreads));
        world.Events.Add(QuickmarchSpreadsAt, () => MegaflareSpreads(state.QuickmarchSpreads));
        world.Events.Add(QuickmarchTargetable, () => BackToTheMiddle(PartyRole.MainTank));
        world.Events.Add(QuickmarchShakerMarkersAt, () => Lockon(state.QuickmarchShakers, LockonId.EarthShaker));
        world.Events.Add(QuickmarchTethersAt, () => TempestWingTethers(state.QuickmarchTethers));
        world.Events.Add(QuickmarchStackAt, () => MegaflareStack(state.QuickmarchStackOn));
        world.Events.Add(QuickmarchShakersAt, () => EarthShakers(state.QuickmarchShakers));
        world.Events.Add(QuickmarchTempestWingAt, TempestWing);
    }

    public static (Placement Bahamut, Placement Nael, Placement Twintania) QuickmarchSpots(float bearing)
    {
        var his = OnTheRim(Geometry.QuickmarchRimRadius, bearing);
        return (his,
            new Placement(his.Position + QuickmarchBesideHim * Dir3(bearing + 90f), his.Rotation),
            new Placement(his.Position + QuickmarchBesideHim * Dir3(bearing - 90f), his.Rotation));
    }

    // A floor burst where each of its players stands as its bar starts. UNVERIFIED: whose spots they are.
    private void MegaflarePuddles(IEnumerable<PartyRole> seats)
    {
        foreach (var member in Living(seats))
        {
            var spot = member.Position with { Y = 0f };
            state.MegaflarePuddleAims.Add((spot, world.Events.Elapsed));
            bahamut?.CastFromHelper(Actions.MegaflarePuddle, spot, at: new Placement(spot, 0f));
        }
    }
}
