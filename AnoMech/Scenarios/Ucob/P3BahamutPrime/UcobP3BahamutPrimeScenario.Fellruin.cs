using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

// Fellruin: the three stand 10 y out towards the three neurolinks, in a rolled order, facing the middle. Nael's quote
// names Raven Dive and Lunar Dynamo in the order she plays them; Raven Dive takes her onto its player, where she stays.
// Tempest Wing's two tethers; Twintania's Aetheric Profusion, which only those in a neurolink live through; his wing on
// each holder; he turns targetable where he stands, with Gigaflare, and four Meteor Streams fall on four players.
public sealed partial class UcobP3BahamutPrimeScenario
{
    public const float FellruinQuoteAt = F + 8.30f;
    public const float FellruinTethersAt = F + 13.32f;
    public static readonly IReadOnlyList<float> FellruinMovesAt = [F + 13.41f, F + 16.49f];
    public const float FellruinProfusionAt = F + 15.37f;
    public const float FellruinTempestWingAt = F + 19.42f;
    public const float FellruinTargetable = F + 22.55f;
    public static readonly IReadOnlyList<float> FellruinMeteorsAt = [F + 23.66f, F + 23.72f, F + 23.77f, F + 23.83f];

    // UNVERIFIED: when Nael and Twintania leave.
    private const float FellruinTheyLeaveAt = F + 24.5f;

    public static readonly IReadOnlyDictionary<WaymarkSlot, float> LinkBearings =
        new Dictionary<WaymarkSlot, float> { [WaymarkSlot.A] = 300f, [WaymarkSlot.B] = 60f, [WaymarkSlot.C] = 180f };

    private void Fellruin()
    {
        Trio(F, ActionId.FellruinTrio, FellruinSpots, FellruinTheyLeaveAt);
        world.Events.Add(FellruinQuoteAt, () => UcobQuotes.Say(state.FellruinQuote == UcobP3FellruinQuote.RavenDiveFirst
            ? UcobQuotes.RavenDiveThenDynamo
            : UcobQuotes.DynamoThenRavenDive));
        world.Events.Add(FellruinTethersAt, () => TempestWingTethers(state.FellruinTethers));
        var moves = FellruinMoves(state.FellruinQuote);
        for (var i = 0; i < moves.Count; i++)
        {
            var move = moves[i];
            world.Events.Add(FellruinMovesAt[i], () => FellruinMove(move));
        }
        world.Events.Add(FellruinProfusionAt, () => twintania?.Cast(Actions.AethericProfusion));
        world.Events.Add(FellruinTempestWingAt, TempestWing);
        world.Events.Add(FellruinTargetable, () => HeTakes(PartyRole.MainTank));
        for (var meteor = 0; meteor < FellruinMeteorsAt.Count; meteor++)
        {
            var seat = state.FellruinMeteors[meteor];
            world.Events.Add(FellruinMeteorsAt[meteor], () => MeteorStream(seat));
        }
    }

    public static IReadOnlyList<UcobQuoteMove> FellruinMoves(UcobP3FellruinQuote quote)
        => quote == UcobP3FellruinQuote.RavenDiveFirst
            ? [UcobQuoteMove.RavenDive, UcobQuoteMove.Dynamo]
            : [UcobQuoteMove.Dynamo, UcobQuoteMove.RavenDive];

    public static Placement FellruinSpot(WaymarkSlot link) => OnTheRim(Geometry.FellruinLinkRadius, LinkBearings[link]);

    private (Placement Bahamut, Placement Nael, Placement Twintania) FellruinSpots()
        => (FellruinSpot(state.FellruinLinkOf(UcobP3Boss.Bahamut)),
            FellruinSpot(state.FellruinLinkOf(UcobP3Boss.Nael)),
            FellruinSpot(state.FellruinLinkOf(UcobP3Boss.Twintania)));

    // UNVERIFIED: which way she faces once she lands.
    private void FellruinMove(UcobQuoteMove move)
    {
        if (nael is not { } her) return;
        if (move == UcobQuoteMove.Dynamo)
        {
            her.Cast(Actions.LunarDynamo);
            return;
        }
        if (LivingOrNext(state.FellruinRavenDive) is not { } target) return;
        var spot = target.Position with { Y = 0f };
        her.TeleportTo(new Placement(spot, HeadingFrom(her.Position, spot)));
        her.Cast(Actions.RavenDive, target);
    }

    private void MeteorStream(PartyRole seat)
    {
        if (world.Party.Get(seat) is not { } target || !target.IsAlive()) return;
        geminus?.CastFromHelper(Actions.MeteorStream, target, at: new Placement(target.Position with { Y = 0f }, 0f));
    }

    internal static Vector3 LinkSpot(WaymarkSlot link) => NeurolinksAndDivesWaymarks.First(mark => mark.Slot == link).Offset with { Y = 0f };
}
