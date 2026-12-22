using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Umad;

// What the whole phases' strats share: every bot walks to where its strat wants its seat, looked up again each tick.
internal static class UmadBots
{
    private const float SprintsFrom = 12f;

    public static void Place(SimWorld world, Func<PartyRole, Vector2> want)
    {
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            member.StopMoving();
            member.SetPosition(new Placement(Lift(want(seat)), 0f).Face(Vector3.Zero));
        }
    }

    public static void Drive(SimWorld world, Func<PartyRole, SimCharacter, Vector2> want)
    {
        foreach (var seat in PerRole.All)
            if (world.Party.Get(seat) is { } member && member.IsAlive() && world.Party.IsBotDriven(member)) Go(member, want(seat, member));
    }

    // A step of its own for each seat, so that a stack isn't one body.
    public static Vector2 Shoulder(PartyRole seat)
        => new Vector2(MathF.Sin((int)seat * MathF.PI / 4f), MathF.Cos((int)seat * MathF.PI / 4f)) * 0.35f;

    public static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    public static Vector3 Lift(Vector2 v) => new(v.X, 0f, v.Y);

    private static void Go(SimCharacter member, Vector2 spot)
    {
        var from = Flat(member.Position);
        var heading = member.MoveDestination is { } dest ? Flat(dest) : from;
        if (Vector2.Distance(heading, spot) < 0.2f || Vector2.Distance(from, spot) < 0.15f) return;
        var sprints = Vector2.Distance(from, spot) > SprintsFrom;
        if (sprints && member is ISimPartyMember partyMember) partyMember.UseAction(Core.UserActions.JobActions.Sprint);
        member.MoveTo(Lift(spot), sprints ? AiManager.SprintSpeed : AiManager.RunSpeed);
    }
}
