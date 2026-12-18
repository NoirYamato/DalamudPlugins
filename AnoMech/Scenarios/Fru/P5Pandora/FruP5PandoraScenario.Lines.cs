using static AnoMech.Scenarios.Fru.FruBattleTalk;
using static AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Scenarios.Fru.P5Pandora;

// What Pandora, Ryne and Gaia say beside Paradise Regained's lines: her vow as she turns on the party, the three of them
// through Pandora's Box and the second Fulgent Blade, and through the last Akh Morn and Paradise Lost. Ryne and Gaia
// speak from nowhere in the arena. UNVERIFIED: each within half a second.
public sealed partial class FruP5PandoraScenario
{
    private void Lines()
    {
        clock.Add(1.2f, () => Say(world, Line.IllNeverStop, BNpcNameId.Pandora, pandora));
        clock.Add(96.0f, () => Say(world, Line.YesTogether, RyneBattleTalk));
        clock.Add(103.8f, () => Say(world, Line.ThisCacophony, BNpcNameId.Pandora, pandora));
        clock.Add(108.4f, () => Say(world, Line.BegoneFromMyMemories, BNpcNameId.Pandora, pandora));
        clock.Add(133.96f, () => Say(world, Line.OurFriendWontFailUs, RyneBattleTalk));
        clock.Add(138.96f, () => Say(world, Line.YoudBetterNot, GaiaBattleTalk));
        clock.Add(146.0f, () => Say(world, Line.WhenNextIReturn, BNpcNameId.Pandora, pandora));
        clock.Add(234.2f, () => Say(world, Line.WeWontGiveUpOnTheFuture, GaiaBattleTalk));
        clock.Add(239.3f, () => Say(world, Line.LetOurPrayersBeHeard, RyneBattleTalk));
        clock.Add(244.16f, () => Say(world, Line.IfThisPlaceCannotBeOurUtopia, BNpcNameId.Pandora, pandora));
        clock.Add(250.68f, () => Say(world, Line.ThenNaughtInExistence, BNpcNameId.Pandora, pandora));
        clock.Add(256.12f, () => Say(world, Line.ALittleMelodramatic, GaiaBattleTalk));
        clock.Add(261.36f, () => Say(world, Line.YouCanWeatherThis, RyneBattleTalk));
    }
}
