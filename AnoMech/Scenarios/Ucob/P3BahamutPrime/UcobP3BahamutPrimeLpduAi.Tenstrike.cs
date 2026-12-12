using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

public sealed partial class UcobP3BahamutPrimeLpduAi
{
    private const float TenstrikeGathers = 6.5f;
    private const float ReadsTheHatchMarkers = 8.3f;
    private const float InterceptsFromAtTheEarliest = 12.5f;
    private const float InterceptsFromAtTheLatest = 15.9f;
    private const float LeavesTheLinks = 19.4f;
    private const float ReadsTheShakerMarkers = 20.25f;
    private const float SwapsAfterTheCones = 0.15f;
    private const float ProvokesAfterTenstrike = 35f;
    private const float SettlesAfterTenstrike = 44f;
    private const float WatchesTenstrikeBreathsFrom = 51.5f;
    private const float WatchesTenstrikeBreathsUntil = 53.5f;
    private const float ClaimsALinkWithin = 5f;
    private const float WaitsOut = 16f;
    private const float WaitsOffTheLink = 48f;
    private const float WaitsSpareOffTheLink = 72f;
    private const float InterceptsAt = 7f;
    private const float HypersensitiveOut = 19f;
    private const float ShakesOut = 12f;
    private static readonly float[] ShakerBearings = [270f, 210f, 150f, 90f];
    private static readonly WaymarkSlot[] Links = [WaymarkSlot.A, WaymarkSlot.B, WaymarkSlot.C];

    private static readonly float ShakersLandAfter = Actions.EarthShakerCone.ResolvesAfter();

    private Stretch AfterTenstrike => new(new Frame(Vector2.Zero, 270f), TS + SettlesAfterTenstrike,
        TS + WatchesTenstrikeBreathsFrom, TS + WatchesTenstrikeBreathsUntil);

    private Vector2 Tenstrike(PartyRole seat, float now)
    {
        if (now < TS + ReadsTheHatchMarkers) return Middle;
        if (now < TS + LeavesTheLinks) return Hatches(seat, now);
        if (now < TS + ReadsTheShakerMarkers) return Middle;
        var secondSetFrom = TenstrikeShakersAt[0] + ShakersLandAfter + SwapsAfterTheCones;
        if (now >= TenstrikeShakersAt[1] + ShakersLandAfter + SwapsAfterTheCones)
            return Regroup(seat, now, PartyRole.OffTank, AfterTenstrike);
        var shakers = now < secondSetFrom ? state.TenstrikeShakers : state.TenstrikeSecondShakers;
        return shakers.Contains(seat) ? ShakerSpot(seat, shakers) : Flat(WaymarkFour);
    }

    private Vector2 Hatches(PartyRole seat, float now)
    {
        var links = HatchLinks();
        if (links.TryGetValue(seat, out var mine))
        {
            var link = LinkCentre(mine);
            if (Member(seat) is { } me && me.HasStatus(StatusId.ManaHypersensitivity))
                return HypersensitiveOut * Vector2.Normalize(link);
            return link;
        }
        var (interceptors, spares) = HatchHelpers(links);
        if (interceptors.TryGetValue(seat, out var guarded))
        {
            var bearing = LinkBearings[guarded];
            var target = links.FirstOrDefault(pair => pair.Value == guarded).Key;
            var hatched = Member(target) is not { } holder || !holder.IsAlive() || holder.HasStatus(StatusId.ManaHypersensitivity);
            if (now >= TS + InterceptsFromAtTheLatest || (now >= TS + InterceptsFromAtTheEarliest && hatched))
                return InterceptsAt * Dir(bearing);
            return WaitsOut * Dir(bearing + WaitsOffTheLink);
        }
        var spare = spares.IndexOf(seat);
        return WaitsOut * Dir(LinkBearings[Links[spare < 0 ? 0 : spare % 2]] + WaitsSpareOffTheLink);
    }

    private Dictionary<PartyRole, WaymarkSlot> HatchLinks()
    {
        var targets = state.TenstrikeHatches.Where(seat => Member(seat) is { } member && member.IsAlive()).ToList();
        var links = new Dictionary<PartyRole, WaymarkSlot>();
        foreach (var seat in targets.Where(seat => !world.Party.IsBotDriven(Member(seat)!)))
        {
            var at = Flat(Member(seat)!.Position);
            var nearest = Links.MinBy(link => Vector2.Distance(at, LinkCentre(link)));
            if (Vector2.Distance(at, LinkCentre(nearest)) <= ClaimsALinkWithin && !links.ContainsValue(nearest)) links[seat] = nearest;
        }
        foreach (var seat in targets.Where(seat => world.Party.IsBotDriven(Member(seat)!)))
        {
            var free = Links.Where(link => !links.ContainsValue(link)).ToList();
            if (free.Count > 0) links[seat] = free[0];
        }
        return links;
    }

    private (Dictionary<PartyRole, WaymarkSlot> Interceptors, List<PartyRole> Spares) HatchHelpers(Dictionary<PartyRole, WaymarkSlot> links)
    {
        var helpers = PerRole.All.Where(seat => !state.TenstrikeHatches.Contains(seat)
            && Member(seat) is { } member && member.IsAlive() && world.Party.IsBotDriven(member)).ToList();
        var interceptors = new Dictionary<PartyRole, WaymarkSlot>();
        foreach (var link in Links.Where(links.ContainsValue))
        {
            if (helpers.Count == 0) break;
            interceptors[helpers[0]] = link;
            helpers.RemoveAt(0);
        }
        return (interceptors, helpers);
    }

    private static Vector2 ShakerSpot(PartyRole seat, IReadOnlyList<PartyRole> shakers)
    {
        var order = shakers.OrderBy(other => UcobSeats.SpotOf(other).IsLeft() ? 0 : 1).ThenBy(other => UcobSeats.SpotOf(other).Number()).ToList();
        return ShakesOut * Dir(ShakerBearings[order.IndexOf(seat) % ShakerBearings.Length]);
    }

    private static Vector3 WaymarkFour => NeurolinksAndDivesWaymarks.First(mark => mark.Slot == WaymarkSlot.Four).Offset;
}
