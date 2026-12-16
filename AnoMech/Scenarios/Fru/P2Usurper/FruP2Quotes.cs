namespace AnoMech.Scenarios.Fru.P2Usurper;

// The oracle's reflection's lines in Diamond Dust, which tell the kick and the Twin cleaves: the game speaks each and
// prints it in chat. UNVERIFIED: that these NpcYell rows are the lines its voice lines carry (they sit together, in the
// voice lines' order, and name the moves).
public static class FruP2Quotes
{
    public const uint AxeKick = 18187;
    public const uint ScytheKick = 18188;
    public const uint TwinStillness = 18189;
    public const uint TwinSilence = 18190;

    public static void Say(uint yell) => NpcYells.Say(yell, FruConstants.BNpcNameId.FrozenMirror, "Oracle's reflection");
}
