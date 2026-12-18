using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Fru;

// The fight's spoken lines in the box at the top of the screen: InstanceContentTextData 41800 + line, sent through the
// duty director, which the game voices itself. A line said by someone not in the arena goes without an actor, under
// the name the game gives that voice.
public static class FruBattleTalk
{
    public const uint Director = 0x80000027;
    public const uint Shows = 0x2;
    public const uint NoActor = 0xE0000000;

    public static class Line
    {
        public const uint FoolsYouWouldStokeTheFires = 0x3;
        public const uint StillYouResist = 0x10;
        public const uint NoIWontLetYou = 0x11;
        public const uint RyneCriesOut = 0x12;
        public const uint Ryne = 0x13;
        public const uint SheWontLastMuchLonger = 0x14;
        public const uint GaiaCriesOut = 0x15;
        public const uint HoldOnRyne = 0x16;
        public const uint RyneAreYouAlright = 0x17;
        public const uint IAmThanksToYouGaia = 0x18;
        public const uint YoureMitron = 0x19;
        public const uint HerAwakeningIsIncomplete = 0x1C;
        public const uint SuchImpediments = 0x1D;
        public const uint ThisCacophony = 0x22;
        public const uint IllNeverStop = 0x24;
        public const uint WhenNextIReturn = 0x25;
        public const uint BegoneFromMyMemories = 0x26;
        public const uint YesTogether = 0x2A;
        public const uint OurFriendWontFailUs = 0x2B;
        public const uint YoudBetterNot = 0x2C;
        public const uint WeWontGiveUpOnTheFuture = 0x2D;
        public const uint LetOurPrayersBeHeard = 0x2E;
        public const uint IfThisPlaceCannotBeOurUtopia = 0x2F;
        public const uint ThenNaughtInExistence = 0x30;
        public const uint ALittleMelodramatic = 0x31;
        public const uint YouCanWeatherThis = 0x32;
        public const uint YouEndure = 0x36;
    }

    public static void Say(SimWorld world, uint line, uint speakerNameId, SimCharacter? speaker = null)
        => world.Map.DirectorUpdate(Director, line, Shows, speakerNameId, speaker is { Dead: false } ? speaker.EntityId : NoActor);
}
