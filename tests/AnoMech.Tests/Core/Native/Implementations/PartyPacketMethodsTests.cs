using AnoMech.Core.Native.Implementations;

namespace AnoMech.Tests;

// Which opcodes the party packets have on the running game: from the client's own receiver, and only while the packets
// the filter lets through, known for every game version from elsewhere, are where they always were.
public class PartyPacketMethodsTests
{
    [TestCase(775)]
    [TestCase(776)]
    public void EachPartyPacketHasTheOpcodeThatReachesItsPlace(int methods)
    {
        var known = PartyPacketMethods.ByRevision[methods];
        var places = FakeReceiverImage.ShuffledPlaces(methods);
        ushort OpcodeAt(int place) => places.Single(p => p.Value == place).Key;

        var opcodes = PartyPacketMethods.For(Receiver(places), known.LetThrough.Select(place => (uint)OpcodeAt(place)), out var why);

        Assert.That(opcodes, Is.EqualTo(new PartyOpcodes(
            OpcodeAt(known.Disbanded), OpcodeAt(known.MemberEvent), OpcodeAt(known.MemberLeft), OpcodeAt(known.MemberRemoved),
            OpcodeAt(known.CrossWorldReadyCheck), OpcodeAt(known.Roster), OpcodeAt(known.Notice), OpcodeAt(known.PartyEvent), OpcodeAt(known.PartyList))), why);
    }

    // The let through opcodes are the ones published for each game version, in the order they are published.
    private static IEnumerable<TestCaseData> GameVersions()
    {
        yield return new TestCaseData(ClientReceiverMaps.Build20261006, new uint[] { 581, 486 },
            new PartyOpcodes(0x02CB, 0x032A, 0x00D5, 0x02BC, 0x03DD, 0x0157, 0x008F, 0x03DC, 0x016A)).SetArgDisplayNames("2026.10.06");
        yield return new TestCaseData(ClientReceiverMaps.Build20261016, new uint[] { 545, 257 },
            new PartyOpcodes(0x02B8, 0x0355, 0x01C8, 0x01A4, 0x03AD, 0x0180, 0x02DD, 0x0328, 0x02E7)).SetArgDisplayNames("2026.10.16");
        yield return new TestCaseData(ClientReceiverMaps.Build20261103, new uint[] { 169, 146 },
            new PartyOpcodes(0x0290, 0x0296, 0x0197, 0x035F, 0x007F, 0x0358, 0x02AB, 0x0145, 0x03E3)).SetArgDisplayNames("2026.11.03");
        yield return new TestCaseData(ClientReceiverMaps.Build20261125, new uint[] { 798, 846 },
            new PartyOpcodes(0x0377, 0x0074, 0x0373, 0x0362, 0x01FF, 0x009E, 0x0261, 0x0127, 0x01EF)).SetArgDisplayNames("2026.11.25");
    }

    [TestCaseSource(nameof(GameVersions))]
    public void TheClientsOwnReceiversNameThePartyPackets(ushort[] build, uint[] letThrough, object expected)
        => Assert.That(PartyPacketMethods.For(Receiver(ClientReceiverMaps.Places(build)), letThrough, out var why), Is.EqualTo(expected), why);

    // A patch that takes one packet out before the party's and puts another in at the end keeps the count.
    [Test]
    public void PacketsMovedWithoutTheirCountChangingAreNotRead()
    {
        var moved = ClientReceiverMaps.Build20261103.ToList();
        moved.RemoveAt(10);
        moved.Add(0x0065);

        Assert.That(PartyPacketMethods.For(Receiver(ClientReceiverMaps.Places([.. moved])), [169, 146], out var why), Is.Null);
        Assert.That(why, Does.Contain("228"));
    }

    [Test]
    public void AnotherVersionsLetThroughPacketsAreNotTrusted()
    {
        Assert.That(PartyPacketMethods.For(Receiver(ClientReceiverMaps.Places(ClientReceiverMaps.Build20261103)), [545, 257], out _), Is.Null);
        Assert.That(PartyPacketMethods.For(Receiver(ClientReceiverMaps.Places(ClientReceiverMaps.Build20261103)), [], out _), Is.Null);
    }

    // An expansion inserts packets, so its places are numbered anew.
    [Test]
    public void ARevisionWithAnotherMethodCountNamesNoPartyPacket()
    {
        var places = FakeReceiverImage.ShuffledPlaces(777);

        Assert.That(PartyPacketMethods.For(Receiver(places), [places.Single(p => p.Value == 231).Key], out var why), Is.Null);
        Assert.That(why, Does.Contain("777").And.Contain("at 231"));
    }

    private static ProtocolReceiver Receiver(IReadOnlyDictionary<ushort, int> places)
    {
        var receiver = ProtocolReceiver.Read(FakeReceiverImage.JumpTable(places.ToDictionary()).Image(), out var why);
        Assert.That(receiver, Is.Not.Null, why);
        return receiver!;
    }
}
