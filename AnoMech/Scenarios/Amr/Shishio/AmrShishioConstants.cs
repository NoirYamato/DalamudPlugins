using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amr.Shishio;

public static class AmrShishioConstants
{
    public const byte Level = 90;

    public static class BNpcBaseId
    {
        public const uint Shishio = 16205;
        public const uint Raiun = 16206;
        public const uint Rairin = 16207;
        public const uint DevilishThrall = 16208;
        public const uint HauntingThrall = 16209;
    }

    public static class BNpcNameId
    {
        public const uint Shishio = 12428;
        public const uint Raiun = 12429;
        public const uint Rairin = 12430;
        public const uint DevilishThrall = 12434;
        public const uint HauntingThrall = 12435;
    }

    public static class ActionId
    {
        public const uint StormcloudSummons = 33823;
        public const uint Smokeater = 33824;
        public const uint SmokeaterAgain = 33825;
        // Unnamed: a cloud going into his mouth.
        public const uint CloudEaten = 33826;
        public const uint RokujoRevel = 33827;
        public const uint RokujoRevelAgain = 33828;
        public const uint RokujoRevelHits = 33829;
        public const uint LeapingLevinSmall = 33830;
        public const uint LeapingLevinMedium = 33831;
        public const uint LeapingLevinLarge = 33832;
        public const uint LightningBolt = 33833;
        public const uint LightningBoltHits = 33834;
        public const uint CloudToCloudThin = 33835;
        public const uint CloudToCloudMedium = 33836;
        public const uint CloudToCloudWide = 33837;
        public const uint NoblePursuit = 33838;
        public const uint NoblePursuitAgain = 33839;
        public const uint Levinburst = 33840;
        public const uint HauntingCry = 33841;
        public const uint RightSwipe = 33842;
        public const uint LeftSwipe = 33843;
        public const uint Reisho = 33844;
        public const uint VengefulSouls = 33845;
        public const uint VermilionAura = 33846;
        public const uint StygianAura = 33847;
        public const uint UnmitigatedExplosion = 33848;
        public const uint ThunderVortex = 33849;
        public const uint EyeOfTheThunderVortex = 33850;
        public const uint EyeOfTheThunderVortexThen = 33851;
        public const uint VortexOfTheThunderEye = 33852;
        public const uint VortexOfTheThunderEyeThen = 33853;
        public const uint UnnaturalWail = 33854;
        public const uint UnnaturalAilment = 33855;
        public const uint UnnaturalForce = 33856;
        public const uint Enkyo = 33857;
        public const uint SplittingCry = 33858;
        public const uint Slither = 33859;
        // Unnamed: he runs off to where he is next needed.
        public const uint Warp = 33860;
        public const uint Attack = 34528;
    }

    public static class StatusId
    {
        public const ushort DamageDown = 2911;
        public const ushort MagicVulnerabilityUp = 2941;
        public const ushort ScatteredWailing = 3563;
        public const ushort IntensifiedWailing = 3564;

        // The sim's own: just struck by an attack two of which at once kill.
        public const ushort JustStruck = SimOnlyStatus.First + 0;
    }

    public static class LockonId
    {
        public const uint SplittingCry = 471;
        public const uint StygianAura = 472;
    }

    public static class TetherId
    {
        public const ushort HauntingThrall = 1;
    }

    // The floor is round from Stormcloud Summons on, then square again. UNVERIFIED: the edge, and when it is sent.
    public static class MapEffect
    {
        public const byte Edge = 0x35;
        public const uint EdgeShows = 0x00020001;
        public const byte Floor = 0x34;
        public const uint Round = 0x00020001;
        public const uint Square = 0x00080004;
    }

    public static class Geometry
    {
        public const float Wall = 20f;
        public const float RevelIsWide = 14f;
        public const float RevelIsLong = 60f;
        public const float BoltReaches = 6f;
        public const float ReishoReaches = 6f;
        public const float StygianAuraReaches = 15f;
        public const float VermilionAuraReaches = 4f;

        // By how many clouds he has eaten.
        public static readonly IReadOnlyDictionary<AmrBreaths, float> LevinReaches = new Dictionary<AmrBreaths, float>
        {
            [AmrBreaths.One] = 8f,
            [AmrBreaths.Two] = 12f,
            [AmrBreaths.Three] = 23f,
        };

        public static readonly IReadOnlyDictionary<AmrBreaths, float> CloudToCloudIsWide = new Dictionary<AmrBreaths, float>
        {
            [AmrBreaths.One] = 2f,
            [AmrBreaths.Two] = 6f,
            [AmrBreaths.Three] = 12f,
        };
    }
}
