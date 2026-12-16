namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

// The Usurper and Oracle's phase's ids that upstream's FruConstants lacks. Its nested classes are P4-prefixed so a file
// can take both statically.
public static class FruP4Constants
{
    public static class P4ActionId
    {
        public const uint UsurperAutoAttack = 40177;
        public const uint WyrmAutoAttack = 40178;
        public const uint Materialization = 40246;
        public const uint MornAfahCast = 40249;
        public const uint MornAfah = 40250;
        public const uint OracleMornAfahCast = 40304;
    }
}
