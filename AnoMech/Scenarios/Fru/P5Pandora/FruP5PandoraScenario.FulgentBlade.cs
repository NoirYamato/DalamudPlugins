using System;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P5FulgentBlade.FruP5FulgentBladeState;
using static AnoMech.Scenarios.Fru.P5Pandora.FruP5PandoraState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P5Pandora;

// Each cycle opens on Fulgent Blade: three groups of two seams, each splitting into a light and a dark strip that rolls
// out across the arena, then Akh Morn on one member of each light party. Upstream's Fulgent Blade scenario's events and
// rules, moved onto the phase's clock; her swings are the phase's own.
public sealed partial class FruP5PandoraScenario
{
    private const uint SeamAppearState = 1;
    private const uint SeamAppearMask = 0x2;
    private const uint SeamArmState = 32;
    private const uint SeamArmMask = 0x10;
    private const uint SeamFireState = 4;
    private const uint SeamFireMask = 0x8;
    private const uint SeamArg2Base = 0x40;

    private readonly SimEventObject?[,] seams = new SimEventObject?[GroupCount, SeamsPerGroup];
    private SimCharacter? akhMornLeftTarget;
    private SimCharacter? akhMornRightTarget;

    private void ResetFulgentBlade()
    {
        Array.Clear(seams);
        akhMornLeftTarget = null;
        akhMornRightTarget = null;
    }

    private void FulgentBlade(int cycle)
    {
        var at = FulgentBladeAt[cycle];
        var exalines = state.FulgentBlade[cycle];
        clock.Add(at + 1.5f, () =>
        {
            pandora?.Cast(Actions.FulgentBlade);
            pandora?.KeepFacing(Living(PartyRole.MainTank));
            SpawnSeams(cycle);
        });
        clock.Add(at + 9.45f, () => { for (var group = 0; group < GroupCount; group++) BeatSeams(group, SeamAppearState, SeamAppearMask); });
        clock.Add(at + 11.45f, () => BeatSeams(0, SeamArmState, SeamArmMask));
        clock.Add(at + 11.55f, () => StartStrips(cycle, 0));
        clock.Add(at + 15.45f, () => BeatSeams(1, SeamArmState, SeamArmMask));
        clock.Add(at + 15.6f, () => StartStrips(cycle, 1));
        clock.Add(at + 18.5f, () => BeatSeams(0, SeamFireState, SeamFireMask));
        clock.Add(at + 19.45f, () => BeatSeams(2, SeamArmState, SeamArmMask));
        clock.Add(at + 19.55f, () => StartStrips(cycle, 2));
        clock.Add(at + 20.75f, () => RemoveSeams(0));
        clock.Add(at + 22.55f, () => BeatSeams(1, SeamFireState, SeamFireMask));
        clock.Add(at + 24.75f, () => RemoveSeams(1));
        clock.Add(at + 26.35f, () => pandora?.Cast(ActionId.AkhMornPandora, animationLock: 3.1f));
        clock.Add(at + 26.5f, () => BeatSeams(2, SeamFireState, SeamFireMask));
        clock.Add(at + 28.75f, () => RemoveSeams(2));
        for (var group = 0; group < GroupCount; group++)
            for (var hit = 1; hit < MaxHitCount; hit++)
            {
                var g = group;
                var h = hit;
                clock.Add(at + HitAt(g, h), () => RollStrips(cycle, g, h));
            }
        clock.Add(at + 34.05f, () => PickAkhMornTargets(exalines.AkhMornLeftPick, exalines.AkhMornRightPick));
        clock.Add(at + 34.45f, AkhMornOnLightParties);
    }

    private void SpawnSeams(int cycle)
    {
        for (var group = 0; group < GroupCount; group++)
            for (var seam = 0; seam < SeamsPerGroup; seam++)
                seams[group, seam] = world.SpawnEventObject(new EventObjectSpawnConfig
                {
                    EObjId = EObjId.ExalineSeam,
                    Placement = state.FulgentBlade[cycle].Seam(group, seam),
                    EventId = DirectorEventId,
                    TargetableStatus = 5,
                    TimelineState = 4,
                    Arg2 = (SeamArg2Base + (uint)(group * SeamsPerGroup + seam)) << 16 | 3,
                });
    }

    private void BeatSeams(int group, uint beatState, uint mask)
    {
        for (var seam = 0; seam < SeamsPerGroup; seam++)
            seams[group, seam]?.PlayBeat(beatState, mask);
    }

    private void RemoveSeams(int group)
    {
        for (var seam = 0; seam < SeamsPerGroup; seam++)
        {
            seams[group, seam]?.Despawn();
            seams[group, seam] = null;
        }
    }

    private void StartStrips(int cycle, int group)
    {
        var exalines = state.FulgentBlade[cycle];
        for (var seam = 0; seam < SeamsPerGroup; seam++)
        {
            pandora?.CastFromHelper(Actions.PathOfDarknessFirst, at: exalines.Strip(group, seam, false, 0)!.Value);
            pandora?.CastFromHelper(Actions.PathOfLightFirst, at: exalines.Strip(group, seam, true, 0)!.Value);
        }
    }

    private void RollStrips(int cycle, int group, int hit)
    {
        var exalines = state.FulgentBlade[cycle];
        for (var seam = 0; seam < SeamsPerGroup; seam++)
            for (var light = 0; light < 2; light++)
            {
                if (exalines.Strip(group, seam, light == 1, hit) is not { } placement) continue;
                pandora?.CastFromHelper(light == 1 ? Actions.PathOfLightRest : Actions.PathOfDarknessRest, at: placement);
            }
    }

    // As the bar ends: one random member of the four furthest to Pandora's left, and one of the four furthest to her
    // right.
    private void PickAkhMornTargets(int leftPick, int rightPick)
    {
        akhMornLeftTarget = null;
        akhMornRightTarget = null;
        if (pandora is null) return;
        var byBearing = party.Find.ByBearing(pandora.Placement());
        if (byBearing.Count == 0) return;
        var half = Math.Min(4, byBearing.Count);
        akhMornRightTarget = byBearing[Math.Min(rightPick, half - 1)];
        akhMornLeftTarget = byBearing[byBearing.Count - 1 - Math.Min(leftPick, half - 1)];
    }

    private void AkhMornOnLightParties()
    {
        if (akhMornLeftTarget is { } left) pandora?.CastFromHelper(Actions.AkhMornPandoraLeft, left);
        if (akhMornRightTarget is { } right) pandora?.CastFromHelper(Actions.AkhMornPandoraRight, right);
    }
}
