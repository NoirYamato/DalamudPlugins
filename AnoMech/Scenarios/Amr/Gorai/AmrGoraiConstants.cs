using System;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amr.Gorai;

public static class AmrGoraiConstants
{
    public const byte Level = 90;

    public static class BNpcBaseId
    {
        public const uint Gorai = 0x3F63;
        public const uint BallOfLevin = 0x3F64;
    }

    public static class BNpcNameId
    {
        public const uint Gorai = 12373;
        public const uint BallOfLevin = 12375;
    }

    // UNVERIFIED: which of a colour's two towers is the one a prayer drops.
    public static class EObjId
    {
        public const uint Flame = 0x1EB893;
        public const uint Rock = 0x1EB894;
        public const uint OrangeTower = 0x1EB895;
        public const uint BlueTower = 0x1EB896;
        public const uint DroppedOrangeTower = 0x1EB906;
        public const uint DroppedBlueTower = 0x1EB897;
    }

    public static class ActionId
    {
        public const uint ToTheMiddle = 34003;
        public const uint Attack = 34050;
        public const uint SealOfScurryingSparks = 34051;
        public const uint TheSealTakesHold = 34052;
        public const uint FlameAndSulphur = 34056;
        public const uint BrazenBalladRed = 34057;
        public const uint BrazenBalladBlue = 34058;
        public const uint FlickeringFlame = 34064;
        public const uint RousingReincarnation = 34066;
        public const uint MalformedReincarnation = 34068;
        public const uint MalformedPrayer = 34072;
        public const uint PointedPurgation = 34077;
        public const uint PointedPurgationAgain = 34078;
        public const uint Thundercall = 34080;
        public const uint ShockBar = 34081;
        public const uint HumbleHammer = 34084;
        public const uint Flintlock = 34086;
        public const uint CloudToGround = 34088;
        public const uint FightingSpirits = 34091;
        public const uint ImpurePurgation = 34095;
        public const uint TorchingTorment = 34098;
        public const uint Unenlightenment = 34100;
        public const uint StackOfFire = 34105;
        public const uint SpreadOfFire = 34106;
        public const uint WideFireSpread = 34108;
        public const uint SplitFireSpread = 34109;
        public const uint WorldlyPursuitCross = 34110;
        public const uint GrownRock = 34111;
        public const uint SplitRock = 34112;
        public const uint FlickeringLine = 34113;
        public const uint OrangeBurst = 34116;
        public const uint OrangeDramaticBurst = 34117;
        public const uint BlueBurst = 34118;
        public const uint BlueDramaticBurst = 34119;
        public const uint PurgationCone = 34120;
        public const uint SmallShock = 34121;
        public const uint LargeShock = 34122;
        public const uint HumbleHammerHit = 34123;
        public const uint FlintlockLine = 34124;
        public const uint FirstBolt = 34125;
        public const uint NextBolt = 34126;
        public const uint FightingSpiritsHit = 34127;
        public const uint WorldlyPursuitJump = 34128;
        public const uint FirstImpureCone = 34130;
        public const uint SecondImpureCone = 34131;
        public const uint TorchingTormentHit = 34132;
        public const uint UnenlightenmentHit = 34133;
        public const uint TheHandsTakeHold = 34180;
        public const uint TheLastHandsTakeHold = 34181;
    }

    public static class StatusId
    {
        public const ushort Minimum = 438;
        public const ushort FireResistanceDown = 2098;
        public const ushort DamageDown = 2911;
        public const ushort MagicVulnerabilityUp = 2941;
        public const ushort Burns = 2945;
        public const ushort Shrunk = 2970;
        public const ushort BurnsInTheFire = 3065;
        public const ushort BurnsOutOfTheFire = 3066;
        public const ushort BluntResistanceDown = 3132;
        public const ushort DrunkWithPower = 3595;
        // Four in a row for the four waves.
        public const ushort FirstOrangeHand = 3597;
        public const ushort FirstBlueHand = 3601;
        public const ushort OrangePrayer = 3605;
        public const ushort BluePrayer = 3606;
        public const ushort LiveBrazier = 3607;
        public const ushort LiveCandle = 3608;

        // The sim's own: hit a moment ago by what is lived through once.
        public const ushort JustStruck = SimOnlyStatus.First + 0;
    }

    public static class StatusParam
    {
        // Percent off the walk.
        public const ushort Minimum = 25;
        public const ushort Shrunk = 609;
    }

    public static class TetherId
    {
        public const ushort Reincarnation = 248;
        public const ushort Purgation = 89;
    }

    public static class LockonId
    {
        public const uint HumbleHammer = 27;
        public const uint TorchingTorment = 344;
        public const uint FirstNumber = 336;
    }

    // UNVERIFIED: every slot and beat, the floor's and the towers'.
    public static class MapEffect
    {
        public const byte Floor = 0x02;
        public const uint FloorChanges = 0x00020001;

        public const uint Appears = 0x00020001;
        public const uint Goes = 0x00080004;
        // Blue and orange together: north-west, north-east, south-west, south-east, north, west, east, south.
        public const byte FirstTowerIcon = 0x03;
        public const byte FirstTowerCircle = 0x0B;
        // North-west, north-east, south-west, south-east of each.
        public const byte InnerOrange = 19;
        public const byte CornerOrange = 23;
        public const byte InnerBlue = 27;
        public const byte CornerBlue = 31;
    }

    public static class Geometry
    {
        // Facings: x is east and z is south.
        public const float South = 0f;
        public const float East = MathF.PI / 2f;
        public const float North = MathF.PI;
        public const float West = -MathF.PI / 2f;

        public const float Wall = 20f;
        public const float LinesStartAt = 23f;
        public const float FlameAxis = 5f;
        public const float FirstTowersStandOut = 11f;
        public const float InnerTowers = 5f;
        public const float OuterTowers = 15f;
        public const float DroppedTowersOverlapWithin = 8f;
    }
}
