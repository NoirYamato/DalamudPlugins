using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Scourging Blaze: two casts, each for six crystals, whose rows of blasts go off together long after. Every blast after the
// crystals' own faces the way its row runs.
internal sealed class TfvBlaze(TfvFight fight)
{
    private const float FirstBlastsAfterBars = 7.0f, FirstStep = 0.87f, EachStep = 0.85f;
    // UNVERIFIED: when they go.
    private const float CrystalsGoAfterTheirBlast = 0.5f;
    // In a later start, from one of the two casts to its crystals, and to the next.
    private const float CrystalsAfterTheirCast = 0.1f, SecondCastAfterTheFirst = 0.4f;

    public void Play(int time, float bar, float crystals, float secondCast, float secondCrystals, float bars)
    {
        var roll = fight.State.Blazes[time];
        var (firstCast, secondCastIs) = roll.FirstRunsAlongTheRoom ? (ActionId.BlazeRows, ActionId.BlazeColumnsSecond) : (ActionId.BlazeColumns, ActionId.BlazeRowsSecond);
        fight.Bar(bar, () => fight.Grief, firstCast);
        Crystals(roll, first: true, crystals, bars);
        fight.Clock.Add(secondCast, () => fight.Grief?.Cast(secondCastIs));
        Crystals(roll, first: false, secondCrystals, bars);
        if (fight.Clock.StartsAt > secondCrystals && fight.Clock.StartsAt < bars) fight.OnceTakenUp(() => TakeUp(roll, bars, firstCast, secondCastIs));

        fight.Clock.Add(bars, () =>
        {
            foreach (var first in (bool[])[true, false])
            foreach (var crystal in roll.Crystals(first)) fight.Grief?.CastFromHelper(TfvActions.BlazeFirst, at: TfvFight.FacingSouth(crystal));
        });
        foreach (var blasts in roll.Blasts().GroupBy(blast => blast.Step))
            fight.Clock.Add(bars + FirstBlastsAfterBars + FirstStep + EachStep * (blasts.Key - 1), () =>
            {
                foreach (var blast in blasts) fight.Grief?.CastFromHelper(TfvActions.BlazeRest, at: Facing(blast.Spot, blast.Way));
            });
    }

    private void Crystals(TfvBlazeRoll roll, bool first, float come, float bars)
    {
        foreach (var at in roll.Crystals(first)) fight.Clock.Add(come, () => fight.Grief?.CastFromHelper(ActionId.CrystalComes, at: Facing(at, roll.Way(first))));
        fight.Clock.Add(come, () => Stand(roll, first, bars));
    }

    private void Stand(TfvBlazeRoll roll, bool first, float bars)
    {
        foreach (var at in roll.Crystals(first))
        {
            var crystal = fight.World.SpawnEventObject(new EventObjectSpawnConfig { EObjId = EObjId.Crystal, Placement = Facing(at, roll.Way(first)) });
            fight.Clock.Add(bars + FirstBlastsAfterBars + CrystalsGoAfterTheirBlast, () => crystal?.FadeAway());
        }
    }

    // A start between the crystals and their blasts: which way a crystal's row runs is told by the cast before it alone, so
    // both are performed again, unseen, each ahead of its own six.
    private void TakeUp(TfvBlazeRoll roll, float bars, uint firstCast, uint secondCast)
    {
        foreach (var (first, cast, after) in ((bool, uint, float)[])[(true, firstCast, 0f), (false, secondCast, SecondCastAfterTheFirst)])
        {
            fight.World.Events.Add(after, () =>
            {
                if (fight.Grief is { } grief) Acts.Performs(cast)([grief]);
            });
            fight.World.Events.Add(after + CrystalsAfterTheirCast, () => Stand(roll, first, bars));
        }
    }

    // UNVERIFIED: that a crystal faces the way it runs out.
    private static Placement Facing(Vector2 at, Vector2 way) => new Placement(at.OnTheFloor(), 0f).Face((at + way).OnTheFloor());
}
