using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Scenarios.Umad;

// Dancing Mad P5's ids and shapes beyond UmadConstants, which holds what Flood, Celestriad and the exaflares use.
public static class UmadP5Constants
{
    public static class P5ActionId
    {
        public const uint UltimaRepeater = 0xBB40; // the bar, which hits no one
        public const uint UltimaRepeaterHit = 0xBB41;
        // His swing, which hits no one, then what it lands on the tanks, the healers and the DPS.
        public const uint FellForces = 0xC652;
        public const uint FellForcesTanks = 0xC653;
        public const uint FellForcesHealers = 0xC654;
        public const uint FellForcesDps = 0xC655;
        public const uint MaddeningOrchestra = 0xBB50;
        public const uint MaddeningOrchestraEncore = 0xBB51;
        public const uint Flare = 0xBB52;
        public const uint ChaoticFlare = 0xBB53;
        public const uint Holy = 0xBB54;
        public const uint FlareDiffusion = 0xBB55;
        public const uint ChaoticHoly = 0xBB56;
        public const uint Forsaken = 0xBB35;
        public const uint ForsakenAgain = 0xBB36;
        public const uint ForsakenGround = 0xBB37;
        public const uint ForsakenPuddle = 0xBB38;
        public const uint ForsakenBonds = 0xBB39;
        public const uint ForsakenNull = 0xBB3A;
    }

    public static class P5StatusId
    {
        public const ushort DirectionalDisregard = 0xEE0;
        public const ushort SurpriseFlare = 0x14E6;
        public const ushort SurpriseHoly = 0x14E7;
    }

    // Kefka's lines, as indexes of the director's battle talk.
    public static class P5Line
    {
        public const uint LetThePartyBegin = 0x26;
        public const uint NoFunAtAll = 0x28;
        public const uint MustDestroyMore = 0x29;
        public const uint WorthLiving = 0x2A;
        public const uint DestroyEverything = 0x2B;
        public const uint AllWorthless = 0x2C;
    }

    // Kefka's shouts, which show in the chat alone: each an NpcYell row and its voice line. UNVERIFIED: which voice line
    // is whose, paired in the order both sheets keep; upstream plays NoEscape's with Chaos End.
    public static class P5Shout
    {
        public static readonly (uint Yell, uint Voice) Laugh = (19494, 8206499);
        public static readonly (uint Yell, uint Voice) NoEscape = (19495, 8206500);
        public static readonly (uint Yell, uint Voice) ThatAllYouGot = (19496, 8206501);
        public static readonly (uint Yell, uint Voice) LetsDestroyEverything = (19497, 8206502);
    }

    public static class P5Duration
    {
        public const float Surprise = 6f;
        public const float HolyVuln = 3.96f;
    }

    public static class P5Geometry
    {
        public const float FlareDiffusionRadius = 25f;
        public const float HoleRadius = 8f;
        public const float HoleRing = 13.5f;
        public const float InnerPuddle = 6.75f;
    }

    public static class P5MapEffect
    {
        // The nine holes of ForsakenHoles, in its order.
        public const byte FirstHole = 0x14;
        // One more shows with each of Forsaken's rounds, and they all turn as the last cast begins, with one of its own.
        public const byte FirstRound = 0x1D;
        public const byte LastCast = 0x21;
        public const uint Shows = 0x00200010;
        public const uint LastCastShows = 0x00100008;
        public const uint RoundTurns = 0x00080004;
    }

    // Where Forsaken Ground can open the floor, in the order of the map effects that do.
    public static IReadOnlyList<Vector2> ForsakenHoles { get; } =
    [
        new(0f, 0f), new(P5Geometry.HoleRing, 0f), new(0f, -P5Geometry.HoleRing), new(-P5Geometry.HoleRing, 0f), new(0f, P5Geometry.HoleRing),
        new(P5Geometry.HoleRing, P5Geometry.HoleRing), new(P5Geometry.HoleRing, -P5Geometry.HoleRing),
        new(-P5Geometry.HoleRing, -P5Geometry.HoleRing), new(-P5Geometry.HoleRing, P5Geometry.HoleRing),
    ];

    // Where a baited puddle can land: on a hole's spot, or between the middle one and a corner's.
    public static IReadOnlyList<Vector2> PuddleSpots { get; } =
    [
        .. ForsakenHoles,
        new(P5Geometry.InnerPuddle, P5Geometry.InnerPuddle), new(P5Geometry.InnerPuddle, -P5Geometry.InnerPuddle),
        new(-P5Geometry.InnerPuddle, -P5Geometry.InnerPuddle), new(-P5Geometry.InnerPuddle, P5Geometry.InnerPuddle),
    ];
}
