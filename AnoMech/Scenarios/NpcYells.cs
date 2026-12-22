using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Scenarios;

// A boss's spoken line as the game prints it in chat (IInstanceContentDirector.NpcYell).
public static class NpcYells
{
    public static void Say(uint yell, uint speakerNameId, string fallbackSpeaker)
        => Natives.Director.NpcYell(yell, speakerNameId, fallbackSpeaker);
}
