namespace AnoMech.Scenarios.Top;

// NoirMech's TOP P4 ids, kept out of TopConstants so upstream release merges stay clean. P4 reuses P3's boss
// (TopP3Constants.OmegaP3) and its Wave Repeater ids and radii.
public static class TopP4Constants
{
    // 176 shows the game files' "P3 latter half" object set, which 79 hides, and that set's map piece (ArenaMapEffect)
    // is on through all of Blue Screen. UNVERIFIED in game; 89 (the "p4" boss set) is the other candidate.
    public const byte Weather = 176;
    // On from before Omega is targetable again until the phase ends.
    public const byte ArenaMapEffect = 0x14;
    // P3's track carries on: the music changes next at P5.
    public const ushort Bgm = TopP3Constants.Bgm;
    public const uint OmegaHelper = TopP3Constants.OmegaHelper;

    public static class P4ActionId
    {
        public const uint WaveCannonCast = 31617;                   // boss->self, 5s visual; round 1's only cast bar
        public const uint WaveCannonVisual = 32534;
        public const uint WaveCannonVisual2 = 31618;
        public const uint WaveCannonVisual3 = 31619;
        public const uint WaveCannonVisual4 = 31620;
        public const uint StackMarker = 22393;                      // helper->player, instant; marks a line stack's target
        public const uint WaveCannonBeam = 31614;                   // helper->self, instant, rect 100 x 6; one per player
        public const uint WaveCannonRepeat = 31616;                 // helper->self, 5.3s, rect 100 x 6; down the aimed lines
        public const uint LineStack = 31615;                        // helper->self, instant, rect 100 x 6
        public const uint BlueScreen = 31611;                       // boss->self, 8s; the end of the phase
        public const uint BlueScreenHit = 31612;                    // helper->self, 1s, raidwide
    }

    // Omega's form: AtStart from his return, then two more, each a little after a line stack and before one of his
    // lines below. UNVERIFIED: whether they follow his health, which the sim doesn't track.
    public static class OmegaModelState
    {
        public const byte AtStart = 0x0B;
        public const byte Second = 0x05;
        public const byte Third = 0x06;
    }

    public const ushort InfiniteLimit = 3450;                       // on Omega from his return

    // InstanceContentTextData lines Omega says through the phase.
    public static class P4BattleTalkId
    {
        public const uint DefeatUnacceptable = 35812;               // 0x8BE4, 6 s
        public const uint StructuralLimitations = 35813;            // 0x8BE5, 4 s
        public const uint StructuralFailure = 35814;                // 0x8BE6, 6 s
    }

    public static class P4Duration
    {
        // UNVERIFIED: the repeats' orange lines only flash, until the client takes them down at 4.8 s. A pause holds
        // a shown omen at 4.55 s at the latest, so a reveal past that would vanish while paused.
        public const float RepeatOmenDelay = 4.4f;
    }

    public static class P4Rules
    {
        // UNVERIFIED: fewer kills everyone in the line, unless only tanks are in it.
        public const int LineStackMinimum = 4;
    }
}
