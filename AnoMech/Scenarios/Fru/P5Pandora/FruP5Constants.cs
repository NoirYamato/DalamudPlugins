namespace AnoMech.Scenarios.Fru.P5Pandora;

// Pandora's phase's ids that upstream's FruConstants lacks. Its nested class is P5-prefixed so a file can take both
// statically.
public static class FruP5Constants
{
    public static class P5ActionId
    {
        public const uint PandorasBox = 40326;
        public const uint ParadiseLost = 40327;
        public const uint ParadiseLostEnrage = 40328;
    }
}
