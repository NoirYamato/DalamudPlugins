namespace AnoMech.Scenarios.Umad;

// Dancing Mad P3's ids and shapes beyond UmadConstants, which holds what Limit Cut and Black Hole use.
public static class UmadP3Constants
{
    public static class P3ActionId
    {
        // Kefka's, just before Chaos and Exdeath appear.
        public const uint DefinitionOfInsanity = 0xBAE2;
        public const uint Max = 0xBAE5;
        public const uint BowelsOfAgony = 0xBAF2;
        // As an element runs out, on its holder.
        public const uint StrayFlames = 0xBAF3;
        public const uint StraySpray = 0xBAF6;
        // The fire crystal's answer to Stray Flames, then the water crystal's to Stray Spray.
        public const uint Inferno = 0xBAF4;
        public const uint Tsunami = 0xBAF5;
        public const uint ThunderIIICircle = 0xBB12;
        public const uint Trance = 0xC2D6;
    }

    public static class P3EObjId
    {
        public const uint FireCrystal = 2015290;
        public const uint WaterCrystal = 2015291;
        // UNVERIFIED, all four: the wind crystal's own ids run on from these. The layout ids go NE, SE, SW, NW.
        public const uint FireCrystalLayoutIdBase = 0xBC185D;
        public const uint WaterCrystalLayoutIdBase = 0xBC1861;
        public const uint FireCrystalArg2 = 0x00410003;
        public const uint WaterCrystalArg2 = 0x00420003;
    }

    public static class P3StatusId
    {
        public const ushort Entropy = 0x640;
        public const ushort DynamicFluid = 0x641;
    }

    public static class P3TetherId
    {
        public const ushort ExdeathCasts = 0x40;
    }

    // Kefka's lines, as indexes of the director's battle talk.
    public static class P3Line
    {
        public const uint NothingICantDo = 0x15;
        public const uint OtherToys = 0x16;
        public const uint MarvelousSensation = 0x17;
        public const uint BigAmbitions = 0x1A;
        public const uint BigBody = 0x1B;
        public const uint TakeThis = 0x1C;
        public const uint Kaboom = 0x1D;
        public const uint DanceForMe = 0x1E;
    }

    public static class P3Duration
    {
        public const float ShortElement = 19f;
        public const float LongElement = 46f;
        public const float Wind = 68f;
        public const float ElementVuln = 3.96f;
        // UNVERIFIED: how long the freeze holds.
        public const float DeepFreeze = 10f;
    }

    public static class P3Geometry
    {
        public const float CrystalRing = 14f;
        public const float DonutHole = 4f;
        public const float DonutRadius = 10f;
        public const float FlamesRadius = 5f;
        public const float ThunderRadius = 5f;
        public const float BigBangRadius = 6f;
        public const float ThunderCircleRadius = 14.8f;
    }

    // How much of each tank hit the tank's own presses have to take, the party's usual mitigation and shields counted in.
    public static class P3Mitigation
    {
        public const float ThunderIII = 0.15f;
    }
}
