namespace AnoMech.Core.SimObjects;

// Status ids past the Status sheet, for state the game has no status for (e.g. "already took a
// Mistral Song"). They live only on the SimCharacter: never written to the native StatusManager,
// never sent to peers. Scenarios name theirs as First + n in their own constants; Core's own count
// down from the top.
public static class SimOnlyStatus
{
    public const ushort First = 0xF000;

    // Held by whoever an Enumeration area just counted (Targets.Enumeration).
    public const ushort InEnumeration = 0xFFFF;

    // Held where it stands, beside a status whose sheet row says so in a column the sim doesn't read (AAI Ketuduke's
    // Bubble Net). A forced move still takes its holder along.
    public const ushort Held = 0xFFFE;

    // Held where it stands as by Held, but free to act.
    public const ushort Rooted = 0xFFFD;

    public static bool Is(ushort statusId) => statusId >= First;
}
