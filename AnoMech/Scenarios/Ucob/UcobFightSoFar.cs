using System.Collections.Generic;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Scenarios.Ucob;

// The phases before a later start, as `FightSoFar` shows them.
internal static class UcobFightSoFar
{
    private const uint Phoenix = 8169;
    private const uint Teraflare = 9961;
    private const uint FlamesOfRebirth = 9970;
    private const ushort DownForTheCount = 783;

    // She stays, untargetable, until she comes back with Nael.
    public static PhaseBefore Twintania { get; } = new(BNpcBaseId.Twintania) { Leaving = Leaving.Stays, Acts = [DropsANeurolink, DropsANeurolink] };

    public static PhaseBefore Nael { get; } = new(BNpcBaseId.Nael) { Leaving = Leaving.Stays };

    // Both back and slain, and the party dead of Teraflare and raised.
    public static PhaseBefore[] ThroughTheRebirth { get; } =
    [
        Twintania,
        Nael,
        new(BNpcBaseId.Twintania, BNpcBaseId.Nael) { Leaving = Leaving.Dies },
        new(Phoenix) { Acts = [Acts.Performs(Teraflare), Acts.Takes(DownForTheCount), Acts.Performs(FlamesOfRebirth)] },
    ];

    // One ends each third of her phase but the last.
    private static void DropsANeurolink(IReadOnlyList<SimEnemy> her) => her[0].PlayActionTimeline(TimelineId.ArmourBreaks);
}
