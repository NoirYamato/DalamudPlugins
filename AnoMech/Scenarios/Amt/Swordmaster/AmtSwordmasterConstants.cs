using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amt.Swordmaster;

public static class AmtSwordmasterConstants
{
    public const byte Level = 100;

    public static class BNpcBaseId
    {
        public const uint Swordmaster = 19226;
        public const uint SmallSword = 19227;
        // One end of a line that bends: it runs from the wall to the joint and on to its player.
        public const uint LineSword = 19228;
        public const uint Rock = 19229;
        public const uint Joint = 19230;
        public const uint LargeSword = 19518;
    }

    public static class BNpcNameId
    {
        public const uint Swordmaster = 14323;
        public const uint Rock = 14324;
        public const uint ForceOfWill = 14326;
    }

    public static class EObjId
    {
        public const uint Lava = 0x1EBF72;
        public const uint SilentHeat = 0x1EBF73;
        public const uint FireUnderARock = 0x1EBFC8;
    }

    public static class ActionId
    {
        public const uint Attack = 45128;
        public const uint Dash = 46607;
        public const uint SteelsbreathRelease = 46686;
        public const uint JumpNearAlone = 46687;
        public const uint JumpFarAlone = 46688;
        public const uint JumpNearShared = 46689;
        public const uint JumpFarShared = 46690;
        public const uint HeavensCircle = 46691;
        public const uint HeavensRing = 46692;
        public const uint MaleficQuartering = 46693;
        // The first of four, in AmtSide's order.
        public const uint FirstMaleficInfluence = 46694;
        public const uint MaleficPortentBar = 46698;
        public const uint MaleficPortent = 46699;
        public const uint ShiftingHorizon = 46700;
        public const uint LashOfLight = 46701;
        public const uint UnyieldingWillFirstLeg = 46702;
        public const uint UnyieldingWillLastLeg = 46703;
        public const uint EchoingOrbitBar = 46704;
        public const uint EchoingHush = 46705;
        public const uint EchoingOrbit = 46706;
        public const uint EchoingEightBar = 46707;
        public const uint EchoingEight = 46708;
        public const uint SilentEight = 46711;
        public const uint ResoundingSilence = 46712;
        public const uint WaitingWoundsBar = 46713;
        public const uint WaitingWounds = 46714;
        public const uint MawOfTheWolfBar = 46715;
        public const uint MawOfTheWolf = 46716;
        public const uint FangsBar = 46717;
        public const uint FangsSwing = 46718;
        public const uint Fangs = 46719;
        public const uint SteelsbreathReleaseWithLava = 46720;
        public const uint SteelHorizon = 46721;
        public const uint WillOfTheUnderworldLong = 46722;
        public const uint MaleficAlignmentBar = 46723;
        public const uint MaleficAlignment = 46724;
        public const uint SilentHeat = 46725;
        public const uint FallingRock = 46727;
        public const uint SmallPlummet = 46728;
        public const uint LargePlummet = 46729;
        public const uint Plummet = 46730;
        public const uint SteelsbreathBonds = 46731;
        public const uint SteelScream = 46732;
        public const uint CardinalHorizons = 46733;
        public const uint WillOfTheUnderworld = 46749;
        public const uint NearAlone = 47566;
        public const uint FarAlone = 47567;
        public const uint NearShared = 47568;
        public const uint FarShared = 47569;
        public const uint LargeWillOfTheUnderworld = 47763;
        public const uint UnyieldingWill = 48653;
    }

    public static class StatusId
    {
        // The fight's own row (2518) holds nobody in the sim; this one shows the same.
        public const ushort Bind = 564;
        public const ushort DamageDown = 2911;
        public const ushort PhysicalVulnerabilityUp = 2940;
        public const ushort BleedsInTheHeat = 3077;
        public const ushort BleedsOutOfTheHeat = 3078;
        // Malefic with no side of it shut; each side adds its own bit, in AmtSide's order.
        public const ushort MaleficWithNoSide = 4772;

        // The sim's own: just struck by an attack two of which at once kill.
        public const ushort JustStruck = SimOnlyStatus.First + 0;
    }

    public static class LockonId
    {
        public const uint GoodSide = 136;
        public const uint BadSide = 137;
        public const uint First = 332;
        public const uint Second = 333;
        public const uint Silence = 499;
        public const uint Fangs = 572;
        public const uint Prey = 652;
        public const uint Bonds = 653;
    }

    public static class TetherId
    {
        public const ushort Bonds = 163;
        public const ushort UnyieldingWill = 371;

        // A Malefic Portent's, by the side it comes from.
        public static ushort Portent(AmtSide side) => side switch
        {
            AmtSide.North => 357,
            AmtSide.East => 358,
            AmtSide.West => 359,
            _ => 360,
        };
    }

    public static class Geometry
    {
        public const float Wall = 20f;
        public const float LineIsWide = 4f;
        public const float RingSpares = 8f;
        public const float WoundsStandApart = 13.33f;
        public const float SmallSwordsStandAt = 5f;
        public const float LargeSwordsStandAt = 10f;
        public const float SilentHeatReaches = 8f;
        public const float SmallPlummetReaches = 5f;
        public const float LargePlummetReaches = 10f;
        public const float RocksStandAt = 5.5f;
        public const float FireUnderARockReaches = 2.5f;
        public const float ARocksShadowIsWide = 3.6f;
        // UNVERIFIED: both, as nobody was seen well inside either.
        public const float PlummetKillsWithin = 24f;
        public const float PlummetKillsATankWithin = 15f;
        // UNVERIFIED: that the bonds snap here, and that they are given so long.
        public const float BondsSnapPast = 30f;
        public const float BondsHoldFor = 8f;
    }

    // UNVERIFIED: the slot, the beat, and that anything shows as the ground past the floor turns deadly.
    public static class MapEffect
    {
        public const byte Edge = 0x00;
        public const uint EdgeTurnsDeadly = 0x00020001;
    }

    // An event object's state and the bits it sets.
    public static class Beat
    {
        public static readonly (uint State, uint Mask) LavaRises = (1, 2);
        public static readonly (uint State, uint Mask) LavaSinks = (4, 8);
    }
}
