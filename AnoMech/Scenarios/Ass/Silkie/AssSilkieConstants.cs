using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ass.Silkie;

public static class AssSilkieConstants
{
    public const byte Level = 90;

    public static class BNpcBaseId
    {
        public const uint Silkie = 14837;
        public const uint Puff = 14838;
        public const uint Ewer = 14839;
    }

    public static class BNpcNameId
    {
        public const uint Silkie = 11369;
        public const uint Puff = 11370;
        public const uint Ewer = 11371;
    }

    public static class ActionId
    {
        public const uint Attack = 870;
        public const uint CarpetBeater = 30578;
        public const uint TotalWash = 30579;
        public const uint SqueakyCleanEast = 30580;
        public const uint SqueakyCleanWest = 30581;
        public const uint FirstSweep = 30582;
        public const uint SecondSweep = 30583;
        public const uint LastSweepEast = 30584;
        public const uint LastSweepWest = 30585;
        public const uint BracingSuds = 30586;
        public const uint ChillingSuds = 30587;
        public const uint FizzlingSuds = 30588;
        public const uint SoapsUp = 30589;
        public const uint SoapsUpCone = 30592;
        public const uint SlipperySoapBar = 30593;
        public const uint SlipperySoapBlue = 30595;
        public const uint SlipperySoapGreen = 30596;
        public const uint SlipperySoapYellow = 30597;
        public const uint SoapedCross = 30598;
        public const uint SoapedDonut = 30599;
        public const uint SoapedCone = 30600;
        public const uint FreshPuff = 30601;
        public const uint SoapingSpree = 30602;
        public const uint SpreeCross = 30603;
        public const uint SpreeDonut = 30604;
        public const uint SpreeCone = 30605;
        public const uint PuffsSoapingSpree = 30606;
        public const uint DustBluster = 30607;
        public const uint EasternEwers = 30608;
        public const uint BrimOver = 30609;
        public const uint Rinse = 30610;
        public const uint PuffJumps = 30611;
        public const uint PuffLands = 30612;
        public const uint BuffetedPuffs = 30698;
        public const uint SoapsudStatic = 30702;
        // Unnamed: the marker on whom Slippery Soap goes at.
        public const uint SoapGoesAt = 31227;
    }

    public static class StatusId
    {
        public const ushort ForkedLightning = 587;
        public const ushort DeepFreeze = 1254;
        public const ushort Bleeding = 2088;
        // On a tethered puff and on an ewer about to pour, each with a row of its own as its param.
        public const ushort PuffArrow = 2056;
        public const ushort EwerPours = 2397;
        public const ushort DamageDown = 2911;
        // While on the purple floor, then for a while after.
        public const ushort BleedingOnTheEdge = 3077;
        public const ushort BleedingOffTheEdge = 3078;
        public const ushort TailGreen = 3297;
        public const ushort TailBlue = 3298;
        public const ushort TailYellow = 3299;
        public const ushort PuffGreen = 3305;
        public const ushort PuffBlue = 3306;
        public const ushort PuffYellow = 3307;

        // The sim's own: just struck by an attack two of which at once kill.
        public const ushort JustStruck = SimOnlyStatus.First + 0;
    }

    public static class StatusParam
    {
        public const ushort PuffArrow = 364;
        public const ushort EwerPours = 492;
    }

    public static class LockonId
    {
        public const uint PuffTether = 172;
        public const uint TankBuster = 218;
    }

    public static class TetherId
    {
        public const ushort Puff = 216;
    }

    // UNVERIFIED, as is when it is sent.
    public static class MapEffect
    {
        public const byte Edge = 1;
        public const uint EdgeShows = 0x00020001;
    }

    public static class Geometry
    {
        public const float DonutReaches = 5f;
        public const float PuffsJumpFar = 10f;
        public const float EwersStandOut = 20f;

        // UNVERIFIED: how close two puffs may land.
        public const float PuffsApart = 4f;
    }
}
