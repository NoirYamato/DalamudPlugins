using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P6WrothFlames;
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
    private const float LookForNidhoggEvery = 0.05f;

    private bool OathBroken => hraesvelgr?.HasStatus(StatusId.DamageUp) == true;

    private void TheMortalVow()
    {
        clock.Add(VowLands, () =>
        {
            if ((party.Living(state.FirstMortalVow) ?? party.ActiveMembers().FirstOrDefault()) is { } target) nidhogg?.Cast(Actions.MortalVow, target);
        });
        foreach (var at in VowPassesAt)
        {
            clock.Add(at - VowLeavesBefore, () =>
            {
                if (state.VowHolder is { } giver) DsrP6WrothFlamesScenario.MortalVowLeaves(giver);
            });
            // Out of a dead holder too, from where they fell.
            clock.Add(at, () =>
            {
                if (state.VowHolder is { } giver) nidhogg?.CastFromHelper(DsrActions.MortalVowPass, originator: giver);
            });
        }
        if (state.StartsAt > VowLands) world.Events.Add(0f, CarryTheVowOver);
    }

    // Where LPDU's order has it by the time a later start begins, the ones before still atoning. It is Nidhogg's, so it
    // waits until the client has him.
    private void CarryTheVowOver()
    {
        if (nidhogg is { PacketSpawnPending: true })
        {
            world.Events.Add(LookForNidhoggEvery, CarryTheVowOver);
            return;
        }
        var givenAt = VowPassesAt.Prepend(VowLands).Where(at => at < state.StartsAt).ToList();
        var holders = state.VowTakers.Prepend(state.FirstMortalVow).Take(givenAt.Count).ToList();
        for (var nth = 0; nth < holders.Count; nth++)
        {
            if (party.Living(holders[nth]) is not { } member) continue;
            if (nth == holders.Count - 1)
            {
                member.AddStatus(StatusId.MortalVow, givenAt[nth] + VowLasts - clock.Now, StatusId.MortalVowParam).ShownSource = nidhogg?.GameObjectId;
                state.VowHolder = member;
            }
            else
            {
                member.AddStatus(StatusId.MortalAtonement, givenAt[nth + 1] - VowLeavesBefore + DsrP6WrothFlamesScenario.AtonementLasts - clock.Now);
            }
        }
    }

    private void FollowTheVow(ActionResolved resolved)
    {
        if (resolved.Action.ActionId is not (P6ActionId.MortalVow or ActionId.MortalVowPass)) return;
        state.VowHolder = resolved.Hits.FirstOrDefault();
        if (resolved.Action.ActionId == P6ActionId.MortalVow && resolved.Hits.Count > 1)
            world.Fail($"Mortal Vow caught {DsrMistakes.Names(resolved.Hits)}; all but the one it was for got Suppuration");
    }

    // As the killing hit's damage lands, and not before: what else goes out with it is still his oath's. With God Mode on
    // nobody dies and he keeps it.
    private void BreakTheOath(ActionResolved resolved)
    {
        if (OathBroken || resolved.Killed.Count == 0 || !Actions.Hraesvelgrs.Contains(resolved.Action)) return;
        world.Events.Add(resolved.Action.Timing.ImpactDelay, () =>
        {
            if (OathBroken || resolved.Killed.All(member => member.IsAlive()) || hraesvelgr is not { Dead: false } him) return;
            him.CastFromHelper(ActionId.EmpowerOnFailure, animationLock: 1.1f);
            him.RemoveStatus(P6StatusId.SolemnVow);
            him.AddStatus(StatusId.DamageUp);
            him.AddStatus(StatusId.VulnerabilityDown);
        });
    }
}
