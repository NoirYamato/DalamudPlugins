using AnoMech.Core.Native.Implementations;
using FFXIVClientStructs.FFXIV.Client.Game.Network;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Tests;

// The spawn packet of a boss's part, as the client's own spawn handler reads it.
public unsafe class BattleCharasPartTests
{
    private const int BossAt = 0x4C;
    private const int SubKindAt = 0x82;
    private const int SlotAt = 0x288;

    [Test]
    public void APartGoesOutAsOneAndNamesItsBossAndItsSlot()
    {
        var packet = new SpawnNpcPacket();
        packet.Common.SubKind = (byte)BattleNpcSubKind.Combatant;

        BattleCharas.WritePart(&packet, 0x4000FE19, 2);

        var bytes = (byte*)&packet;
        Assert.Multiple(() =>
        {
            Assert.That(bytes[SubKindAt], Is.EqualTo((byte)BattleNpcSubKind.BNpcPart));
            Assert.That(*(uint*)(bytes + BossAt), Is.EqualTo(0x4000FE19));
            Assert.That(bytes[SlotAt], Is.EqualTo(2));
        });
    }
}
