using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Text;
using FFXIVClientStructs.FFXIV.Client.Game.Group;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using Lumina.Text.ReadOnly;
using LogMessage = Lumina.Excel.Sheets.LogMessage;
using ThreadingTask = System.Threading.Tasks.Task;

namespace AnoMech.Core.Native.Implementations;

// The game side of PartyNews: tells the player during a stay of a ready check or a party change the
// receive filter holds. Nothing here can stop a stay or a packet: every way in catches what it throws.
internal sealed unsafe class PartyWatch
{
    private const uint ChatSound = 6;
    private const string NothingTold = "No ready check or party change is told during runs";

    private readonly PartyNews news = new(LogMessageText);
    private bool reading;
    private bool threw;

    // As a stay begins, before its party replaces the player's own.
    public void Begin()
    {
        try
        {
            ReadOpcodes();
            var player = new PartyPerson(Plugin.PlayerState.ContentId, Plugin.PlayerState.CharacterName);
            var crossWorld = InfoProxyCrossRealm.IsCrossRealmParty();
            news.Begin(player, crossWorld ? CrossWorldParty() : OneWorldParty(), crossWorld);
        }
        catch (Exception e)
        {
            Caught("the party couldn't be read", e);
        }
    }

    // `packet`: one the receive filter holds, from its IPC header.
    public void Held(nint packet)
    {
        try
        {
            news.Hear(packet);
        }
        catch (Exception e)
        {
            Caught("a held packet couldn't be read", e);
        }
    }

    public void Tick()
    {
        try
        {
            foreach (var line in news.Take()) Tell(line);
        }
        catch (Exception e)
        {
            Caught("a line couldn't be shown", e);
        }
    }

    private static void Tell(PartyLine line)
    {
        DiagnosticLog.Info($"[PartyWatch] Told the player: {line.Change}.");
        Plugin.ChatGui.Print(new XivChatEntry
        {
            Type = line.Urgent ? XivChatType.Urgent : XivChatType.SystemMessage,
            Message = $"[{Plugin.DisplayName}] {line.Text}",
        });
        if (!line.Urgent) return;
        Plugin.ToastGui.ShowNormal(line.Text);
        UIGlobals.PlayChatSoundEffect(ChatSound);
    }

    // Opcodes change with every patch, so they are read from the running game, once a session. It takes
    // up to about a second, off the framework thread.
    private void ReadOpcodes()
    {
        if (reading) return;
        reading = true;
        var module = Plugin.SigScanner.Module.BaseAddress;
        var exe = Environment.ProcessPath;
        var letThrough = Plugin.Config.ZoneDownOpcodes;
        ThreadingTask.Run(() =>
        {
            try
            {
                var receiver = ProtocolReceiver.Read(ModuleImage.OfRunningGame(module, exe, out var source), out var why);
                news.Opcodes = receiver == null ? null : PartyPacketMethods.For(receiver, letThrough, out why);
                if (news.Opcodes is { } opcodes) DiagnosticLog.Info($"[PartyWatch] Party packets known, from {source}: {opcodes}.");
                else DiagnosticLog.Warn($"[PartyWatch] {NothingTold}: {why} (read from {source}).");
            }
            catch (Exception e)
            {
                DiagnosticLog.Warn($"[PartyWatch] {NothingTold}: {e}");
            }
        });
    }

    private static List<PartyPerson> CrossWorldParty()
    {
        var party = new List<PartyPerson>();
        for (var i = 0u; i < InfoProxyCrossRealm.GetGroupMemberCount(0); i++)
        {
            var member = InfoProxyCrossRealm.GetGroupMember(i, 0);
            if (member != null && member->ContentId != 0) party.Add(new PartyPerson(member->ContentId, member->NameString));
        }
        return party;
    }

    private static List<PartyPerson> OneWorldParty()
    {
        var party = new List<PartyPerson>();
        var groups = GroupManager.Instance();
        for (var i = 0; groups != null && i < groups->MainGroup.MemberCount; i++)
        {
            ref var member = ref groups->MainGroup.PartyMembers[i];
            party.Add(new PartyPerson(member.ContentId, member.NameString));
        }
        return party;
    }

    // Null for a message the client fills in, with a name for one: it doesn't read whole on its own.
    private static string? LogMessageText(uint id)
    {
        if (!Plugin.DataManager.GetExcelSheet<LogMessage>().TryGetRow(id, out var row)) return null;
        foreach (var payload in row.Text.AsSpan())
            if (payload.Type != ReadOnlySePayloadType.Text) return null;
        return row.Text.ExtractText();
    }

    private void Caught(string what, Exception e)
    {
        if (threw) return;
        threw = true;
        DiagnosticLog.Warn($"[PartyWatch] {what}, logged once: {e}");
    }
}
