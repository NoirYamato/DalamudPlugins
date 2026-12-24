using System;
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
    private const float FireFadesAt = 143.10f;
    private const float IceFadesAt = 143.27f;
    private const float CometShowsAfter = 0.7f;
    private const float CometIsLostAfter = 1.14f;
    private const float LinkedCometsBurstAfter = 3.23f;
    private const float CometsAreGoneAt = 152.06f;
    private const float PreysTooCloseUnder = 135f;
    private const float PreyRunsRound = 142f;
    private const float PreyRunsOut = 19.5f;

    private SimEnemy? inHisPlace;
    private readonly List<Comet> comets = [];
    private bool preysBeganTooClose;

    private sealed class Comet(SimEnemy actor, Vector3 position)
    {
        public SimEnemy Actor { get; } = actor;
        public Vector3 Position { get; } = position;
        public bool Lit { get; set; }
    }

    private static IEnumerable<(DsrActor Knight, Placement At)> MeteorPlaces()
    {
        yield return (DsrKnights.Charibert, AtFacingTheMiddle(0f, P2Geometry.MeteorKnightsOut));
        yield return (DsrKnights.Noudenet, AtFacingTheMiddle(90f, P2Geometry.MeteorKnightsOut));
        yield return (DsrKnights.Hermenost, AtFacingTheMiddle(180f, P2Geometry.MeteorKnightsOut));
        yield return (DsrKnights.Haumeric, AtFacingTheMiddle(270f, P2Geometry.MeteorKnightsOut));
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
        clock.Add(120.72f, () => TakesHisPlace(SpawnVisibility.HiddenUntilShown));
        clock.Add(121.06f, () => Warps.Play(world, inHisPlace, P2TimelineId.TakesThordansPlace));
        clock.Add(121.56f, () => DsrKnights.Hermenost.Says(P2Yell.YourJudgmentIsNigh));
        clock.Add(121.61f, () => DsrKnights.Noudenet.Says(KnightYell.HeavensRainDeath));
        clock.Add(121.65f, () => DsrKnights.Charibert.Says(KnightYell.IntoAsh));
        clock.Add(121.70f, () => DsrKnights.Haumeric.Says(P2Yell.BeFrozen));
        clock.Add(121.59f, () =>
        {
            foreach (var member in state.Prey.Order().Select(world.Party.Living).OfType<SimCharacter>())
            {
                member.AttachLockonVfx(P2LockonId.Prey);
                member.AddStatus(P2StatusId.Prey, PreyLasts);
            }
        });

        clock.Add(121.64f, () =>
        {
            Here(DsrKnights.Hermenost)?.Cast(P2ActionId.FirstConviction, animationLock: 1.1f);
            foreach (var tower in state.Towers)
                Here(DsrKnights.Hermenost)?.CastFromHelper(DsrP2Actions.FirstConvictionTower, at: new Placement(tower.Position, 0f));
        });
        clock.Add(121.68f, () => Here(DsrKnights.Noudenet)?.Cast(P2ActionId.HolyComet, animationLock: 1.1f));
        clock.Add(121.73f, () =>
        {
            Here(DsrKnights.Charibert)?.Cast(P2ActionId.HeavensStake, animationLock: 1.1f);
            foreach (var corner in Corners)
                Here(DsrKnights.Charibert)?.CastFromHelper(DsrP2Actions.HeavensStakeCircle, at: new Placement(At(corner, CornersOut), 0f));
            Here(DsrKnights.Charibert)?.CastFromHelper(DsrP2Actions.HeavensStakeDonut, at: InTheMiddleFacingSouth);
        });
        clock.Add(121.77f, () => Here(DsrKnights.Haumeric)?.Cast(P2ActionId.HiemalStorm, animationLock: 1.1f));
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
            foreach (var member in UnderHiemalStorm()) Here(DsrKnights.Haumeric)?.CastFromHelper(DsrP2Actions.HiemalStormHit, member);
            var preys = state.Prey.Select(world.Party.Living).OfType<SimCharacter>().Select(member => DegreesOf(member.Position)).ToList();
            preysBeganTooClose = preys.Count == 2 && Math.Abs(Turn(preys[0], preys[1])) < PreysTooCloseUnder;
        });

        clock.Add(130.77f, () => WarpsIn(DsrKnights.Grinnaux));
        clock.Add(130.76f, () => Leaves(DsrKnights.Charibert));
        clock.Add(130.88f, () => Leaves(DsrKnights.Haumeric));
        clock.Add(135.72f, () => Leaves(DsrKnights.Noudenet));
        for (var wave = 0; wave < CometsAppearAt.Count; wave++)
        {
            var which = wave;
            clock.Add(CometsAppearAt[wave], () => CometsFall(which));
        }
        clock.Add(CometsAreGoneAt, () =>
        {
            foreach (var comet in comets) comet.Actor.Despawn();
            comets.Clear();
        });

        clock.Add(136.00f, () =>
        {
            Here(DsrKnights.Hermenost)?.Cast(P2ActionId.SecondConviction, animationLock: 1.1f);
            for (var way = 0; way < 8; way++)
                Here(DsrKnights.Hermenost)?.CastFromHelper(DsrP2Actions.SecondConvictionTower,
                    at: new Placement(At(way * 45f, P2Geometry.SecondTowersOut), 0f));
        });
        clock.Add(140.05f, () => Here(DsrKnights.Grinnaux)?.Cast(DsrActions.FaithUnmoving));
        clock.Add(FireFadesAt, puddles.FireFades);
        clock.Add(IceFadesAt, puddles.IceFades);
        clock.Add(146.14f, () => Leaves(DsrKnights.Grinnaux));
        clock.Add(150.20f, () => Leaves(DsrKnights.Hermenost));
        clock.Add(128.04f, () =>
        {
            thordan?.FadeOut();
            thordan = null;
            state.Thordan = null;
        });
    }

    private List<SimCharacter> UnderHiemalStorm()
        => DsrP2KingThordanState.PreyGroup(state.HiemalOn).Select(world.Party.Living).OfType<SimCharacter>().ToList();

    // One at each Prey's feet, both at the other's once one of them is down.
    private void CometsFall(int wave)
    {
        var marked = state.Prey.Order().Select(world.Party.Living).ToList();
        if (marked.OfType<SimCharacter>().FirstOrDefault() is not { } left) return;
        foreach (var member in marked) CometFalls((member ?? left).Position with { Y = 0f }, wave);
    }

    // One that lands within reach of another sets both off, its own drop's too. Each bursts once, and one that has still
    // sets off the next.
    private void CometFalls(Vector3 at, int wave)
    {
        if (SpawnComet(at, SpawnVisibility.HiddenUntilPopIn) is not { } fallen) return;
        state.Comets.Add((at, wave));
        var actor = fallen.Actor;
        world.Events.Add(CometShowsAfter, () => Warps.OnceThere(world, actor, () => actor.ActorControl.PopIn(0)));
        world.Events.Add(CometIsLostAfter, () => actor.SetTargetable(false));
        world.Events.Add(CometLandsAfter, () => actor.Cast(DsrP2Actions.HolyCometLands));
        var linked = comets.Where(other => Vector3.Distance(other.Position, at) <= P2Geometry.CometsLinkWithin).ToList();
        if (linked.Count < 2) return;
        foreach (var comet in linked.Where(comet => !comet.Lit))
        {
            comet.Lit = true;
            world.Events.Add(LinkedCometsBurstAfter, () => comet.Actor.Cast(preysBeganTooClose ? DsrP2Actions.HolyImpactBetweenThePreys : DsrP2Actions.HolyImpact));
        }
    }

    private Comet? SpawnComet(Vector3 at, SpawnVisibility visibility)
    {
        if (world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: P2BNpcBaseId.HolyComet,
                NameId: P2BNpcNameId.HolyComet,
                Level: Level,
                Targetable: visibility == SpawnVisibility.HiddenUntilPopIn,
                EnemyList: EnemyListMode.Never,
                Visibility: visibility,
                Placement: new Placement(at, 0f))) is not { } actor) return null;
        var comet = new Comet(actor, at);
        comets.Add(comet);
        return comet;
    }

    // Stands at the edge where he went, on nobody's list, until he has prayed there again.
    private void TakesHisPlace(SpawnVisibility visibility)
        => inHisPlace = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P2BNpcBaseId.TakesThordansPlace,
            NameId: BNpcNameId.Unnamed,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Visibility: visibility,
            Placement: P2Geometry.ThordanAtTheEdge,
            Appearance: Natives.Data.BNpcBase(P2BNpcBaseId.TakesThordansPlace)?.Looks));

    // Seven behind each Prey, from its own cardinal most of the way to the one across.
    private void TheCometsStillLie()
    {
        var cardinals = DsrP2KingThordanState.CardinalsFor(state.Prey);
        foreach (var role in state.Prey.Order())
            for (var drop = 0; drop < CometsAppearAt.Count; drop++)
                SpawnComet(At(cardinals[role] * 90f + PreyRunsRound * drop / (CometsAppearAt.Count - 1), PreyRunsOut), SpawnVisibility.Visible);
    }
}
