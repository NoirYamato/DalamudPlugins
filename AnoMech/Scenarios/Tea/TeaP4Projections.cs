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

    // A projection leaves by dying, its body fading after (UNVERIFIED how long it stays).
    private const float ALeavingProjectionsBodyFadesAfter = 1.0f;

    private readonly Dictionary<PartyRole, SimEnemy> projections = [];
    private readonly Dictionary<PartyRole, SimTether> tethers = [];
    private readonly List<(PartyRole Dark, PartyRole Light, SimTether Tether)> futures = [];
    private readonly Dictionary<PartyRole, float> leavesAt = [];
    private IReadOnlyList<PartyRole> dealt = [];

    public void Project(float tethersAt, float showAt, IReadOnlyList<PartyRole> order, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        fight.At(tethersAt - P4Duration.SpawnedAheadOfItsShow, () =>
        {
            dealt = order;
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

    // Every projection walks to its spot: the dealt slot's of `spots`, through `deal`, which gives each slot its spot's
    // index, so no two share one.
    public void Walk(float at, IReadOnlyList<Vector2> spots, IReadOnlyList<int> deal, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => WalkEach(at, seat => dealt.ToList().IndexOf(seat) is var slot and >= 0 && slot < deal.Count ? spots[deal[slot]] : null, file, line);

    // Beta's projections walk to where their futures play out, the role spots mirrored with `mirror`.
    public void WalkToTheirFutures(float at, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles, float mirror,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => WalkEach(at, seat => roles.TryGetValue(seat, out var role) ? Mirrored(P4Geometry.BetaRoleSpot(role), mirror) : null, file, line);

    // The futures' walk: the light ones but the beacon to the light beacon's projection, the dark ones but the beacon
    // straight away from the dark beacon's, out to the edge. Each stops as its show comes.
    public void WalkTheFutures(float at, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles, float mirror,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var lightBeacon = Mirrored(P4Geometry.BetaRoleSpot(TeaP4BetaRole.LightBeacon), mirror);
        var darkBeacon = Mirrored(P4Geometry.BetaRoleSpot(TeaP4BetaRole.DarkBeacon), mirror);
        WalkEach(at, seat =>
        {
            if (!roles.TryGetValue(seat, out var role) || role is TeaP4BetaRole.LightBeacon or TeaP4BetaRole.DarkBeacon
                || ProjectionOf(seat) is not { } projection) return null;
            if (role.IsLight()) return lightBeacon;
            var from = new Vector2(projection.Position.X, projection.Position.Z);
            var away = Vector2.Normalize(from - darkBeacon);
            // Where the ray from `from` along `away` leaves the circle of the walk's edge.
            var b = Vector2.Dot(from, away);
            var c = from.LengthSquared() - P4Geometry.BetaFuturesWalkOutTo * P4Geometry.BetaFuturesWalkOutTo;
            return from + away * (-b + MathF.Sqrt(MathF.Max(b * b - c, 0f)));
        }, file, line);
    }

    // The beacons' projections a few steps in toward the middle.
    public void TheBeaconsStepIn(float at, IReadOnlyDictionary<PartyRole, TeaP4BetaRole> roles, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => WalkEach(at, seat =>
        {
            if (!roles.TryGetValue(seat, out var role) || role is not (TeaP4BetaRole.LightBeacon or TeaP4BetaRole.DarkBeacon)
                || ProjectionOf(seat) is not { } projection) return null;
            var from = new Vector2(projection.Position.X, projection.Position.Z);
            return from.Length() <= P4Geometry.BetaBeaconsStepIn ? Vector2.Zero : from - Vector2.Normalize(from) * P4Geometry.BetaBeaconsStepIn;
        }, file, line);

    private static Vector2 Mirrored(Vector2 spot, float mirror) => spot with { X = spot.X * mirror };

    private void WalkEach(float at, Func<PartyRole, Vector2?> spotOf, string file, int line)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var (seat, projection) in projections)
            {
                if (spotOf(seat) is not { } spot) continue;
                var to = new Vector3(spot.X, projection.Position.Y, spot.Y);
                projection.MoveTo(to, P4Geometry.ProjectionsWalk, finalRotation: MathF.Atan2(-spot.X, -spot.Y));
            }
        }, file, line);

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
            kind == TeaP4OpticalSightKind.Spread ? P4ActionId.ShownIndividualReprobation : P4ActionId.ShownCollectiveReprobation, file, line,
            stops: false);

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

    // A future's show stops its projection where it stands; the Reprobations' do not.
    private void ShowOn(float at, IEnumerable<PartyRole> seats, uint actionId, string file, int line, bool stops = true)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var projection in seats.Select(ProjectionOf).OfType<SimEnemy>())
            {
                if (stops) projection.StopMoving();
                fight.CastFromHelper(actionId, projection, projection.Placement());
            }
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
                if (projections.Remove(seat, out var projection)) projection.Defeat(ALeavingProjectionsBodyFadesAfter);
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
        Appearance: member.Appearance ?? P4Appearance.Projection);
}

// Fate Calibration's clones of him, past the rim, each turned to the middle: the end clone beside the safe one
// tells the first order and casts it (P4Geometry.FirstOrdersClone), the safe one tells the second and casts it, and
// each of the other three shows a cross and fires it later, west to east. They warp out before the Calibration goes
// out and in again just after it, and out after the crosses, staying hidden for the next Calibration. A clone whose
// spawn failed is left out of every cast.
public sealed class TeaP4Clones(TeaP4PerfectAlexander fight)
{
    private readonly Dictionary<float, SimEnemy> clones = [];
    private readonly Dictionary<float, float> firesAt = [];

    // Each firing clone's cross drawn from its show until it fires, from a helper on the clone with a borrowed row's omen
    // (P4ActionId.CrossOmen), timed by FireTheirCrosses as the part's lines are added. Off, only the clones' facing tells
    // where the crosses fall.
    internal bool CrossOmens { get; set; }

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

    public void TellTheFirstOrder(float at, float safeClone, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Played) On(P4Geometry.FirstOrdersClone(safeClone))?.Cast(Actions.CloneFirstTell);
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

    // -- Beta's --

    public const string TwoJJumpsOnOne = "Took two J Jumps: each clone leaps onto the player farthest from it, and a second landing kills";
    public const string CaughtInAJJump = "Stood within 10 y of another player's J Jump landing";
    public const string JJumpOnAVulnerable = "Took a J Jump while carrying Physical Vulnerability Up: a landing kills whoever already carries it";

    // A later start's: beta's clones stand hidden where alpha left them.
    public void SpawnHidden(IReadOnlyList<float> bearings)
    {
        foreach (var bearing in bearings)
            if (fight.World.SpawnEnemy(Config(bearing)) is { } clone) clones[bearing] = clone;
    }

    // Each jumper leaps across the middle and stands there; the north clone stays.
    public void ShowJJumps(float at, float northClone, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var bearing in Jumpers(northClone))
                if (On(bearing) is { } clone)
                {
                    var landing = TeaConstants.Geometry.OnCompass(bearing + 180f, P4Geometry.ShownJJumpLandsOut);
                    clone.Cast(Actions.ShownJJump, landing);
                    clone.SetPosition(new Placement(landing, clone.Rotation));
                }
        }, file, line);

    public void ShowOpticalSight(float at, float northClone, TeaP4OpticalSightKind kind, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => CastOn(at, northClone, kind == TeaP4OpticalSightKind.Spread ? Actions.ShownOpticalSightSpread : Actions.ShownOpticalSightStack, file, line);

    // From where the jumper stands.
    public void ShowRadiantSacrament(float at, float jumper, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOn(at, jumper, Actions.ShownRadiantSacrament, file, line);

    public void ReturnToTheirBearings(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var (bearing, clone) in clones) clone.SetPosition(Config(bearing).Placement);
        }, file, line);

    // Each jumper reads the living player farthest from it, the earlier seat on a tie, is turned to it a little ahead,
    // leaps onto where it stands as the jump goes out, or onto the farthest living one if it has died, and stays there.
    // A player two or three land on dies, so does everyone else within a landing's 10 y, and so does one a single landing
    // falls on that already carries Physical Vulnerability Up; a tank under its invulnerability is spared all three
    // (UNVERIFIED, TEA's rule for a hit nobody was seen to take so), and one caught in another's landing is thrown
    // P4Rules.JJumpKnockback straight away from it, a human short of its own anti-knockback and no bot (TeaParty.Thrown),
    // the rim deciding. Decided as the jumps land, the deaths shown P4Duration.JJumpDeathShowsAfter later; whoever a
    // landing hits shows the jump's own Physical Vulnerability Up. The player a single landing falls on lives unless it
    // already carries that vulnerability. UNVERIFIED: that anyone without Solidarity's vulnerability dies within the
    // 10 y, and that a carrier of it dies of a single landing.
    public void JJumps(float at, float northClone, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var jumpers = Jumpers(northClone);
        var picks = new Dictionary<float, SimCharacter>();
        fight.At(at - P4Duration.CloneTurnsAheadOfAJJump, () =>
        {
            if (!fight.Played) return;
            foreach (var bearing in jumpers)
                if (On(bearing) is { } clone && Farthest(clone) is { } target) clone.Face(target);
        }, file, line);
        fight.At(at - P4Duration.JJumpTargetReadBefore, () =>
        {
            if (!fight.Played) return;
            foreach (var bearing in jumpers)
                if (On(bearing) is { } clone && Farthest(clone) is { } target) picks[bearing] = target;
        }, file, line);
        fight.At(at, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played) return;
            var landings = new List<(SimCharacter On, Vector3 Spot)>();
            foreach (var bearing in jumpers)
            {
                if (On(bearing) is not { } clone) continue;
                if ((picks.TryGetValue(bearing, out var picked) && picked.IsAlive() ? picked : Farthest(clone)) is not { } target) continue;
                var spot = target.Position;
                clone.Face(spot);
                clone.Cast(Actions.JJump, spot);
                clone.SetPosition(new Placement(spot, clone.Rotation));
                landings.Add((target, spot));
            }
            var verdicts = new Verdicts();
            var hit = new List<SimCharacter>();
            var thrown = new List<(SimCharacter Member, Vector3 From, float Distance)>();
            foreach (var member in fight.World.Party.ActiveMembers().ToList())
            {
                var near = landings.Where(landing => TeaParty.Apart(member.Position, landing.Spot) <= P4Geometry.JJumpReach).ToList();
                if (near.Count == 0) continue;
                hit.Add(member);
                var anothers = near.Where(landing => !ReferenceEquals(landing.On, member))
                    .OrderBy(landing => TeaParty.Apart(member.Position, landing.Spot)).Select(landing => (Vector3?)landing.Spot).FirstOrDefault();
                if (TeaParty.Invulnerable(member))
                {
                    if (anothers is { } from && TeaParty.Thrown(fight.World.Party, fight.Presses, member, P4Rules.JJumpKnockback) is { } distance)
                        thrown.Add((member, from, distance));
                    continue;
                }
                var why = landings.Count(landing => ReferenceEquals(landing.On, member)) >= 2 ? TwoJJumpsOnOne
                    : anothers is not null ? CaughtInAJJump
                    : member.HasStatus(TeaPlaintIds.PhysicalVulnerabilityUp) ? JJumpOnAVulnerable : null;
                if (why is not null) verdicts.Kill(member, P4ActionId.JJump, why);
            }
            foreach (var member in hit) member.AddStatus(TeaPlaintIds.PhysicalVulnerabilityUp, P4Duration.JJumpVulnerability);
            foreach (var (member, from, distance) in thrown) member.Push(from, distance, distance / P4Rules.JJumpKnockbackSpeed);
            fight.World.Events.Add(P4Duration.JJumpDeathShowsAfter, verdicts.Deal, file, line);
        }, file, line);
    }

    public void OpticalSightVisual(float at, float northClone, TeaP4OpticalSightKind kind, [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => CastOn(at, northClone, kind == TeaP4OpticalSightKind.Spread ? Actions.BetaOpticalSightSpread : Actions.BetaOpticalSightStack, file, line);

    // On itself where it stands; its donut kills everyone past its safe centre.
    public void RadiantSacrament(float at, float jumper, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            fight.Presses.CatchUp();
            if (fight.Played) On(jumper)?.Cast(Actions.RadiantSacrament);
        }, file, line);

    public Vector3? LandedAt(float bearing) => On(bearing)?.Position;

    private SimCharacter? Farthest(SimEnemy clone) => fight.World.Party.Find.Farest(clone.Position);

    // The three that leap in beta, west to east: every clone but the north one.
    public static IReadOnlyList<float> Jumpers(float northClone)
        => P4Geometry.AlphaCloneBearings.Where(bearing => bearing != northClone).ToList();

    private void CastOn(float at, float bearing, EnemyAction action, string file, int line)
        => fight.At(at, () =>
        {
            if (fight.Played) On(bearing)?.Cast(action);
        }, file, line);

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
