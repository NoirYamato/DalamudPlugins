using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amr.Moko;

public static class AmrMokoConstants
{
    public const byte Level = 90;

    public static class BNpcBaseId
    {
        public const uint Moko = 16270;
        public const uint Shadow = 16271;
        public const uint Archer = 16272;
        public const uint Claw = 16273;
        public const uint Katana = 16274;
    }

    public static class BNpcNameId
    {
        public const uint Moko = 12357;
        public const uint Shadow = 12358;
        public const uint Archer = 12360;
        public const uint Claw = 12361;
        public const uint Katana = 12364;
    }

    public static class ActionId
    {
        public const uint Attack = 34055;
        public const uint BoundlessScarletBar = 34201;
        public const uint BoundlessAzureBar = 34205;
        public const uint WarpToTheMiddle = 34223;
        public const uint SoldiersOfDeath = 34195;
        public const uint Fleeting = 34242;
        public const uint FleetingJump = 34243;
        public const uint ShadowTwin = 34247;
        public const uint TwinsDoubleIai = 34248;
        public const uint TwinsJump = 34249;
        public const uint FarEdge = 34264;
        public const uint NearEdge = 34265;
        public const uint InvocationOfVengeance = 34267;
        public const uint UnboundSpirit = 34284;
        public const uint AzureCoil = 34285;
        public const uint TwinsFirstCut = 34297;
        public const uint TouchingShadowsRelease = 34301;
        public const uint IronRain = 34302;
        public const uint IronStorm = 34303;
        public const uint ScarletAuspice = 34304;
        public const uint BoundlessScarlet = 34305;
        public const uint Explosion = 34306;
        public const uint AzureAuspice = 34307;
        public const uint BoundlessAzure = 34308;
        public const uint Upwell = 34309;
        public const uint UpwellsWave = 34310;
        public const uint AccursedEdge = 34311;
        public const uint VengefulFlame = 34312;
        public const uint VengefulPyre = 34313;
        public const uint MoonlessNight = 34314;
        public const uint LastClearout = 34315;
        public const uint KenkiRelease = 34316;
        public const uint LateralSlice = 34317;
        public const uint SheathesAfterOrange = 34591;
        public const uint SheathesAfterBlue = 34592;
        public const uint IronRainAgain = 34729;
        public const uint IronStormAgain = 34730;
        public const uint Clearout = 35874;
        public const uint SecondClearout = 35880;
    }

    public static class StatusId
    {
        // On a diamond of his, on a claw and on an archer, each with a row of its own as its param.
        public const ushort Shows = 2056;
        public const ushort Swords = 2193;
        // The fight's own row (2518) holds nobody in the sim; this one shows the same.
        public const ushort Bind = 564;
        public const ushort DamageDown = 2911;
        public const ushort MagicVulnerabilityUp = 2941;
        // The blade over his head that a cut to come goes out from.
        public const ushort Giri = 2970;
        public const ushort RatAndMouse = 3609;
        public const ushort VengefulFlame = 3610;
        public const ushort VengefulPyre = 3611;

        // The sim's own: just struck by an attack two of which at once kill.
        public const ushort JustStruck = SimOnlyStatus.First + 0;
    }

    public static class StatusParam
    {
        public const ushort SwordsAtRest = 614;
        public const ushort SwordsOrange = 615;
        public const ushort SwordsBlue = 616;
        public const ushort ShadowsSwords = 225;

        public const ushort FarEdge = 620;
        public const ushort NearEdge = 621;
        public const ushort Claw = 599;
        public const ushort ArcherOfRain = 488;
        public const ushort ArcherOfStorm = 94;
    }

    public static class LockonId
    {
        public const uint TankBuster = 230;
    }

    public static class TetherId
    {
        public const ushort ShadowsTouch = 1;
        public const ushort RatAndMouse = 17;
    }

    public static class MapEffect
    {
        // UNVERIFIED: no log shows it.
        public const byte Floor = 0x2B;
        public const uint FloorChanges = 0x00020001;
        // The lines on the floor, in AmrLine's order.
        public const byte FirstOrangeLine = 0x2C;
        // UNVERIFIED: that the blue ones come in the orange ones' order.
        public const byte FirstBlueLine = 0x30;
        public const uint Comes = 0x00010001;
        public const uint Glows = 0x00100020;
    }

    public static class Geometry
    {
        public const float CoilReaches = 6f;
        public const float LineIsWide = 10f;
        public const float ExplosionIsWide = 30f;
        public const float WaveIsWide = 5f;
        // Wider than its sheet row has it.
        public const float ClearoutReaches = 27f;
        public const float ClawsStandOut = 25f;
        public const float ShadowsStandOut = 8f;
        public const float HeLandsBehind = 3f;
        public const float AShadowLandsBehind = 1f;
        public const float ShadowsTouchWithin = 6f;
        public const float WallsStandOut = 20f;
        public const float ArchersAimAt = 13f;
    }
}
