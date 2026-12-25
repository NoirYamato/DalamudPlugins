using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Drain Aether: both bosses at once, one on a bar five seconds longer than the other's. Grief's spares Light Vengeance and the
// Eater's Dark, and Grief's takes the last Sin Bearer with it. A helper of Grief's name does the Eater's too.
internal sealed class TfvDrain(TfvFight fight)
{
    private const float TakesTheSinAfter = 0.7f;
    // UNVERIFIED: why the two of them aren't at the same spot.
    private static readonly Vector2 First = new(0f, -15f), Second = new(0f, -13f);

    public static float FirstGoesOffAfter => TfvActions.DrainGriefFirst.ReleasesAfter();
    public static float SecondGoesOffAfter => TfvActions.DrainGriefSecond.ReleasesAfter();

    public void Play(int time, float bar)
    {
        var griefFirst = fight.State.GriefDrainsFirst[time];
        var griefs = griefFirst ? TfvActions.DrainGriefFirst : TfvActions.DrainGriefSecond;
        fight.Clock.Add(bar, () => fight.Grief?.Cast(griefs));
        fight.Bar(bar, () => fight.Eater, griefFirst ? ActionId.DrainEaterSecond : ActionId.DrainEaterFirst);
        fight.Clock.Add(bar, () => fight.Grief?.CastFromHelper(griefFirst ? TfvActions.DrainEaterSecond : TfvActions.DrainEaterFirst,
            at: TfvFight.FacingSouth(griefFirst ? Second : First)));
        fight.Clock.Add(bar + griefs.ReleasesAfter() + TakesTheSinAfter, fight.Crime.DrainedOff);
    }
}
