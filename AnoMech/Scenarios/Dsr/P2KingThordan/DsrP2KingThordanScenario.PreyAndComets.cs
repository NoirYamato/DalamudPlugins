using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// Sanctity of the Ward's second half: Prey on two of one role group, Ser Charibert's fire, Ser Haumeric's ice, eight
// towers, seven Holy Comets at each Prey's feet, Ser Grinnaux's push and eight towers more.
public sealed partial class DsrP2KingThordanScenario
{
    private const float PreyLasts = 23f;
    private const float PuddlesFadeAt = 143.06f;
    private const float CometShowsAfter = 0.7f;
    private const float CometIsLostAfter = 1.14f;
    private const float CometsLinkAfter = 0.4f;
    private const float CometsFadeAt = 150.90f;

    private readonly List<(SimEnemy Actor, Vector3 Position, int Wave)> comets = [];

    private static IEnumerable<(DsrKnight Knight, Placement At)> MeteorPlaces()
    {
        yield return (DsrKnights.Charibert, AtFacingTheMiddle(0f, P2Geometry.MeteorKnightsOut));
        yield return (P2Knights.Noudenet, AtFacingTheMiddle(90f, P2Geometry.MeteorKnightsOut));
        yield return (P2Knights.Hermenost, AtFacingTheMiddle(180f, P2Geometry.MeteorKnightsOut));
        yield return (P2Knights.Haumeric, AtFacingTheMiddle(270f, P2Geometry.MeteorKnightsOut));
    }

    private static readonly IReadOnlyList<float> Corners = [45f, 135f, 225f, 315f];
    private static readonly float CornersOut = P2Geometry.FireOut * float.Sqrt(2f);

    private void PreyAndComets()
    {
        clock.Add(119.53f, () => thordan?.BattleTalk(P2BattleTalk.OAscalon, 5000));
        clock.Add(119.64f, () =>
        {
            thordan?.SetVisibleInEnemyList(false);
            thordan?.PlayActionTimeline(P2TimelineId.ThordanLeaves);
        });
        clock.Add(121.56f, () => P2Knights.Hermenost.Says(P2Yell.YourJudgmentIsNigh));
        clock.Add(121.61f, () => P2Knights.Noudenet.Says(P2Yell.HeavensRainDeath));
        clock.Add(121.65f, () => DsrKnights.Charibert.Says(P2Yell.IWillTurnYouIntoAsh));
        clock.Add(121.70f, () => P2Knights.Haumeric.Says(P2Yell.BeFrozen));
        clock.Add(121.59f, () =>
        {
            foreach (var member in state.Prey.Order().Select(Living).OfType<SimCharacter>())
            {
                member.AttachLockonVfx(P2LockonId.Prey);
                member.AddStatus(P2StatusId.Prey, PreyLasts);
            }
        });

        clock.Add(121.64f, () =>
        {
            Here(P2Knights.Hermenost)?.Cast(P2ActionId.FirstConviction, animationLock: 1.1f);
            foreach (var tower in state.Towers)
                Here(P2Knights.Hermenost)?.CastFromHelper(DsrP2Actions.FirstConvictionTower, at: new Placement(tower.Position, 0f));
        });
        clock.Add(121.68f, () => Here(P2Knights.Noudenet)?.Cast(P2ActionId.HolyComet, animationLock: 1.1f));
        clock.Add(121.73f, () =>
        {
            Here(DsrKnights.Charibert)?.Cast(P2ActionId.HeavensStake, animationLock: 1.1f);
            foreach (var corner in Corners)
                Here(DsrKnights.Charibert)?.CastFromHelper(DsrP2Actions.HeavensStakeCircle, at: new Placement(At(corner, CornersOut), 0f));
            Here(DsrKnights.Charibert)?.CastFromHelper(DsrP2Actions.HeavensStakeDonut, at: InTheMiddleFacingSouth);
        });
        clock.Add(121.77f, () => Here(P2Knights.Haumeric)?.Cast(P2ActionId.HiemalStorm, animationLock: 1.1f));
        clock.Add(129.11f, () =>
        {
            foreach (var corner in Corners) puddles.Fire(At(corner, CornersOut));
        });
        clock.Add(129.30f, () =>
        {
            foreach (var member in UnderHiemalStorm()) puddles.Ice(member.Position with { Y = 0f });
        });
        clock.Add(129.37f, () =>
        {
            foreach (var member in UnderHiemalStorm()) Here(P2Knights.Haumeric)?.CastFromHelper(DsrP2Actions.HiemalStormHit, member);
        });

        clock.Add(130.77f, () => WarpsIn(DsrKnights.Grinnaux));
        clock.Add(130.76f, () => Leaves(DsrKnights.Charibert));
        clock.Add(130.88f, () => Leaves(P2Knights.Haumeric));
        clock.Add(135.72f, () => Leaves(P2Knights.Noudenet));
        clock.Add(CometsAppearAt[0], comets.Clear);
        for (var wave = 0; wave < CometsAppearAt.Count; wave++)
        {
            var which = wave;
            clock.Add(CometsAppearAt[wave], () => CometsFall(which));
        }
        clock.Add(CometsFadeAt, () =>
        {
            foreach (var comet in comets) comet.Actor.FadeOut();
            comets.Clear();
        });

        clock.Add(136.00f, () =>
        {
            Here(P2Knights.Hermenost)?.Cast(P2ActionId.SecondConviction, animationLock: 1.1f);
            for (var way = 0; way < 8; way++)
                Here(P2Knights.Hermenost)?.CastFromHelper(DsrP2Actions.SecondConvictionTower,
                    at: new Placement(At(way * 45f, P2Geometry.SecondTowersOut), 0f));
        });
        clock.Add(140.05f, () => Here(DsrKnights.Grinnaux)?.Cast(DsrP2Actions.FaithUnmoving));
        clock.Add(PuddlesFadeAt, puddles.Fade);
        clock.Add(146.14f, () => Leaves(DsrKnights.Grinnaux));
        clock.Add(150.20f, () => Leaves(P2Knights.Hermenost));
        clock.Add(128.04f, () =>
        {
            thordan?.FadeOut();
            thordan = null;
            state.Thordan = null;
        });
    }

    private List<SimCharacter> UnderHiemalStorm()
        => DsrP2KingThordanState.PreyGroup(state.HiemalOn).Select(Living).OfType<SimCharacter>().ToList();

    // One at each Prey's feet, both at the other's once one of them is down.
    private void CometsFall(int wave)
    {
        var marked = state.Prey.Order().Select(Living).ToList();
        if (marked.OfType<SimCharacter>().FirstOrDefault() is not { } left) return;
        foreach (var member in marked) CometFalls((member ?? left).Position with { Y = 0f }, wave);
    }

    private void CometFalls(Vector3 at, int wave)
    {
        if (world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: P2BNpcBaseId.HolyComet,
                NameId: P2BNpcNameId.HolyComet,
                Level: Level,
                Targetable: true,
                EnemyList: EnemyListMode.Never,
                Visibility: SpawnVisibility.HiddenUntilPopIn,
                Placement: new Placement(at, 0f))) is not { } comet) return;
        var links = comets.Any(other => other.Wave != wave && Vector3.Distance(other.Position, at) <= P2Geometry.CometsLinkWithin);
        comets.Add((comet, at, wave));
        state.Comets.Add((at, wave));
        world.Events.Add(CometShowsAfter, () => DsrKnights.OnceThere(world, comet, () => comet.ActorControl.PopIn(0)));
        world.Events.Add(CometIsLostAfter, () => comet.SetTargetable(false));
        world.Events.Add(CometLandsAfter, () => comet.Cast(DsrP2Actions.HolyCometLands));
        if (links) world.Events.Add(CometsLinkAfter, () => DsrKnights.OnceThere(world, comet, () => comet.Cast(DsrP2Actions.HolyImpact)));
    }
}
