using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Scenarios.Amt.Pari;

public abstract partial class AmtPariPartyFinderAi
{
    private const float ChainsAreUp = 211.42f, HotFoot = 215.63f;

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
        moves.Move(ChainsAreUp, ApartWithTheChains);
        Look(212.7f, 221.5f, ApartWithTheChains);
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
