namespace AnoMech.Scenarios.Top;

// NoirMech's TOP P5 ids and tunables, kept out of TopConstants so upstream release merges stay clean.
public static class TopP5Constants
{
    public static class P5ActionId
    {
        public const uint BlindFaith = 31623;                       // Omega->self, 10s cast, its bar alone
        public const uint BlindFaithHit = 32626;                    // Helper->self, 1.2s cast, range 100 circle
    }

    public static class P5StatusId
    {
        public const ushort DownForTheCount = 2408;
        // Lies flat on the floor.
        public const ushort DownForTheCountParam = 3783;
    }

    public static class P5BattleTalkId
    {
        public const uint EvaluationFailed = 35820;                 // 0x8BEC, 6 s
    }

    // The arena's deadly edge, which goes as Omega warps for Blind Faith.
    public static class P5MapEffect
    {
        public const byte Edge = 0;
        public const uint EdgeGoes = 0x00080004;
    }

    public static class P5KnockbackId
    {
        // 50 yalms the way the caster faces.
        public const uint BlindFaith = 79;
    }

    public static class P5Geometry
    {
        // The wall behind the edge, where Blind Faith throws the party.
        public const float WallRadius = 22.48f;
    }
}
