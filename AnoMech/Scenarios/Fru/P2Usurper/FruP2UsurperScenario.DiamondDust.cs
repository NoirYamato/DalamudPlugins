using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P2DiamondDust;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2DiamondDust.FruP2DiamondDustState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P2Usurper;

// Diamond Dust, upstream's scenario's timeline and rules on the phase's clock: its 0 falls at 23.95, as the Usurper
// sets off for her Mirror Image.
public sealed partial class FruP2UsurperScenario
{
    public const float DiamondDustAt = 23.95f;

    // UNVERIFIED: no pull has anyone in a live puddle. Retail players are still within 6 y of one up to 1.23 s after it
    // shows, unhurt, so it arms no sooner than that.
    private const float HolyPuddleArmsAfterShowing = 1.5f;
    private const float HolyPuddleLastsAfterShowing = 14.1f;
    private const float NeedlesAfterStone = 2.03f;

    private static readonly Vector3 UsurperOpeningSpot = new(0, 0, 5);
    private static readonly PartyRole[] Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];

    private SimEnemy? reflection;
    private readonly FruHolyPuddles holyPuddles = new();

    private FruP2DiamondDustState Dust => state.DiamondDust;

    private void ResetDiamondDust()
    {
        reflection = null;
        holyPuddles.Clear();
    }

    private void DiamondDust()
    {
        clock.Add(23.95f, SpawnReflection);
        clock.Add(24.63f, () => usurper?.KeepFacing(null));
        clock.Add(24.63f, () => DashStart(usurper, UsurperOpeningSpot));
        clock.Add(25.30f, () => DashArrive(usurper, UsurperOpeningSpot));
        clock.Add(25.62f, () => usurper?.TurnTo(MathF.PI));
        clock.Add(25.95f, () => usurper?.Cast(ActionId.MirrorImage, animationLock: 2.1f));
        clock.Add(31.00f, () => world.Map.AddEffect(MapEffect.DiamondDustStart, MapEffect.DiamondDust));
        clock.Add(31.05f, () => usurper?.VoiceLine(VoiceLineId.DiamondDust));
        clock.Add(31.05f, () => usurper?.Cast(Actions.DiamondDust));
        clock.Add(32.28f, ShowReflection);
        clock.Add(35.10f, () => world.Map.AddEffect(MapEffect.DiamondDustEnd, MapEffect.DiamondDust));
        clock.Add(38.60f, () => DropIcicles(0));
        clock.Add(38.73f, () => reflection?.TurnTo(MathF.PI));
        clock.Add(38.90f, () => reflection?.VoiceLine(Dust.Axe ? VoiceLineId.AxeKick : VoiceLineId.ScytheKick));
        clock.Add(38.90f, () => FruP2Quotes.Say(Dust.Axe ? FruP2Quotes.AxeKick : FruP2Quotes.ScytheKick));
        clock.Add(38.90f, () => reflection?.Cast(Dust.Axe ? Actions.AxeKick : Actions.ScytheKick));
        clock.Add(39.08f, () => usurper?.SetTargetable(false));
        clock.Add(39.08f, MarkFrigidStones);
        clock.Add(39.17f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        clock.Add(39.88f, () => reflection?.SetModeAttributeFlags(0xF9));
        clock.Add(42.65f, () => DropIcicles(1));
        clock.Add(45.65f, HouseOfLightOnTheMiddle);
        clock.Add(46.28f, () => reflection?.SetModeAttributeFlags(0xFC));
        clock.Add(46.65f, () => DropIcicles(2));
        clock.Add(47.25f, FrigidStones);
        clock.Add(48.43f, () => DashStart(reflection, Dust.MirrorPosition));
        clock.Add(49.10f, () => DashArrive(reflection, Dust.MirrorPosition));
        clock.Add(49.28f, () => usurper?.SetPosition(new Placement(Vector3.Zero, 0f)));
        clock.Add(49.41f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        clock.Add(49.55f, () => reflection?.Face(Vector3.Zero));
        clock.Add(49.75f, () => reflection?.Cast(ActionId.SinboundHolyCast, animationLock: 3.1f));
        clock.Add(51.55f, () => usurper?.Cast(Actions.HeavenlyStrike));
        clock.Add(54.60f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        for (var wave = 0; wave < HolyWaves; wave++)
        {
            var w = wave;
            var showsAt = DiamondDustAt + HolyAt(w) + PuddleShowsAfterHoly;
            clock.Add(DiamondDustAt + HolyAt(w) - FruHolyPuddles.SnapshotBeforeHit, SnapshotHolyTargets);
            clock.Add(DiamondDustAt + HolyAt(w), () => SinboundHoly(w));
            clock.Add(showsAt, () => holyPuddles.Show(world, w));
            clock.Add(DiamondDustAt + PuddleFadesAt(w), () => holyPuddles.Fade(w));
            clock.Add(showsAt + HolyPuddleLastsAfterShowing, () => holyPuddles.Remove(w));
        }
        clock.Add(56.70f, () => usurper?.SetPosition(new Placement(Dust.GazePosition, 0f).Face(Vector3.Zero)));
        clock.Add(56.82f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        clock.Add(58.85f, TurnUsurperToLightAndReflectionToIce);
        clock.Add(64.00f, () => usurper?.CastFromHelper(Actions.ShiningArmor));
        clock.Add(64.00f, () => reflection?.CastFromHelper(ActionId.FrostArmor, animationLock: 2.1f));
        clock.Add(DiamondDustAt + IceStart, () => reflection?.SetModeAttributeFlags(0xF0));
        clock.Add(DiamondDustAt + IceStart, FreezeTheFloor);
        clock.Add(66.85f, () => reflection?.SetModeAttributeFlags(0xF3));
        clock.Add(66.95f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        clock.Add(66.95f, () => reflection?.VoiceLine(Dust.Stillness ? VoiceLineId.TwinStillness : VoiceLineId.TwinSilence));
        clock.Add(66.95f, () => FruP2Quotes.Say(Dust.Stillness ? FruP2Quotes.TwinStillness : FruP2Quotes.TwinSilence));
        clock.Add(66.95f, () => reflection?.Cast(Dust.Stillness ? Actions.TwinStillnessFirst : Actions.TwinSilenceFirst));
        clock.Add(71.23f, () => reflection?.SetModelState(5));
        clock.Add(72.52f, () => reflection?.SetModeAttributeFlags(0xF0));
        clock.Add(72.60f, () => reflection?.Cast(Dust.Stillness ? Actions.TwinStillnessSecond : Actions.TwinSilenceSecond));
        clock.Add(73.49f, () => reflection?.SetModelState(0));
        clock.Add(75.57f, () => reflection?.SetVisibleInEnemyList(false));
        clock.Add(75.69f, () => reflection?.PlayActionTimeline(TimelineId.MirrorHide));
        clock.Add(76.12f, () => world.Map.AddEffect(MapEffect.ThawFloor, MapEffect.P2Platform));
        clock.Add(76.12f, () => usurper?.SetPosition(new Placement(Vector3.Zero, MathF.PI)));
        clock.Add(76.12f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        clock.Add(76.12f, () => usurper?.SetTargetable(true));
        clock.Add(76.12f, () => TakesHerTarget(follow: false));
    }

    private void SpawnReflection() => reflection = world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.FrozenMirror,
        NameId: BNpcNameId.FrozenMirror,
        Level: Level,
        EnemyList: EnemyListMode.Manual,
        Visibility: SpawnVisibility.HiddenUntilShown,
        Placement: new Placement(Vector3.Zero, 0f),
        InitialModeAttributeFlags: 0xFC,
        LayoutId: LayoutId.FrozenMirror));

    private void ShowReflection()
    {
        reflection?.PlayActionTimeline(TimelineId.MirrorShow);
        reflection?.SetVisibleInEnemyList(true);
    }

    private void MarkFrigidStones()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (Dust.Marked(role) && Living(role) is { } member)
                member.AttachLockonVfx(LockonId.FrigidStone);
    }

    private void DropIcicles(int wave)
    {
        foreach (var position in Dust.Icicles(wave))
            usurper?.CastFromHelper(Actions.IcicleImpact, position, at: new Placement(position, 0f).Face(Vector3.Zero));
    }

    // On the four nearest the Usurper's spot in the middle.
    private void HouseOfLightOnTheMiddle()
    {
        foreach (var bait in party.ActiveMembers().OrderBy(member => member.Position.LengthSquared()).Take(4).ToList())
            usurper?.CastFromHelper(Actions.HouseOfLightDiamondDust, at: new Placement(Vector3.Zero, 0f).Face(bait.Position));
    }

    private void FrigidStones()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (Dust.Marked(role) && Living(role) is { } target)
                usurper?.CastFromHelper(Actions.FrigidStone, target.Position, at: new Placement(target.Position, 0f));
    }

    private void LeaveStarWhereFrigidStoneLanded(ActionResolved resolved)
    {
        if (resolved.Action.ActionId != ActionId.FrigidStone) return;
        var star = resolved.Origin.Position;
        world.Events.Add(NeedlesAfterStone, () => FrigidNeedles(star));
    }

    // Each stone leaves a star: a circle and an eight-way cross, the cross's diagonals cast by a helper turned 45°.
    private void FrigidNeedles(Vector3 star)
    {
        foreach (var (action, rotation) in new[] { (Actions.FrigidNeedleCross, -MathF.PI / 4f), (Actions.FrigidNeedleCross, 0f), (Actions.FrigidNeedleCircle, 0f) })
            usurper?.CastFromHelper(action, at: new Placement(star, rotation));
    }

    private void SnapshotHolyTargets()
    {
        foreach (var role in Healers)
            if (Living(role) is { } healer) holyPuddles.Snapshot(healer);
    }

    // From the first icicle wave's spots.
    private void SinboundHoly(int wave)
    {
        var reflectionSpots = Dust.Icicles(0).ToList();
        for (var i = 0; i < Healers.Length; i++)
        {
            if (Living(Healers[i]) is not { } healer) continue;
            reflection?.CastFromHelper(Actions.SinboundHoly, healer, at: new Placement(reflectionSpots[i], 0f).Face(Vector3.Zero));
            holyPuddles.Drop(wave, healer, clock.RunTime(DiamondDustAt + HolyAt(wave) + PuddleShowsAfterHoly + HolyPuddleArmsAfterShowing));
        }
    }

    // The Usurper turns to light at the gaze spot, her reflection to ice for the Twin cleaves.
    private void TurnUsurperToLightAndReflectionToIce()
    {
        reflection?.ActorControl.Transform(MirrorIceBNpcState);
        reflection?.AddStatus(TransfigurationStatus, statusParam: MirrorIceTransformation);
        if (usurper is { } boss) world.Map.DirectorUpdate(0x80000027U, 0x4U, 0x2U, UsurperBattleTalk, boss.EntityId);
        usurper?.SetModeAttributeFlags(0xFC);
        usurper?.ActorControl.Transform(UsurperLightBNpcState);
        usurper?.AddStatus(TransfigurationStatus, statusParam: UsurperLightTransformation);
    }

    // The player slides on their own, by Thin Ice's param; the strat slides the bots.
    private void FreezeTheFloor()
    {
        world.Map.AddEffect(MapEffect.FreezeFloor, MapEffect.P2Platform);
        foreach (var member in party.ActiveMembers())
            member.AddStatus(StatusId.ThinIce, IceEnd - IceStart, statusParam: ThinIceSlideParam);
    }

    private void TickDiamondDust(float elapsed) => holyPuddles.BleedWhoeverStandsIn(world, elapsed, "stepped in a Sinbound Holy puddle");
}
