namespace AnoMech.Core.Native.Interfaces;

// Which box a battle talk shows in. UNVERIFIED: that Dark is the narrator's, read from the packet of the Wandering
// Minstrel's lines (its flags are 0x702 where every other line's are 0x2, the low byte the speaker's ObjectKind).
public static class BattleTalkStyle
{
    public const uint Plain = 0;
    public const uint Dark = 7;
}

public interface IInstanceContentDirector
{
    // The server's DirectorUpdate packet. False while there is no director yet; the caller retries.
    bool ProcessDirectorUpdate(uint category, uint arg1 = 0, uint arg2 = 0, uint arg3 = 0, uint arg4 = 0, uint arg5 = 0, uint arg6 = 0);

    void SetDirectorData(byte sequence, byte unknown, byte[] unionData);

    void Commence();

    // The server's BattleTalk packet: a boss line (InstanceContentTextData textId) in the BattleTalk
    // box under BNpcName speakerNameId, voiced, for durationMs, said by speakerEntityId (0 for a
    // line no actor says), in the box a BattleTalkStyle names. False while there is no director yet; the caller retries.
    bool BattleTalk(uint speakerNameId, uint textId, uint durationMs, uint speakerEntityId, uint style = BattleTalkStyle.Plain);

    // The chat line of the server's NpcYell packet: NpcYell row yell under BNpcName speakerNameId, or under
    // fallbackSpeaker where the sheet names no one.
    void NpcYell(uint yell, uint speakerNameId, string fallbackSpeaker);
}
