namespace AnoMech.Scenarios.Fru.P3Oracle;

// The Oracle of Darkness's phase's ids that upstream's FruConstants lacks. Its nested classes are P3-prefixed so a file
// can take both statically.
public static class FruP3Constants
{
    public static class P3ActionId
    {
        // The raidwide her phase opens on, without a cast.
        public const uint Junction = 40226;
        public const uint AutoAttack = 40264;
        public const uint BlackHalo = 40290;
        public const uint MemorysEndCast = 40300;
        public const uint MemorysEnd = 40335;
    }

    public static class P3LockonId
    {
        // Black Halo's marker goes on the Oracle herself as its bar starts. UNVERIFIED what it draws.
        public const uint BlackHalo = 259;
    }
}
