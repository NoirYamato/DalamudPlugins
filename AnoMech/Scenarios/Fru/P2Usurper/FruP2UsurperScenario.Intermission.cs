using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2Usurper.FruP2Constants;
using P2Actions = AnoMech.Scenarios.Fru.P2Usurper.FruP2Actions;

namespace AnoMech.Scenarios.Fru.P2Usurper;

// The crystals' intermission: Absolute Zero, the ice that grows from the Usurper, Swelling Frost throwing everyone out
// and freezing them where they land, that ice breaking to leave a smaller mountain of it, then the ice veil over her
// with four crystals of light on the cardinals and four of darkness on the intercardinals. Each crystal of light drops
// Hiemal Storm where its nearest player stands, then tethers its nearest and rays them; each crystal of darkness aims
// Sinbound Blizzard III's cone at its nearest as the bar starts, and the cone stays aimed there. The crystals of light
// fall one after another, the veil turns vulnerable with the last, and it falls as Gaia's Icecrusher lands.
public sealed partial class FruP2UsurperScenario
{
    public const float LightCrystalsRing = 15f;
    public const float DarkCrystalsRing = 8f;
    public static readonly Vector3 GaiaStands = new(0f, 0f, 10f);
    public const float CrystalsShow = 211.0f;
    public const float FrozenUntil = 208.89f;
    public static readonly float[] HiemalStormsAt = [222.01f, 225.32f, 228.66f, 231.92f];
    public static readonly float[] SinboundBlizzardsAt = [221.0f, 226.4f, 231.8f, 237.1f, 242.5f, 247.8f];
    public static readonly float[] LightCrystalsFallAt = [234.1f, 235.1f, 236.0f, 237.1f];
    public const float HiemalRayTethersAt = 226.97f;
    private static readonly float[] HiemalRaysAt = [232.09f, 234.26f, 236.34f];
    // A cast's bar the sheet gives 3.3 s.
    private const float CrystalBar = 3.3f;
    private const float EncasedSeconds = 48.86f;

    // Indexed by quarter: north, east, south, west.
    private readonly SimEnemy?[] lightCrystals = new SimEnemy?[4];
    private readonly SimCharacter?[] rayTargets = new SimCharacter?[4];
    // Northeast, southeast, southwest, northwest.
    private readonly SimEnemy?[] darkCrystals = new SimEnemy?[4];
    private SimEnemy? veil;
    private SimEnemy? gaia;

    private void ResetIntermission()
    {
        Array.Clear(lightCrystals);
        Array.Clear(rayTargets);
        Array.Clear(darkCrystals);
        veil = null;
        gaia = null;
    }

    private void Intermission()
    {
        clock.Add(176.33f, () => usurper?.Cast(ActionId.Unnamed, Vector3.Zero, animationLock: 1.1f));
        clock.Add(176.33f, () => autos.HoldUntil(clock.RunTime(189.3f)));
        clock.Add(179.27f, () => usurper?.Cast(P2Actions.AbsoluteZeroCast));
        clock.Add(189.25f, () => usurper?.SetTargetable(false));
        clock.Add(189.25f, () => usurper?.KeepFacing(null));
        // After the bar's own closing animation, which would replace it. Helpers deal the hits meanwhile, so that no
        // action of hers cuts it short.
        clock.Add(189.34f, () => usurper?.PlayActionTimeline(P2TimelineId.IceGrowsAndBreaks));
        clock.Add(190.14f, () => usurper?.CastFromHelper(P2Actions.AbsoluteZero, at: new Placement(Vector3.Zero, 0f)));
        clock.Add(192.46f, () => usurper?.CastFromHelper(P2Actions.SwellingFrost, at: new Placement(Vector3.Zero, 0f)));
        clock.Add(205.24f, () => usurper?.AddStatus(P2StatusId.Encased, EncasedSeconds, P2StatusId.EncasedParam));
        clock.Add(205.24f, () => world.Map.AddEffect(P2MapEffect.IntermissionIceShow, P2MapEffect.IntermissionIce));
        clock.Add(CrystalsShow, SpawnCrystals);
        clock.Add(212.78f, () => TetherToTheVeil(gaia, P2TetherId.GaiaToVeil));
        clock.Add(214.88f, VeilTurnsTargetable);
        clock.Add(214.88f, () =>
        {
            foreach (var crystal in lightCrystals.Concat(darkCrystals)) TetherToTheVeil(crystal, P2TetherId.CrystalToVeil);
        });
        clock.Add(215.90f, () => veil?.Cast(P2Actions.EndlessIceAge));
        foreach (var at in SinboundBlizzardsAt) clock.Add(at, SinboundBlizzard);
        foreach (var at in HiemalStormsAt)
        {
            clock.Add(at, HiemalStorm);
            clock.Add(at + CrystalBar, () => LivingLightCrystals().ForEach(crystal => crystal.Cast(P2Actions.HiemalStormCrystal)));
        }
        clock.Add(HiemalRayTethersAt, TetherHiemalRays);
        foreach (var at in HiemalRaysAt) clock.Add(at, HiemalRay);
        clock.Add(234.06f, () =>
        {
            foreach (var crystal in darkCrystals)
                if (crystal is { Dead: false } && gaia is not null) world.Tether(crystal, gaia, P2TetherId.DarknessToGaia);
        });
        for (var i = 0; i < LightCrystalsFallAt.Length; i++)
        {
            var nth = i;
            clock.Add(LightCrystalsFallAt[nth], () => LightCrystalFalls(state.LightCrystalsFall[nth] / 2));
        }
        clock.Add(251.98f, () =>
        {
            foreach (var crystal in darkCrystals) crystal?.SetTargetable(false);
        });
        clock.Add(252.07f, () =>
        {
            if (veil is not null) gaia?.Cast(P2Actions.Icecrusher, veil);
        });
        clock.Add(254.06f, () => veil?.RemoveStatus(P2StatusId.VulnerabilityDown));
        clock.Add(254.07f, () => veil?.CancelCast(CastCancelReason.Cancelled));
        clock.Add(256.1f, () => veil?.Defeat(3f));
        clock.Add(256.1f, () =>
        {
            foreach (var crystal in darkCrystals.Append(gaia).Append(usurper))
                if (crystal is { Dead: false }) crystal.FadeOut();
        });
        clock.Add(256.5f, () => world.Map.AddEffect(P2MapEffect.IntermissionIceHide, P2MapEffect.IntermissionIce));
    }

    private List<SimEnemy> LivingLightCrystals() => lightCrystals.OfType<SimEnemy>().Where(crystal => !crystal.Dead).ToList();

    // UNVERIFIED: when they show, that the crystals need no layout to be drawn and how the veil is drawn.
    private void SpawnCrystals()
    {
        for (var quarter = 0; quarter < 4; quarter++)
        {
            var light = quarter * 2;
            lightCrystals[quarter] = SpawnCrystal(P2BNpcBaseId.CrystalOfLight, P2BNpcNameId.CrystalOfLight,
                new Placement(OnRing(light, LightCrystalsRing), FacingTheMiddle(light)));
            var dark = quarter * 2 + 1;
            darkCrystals[quarter] = SpawnCrystal(P2BNpcBaseId.CrystalOfDarkness, P2BNpcNameId.CrystalOfDarkness,
                new Placement(OnRing(dark, DarkCrystalsRing), FacingTheMiddle(dark) + MathF.PI));
        }
        veil = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P2BNpcBaseId.IceVeil,
            NameId: P2BNpcNameId.IceVeil,
            Level: Level,
            Targetable: false,
            Placement: new Placement(Vector3.Zero, MathF.PI)));
        gaia = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P2BNpcBaseId.Gaia,
            NameId: BNpcNameId.Gaia,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Placement: new Placement(GaiaStands, MathF.PI),
            IsHostile: false,
            Appearance: Appearance.VisionOfGaia));
    }

    private SimEnemy? SpawnCrystal(uint baseId, uint nameId, Placement at) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: baseId,
        NameId: nameId,
        Level: Level,
        Targetable: true,
        Placement: at));

    private void TetherToTheVeil(SimEnemy? from, ushort tetherId)
    {
        if (from is { Dead: false } && veil is not null) world.Tether(from, veil, tetherId);
    }

    // It can't be hurt until the last crystal of light falls.
    private void VeilTurnsTargetable()
    {
        veil?.SetTargetable(true);
        veil?.AddStatus(P2StatusId.Invincibility);
    }

    private SimCharacter? NearestTo(Vector3 from) =>
        LivingMembers().MinBy(member => Vector3.DistanceSquared(member.Position, from));

    private void HiemalStorm()
    {
        foreach (var crystal in LivingLightCrystals())
            if (NearestTo(crystal.Position) is { } target)
                crystal.CastFromHelper(P2Actions.HiemalStorm, at: new Placement(target.Position, 0f));
    }

    private void SinboundBlizzard()
    {
        foreach (var crystal in darkCrystals.OfType<SimEnemy>().Where(crystal => !crystal.Dead))
        {
            if (NearestTo(crystal.Position) is not { } target) continue;
            crystal.Cast(P2Actions.SinboundBlizzardCast);
            crystal.CastFromHelper(P2Actions.SinboundBlizzard, at: new Placement(crystal.Position, 0f).Face(target.Position));
        }
    }

    private void TetherHiemalRays()
    {
        for (var quarter = 0; quarter < 4; quarter++)
        {
            if (lightCrystals[quarter] is not { Dead: false } crystal || NearestTo(crystal.Position) is not { } target) continue;
            rayTargets[quarter] = target;
            world.Tether(crystal, target, P2TetherId.HiemalRay);
        }
    }

    private void HiemalRay()
    {
        for (var quarter = 0; quarter < 4; quarter++)
            if (lightCrystals[quarter] is { Dead: false } crystal && rayTargets[quarter] is { } target && target.IsAlive())
                crystal.CastFromHelper(P2Actions.HiemalRay, target, at: target.Placement());
    }

    // With the last crystal of light the veil's invincibility gives way to a Vulnerability Down.
    private void LightCrystalFalls(int quarter)
    {
        lightCrystals[quarter]?.Defeat();
        if (LivingLightCrystals().Count > 0) return;
        veil?.RemoveStatus(P2StatusId.Invincibility);
        veil?.AddStatus(P2StatusId.VulnerabilityDown);
    }
}
