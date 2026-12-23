using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// P2's own ids and measures. What it shares with the other phases is DsrConstants', the knights P1 shares DsrKnights'.
public static class DsrP2Constants
{
    // King Thordan and the knights P1 never shows. UNVERIFIED: the layout instances left out (Thordan's, Janlenoux's,
    // Hermenost's and Haumeric's), and those three's gear, which the game's sheet gives; what it leaves out is built as the
    // others' is, with stand-in weapons.
    public static class P2Knights
    {
        public static readonly DsrKnight Thordan = new("King Thordan", 12604, DsrConstants.BNpcNameId.KingThordan, 0, DsrConstants.Appearance.KingThordan);
        public static readonly DsrKnight Janlenoux = new("Ser Janlenoux", 12632, 3635, 0,
            new NpcAppearance(MainHand: 0x1000100C9, OffHand: 0x100010065, Equipment: [0x30001, 0x30001, 0x0, 0x30001]), DressedByTheSheet: true);
        public static readonly DsrKnight Hermenost = new("Ser Hermenost", 12636, 3640, 0,
            new NpcAppearance(MainHand: 0x200300191, Equipment: [0x20002, 0x20002, 0x0, 0x50001]), DressedByTheSheet: true);
        public static readonly DsrKnight Haumeric = new("Ser Haumeric", 12638, 3643, 0,
            new NpcAppearance(MainHand: 0x400160321, Equipment: [0x20004, 0x20004, 0x0, 0xB0001]), DressedByTheSheet: true);
        public static readonly DsrKnight Vellguine = new("Ser Vellguine", DsrConstants.BNpcBaseId.SerVellguine, DsrConstants.BNpcNameId.SerVellguine,
            DsrConstants.LayoutId.SerVellguine, DsrConstants.Appearance.SerVellguine);
        public static readonly DsrKnight Paulecrain = new("Ser Paulecrain", DsrConstants.BNpcBaseId.SerPaulecrain, DsrConstants.BNpcNameId.SerPaulecrain,
            DsrConstants.LayoutId.SerPaulecrain, DsrConstants.Appearance.SerPaulecrain);
        public static readonly DsrKnight Ignasse = new("Ser Ignasse", DsrConstants.BNpcBaseId.SerIgnasse, DsrConstants.BNpcNameId.SerIgnasse,
            DsrConstants.LayoutId.SerIgnasse, DsrConstants.Appearance.SerIgnasse);
        public static readonly DsrKnight Guerrique = new("Ser Guerrique", DsrConstants.BNpcBaseId.SerGuerrique, DsrConstants.BNpcNameId.SerGuerrique,
            DsrConstants.LayoutId.SerGuerrique, DsrConstants.Appearance.SerGuerrique);
        public static readonly DsrKnight Noudenet = new("Ser Noudenet", DsrConstants.BNpcBaseId.SerNoudenet, DsrConstants.BNpcNameId.SerNoudenet,
            DsrConstants.LayoutId.SerNoudenet, DsrConstants.Appearance.SerNoudenet);
    }

    public static class P2BNpcBaseId
    {
        public const uint Brightsphere = 13070;
        public const uint HolyComet = 12591;
    }

    public static class P2BNpcNameId
    {
        public const uint Brightsphere = 4385;
        public const uint HolyComet = 11321;
    }

    public static class P2ActionId
    {
        public const uint BrightFlare = 0x62CF;
        public const uint HolyShieldBash = 0x62D1;
        public const uint HolyBladedance = 0x62D2;
        public const uint HolyBladedanceHit = 0x62D3;
        public const uint FaithUnmoving = 0x62DC;
        public const uint Attack = 0x63BB;
        public const uint ThordanReappears = 0x63BC;
        public const uint UltimateEnd = 0x63BD;
        public const uint UltimateEndHit = 0x63BE;
        public const uint ThordanWalks = 0x63BF;
        public const uint BroadSwingRight = 0x63C0;
        public const uint BroadSwingLeft = 0x63C1;
        public const uint BroadSwingHit = 0x63C2;
        public const uint ThordanJumps = 0x63C4;
        public const uint AscalonsMight = 0x63C5;
        public const uint AncientQuaga = 0x63C6;
        public const uint HeavenlyHeel = 0x63C7;
        public const uint AscalonsMercyConcealed = 0x63C8;
        public const uint AscalonsMercyConcealedHit = 0x63C9;
        public const uint LightningStorm = 0x63CC;
        public const uint LightningStormHit = 0x63CD;
        public const uint DragonsRage = 0x63CE;
        public const uint DragonsRageHit = 0x63CF;
        public const uint DragonsGaze = 0x63D0;
        public const uint DragonsGazeHit = 0x63D1;
        public const uint DragonsGlory = 0x63D2;
        public const uint StrengthOfTheWard = 0x63D3;
        public const uint SpiralThrust = 0x63D4;
        public const uint HeavyImpact = 0x63D5;
        public const uint HeavyImpactFirstRing = 0x63D6;
        public static readonly uint[] HeavyImpactRings = [0x63D7, 0x63D8, 0x63D9, 0x63DA];
        public const uint DimensionalCollapse = 0x63DB;
        public const uint DimensionalCollapsePool = 0x63DC;
        public const uint SkywardLeap = 0x63DD;
        public const uint Conviction = 0x63DE;
        public const uint ConvictionTower = 0x63DF;
        public const uint EternalConviction = 0x63E0;
        public const uint SanctityOfTheWard = 0x63E1;
        public const uint ShiningBlade = 0x63E2;
        public const uint SacredSever = 0x63E3;
        public const uint HiemalStorm = 0x63E6;
        public const uint HiemalStormHit = 0x63E7;
        public const uint HolyComet = 0x63E8;
        public const uint HolyCometLands = 0x63E9;
        public const uint HolyImpact = 0x63EA;
        public const uint HolyShieldBashCone = 0x63EB;
        public const uint KnightsOfTheRound = 0x63ED;
        public const uint HeavensStake = 0x6FAE;
        public const uint HeavensStakeCircle = 0x6FAF;
        public const uint HeavensStakeDonut = 0x6FB0;
        public const uint SecondConviction = 0x6FEA;
        public const uint SecondConvictionTower = 0x6FEB;
        public const uint FirstConviction = 0x737B;
        public const uint FirstConvictionTower = 0x737C;
    }

    public static class P2StatusId
    {
        public const ushort Paralysis = 216;
        public const ushort Heavy = 240;
        public const ushort Hysteria = 296;
        public const ushort Prey = 562;
        public const ushort AreaOfInfluenceUp = 1749;
        public const ushort Stun = 2656;
        public const ushort Discomposed = 2733;
        public const ushort IceResistanceDownII = 2903;
        public const ushort Burns = DsrConstants.StatusId.Burns;
        public const ushort Frostbite = 2946;
        public const ushort SlashingResistanceDown = 3130;
        public const ushort DownForTheCount = P1TheVault.DsrP1Constants.P1StatusId.DownForTheCount;
        // Held by whoever a hit has left too low for another like it.
        public const ushort BadlyHurt = SimOnlyStatus.First + 20;
    }

    public static class P2LockonId
    {
        public const uint SkywardLeap = 0x14A;
        public const uint FirstSword = 0x32;
        public const uint SecondSword = 0x33;
        public const uint Prey = 0x11D;
    }

    public static class P2TetherId
    {
        public const ushort HolyShieldBash = 84;
    }

    public static class P2KnockbackId
    {
        public const uint BroadSwing = 3;
        public const uint SpiralThrust = 79;
    }

    public static class P2EObjId
    {
        public const uint IcePuddle = 2012802;
        public const uint FirePuddle = 2012806;
    }

    public static class P2TimelineId
    {
        public const ushort ThordanLeaves = 4575;
        public const ushort UltimateEndPose = 3216;
    }

    // His stances for Ultimate End, and the one the knights around him take.
    public static class P2ModelState
    {
        public const byte ThordanPrays = 0x1B;
        public const byte ThordanRises = 0x1C;
        public const byte KnightPrays = 4;
    }

    public static class P2BattleTalk
    {
        public const uint InPursuitOfTheArchbishop = 32623;
        public const uint YourFeebleLight = 32601;
        public const uint OAscalon = 32604;
        public const uint YouSurvived = 32605;
    }

    public static class P2Yell
    {
        public const uint MyKnightsToArms = 2545;
        public const uint ThePowerIsMine = 13584;
        public const uint TheGloryIsMine = 13585;
        public const uint SerVellguineOnYourMark = 3782;
        public const uint ScamperAllYouWill = 3781;
        public const uint Charge = 3783;
        public const uint Yah = 2567;
        public const uint PrepareYourselves = 2563;
        public const uint Gahahaha = 2564;
        public const uint WithMeSerJanlenoux = 2550;
        public const uint EverAndAlways = 2551;
        public const uint SurgingAether = 2559;
        public const uint LetUsSettleThis = 2549;
        public const uint ShineForMe = 2547;
        public const uint SingForMe = 2548;
        public const uint YourJudgmentIsNigh = 2558;
        public const uint HeavensRainDeath = 2565;
        public const uint IWillTurnYouIntoAsh = 2557;
        public const uint BeFrozen = 2561;
    }

    public static class P2DirectorStep
    {
        public const uint StrengthOfTheWard = 0x25;
        public const uint SanctityOfTheWard = 0x2F;
        public const uint UltimateEnd = 0x39;
    }

    public static class P2Geometry
    {
        public const float Wall = DsrConstants.Geometry.ArenaRadius;
        public const float KnightsCalled = 8f;

        public const float DiversOut = 23f;
        public const float GuerriqueOut = 7f;
        public const float RingWidth = 6f;

        public const float LeapOut = 23f;
        public const float PaladinsOut = 10f;
        public const float GrinnauxOut = 15f;
        public const float InnerPoolsOut = 9f;
        // The one inner pool that lies south while Thordan is on a cardinal.
        public const float SouthPoolOut = 8f;
        public const float OuterPoolsOut = 18f;
        public const float PoolStarts = 3f;
        public const float PoolEnds = 9f;
        public const float StrengthTowersOut = 12f;
        public const float LeapRadius = 24f;
        public const float RageRadius = 8f;

        // UNVERIFIED: the tether's length a bare tank lives from; a little shorter it sometimes spares one.
        public const float BashKillsUnder = 24f;

        public const float ZephirinOut = 15f;
        public const float ZephirinStopsShortBy = 4.5f;
        public const float GazeOut = 25f;
        public const float EyeOut = 40f;
        public const float BladesStartOut = 5f;
        public const float BladeTurns = 112.5f;

        public const float MeteorKnightsOut = 6f;
        public const float FireOut = 8.5f;
        public const float FireRadius = 7f;
        public const float FireSafeWithin = 15f;
        public const float OuterTowersOut = 18f;
        public const float InnerTowersOut = 6f;
        public const float TowerRadius = 3f;
        public const float SecondTowersOut = 18f;
        // UNVERIFIED: the floor a puddle covers.
        public const float PuddleRadius = 7f;
        // UNVERIFIED to the tenth of a yalm.
        public const float CometsLinkWithin = 5f;
        public const float FaithUnmovingPush = 16f;

        public static readonly Placement ThordanAtTheEdge = new(new Vector3(0f, 0f, -19f), 0f);
        public static readonly Vector3 ThordanSwingsAt = new(0f, 0f, -9f);
    }

    // The eight called to Thordan's side, from north round to north-west.
    public static readonly IReadOnlyList<DsrKnight> StrengthKnights =
    [
        P2Knights.Paulecrain, P2Knights.Ignasse, P2Knights.Janlenoux, P2Knights.Guerrique,
        DsrKnights.Grinnaux, P2Knights.Hermenost, DsrKnights.Adelphel, P2Knights.Vellguine,
    ];

    public static readonly IReadOnlyList<DsrKnight> SanctityKnights =
    [
        P2Knights.Hermenost, DsrKnights.Grinnaux, P2Knights.Noudenet, P2Knights.Janlenoux,
        DsrKnights.Adelphel, DsrKnights.Charibert, DsrKnights.Zephirin, P2Knights.Haumeric,
    ];

    // All twelve round the wall for Ultimate End.
    public static readonly IReadOnlyList<(DsrKnight Knight, Vector3 Stands)> UltimateEndKnights =
    [
        (DsrKnights.Zephirin, new(-8.6f, 0f, -16.9f)), (P2Knights.Vellguine, new(8.6f, 0f, -16.9f)),
        (DsrKnights.Charibert, new(-15.4f, 0f, -11.2f)), (DsrKnights.Grinnaux, new(15.4f, 0f, -11.2f)),
        (DsrKnights.Adelphel, new(-18.8f, 0f, -3.0f)), (P2Knights.Paulecrain, new(18.8f, 0f, -3.0f)),
        (P2Knights.Haumeric, new(-18.1f, 0f, 5.9f)), (P2Knights.Guerrique, new(18.1f, 0f, 5.9f)),
        (P2Knights.Hermenost, new(-13.4f, 0f, 13.4f)), (P2Knights.Noudenet, new(13.4f, 0f, 13.4f)),
        (P2Knights.Janlenoux, new(-5.9f, 0f, 18.1f)), (P2Knights.Ignasse, new(5.9f, 0f, 18.1f)),
    ];

    // Shining Blade's charges: when each starts, and when each sphere it leaves starts its bar, in the order they burst.
    public static readonly IReadOnlyList<float> BladesChargeAt = [111.34f, 112.90f, 114.46f];
    public static readonly IReadOnlyList<float> SpheresBurstAfter = [2.45f, 2.77f, 3.12f, 4.06f, 4.37f, 4.72f, 5.62f, 5.93f, 6.28f];
    public const float FirstSeverAt = 111.25f;
    public static readonly IReadOnlyList<float> SeversAt = [111.25f, 113.03f, 114.81f, 116.60f];

    // UNVERIFIED to the tenth of a second: when each drop takes its spot, from when it lands.
    public static readonly IReadOnlyList<float> CometsAppearAt = [133.89f, 135.32f, 136.74f, 138.16f, 139.59f, 141.02f, 142.44f];
    public const float CometLandsAfter = 1.17f;

    public static class P2Mitigation
    {
        // Shares of the hit a human tank has to take off with Require tank mitigation on. UNVERIFIED.
        public const float AscalonsMercy = 0.25f;
        public const float AscalonsMight = 0.25f;
        public const float HeavenlyHeel = 0.43f;
        public const float HolyShieldBash = 0.35f;
    }

    public static float Radians(float degrees) => degrees * MathF.PI / 180f;

    // The rotation that looks along `degrees`.
    public static float RotationOf(float degrees) => Radians(180f - degrees);

    // `degrees` from north, clockwise.
    public static Vector3 At(float degrees, float radius) => Compass.AtBearing(Radians(degrees), radius);

    public static Placement AtFacingTheMiddle(float degrees, float radius) => new Placement(At(degrees, radius), 0f).Face(Vector3.Zero);

    public static float DegreesOf(Vector3 position)
    {
        var degrees = Compass.BearingOf(position) * 180f / MathF.PI;
        return degrees < 0f ? degrees + 360f : degrees;
    }

    // From `from` to `to`, between -180 and 180, positive clockwise.
    public static float Turn(float from, float to)
    {
        var turn = (to - from) % 360f;
        return turn > 180f ? turn - 360f : turn <= -180f ? turn + 360f : turn;
    }
}
