using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Scourging Blaze: two casts, each for six crystals, whose rows of blasts go off together long after.
internal sealed class TfvBlaze(TfvFight fight)
{
    private const float FirstBlastsAfterBars = 7.0f, FirstStep = 0.87f, EachStep = 0.85f;
    // UNVERIFIED: when they go.
    private const float CrystalsGoAfterTheirBlast = 0.5f;

    public void Play(int time, float bar, float crystals, float secondCast, float secondCrystals, float bars)
    {
        var roll = fight.State.Blazes[time];
        fight.Bar(bar, fight.Grief, roll.FirstRunsAlongTheRoom ? ActionId.BlazeRows : ActionId.BlazeColumns);
        Crystals(roll, first: true, crystals, bars);
        fight.Clock.Add(secondCast, () => fight.Grief?.Cast(roll.FirstRunsAlongTheRoom ? ActionId.BlazeColumnsSecond : ActionId.BlazeRowsSecond));
        Crystals(roll, first: false, secondCrystals, bars);

        fight.Clock.Add(bars, () =>
        {
            foreach (var first in (bool[])[true, false])
            foreach (var crystal in roll.Crystals(first)) fight.Grief?.CastFromHelper(TfvActions.BlazeFirst, at: Facing(crystal, roll.Way(first)));
        });
        foreach (var blasts in roll.Blasts().GroupBy(blast => blast.Step))
            fight.Clock.Add(bars + FirstBlastsAfterBars + FirstStep + EachStep * (blasts.Key - 1), () =>
            {
                foreach (var blast in blasts) fight.Grief?.CastFromHelper(TfvActions.BlazeRest, at: TfvFight.FacingSouth(blast.Spot));
            });
    }

    private void Crystals(TfvBlazeRoll roll, bool first, float come, float bars)
    {
        var goes = bars + FirstBlastsAfterBars + CrystalsGoAfterTheirBlast;
        if (goes <= fight.Clock.StartsAt) return;
        foreach (var at in roll.Crystals(first))
        {
            var stands = Facing(at, roll.Way(first));
            SimEventObject? crystal = null;
            fight.Clock.Add(come, () => fight.Grief?.CastFromHelper(ActionId.CrystalComes, at: stands));
            fight.Clock.Since(come, () => crystal = fight.World.SpawnEventObject(new EventObjectSpawnConfig { EObjId = EObjId.Crystal, Placement = stands }));
            fight.Clock.Add(goes, () => crystal?.FadeAway());
        }
    }

    // UNVERIFIED: that a crystal faces the way it runs out.
    private static Placement Facing(Vector2 at, Vector2 way) => new Placement(at.OnTheFloor(), 0f).Face((at + way).OnTheFloor());
}
