using System;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Aai.Lala;

public static class AaiLalaConstants
{
    public const byte Level = 90;

    public static class BNpcBaseId
    {
        public const uint Lala = 0x40DC;
        public const uint ArcaneFont = 0x40DD;
        public const uint ArcaneGlobe = 0x40DE;
        public const uint AloaloGolem = 0x40DF;
    }

    public static class BNpcNameId
    {
        public const uint Lala = 12639;
        public const uint AloaloGolem = 12642;
        public const uint ArcaneFont = 12643;
        public const uint ArcaneGlobe = 12644;
    }

    public static class EObjId
    {
        public const uint BrightArrow = 0x1EB941;
        public const uint DimArrow = 0x1EB942;
    }

    public static class ActionId
    {
        public const uint Attack = 872;
        public const uint ToTheMiddle = 34932;
        public const uint AngularAdditionThree = 35808;
        public const uint BlightFromBehind = 35810;
        public const uint BlightFromInFront = 35811;
        public const uint BlightFromTheRight = 35812;
        public const uint BlightFromTheLeft = 35813;
        public const uint BlightCone = 35814;
        public const uint ArcaneArray = 35815;
        public const uint FirstPulse = 35816;
        public const uint NextPulse = 35817;
        public const uint InfernoDivide = 35818;
        public const uint Radiance = 35819;
        public const uint Analysis = 35820;
        public const uint PlanarTactics = 35823;
        public const uint ArcaneMineBar = 35824;
        public const uint ArcaneMine = 35825;
        public const uint ArcaneCombustion = 35826;
        public const uint MassiveExplosion = 35827;
        public const uint MassiveExplosionBeta = 35828;
        public const uint SymmetricSurge = 35829;
        public const uint SpatialArray = 35830;
        public const uint SpatialTactics = 35831;
        public const uint SymmetricSurgeBar = 35832;
        public const uint ArcanePlot = 35833;
        public const uint ConstructiveFigure = 35834;
        public const uint AeroII = 35835;
        public const uint ArcanePoint = 35836;
        public const uint PowerfulLight = 35837;
        public const uint ExplosiveTheoremBar = 35838;
        public const uint ExplosiveTheorem = 35839;
        public const uint TelluricTheorem = 35840;
        public const uint StrategicStrike = 35844;
        public const uint InfernoTheorem = 35845;
        public const uint TargetedLightBar = 36064;
        public const uint TargetedLight = 36065;
        public const uint SpatialRadiance = 36128;
        public const uint AngularAdditionFive = 36143;
    }

    public static class StatusId
    {
        public const ushort DamageDown = 2911;
        public const ushort MagicVulnerabilityUp = 2941;
        public const ushort Bleeding = 3077;
        public const ushort ForwardMarch = 3715;
        public const ushort ForcedMarch = 3719;
        public const ushort TimesThree = 3721;
        public const ushort SurgeVector = 3723;
        public const ushort SuppressorAlpha = 3724;
        public const ushort SuppressorBeta = 3725;
        public const ushort FrontUnseen = 3726;
        public const ushort BackUnseen = 3727;
        public const ushort RightUnseen = 3728;
        public const ushort LeftUnseen = 3729;
        public const ushort TimesFive = 3790;
        public const ushort HersTimesThree = 3938;
        public const ushort HersTimesFive = 3939;

        // The sim's own: hit a moment ago by what is lived through once.
        public const ushort JustStruck = SimOnlyStatus.First + 0;
    }

    public static class StatusParam
    {
        public const ushort MarchesLeft = 4;
        public const ushort MarchesRight = 8;
        // Each draws its side on the player.
        public const ushort FrontUnseen = 663;
        public const ushort BackUnseen = 664;
        public const ushort RightUnseen = 665;
        public const ushort LeftUnseen = 666;
    }

    public static class TetherId
    {
        public const ushort TargetedLight = 17;
    }

    public static class LockonId
    {
        public const uint PowerfulLight = 23;
        public const uint Stack = 62;
        public const uint Spread = 229;
        public const uint Buster = 243;
        public const uint SheTurnsClockwise = 484;
        public const uint SheTurnsCounterClockwise = 485;
        public const uint TurnsClockwise = 493;
        public const uint TurnsCounterClockwise = 494;
        public const uint TookItOnTheUnseenSide = 503;
        public const uint TookItOnAnother = 504;
    }

    // UNVERIFIED: every slot and beat.
    public static class MapEffect
    {
        // The 25 tiles, row by row from the north-west.
        public const byte FirstTile = 13;
        public const byte Edge = 38;
        public const uint Appears = 0x00020001;
        public const uint MineAppears = 0x00200010;
        public const uint Goes = 0x00080004;
    }

    public static class Geometry
    {
        // Facings: x is east and z is south.
        public const float South = 0f;
        public const float East = MathF.PI / 2f;
        public const float North = MathF.PI;
        public const float West = -MathF.PI / 2f;

        public const float Quarter = MathF.PI / 2f;
        public const float TileWide = 8f;
        public const float HalfATile = 4f;
        // Tiles are counted from the middle one, two either way.
        public const int LastTile = 2;
        public const float GolemsStandOut = 22.5f;
    }
}
