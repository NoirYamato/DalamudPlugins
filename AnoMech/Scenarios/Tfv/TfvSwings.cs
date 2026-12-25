using AnoMech.Core.EnemyActions;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Both bosses swing at the tank from the wall wherever it stands, at set times.
internal sealed class TfvSwings(TfvFight fight)
{
    public void Play()
    {
        foreach (var at in Swings.Griefs)
            fight.Clock.Add(at, () => Swing(fight.Grief, ActionId.GriefsSwing, ActionId.GriefsSwingShows, TfvActions.GriefsSwing));
        foreach (var at in Swings.Eaters)
            fight.Clock.Add(at, () => Swing(fight.Eater, ActionId.EatersSwing, ActionId.EatersSwingShows, TfvActions.EatersSwing));
    }

    // Each hit comes from where Grief stands, the Eater's too, and a helper of Grief's name shows both.
    private void Swing(SimEnemy? boss, uint itself, uint shows, EnemyAction hit)
    {
        if (fight.Tank is not { } tank) return;
        boss?.Cast(itself);
        fight.Grief?.CastFromHelper(shows, tank, TfvFight.FacingSouth(Geometry.Eater));
        boss?.CastFromHelper(hit, tank, TfvFight.FacingSouth(Geometry.Grief));
    }
}
