using System;
using Dalamud.Game.Text;
using Lumina.Excel.Sheets;

namespace AnoMech.Scenarios.Ucob;

// Nael's quotes, which tell which two moves come next. The game shows each as her speech bubble and a chat line; the
// sim prints the chat line alone, in the client's language, from the NpcYell sheet.
public static class UcobQuotes
{
    // Each quote's two lines (NpcYell rows), the first of each pair the one the scenario calls A.
    public const uint DynamoThenChariot = 0x195C;
    public const uint DynamoThenBeam = 0x195D;
    public const uint BeamThenChariot = 0x195E;
    public const uint BeamThenDynamo = 0x195F;
    public const uint DiveThenChariot = 0x1960;
    public const uint DiveThenDynamo = 0x1961;
    public const uint MeteorsThenDalamudDive = 0x1964;
    public const uint DalamudDiveThenBeam = 0x1965;

    public static void Say(uint yell)
    {
        if (Line(yell) is not { Length: > 0 } text) return;
        Plugin.ChatGui.Print(new XivChatEntry
        {
            Type = XivChatType.NPCDialogueAnnouncements,
            Name = Speaker(),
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

    private static string Speaker()
    {
        try
        {
            if (Plugin.DataManager?.GetExcelSheet<BNpcName>().GetRowOrDefault(UcobConstants.BNpcNameId.Nael) is { } row
                && row.Singular.ExtractText() is { Length: > 0 } name)
                return char.ToUpperInvariant(name[0]) + name[1..];
        }
        catch (Exception)
        {
        }
        return "Nael deus Darnus";
    }
}
