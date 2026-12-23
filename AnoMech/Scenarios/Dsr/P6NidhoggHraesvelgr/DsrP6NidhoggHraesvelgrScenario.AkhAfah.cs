using System;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;
using Actions = AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Actions;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

// Akh Afah: a stack from each dragon on each healer, and the dragons' health, which falls along the phase and is shown,
// never judged. While one has clearly more under the bars, a tether between the two says to hit that one: dark for
// Nidhogg, light for Hraesvelgr.
public sealed partial class DsrP6NidhoggHraesvelgrScenario
{
    private const float AkhAfahHitsAfterBars = 8.20f;
    private const float ModelStateBeforeBars = 0.07f;
    private const float ModelStateAfterHits = 1.16f;

    // Seconds on the phase's clock and percent of health, Nidhogg's and Hraesvelgr's.
    private static readonly (float At, float Nidhogg, float Hraesvelgr)[] HealthOnTheClock =
    [
        (0f, 100f, 100f), (5.3f, 97f, 97f), (28.9f, 72f, 72f), (42.8f, 66f, 62f), (62.8f, 63f, 45f), (76f, 51f, 42f), (88f, 39f, 41f),
        (98f, 33f, 36f), (106f, 31f, 30f), (118f, 26f, 24f), (130f, 21f, 16f), (142f, 12f, 6f), (151f, 7f, 3f), (NidhoggFalls, 1f, 1f),
        (HraesvelgrBeaten, 0f, 0f),
    ];

    private const float HealthEvery = 1f;
    // UNVERIFIED: exactly where the tether comes and goes.
    private const float TetherPast = 3f;
    private const float LeadAsTheBarsStart = 5f;
    private const float LeadAsTheyHit = 1.5f;
    private const float NoLeadAtMost = 1.5f;
    private const float LeadOpensOver = 4f;

    private static readonly float[] AkhAfahBarsAt = [28.96f, 98.18f];

    private float nextHealthAt;
    private SimTether? healthTether;

    private void ResetHealth()
    {
        nextHealthAt = 0f;
        healthTether = null;
    }

    private void AkhAfah(int turn, float barsAt)
    {
        // UNVERIFIED for the second Akh Afah.
        clock.Add(barsAt - ModelStateBeforeBars, () => BothDragons(dragon => dragon.SetModelState(AkhAfahModelState)));
        clock.Add(barsAt, () =>
        {
            hraesvelgr?.Cast(P6ActionId.HraesvelgrAkhAfah, animationLock: 0.2f);
            nidhogg?.Cast(P6ActionId.NidhoggAkhAfah, animationLock: 0.2f);
        });
        clock.Add(barsAt + AkhAfahHitsAfterBars, () =>
        {
            var nidhoggs = StackOn(state.NidhoggStack[turn], null);
            var hraesvelgrs = StackOn(DsrLpdu.RolePartner(state.NidhoggStack[turn]), nidhoggs);
            if (hraesvelgrs is not null) hraesvelgr?.Cast(OathBroken ? Actions.ForswornAkhAfahHit : Actions.HraesvelgrAkhAfahHit, hraesvelgrs);
            if (nidhoggs is not null) nidhogg?.Cast(Actions.NidhoggAkhAfahHit, nidhoggs);
        });
        clock.Add(barsAt + AkhAfahHitsAfterBars + ModelStateAfterHits, () => BothDragons(dragon => dragon.SetModelState(0)));
    }

    private SimCharacter? StackOn(PartyRole healer, SimCharacter? taken)
        => party.Living(healer) ?? party.ActiveMembers().FirstOrDefault(member => member != taken);

    private void BothDragons(Action<SimEnemy> act)
    {
        foreach (var dragon in new[] { nidhogg, hraesvelgr })
            if (dragon is { Dead: false }) act(dragon);
    }

    private void ShowTheHealthTether()
    {
        var now = clock.Now;
        var turn = Array.FindIndex(AkhAfahBarsAt, at => now >= at && now < at + AkhAfahHitsAfterBars);
        var (nidhoggs, hraesvelgrs) = Health(now);
        ushort? tells = turn < 0 || MathF.Abs(nidhoggs - hraesvelgrs) <= TetherPast ? null
            : nidhoggs > hraesvelgrs ? P6TetherId.HitNidhogg
            : P6TetherId.HitHraesvelgr;
        if (healthTether is { IsActive: true } shown ? shown.TetherId == tells : tells is null) return;
        healthTether?.Despawn();
        healthTether = tells is { } id && nidhogg is not null && hraesvelgr is not null ? world.Tether(nidhogg, hraesvelgr, id) : null;
    }

    // Both dragons' health in percent at a moment of the phase: along the clock's line, but around each Akh Afah as far
    // apart as its roll says, closing until the hits as the party answers it.
    private (float Nidhogg, float Hraesvelgr) Health(float now)
    {
        var next = Array.FindIndex(HealthOnTheClock, point => point.At > now);
        if (next == 0) return (100f, 100f);
        if (next < 0) return (0f, 0f);
        var (from, to) = (HealthOnTheClock[next - 1], HealthOnTheClock[next]);
        var along = (now - from.At) / (to.At - from.At);
        var nidhoggs = float.Lerp(from.Nidhogg, to.Nidhogg, along);
        var hraesvelgrs = float.Lerp(from.Hraesvelgr, to.Hraesvelgr, along);
        for (var turn = 0; turn < AkhAfahBarsAt.Length; turn++)
        {
            var bars = AkhAfahBarsAt[turn];
            var hits = bars + AkhAfahHitsAfterBars;
            var weight = Math.Clamp(MathF.Min((now - (bars - LeadOpensOver)) / LeadOpensOver, (hits + LeadOpensOver - now) / LeadOpensOver), 0f, 1f);
            if (weight <= 0f) continue;
            var lead = float.Lerp(LeadAsTheBarsStart, LeadAsTheyHit, Math.Clamp((now - bars) / AkhAfahHitsAfterBars, 0f, 1f));
            var apart = state.HealthLead[turn] switch
            {
                DsrP6HealthLead.Nidhogg => lead,
                DsrP6HealthLead.Hraesvelgr => -lead,
                _ => Math.Clamp(nidhoggs - hraesvelgrs, -NoLeadAtMost, NoLeadAtMost),
            };
            var middle = (nidhoggs + hraesvelgrs) / 2f;
            nidhoggs = float.Lerp(nidhoggs, middle + apart / 2f, weight);
            hraesvelgrs = float.Lerp(hraesvelgrs, middle - apart / 2f, weight);
        }
        return (nidhoggs, hraesvelgrs);
    }

    private void ShowHealth(float elapsed)
    {
        if (elapsed < nextHealthAt || nidhogg is { PacketSpawnPending: true } || hraesvelgr is { PacketSpawnPending: true }) return;
        nextHealthAt = elapsed + HealthEvery;
        var (nidhoggs, hraesvelgrs) = Health(clock.Now);
        nidhogg?.ShowHealth(nidhoggs / 100f);
        hraesvelgr?.ShowHealth(hraesvelgrs / 100f);
    }
}
