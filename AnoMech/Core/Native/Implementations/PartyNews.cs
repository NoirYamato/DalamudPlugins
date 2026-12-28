using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AnoMech.Core.Native.Implementations.Pointers;

namespace AnoMech.Core.Native.Implementations;

// Where the packets that tell of the party sit among the receiver's packet methods, per protocol
// revision (ProtocolReceiver.Methods). The places are AsuMech's (github.com/Asunnya/AsuMech).
// LetThrough: the places of the packets the receive filter lets through, whose opcodes come from
// elsewhere for every game version (OpcodeUpdater). Both have to be found there, or a patch has moved
// packets without changing their count.
internal sealed record PartyPacketMethods(
    int[] LetThrough,
    int Disbanded,
    int MemberEvent,
    int MemberLeft,
    int MemberRemoved,
    int CrossWorldReadyCheck,
    int Roster,
    int Notice,
    int PartyEvent,
    int PartyList)
{
    public static readonly IReadOnlyDictionary<int, PartyPacketMethods> ByRevision = new Dictionary<int, PartyPacketMethods>
    {
        [775] = new(LetThrough: [3, 229], Disbanded: 22, MemberEvent: 25, MemberLeft: 29, MemberRemoved: 30, CrossWorldReadyCheck: 33,
            Roster: 37, Notice: 38, PartyEvent: 156, PartyList: 284),
        // One more packet, at 132.
        [776] = new(LetThrough: [3, 230], Disbanded: 22, MemberEvent: 25, MemberLeft: 29, MemberRemoved: 30, CrossWorldReadyCheck: 33,
            Roster: 37, Notice: 38, PartyEvent: 157, PartyList: 285),
    };

    // An opcode is 0 where none reaches the packet's method. Null when the places can't be trusted;
    // `why` then says what.
    public static PartyOpcodes? For(ProtocolReceiver receiver, IEnumerable<uint> letThrough, out string why)
    {
        var places = letThrough.Select(opcode => receiver.MethodOf((ushort)opcode)).Order().ToArray();
        if (!ByRevision.TryGetValue(receiver.Methods, out var at))
        {
            why = $"a protocol of {receiver.Methods} packets isn't known; the ones the filter lets through are at {string.Join(", ", places)}";
            return null;
        }
        if (!places.SequenceEqual(at.LetThrough))
        {
            why = $"the packets the filter lets through are at {string.Join(", ", places)}, not {string.Join(", ", at.LetThrough)}";
            return null;
        }
        why = "";
        return new PartyOpcodes(
            receiver.OpcodeOf(at.Disbanded),
            receiver.OpcodeOf(at.MemberEvent),
            receiver.OpcodeOf(at.MemberLeft),
            receiver.OpcodeOf(at.MemberRemoved),
            receiver.OpcodeOf(at.CrossWorldReadyCheck),
            receiver.OpcodeOf(at.Roster),
            receiver.OpcodeOf(at.Notice),
            receiver.OpcodeOf(at.PartyEvent),
            receiver.OpcodeOf(at.PartyList));
    }
}

internal sealed record PartyOpcodes(
    ushort Disbanded,
    ushort MemberEvent,
    ushort MemberLeft,
    ushort MemberRemoved,
    ushort CrossWorldReadyCheck,
    ushort Roster,
    ushort Notice,
    ushort PartyEvent,
    ushort PartyList);

internal enum PartyChange { ReadyCheck, Joined, Left, Removed, OutOfParty, Disbanded, ListingFull, ListingEnded }

internal readonly record struct PartyLine(PartyChange Change, string Text)
{
    // Something the player has to leave the run for.
    public bool Urgent => Change is PartyChange.ReadyCheck or PartyChange.ListingFull;
}

// ContentId: 0 where the server didn't say it plainly, as for a party of one world.
internal readonly record struct PartyPerson(ulong ContentId, string Name);

// What the server says about the real party while the receive filter keeps it from the client, as
// lines for the player. It only reads the held packets: none is let through, kept or answered.
//
// A patch can move another packet to a place it knows, so a packet counts only when its contents read
// as what it should be; only a disband says nothing to check it by. The payloads are AsuMech's
// (PartyStatus.cs there).
internal sealed class PartyNews(Func<uint, string?> logMessage)
{
    private const int IpcHeaderSize = 0x10;

    // +0 set once the listing is full, +1 what happened, +0x10 content id, +0x22 name.
    private const int MemberEventLength = 0x48;
    private const byte CameBack = 2;
    // The leader's content id, then eight members: +0x10 content id, +0x33 name.
    private const int RosterEntryLength = 0x58;
    private const int RosterLength = 8 + 8 * RosterEntryLength;
    // A Party Finder notice begins with its log message. A listing's end is one of eight, in pairs: ended,
    // all places filled, time limit exceeded, canceled.
    private const int NoticeLength = 0x10;
    private const uint FirstListingEnd = 981;
    private const uint AllPlacesFilled = 983;
    private const uint LastListingEnd = 988;
    // +0x10 who acted, +0x22 what happened, +0x25 their name.
    private const int PartyEventLength = 0x68;
    private const byte ReadyCheckStarted = 16;

    private const int NameLength = 0x20;
    private const string SomeMember = "A party member";

    private readonly object sync = new();
    private readonly List<PartyLine> lines = [];
    private readonly List<PartyPerson> others = [];
    private readonly HashSet<string> listingLines = [];
    private PartyPerson self;
    private bool crossWorld;
    private volatile PartyOpcodes? opcodes;

    // Null while unknown: nothing is said then.
    public PartyOpcodes? Opcodes
    {
        get => opcodes;
        set => opcodes = value;
    }

    // As a stay begins, with the party as the client has it.
    public void Begin(PartyPerson player, IEnumerable<PartyPerson> party, bool isCrossWorld)
    {
        lock (sync)
        {
            self = player;
            others.Clear();
            others.AddRange(party.Where(p => !IsSelf(p)));
            crossWorld = isCrossWorld;
            listingLines.Clear();
            lines.Clear();
        }
    }

    public PartyLine[] Take()
    {
        lock (sync)
        {
            if (lines.Count == 0) return [];
            var taken = lines.ToArray();
            lines.Clear();
            return taken;
        }
    }

    // `packet`: a held one, from its IPC header.
    public unsafe void Hear(nint packet)
    {
        if (opcodes is not { } of) return;
        var opcode = *(ushort*)(packet + 2);
        if (opcode == 0) return;
        ReadOnlySpan<byte> Payload(int length) => new((void*)(packet + IpcHeaderSize), length);
        lock (sync)
        {
            if (opcode == of.PartyEvent) HearPartyEvent(Payload(PartyEventLength));
            else if (opcode == of.CrossWorldReadyCheck) HearCrossWorldReadyCheck(ContentIdAt(Payload(8), 0));
            else if (opcode == of.MemberEvent) HearMemberEvent(Payload(MemberEventLength));
            else if (opcode == of.MemberLeft) HearGone(ContentIdAt(Payload(8), 0), PartyChange.Left);
            else if (opcode == of.MemberRemoved) HearGone(ContentIdAt(Payload(0x10), 8), PartyChange.Removed);
            else if (opcode == of.Disbanded) HearDisbanded();
            else if (opcode == of.Roster) HearRoster(Payload(RosterLength));
            else if (opcode == of.PartyList) HearPartyList((UpdatePartyPacket*)(packet + IpcHeaderSize));
            else if (opcode == of.Notice) HearNotice(Payload(NoticeLength));
        }
    }

    private void HearPartyEvent(ReadOnlySpan<byte> payload)
    {
        if (payload[0x22] != ReadyCheckStarted || NameAt(payload[0x25..]) is not { } name) return;
        SayReadyCheck(new PartyPerson(ContentIdAt(payload, 0x10), name));
    }

    // A cross-world party's: the starter's content id and nothing else.
    private void HearCrossWorldReadyCheck(ulong contentId)
    {
        if (Member(contentId) is { } starter) SayReadyCheck(starter);
    }

    private void SayReadyCheck(PartyPerson starter)
    {
        if (IsSelf(starter)) return;
        Say(PartyChange.ReadyCheck, $"{starter.Name} started a ready check. You can't answer it during a run: leave, then ask for a new one.");
    }

    private void HearMemberEvent(ReadOnlySpan<byte> payload)
    {
        var (full, kind) = (payload[0] != 0, payload[1]);
        var member = new PartyPerson(ContentIdAt(payload, 0x10), NameAt(payload[0x22..]) ?? "");
        if (member.ContentId == 0 || member.Name.Length == 0) return;
        if (kind is 1 or 4 or 5) Join(member);
        if (full && kind != CameBack) SayListing(PartyChange.ListingFull, logMessage(AllPlacesFilled) ?? "Your party is full.");
        crossWorld = true;
    }

    private void HearGone(ulong contentId, PartyChange how)
    {
        if (Member(contentId) is not { } member) return;
        if (IsSelf(member))
        {
            LoseEveryone();
            Say(PartyChange.OutOfParty, how == PartyChange.Removed ? "You were removed from the party." : "You are no longer in the party.");
            return;
        }
        Lose(member);
        Say(how, how == PartyChange.Removed ? $"{member.Name} was removed from the party." : $"{member.Name} left the party.");
    }

    // The packet says nothing to check it by but that there is a party to disband.
    private void HearDisbanded()
    {
        if (!crossWorld || others.Count == 0) return;
        LoseEveryone();
        Say(PartyChange.Disbanded, "The party was disbanded.");
    }

    // The server sends it as a party forms, not when someone joins or leaves, and empty once the player is
    // out of it.
    private void HearRoster(ReadOnlySpan<byte> payload)
    {
        var party = new List<PartyPerson>();
        for (var at = 8; at < RosterLength; at += RosterEntryLength)
        {
            var contentId = ContentIdAt(payload, at + 0x10);
            if (contentId == 0) continue;
            if (NameAt(payload[(at + 0x33)..]) is not { } name) return;
            party.Add(new PartyPerson(contentId, name));
        }
        var leader = ContentIdAt(payload, 0);
        if (party.Count == 0 ? leader != 0 : !party.Any(IsSelf) || leader != 0 && party.All(p => p.ContentId != leader)) return;
        crossWorld = party.Count > 0;
        Compare(party);
    }

    // The whole party of one world, on every join and leave, and all zero as the player leaves it. Its ids
    // are encoded, so names tell its members apart.
    private unsafe void HearPartyList(UpdatePartyPacket* packet)
    {
        if (crossWorld || packet->MemberCount > UpdatePartyPacket.Capacity) return;
        var members = (UpdatePartyPacketMember*)packet;
        var party = new List<PartyPerson>();
        for (var i = 0; i < packet->MemberCount; i++)
        {
            if (members[i].Valid == 0 || NameAt(new ReadOnlySpan<byte>(members[i].Name, NameLength)) is not { } name) return;
            party.Add(new PartyPerson(0, name));
        }
        if (party.Count == 0 ? packet->PartyId != 0 || packet->LeaderIndex != 0 : packet->LeaderIndex >= party.Count || !party.Any(IsSelf)) return;
        Compare(party);
    }

    private void Compare(List<PartyPerson> party)
    {
        if (others.Count > 0 && party.All(IsSelf))
        {
            LoseEveryone();
            Say(PartyChange.OutOfParty, "You are no longer in a party.");
            return;
        }
        foreach (var gone in others.Where(o => !party.Any(p => Same(o, p))).ToArray())
        {
            Lose(gone);
            Say(PartyChange.Left, $"{gone.Name} left the party.");
        }
        foreach (var member in party) Join(member);
    }

    private void HearNotice(ReadOnlySpan<byte> payload)
    {
        var message = BitConverter.ToUInt32(payload);
        if (message is < FirstListingEnd or > LastListingEnd || logMessage(message) is not { Length: > 0 } text) return;
        SayListing(message is AllPlacesFilled or AllPlacesFilled + 1 ? PartyChange.ListingFull : PartyChange.ListingEnded, text);
    }

    private void Join(PartyPerson member)
    {
        if (IsSelf(member)) return;
        if (others.FindIndex(o => Same(o, member)) is var known and >= 0)
        {
            if (others[known].ContentId == 0) others[known] = member;
            return;
        }
        others.Add(member);
        Say(PartyChange.Joined, $"{member.Name} joined the party.");
    }

    // Whoever goes leaves a place that can be listed and filled again.
    private void Lose(PartyPerson member)
    {
        others.Remove(member);
        listingLines.Clear();
    }

    private void LoseEveryone()
    {
        others.Clear();
        listingLines.Clear();
    }

    // A full listing is told both by the last member's joining and by the listing's own end.
    private void SayListing(PartyChange change, string text)
    {
        if (listingLines.Add(text)) Say(change, text);
    }

    private void Say(PartyChange change, string text) => lines.Add(new PartyLine(change, text));

    private bool IsSelf(PartyPerson person) => Same(person, self);

    private static bool Same(PartyPerson a, PartyPerson b) => a.ContentId != 0 && b.ContentId != 0 ? a.ContentId == b.ContentId : a.Name == b.Name;

    // Null for what doesn't read as a player's content id: they all begin alike.
    private PartyPerson? Member(ulong contentId)
    {
        if (contentId == 0) return null;
        if (contentId == self.ContentId) return self;
        foreach (var other in others)
            if (other.ContentId == contentId) return other;
        return self.ContentId != 0 && contentId >> 40 == self.ContentId >> 40 ? new PartyPerson(contentId, SomeMember) : null;
    }

    private static ulong ContentIdAt(ReadOnlySpan<byte> payload, int at) => BitConverter.ToUInt64(payload[at..]);

    // A character's name: a first and a last, of letters, hyphens and apostrophes. Null for anything else.
    private static string? NameAt(ReadOnlySpan<byte> field)
    {
        var length = field[..NameLength].IndexOf((byte)0);
        if (length <= 0) return null;
        var name = Encoding.ASCII.GetString(field[..length]);
        return name.Split(' ') is [{ Length: > 0 }, { Length: > 0 }] && name.All(c => char.IsAsciiLetter(c) || c is ' ' or '-' or '\'') ? name : null;
    }
}
