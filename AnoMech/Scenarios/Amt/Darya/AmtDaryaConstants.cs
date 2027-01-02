using System;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amt.Darya;

public static class AmtDaryaConstants
{
    public const byte Level = 100;

    public static class BNpcBaseId
    {
        public const uint Darya = 0x4A99;
        public const uint Horse = 0x4A9A;
        public const uint Turtle = 0x4A9B;
        public const uint Crab = 0x4A9C;
        public const uint Bomb = 0x4A9D;
        public const uint Chicken = 0x4A9E;
    }

    public static class BNpcNameId
    {
        public const uint Darya = 14291;
        public const uint Horse = 14292;
        public const uint Turtle = 14294;
        public const uint Crab = 14295;
        public const uint Bomb = 14296;
        public const uint Chicken = 14297;
    }

    public static class EObjId
    {
        public const uint Puddle = 0x1EBF1B;
        public const uint Bubble = 0x1EBF1C;
        public const uint Ring = 0x1EBF1D;
        public const uint Tile = 0x1EBF1E;
        public const uint WaterPastTheEdge = 0x1EBF48;
    }

    // What Echoed Serenade shows over her for each animal.
    public static class VfxId
    {
        public const uint Horse = 2741;
        public const uint Turtle = 2743;
        public const uint Crab = 2744;
        public const uint Bomb = 2745;
        public const uint Chicken = 2746;
    }

    public static class ActionId
    {
        public const uint ToTheMiddle = 45770;
        public const uint FamiliarCall = 45771;
        public const uint EchoedSerenade = 45773;
        public const uint Attack = 45838;
        public const uint HorsesLane = 45839;
        public const uint TurtlesLane = 45840;
        public const uint CrabsLane = 45841;
        public const uint BombsCone = 45842;
        public const uint ChickensCone = 45843;
        public const uint EchoedReprise = 45844;
        public const uint SwimmingInTheAir = 45845;
        public const uint Hydrofall = 45846;
        public const uint HydrobulletMarks = 45847;
        public const uint Hydrobullet = 45848;
        public const uint SunkenTreasure = 45849;
        public const uint BubbleBursts = 45850;
        public const uint RingBursts = 45851;
        public const uint AquaSpearBar = 45852;
        public const uint AquaSpearOnATile = 45853;
        public const uint AquaSpearOnAPlayer = 45854;
        public const uint AquaSpear = 45855;
        public const uint SeaShackles = 45856;
        public const uint Explosion = 45857;
        public const uint Tidalspout = 45858;
        public const uint CrossCurrentBar = 45859;
        public const uint CrossCurrent = 45860;
        public const uint AlluringOrder = 45861;
        public const uint CeaselessCurrentBar = 45862;
        public const uint FirstWall = 45863;
        public const uint NextWall = 45864;
        public const uint SurgingCurrentBar = 45865;
        public const uint SurgingCurrent = 45866;
        public const uint AquaBallBar = 45867;
        public const uint AquaBall = 45868;
        public const uint PiercingPlunge = 45870;
        public const uint LastHydrobullet = 47088;
    }

    public static class StatusId
    {
        public const ushort ForcedMarch = 1257;
        public const ushort ForwardMarch = 2161;
        public const ushort AboutFace = 2162;
        public const ushort LeftFace = 2163;
        public const ushort RightFace = 2164;
        public const ushort DamageDown = 2911;
        public const ushort MagicVulnerabilityUp = 2941;
        // The names say what not to be: too near on the first, too far on the second.
        public const ushort NearShoreShackles = 4724;
        public const ushort FarShoreShackles = 4725;
        public const ushort TidalspoutTarget = 4726;
        public const ushort HydrobulletTarget = 4968;

        // The sim's own: hit a moment ago by what is lived through once.
        public const ushort JustStruck = SimOnlyStatus.First + 0;
    }

    public static class StatusParam
    {
        public const ushort MarchesForward = 1;
        public const ushort MarchesBack = 2;
        public const ushort MarchesLeft = 4;
        public const ushort MarchesRight = 8;
    }

    public static class LockonId
    {
        public const uint CrossCurrent = 20;
        public const uint Hydrobullet = 22;
        public const uint AquaSpear = 185;
    }

    public static class TetherId
    {
        public const ushort InOrder = 3;
        public const ushort FarShore = 129;
        public const ushort NearShore = 130;
    }

    // A ring or a bubble cracks twice. It goes as it bursts, and so does a deadly tile once its time is up.
    public static class Beat
    {
        public const uint Cracks = 0x0010;
        public const uint CracksMask = 0x0020;
        public const uint CracksAgain = 0x0040;
        public const uint CracksAgainMask = 0x0080;
        public const uint Goes = 0x0004;
        public const uint GoesMask = 0x0008;
    }

    public static class Geometry
    {
        // Facings: x is east and z is south.
        public const float South = 0f;
        public const float East = MathF.PI / 2f;
        public const float North = MathF.PI;
        public const float West = -MathF.PI / 2f;

        public const float Quarter = MathF.PI / 2f;
        public const float Wall = 20f;
        public const float TileWide = 8f;
        public const float HalfATile = 4f;
        // Tiles are counted from the middle one, two either way.
        public const int LastTile = 2;
        public const float RingsHole = 4f;
    }
}
