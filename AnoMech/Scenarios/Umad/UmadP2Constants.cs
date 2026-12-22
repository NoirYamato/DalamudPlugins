namespace AnoMech.Scenarios.Umad;

// Dancing Mad P2's ids and shapes beyond UmadConstants, which holds what Forsaken uses.
public static class UmadP2Constants
{
    public static class P2ActionId
    {
        // The half to his left, then the one to his right.
        public const uint WingsLeft = 0xBACD;
        public const uint WingsRight = 0xBACE;
        public const uint WingsBuster = 0xBACF;
        public const uint Trine = 0xBADF; // the bar, which hits no one
        public const uint TrineBurst = 0xBAE0;
        public const uint AeroIIIAssault = 0xC3F7;
        public const uint WingsBusterBar = 0xC487;
    }

    public static class P2EObjId
    {
        // One points its first burst east, the other west.
        public const uint TrineEast = 2015154;
        public const uint TrineWest = 2015155;
        // UNVERIFIED, all three: the statues' own ids run on into these.
        public const uint TrineEntityIdBase = 0x4000EBD0;
        public const uint TrineLayoutIdBase = 0xBC1797;
        public const uint TrineArg2Serial = 0x5B;
    }

    public static class P2LockonId
    {
        public const uint SharedTankBuster = 259;
    }

    // Kefka's lines, as indexes of the director's battle talk.
    public static class P2Line
    {
        public const uint UltimateEncounter = 14;
        public const uint CraftyLittleBastards = 15;
    }

    public static class P2Duration
    {
        public const float TrineDamageDown = 180f;
    }

    public static class P2Geometry
    {
        public const float TrineSide = 10f;
        public const float BurstRadius = 6f;
        public const float WingsBusterRadius = 7f;
        public const float AeroThrow = 15f;
        // UNVERIFIED: the throw's speed.
        public const float AeroSpeed = 20f;
    }

    // How much of each tank hit the tank's own presses have to take, the party's usual mitigation and shields counted in.
    public static class P2Mitigation
    {
        public const float Embrace = 0.56f;
        public const float WingsBuster = 0.18f;
    }
}
