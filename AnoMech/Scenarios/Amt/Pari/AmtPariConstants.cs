using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amt.Pari;

public static class AmtPariConstants
{
    public const byte Level = 100;

    public static class BNpcBaseId
    {
        public const uint Pari = 19056;
        public const uint FalseFlame = 19057;
        public const uint FieryBauble = 19058;
        public const uint IcyBauble = 19059;
        public const uint FlyingCarpet = 19060;
        // Unseen: a stretch of rug lies between two of them.
        public const uint RugsEnd = 19061;
    }

    public static class BNpcNameId
    {
        public const uint Pari = 14274;
        public const uint FalseFlame = 14275;
        public const uint FlyingCarpet = 14276;
        public const uint FieryBauble = 14277;
        public const uint IcyBauble = 14278;
    }

    public static class EObjId
    {
        public const uint BurningPillar = 0x1EBF20;
        public const uint GlowingEdge = 0x1EBF49;
    }

    public static class ActionId
    {
        public const uint Attack = 45545;
        public const uint WarpAway = 45421;
        public const uint HeatBurst = 45517;
        public const uint FireOfVictory = 45519;

        // Each a pair: her right arm's, then her left arm's.
        public const uint FireflightSpread = 45434;
        public const uint FireflightStack = 45436;
        public const uint ClonesLongFableflight = 45438;
        public const uint CarpetRide = 45440;
        public const uint CarpetRidesHalf = 45442;
        public const uint FirstFableflight = 45449;
        public const uint SecondFableflight = 45451;
        public const uint FourLongNights = 45467;
        public const uint WheelOfFableflight = 45478;
        public const uint DoublingsHalf = 46573;
        public const uint CharmedFlight = 47031;

        public const uint RightArmsRear = 45469;
        public const uint RightArmsFront = 45470;
        public const uint LeftArmsFront = 45471;
        public const uint LeftArmsRear = 45472;

        public const uint FireflightsCircle = 45444;
        public const uint FireflightsStack = 45445;
        public const uint SunCirclet = 45448;
        public const uint FellFirework = 45476;
        public const uint FireWell = 45477;
        public const uint ScatteredKindling = 45536;
        public const uint KindlingsCircle = 45537;
        public const uint KindledFlame = 45538;
        public const uint FlamesStack = 45539;
        public const uint KindledFlameAgain = 45540;
        public const uint FlamesStackAgain = 45541;

        public const uint ParisCurse = 45551;
        public const uint CharmingBaublesOfIce = 45503;
        public const uint ThievesWeave = 46754;
        public const uint CarpetsCover = 45504;
        public const uint CarpetTakesOff = 47153;
        public const uint CharmingBaubles = 45497;
        public const uint Unravel = 45506;
        public const uint BurningGleam = 45548;
        public const uint ChillingGleam = 45501;
        public const uint FirePowder = 45523;
        public const uint HighFirePowder = 45524;
        public const uint UtterImmolation = 45525;

        public const uint SpurningFlames = 45482;
        public const uint ImpassionedSparks = 45483;
        public const uint SheThrowsSparks = 45484;
        public const uint ASparkFalls = 45485;
        public const uint Stain = 45488;
        public const uint BurningPillar = 45527;
        public const uint HotFoot = 45542;
        public const uint BurningChains = 45531;
        public const uint ScouringScorn = 45491;
        public const uint LastSpurningFlames = 45492;

        public const uint Doubling = 47041;
        public const uint Tower = 45532;
        public const uint TowerLeftEmpty = 45533;
    }

    public static class StatusId
    {
        // On whoever cuts, on a bauble that is lit, each with a row of its own as its param.
        public const ushort Shows = 2056;
        public const ushort DamageDown = 2911;
        public const ushort FireResistanceDown = 2937;
        public const ushort Prey = 2939;
        public const ushort MagicVulnerabilityUp = 2941;
        // The bait to come, near or far, over her head.
        public const ushort Bait = 2970;
        public const ushort BurnsOnThePillar = 3065;
        public const ushort Burns = 3066;
        public const ushort DarkResistanceDown = 3619;
        public const ushort CurseOfSolitude = 4615;
        public const ushort CurseOfCompanionship = 4616;
        public const ushort CurseOfImmolation = 4617;
        public const ushort Fury = 4627;
        public const ushort ChainsOfPassionAlpha = 4844;
        public const ushort ChainsOfPassionBeta = 4845;
        public const ushort BurningChains = 769;

        // The sim's own: just struck by an attack two of which at once kill whoever isn't a tank, and for longer by one nobody was to be in.
        public const ushort JustStruck = SimOnlyStatus.First + 0;
        public const ushort StruckHard = SimOnlyStatus.First + 1;
    }

    public static class TimelineId
    {
        public const ushort BaubleLightsUp = 4563;  // mon_sp/show/mon_sp003
    }

    public static class StatusParam
    {
        public const ushort CutsWithTheRight = 985;
        public const ushort CutsWithTheLeft = 986;
        public const ushort Lit = 1096;
        public const ushort BaitNear = 1012;
        public const ushort BaitFar = 1013;
        public const ushort Fury = 363;
    }

    public static class LockonId
    {
        public const uint TankBuster = 342;
        public const uint LettersLightUp = 97;
        public const uint ChainsToCome = 138;
        public const uint FlamesStack = 161;
        public const uint ACloneIsOnYou = 631;
        public const uint HerFrontLeftArm = 624;
        public const uint HerRearLeftArm = 625;
        public const uint HerRearRightArm = 644;
        public const uint HerFrontRightArm = 645;
        public const uint ItsFrontLeftArm = 628;
        public const uint ItsRearLeftArm = 629;
        public const uint ItsRearRightArm = 646;
        public const uint ItsFrontRightArm = 647;
    }

    public static class TetherId
    {
        public const ushort Rug = 355;
        public const ushort Chains = 9;
        public const ushort ClonesTarget = 17;
    }

    public static class Geometry
    {
        public const float WallsStandOut = 20f;
        public const float ClonesStandOut = 19.9f;
        public const float ClonesRideFor = 40f;
        public const float WheelStandsOut = 10f;
        public const float ATileIsWide = 10f;
        public const float SunCircletSpares = 8f;
        public const float PillarReaches = 10f;
        public const float StainReaches = 8f;
        // Past how far apart the two stood as they were chained.
        public const float ChainsStretch = 35f;
    }
}
