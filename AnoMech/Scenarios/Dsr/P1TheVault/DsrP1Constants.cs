using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

// P1's own ids and measures. The knights are DsrKnights', the prison DsrPlanarPrison's, Charibert's cuts DsrBrightwings'.
public static class DsrP1Constants
{
    public static class P1BNpcBaseId
    {
        public const uint AetherialTear = 13071;
        public const uint Brightsphere = 13070;
        public const uint Haurchefant = 13117;
        public const uint SpearOfTheFury = 11810;
    }

    public static class P1BNpcNameId
    {
        public const uint AetherialTear = 3293;
        public const uint Brightsphere = 4385;
        public const uint Haurchefant = 1455;
        public const uint SpearOfTheFury = 11320;
    }

    // UNVERIFIED: his armour and shield, which the client draws from the parts of his spawn, are left out.
    public static readonly NpcAppearance HaurchefantLooks = new(Customize:
        [2, 0, 1, 75, 3, 2, 2, 1, 0, 146, 154, 25, 96, 6, 2, 146, 2, 5, 3, 0, 0, 50, 1, 50, 0, 0]);

    public static class P1ActionId
    {
        public const uint AdelphelAttack = 0x6F73;
        public const uint GrinnauxAttack = 0x6F74;
        public const uint BrightbladesSteel = 0x62CC;
        public const uint TheBullsSteel = 0x62CD;
        public const uint ShiningBlade = 0x62CE;
        public const uint BrightFlare = 0x62CF;
        public const uint HoliestHallowing = 0x62D0;
        public const uint HolyShieldBash = 0x62D1;
        public const uint HolyBladedance = 0x62D2;
        public const uint HolyBladedanceHit = 0x62D3;
        public const uint HoliestOfHoly = 0x62D4;
        public const uint Execution = 0x62D5;
        public const uint HyperdimensionalSlash = 0x62D6;
        public const uint HyperdimensionalSlashLine = 0x62D7;
        public const uint DimensionalTorsion = 0x62D8;
        public const uint DimensionalPurgation = 0x62D9;
        public const uint EmptyDimension = 0x62DA;
        public const uint FullDimension = 0x62DB;
        public const uint FaithUnmoving = 0x62DC;
        public const uint Heavensblaze = 0x62DD;
        public const uint Heavensflame = 0x62DE;
        public const uint HolyChain = 0x62E0;
        public const uint SpearOfTheFury = 0x62E2;
        public const uint Shockwave = 0x62E3;
        public const uint GrinnauxLeaps = 0x62E9;
        public const uint HyperdimensionalSlashAgain = 0x6315;
        public const uint HolyShieldBashCone = 0x63EB;
        public const uint HyperdimensionalSlashCone = 0x63EE;
    }

    public static class P1StatusId
    {
        public const ushort DownForTheCount = 3165;
        public const ushort Heavy = 240;
        // Held between Holy Chain and Heavensflame, which together kill.
        public const ushort SearedByHolyChain = SimOnlyStatus.First + 10;

        // Haurchefant under the spear: the poses his params pick, and what stops his healing.
        public const ushort HaurchefantHolds = 2193;
        public const ushort HaurchefantHoldsParam = 294;
        public const ushort HaurchefantPose = 2056;
        public const ushort HaurchefantPoseParam = 295;
        public const ushort HaurchefantFalls = 2659;
        public const ushort HaurchefantFallsParam = 2228;
        public const ushort HpRecoveryDown = 2978;
    }

    public static class P1LockonId
    {
        public const uint HyperdimensionalSlash = 234;
    }

    public static class P1TetherId
    {
        public const ushort Tear = 1;
    }

    public static class P1TimelineId
    {
        public const ushort HaurchefantRises = 4563;
    }

    public const byte HaurchefantKneels = 0x1B;

    public static class P1Yell
    {
        public const uint IllCutYouToPieces = 3103;
        public const uint ThePowerItFillsMe = 2519;
        public const uint WitnessMe = 2520;
        public const uint HowWasThat = 2522;
        public const uint DownWithYou = 3107;
        public const uint Hahaha = 3105;
        public const uint LetUsSeeHowYouHandleThis = 2523;
        public const uint FilthyRats = 3464;
        public const uint BegoneWithYou = 3466;
        public const uint ThisEndsHere = 3106;
        public const uint AndNowTheFinalCurtain = 3467;
        public const uint LookOut = 13578;
        public const uint Fall = 13579;
    }

    public static class P1Geometry
    {
        public const float Wall = DsrConstants.Geometry.ArenaHalfWidth;
        public static readonly Placement AdelphelPull = new(new Vector3(-8f, 0f, -17f), 0f);
        public static readonly Placement GrinnauxPull = new(new Vector3(8f, 0f, -17f), 0f);
        public static readonly Placement CharibertPull = new(new Vector3(0f, 0f, -30f), 0f);
        public static readonly Placement ZephirinStands = new(new Vector3(22f, 0f, 0f), -MathF.PI / 2f);
        public static readonly Placement HaurchefantStands = new(Vector3.Zero, MathF.PI / 2f);
        public static readonly Placement SpearStands = new(new Vector3(1f, 0f, 0f), -MathF.PI / 2f);

        // Empty Dimension spares whoever is within it of Grinnaux, Full Dimension whoever is outside it.
        public const float DimensionRadius = 6f;
        public const float FaithUnmovingPush = 16f;
        public const float ChainsBreakPast = 36f;

        public const float TearReach = 9f;
        public const float TearsLinkWithin = 10f;
        public const float BrightFlareRadius = 9f;
    }

    // Shining Blade's spheres in the order they burst: how far out, on which bearing from the cardinal Adelphel starts on,
    // counted toward his first dash, and when each one's bar starts.
    public static readonly IReadOnlyList<(float Radius, float Bearing, float Bar)> Brightspheres =
    [
        (22f, 0f, 64.27f), (15.6f, 45f, 64.58f), (22f, 90f, 64.94f), (7.5f, 90f, 65.39f), (7.5f, 270f, 65.70f), (22f, 270f, 66.06f),
        (15.6f, 225f, 66.46f), (22f, 180f, 66.77f), (7.5f, 180f, 67.53f), (7.5f, 0f, 67.84f), (22f, 0f, 68.19f),
    ];

    // The cardinals each dash runs between, on the same bearings.
    public static readonly IReadOnlyList<(float From, float To, float At)> Dashes =
        [(0f, 90f, 62.90f), (90f, 270f, 63.96f), (270f, 180f, 65.03f), (180f, 0f, 66.10f)];

    // Where the marked players stand for Hyperdimensional Slash, west to east: the first four north, the next four south.
    public static readonly IReadOnlyList<Vector2> NorthBeams = [new(-14.5f, -8.3f), new(-7.1f, -13.4f), new(6.8f, -12.1f), new(14.1f, -7.8f)];
    public static readonly IReadOnlyList<Vector2> SouthBeams = [new(-14.8f, 9.4f), new(-7.8f, 14.6f), new(7.0f, 14.1f), new(14.2f, 8.5f)];

    // Where a line from the middle through `player` meets the wall, which is where its tear opens.
    public static Vector3 OnTheWall(Vector3 player)
    {
        var out_ = new Vector2(player.X, player.Z);
        if (out_.LengthSquared() < 1e-4f) out_ = new Vector2(0f, 1f);
        var spot = out_ * (P1Geometry.Wall / MathF.Max(MathF.Abs(out_.X), MathF.Abs(out_.Y)));
        return new Vector3(spot.X, 0f, spot.Y);
    }

    public static class P1Mitigation
    {
        // Shares of the hit a human tank has to take off with Require tank mitigation on. UNVERIFIED: worked out from the
        // hits' size against a tank's health at the duty's level sync.
        public const float HolyShieldBash = 0.7f;
        public const float Execution = 0.4f;
    }
}
