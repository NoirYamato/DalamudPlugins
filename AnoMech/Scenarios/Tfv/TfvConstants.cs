using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tfv;

public static class TfvConstants
{
    public const byte Level = 100;

    public static class BNpcBaseId
    {
        public const uint EminentGrief = 18670;
        public const uint DevouredEater = 18671;
        public const uint VodorigaMinion = 18672;
        public const uint Flameborn = 18675;
        public const uint ArcaneFont = 18676;
    }

    public static class BNpcNameId
    {
        public const uint EminentGrief = 14037;
        public const uint DevouredEater = 14038;
        public const uint VodorigaMinion = 14039;
        public const uint Flameborn = 14041;
        public const uint ArcaneFont = 14042;
    }

    public static class EObjId
    {
        public const uint Crystal = 0x1EBE70;
        public const uint Gaol = 0x1EBEC0;
    }

    public static class ActionId
    {
        public const uint FireShort = 44097;
        public const uint FirePuddle = 44098;
        public const uint ChainsShort = 44099;
        public const uint ChainsShortHit = 44100;
        public const uint BladeMiddleShort = 44102;
        public const uint BladeSidesShort = 44103;
        public const uint BladeShortHit = 44104;
        public const uint FireLong = 44105;
        public const uint ChainsLong = 44106;
        public const uint ChainsLongHit = 44107;
        public const uint BladeMiddleLong = 44108;
        public const uint BladeSidesLong = 44109;
        public const uint BladeLongHit = 44110;
        public const uint CrystalComes = 44115;
        public const uint BlazeFirst = 44118;
        public const uint BlazeRest = 44119;
        public const uint BoundsOfSin = 44120;
        public const uint BoundsPull = 44121;
        public const uint BoundsIcicle = 44122;
        public const uint BoundsCircle = 44123;
        public const uint BoundsDonut = 44124;
        public const uint SpinelashMark = 44125;
        public const uint Spinelash = 44126;
        public const uint SpinelashPose = 44127;
        public const uint DrainGriefFirst = 44129;
        public const uint DrainGriefSecond = 44130;
        public const uint DrainEaterFirst = 44131;
        public const uint DrainEaterFirstHit = 44132;
        public const uint DrainEaterSecond = 44133;
        public const uint DrainEaterSecondHit = 44134;
        public const uint GriefsSwing = 44135;
        public const uint EatersSwing = 44136;
        public const uint EatersSwingHit = 44137;
        public const uint AbyssalSun = 44139;
        public const uint LightRingFails = 44141;
        public const uint DarkRingFails = 44143;
        public const uint SearingCross = 44144;
        public const uint BurningChains = 44145;
        public const uint ShackleHealing = 44147;
        public const uint ShackleAbilities = 44148;
        public const uint PenitenceHealing = 44149;
        public const uint PenitenceAbilities = 44150;
        public const uint HellishEarth = 44151;
        public const uint HellishEarthPulls = 44152;
        public const uint HellishEarthTakes = 44153;
        public const uint HellishTorment = 44154;
        public const uint LeavesTheGaol = 44155;
        public const uint Eruption = 44156;
        public const uint LashingsTailWest = 44157;
        public const uint LashingsTailEast = 44158;
        public const uint LashingsFirst = 44159;
        public const uint LashingsRest = 44160;
        public const uint LashingsTail = 44161;
        public const uint LashingsFail = 44162;
        public const uint UnholyDarkness = 44163;
        public const uint UnholyDarknessHit = 44164;
        public const uint CrimeAndPunishment = 44165;
        public const uint SinBearer = 44166;
        public const uint SinExplosion = 44167;
        public const uint SinBigBurst = 44168;
        public const uint FeveredFlame = 44170;
        public const uint SelfDestruct = 44171;
        public const uint Fuse = 44172;
        public const uint FlameTouch = 44173;
        public const uint LastUnholyDarkness = 44175;
        public const uint LastUnholyDarknessHit = 44176;
        public const uint BlazeRows = 44797;
        public const uint BlazeColumns = 44798;
        public const uint BlazeRowsSecond = 44799;
        public const uint BlazeColumnsSecond = 44800;
        public const uint ShacklesOfGreaterSanctity = 44801;
        public const uint EatersSwingShows = 44802;
        public const uint GriefsSwingHit = 44814;
        public const uint GriefsSwingShows = 44820;
        public const uint BloodyClaw = 45116;
        public const uint TerrorEye = 45117;
        public const uint SpinelashHit = 45119;
        public const uint MinionsSwing = 45197;

        public const uint Esuna = 7568;
        public const uint WardensPaean = 3561;
    }

    public static class StatusId
    {
        // The sim's own: held for a moment by whoever a mistake just hit, so that a second at once kills.
        public const ushort JustStruck = SimOnlyStatus.First;

        public const ushort Petrification = 1;
        public const ushort Stoneskin = 151;
        public const ushort Hysteria = 296;
        public const ushort HpBoost = 586;
        public const ushort PhysicalDamageUp = 1018;
        public const ushort VulnerabilityUp = 1789;
        public const ushort Burns = 2082;
        public const ushort UnholyBleeding = 2088;
        public const ushort VulnerabilityDown = 2198;
        public const ushort DamageUp = 2550;
        public const ushort InATower = 2922;
        public const ushort TowerBleeding = 2951;
        public const ushort FireResistanceDown = 2937;
        public const ushort DamageDown = 3304;
        public const ushort Poison = 3462;
        public const ushort Form = 3913;
        public const ushort Bind = 4510;
        public const ushort Suppuration = 4512;
        public const ushort DarkVengeance = 4559;
        public const ushort LightVengeance = 4560;
        public const ushort ChainsOfCondemnation = 4562;
        public const ushort SearingChains = 4563;
        public const ushort ShackledHealing = 4564;
        public const ushort ShackledAbilities = 4565;
        public const ushort HellishEarth = 4566;
        public const ushort SinBearer = 4567;
        public const ushort WithoutSin = 4569;
        public const ushort FireDamageUp = 4570;
        public const ushort DarkDamageUp = 4571;
        public const ushort LightDamageUp = 4572;
        public const ushort Doom = 4594;
        // Neither name nor icon; both bosses hold it from the start.
        public const ushort Nameless = 4684;
    }

    // Status 3913's param: a form its holder is in.
    public static class Forms
    {
        public const ushort GriefSpinelash = 966;
        private const ushort FlamebornSmall = 921;

        public static ushort Flameborn(int size) => (ushort)(FlamebornSmall + size - 1);
    }

    // Whom Hellish Earth takes once it has settled, before the Bind tells.
    public static class Designations
    {
        public static readonly Designation TakenByTheGaol = new(nameof(TakenByTheGaol));
    }

    // Each offering's status and its stacks, forty in all.
    public const ushort StacksOfAnOffering = 8;

    public static class LockonId
    {
        public const uint SpinelashTarget = 23;
        public const uint LightRing = 77;
        public const uint DarkRing = 78;
        public const uint SearingChains = 97;
        public const uint LineStack = 527;
    }

    public static class VfxId
    {
        // UNVERIFIED: on whom it shows; here on everybody whose ring touched one of the other colour.
        public const uint RingsMet = 40;
    }

    public static class TetherId
    {
        public const ushort HellishEarth = 5;
        public const ushort SearingChains = 9;
        public const ushort Flameborn = 17;
    }

    public static class MapEffect
    {
        // Twelve walls clockwise from the north, once with their arrows pointing inward and once outward.
        public const byte FirstWallInward = 0x00;
        public const byte FirstWallOutward = 0x0C;
        public const uint WallComes = 0x00020001, WallGoes = 0x00080004;

        // From the west.
        public const byte FirstWindow = 0x18;
        public const uint WindowBreaks = 0x00020001;

        public const byte TowerNorthWest = 0x1B, TowerNorthEast = 0x1C, TowerSouthWest = 0x1D, TowerSouthEast = 0x1E;
        public const uint TowerComes = 0x00020001, TowerStoodIn = 0x00200010, TowerGoes = 0x00080004, TowerExplodes = 0x00800040;
    }

    public static class Geometry
    {
        public const float EastWall = 20f, SouthWall = 15f;
        public static readonly Vector2 Grief = new(0f, -30f);
        public static readonly Vector2 Eater = new(0f, -15f);
        public static readonly Vector2 Gaol = new(0f, -8f);
        public const float TowerRadius = 2f;
        public const float GaolRadius = 6f;
    }

    public static class Swings
    {
        public static readonly IReadOnlyList<float> Griefs =
        [
            3.97f, 7.01f, 28.96f, 32.01f, 35.00f, 37.99f, 40.98f, 43.98f, 46.97f, 50.01f, 52.99f, 67.99f, 71.02f, 74.00f, 77.02f,
            98.23f, 101.26f, 104.25f, 106.30f, 109.33f, 112.32f, 140.46f, 143.49f, 146.47f, 165.50f, 187.63f, 190.66f, 193.65f,
            196.67f, 199.66f, 202.64f, 205.67f, 208.65f, 211.68f, 214.66f, 217.64f, 220.67f, 223.66f, 226.51f, 229.54f, 232.52f,
            235.54f, 249.58f, 252.61f, 274.81f, 277.85f, 280.84f, 283.83f, 286.82f, 289.86f, 310.87f, 328.94f, 331.96f, 334.95f,
            337.97f, 340.97f, 343.95f, 346.95f, 349.94f, 352.98f, 364.92f, 367.96f, 389.01f, 392.04f, 395.02f, 408.05f, 411.09f,
            414.08f, 437.26f, 440.29f, 443.28f, 446.28f, 449.27f, 453.28f, 456.31f, 475.36f, 494.44f, 497.48f, 500.47f, 503.45f,
            506.48f, 509.47f, 512.46f, 527.50f, 530.53f
        ];
        public static readonly IReadOnlyList<float> Eaters =
        [
            5.00f, 8.04f, 39.02f, 42.05f, 45.05f, 48.04f, 51.03f, 69.02f, 72.04f, 75.02f, 78.03f, 99.25f, 102.29f, 114.33f,
            117.36f, 164.47f, 167.51f, 188.66f, 199.61f, 202.64f, 205.62f, 208.65f, 211.63f, 214.61f, 217.64f, 220.63f, 223.61f,
            250.62f, 253.63f, 256.62f, 275.84f, 278.87f, 291.86f, 329.96f, 332.99f, 345.87f, 348.91f, 351.90f, 354.89f, 356.90f,
            359.93f, 365.95f, 368.98f, 390.03f, 393.06f, 419.07f, 438.28f, 441.32f, 444.31f, 447.31f, 450.29f, 454.31f, 457.34f,
            460.33f, 495.47f, 498.50f, 501.49f, 528.52f
        ];
    }
}
