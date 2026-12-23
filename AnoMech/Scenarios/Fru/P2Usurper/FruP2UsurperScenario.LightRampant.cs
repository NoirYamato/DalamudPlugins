using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P2LightRampant;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2LightRampant.FruP2LightRampantState;
using Actions = AnoMech.Scenarios.Fru.FruActions;
using P2Actions = AnoMech.Scenarios.Fru.P2Usurper.FruP2Actions;

namespace AnoMech.Scenarios.Fru.P2Usurper;

// Light Rampant, upstream's scenario's timeline and rules on the phase's clock: its 0 falls at 124.85, as the Usurper
// sets off for the middle. Then the House of Light from the middle at everyone.
public sealed partial class FruP2UsurperScenario
{
    public const float LightRampantAt = 124.85f;

    private const float HammerPuddleShowsAfterHammer = 0.95f;
    private const float HammerPuddleArmsAfterShowing = 1.5f;
    private const float HammerPuddleFadesAfterShowing = 9.7f;
    private const float HammerPuddleLastsAfterShowing = 12.85f;
    // Curse chains stretched shorter than this snap. UNVERIFIED: retail's limit lies between 23 and 25.7.
    private const float CurseMinLength = 25f;

    // Where the helpers stand, which cast from there until something moves them.
    private static readonly Placement[] HelperRests =
    [
        new(new(14.14f, 0, 14.14f), -2.79f), new(new(14.14f, 0, 14.14f), -2.07f),
        new(new(14.14f, 0, 14.14f), 2.83f), new(new(14.14f, 0, 14.14f), -1.06f),
        new(new(-14.14f, 0, 14.14f), 1.57f), new(new(-14.14f, 0, 14.14f), -3.10f),
        new(new(-14.14f, 0, 14.14f), 3.09f), new(new(-14.14f, 0, 14.14f), 2.19f),
    ];
    // The tower each of the first six helpers takes for Bright Hunger.
    private static readonly int[] HelperTowers = [0, 3, 1, 5, 2, 4];
    // Each tower's MapEffect slot, counted clockwise from the north one.
    private static readonly byte[] TowerSlotOffsets = [5, 3, 1, 4, 0, 2];
    private const int HammerHelper = 6;

    private readonly List<SimEnemy?>[] orbs = [[], []];
    private readonly List<SimTether> links = [];
    // The chained players in the order the chains go on, each linked to the next and the last to the first.
    private readonly List<PartyRole> loop = [];
    private readonly FruHolyPuddles hammerPuddles = new();
    private readonly List<MapEffectTower> towers = [];
    private MapEffectTower? centerTower;

    private FruP2LightRampantState Rampant => state.LightRampant;

    private void ResetLightRampant()
    {
        foreach (var wave in orbs) wave.Clear();
        links.Clear();
        loop.Clear();
        hammerPuddles.Clear();
        towers.Clear();
        centerTower = null;
    }

    private void LightRampant()
    {
        clock.Add(126.58f, () => TakesHerTarget(follow: false));
        clock.Add(126.58f, () => usurper?.KeepFacing(null));
        clock.Add(126.58f, () => usurper?.Cast(ActionId.Unnamed, Vector3.Zero, animationLock: 1.1f));
        clock.Add(127.64f, () => usurper?.SetPosition(new Placement(Vector3.Zero, MathF.PI)));
        clock.Add(127.85f, () => usurper?.Cast(P2Actions.LightRampant));
        clock.Add(127.85f, () => usurper?.VoiceLine(VoiceLineId.LightRampant));
        clock.Add(133.60f, LoopTheUnmarkedFromWhereTheyStand);
        clock.Add(133.60f, AssignDebuffs);
        clock.Add(133.60f, () => Chain(StatusId.ChainsOfEverlastingLight, TetherId.ChainsOfEverlastingLight, CursesAt - 8.75f));
        clock.Add(135.85f, () => usurper?.SetTargetable(false));
        clock.Add(135.85f, ShowTowers);
        clock.Add(135.95f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        for (var wave = 0; wave < HammerWaves; wave++)
        {
            var w = wave;
            var showsAt = LightRampantAt + HammerAt(w) + HammerPuddleShowsAfterHammer;
            clock.Add(LightRampantAt + HammerAt(w) - FruHolyPuddles.SnapshotBeforeHit, SnapshotHammerTargets);
            clock.Add(LightRampantAt + HammerAt(w), () => LuminousHammer(w));
            clock.Add(showsAt, () => hammerPuddles.Show(world, w));
            clock.Add(showsAt + HammerPuddleFadesAfterShowing, () => hammerPuddles.Fade(w));
            clock.Add(showsAt + HammerPuddleLastsAfterShowing, () => hammerPuddles.Remove(w));
        }
        clock.Add(LightRampantAt + CursesAt, () => Chain(StatusId.CurseOfEverlastingLight, TetherId.CurseOfEverlastingLight, CursesEndAt - CursesAt)
            .ForEach(curse => curse.BreaksWhen(t => t.StretchLt(CurseMinLength))));
        clock.Add(LightRampantAt + TowerAt, BrightHunger);
        clock.Add(144.45f, () => SpawnOrbs(first: true));
        clock.Add(147.28f, () => SpawnOrbs(first: false));
        clock.Add(147.28f, () => Burst(first: true));
        clock.Add(LightRampantAt + PowerfulLightAt, PowerfulLight);
        clock.Add(150.25f, () => Burst(first: false));
        clock.Add(150.55f, ShowCenterTower);
        clock.Add(154.43f, () => RemoveOrbs(first: true));
        clock.Add(154.78f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        clock.Add(156.85f, () => usurper?.Cast(Rampant.Pairs ? ActionId.BanishPairsCast : ActionId.BanishSpreadCast, animationLock: BanishLock));
        clock.Add(156.85f, () => usurper?.VoiceLine(VoiceLineId.Banish));
        clock.Add(157.61f, () => RemoveOrbs(first: false));
        clock.Add(158.65f, CenterTower);
        clock.Add(161.95f, SecondBanish);
        clock.Add(164.93f, () => usurper?.SetTargetable(true));
        clock.Add(164.93f, () => TakesHerTarget(follow: false));
        clock.Add(164.93f, () => autos.HoldUntil(clock.RunTime(165.0f)));
        clock.Add(165.08f, () => usurper?.Cast(ActionId.HouseOfLightCast, animationLock: HouseOfLightLock));
        clock.Add(165.08f, () => autos.HoldUntil(clock.RunTime(172.96f)));
        clock.Add(170.80f, HouseOfLightOnEveryone);
    }

    private void AssignDebuffs()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (Living(role) is not { } member) continue;
            if (Rampant.InitialStacks(role) is > 0 and var stacks && usurper is not null)
                member.AddStatus(StatusId.Lightsteeped, 36f, statusParam: (ushort)stacks).ShownAsFrom(usurper);
            if (Rampant.BaitsHammer(role)) member.AttachLockonVfx(LockonId.LuminousHammer);
        }
        foreach (var role in WeightOfLightPair())
            party.Get(role)?.AddStatus(StatusId.WeightOfLight, 16f);
    }

    // Starts at the unmarked player nearest one hammer target, then links each to the nearest
    // unmarked player not yet in the loop; the last closes it back to the first.
    private void LoopTheUnmarkedFromWhereTheyStand()
    {
        loop.Clear();
        var unmarked = PerRole.All.Where(role => !Rampant.BaitsHammer(role) && Living(role) is not null).ToList();
        var from = party.Get(Rampant.ChainStartsBeside)?.Position ?? Vector3.Zero;
        while (unmarked.Count > 0)
        {
            var nearest = unmarked.MinBy(role => FlatDistance(party.Get(role)!.Position, from));
            loop.Add(nearest);
            unmarked.Remove(nearest);
            from = party.Get(nearest)!.Position;
        }
    }

    private static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    private IEnumerable<PartyRole> WeightOfLightPair()
        => loop.Count < 2 ? [] : [loop[Rampant.WeightSlot % loop.Count], loop[(Rampant.WeightSlot + 1) % loop.Count]];

    private List<SimTether> Chain(ushort statusId, ushort tetherId, float duration)
    {
        var chain = new List<SimTether>();
        for (var i = 0; i < loop.Count; i++)
        {
            var from = party.Get(loop[i]);
            from?.AddStatus(statusId, duration);
            chain.Add(world.Tether(from, party.Get(loop[(i + 1) % loop.Count]), tetherId, duration));
        }
        links.AddRange(chain);
        return chain;
    }

    private void BreakChainsOnSnappedLink(TetherEnded ended)
    {
        if (ended.Reason != TetherEndReason.Expired && links.Contains(ended.Tether)) BreakChains();
    }

    // Clearing every link and debuff first keeps Refulgent Fate's own deaths from breaking them again.
    private void BreakChains()
    {
        foreach (var link in links) link.Despawn();
        links.Clear();
        foreach (var member in party.AllMembers())
        {
            member.RemoveStatus(StatusId.ChainsOfEverlastingLight);
            member.RemoveStatus(StatusId.CurseOfEverlastingLight);
        }
        usurper?.CastFromHelper(Actions.RefulgentFate, at: HelperRests[0]);
    }

    private static byte TowerSlot(int tower) => (byte)(MapEffect.LightRampantNorthTower + TowerSlotOffsets[tower]);

    private void ShowTowers()
    {
        for (var i = 0; i < 6; i++)
        {
            world.Map.AddEffect(MapEffect.TowerShow, TowerSlot(i));
            world.Map.AddEffect(MapEffect.TowerBase, (byte)(MapEffect.LightRampantNorthTowerBase + TowerSlotOffsets[i]));
            towers.Add(new MapEffectTower(world.Map, TowerSlot(i), Tower(i), TowerRadius, [MapEffect.TowerOccupied[0]], MapEffect.TowerEmpty));
        }
    }

    private void SnapshotHammerTargets()
    {
        foreach (var role in Rampant.HammerBaiters)
            if (Living(role) is { } target) hammerPuddles.Snapshot(target);
    }

    private void LuminousHammer(int wave)
    {
        var i = HammerHelper;
        foreach (var role in Rampant.HammerBaiters)
        {
            if (Living(role) is not { } target) continue;
            usurper?.CastFromHelper(Actions.LuminousHammer, target, at: HelperRests[i++]);
            hammerPuddles.Drop(wave, target,
                clock.RunTime(LightRampantAt + HammerAt(wave) + HammerPuddleShowsAfterHammer + HammerPuddleArmsAfterShowing));
        }
    }

    private void BrightHunger()
    {
        towers.Clear();
        for (var i = 0; i < 6; i++) world.Map.AddEffect(MapEffect.TowerHide, TowerSlot(i));
        for (var h = 0; h < 6; h++)
        {
            var tower = Tower(HelperTowers[h]);
            usurper?.CastFromHelper(Actions.BrightHunger, tower, at: new Placement(tower, 0f));
        }
    }

    private void SpawnOrbs(bool first)
    {
        foreach (var position in Rampant.Orbs(first))
            orbs[first ? 0 : 1].Add(world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.HolyLight,
                NameId: BNpcNameId.HolyLight,
                Level: Level,
                Placement: new Placement(position, 0f),
                LayoutId: LayoutId.HolyLight)));
    }

    private void Burst(bool first)
    {
        foreach (var orb in orbs[first ? 0 : 1]) orb?.Cast(Actions.Burst);
    }

    private void RemoveOrbs(bool first)
    {
        foreach (var orb in orbs[first ? 0 : 1]) orb?.Despawn();
        orbs[first ? 0 : 1].Clear();
    }

    private void PowerfulLight()
    {
        var i = HammerHelper;
        foreach (var role in WeightOfLightPair())
            if (Living(role) is { } target)
                usurper?.CastFromHelper(Actions.PowerfulLight, target, at: HelperRests[i++]);
    }

    private void ShowCenterTower()
    {
        world.Map.AddEffect(MapEffect.TowerShow, MapEffect.LightRampantCenterTower);
        world.Map.AddEffect(MapEffect.TowerBase, MapEffect.LightRampantCenterTowerBase);
        // UNVERIFIED what retail shows as players leave it: pulls only show it filling.
        centerTower = new MapEffectTower(world.Map, MapEffect.LightRampantCenterTower, Vector3.Zero, TowerRadius, MapEffect.TowerOccupied, null);
    }

    private void CenterTower()
    {
        centerTower = null;
        world.Map.AddEffect(MapEffect.TowerHide, MapEffect.LightRampantCenterTower);
        usurper?.CastFromHelper(Actions.BrightHungerCenter, Vector3.Zero, at: new Placement(Vector3.Zero, 0f));
    }

    // Pairs go on all supports or all DPS; spreads on everyone.
    private void SecondBanish()
    {
        var targets = (Rampant.Pairs
            ? party.ActiveMembers().Where(member => member is ISimPartyMember p && p.Role.IsDps() != Rampant.SupportPairs)
            : party.ActiveMembers()).ToList();
        var i = HelperRests.Length - targets.Count;
        foreach (var target in targets)
            usurper?.CastFromHelper(Rampant.Pairs ? Actions.BanishPairs : Actions.BanishSpread, target, at: BanishFrom(i++));
    }

    // The spot the Bright Hungers left each helper on.
    private static Placement BanishFrom(int helper) => helper switch
    {
        < 6 => new Placement(Tower(HelperTowers[helper]), 0f),
        7 => new Placement(Vector3.Zero, 0f),
        _ => HelperRests[helper],
    };

    private void HouseOfLightOnEveryone()
    {
        foreach (var target in party.ActiveMembers().ToList())
            usurper?.CastFromHelper(Actions.HouseOfLight, at: new Placement(Vector3.Zero, 0f).Face(target.Position));
    }

    private void PunishUnsoakedTowers(ActionResolved resolved)
        => Towers.ResolveTower(world, resolved, ActionId.BrightHunger, Actions.InescapableIllumination,
            minSoakers: resolved.Action == Actions.BrightHungerCenter ? 4 : 1);

    private void TickLightRampant(float elapsed)
    {
        foreach (var tower in towers) tower.Tick(party);
        centerTower?.Tick(party);
        hammerPuddles.BleedWhoeverStandsIn(world, elapsed, "stepped in a Luminous Hammer puddle");
    }
}
