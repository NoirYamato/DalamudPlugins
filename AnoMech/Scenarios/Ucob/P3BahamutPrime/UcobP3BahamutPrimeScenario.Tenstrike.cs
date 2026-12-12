using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

// Tenstrike: Bahamut stays where his tank held him as he turns untargetable, Nael and Twintania leave, and Twintania,
// unseen in the middle, casts Generate twice on the same three players, an oviform for each homing on its player;
// eight single Meteor Streams a second apart, on the DPS, then the healers, then the tanks; Earth Shakers on four
// players, then on the other four; he turns targetable in the middle.
public sealed partial class UcobP3BahamutPrimeScenario
{
    public const float TenstrikeTheyGoAt = TS + 7.0f;
    // Each Generate's oviforms come out here, their markers 0.19 s and Twintania's bar 0.28 s later.
    public static readonly IReadOnlyList<float> TenstrikeGeneratesAt = [TS + 8.06f, TS + 12.21f];
    public static readonly IReadOnlyList<float> TenstrikeMeteorsAt =
        [TS + 12.25f, TS + 13.28f, TS + 14.25f, TS + 15.28f, TS + 16.26f, TS + 17.27f, TS + 18.26f, TS + 19.26f];
    public static readonly IReadOnlyList<float> TenstrikeShakerMarkersAt = [TS + 20.20f, TS + 25.38f];
    public static readonly IReadOnlyList<float> TenstrikeShakersAt = [TS + 25.47f, TS + 30.48f];
    public const float TenstrikeTargetable = TS + 25.38f;

    // Oviforms left unhatched go, as the first set's leftovers did 24.4 s in. UNVERIFIED for the second set's.
    private const float TenstrikeOviformsGoAt = TS + 24.4f;

    private void Tenstrike()
    {
        world.Events.Add(TS, () => TrioBar(ActionId.TenstrikeTrio));
        world.Events.Add(TS + TrioUntargetableAfter, HeLeavesHisTank);
        world.Events.Add(TenstrikeTheyGoAt, () =>
        {
            TheyLeave();
            twintania = SpawnUnseenTwintania();
        });
        foreach (var at in TenstrikeGeneratesAt)
            world.Events.Add(at, () =>
            {
                if (twintania is { } her) hatches.Generate(world, her, Living(state.TenstrikeHatches).ToList());
            });
        for (var meteor = 0; meteor < TenstrikeMeteorsAt.Count; meteor++)
        {
            var seat = state.TenstrikeMeteors[meteor];
            world.Events.Add(TenstrikeMeteorsAt[meteor], () => MeteorStream(seat));
        }
        world.Events.Add(TenstrikeShakerMarkersAt[0], () => Lockon(state.TenstrikeShakers, LockonId.EarthShaker));
        world.Events.Add(TenstrikeOviformsGoAt, hatches.FadeAll);
        world.Events.Add(TenstrikeTargetable, () => BackToTheMiddle(PartyRole.OffTank));
        world.Events.Add(TenstrikeShakerMarkersAt[1], () => Lockon(state.TenstrikeSecondShakers, LockonId.EarthShaker));
        world.Events.Add(TenstrikeShakersAt[0], () => EarthShakers(state.TenstrikeShakers));
        world.Events.Add(TenstrikeShakersAt[1], () => EarthShakers(state.TenstrikeSecondShakers));
    }

    // UNVERIFIED: that she is unseen.
    private SimEnemy? SpawnUnseenTwintania()
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Twintania,
            NameId: BNpcNameId.Twintania,
            Level: UcobConstants.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.InvisibleHelper,
            Placement: new Placement(Vector3.Zero, HeadingTo(180f))));
}
