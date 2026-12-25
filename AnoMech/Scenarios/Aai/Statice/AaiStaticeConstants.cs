using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Aai.Statice;

public static class AaiStaticeConstants
{
    public const byte Level = 90;

    public static class BNpcBaseId
    {
        public const uint Statice = 0x4065;
        public const uint HomingPattern = 0x4066;
        public const uint Needle = 0x4067;
        public const uint BallOfFire = 0x4068;
        public const uint Bomb = 0x4069;
        public const uint Missile = 0x406A;
        public const uint Staff = 0x406B;
        public const uint Claw = 0x406C;
        public const uint Number = 0x40C6;
    }

    public static class BNpcNameId
    {
        public const uint Statice = 12506;
        public const uint HomingPattern = 12507;
        public const uint Needle = 12508;
        public const uint BallOfFire = 12511;
        public const uint Missile = 12517;
        public const uint Staff = 12518;
        public const uint Claw = 12519;
        public const uint Bomb = 12520;
    }

    public static class EObjId
    {
        public const uint Dart = 0x1EB931;
        // UNVERIFIED: what shows her balloons. This is the cushion she lays out in the island's story route, which stands in for them.
        public const uint Balloon = 0x1EB932;
    }

    public static class ActionId
    {
        public const uint Loaded = 35109;
        public const uint Misloaded = 35110;
        public const uint ToTheMiddle = 35111;
        public const uint Attack = 35172;
        public const uint ShockingAbandon = 35173;
        public const uint AeroIV = 35174;
        public const uint TrickReload = 35175;
        public const uint TriggerHappy = 35176;
        public const uint LoadedSlice = 35177;
        public const uint SurpriseBalloon = 35178;
        public const uint Pop = 35179;
        public const uint SurpriseNeedle = 35180;
        public const uint FirstArm = 35183;
        public const uint DartsLand = 35185;
        public const uint PresentBox = 35186;
        public const uint FaerieRing = 35187;
        public const uint MissileTouches = 35188;
        public const uint ClawTouches = 35189;
        public const uint SecondTrapshooting = 35190;
        public const uint TrapStack = 35191;
        public const uint TrapSpread = 35192;
        public const uint RingARingOExplosions = 35193;
        public const uint Burst = 35194;
        public const uint Fireworks = 35195;
        public const uint FireworksPair = 35196;
        public const uint FireworksSpread = 35197;
        public const uint BeguilingGlitter = 35200;
        public const uint FireSpread = 35203;
        public const uint BlankSlice = 35208;
        public const uint NextArm = 35323;
        public const uint BombMovesOn = 35434;
        public const uint PinwheelingDartboard = 36031;
        public const uint DartboardOfDancingExplosives = 36032;
        public const uint BurningChains = 36033;
        public const uint DartsMissTheirMark = 36035;
        public const uint FirstTrapshooting = 36124;
    }

    public static class StatusId
    {
        public const ushort BurningChains = 769;
        public const ushort ForcedMarch = 1257;
        public const ushort DamageDown = 2911;
        public const ushort FireResistanceDown = 2937;
        public const ushort ForwardMarch = 3538;
        public const ushort AboutFace = 3539;
        public const ushort LeftFace = 3540;
        public const ushort RightFace = 3541;
        public const ushort BullsEye = 3742;

        // The sim's own: hit a moment ago by what is lived through once.
        public const ushort JustStruck = SimOnlyStatus.First + 0;
        // The same for a fire arm, which a step on finds whoever stays in it.
        public const ushort JustBurnt = SimOnlyStatus.First + 1;
        // On a colour a dart is wrong on, as they land.
        public const ushort OnAFault = SimOnlyStatus.First + 2;
    }

    public static class TetherId
    {
        public const ushort Chains = 9;
        public const ushort Chaser = 17;
        public const ushort Bombs = 54;
    }

    public static class LockonId
    {
        public const uint TankBuster = 218;
        public const uint ChainsToCome = 97;
        public const uint Pair = 347;
        public const uint Chained = 220;
        public const uint ArmsTurnClockwise = 156;
        public const uint ArmsTurnCounterclockwise = 157;
        // Six in a row.
        public const uint FirstNumber = 390;
    }

    // UNVERIFIED: every slot and beat.
    public static class MapEffect
    {
        public static readonly byte[] Dartboard = [39, 40, 41];
        public const byte Edge = 42;
        public const uint Appears = 0x00020001;
        public const uint Goes = 0x00080004;
    }

    public static class Geometry
    {
        // Facings: x is east and z is south.
        public const float South = 0f;
        public const float North = MathF.PI;

        public const float Wall = 20f;
        public const float BombsStandOut = 15f;
        public const float BombReaches = 12f;
        public const float StaffsStandOut = 8f;
        public const float StaffsHole = 6f, StaffReaches = 12f;
        // UNVERIFIED: how far out both stand, and that the claws come on the missiles' axis.
        public const float MissilesStandOut = 19f, ClawsStandOut = 7f;
        public const float BoardSplitsAt = 12f;
        public const float ArmsStartAt = 8f, ArmsEndAt = 20f, ArmIsWide = 5f;
        public const float SpreadReaches = 6f, StackReaches = 6f, PairReaches = 3f;
        public const float BalloonsStandOut = 10f;
        public const float MarchIsLong = 12f;

        // `bearing` in degrees, clockwise from north.
        public static Vector2 At(float bearing, float reach)
        {
            var (sin, cos) = MathF.SinCos(bearing * MathF.PI / 180f);
            return new Vector2(sin, -cos) * reach;
        }

        public static float Facing(float bearing) => MathF.PI - bearing * MathF.PI / 180f;

        public static Placement Outward(float bearing, float reach) => new(At(bearing, reach).OnTheFloor(), Facing(bearing));

        // From 0 up to 360.
        public static float Bearing(Vector2 of) => Around(MathF.Atan2(of.X, -of.Y) * 180f / MathF.PI);

        public static float Around(float bearing) => (bearing % 360f + 360f) % 360f;

        // Up to 180.
        public static float Apart(float one, float other)
        {
            var between = Around(one - other);
            return MathF.Min(between, 360f - between);
        }
    }
}
