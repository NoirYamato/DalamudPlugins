using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P1TheVault;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// Strength of the Ward's second half, all of it laid out from where King Thordan lands: Ser Grinnaux's growing pools, the
// divers' Skyward Leaps on three, the stack under Thordan, the paladins' bashes at whoever holds their tethers and the
// six towers.
public sealed partial class DsrP2KingThordanScenario
{
    private const float BashLandsShortBy = 1f;
    private const float PoolGrowsBy = 7f;
    private const float RageHitsAt = 59.00f;

    private static readonly IReadOnlyList<float> PoolsGrowAt = [52.40f, 53.47f, 54.50f, 55.52f, 56.55f, 57.57f];
    private static readonly IReadOnlyList<float> LeapsAt = [58.49f, 58.51f, 58.53f];

    private readonly Dictionary<string, SimCharacter> bashed = [];
    private readonly List<SimCharacter> leapt = [];

    private IEnumerable<(DsrActor Knight, Placement At)> LeapPlaces()
    {
        yield return (DsrKnights.Adelphel, AtFacingTheMiddle(state.AdelphelAt, P2Geometry.PaladinsOut));
        yield return (DsrKnights.Janlenoux, AtFacingTheMiddle(state.JanlenouxAt, P2Geometry.PaladinsOut));
        yield return (DsrKnights.Grinnaux, AtFacingTheMiddle(state.GrinnauxAt, P2Geometry.GrinnauxOut));
        yield return (DsrKnights.Hermenost, AtFacingTheMiddle(state.HermenostAt, P2Geometry.LeapOut));
    }

    private void SkywardLeaps()
    {
        clock.Add(49.39f, () =>
        {
            leapt.Clear();
            leapt.AddRange(state.Leapt.Order().Select(world.Party.Living).OfType<SimCharacter>());
            foreach (var member in leapt) member.AttachLockonVfx(P2LockonId.SkywardLeap);
        });
        clock.Add(49.41f, () => DsrKnights.Grinnaux.Says(P2Yell.PrepareYourselves));
        Pools();
        ThordanJumps(49.61f, () => AtFacingTheMiddle(state.LandsAt, P2Geometry.LeapOut));
        clock.Add(51.25f, () =>
        {
            Here(DsrKnights.Hermenost)?.Cast(P2ActionId.Conviction, animationLock: 1.1f);
            foreach (var degrees in DsrP2KingThordanState.StrengthTowers)
                Here(DsrKnights.Hermenost)?.CastFromHelper(DsrP2Actions.ConvictionTower,
                    at: new Placement(At(state.LandsAt + degrees, P2Geometry.StrengthTowersOut), 0f));
        });
        clock.Add(52.71f, () =>
        {
            DsrKnights.Adelphel.Says(P2Yell.WithMeSerJanlenoux);
            DsrKnights.Janlenoux.Says(P2Yell.EverAndAlways);
        });
        clock.Add(52.81f, () => thordan?.Cast(P2ActionId.DragonsRage, animationLock: 1.1f));
        clock.Add(53.75f, () =>
        {
            state.AdelphelsTether = TetherFrom(DsrKnights.Adelphel, state.AdelphelTether, null);
            state.JanlenouxsTether = TetherFrom(DsrKnights.Janlenoux, state.JanlenouxTether, state.AdelphelsTether?.B);
        });
        TheDiversLeap();
        clock.Add(58.79f, () => DsrKnights.Grinnaux.Says(P2Yell.Gahahaha));
        ShieldBashes();
        // UNVERIFIED: that it goes at whoever is nearest him.
        clock.Add(RageHitsAt, () =>
        {
            if (thordan is not null && world.Party.Find.Closest(thordan.Position) is { } nearest) thordan.CastFromHelper(DsrP2Actions.DragonsRage, nearest);
        });
        clock.Add(59.82f, () => DsrKnights.Hermenost.Says(P2Yell.SurgingAether));
        clock.Add(60.59f, () =>
        {
            foreach (var knight in DivingKnights) Leaves(knight);
            Leaves(DsrKnights.Grinnaux);
        });
        ThordanJumps(61.94f, () => BackInTheMiddle);
    }

    // Each grows a yalm at a time while its bar runs, by a stack of Area of Influence Up on the helper that casts it.
    private void Pools()
    {
        clock.Add(49.48f, () =>
        {
            Here(DsrKnights.Grinnaux)?.Cast(P2ActionId.DimensionalCollapse, animationLock: 1.1f);
            foreach (var spot in state.Pools()) Here(DsrKnights.Grinnaux)?.CastFromHelper(DsrP2Actions.DimensionalCollapse, at: new Placement(spot, 0f));
        });
        foreach (var at in PoolsGrowAt)
            clock.Add(at, () =>
            {
                foreach (var pool in PoolHelpers()) pool.AddStatus(P2StatusId.AreaOfInfluenceUp, PoolGrowsBy);
            });
        clock.Add(59.55f, () =>
        {
            foreach (var helper in world.Children.OfType<SimEnemy>().ToList()) helper.RemoveStatus(P2StatusId.AreaOfInfluenceUp);
        });
    }

    private List<SimEnemy> PoolHelpers()
        => world.Children.OfType<SimEnemy>().Where(enemy => enemy.CastActionId == P2ActionId.DimensionalCollapsePool).ToList();

    private SimTether? TetherFrom(DsrActor knight, PartyRole role, SimCharacter? taken)
    {
        if (Here(knight) is not { } paladin) return null;
        var spared = PerRole.All.Where(seat => !seat.IsTank() && !state.Leapt.Contains(seat)).Select(world.Party.Living);
        var first = new[] { world.Party.Living(role) }.Concat(spared).Concat(PerRole.All.Select(world.Party.Living)).FirstOrDefault(member => member is not null && member != taken);
        return first is null ? null : world.Tether(paladin, new OneEach(End.Passable(first), WithoutATether), P2TetherId.HolyShieldBash).SetAutoFaceTarget(true);
    }

    private List<SimCharacter> WithoutATether()
    {
        var holders = new[] { state.AdelphelsTether, state.JanlenouxsTether }.Where(tether => tether is { IsActive: true }).Select(tether => tether!.B).ToList();
        return PerRole.All.Select(world.Party.Living).OfType<SimCharacter>().Where(member => !holders.Contains(member)).ToList();
    }

    // Passes to whoever steps into the line, looking past whoever holds the other paladin's: the tanks run through each
    // other's to cross over, and the first two holders stand on one spot. UNVERIFIED: that nobody can be made to take both.
    private sealed class OneEach(DynamicEnd passes, Func<List<SimCharacter>> withoutOne) : DynamicEnd
    {
        public override SimCharacter? Resolve(SimCharacter? self, SimCharacter? other, TetherContext ctx)
            => passes.Resolve(self, other, ctx with { Party = new CharacterFind<SimCharacter>(withoutOne()) });
    }

    private void TheDiversLeap()
    {
        clock.Add(58.31f, () =>
        {
            for (var i = 0; i < DivingKnights.Count && i < leapt.Count; i++)
                if (leapt[i].IsAlive() && DivingKnights[i].Spawn(world, leapt[i].Placement(), enemyList: EnemyListMode.Manual) is { } diver)
                    knights[DivingKnights[i].Name] = diver;
        });
        for (var i = 0; i < LeapsAt.Count; i++)
        {
            var which = i;
            clock.Add(LeapsAt[i], () =>
            {
                if (which >= leapt.Count || Here(DivingKnights[which]) is not { } diver) return;
                Warps.OnceThere(world, diver, () =>
                {
                    if (leapt[which].IsAlive()) diver.Cast(DsrP2Actions.SkywardLeap, leapt[which]);
                });
            });
        }
    }

    // One of them hits three or four times, the other likewise, or both six times.
    private void ShieldBashes()
    {
        clock.Add(58.86f, () =>
        {
            Bash(DsrKnights.Adelphel, state.AdelphelsTether);
            Bash(DsrKnights.Janlenoux, state.JanlenouxsTether);
            state.AdelphelsTether = null;
            state.JanlenouxsTether = null;
        });
        clock.Add(59.57f, () =>
        {
            AtTheBashed(DsrKnights.Adelphel, (paladin, holder, facing) => paladin.CastFromHelper(DsrP1Actions.HolyShieldBashCone, holder, at: facing));
            AtTheBashed(DsrKnights.Janlenoux, (paladin, holder, facing) => paladin.CastFromHelper(DsrP1Actions.HolyShieldBashCone, holder, at: facing));
        });
        clock.Add(60.95f, () =>
        {
            Here(DsrKnights.Adelphel)?.Cast(ActionId.HolyBladedance, animationLock: 3.6f);
            Here(DsrKnights.Janlenoux)?.Cast(ActionId.HolyBladedance, animationLock: 3.6f);
        });
        var (first, his, theOthers) = state.Bladedance == DsrP2Bladedance.Short ? (61.88f, 3, 4) : (62.30f, 6, 6);
        for (var hit = 0; hit < his; hit++) BladedanceHit(DsrKnights.Adelphel, first + hit * BladedanceEvery);
        for (var hit = 0; hit < theOthers; hit++) BladedanceHit(DsrKnights.Janlenoux, first + hit * BladedanceEvery);
    }

    private const float BladedanceEvery = 0.45f;

    // Aimed at a floored tank, so a run that starts past the bash has none.
    private void BladedanceHit(DsrActor knight, float at) => clock.Add(at, () =>
        AtTheBashed(knight, (paladin, holder, facing) => paladin.CastFromHelper(DsrP1Actions.HolyBladedanceHit, holder, at: facing)));

    private void AtTheBashed(DsrActor knight, Action<SimEnemy, SimCharacter, Placement> act)
    {
        if (Here(knight) is { } paladin && bashed.TryGetValue(knight.Name, out var holder) && holder.IsAlive())
            act(paladin, holder, paladin.Placement().Face(holder.Position));
    }

    private void Bash(DsrActor knight, SimTether? tether)
    {
        if (Here(knight) is not { } paladin) return;
        var holder = tether?.B is { } held && held.IsAlive() ? held : world.Party.Find.Closest(paladin.Position);
        tether?.Despawn();
        if (holder is null) return;
        bashed[knight.Name] = holder;
        var away = paladin.Position - holder.Position;
        var tooClose = away.Length() < P2Geometry.BashKillsUnder && !TankPresses.InvulnerabilityUp(holder);
        var lands = new Placement(BashLands(paladin.Position, holder.Position), 0f).Face(holder.Position);
        paladin.Cast(tooClose ? DsrP2Actions.HolyShieldBashTooClose : DsrP2Actions.HolyShieldBash, holder);
        clock.Add(clock.Now + LandsAfter, () => paladin.SetPosition(lands));
    }

    private static Vector3 BashLands(Vector3 from, Vector3 holder)
    {
        var away = from - holder;
        return away.Length() <= BashLandsShortBy ? from : holder + Vector3.Normalize(away) * BashLandsShortBy;
    }
}
