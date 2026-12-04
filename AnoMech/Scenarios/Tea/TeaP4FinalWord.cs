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
// starts and a dark one away from it, with control locked by its hidden Ordained status, and the march is judged at the
// push's end from where everyone stood as it started. A beacon is never pushed nor judged. Nothing spares an
// invulnerable tank: the march is a rule, not damage (UNVERIFIED).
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

    public float PushEndsAt => marches.Count == 0 ? float.NaN : marches[^1].PushEndsAt;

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
        var starts = new Dictionary<TeaP4MarchRole, float>();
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
                starts[follower] = away.Length();
                member.Push(Heading(follower.Colour, away, member.Rotation), P4Geometry.MarchLength, P4Duration.MarchPush);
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
            foreach (var (follower, distance) in starts)
            {
                if (Living(follower.Seat) is not { } member) continue;
                if (follower.Colour == TeaP4Colour.Light && MathF.Max(0f, distance - P4Geometry.MarchLength) <= P4Geometry.LightFollowerTouchesWithin)
                    Retribution(follower, member, verdicts, TouchedItsLightBeacon);
                else if (follower.Colour == TeaP4Colour.Dark && distance > P4Geometry.DarkFollowerReach)
                    Retribution(follower, member, verdicts, TooFarFromItsDarkBeacon);
            }
            verdicts.Deal();
        }, file, line);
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
