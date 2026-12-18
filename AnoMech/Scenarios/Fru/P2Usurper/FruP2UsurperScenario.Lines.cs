using static AnoMech.Scenarios.Fru.FruBattleTalk;
using static AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Scenarios.Fru.P2Usurper;

// What is said through the phase beside Diamond Dust's lines: her welcome, her own "Reap!" with Mirror, Mirror's
// Scythe Kick, and the crystals' story, from Absolute Zero to Gaia finding Mitron in Ryne after the veil falls. Ryne
// speaks from nowhere in the arena, and Gaia until she appears with the crystals and again once she is gone.
// UNVERIFIED: Ryne's and Gaia's cries (Aaaaaahhh!, Ryne!, Yaaaaaargh!) and Mitron's reveal within half a second,
// and that her "Reap!" is voiced as the reflection's is.
public sealed partial class FruP2UsurperScenario
{
    private void Lines()
    {
        clock.Add(4.29f, () => Say(world, Line.FoolsYouWouldStokeTheFires, UsurperBattleTalk, usurper));
        clock.Add(101.22f, () => usurper?.VoiceLine(VoiceLineId.ScytheKick));
        clock.Add(101.22f, () => NpcYells.Say(FruP2Quotes.ScytheKick, BNpcNameId.Usurper, "Usurper of Frost"));
        clock.Add(177.61f, () => Say(world, Line.StillYouResist, UsurperBattleTalk, usurper));
        clock.Add(185.25f, () => Say(world, Line.NoIWontLetYou, RyneBattleTalk));
        clock.Add(192.07f, () => Say(world, Line.RyneCriesOut, RyneBattleTalk));
        clock.Add(197.17f, () => Say(world, Line.Ryne, GaiaBattleTalk));
        clock.Add(200.85f, () => Say(world, Line.SheWontLastMuchLonger, GaiaBattleTalk));
        clock.Add(205.37f, () => Say(world, Line.GaiaCriesOut, GaiaBattleTalk));
        clock.Add(212.93f, () => Say(world, Line.HoldOnRyne, BNpcNameId.Gaia, gaia));
        clock.Add(232.77f, () => gaia?.VoiceLine(VoiceLineId.MyPowerSurges));
        clock.Add(232.77f, () => NpcYells.Say(GaiaPowerSurges, BNpcNameId.Gaia, "Gaia"));
        clock.Add(258.21f, () => Say(world, Line.RyneAreYouAlright, GaiaBattleTalk));
        clock.Add(264.33f, () => Say(world, Line.IAmThanksToYouGaia, UsurperBattleTalk));
        clock.Add(270.49f, () => Say(world, Line.YoureMitron, GaiaBattleTalk));
    }

    private const uint GaiaPowerSurges = 18313;
}
