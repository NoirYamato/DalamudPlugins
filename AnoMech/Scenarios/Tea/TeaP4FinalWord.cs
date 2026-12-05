using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP4Actions;

namespace AnoMech.Scenarios.Tea;

// The Final Word part's casts on Perfect Alexander, and its pieces.
public sealed partial class TeaP4PerfectAlexander
{
    public TeaP4Ordained Ordained { get; }

    public TeaP4March March { get; }

    public TeaP4OpticalSight OpticalSight { get; }

    // His bar that shows which Reprobation comes; the markers and the Reprobation are the piece's.
    public void OpticalSightBar(float at, TeaP4OpticalSightKind kind, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played && Alexander.Enemy is { } alexander && alexander.IsAlive())
                alexander.Cast(kind == TeaP4OpticalSightKind.Spread ? Actions.OpticalSightSpread : Actions.OpticalSightStack);
        }, file, line);

    // His bar that shows the statuses to come; it does nothing itself.
    public void TheFinalWord(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played && Alexander.Enemy is { } alexander && alexander.IsAlive()) alexander.Cast(Actions.FinalWord);
        }, file, line);

    // His bar that shows which order comes: it does nothing itself, and its resolve is the caller's to schedule.
    public void OrdainedMotionOrStillness(float at, TeaP4Order order, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played && Alexander.Enemy is { } alexander && alexander.IsAlive())
                alexander.Cast(order == TeaP4Order.Motion ? Actions.OrdainedMotion : Actions.OrdainedStillness);
        }, file, line);
}

public enum TeaP4Colour { Light, Dark }

public sealed record TeaP4MarchRole(PartyRole Seat, TeaP4Colour Colour, bool Beacon);
// The march the Final Word ordains: each follower is pushed 20 y at one speed, a light one toward where its beacon stands
// as the push starts and a dark one away from it, with control locked by its hidden Ordained status, shown as its
// beacon's. A light follower dies as the push brings it within a yalm of its beacon, which is always before any rim it
// would be carried past; a dark one that stood too far from its beacon as the march was ordained is struck before the
// march ends. A beacon is never pushed nor judged, and as one falls, the followers of its colour still carrying its
// statuses die at once, the statuses of its colour coming off and the other colour marching on (UNVERIFIED: both beacons
// were seen to fall together). Nothing spares an invulnerable tank: the march is a rule, not damage (UNVERIFIED).
//
// The engine eases a bot's slide out, so a bot is pushed on in short legs, each a slide eased over a longer time and
// aimed so that the leg ends where the march has the bot then, and the last ends it on its spot. The human gets one
// push, which its client slides. UNVERIFIED for the human: that the client slides it the whole 20 y over the push's 4 s
// under the hidden 3055 or 3057, whose LockControl keeps its keys from doing anything until the push ends, gives control
// back at the end with no snap back, and slides it at one speed; and that the statuses, hidden, set off no march of the
// client's own. Should the client not slide it under its status, the fallback is to take the human's own Ordained
// status off as the push starts, the bots keeping theirs.
public sealed class TeaP4March(TeaP4PerfectAlexander fight)
{
    internal const string TouchedItsLightBeacon =
        "Marched into its light beacon: a follower of the light must start more than 21 y from its beacon, since the march carries it 20 y toward it";
    internal const string TooFarFromItsDarkBeacon =
        "Was too far from its dark beacon as the march was ordained: a follower of the dark must stand within about 4 y of its beacon";
    internal const string ItsBeaconFell =
        "Its beacon fell while it carried the Final Word: a beacon's fall takes the followers of its colour with it";

    // The strat's and the lint's read of the end lingers a long frame past the push.
    private const float AFrame = 0.05f;
    // The engine's, not the fight's: a bot's leg of the push, and the time each leg's slide is eased over, long beside
    // the leg so that the bot slows by a tenth at most within it.
    private const float Leg = 0.1f;
    private const float LegEasedOver = 1f;

    private readonly List<(float OrdainedAt, float PushEndsAt)> marches = [];
    private readonly List<IReadOnlyList<TeaP4MarchRole>> watched = [];
    private readonly List<Marcher> marchers = [];

    // Every Ordain's, as it was called, on the run's clock.
    public IReadOnlyList<(float OrdainedAt, float PushEndsAt)> Marches => marches;

    // The push's end of the march going, or else of the next to come, or else of the last.
    public float PushEndsAt => marches.Count == 0
        ? float.NaN
        : marches.Where(march => Now <= march.PushEndsAt + AFrame).Select(march => march.PushEndsAt).DefaultIfEmpty(marches[^1].PushEndsAt).Min();

    public bool Marching => marches.Any(march => Now >= march.OrdainedAt && Now <= march.PushEndsAt + AFrame);

    private float Now => fight.World.Events.Elapsed;

    // UNVERIFIED: that the client shows them with a timer.
    public void DealTheFinalWord(float at, IReadOnlyList<TeaP4MarchRole> roles, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        Watch(roles);
        fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var role in roles)
                if (Living(role.Seat) is { } member) member.AddStatus(FinalWordOf(role), P4Duration.FinalWordStatusesLast);
        }, file, line);
    }

    public void Ordain(float at, IReadOnlyList<TeaP4MarchRole> roles, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var pushStartsAt = at + P4Duration.MarchStandstill;
        var pushEndsAt = pushStartsAt + P4Duration.MarchPush;
        marches.Add((at, pushEndsAt));
        Watch(roles);
        var darkStarts = new Dictionary<TeaP4MarchRole, float>();
        fight.At(at, () =>
        {
            if (!fight.Played) return;
            TakeTheFallen(roles);
            foreach (var role in roles)
            {
                if (Living(role.Seat) is not { } member || BeaconOf(roles, role) is not { } beacon) continue;
                member.RemoveStatus(FinalWordOf(role));
                var ordained = member.AddStatus(OrdainedOf(role), P4Duration.MarchStandstill + P4Duration.MarchPush, hidden: true);
                if (role.Beacon) continue;
                ordained?.ShownAsFrom(beacon);
                if (role.Colour == TeaP4Colour.Dark) darkStarts[role] = (Flat(member.Position) - Flat(beacon.Position)).Length();
            }
        }, file, line);
        fight.At(pushStartsAt, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played) return;
            TakeTheFallen(roles);
            foreach (var follower in roles.Where(role => !role.Beacon))
            {
                if (Living(follower.Seat) is not { } member || BeaconOf(roles, follower) is not { } beacon
                    || member.FindStatus(OrdainedOf(follower)) is null) continue;
                var away = Flat(member.Position) - Flat(beacon.Position);
                Push(member, Heading(follower.Colour, away, member.Rotation), pushStartsAt, pushEndsAt);
                if (follower.Colour == TeaP4Colour.Light && TouchesItsBeaconAfter(away.Length()) is { } after)
                    fight.At(pushStartsAt + after, () => Touched(follower), file, line);
            }
        }, file, line);
        var struckAt = at + P4Duration.DarkFollowerStruckAfterTheOrdain;
        fight.At(struckAt - P4Duration.DarkFollowersStatusGoesBefore, () =>
        {
            foreach (var (follower, _) in TooFar(darkStarts))
                fight.World.Party.Get(follower.Seat)?.RemoveStatus(OrdainedOf(follower));
        }, file, line);
        fight.At(struckAt, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played) return;
            var verdicts = new Verdicts();
            foreach (var (follower, _) in TooFar(darkStarts))
                if (Living(follower.Seat) is { } member && BeaconOf(roles, follower) is not null)
                    Retribution(follower, member, verdicts, TooFarFromItsDarkBeacon);
            verdicts.Deal();
        }, file, line);
        fight.At(pushEndsAt, () =>
        {
            foreach (var role in roles)
                fight.World.Party.Get(role.Seat)?.RemoveStatus(OrdainedOf(role));
        }, file, line);
    }

    // From the fight's Tick.
    public void Tick()
    {
        if (!fight.Played) return;
        foreach (var roles in watched) TakeTheFallen(roles);
        foreach (var marcher in marchers.Where(marcher => Now >= marcher.NextLegAt).ToList()) PushOn(marcher);
    }

    private void Watch(IReadOnlyList<TeaP4MarchRole> roles)
    {
        if (!watched.Contains(roles)) watched.Add(roles);
    }

    private static IEnumerable<KeyValuePair<TeaP4MarchRole, float>> TooFar(Dictionary<TeaP4MarchRole, float> darkStarts)
        => darkStarts.Where(start => start.Value > P4Geometry.DarkFollowerReach);

    // A fallen beacon's followers that still carry its colour's statuses.
    private void TakeTheFallen(IReadOnlyList<TeaP4MarchRole> roles)
    {
        var verdicts = new Verdicts();
        foreach (var beacon in roles.Where(role => role.Beacon))
        {
            if (fight.World.Party.Get(beacon.Seat) is not { } fallen || fallen.IsAlive()) continue;
            foreach (var follower in roles.Where(role => !role.Beacon && role.Colour == beacon.Colour))
            {
                if (Living(follower.Seat) is not { } member
                    || (member.FindStatus(FinalWordOf(follower)) is null && member.FindStatus(OrdainedOf(follower)) is null)) continue;
                member.RemoveStatus(FinalWordOf(follower));
                member.RemoveStatus(OrdainedOf(follower));
                marchers.RemoveAll(marcher => marcher.Member == member);
                Retribution(follower, member, verdicts, ItsBeaconFell);
            }
        }
        verdicts.Deal();
    }

    private void Touched(TeaP4MarchRole follower)
    {
        fight.Presses.CatchUp();
        if (!fight.Played || Living(follower.Seat) is not { } member || member.FindStatus(OrdainedOf(follower)) is null) return;
        var verdicts = new Verdicts();
        Retribution(follower, member, verdicts, TouchedItsLightBeacon);
        verdicts.Deal();
    }

    // How far into the push a light follower that started `distance` from its beacon comes within a yalm of it, or null
    // if it never does.
    private static float? TouchesItsBeaconAfter(float distance)
    {
        if (distance - P4Geometry.MarchLength > P4Geometry.LightFollowerTouchesWithin) return null;
        return P4Duration.MarchPush * Math.Clamp((distance - P4Geometry.LightFollowerTouchesWithin) / P4Geometry.MarchLength, 0f, 1f);
    }

    private void Push(SimCharacter member, float heading, float startsAt, float endsAt)
    {
        if (member is SimPlayer or SimNetworkPuppet)
        {
            member.Push(heading, P4Geometry.MarchLength, P4Duration.MarchPush);
            return;
        }
        var marcher = new Marcher(member, heading, Flat(member.Position), startsAt, endsAt);
        marchers.Add(marcher);
        PushOn(marcher);
    }

    // The leg from now: eased over LegEasedOver and aimed so that it is where the march has it a leg on, or the last,
    // eased over what is left of the push onto its end.
    private void PushOn(Marcher marcher)
    {
        var member = marcher.Member;
        var now = Now;
        if (!member.IsAlive() || now >= marcher.EndsAt)
        {
            marchers.Remove(marcher);
            return;
        }
        var legEndsAt = MathF.Min(now + Leg, marcher.EndsAt);
        var share = Math.Clamp((legEndsAt - marcher.StartsAt) / (marcher.EndsAt - marcher.StartsAt), 0f, 1f);
        var left = MathF.Max(0f, Vector2.Dot(marcher.From + marcher.Way * (P4Geometry.MarchLength * share) - Flat(member.Position), marcher.Way));
        var seconds = legEndsAt - now;
        if (legEndsAt >= marcher.EndsAt)
        {
            member.Push(marcher.Heading, left, seconds);
            marchers.Remove(marcher);
            return;
        }
        var eased = seconds / LegEasedOver * (2f - seconds / LegEasedOver);
        member.Push(marcher.Heading, left / eased, LegEasedOver);
        marcher.NextLegAt = legEndsAt;
    }

    private sealed class Marcher(SimCharacter member, float heading, Vector2 from, float startsAt, float endsAt)
    {
        public SimCharacter Member => member;
        public float Heading => heading;
        public Vector2 From => from;
        public Vector2 Way { get; } = new(MathF.Sin(heading), MathF.Cos(heading));
        public float StartsAt => startsAt;
        public float EndsAt => endsAt;
        public float NextLegAt { get; set; }
    }

    // Placement's convention: 0 along +z. A follower on its beacon has no way from it, and goes backward along its own
    // facing, the engine's rule for a bot (UNVERIFIED for the game).
    private static float Heading(TeaP4Colour colour, Vector2 awayFromItsBeacon, float facing)
    {
        if (awayFromItsBeacon.Length() < P4Geometry.OnItsBeaconWithin) return facing + MathF.PI;
        var way = colour == TeaP4Colour.Dark ? awayFromItsBeacon : -awayFromItsBeacon;
        return MathF.Atan2(way.X, way.Y);
    }

    private void Retribution(TeaP4MarchRole follower, SimCharacter member, Verdicts verdicts, string why)
    {
        var action = follower.Colour == TeaP4Colour.Light ? Actions.DivineRetributionLight : Actions.DivineRetributionDark;
        fight.CastFromHelper(action, member);
        verdicts.Kill(member, action.ActionId, why);
    }

    private SimCharacter? Living(PartyRole seat) => fight.World.Party.Get(seat) is { } member && member.IsAlive() ? member : null;

    // The living beacon of a role's colour, the role's own seat for a beacon.
    private SimCharacter? BeaconOf(IReadOnlyList<TeaP4MarchRole> roles, TeaP4MarchRole role)
        => roles.FirstOrDefault(beacon => beacon.Beacon && beacon.Colour == role.Colour) is { } beacon ? Living(beacon.Seat) : null;

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static ushort FinalWordOf(TeaP4MarchRole role) => (role.Colour, role.Beacon) switch
    {
        (TeaP4Colour.Light, false) => P4StatusId.ContactProhibition,
        (TeaP4Colour.Light, true) => P4StatusId.ContactRegulation,
        (TeaP4Colour.Dark, false) => P4StatusId.EscapeProhibition,
        _ => P4StatusId.EscapeDetection,
    };

    private static ushort OrdainedOf(TeaP4MarchRole role) => (role.Colour, role.Beacon) switch
    {
        (TeaP4Colour.Light, false) => P4StatusId.ContactProhibitionOrdained,
        (TeaP4Colour.Light, true) => P4StatusId.ContactRegulationOrdained,
        (TeaP4Colour.Dark, false) => P4StatusId.EscapeProhibitionOrdained,
        _ => P4StatusId.EscapeDetectionOrdained,
    };
}
