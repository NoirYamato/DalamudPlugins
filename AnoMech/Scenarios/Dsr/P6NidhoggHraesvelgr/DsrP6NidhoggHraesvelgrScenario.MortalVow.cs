using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;
using Actions = AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Actions;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

// Mortal Vow and Hraesvelgr's own. Nidhogg's lands on a DPS and goes to whoever stands within 5 y as it runs out, the
// giver keeping Mortal Atonement; with nobody there it goes back to Nidhogg, who grows stronger for good. Hraesvelgr's
// ends the moment one of his hits kills, and they hit about six times as hard from then on.
public sealed partial class DsrP6NidhoggHraesvelgrScenario
{
    public const float VowLands = 25.80f;
    public static readonly float[] VowPassesAt = [59.87f, 93.93f, 127.99f, 162.06f];
    private const float VowLeavesBefore = 0.09f;
    private const float VowLasts = 33.96f;
    private const float AtonementLasts = 100f;

    private bool oathBroken;

    private void ResetTheVow() => oathBroken = false;

    private void TheMortalVow()
    {
        clock.Add(VowLands, () =>
        {
            if ((Living(state.FirstMortalVow) ?? TheLiving().FirstOrDefault()) is { } target) nidhogg?.Cast(Actions.MortalVow, target);
        });
        foreach (var at in VowPassesAt)
        {
            clock.Add(at - VowLeavesBefore, TheVowLeavesItsHolder);
            // Out of a dead holder too, from where they fell.
            clock.Add(at, () =>
            {
                if (state.VowHolder is { } giver) nidhogg?.CastFromHelper(DsrActions.MortalVowPass, originator: giver);
            });
        }
        if (state.StartsAt > VowLands) world.Events.Add(0f, CarryTheVowOver);
    }

    private void TheVowLeavesItsHolder()
    {
        if (state.VowHolder is not { } holder || !holder.IsAlive()) return;
        holder.RemoveStatus(StatusId.MortalVow);
        holder.AddStatus(StatusId.MortalAtonement, AtonementLasts);
    }

    // Where LPDU's order has it by the time a later start begins, the ones before still atoning.
    private void CarryTheVowOver()
    {
        var givenAt = VowPassesAt.Prepend(VowLands).Where(at => at < state.StartsAt).ToList();
        var holders = state.VowTakers.Prepend(state.FirstMortalVow).Take(givenAt.Count).ToList();
        for (var nth = 0; nth < holders.Count; nth++)
        {
            if (Living(holders[nth]) is not { } member) continue;
            if (nth == holders.Count - 1)
            {
                member.AddStatus(StatusId.MortalVow, givenAt[nth] + VowLasts - state.StartsAt, StatusId.MortalVowParam);
                state.VowHolder = member;
            }
            else
            {
                member.AddStatus(StatusId.MortalAtonement, givenAt[nth + 1] - VowLeavesBefore + AtonementLasts - state.StartsAt);
            }
        }
    }

    private void FollowTheVow(ActionResolved resolved)
    {
        if (resolved.Action.ActionId is not (P6ActionId.MortalVow or ActionId.MortalVowPass)) return;
        state.VowHolder = resolved.Hits.FirstOrDefault();
        if (resolved.Hits.Count > 1)
            world.Fail($"Mortal Vow caught {resolved.Hits.Count} players ({Seats(resolved.Hits)}); all but one got Suppuration");
        if (resolved.Hits.Count > 0) return;
        nidhogg?.AddStatus(StatusId.DamageUp);
        nidhogg?.AddStatus(StatusId.VulnerabilityDown);
        nidhogg?.CastFromHelper(ActionId.EmpowerOnFailure);
        world.Fail("Mortal Vow ran out with nobody without Mortal Atonement within 5y to take it");
    }

    private EnemyAction By(SimEnemy dragon, EnemyAction hit) => oathBroken && dragon == hraesvelgr ? Actions.Forsworn(hit) : hit;

    private void BreakTheOath(ActionResolved resolved)
    {
        if (oathBroken || resolved.Killed.Count == 0 || !Actions.Hraesvelgrs.Contains(resolved.Action)) return;
        oathBroken = true;
        world.Events.Add(resolved.Action.Timing.ImpactDelay, () =>
        {
            if (hraesvelgr is not { Dead: false } him) return;
            him.CastFromHelper(ActionId.EmpowerOnFailure);
            him.RemoveStatus(P6StatusId.SolemnVow);
            him.AddStatus(StatusId.DamageUp);
            him.AddStatus(StatusId.VulnerabilityDown);
        });
    }
}
