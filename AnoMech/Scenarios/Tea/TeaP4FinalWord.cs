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

// The march the Final Word ordains: each follower is pushed 20 y, a light one toward where its beacon stands as the push
// starts and a dark one away from it, with control locked by its hidden Ordained status, and the march is judged from
// where everyone stood as it started: a light follower dies as the push brings it within a yalm of its beacon, which is
// always before any rim it would be carried past, and a dark one at the push's end. A beacon is never pushed nor
// judged. Nothing spares an invulnerable tank: the march is a rule, not damage (UNVERIFIED).
//
// UNVERIFIED for the human: that the client slides it the whole 20 y over the push's 3.4 s under the hidden 3055 or
// 3057, whose LockControl keeps its keys from doing anything until the push ends, gives control back at the end with
// no snap back, and eases the slide out as the engine eases a bot's; and that the statuses, hidden, set off no march of
// the client's own. Should the client not slide it under its status, the fallback is to take the human's own Ordained
// status off as the push starts, the bots keeping theirs.
public sealed class TeaP4March(TeaP4PerfectAlexander fight)
{
    internal const string TouchedItsLightBeacon =
        "Marched into its light beacon: a follower of the light must start more than 21 y from its beacon, since the march carries it 20 y toward it";
    internal const string TooFarFromItsDarkBeacon =
        "Was too far from its dark beacon as the march began: a follower of the dark must start within 5 y of its beacon";
    internal const string ItsBeaconFell = "Its beacon had fallen as the march began, and took its followers with it";

    // The strat's and the lint's read of the end lingers a long frame past the push.
    private const float AFrame = 0.05f;

    private readonly List<(float OrdainedAt, float PushEndsAt)> marches = [];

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
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var role in roles)
                if (Living(role.Seat) is { } member) member.AddStatus(FinalWordOf(role), P4Duration.FinalWordStatusesLast);
        }, file, line);

    public void Ordain(float at, IReadOnlyList<TeaP4MarchRole> roles, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var pushStartsAt = at + P4Duration.MarchStandstill;
        var pushEndsAt = pushStartsAt + P4Duration.MarchPush;
        marches.Add((at, pushEndsAt));
        var darkStarts = new Dictionary<TeaP4MarchRole, float>();
        fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var role in roles)
            {
                if (Living(role.Seat) is not { } member) continue;
                member.RemoveStatus(FinalWordOf(role));
                member.AddStatus(OrdainedOf(role), P4Duration.MarchStandstill + P4Duration.MarchPush, hidden: true);
            }
        }, file, line);
        fight.At(pushStartsAt, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played) return;
            var verdicts = new Verdicts();
            foreach (var follower in roles.Where(role => !role.Beacon))
            {
                if (Living(follower.Seat) is not { } member) continue;
                if (roles.FirstOrDefault(role => role.Beacon && role.Colour == follower.Colour) is not { } beaconRole
                    || Living(beaconRole.Seat) is not { } beacon)
                {
                    Retribution(follower, member, verdicts, ItsBeaconFell);
                    continue;
                }
                var away = Flat(member.Position) - Flat(beacon.Position);
                member.Push(Heading(follower.Colour, away, member.Rotation), P4Geometry.MarchLength, P4Duration.MarchPush);
                if (follower.Colour == TeaP4Colour.Dark) darkStarts[follower] = away.Length();
                else if (TouchesItsBeaconAfter(away.Length()) is { } after) fight.At(pushStartsAt + after, () => Touched(follower), file, line);
            }
            verdicts.Deal();
        }, file, line);
        fight.At(pushEndsAt, () =>
        {
            foreach (var role in roles)
                fight.World.Party.Get(role.Seat)?.RemoveStatus(OrdainedOf(role));
            fight.Presses.CatchUp();
            if (!fight.Played) return;
            var verdicts = new Verdicts();
            foreach (var (follower, distance) in darkStarts)
                if (distance > P4Geometry.DarkFollowerReach && Living(follower.Seat) is { } member)
                    Retribution(follower, member, verdicts, TooFarFromItsDarkBeacon);
            verdicts.Deal();
        }, file, line);
    }

    private void Touched(TeaP4MarchRole follower)
    {
        fight.Presses.CatchUp();
        if (!fight.Played || Living(follower.Seat) is not { } member) return;
        var verdicts = new Verdicts();
        Retribution(follower, member, verdicts, TouchedItsLightBeacon);
        verdicts.Deal();
    }

    // How far into the push a light follower that started `distance` from its beacon comes within a yalm of it, on the
    // eased slide, or null if it never does.
    private static float? TouchesItsBeaconAfter(float distance)
    {
        if (distance - P4Geometry.MarchLength > P4Geometry.LightFollowerTouchesWithin) return null;
        var way = Math.Clamp((distance - P4Geometry.LightFollowerTouchesWithin) / P4Geometry.MarchLength, 0f, 1f);
        return P4Duration.MarchPush * (1f - MathF.Sqrt(1f - way));
    }

    // Placement's convention: 0 along +z. A follower on its beacon has no way from it, and goes backward along its own
    // facing, the engine's rule for a bot (UNVERIFIED for the game).
    private static float Heading(TeaP4Colour colour, Vector2 awayFromItsBeacon, float facing)
    {
        if (awayFromItsBeacon.Length() < P4Geometry.OnItsBeaconWithin) return facing + MathF.PI;
        var way = colour == TeaP4Colour.Dark ? awayFromItsBeacon : -awayFromItsBeacon;
        return MathF.Atan2(way.X, way.Y);
    }

    // UNVERIFIED: which of the two rows is which colour's.
    private void Retribution(TeaP4MarchRole follower, SimCharacter member, Verdicts verdicts, string why)
    {
        var action = follower.Colour == TeaP4Colour.Light ? Actions.DivineRetributionLight : Actions.DivineRetributionDark;
        fight.CastFromHelper(action, member);
        verdicts.Kill(member, action.ActionId, why);
    }

    private SimCharacter? Living(PartyRole seat) => fight.World.Party.Get(seat) is { } member && member.IsAlive() ? member : null;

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
