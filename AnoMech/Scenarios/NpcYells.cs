using System;
using Dalamud.Game.Text;
using Lumina.Excel.Sheets;

namespace AnoMech.Scenarios;

// A boss's spoken line as the game prints it in chat, in the client's language, from the NpcYell sheet, under the
// speaker's BNpcName. Headless runs have no sheets and print nothing.
public static class NpcYells
{
    public static void Say(uint yell, uint speakerNameId, string fallbackSpeaker)
    {
        if (Line(yell) is not { Length: > 0 } text) return;
        Plugin.ChatGui.Print(new XivChatEntry
        {
            Type = XivChatType.NPCDialogueAnnouncements,
            Name = Speaker(speakerNameId, fallbackSpeaker),
            Message = text,
        });
    }

    private static string? Line(uint yell)
    {
        try
        {
            return Plugin.DataManager?.GetExcelSheet<NpcYell>().GetRowOrDefault(yell)?.Text.ExtractText();
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string Speaker(uint nameId, string fallback)
    {
        try
        {
            if (Plugin.DataManager?.GetExcelSheet<BNpcName>().GetRowOrDefault(nameId) is { } row
                && row.Singular.ExtractText() is { Length: > 0 } name)
                return char.ToUpperInvariant(name[0]) + name[1..];
        }
        catch (Exception)
        {
        }
        return fallback;
    }
}
