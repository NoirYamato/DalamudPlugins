using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr;

// LPDU's Brightwings, for P1's intermission and the rewind: the party stacks by Grinnaux, out of Charibert's reach, and
// steps in by pairs, healers, melee, ranged and tanks, group one on the east side of him and group two on the west. Both
// of a pair drop their puddles on one spot: east, west, east, and the last pair west again, or, with nobody left to come
// in after them, where they stand. A human may take either side of Charibert: the partner steps in between the two and on
// to the free one. One per run.
public sealed class DsrBrightwingsLpdu(SimWorld world, PhaseMoves moves)
{
    public static readonly Vector2 Waits = new(-11f, -1.1f);
    public static readonly Vector2 EastBait = new(-9.2f, 6.9f);
    public static readonly Vector2 WestBait = new(-12.8f, 6.9f);

    public static readonly IReadOnlyList<(PartyRole East, PartyRole West)> Pairs =
    [
        (PartyRole.RegenHealer, PartyRole.ShieldHealer),
        (PartyRole.MeleeDpsA, PartyRole.MeleeDpsB),
        (PartyRole.PhysRangedDps, PartyRole.CasterDps),
        (PartyRole.MainTank, PartyRole.OffTank),
    ];

    public static readonly Vector2 BetweenTheBaits = new(-11f, 7.3f);

    private static readonly Vector2 EastDrop = new(-4.4f, 0.1f);
    private static readonly Vector2 WestDrop = new(-17f, 2.8f);
    public static readonly IReadOnlyList<Vector2> Drops = [EastDrop, WestDrop, EastDrop, WestDrop];

    private const float InTheCircle = 2.2f;
    // The shackles slow the walk in.
    private const float StepsInBefore = 1.8f;
    private const float LooksEvery = 0.1f;
    private const float LooksUntil = 0.15f;
    private const float StepsOutAfter = 0.2f;
    private const float BackAfterTheDrop = 0.2f;
    private const float ASideTaken = 1f;
    private const float ASideTakenBesideHim = 0.5f;
    private const float BesideHim = 1f;
    private const float InReachOfCharibert = 5f;

    public bool GroupOneGoesWest { get; init; }
    public bool TheLastPairStays { get; init; }

    // Whether the pair stepping in stands with its sides changed over; null while its human has taken neither.
    private bool? changedOver;

    public void Play(float at)
    {
        moves.Move(at + InTheCircle, () => AiMove.BySeat(_ => Waits), jitter: 0.25f);
        for (var cut = 0; cut < Pairs.Count; cut++)
        {
            var pair = GroupOneGoesWest ? (East: Pairs[cut].West, West: Pairs[cut].East) : Pairs[cut];
            var stays = TheLastPairStays && cut == Pairs.Count - 1;
            var drop = stays ? BetweenTheBaits : Drops[cut];
            var cutAt = at + DsrBrightwings.CutsAt[cut];
            moves.Move(cutAt - StepsInBefore, () => StepsIn(pair), jitter: 0.15f);
            for (var before = StepsInBefore - LooksEvery; before >= LooksUntil; before -= LooksEvery)
                moves.Move(cutAt - before, () => FollowsItsHuman(pair), jitter: 0f);
            moves.Move(cutAt + StepsOutAfter, () => Two(pair, drop, drop), jitter: 0.3f);
            if (stays) continue;
            moves.Move(cutAt + DsrBrightwings.SkyblindShowsAfterACut + DsrBrightwings.SkyblindLasts + BackAfterTheDrop,
                () => Two(pair, Waits, Waits), jitter: 0.25f);
        }
    }

    private IAiMove StepsIn((PartyRole East, PartyRole West) pair)
    {
        changedOver = ChangedOver(pair);
        return changedOver switch
        {
            null => Two(pair, BetweenTheBaits, BetweenTheBaits),
            true => Two(pair, WestBait, EastBait),
            false => Two(pair, EastBait, WestBait),
        };
    }

    private IAiMove FollowsItsHuman((PartyRole East, PartyRole West) pair)
        => ChangedOver(pair) is { } now && now != changedOver ? StepsIn(pair) : AiMove.BySeat(_ => null);

    private bool? ChangedOver((PartyRole East, PartyRole West) pair)
    {
        if (SideOf(pair.East) is { } easts) return easts < 0f;
        if (SideOf(pair.West) is { } wests) return wests > 0f;
        return IsAHuman(pair.East) || IsAHuman(pair.West) ? null : false;
    }

    private bool IsAHuman(PartyRole role) => world.Party.Get(role) is { } member && !world.Party.IsBotDriven(member);

    // Which side of Charibert a human steps in on: east above zero, west below. Null while it could still be either.
    private float? SideOf(PartyRole role)
    {
        if (!IsAHuman(role) || world.Party.Get(role) is not { } member) return null;
        var charibert = DsrBrightwings.CharibertStands.Position2;
        var stands = new Vector2(member.Position.X, member.Position.Z);
        var side = stands.X - charibert.X;
        if (Vector2.Distance(stands, charibert) > InReachOfCharibert) return null;
        return MathF.Abs(side) >= (stands.Y > charibert.Y - BesideHim ? ASideTakenBesideHim : ASideTaken) ? side : null;
    }

    private static IAiMove Two((PartyRole East, PartyRole West) pair, Vector2 easts, Vector2 wests)
        => AiMove.BySeat(role => role == pair.East ? easts : role == pair.West ? wests : null);
}
