namespace AnoMech.Scenarios.Top;

// NoirMech's TOP P1 ids and tunables, kept out of TopConstants so upstream release merges stay clean. P1 also reads
// upstream's tower, Storage Violation, Blaster, Pantokrator and Wave Cannon ids there.
public static class TopP1Constants
{
    // UNVERIFIED: ACT logs no weather; 77 is the row before P2's 78 in the zone's list.
    public const byte Weather = 77;
    public const ushort Bgm = 962;
    public const uint OmegaBase = 15708;
    public const uint OmegaHelper = TopP3Constants.OmegaHelper;

    // The arena's P1 piece, set as Program Loop's towers are about to show.
    public const byte ArenaMapEffect = 0x09;
    public const uint ArenaMapEffectState = 0x00020001;

    public static class P1MapEffect
    {
        // As he leaves for P2.
        public const uint TheArenaPieceGoes = 0x00080004;
        public const byte PhaseTwosPiece = 0x0A;
        public const uint PhaseTwosPieceComes = 0x00020001;
    }

    // UNVERIFIED what either looks like: his form from Pantokrator until he leaves.
    public static class P1ModelState
    {
        public const byte Pantokrator = 5;
    }

    public static class P1AnimationState
    {
        public const byte Slot = 0;
        public const byte Pantokrator = 1;
        public const byte PantokratorAtSpawn = 1;                   // a spawn packs 4 bits a slot
    }

    public static class P1ActionId
    {
        public const uint AutoAttack = 31741;
        public const uint ProgramLoop = 31491;                      // boss->self, 4 s
        public const uint BlasterBar = 31495;                       // boss->self, 7.9 s; the tethers' first round
        public const uint BlasterVisual = 31496;                    // boss->self, rounds 1 to 3
        public const uint BlasterVisualLast = 31497;                // boss->self, round 4
        public const uint Pantokrator = 31499;                      // boss->self, 5 s
    }

    public static class P1StatusId
    {
        public const ushort ThirdInLine = 3006;
        public const ushort FourthInLine = 3451;
        public const ushort DamageDown = 2911;

        public static readonly ushort[] InLine =
            [TopConstants.StatusId.FirstInLine, TopConstants.StatusId.SecondInLine, ThirdInLine, FourthInLine];

        // Guided Missile Kyrios and Condensed Wave Cannon Kyrios go off as these run out; index 0 is 12 s.
        public static readonly ushort[] Missile = [3424, 3495, 3496, 3497];
        public static readonly ushort[] Beam = [3507, 3508, 3509, 3510];
    }

    public static class P1BattleTalkId
    {
        public const uint Opening = 35800;                          // as the pull opens
        public const uint Pantokrator = 35801;                      // with Pantokrator's bar
        public const ushort DurationMs = 6000;
    }

    // Wave Cannon Kyrios' marker on its six.
    public const uint WaveCannonLockon = 0x17;

    public static class P1Geometry
    {
        public const float TowerRadius = 3f;
        public const float TowerRing = 12.37f;
        // The eight tower spots, degrees clockwise from north: a round's two stand on one set, 90 or 180 apart.
        public static readonly float[] TowerSetA = [14f, 104f, 194f, 284f];
        public static readonly float[] TowerSetB = [76f, 166f, 256f, 346f];
        public const float MissileRadius = 5f;
        public const float BallisticImpactRadius = 5f;
        // Where he stands facing south until the pull.
        public static readonly System.Numerics.Vector3 OmegaWaits = new(0f, 0f, -10f);
    }

    public static class P1Duration
    {
        // Each player's Looper, by its Program Loop number; index 0 is #1's.
        public static readonly float[] Looper = [16f, 25f, 34f, 43f];
        public const float Ruin = 10.96f;
        public const float HpPenalty = 9f;
        public const float WaveCannonVulnerability = 9.96f;
        public const float BeamVulnerability = 1.96f;
        public const float DamageDown = 180f;
        // Each flame pair but the first shows only this long into its bar, as the pair before it goes off.
        public const float FlameShowsAfter = 2f;
    }

    public static class P1Rules
    {
        // UNVERIFIED: the guides' "three in each beam", read as the fewest that live.
        public const int BeamStack = 3;
    }
}
