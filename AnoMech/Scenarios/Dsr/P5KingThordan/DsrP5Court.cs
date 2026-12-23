using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// The king, his knights and the three dragons that serve him, spawned once a run and played on by the phase and by the
// two Heavens' scenarios it hosts.
internal sealed class DsrP5Court
{
    public SimEnemy? Thordan { get; init; }
    public SimEnemy? Grinnaux { get; init; }
    public SimEnemy? Charibert { get; init; }
    public SimEnemy? Noudenet { get; init; }
    public SimEnemy? Guerrique { get; init; }
    public SimEnemy? Ignasse { get; init; }
    public SimEnemy? Paulecrain { get; init; }
    public SimEnemy? Vellguine { get; init; }
    public SimEnemy? Zephirin { get; init; }
    public SimEnemy? Vedrfolnir { get; init; }
    public SimEnemy? Vidofnir { get; init; }
    public SimEnemy? Darkscale { get; init; }

    // Everyone unseen where they wait, but the king by `king` and those `standing` gives a place. Vedrfolnir can be
    // targeted as long as he stands by the king as he arrives.
    public static DsrP5Court Spawn(SimWorld world, EnemySpawnConfig king, Func<uint, Placement?> standing)
    {
        return new DsrP5Court
        {
            Thordan = world.SpawnEnemy(king),
            Grinnaux = Knight(BNpcBaseId.SerGrinnaux, BNpcNameId.SerGrinnaux, LayoutId.SerGrinnaux, Appearance.SerGrinnaux, 8f, -17f),
            Charibert = Knight(BNpcBaseId.SerCharibert, BNpcNameId.SerCharibert, LayoutId.SerCharibert, Appearance.SerCharibert, 0f, -30f),
            Noudenet = Knight(BNpcBaseId.SerNoudenet, BNpcNameId.SerNoudenet, LayoutId.SerNoudenet, Appearance.SerNoudenet, 9f, -0.2f),
            Guerrique = Knight(BNpcBaseId.SerGuerrique, BNpcNameId.SerGuerrique, LayoutId.SerGuerrique, Appearance.SerGuerrique, 0.5f, -0.2f),
            Ignasse = Knight(BNpcBaseId.SerIgnasse, BNpcNameId.SerIgnasse, LayoutId.SerIgnasse, Appearance.SerIgnasse, -3.7f, -0.2f),
            Paulecrain = Knight(BNpcBaseId.SerPaulecrain, BNpcNameId.SerPaulecrain, LayoutId.SerPaulecrain, Appearance.SerPaulecrain, -8.4f, -0.2f),
            Vellguine = Knight(BNpcBaseId.SerVellguine, BNpcNameId.SerVellguine, LayoutId.SerVellguine, Appearance.SerVellguine, -12.5f, -0.2f),
            Zephirin = Knight(BNpcBaseId.SerZephirin, BNpcNameId.SerZephirin, LayoutId.SerZephirin, Appearance.SerZephirin, 22f, 0f),
            Vedrfolnir = Knight(BNpcBaseId.Vedrfolnir, BNpcNameId.Vedrfolnir, LayoutId.Vedrfolnir, null, 0f, 14f, 0x10, targetable: true),
            Vidofnir = Knight(BNpcBaseId.VidofnirP5, BNpcNameId.Vidofnir, LayoutId.VidofnirP5, null, -9.2f, 19.9f),
            Darkscale = Knight(BNpcBaseId.DarkscaleP5, BNpcNameId.Darkscale, LayoutId.DarkscaleP5, null, -19.8f, 19.9f),
        };

        SimEnemy? Knight(uint baseId, uint nameId, uint layoutId, NpcAppearance? appearance, float x, float z, byte? modeAttributeFlags = null,
            bool targetable = false)
        {
            var stands = standing(baseId);
            return world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: baseId,
                NameId: nameId,
                Level: Level,
                Targetable: targetable && stands is not null,
                EnemyList: EnemyListMode.Manual,
                Visibility: stands is null ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible,
                Placement: stands ?? new Placement(new Vector3(x, 0f, z), 0f),
                InitialModeAttributeFlags: modeAttributeFlags,
                LayoutId: layoutId,
                Appearance: appearance));
        }
    }
}
