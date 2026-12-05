using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP4Actions;

namespace AnoMech.Scenarios.Tea;

// Fate Calibration beta's eight roles: the two beacons, the two pairs (House Arrest on the shorts, Restraining Order on
// the longs), the light Shared Sentence and the dark one with nothing.
public enum TeaP4BetaRole { LightBeacon, LightLong, LightShort, LightSharedSentence, DarkBeacon, DarkLong, DarkShort, DarkNothing }

public static class TeaP4BetaRoles
{
    public static bool IsLight(this TeaP4BetaRole role)
        => role is TeaP4BetaRole.LightBeacon or TeaP4BetaRole.LightLong or TeaP4BetaRole.LightShort or TeaP4BetaRole.LightSharedSentence;

    public static IEnumerable<PartyRole> SeatsOf(this IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles, params TeaP4BetaRole[] which)
        => roles.Where(pair => which.Contains(pair.Value)).Select(pair => pair.Key);
}

// Each player's projection in a Fate Calibration: it shows the role dealt to its player and decides nothing. Spawned
// hidden SpawnedAheadOfItsShow before its tether, it is stood on its player, tethered from it and shown, and stays
// there: the fight's projections walk while the shows are cast at them, which is not played. The dealt order's slots:
// 0-2 nothing, 3-5 Aggravated Assault, 6 the defamation, 7 Shared Sentence. A seat dead by the spawn has no projection,
// one dead by the tethers has its projection taken away (UNVERIFIED), and one whose spawn failed or has not arrived by
// then takes no tether. They leave as the fight drops them, alpha's Shared Sentence's first, then the Assaults', then
// the rest, beta's in the groups the part names, each group's tethers first, with no fade-out. UNVERIFIED: how the show
// looks (the fight's are drawn with no warp-in), and which projections show alpha's second order: here those that
// showed neither an Assault nor the Shared Sentence, as the fight showed it with nobody dead (the sources say "three
// projections" and "the remaining projections").
public sealed class TeaP4Projections(TeaP4PerfectAlexander fight)
{
    private const int Nothings = 3, AssaultsFrom = 3, Assaults = 3, Defamation = 6, SharedSentence = 7, Dealt = 8;

    private readonly Dictionary<PartyRole, SimEnemy> projections = [];
    private readonly Dictionary<PartyRole, SimTether> tethers = [];
    private readonly List<(PartyRole Dark, PartyRole Light, SimTether Tether)> futures = [];
    private readonly Dictionary<PartyRole, float> leavesAt = [];
    private IReadOnlyList<PartyRole> dealt = [];

    public void Project(float tethersAt, float showAt, IReadOnlyList<PartyRole> order, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        dealt = order;
        fight.At(tethersAt - P4Duration.SpawnedAheadOfItsShow, () =>
        {
            if (!fight.Played) return;
            foreach (var seat in order)
                if (Living(seat) is { } member && fight.World.SpawnEnemy(Config(member)) is { } projection)
                    projections[seat] = projection;
        }, file, line);
        fight.At(tethersAt, () =>
        {
            if (!fight.Played) return;
            foreach (var seat in order)
            {
                if (!projections.TryGetValue(seat, out var projection)) continue;
                if (projection.PacketSpawnFailed || projection.PacketSpawnPending || Living(seat) is not { } member)
                {
                    projection.Despawn();
                    projections.Remove(seat);
                    continue;
                }
                projection.SetPosition(member.Placement());
                tethers[seat] = fight.World.Tether(member, projection, P4TetherId.Projection);
            }
        }, file, line);
        fight.At(showAt, () =>
        {
            if (!fight.Played) return;
            foreach (var (seat, projection) in projections)
            {
                if (Living(seat) is { } member) projection.SetPosition(member.Placement());
                projection.PlayActionTimeline(ActionTimelineId.WarpEnd);
            }
        }, file, line);
    }

    public SimEnemy? ProjectionOf(PartyRole seat) => projections.GetValueOrDefault(seat);

    public void ShowTheFirstOrder(float at, TeaP4Order order, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => ShowAt(at, Enumerable.Range(0, Dealt), order == TeaP4Order.Motion ? P4ActionId.ShownFirstMotion : P4ActionId.ShownFirstStillness, file, line);

    public void ShowTheDefamation(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Played && Slot(Defamation) is { } projection)
                fight.CastFromHelper(P4ActionId.ShownDefamation, at: projection.Placement());
        }, file, line);

    public void ShowTheSharedSentence(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => ShowAt(at, [SharedSentence], P4ActionId.ShownSharedSentence, file, line);

    public void ShowTheAggravatedAssaults(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => ShowAt(at, Enumerable.Range(AssaultsFrom, Assaults), P4ActionId.ShownAssault, file, line);

    public void ShowTheSecondOrder(float at, TeaP4Order order, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => ShowAt(at, TheRest, order == TeaP4Order.Motion ? P4ActionId.ShownSecondMotion : P4ActionId.ShownSecondStillness, file, line);

    public void TheSharedSentenceLeaves(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => LeaveAt(at, [SharedSentence], file, line);

    public void TheAssaultsLeave(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => LeaveAt(at, Enumerable.Range(AssaultsFrom, Assaults), file, line);

    // The nothings and the defamation.
    public void TheRestLeave(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => LeaveAt(at, TheRest, file, line);

    private static IEnumerable<int> TheRest => Enumerable.Range(0, Nothings).Append(Defamation);

    // -- Beta's --

    // The futures between projections, each from the dark one: House Arrest between the shorts', Restraining Order
    // between the longs'.
    public void TetherFutures(float at, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            Future(roles, TeaP4BetaRole.DarkShort, TeaP4BetaRole.LightShort, P4TetherId.HouseArrest);
            Future(roles, TeaP4BetaRole.DarkLong, TeaP4BetaRole.LightLong, P4TetherId.RestrainingOrder);
        }, file, line);

    // Each projection's colour, until it leaves. UNVERIFIED: that the fight shows it by this status at all; it was never
    // seen sent, and may come with the spawn.
    public void Colour(float at, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var (seat, role) in roles)
                if (ProjectionOf(seat) is { } projection)
                    projection.AddStatusParam(P4StatusId.ProjectionColour, role.IsLight() ? P4StatusId.ProjectionLight : P4StatusId.ProjectionDark,
                        leavesAt.TryGetValue(seat, out var leaves) ? MathF.Max(leaves - fight.World.Events.Elapsed, 0f) : 0f);
        }, file, line);

    public void ShowDarkResolve(float at, TeaP4BetaRole role, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => ShowOn(at, roles.SeatsOf(role), P4ActionId.ShownDarkResolve, file, line);

    // The light long's and the light short's together.
    public void ShowLightResolve(float at, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => ShowOn(at, roles.SeatsOf(TeaP4BetaRole.LightLong, TeaP4BetaRole.LightShort), P4ActionId.ShownLightResolve, file, line);

    public void ShowSharedSentence(float at, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => ShowOn(at, roles.SeatsOf(TeaP4BetaRole.LightSharedSentence), P4ActionId.ShownSharedSentence, file, line);

    // On the two beacons' alone, either kind.
    public void ShowReprobation(float at, TeaP4OpticalSightKind kind, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => ShowOn(at, roles.SeatsOf(TeaP4BetaRole.LightBeacon, TeaP4BetaRole.DarkBeacon),
            kind == TeaP4OpticalSightKind.Spread ? P4ActionId.ShownIndividualReprobation : P4ActionId.ShownCollectiveReprobation, file, line);

    // Those of the roles named.
    public void Leave(float at, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles, IReadOnlyList<TeaP4BetaRole> which,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var seats = roles.SeatsOf([.. which]).ToList();
        foreach (var seat in seats) leavesAt[seat] = at;
        LeaveAt(at, () => seats, file, line);
    }

    private void Future(IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles, TeaP4BetaRole dark, TeaP4BetaRole light, ushort tetherId)
    {
        foreach (var darkSeat in roles.SeatsOf(dark))
        foreach (var lightSeat in roles.SeatsOf(light))
            if (ProjectionOf(darkSeat) is { } from && ProjectionOf(lightSeat) is { } to)
                futures.Add((darkSeat, lightSeat, fight.World.Tether(from, to, tetherId)));
    }

    private void ShowOn(float at, IEnumerable<PartyRole> seats, uint actionId, string file, int line)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var projection in seats.Select(ProjectionOf).OfType<SimEnemy>())
                fight.CastFromHelper(actionId, projection, projection.Placement());
        }, file, line);

    private void LeaveAt(float at, IEnumerable<int> slots, string file, int line)
        => LeaveAt(at, () => slots.Where(slot => slot < dealt.Count).Select(slot => dealt[slot]), file, line);

    // The tethers go first, then the projections.
    private void LeaveAt(float at, Func<IEnumerable<PartyRole>> leaving, string file, int line)
        => fight.At(at, () =>
        {
            var seats = leaving().ToList();
            foreach (var seat in seats)
                if (tethers.Remove(seat, out var tether)) tether.Despawn();
            foreach (var future in futures.Where(future => seats.Contains(future.Dark) || seats.Contains(future.Light)).ToList())
            {
                future.Tether.Despawn();
                futures.Remove(future);
            }
            foreach (var seat in seats)
                if (projections.Remove(seat, out var projection)) projection.Despawn();
        }, file, line);

    private void ShowAt(float at, IEnumerable<int> slots, uint actionId, string file, int line)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var projection in slots.Select(Slot).OfType<SimEnemy>()) fight.CastFromHelper(actionId, projection, projection.Placement());
        }, file, line);

    private SimEnemy? Slot(int slot) => slot < dealt.Count ? ProjectionOf(dealt[slot]) : null;

    private SimCharacter? Living(PartyRole seat) => fight.World.Party.Get(seat) is { } member && member.IsAlive() ? member : null;

    private static EnemySpawnConfig Config(SimCharacter member) => new(
        BNpcBaseId: P4ActorId.Projection,
        Level: TeaConstants.Level,
        EnemyList: EnemyListMode.Never,
        Visibility: SpawnVisibility.HiddenUntilShown,
        Placement: member.Placement(),
        IsHostile: false,
        Appearance: P4Appearance.Projection);
}

// Fate Calibration's clones of him, past the rim, each turned to the middle: the westernmost tells the first order and
// casts it, the safe one tells the second and casts it, and each of the other three shows a cross and fires it later,
// west to east. They warp out before the Calibration goes out and in again just after it, and out after the crosses,
// staying hidden for the next Calibration. A clone whose spawn failed is left out of every cast. UNVERIFIED on other
// layouts than the one seen: the order they fire in, which no source gives.
public sealed class TeaP4Clones(TeaP4PerfectAlexander fight)
{
    private readonly Dictionary<float, SimEnemy> clones = [];
    private readonly Dictionary<float, float> firesAt = [];

    // Each firing clone's cross drawn from its show until it fires, from a helper on the clone with a borrowed row's omen
    // (P4ActionId.CrossOmen), timed by FireTheirCrosses as the part's lines are added. Off, only the clones' facing tells
    // where the crosses fall.
    internal bool CrossOmens { get; set; } = true;

    // Shown at `at`.
    public void Spawn(float at, IReadOnlyList<float> bearings, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        fight.At(at - P4Duration.SpawnedAheadOfItsShow, () =>
        {
            if (!fight.Played) return;
            foreach (var bearing in bearings)
                if (fight.World.SpawnEnemy(Config(bearing)) is { } clone) clones[bearing] = clone;
        }, file, line);
        fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var bearing in bearings)
                On(bearing)?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        }, file, line);
    }

    public SimEnemy? On(float bearing)
        => clones.TryGetValue(bearing, out var clone) && clone is { PacketSpawnFailed: false, PacketSpawnPending: false } ? clone : null;

    // Every clone but the safe one, west to east.
    public static IReadOnlyList<float> FiringOrder(float safeClone)
        => P4Geometry.AlphaCloneBearings.Where(bearing => bearing != safeClone)
               .OrderBy(bearing => MathF.Sin(float.DegreesToRadians(bearing))).ToList();

    public void TellTheFirstOrder(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Played) On(P4Geometry.FirstOrdersClone)?.Cast(Actions.CloneFirstTell);
        }, file, line);

    public void TheSafeOneTells(float at, float safeClone, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Played) On(safeClone)?.Cast(Actions.SafeCloneTell);
        }, file, line);

    public void ShowTheirCrosses(float first, float second, float third, float safeClone, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        var order = FiringOrder(safeClone);
        float[] shows = [first, second, third];
        for (var nth = 0; nth < order.Count; nth++)
        {
            var bearing = order[nth];
            fight.At(shows[nth], () =>
            {
                if (!fight.Played || On(bearing) is not { } clone) return;
                clone.Cast(Actions.ShownCross);
                if (!CrossOmens || !firesAt.TryGetValue(bearing, out var fires)) return;
                var bar = fires - fight.World.Events.Elapsed - CastSpec.ActionEffectOffset;
                if (bar > 0f) clone.CastFromHelper(Actions.CrossOmen with { Cast = new() { CastSecondsOverride = bar } });
            }, file, line);
        }
    }

    public void FireTheirCrosses(float first, float second, float third, float safeClone, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        var order = FiringOrder(safeClone);
        float[] fires = [first, second, third];
        for (var nth = 0; nth < order.Count; nth++)
        {
            var bearing = order[nth];
            firesAt[bearing] = fires[nth];
            fight.At(fires[nth], () =>
            {
                fight.Presses.CatchUp();
                if (fight.Played) On(bearing)?.Cast(Actions.Sacrament);
            }, file, line);
        }
    }

    // Its timeline hides each one, which stays where it stood.
    public void WarpOut(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => PlayOnEach(at, ActionTimelineId.WarpStart, file, line);

    public void WarpIn(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => PlayOnEach(at, ActionTimelineId.WarpEnd, file, line);

    private void PlayOnEach(float at, ushort timeline, string file, int line)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var bearing in clones.Keys) On(bearing)?.PlayActionTimeline(timeline);
        }, file, line);

    private static EnemySpawnConfig Config(float bearing) => new(
        BNpcBaseId: P4ActorId.PerfectAlexanderBase,
        NameId: P4ActorId.PerfectAlexanderName,
        Level: TeaConstants.Level,
        EnemyList: EnemyListMode.Never,
        Visibility: SpawnVisibility.HiddenUntilShown,
        Placement: new Placement(TeaConstants.Geometry.OnCompass(bearing, P4Geometry.CloneRadius), 0f).Face(Vector3.Zero));
}
