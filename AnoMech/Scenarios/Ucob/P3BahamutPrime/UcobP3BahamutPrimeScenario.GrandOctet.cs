using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ucob.P2Nael;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

// Grand Octet: five dragons come onto five rim spots with the bar, and the three take the other three, all facing the
// middle. Every player gets one dive marker: Nael's, whose dive aims where its player stood as it came; the dragons',
// one every 2 s, each dragon diving in turn round the rim from Bahamut at its player as its bar starts and leaving
// after; Bahamut's, which his dive follows a second; Twintania's, which hers follows a second. Four towers 11 y out;
// Megaflare's markers on a tank, a healer and two DPS, its stack on one of them; twisters under four players. Bahamut
// warps in on the north rim facing the middle and rises out of the arena; the run ends as the twisters go.
public sealed partial class UcobP3BahamutPrimeScenario
{
    public const float OctetNaelMarkerAt = GO + 12.27f;
    public const float OctetNaelBarAt = GO + 12.40f;
    public static readonly IReadOnlyList<float> OctetDragonMarkersAt = [GO + 12.27f, GO + 14.27f, GO + 16.28f, GO + 18.29f, GO + 20.29f];
    public static readonly IReadOnlyList<float> CauterizeBarsAt = [GO + 19.44f, GO + 21.45f, GO + 23.58f, GO + 25.54f, GO + 27.54f];
    public const float CauterizeLandsAfter = 3.96f;
    public const float OctetBahamutMarkerAt = GO + 29.29f;
    public const float OctetBahamutBarAt = GO + 29.65f;
    public const float OctetTowerBarsAt = GO + 35.39f;
    public const float OctetMarkersAt = GO + 36.33f;
    public const float OctetTwintaniaMarkerAt = GO + 38.29f;
    public const float OctetTwintaniaBarAt = GO + 38.64f;
    public const float OctetStackAt = GO + 41.45f;
    public const float OctetTwistersAt = GO + 43.56f;
    public const float OctetEndsAt = OctetTwistersAt + UcobTwisters.LastsFor + 0.1f;
    public const float OctetBahamutWarpsNorthAt = GO + 47.93f;
    public const float OctetBahamutGoesUpAt = GO + 49.43f;

    // Bahamut's dive followed its player for about a second; Twintania's turned 45 degrees after its bar.
    // UNVERIFIED: how long hers follows.
    public const float OctetDivesFollowFor = 1.0f;
    public const float OctetTowerRadius = 11f;
    private const float DragonLeavesAfterItsDive = 2.9f;

    // UNVERIFIED: the Octet's Megaflare Strike, timed as Blackfire's.
    private const float OctetStrikeAfter = MegaflareStrikeAfter;

    private void GrandOctet()
    {
        Trio(GO, ActionId.GrandOctet, OctetSpots, theyLeaveAt: null);
        clock.Add(GO, () =>
        {
            SpawnDragons();
            world.Party.LimitBreak.Set(TankPresses.LimitBreak3Bars);
        });
        var naelAim = Vector3.Zero;
        clock.Add(OctetNaelMarkerAt, () =>
        {
            if (LivingOrNext(state.OctetDiveOf(UcobP3OctetDive.Nael)) is not { } marked) return;
            marked.AttachLockonVfx(LockonId.LunarDive);
            naelAim = marked.Position with { Y = 0f };
        });
        clock.Add(OctetNaelBarAt, () =>
        {
            nael?.Face(naelAim);
            nael?.Cast(Actions.LunarDive);
        });
        for (var dragon = 0; dragon < UcobP3BahamutPrimeState.OctetDragons; dragon++)
        {
            var seat = state.OctetDiveOf(UcobP3OctetDive.FirstDragon + dragon);
            var spot = state.OctetDragonSpots[dragon];
            clock.Add(OctetDragonMarkersAt[dragon], () => LivingOrNext(seat)?.AttachLockonVfx(LockonId.Divebomb));
            clock.Add(CauterizeBarsAt[dragon], () => Cauterize(spot, seat));
            clock.Add(CauterizeBarsAt[dragon] + CauterizeLandsAfter + DragonLeavesAfterItsDive, () => DragonOn(spot)?.FadeOut());
        }
        clock.Add(OctetBahamutMarkerAt, () => LivingOrNext(state.OctetDiveOf(UcobP3OctetDive.Bahamut))?.AttachLockonVfx(LockonId.MegaflareDive));
        clock.Add(OctetBahamutBarAt, () => DiveAt(bahamut, state.OctetDiveOf(UcobP3OctetDive.Bahamut), Actions.MegaflareDive, OctetDivesFollowFor));
        clock.Add(OctetTowerBarsAt, () => Towers(state.OctetTowers.Select(tower => 45f * (int)tower)
            .Select(bearing => (Compass(OctetTowerRadius, bearing), bearing)), OctetStrikeAfter));
        clock.Add(OctetMarkersAt, () => Lockon(state.OctetMarked, LockonId.MegaflareStack));
        clock.Add(OctetTwintaniaMarkerAt, () => LivingOrNext(state.OctetDiveOf(UcobP3OctetDive.Twintania))?.AttachLockonVfx(LockonId.TwistingDive));
        clock.Add(OctetTwintaniaBarAt, () => DiveAt(twintania, state.OctetDiveOf(UcobP3OctetDive.Twintania), Actions.TwistingDive, OctetDivesFollowFor));
        clock.Add(OctetStackAt, () => MegaflareStack(state.OctetStackOn,
            state.OctetTankLimitBreak3 ? Actions.MegaflareStackUnderTankLimitBreak3 : Actions.MegaflareStack));
        clock.Add(OctetTwistersAt, () => twisters.Drop(world, Living(state.OctetTwisters)));
        clock.Add(OctetBahamutWarpsNorthAt, () =>
        {
            bahamut?.TeleportTo(OnTheRim(Geometry.P3RimRadius, 0f));
            bahamut?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        clock.Add(OctetBahamutGoesUpAt, () => bahamut?.PlayActionTimeline(TimelineId.BahamutGoesUp));
        clock.Add(OctetEndsAt, () => { });
    }

    private (Placement Bahamut, Placement Nael, Placement Twintania) OctetSpots()
        => (OnTheRim(Geometry.P3RimRadius, 45f * state.OctetSpotOf(UcobP3Flier.Bahamut)),
            OnTheRim(Geometry.P3RimRadius, 45f * state.OctetSpotOf(UcobP3Flier.Nael)),
            OnTheRim(Geometry.P3RimRadius, 45f * state.OctetSpotOf(UcobP3Flier.Twintania)));

    // UNVERIFIED: that they show in no enemy list.
    private void SpawnDragons()
    {
        dragons.Clear();
        for (var spot = 0; spot < state.OctetRim.Count; spot++)
        {
            if (DragonOf(state.OctetRim[spot]) is not { } kind) continue;
            dragons[spot] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: DragonBase(kind),
                NameId: DragonName(kind),
                Level: UcobConstants.Level,
                Targetable: false,
                EnemyList: EnemyListMode.Never,
                Visibility: SpawnVisibility.Visible,
                Placement: OnTheRim(Geometry.P3RimRadius, 45f * spot)));
        }
    }

    private SimEnemy? DragonOn(int spot) => dragons.GetValueOrDefault(spot);

    // The dragon turns to its player as its bar starts and holds that line.
    private void Cauterize(int spot, PartyRole seat)
    {
        if (DragonOn(spot) is not { } dragon || DragonOf(state.OctetRim[spot]) is not { } kind) return;
        var baiter = LivingOrNext(seat);
        if (baiter is not null) dragon.Face(baiter.Position with { Y = 0f });
        dragon.Cast(Actions.Cauterize((int)kind, baiter));
    }

    public static UcobDragon? DragonOf(UcobP3Flier flier) => flier switch
    {
        UcobP3Flier.Firehorn => UcobDragon.Firehorn,
        UcobP3Flier.Iceclaw => UcobDragon.Iceclaw,
        UcobP3Flier.Thunderwing => UcobDragon.Thunderwing,
        UcobP3Flier.TailOfDarkness => UcobDragon.TailOfDarkness,
        UcobP3Flier.FangOfLight => UcobDragon.FangOfLight,
        _ => null,
    };

    private static uint DragonBase(UcobDragon kind) => kind switch
    {
        UcobDragon.Firehorn => BNpcBaseId.Firehorn,
        UcobDragon.Iceclaw => BNpcBaseId.Iceclaw,
        UcobDragon.Thunderwing => BNpcBaseId.Thunderwing,
        UcobDragon.TailOfDarkness => BNpcBaseId.TailOfDarkness,
        _ => BNpcBaseId.FangOfLight,
    };

    private static uint DragonName(UcobDragon kind) => kind switch
    {
        UcobDragon.Firehorn => BNpcNameId.Firehorn,
        UcobDragon.Iceclaw => BNpcNameId.Iceclaw,
        UcobDragon.Thunderwing => BNpcNameId.Thunderwing,
        UcobDragon.TailOfDarkness => BNpcNameId.TailOfDarkness,
        _ => BNpcNameId.FangOfLight,
    };
}
