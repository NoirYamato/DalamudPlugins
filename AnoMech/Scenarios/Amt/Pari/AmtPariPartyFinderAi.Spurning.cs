using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Scenarios.Amt.Pari;

public abstract partial class AmtPariPartyFinderAi
{
    private const float ChainsAreUp = 211.42f, HotFoot = 215.63f, ThePillarsAreGone = 223.9f;
    private const float ClearOfAPillar = Geometry.PillarReaches + 0.3f;

    private static readonly IReadOnlyList<Vector2> Turns =
        [.. Enumerable.Range(-9, 19).SelectMany(x => Enumerable.Range(-9, 19).Select(z => new Vector2(x, z) * 2f))];

    protected bool HotFootIsOver => clock.Now > HotFoot + 0.05f;

    private void SpurningFlames()
    {
        var walks = WalksPastTheStains;
        for (var i = 0; i < walks.Count; i++)
        {
            var walk = walks[i];
            var until = i + 1 < walks.Count ? walks[i + 1].At : ChainsAreUp;
            moves.Move(walk.At, () => Gathered(role => ClearOfThePillars(walk.To(role) + Quarter(role) * 0.15f)), jitter: 0.1f);
            Look(walk.At + 0.5f, until - 0.05f, () => Gathered(role => ClearOfThePillars(walk.To(role) + Quarter(role) * 0.15f)), worthMaking: 0.4f);
        }
        SetOff(ChainsAreUp, () => RoundThePillars(ApartWithTheChains()));
        Look(211.7f, ThePillarsAreGone, () => RoundThePillars(ApartWithTheChains()), every: 0.2f);
    }

    private IAiMove RoundThePillars(IAiMove spots)
        => Gathered(role => spots[(int)role] is { } spot ? FirstLegRoundThePillars(Spot(role), spot) : null);

    private Vector2 FirstLegRoundThePillars(Vector2 at, Vector2 to)
    {
        var pillars = state.PillarsBurn.Where(pillar => Vector2.Distance(pillar, at) > ClearOfAPillar && Vector2.Distance(pillar, to) > ClearOfAPillar).ToList();
        if (IsClear(at, to)) return to;
        return Turns.Where(turn => IsClear(at, turn))
            .OrderBy(turn => IsClear(turn, to) ? 0 : 1)
            .ThenBy(turn => Vector2.Distance(at, turn) + Vector2.Distance(turn, to))
            .FirstOrDefault(to);

        bool IsClear(Vector2 from, Vector2 end) => pillars.All(pillar => FromTheWay(from, end, pillar) > ClearOfAPillar);
    }

    private static float FromTheWay(Vector2 from, Vector2 to, Vector2 spot)
    {
        var way = to - from;
        var along = way == Vector2.Zero ? 0f : Math.Clamp(Vector2.Dot(spot - from, way) / way.LengthSquared(), 0f, 1f);
        return Vector2.Distance(from + way * along, spot);
    }

    private Vector2 ClearOfThePillars(Vector2 wish)
    {
        foreach (var pillar in state.PillarsBurn)
        {
            var from = wish - pillar;
            if (from.Length() < Geometry.PillarReaches + 0.4f && from.Length() > 0.1f) wish = Inside(pillar + Vector2.Normalize(from) * (Geometry.PillarReaches + 0.4f), 19.3f);
        }
        return wish;
    }

    protected bool TheChainsBreak(Func<PartyRole, Vector2> spots)
        => state.Chains.All(pair => Vector2.Distance(spots(pair.One), spots(pair.Other)) > Geometry.ChainsStretch + 1.2f);
}
