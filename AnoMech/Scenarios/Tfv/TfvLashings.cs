using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Manifold Lashings: three lashes on one tower and then a sweep of the raised tail, to the south-west or the south-east.
internal sealed class TfvLashings(TfvFight fight)
{
    private const float SecondAfter = 7.0f, ThirdAfter = 7.65f, TailBarAfter = 8.33f;

    public static float TailGoesOffAfter => TailBarAfter + TfvActions.LashingsTail.ReleasesAfter();

    // How long the tower holds whoever stands in it.
    public const float TowerIsOverAfter = ThirdAfter;

    public void Play(int time, float bar)
    {
        var west = fight.State.Tails[time] == TfvSide.West;
        fight.Bar(bar, () => fight.Grief, west ? ActionId.LashingsTailWest : ActionId.LashingsTailEast);
        fight.Clock.Add(bar, () => Lash(TfvActions.LashingsFirst));
        fight.Clock.Add(bar + SecondAfter, () => Lash(TfvActions.LashingsRest));
        fight.Clock.Add(bar + ThirdAfter, () => Lash(TfvActions.LashingsRest));
        fight.Clock.Add(bar + TailBarAfter, () => fight.Grief?.CastFromHelper(TfvActions.LashingsTail, at: TfvFight.FacingSouth(Geometry.Gaol) with { Rotation = west ? -MathF.PI / 4f : MathF.PI / 4f }));
    }

    private void Lash(EnemyAction action) => fight.Grief?.CastFromHelper(action, at: TfvFight.FacingSouth(Geometry.Gaol));

    public void Hear(ActionResolved resolved)
    {
        if (resolved.Action == TfvActions.LashingsFirst || resolved.Action == TfvActions.LashingsRest)
            if (!resolved.Hits.Any()) fight.HitEveryone(TfvActions.LashingsFail, Geometry.Gaol);
    }

    // Behind the tail, on the side it isn't raised on.
    public static Vector2 Dodge(TfvSide tail) => new(tail == TfvSide.West ? -3.4f : 3.4f, -11.9f);
}
