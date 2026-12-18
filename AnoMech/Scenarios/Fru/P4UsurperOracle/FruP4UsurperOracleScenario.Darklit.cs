using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P4DarklitDragonsong;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P4DarklitDragonsong.FruP4DarklitDragonsongState;
using static AnoMech.Scenarios.Fru.P4UsurperOracle.FruP4UsurperOracleState;
using Actions = AnoMech.Scenarios.Fru.FruActions;
using P4Actions = AnoMech.Scenarios.Fru.P4UsurperOracle.FruP4Actions;

namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

// Drachen Armor with Akh Rhai, the Oracle's arrival and Darklit Dragonsong: upstream's Darklit scenario's timeline and
// rules on the phase's clock, its 0 falling at 12.87. Spirit Taker jumps at the clears' moment, 0.33 s before
// upstream's.
public sealed partial class FruP4UsurperOracleScenario
{
    // Curse chains stretched shorter than this snap. UNVERIFIED: retail's limit lies between 9.4 and 9.8.
    private const float CurseMinLength = 9.5f;
    // The Oracle's jumps land this short of their target, and don't move her when it's closer.
    private const float JumpLandingShort = 7.5f;
    private static readonly Vector3 OracleCenterSpot = new(0f, 0f, 5f);

    private readonly List<Vector3> akhRhaiPuddles = [];
    private readonly List<SimTether> links = [];
    private readonly List<MapEffectTower> towers = [];

    private FruP4DarklitDragonsongState Dragonsong => state.Darklit;

    private void ResetDarklit()
    {
        akhRhaiPuddles.Clear();
        links.Clear();
        towers.Clear();
    }

    private void Opener()
    {
        clock.Add(19.47f, AkhRhai);
        clock.Add(19.47f, () => usurper?.CastFromHelper(ActionId.DrachenArmor, animationLock: 2.1f));
        clock.Add(19.47f, EdgeOfOblivion);
        for (var hit = 0; hit < 10; hit++)
            clock.Add(22.02f + hit * 0.59f, RepeatAkhRhai);
        clock.Add(OracleTargetable, () => oracle?.PlayActionTimeline(TimelineId.OracleShow));
        clock.Add(OracleTargetable, () => oracle?.SetTargetable(true));
    }

    private void Darklit()
    {
        clock.Add(27.67f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        clock.Add(27.67f, () => { if (usurper is { } boss && boss.Position.LengthSquared() >= 0.01f) boss.Face(Vector3.Zero); });
        clock.Add(27.67f, () => oracle?.Face(OracleCenterSpot));
        clock.Add(27.67f, () => oracle?.Cast(ActionId.OracleReposition, animationLock: 1.1f));
        clock.Add(28.27f, () => oracle?.SetPosition(OracleCenterSpot));
        clock.Add(28.87f, () => oracle?.SetRotation(0f));
        clock.Add(28.87f, () => BattleTalk(usurper, 0x6, UsurperBattleTalk));
        clock.Add(28.87f, () => MarkWaters(LockonId.Stack));
        clock.Add(28.97f, () => usurper?.Cast(Actions.DarklitDragonsong));
        clock.Add(28.97f, () => oracle?.Cast(ActionId.DarklitDragonsongOracle, animationLock: 3.1f));
        clock.Add(30.87f, () => gaia?.PlayActionTimeline(TimelineId.GaiaDarklit));
        clock.Add(30.87f, () => ryne?.PlayActionTimeline(TimelineId.RyneDarklit));
        clock.Add(32.07f, () => gaia?.SetModelState(0x1F));
        clock.Add(32.07f, () => ryne?.SetModelState(0x05));
        clock.Add(33.97f, () => Waters().ForEach(m => m.AddStatus(StatusId.DarkWaterWaiting, DarklitAt + DarkWaterAt - 33.97f)));
        clock.Add(33.97f, () => Waters().ForEach(m => m.AddStatus(StatusId.DarkWaterMarkerDelay, 47.97f - 33.97f)));
        clock.Add(DarklitAt + ChainsAt, () => LivingMembers().ForEach(m => m.AddStatus(StatusId.Lightsteeped, 12f, 3, overrideStacks: true)));
        clock.Add(DarklitAt + ChainsAt, () => Chain(StatusId.RefulgentChain, TetherId.ChainsOfEverlastingLight, CursesAt - ChainsAt));
        clock.Add(36.97f, ShowTowers);
        clock.Add(36.97f, () => BattleTalk(gaia, 0x7, BNpcNameId.Gaia));
        clock.Add(37.07f, () => usurper?.Cast(ActionId.PathOfLightCast, animationLock: 2.1f));
        clock.Add(DarklitAt + CursesAt, () => Chain(StatusId.RefulgentFate, TetherId.CurseOfEverlastingLight, CursesEndAt - CursesAt)
            .ForEach(curse => curse.BreaksWhen(t => t.StretchLt(CurseMinLength))));
        clock.Add(41.97f, () => BattleTalk(ryne, 0x8, BNpcNameId.Ryne));
        clock.Add(DarklitAt + TowersAt, BrightHunger);
        clock.Add(45.07f, () => oracle?.Cast(ActionId.SpiritTakerCast, animationLock: 0.2f));
        clock.Add(45.92f, PathOfLight);
        clock.Add(47.87f, () => BattleTalk(gaia, 0x9, BNpcNameId.Gaia));
        clock.Add(47.97f, () => MarkWaters(LockonId.WaterCountdown));
        clock.Add(48.14f, () => SpiritTaker(Dragonsong.SpiritTakerTarget, landsShort: true));
        clock.Add(48.17f, HallowedWings);
        clock.Add(51.27f, () => oracle?.Cast(ActionId.SomberDanceCast, animationLock: 0.2f));
        clock.Add(DarklitAt + DarkWaterAt, DarkWater);
        clock.Add(56.67f, () => SomberDance(Actions.SomberDanceFar, farthest: true));
        clock.Add(58.27f, EdgeOfOblivion);
        clock.Add(59.87f, () => SomberDance(Actions.SomberDanceNear, farthest: false));
        clock.Add(64.42f, () => usurper?.Face(UsurperAkhMornSpot));
        clock.Add(64.42f, () => oracle?.Face(OracleAkhMornSpot));
        clock.Add(64.42f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        clock.Add(64.42f, () => oracle?.Cast(ActionId.OracleReposition, animationLock: 1.1f));
        clock.Add(65.07f, () => usurper?.SetPosition(UsurperAkhMornSpot));
        clock.Add(65.07f, () => oracle?.SetPosition(OracleAkhMornSpot));
        clock.Add(65.27f, () => wyrm?.SetPosition(new Placement(UsurperAkhMornSpot, -0.6f)));
        clock.Add(65.52f, () => oracle?.SetRotation(MathF.PI / 4));
        clock.Add(65.67f, () => usurper?.SetRotation(-MathF.PI / 4));
    }

    private List<SimCharacter> LivingMembers() => party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    private List<SimCharacter> Waters() => Dragonsong.Waters.Select(party.Get).OfType<SimCharacter>().Where(m => m.IsAlive()).ToList();

    private void MarkWaters(uint lockonId) => Waters().ForEach(m => m.AttachLockonVfx(lockonId));

    private void AkhRhai()
    {
        foreach (var member in party.ActiveMembers().ToList())
        {
            var position = member.Position;
            akhRhaiPuddles.Add(position);
            usurper?.CastFromHelper(ActionId.AkhRhaiCast, position, at: new Placement(position, 0f), animationLock: 3.1f);
        }
    }

    private void RepeatAkhRhai()
    {
        foreach (var position in akhRhaiPuddles)
            usurper?.CastFromHelper(Actions.AkhRhai, position, at: new Placement(position, 0f));
    }

    private List<SimTether> Chain(ushort statusId, ushort tetherId, float duration)
    {
        var chain = new List<SimTether>();
        for (var i = 0; i < 4; i++)
        {
            var (from, to) = Dragonsong.ChainLink(i);
            party.Get(from)?.AddStatus(statusId, duration);
            chain.Add(world.Tether(party.Get(from), party.Get(to), tetherId, duration));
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
            member.RemoveStatus(StatusId.RefulgentChain);
            member.RemoveStatus(StatusId.RefulgentFate);
        }
        usurper?.CastFromHelper(Actions.RefulgentFate);
    }

    private static Vector3 Tower(int index) => new(0f, 0f, index == 0 ? -8f : 8f);

    private void ShowTowers()
    {
        for (var i = 0; i < 2; i++)
        {
            var slot = (byte)(MapEffect.DarklitFirstTower + i);
            world.Map.AddEffect(MapEffect.TowerShow, slot);
            world.Map.AddEffect(MapEffect.TowerBase, (byte)(MapEffect.DarklitFirstTowerBase + i));
            towers.Add(new MapEffectTower(world.Map, slot, Tower(i), TowerRadius, MapEffect.TowerOccupied[..2], MapEffect.DarklitTowerEmpty));
        }
    }

    private void BrightHunger()
    {
        towers.Clear();
        for (var i = 0; i < 2; i++)
        {
            world.Map.AddEffect(MapEffect.TowerHide, (byte)(MapEffect.DarklitFirstTower + i));
            usurper?.CastFromHelper(Actions.BrightHungerDarklit, Tower(i), at: new Placement(Tower(i), 0f));
        }
    }

    // Path of Light's four cones go to whoever stands nearest the centre.
    private void PathOfLight()
    {
        foreach (var bait in party.ActiveMembers().OrderBy(m => m.Position.LengthSquared()).Take(4).ToList())
            usurper?.CastFromHelper(Actions.PathOfLight, at: new Placement(Vector3.Zero, 0f).Face(bait.Position));
    }

    // The wings cover a fixed half of the arena, so she faces north for them, whichever way her swings had turned her.
    // UNVERIFIED: that she turns as the bar starts. Aimed at a point behind her on the wing's side: the sheet's 80y
    // rect runs north from there over that half of the arena.
    private void HallowedWings()
    {
        usurper?.SetRotation(MathF.PI);
        if (Dragonsong.EastWing) usurper?.Cast(Actions.HallowedWingsRight, new Vector3(20f, 0f, 40f));
        else usurper?.Cast(Actions.HallowedWingsLeft, new Vector3(-20f, 0f, 40f));
    }

    // Darklit's jump lands short of its target; Crystallize Time's lands on it.
    private void SpiritTaker(PartyRole role, bool landsShort)
    {
        if (oracle is not { } boss || Living(role) is not { } target) return;
        TurnToward(boss, target.Position);
        boss.Cast(P4Actions.SpiritTaker, target);
        if (landsShort) JumpTowards(target.Position, 0.67f);
        else
        {
            var landing = target.Position;
            world.Events.Add(0.7f, () => boss.SetPosition(landing));
        }
    }

    private void JumpTowards(Vector3 position, float delay)
    {
        if (oracle is not { } boss) return;
        var offset = position - boss.Position;
        var landing = offset.Length() <= JumpLandingShort ? boss.Position : position - Vector3.Normalize(offset) * JumpLandingShort;
        world.Events.Add(delay, () => boss.SetPosition(landing));
    }

    private void DarkWater()
    {
        foreach (var holder in Waters())
            oracle?.CastFromHelper(Actions.DarkWater, holder, at: new Placement(holder.Position, 0f));
    }

    private void SomberDance(EnemyAction action, bool farthest)
    {
        if (oracle is not { } boss) return;
        var byDistance = party.ActiveMembers().OrderBy(m => Vector3.DistanceSquared(m.Position, boss.Position)).ToList();
        if (byDistance.Count == 0) return;
        var target = farthest ? byDistance[^1] : byDistance[0];
        boss.Cast(action, target);
        JumpTowards(target.Position, 1.1f);
    }

    private void TickDarklit()
    {
        foreach (var tower in towers) tower.Tick(party);
    }
}
