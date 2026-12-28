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
        // By UmadP2TrineLattice's slots; the middle one has the same whichever way it points.
        public static readonly uint[] TrineLayoutIds = [0xBC17E6, 0xBC17E3, 0xBC17F1, 0xBC17E0, 0xBC17ED, 0xBC17F5, 0xBC17E1];
        // The first one laid; the high word counts up in the order they are laid.
        public const uint TrineArg2 = 0x00410003;
        // The state they are laid in, before their first beat.
        public const ushort TrineDormant = 2;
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
