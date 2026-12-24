using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ass.ZelessGah;

public static class AssZelessGahConstants
{
    public const byte Level = 90;

    public static class BNpcBaseId
    {
        public const uint ZelessGah = 14817;
        public const uint Emitter = 14818;
        public const uint Rod = 14819;
        public const uint BallOfFire = 14820;
        public const uint ArcaneFont = 14821;
    }

    public static class BNpcNameId
    {
        public const uint ZelessGah = 11393;
        // UNVERIFIED: which of the two the wires carry and which the rods.
        public const uint Emitter = 11394;
        public const uint Rod = 11395;
        public const uint BallOfFire = 11396;
        public const uint ArcaneFont = 11397;
    }

    public static class EObjId
    {
        public const uint Portal = 2013025;
    }

    // The portal's own beats. UNVERIFIED: its coming, and what each looks like.
    public static class PortalBeat
    {
        public static readonly (uint State, uint Mask) Comes = (0x0001, 0x0002);
        public static readonly (uint State, uint Mask) PointsClockwise = (0x0040, 0x0080);
        public static readonly (uint State, uint Mask) PointsCounterclockwise = (0x0100, 0x0200);
        public static readonly (uint State, uint Mask) Carries = (0x0010, 0x0020);
        public static readonly (uint State, uint Mask) Goes = (0x0004, 0x0008);
    }

    public static class ActionId
    {
        public const uint Attack = 872;
        public const uint LightUp = 29845;
        public const uint LasersOn = 29847;
        public const uint InfernBrand = 29841;
        public const uint CrypticPortal = 29844;
        public const uint InfernWard = 29846;
        public const uint CastShadow = 29850;
        public const uint PureFire = 29855;
        public const uint FiresteelStrike = 29872;
        public const uint BlessedBeacon = 29875;
        public const uint CrypticFlames = 29878;
        public const uint InfernWave = 29882;
        public const uint Banishment = 29884;
        public const uint Brandfire = 29885;
        public const uint WarpToTheMiddle = 29886;
        public const uint Burn = 30395;
        public const uint TrespassersPyre = 30396;
        public const uint FirstShadow = 30397;
        public const uint SecondShadow = 30398;
        public const uint PureFirePuddle = 30399;
        public const uint BlazingBenifice = 30401;
        public const uint FiresteelFracture = 30404;
        public const uint ShowOfStrength = 30405;
        public const uint FirstStrike = 30406;
        public const uint SecondStrike = 30407;
        public const uint FirstBeacon = 30408;
        public const uint SecondBeacon = 30409;
        public const uint CutAWire = 30410;
        public const uint WireFailure = 30411;
        public const uint BigBurst = 30412;
        public const uint InfernWaveCone = 30413;
    }

    public static class StatusId
    {
        // On an emitter and a rod, each with a row of its own as its param.
        public const ushort InfernBrand = 2397;
        public const ushort Stun = 2656;
        public const ushort DamageDown = 2911;
        public const ushort MagicVulnerabilityUp = 2941;
        public const ushort OwnPortal = 2970;
        // While in the fire round the floor, then for a while after.
        public const ushort BurnsInTheFire = 3065;
        public const ushort BurnsOutOfTheFire = 3066;
        // The First to the Fourth, in order.
        public const ushort FirstBrand = 3268;
        public const ushort FirstFlame = 3272;
        public const ushort CallOfThePortal = 3276;
        public const ushort RiteOfPassage = 3277;
        public const ushort ForbiddenPassageFromTheStart = 3278;
        public const ushort ForbiddenPassage = 3279;

        // The sim's own: just struck by an attack two of which at once kill.
        public const ushort JustStruck = SimOnlyStatus.First + 0;
    }

    public static class StatusParam
    {
        public const ushort Laser = 0x1C1;
        // The First to the Fourth, in order.
        public const ushort FirstOrangeWire = 0x1C2;
        public const ushort FirstBlueWire = 0x1C6;
        public const ushort Rod = 0x1CC;
        public const ushort LaserOn = 0x1F3;
    }

    public static class LockonId
    {
        public const uint TankBuster = 230;
    }

    // UNVERIFIED, as are when it is sent and that it rests at 1 before.
    public static class MapEffect
    {
        public const byte Edge = 2;
        public const uint EdgeBurns = 0x00080004;
    }

    public static class Geometry
    {
        public const float WestWall = -15f, EastWall = 15f, NorthWall = -20f, SouthWall = 20f;
        public const float PortalIsLong = 10f;

        // UNVERIFIED: how near a wire or a laser counts as a touch, and how near a portal's end as standing on it.
        public const float TouchesWithin = 0.5f;
        public const float StandsOnAPortalWithin = 1.5f;
    }
}
