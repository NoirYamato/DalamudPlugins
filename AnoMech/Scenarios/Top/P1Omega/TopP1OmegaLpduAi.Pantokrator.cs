using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P1Omega;

public sealed partial class TopP1OmegaLpduAi
{
    public static readonly IReadOnlyList<PartyRole> GroupOne =
        [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];

    public static readonly IReadOnlyList<PartyRole> GroupTwo =
        [PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.CasterDps, PartyRole.ShieldHealer];

    private const float GroupsSplitFrom = 69.6f;
    private const float FirstFlamesSeenFrom = 71.2f;
    private const float GroupRadius = 12.3f;
    private const float GroupsWaitOut = 7.5f;

    private const float RunsAheadBefore = 4.35f;
    private const float RunsOnBefore = 2.7f;
    private const float SwingsOutAfter = 0.06f;
    private const float DriftsOnAfter = 2.3f;
    private const float RejoinsAfter = 4.3f;
    private const float BackInItsGroupBy = 5.5f;

    public static readonly IReadOnlyList<float> SpotMovesAt = SpotMoves();

    public static Dictionary<PartyRole, int> PantokratorGroups(TopP1OmegaState state)
    {
        var groups = new Dictionary<PartyRole, int>();
        foreach (var (group, members) in new[] { (0, GroupOne), (1, GroupTwo) })
            for (var i = 0; i < members.Count; i++)
            {
                var number = state.PantokratorNumber(members[i]);
                var flexes = members.Skip(i + 1).Any(other => state.PantokratorNumber(other) == number);
                groups[members[i]] = flexes ? 1 - group : group;
            }
        return groups;
    }

    private Vector2 PantokratorSpot(PartyRole seat, float now)
    {
        var group = pantokratorGroup[seat];
        if (now < FirstFlamesSeenFrom) return Polar(GroupsWaitOut, 180f * group) + InTheStack(seat);
        var (ahead, radius) = RunAheadWithTheMissile(state.PantokratorNumber(seat), now) ?? (WithTheGroup(SpotIndex(now)), GroupRadius);
        return Polar(radius, FlameFrame(ahead, group)) + InTheStack(seat);
    }

    private float FlameFrame(float ahead, int group)
        => state.FlameStart + state.FlameTurn * ahead + (state.FlameTurn > 0 ? 0f : 180f)
           + (GroupOneStandsAcross(state.FlameStart) ? 180f : 0f) + 180f * group;

    public static bool GroupOneStandsAcross(float flameStart)
    {
        const float nearlyLevel = 15f;
        var side = Norm(flameStart + 90f);
        var fromNorth = MathF.Min(side, 360f - side);
        return MathF.Abs(fromNorth - 90f) < nearlyLevel ? side > 180f : fromNorth > 90f;
    }

    private static float WithTheGroup(int spot) => spot switch
    {
        <= 1 => 90f,
        2 => 105f,
        _ => 30f * spot + (spot % 3) switch { 0 => 50f, 1 => 48f, _ => 45f },
    };

    private static (float Ahead, float Radius)? RunAheadWithTheMissile(int number, float now)
    {
        var since = now - TopP1OmegaScenario.SnapsAt[number - 1];
        var gap = 30f * (3 * number);
        return since switch
        {
            < -RunsAheadBefore or >= RejoinsAfter => null,
            < -RunsOnBefore => (gap + 35f, 3.2f),
            < SwingsOutAfter => (gap + 135f, 13f),
            < DriftsOnAfter => (gap + 147f, 17.4f),
            _ => (gap + 167f, 16.6f),
        };
    }

    private bool RunsWithTheMissile(PartyRole seat, float now)
        => now - TopP1OmegaScenario.SnapsAt[state.PantokratorNumber(seat) - 1] is >= -RunsAheadBefore and < BackInItsGroupBy;

    private static Vector2 InTheStack(PartyRole seat) => Polar(0.2f, 45f * (int)seat);

    private static int SpotIndex(float now) => SpotMovesAt.Count(at => now >= at);

    private static IReadOnlyList<float> SpotMoves()
    {
        var moves = new List<float>();
        for (var k = 0; k < TopP1OmegaState.FlamePairs - 1; k++)
        {
            var decides = TopP1OmegaScenario.FlamePairsFrom + TopP1OmegaScenario.FlamePairsApart * k
                + TopP1OmegaScenario.FlameDecidesAfter;
            var puddle = TopP1OmegaScenario.PuddlesFrom + TopP1OmegaScenario.FlamePairsApart * (k - 2);
            var leaves = k >= 2 && k - 2 < TopP1OmegaScenario.Puddles ? puddle + 0.06f : decides + 0.05f;
            var snap = TopP1OmegaScenario.SnapsAt.FirstOrDefault(at => at > leaves - 0.1f && at < leaves + 0.6f);
            moves.Add(snap > 0f ? snap + 0.05f : leaves);
        }
        return moves;
    }
}
