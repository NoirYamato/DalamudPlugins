using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ass.Gladiator;

public static class AssGladiatorConstants
{
    public const byte Level = 90;

    public static class BNpcBaseId
    {
        public const uint Gladiator = 14864;
        public const uint Mirage = 14865;
        public const uint Visage = 14866;
        public const uint Regret = 14867;
    }

    public static class BNpcNameId
    {
        public const uint Gladiator = 11387;
        public const uint Mirage = 11388;
        public const uint Visage = 11389;
        public const uint Regret = 11390;
    }

    public static class ActionId
    {
        public const uint Attack = 870;
        // Unnamed: the marker on whom Sculptor's Passion goes at.
        public const uint PassionGoesAt = 26708;
        // Unnamed: his jump to the middle.
        public const uint ToTheMiddle = 30265;
        public const uint RushOfMightOneGlow = 30618;
        public const uint RushOfMightTwoGlows = 30619;
        public const uint RushOfMightThreeGlows = 30620;
        public const uint RushOfMightAhead = 30621;
        public const uint RushOfMightBehind = 30622;
        public const uint RingOfMightOutOneGlow = 30623;
        public const uint RingOfMightOutTwoGlows = 30624;
        public const uint RingOfMightOutThreeGlows = 30625;
        public const uint RingOfMightInOneGlow = 30626;
        public const uint RingOfMightInTwoGlows = 30627;
        public const uint RingOfMightInThreeGlows = 30628;
        public const uint WrathOfRuin = 30629;
        public const uint RackAndRuin = 30630;
        public const uint CurseOfTheMonument = 30632;
        public const uint ChainsOfResentment = 30633;
        public const uint SunderedRemains = 30634;
        public const uint ColossalWreck = 30635;
        public const uint Explosion = 30636;
        public const uint MassiveExplosion = 30637;
        public const uint SculptorsPassionBar = 30638;
        public const uint HatefulVisage = 30640;
        public const uint GoldenFlame = 30641;
        public const uint SilverFlame = 30642;
        public const uint FlashOfSteel = 30643;
        public const uint MightySmite = 30644;
        public const uint SpecterOfMight = 30645;
        public const uint CurseOfTheFallen = 30646;
        public const uint EchoOfTheFallen = 30647;
        public const uint ThunderousEcho = 30648;
        public const uint LingeringEchoes = 30649;
        public const uint ScreamOfTheFallen = 30650;
        public const uint NothingBesideRemainsBar = 30652;
        public const uint NothingBesideRemains = 30653;
        public const uint AccursedVisage = 30654;
        // Unnamed: the turning sign under Ring of Might.
        public const uint RingOfMightSign = 30655;
        public const uint SculptorsPassion = 31220;
    }

    public static class StatusId
    {
        public const ushort MagicVulnerabilityUp = 2091;
        public const ushort DamageDown = 2911;
        public const ushort FirstInLine = 3004;
        public const ushort SecondInLine = 3005;
        public const ushort EchoOfTheFallen = 3290;
        public const ushort ScreamOfTheFallen = 3291;
        public const ushort LingeringEchoes = 3292;
        public const ushort ThunderousEcho = 3293;
        public const ushort ChainsOfResentment = 3294;
        public const ushort GildedFate = 3295;
        public const ushort SilveredFate = 3296;

        // The sim's own: just struck by an attack two of which at once kill.
        public const ushort JustStruck = SimOnlyStatus.First + 0;
    }

    public static class LockonId
    {
        public const uint Spread = 23;
        public const uint TankBuster = 218;
        public const uint Monument = 326;
    }

    public static class TetherId
    {
        public const ushort Chains = 163;
    }

    public static class Geometry
    {
        public static readonly Vector3 WaitsForThePull = new(0f, 0f, -10f);

        public const float MiragesStandOut = 15f;
        public const float CirclesStandOut = 14f;
        public const float TowersStandOut = 7.5f;
        public const float RegretsStandOut = 19.9f;

        // UNVERIFIED to a few yalms: how far apart a chained pair breaks it.
        public const float ChainsBreakPast = 25f;
    }
}
