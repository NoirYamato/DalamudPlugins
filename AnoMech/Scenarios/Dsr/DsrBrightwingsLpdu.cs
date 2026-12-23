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
// of a pair drop their puddles on one spot: east, west, east, and the last pair west again. A human who takes the other
// side of Charibert is left it, and the partner takes the free one. One per run.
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

    private static readonly Vector2 EastDrop = new(-4.4f, 0.1f);
    private static readonly Vector2 WestDrop = new(-17f, 2.8f);
    public static readonly IReadOnlyList<Vector2> Drops = [EastDrop, WestDrop, EastDrop, WestDrop];

    private const float InTheCircle = 2.2f;
    // The shackles slow the walk in.
    private const float StepsInBefore = 1.8f;
    private const float LooksAgainBefore = 1f;
    private const float StepsOutAfter = 0.2f;
    private const float BackAfterTheDrop = 0.2f;
    private const float ASideTaken = 1f;
    private const float InReachOfCharibert = 5f;

    public void Play(float at)
    {
        moves.Move(at + InTheCircle, () => Everyone(_ => Waits), jitter: 0.25f);
        for (var cut = 0; cut < Pairs.Count; cut++)
        {
            var pair = Pairs[cut];
            var drop = Drops[cut];
            var cutAt = at + DsrBrightwings.CutsAt[cut];
            moves.Move(cutAt - StepsInBefore, () => Baits(pair), jitter: 0.15f);
            moves.Move(cutAt - LooksAgainBefore, () => Baits(pair, onlyIfAHumanPicked: true), jitter: 0.15f);
            moves.Move(cutAt + StepsOutAfter, () => Two(pair, drop, drop), jitter: 0.3f);
            moves.Move(cutAt + DsrBrightwings.SkyblindShowsAfterACut + DsrBrightwings.SkyblindLasts + BackAfterTheDrop,
                () => Two(pair, Waits, Waits), jitter: 0.25f);
        }
    }

    private IAiMove Baits((PartyRole East, PartyRole West) pair, bool onlyIfAHumanPicked = false)
    {
        var eastsPick = SideOf(pair.East);
        var westsPick = SideOf(pair.West);
        if (onlyIfAHumanPicked && eastsPick is null && westsPick is null) return Everyone(_ => null);
        var swapped = eastsPick < 0f || westsPick > 0f;
        return swapped ? Two(pair, WestBait, EastBait) : Two(pair, EastBait, WestBait);
    }

    // Which side of Charibert a human has clearly stepped in on: east above zero, west below.
    private float? SideOf(PartyRole role)
    {
        if (world.Party.Get(role) is not { } member || world.Party.IsBotDriven(member)) return null;
        var charibert = DsrBrightwings.CharibertStands.Position2;
        var stands = new Vector2(member.Position.X, member.Position.Z);
        var side = stands.X - charibert.X;
        return Vector2.Distance(stands, charibert) < InReachOfCharibert && MathF.Abs(side) >= ASideTaken ? side : null;
    }

    private static IAiMove Everyone(Func<PartyRole, Vector2?> spot) => AiMove.Create(PerRole.All.Select(spot).ToArray()).NaturalOrder();

    private static IAiMove Two((PartyRole East, PartyRole West) pair, Vector2 easts, Vector2 wests)
        => Everyone(role => role == pair.East ? easts : role == pair.West ? wests : null);
}
