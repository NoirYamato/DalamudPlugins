using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

// Heavensfall: the three on adjacent rim spots in a rolled order, facing the middle. Bahamut's and Twintania's dive
// markers on two players, each dive aimed at its player as its bar starts and following them a moment; twisters under
// four players; eight towers round the rim, any left empty bringing Megaflare Strike; Nael's Heavensfall bar, then
// Ragnarok's knockback from the middle; Megaflare's puddles where four players stand; Thermionic Burst's eight pairs of
// cones from the middle, the first square to Nael and each next turning 22.5 degrees the rolled way, so that every
// stretch of floor is struck once; three Hypernovas; the Fireball's marker, and Twintania's Fireball on it; he comes
// back to the middle.
public sealed partial class UcobP3BahamutPrimeScenario
{
    public const float HeavensfallMarkersAt = H + 8.25f;
    public const float HeavensfallDiveBarsAt = H + 8.38f;
    public const float HeavensfallTwistersAt = H + 13.31f;
    public const float HeavensfallTowerBarsAt = H + 14.36f;
    public const float HeavensfallBarAt = H + 14.86f;
    public const float HeavensfallPuddleBarsAt = H + 15.37f;
    public const float HeavensfallKnockbackAt = H + 19.95f;
    public static readonly IReadOnlyList<float> ThermionicBurstBarsAt =
        [H + 23.96f, H + 25.98f, H + 26.51f, H + 27.05f, H + 27.59f, H + 28.12f, H + 28.65f, H + 29.19f];
    public static readonly IReadOnlyList<float> HeavensfallHypernovasAt = [H + 25.55f, H + 27.13f, H + 28.73f];
    public const float HeavensfallFireballMarkerAt = H + 29.66f;
    public const float HeavensfallTargetable = H + 33.62f;
    public const float HeavensfallFireballAt = H + 34.77f;

    // A dive follows its player for this long after its bar starts, then holds its line.
    public const float HeavensfallDivesFollowFor = 0.43f;
    public const float ThermionicBurstLandsAfter = 3.0f;
    public const float HeavensfallTowerRadius = 22f;
    public const float HeavensfallStrikeAfter = 1.13f;
    public const float HeavensfallSlotDegrees = 22.5f;

    // Ragnarok's knockback is the one Nael's phase opens with: the party lined up 6 to 10 y out stood 20 to 21.5 y out
    // after it, walking with it.
    public const float HeavensfallPush = 10f;

    // UNVERIFIED: when Nael and Twintania leave.
    private const float HeavensfallTheyLeaveAt = H + 36f;

    private void Heavensfall()
    {
        Trio(H, ActionId.HeavensfallTrio, HeavensfallSpots, HeavensfallTheyLeaveAt);
        var naelBearing = 45f * (int)state.HeavensfallNaelSpot;
        world.Events.Add(HeavensfallMarkersAt, () =>
        {
            if (LivingOrNext(state.HeavensfallDives[0]) is { } his) his.AttachLockonVfx(LockonId.MegaflareDive);
            if (LivingOrNext(state.HeavensfallDives[1]) is { } hers) hers.AttachLockonVfx(LockonId.TwistingDive);
        });
        world.Events.Add(HeavensfallDiveBarsAt, () =>
        {
            DiveAt(bahamut, state.HeavensfallDives[0], Actions.MegaflareDive, HeavensfallDivesFollowFor);
            DiveAt(twintania, state.HeavensfallDives[1], Actions.TwistingDive, HeavensfallDivesFollowFor);
        });
        world.Events.Add(HeavensfallTwistersAt, () => twisters.Drop(world, Living(state.HeavensfallTwisters)));
        world.Events.Add(HeavensfallTowerBarsAt, () => Towers(state.HeavensfallTowers.Select(slot => HeavensfallTowerBearing(naelBearing, slot))
            .Select(bearing => (Compass(HeavensfallTowerRadius, bearing), bearing)), HeavensfallStrikeAfter));
        world.Events.Add(HeavensfallBarAt, () => nael?.Cast(Actions.HeavensfallBar));
        world.Events.Add(HeavensfallPuddleBarsAt, () => MegaflarePuddles(state.HeavensfallPuddles));
        world.Events.Add(HeavensfallKnockbackAt, () => ragnarok?.Cast(Actions.Heavensfall(HeavensfallPush)));
        for (var pair = 0; pair < ThermionicBurstBarsAt.Count; pair++)
        {
            var bearing = ThermionicBurstBearing(naelBearing, state.HeavensfallTurn, pair);
            world.Events.Add(ThermionicBurstBarsAt[pair], () =>
            {
                foreach (var heading in new[] { bearing, bearing + 180f })
                    ragnarok?.CastFromHelper(Actions.ThermionicBurst, at: new Placement(Vector3.Zero, HeadingTo(heading)));
            });
        }
        for (var nova = 0; nova < HeavensfallHypernovasAt.Count; nova++)
        {
            var seat = state.HeavensfallHypernovas[nova];
            world.Events.Add(HeavensfallHypernovasAt[nova], () => Hypernova(seat));
        }
        SimCharacter? fireball = null;
        world.Events.Add(HeavensfallFireballMarkerAt, () =>
        {
            fireball = LivingOrNext(state.HeavensfallFireball);
            fireball?.AttachLockonVfx(LockonId.Fireball);
        });
        world.Events.Add(HeavensfallTargetable, () => BackToTheMiddle(PartyRole.OffTank));
        world.Events.Add(HeavensfallFireballAt, () =>
        {
            if (fireball is not { } target || !target.IsAlive()) target = LivingOrNext(state.HeavensfallFireball);
            if (twintania is { } her && target is not null) her.Cast(Actions.HeavensfallFireball, target);
        });
    }

    private (Placement Bahamut, Placement Nael, Placement Twintania) HeavensfallSpots()
        => (OnTheRim(Geometry.P3RimRadius, state.HeavensfallBearingOf(UcobP3Boss.Bahamut)),
            OnTheRim(Geometry.P3RimRadius, state.HeavensfallBearingOf(UcobP3Boss.Nael)),
            OnTheRim(Geometry.P3RimRadius, state.HeavensfallBearingOf(UcobP3Boss.Twintania)));

    public static float HeavensfallTowerBearing(float naelBearing, int slot) => naelBearing + HeavensfallSlotDegrees * slot;

    // The pair's first cone: square to Nael, then 22.5 degrees further the rolled way each pair.
    public static float ThermionicBurstBearing(float naelBearing, UcobP3Turn turn, int pair)
        => naelBearing + 90f + (turn == UcobP3Turn.Clockwise ? 1f : -1f) * HeavensfallSlotDegrees * pair;

    // The dive's bar aimed at its player, following them for `followFor`, its line held from then on.
    private void DiveAt(SimEnemy? diver, PartyRole seat, Core.EnemyActions.EnemyAction dive, float followFor)
    {
        if (diver is not { } him || LivingOrNext(seat) is not { } target) return;
        him.Face(target.Position with { Y = 0f });
        him.Cast(dive);
        if (followFor <= 0f) return;
        const float step = 0.1f;
        for (var at = step; at < followFor + step / 2f; at += step)
        {
            var when = System.MathF.Min(at, followFor);
            world.Events.Add(when, () =>
            {
                if (target.IsAlive() && him.IsCasting) him.Face(target.Position with { Y = 0f });
            });
        }
    }
}
