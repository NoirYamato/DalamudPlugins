namespace AnoMech.Scenarios.Top;

// NoirMech's TOP P4 ids, kept out of TopConstants so upstream release merges stay clean. P4 reuses P3's boss
// (TopP3Constants.OmegaP3) and its Wave Repeater ids and radii.
public static class TopP4Constants
{
    // P3's floor until he shuts down, and then his own: a pale purple one lit with circuits, static all round.
    // UNVERIFIED: the moment it turns, to about a second.
    public const byte Weather = TopP3Constants.Weather;
    public const byte RebootedWeather = 89;
    // P3's track carries on: the music changes next at P5.
    public const ushort Bgm = TopP3Constants.Bgm;
    public const ushort NoBgm = 1;
    public const uint OmegaHelper = TopP3Constants.OmegaHelper;

    // The distorting shell round the arena from his shutdown to the phase's end.
    public static class ArenaMapEffect
    {
        public const byte Shell = 0x14;
        public const uint ShellFadesIn = 0x00020001;
        public const uint ShellFadesOut = 0x00080004;
    }

    public static class P4ActionId
    {
        public const uint ShutsDown = 31559;                        // boss->self, instant, an animation alone
        public const uint Reboots = 31610;                          // boss->self, instant, an animation alone
        public const uint TakesTheMiddle = 31558;                   // boss->self, instant, his teleport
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

    // Omega's form: P3's until he shuts down, Rebooted from his return, then two more, each a little after a line stack
    // and before one of his lines below. UNVERIFIED: whether those two follow his health, which the sim doesn't track.
    public static class OmegaModelState
    {
        public const byte ShutDown = 0x04;
        public const byte Rebooted = 0x0B;
        public const byte Second = 0x05;
        public const byte Third = 0x06;
    }

    public const ushort InfiniteLimit = 3450;                       // on Omega from his return

    // InstanceContentTextData lines Omega says through the phase.
    public static class P4BattleTalkId
    {
        public const uint CriticalDamage = 35810;                   // 0x8BE2, 5 s
        public const uint SystemReboot = 35811;                     // 0x8BE3, 6 s
        public const uint DefeatUnacceptable = 35812;               // 0x8BE4, 6 s
        public const uint StructuralLimitations = 35813;            // 0x8BE5, 4 s
        public const uint StructuralFailure = 35814;                // 0x8BE6, 6 s
        public const uint MustEvolve = 35815;                       // 0x8BE7, 5 s
    }

    public static class P4Duration
    {
        // UNVERIFIED: the repeats' orange lines only flash, until the client takes them down at 4.8 s. A pause holds
        // a shown omen at 4.55 s at the latest, so a reveal past that would vanish while paused.
        public const float RepeatOmenDelay = 4.4f;
        // The fight's own, which lasts to the line stack. UNVERIFIED: that a shorter one is what kept the marker from
        // being seen, its animation cut off with the lock.
        public const float StackMarkerLock = 8.1f;
        public const float OmegasLock = 5.1f;
    }

    public static class P4Rules
    {
        // UNVERIFIED: fewer kills everyone in the line, unless only tanks are in it.
        public const int LineStackMinimum = 4;
    }
}
