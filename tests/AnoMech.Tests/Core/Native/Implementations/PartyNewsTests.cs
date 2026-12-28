using System.Text;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Implementations.Pointers;

namespace AnoMech.Tests;

// What the player is told, during a stay, of the party packets the receive filter holds: a ready check, who joins or
// leaves, the end of a listing. A packet that doesn't read as what its opcode says is passed over.
public class PartyNewsTests
{
    private const string Full = "Party recruitment ended. All places have been filled.";
    private static readonly PartyOpcodes Opcodes = new(Disbanded: 1, MemberEvent: 2, MemberLeft: 3, MemberRemoved: 4, CrossWorldReadyCheck: 5, Roster: 6,
        Notice: 7, PartyEvent: 8, PartyList: 9);
    private static readonly PartyPerson Self = new(0x40_0001_0000_0001, "Own Self");
    private static readonly PartyPerson Ada = new(0x40_0001_0000_0002, "Ada First");
    private static readonly PartyPerson Bea = new(0x40_0001_0000_0003, "Bea O'Two-Three");

    private PartyNews news = null!;

    [SetUp]
    public void SetUp() => news = new PartyNews(id => id switch { 983 or 984 => Full, 979 => "Party recruitment commenced.", 981 => "Party recruitment ended.", _ => "Another message." }) { Opcodes = Opcodes };

    [Test]
    public void ACrossWorldReadyCheckNamesWhoStartedItAndIsUrgent()
    {
        InCrossWorldParty(Ada, Bea);

        Hear(Opcodes.CrossWorldReadyCheck, Id(Bea));

        var line = news.Take().Single();
        Assert.That(line.Text, Does.StartWith("Bea O'Two-Three started a ready check."));
        Assert.That(line.Urgent);
    }

    [Test]
    public void AReadyCheckFromAMemberNotKnownIsStillTold()
    {
        InCrossWorldParty(Ada);

        Hear(Opcodes.CrossWorldReadyCheck, Id(Bea));

        Assert.That(news.Take().Single().Text, Does.StartWith("A party member started a ready check."));
    }

    [Test]
    public void AOneWorldPartysReadyCheckNamesWhoStartedIt()
    {
        InOneWorldParty(Ada);

        Hear(Opcodes.PartyEvent, PartyEvent(kind: 16, Ada));

        Assert.That(news.Take().Single(), Has.Property("Change").EqualTo(PartyChange.ReadyCheck).And.Property("Text").StartsWith("Ada First "));
    }

    [Test]
    public void TheAnswersToAReadyCheckSayNothing()
    {
        InOneWorldParty(Ada);

        Hear(Opcodes.PartyEvent, PartyEvent(kind: 17, Ada));

        Assert.That(news.Take(), Is.Empty);
    }

    [TestCase(1)]
    [TestCase(4)]
    [TestCase(5)]
    public void AJoinIsToldOnce(byte kind)
    {
        InCrossWorldParty(Ada);

        Hear(Opcodes.MemberEvent, MemberEvent(kind, full: false, Bea));
        Hear(Opcodes.MemberEvent, MemberEvent(kind, full: false, Bea));

        Assert.That(Told(), Is.EqualTo(new[] { "Bea O'Two-Three joined the party." }));
    }

    [Test]
    public void AMemberComingBackSaysNothing()
    {
        InCrossWorldParty(Ada);

        Hear(Opcodes.MemberEvent, MemberEvent(kind: 2, full: true, Ada));

        Assert.That(news.Take(), Is.Empty);
    }

    // The listing's own end follows, with the same words.
    [Test]
    public void TheLastPlaceFilledIsToldOnceAndIsUrgent()
    {
        InCrossWorldParty(Ada);

        Hear(Opcodes.MemberEvent, MemberEvent(kind: 1, full: true, Bea));
        Hear(Opcodes.Notice, Notice(984));

        var lines = news.Take();
        Assert.That(lines.Select(l => l.Text), Is.EqualTo(new[] { "Bea O'Two-Three joined the party.", Full }));
        Assert.That(lines.Select(l => l.Urgent), Is.EqualTo(new[] { false, true }));
    }

    [Test]
    public void APlaceFilledAgainAfterSomeoneLeftIsToldAgain()
    {
        InCrossWorldParty(Ada);
        Hear(Opcodes.MemberEvent, MemberEvent(kind: 1, full: true, Bea));
        Hear(Opcodes.MemberLeft, Id(Bea));
        news.Take();

        Hear(Opcodes.MemberEvent, MemberEvent(kind: 1, full: true, Bea));

        Assert.That(news.Take().Select(l => l.Change), Is.EqualTo(new[] { PartyChange.Joined, PartyChange.ListingFull }));
    }

    [Test]
    public void AListingThatEndsIsTold()
    {
        InCrossWorldParty();

        Hear(Opcodes.Notice, Notice(979));
        Assert.That(news.Take(), Is.Empty);

        Hear(Opcodes.Notice, Notice(981));
        Assert.That(Told(), Is.EqualTo(new[] { "Party recruitment ended." }));
    }

    [Test]
    public void LeavingAndBeingRemovedAreTold()
    {
        InCrossWorldParty(Ada, Bea);

        Hear(Opcodes.MemberLeft, Id(Ada));
        Hear(Opcodes.MemberRemoved, [.. new byte[8], .. Id(Bea)]);

        Assert.That(Told(), Is.EqualTo(new[] { "Ada First left the party.", "Bea O'Two-Three was removed from the party." }));
    }

    [Test]
    public void ThePlayersOwnRemovalIsTold()
    {
        InCrossWorldParty(Ada, Bea);

        Hear(Opcodes.MemberRemoved, [.. new byte[8], .. Id(Self)]);

        Assert.That(Told(), Is.EqualTo(new[] { "You were removed from the party." }));
    }

    [Test]
    public void ADisbandIsToldOnlyToAParty()
    {
        InCrossWorldParty();
        Hear(Opcodes.Disbanded, []);
        Assert.That(news.Take(), Is.Empty);

        InCrossWorldParty(Ada);
        Hear(Opcodes.Disbanded, []);
        Assert.That(Told(), Is.EqualTo(new[] { "The party was disbanded." }));
    }

    [Test]
    public void ARosterTellsWhoIsNewAndWhoIsGone()
    {
        InCrossWorldParty(Ada);

        Hear(Opcodes.Roster, Roster(Self, Self, Bea));

        Assert.That(Told(), Is.EqualTo(new[] { "Ada First left the party.", "Bea O'Two-Three joined the party." }));
    }

    [Test]
    public void ARosterWithoutThePlayerOrItsLeaderIsPassedOver()
    {
        InCrossWorldParty();

        Hear(Opcodes.Roster, Roster(Ada, Ada, Bea));
        Hear(Opcodes.Roster, Roster(Ada, Self, Bea));

        Assert.That(news.Take(), Is.Empty);
    }

    [Test]
    public void AnEmptyRosterTellsThePlayerIsOutOnce()
    {
        InCrossWorldParty(Ada);

        Hear(Opcodes.Roster, new byte[8 + 8 * 0x58]);
        Hear(Opcodes.Roster, new byte[8 + 8 * 0x58]);

        Assert.That(Told(), Is.EqualTo(new[] { "You are no longer in a party." }));
    }

    // The one world's list names Bea without her id, and the roster gives it.
    [Test]
    public void APartyThatTurnsCrossWorldKeepsItsMembers()
    {
        InOneWorldParty(Ada);
        Hear(Opcodes.PartyList, PartyList(Self, Ada, Bea));
        news.Take();

        Hear(Opcodes.Roster, Roster(Self, Self, Ada, Bea));
        Hear(Opcodes.MemberEvent, MemberEvent(kind: 1, full: false, Bea));
        Assert.That(news.Take(), Is.Empty);

        Hear(Opcodes.MemberLeft, Id(Bea));
        Assert.That(Told(), Is.EqualTo(new[] { "Bea O'Two-Three left the party." }));
    }

    [Test]
    public void AOneWorldPartysListTellsWhoIsNewAndWhoIsGone()
    {
        InOneWorldParty();

        Hear(Opcodes.PartyList, PartyList(Self, Ada));
        Hear(Opcodes.PartyList, PartyList(Self, Ada, Bea));
        Hear(Opcodes.PartyList, PartyList(Self, Bea));
        Assert.That(Told(), Is.EqualTo(new[] { "Ada First joined the party.", "Bea O'Two-Three joined the party.", "Ada First left the party." }));

        Hear(Opcodes.PartyList, PartyList());
        Assert.That(Told(), Is.EqualTo(new[] { "You are no longer in a party." }));
    }

    [Test]
    public void AnUnchangedPartyListSaysNothing()
    {
        InOneWorldParty(Ada);

        Hear(Opcodes.PartyList, PartyList(Self, Ada));

        Assert.That(news.Take(), Is.Empty);
    }

    // A patch can give a party packet's opcode to another packet. A disband isn't here: it holds nothing to tell it by.
    [Test]
    public void APacketThatDoesNotReadAsItsKindSaysNothing()
    {
        var rng = new Random(20261228);
        for (var i = 0; i < 2000; i++)
        {
            InCrossWorldParty(Ada);
            foreach (var opcode in new[] { Opcodes.MemberEvent, Opcodes.MemberLeft, Opcodes.MemberRemoved, Opcodes.CrossWorldReadyCheck, Opcodes.Roster, Opcodes.PartyEvent, Opcodes.Notice })
            {
                var other = new byte[0x400];
                rng.NextBytes(other);
                Hear(opcode, other);
            }
            InOneWorldParty(Ada);
            var list = new byte[0xE58];
            rng.NextBytes(list);
            Hear(Opcodes.PartyList, list);
            Assert.That(Told(), Is.Empty);
        }
    }

    [Test]
    public void NothingIsSaidWhileTheOpcodesAreNotKnown()
    {
        news.Opcodes = null;
        InCrossWorldParty(Ada);

        Hear(Opcodes.CrossWorldReadyCheck, Id(Ada));

        Assert.That(news.Take(), Is.Empty);
    }

    [Test]
    public void ANewStayForgetsTheLastOnes()
    {
        InCrossWorldParty(Ada);
        Hear(Opcodes.MemberLeft, Id(Ada));

        InCrossWorldParty(Ada);

        Assert.That(news.Take(), Is.Empty);
    }

    private void InCrossWorldParty(params PartyPerson[] others) => news.Begin(Self, [Self, .. others], isCrossWorld: true);

    private void InOneWorldParty(params PartyPerson[] others) => news.Begin(Self, [Self, .. others], isCrossWorld: false);

    private string[] Told() => [.. news.Take().Select(line => line.Text)];

    private unsafe void Hear(ushort opcode, byte[] payload)
    {
        // Longer than any of them: the client's own buffer holds more after a packet's end.
        var packet = new byte[0x1000];
        BitConverter.TryWriteBytes(packet.AsSpan(2), opcode);
        payload.CopyTo(packet, 0x10);
        fixed (byte* at = packet) news.Hear((nint)at);
    }

    private static byte[] Id(PartyPerson person) => BitConverter.GetBytes(person.ContentId);

    private static byte[] MemberEvent(byte kind, bool full, PartyPerson member)
    {
        var payload = new byte[0x48];
        payload[0] = (byte)(full ? 1 : 0);
        payload[1] = kind;
        Id(member).CopyTo(payload, 0x10);
        Encoding.UTF8.GetBytes(member.Name).CopyTo(payload, 0x22);
        return payload;
    }

    private static byte[] PartyEvent(byte kind, PartyPerson actor)
    {
        var payload = new byte[0x68];
        Id(actor).CopyTo(payload, 0x10);
        payload[0x22] = kind;
        Encoding.UTF8.GetBytes(actor.Name).CopyTo(payload, 0x25);
        return payload;
    }

    private static byte[] Notice(uint message) => [.. BitConverter.GetBytes(message), .. new byte[12]];

    private static byte[] Roster(PartyPerson leader, params PartyPerson[] members)
    {
        var payload = new byte[8 + 8 * 0x58];
        Id(leader).CopyTo(payload, 0);
        for (var i = 0; i < members.Length; i++)
        {
            Id(members[i]).CopyTo(payload, 8 + i * 0x58 + 0x10);
            Encoding.UTF8.GetBytes(members[i].Name).CopyTo(payload, 8 + i * 0x58 + 0x33);
        }
        return payload;
    }

    // Ids as the server encodes them: nothing the client could compare.
    private static unsafe byte[] PartyList(params PartyPerson[] members)
    {
        var payload = new byte[sizeof(UpdatePartyPacket)];
        fixed (byte* at = payload)
        {
            var packet = (UpdatePartyPacket*)at;
            packet->MemberCount = (byte)members.Length;
            packet->PartyId = members.Length == 0 ? 0 : 77;
            for (var i = 0; i < members.Length; i++)
            {
                var member = (UpdatePartyPacketMember*)at + i;
                Encoding.UTF8.GetBytes(members[i].Name).CopyTo(new Span<byte>(member->Name, UpdatePartyPacketMember.NameLength));
                member->ContentId = 0xDEAD_0000_0000_0000 + (ulong)i;
                member->Valid = 1;
            }
        }
        return payload;
    }
}
