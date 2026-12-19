namespace AnoMech.Scenarios.Top;

// NoirMech's TOP P2 ids beyond upstream's Party Synergy, kept out of TopConstants so upstream release merges stay
// clean. The phase's two Omegas, its clones and the Optical Unit are upstream's (TopConstants.BNpcBaseId).
public static class TopP2Constants
{
    public static class P2ActionId
    {
        public const uint SyntheticShield = 32369;                  // boss->self, 1s visual
        public const uint LimitlessSynergyOfF = 31544;              // boss->self, 5s visual
        public const uint LimitlessSynergyOfM = 31545;              // boss->self, 5s visual
        public const uint OmegaFMoves = 31554;                      // boss->location, instant
        public const uint OmegaMMoves = 31555;                      // boss->location, instant
        public const uint PassageOfArms = 31556;                    // boss->self, instant
        public const uint LaserShower = 31557;                      // boss->self, 60s raidwide: the phase's enrage
        public const uint BladedanceM = 31540;                      // clone->self, 7.9s visual
        public const uint BladedanceF = 31541;                      // clone->self, 7.9s visual
        public const uint BladedanceShowM = 31542;                  // clone->self, instant, cone, visual
        public const uint BladedanceShowF = 31543;                  // clone->self, instant, cone, visual
        public const uint BladedanceHit = 32629;                    // helper->self, instant, cone 100 toward the holder
        public const uint SagittariusArrow = 31539;                 // clone->self, 8s, rect 100 x 10
        public const uint OptimizedMeteor = 31537;                  // clone->self, 8s visual
        public const uint OptimizedMeteorHit = 31538;               // helper->self, instant raidwide
        public const uint CosmoMemoryM = 31522;                     // clone->self, 5s visual
        public const uint CosmoMemoryF = 31523;                     // clone->self, 5s visual
        public const uint CosmoMemoryHit = 31524;                   // Optical Unit->self, 1.5s raidwide
        public const uint OmegaFLeaves = 31506;                     // boss->self, instant
        public const uint OmegaMLeaves = 31507;                     // boss->self, instant
        public const uint OmegaFAside = 31510;                      // boss->self, instant
        public const uint OmegaMAside = 31511;                      // boss->self, instant
        public const uint SwingInMForm = 31742;                     // boss->player, auto-attack
        public const uint SwingInFForm = 31743;                     // boss->player, auto-attack
    }

    public static class P2StatusId
    {
        public const ushort PhysicalVulnerabilityUp = 2940;
        public const ushort PacketFilterM = 3499;                   // on the party's east half, no timer
        public const ushort PacketFilterF = 3500;                   // on the west half, no timer
        public const ushort Invincibility = 671;
        public const ushort Unknown95D = 2397;                      // on Omega-M through Limitless Synergy
        public const ushort Prey = 562;                             // with the meteor's marker
    }

    public const int Unknown95DParam = 0x22A;
    public const int OmegaFFormParam = 491;
    public const int OmegaMFormParam = 490;
    public const int SuperfluidParam = 493;

    public static class P2LockonId
    {
        public const uint Meteor = 346;
    }

    public static class P2TetherId
    {
        public const ushort Bladedance = 84;
    }

    // InstanceContentTextData lines the phase's Omegas say beyond Party Synergy's.
    public static class P2BattleTalkId
    {
        public const uint OmegaAndTheAlpha = 35802;                 // 0x8BDA, 6 s, Omega-M's
        public const uint ImprobablePerformance = 35804;            // 0x8BDC, 6 s, Omega-F's
    }

    // The arena's map effects at index 1.
    public static class P2MapEffect
    {
        public const byte Index = 1;
        public const uint AsTheClonesComeIn = 0x00020001;
        public const uint AsCosmoMemoryCasts = 0x00800040;
        public const uint AsCosmoMemoryHits = 0x08000001;
    }

    public static class P2ModelState
    {
        public const byte Rest = 0x0B;
        public const byte Shielded = 0x04;
        public const byte Bladedance = 0x1F;
        public const byte OmegaMSuperfluid = 0x06;
        public const byte OmegaFSuperfluid = 0x05;
    }

    public static class P2ModeAttributeFlags
    {
        public const byte Shield = 0x11;
        public const byte ShieldRaised = 0x31;
    }

    public static class P2Geometry
    {
        public const float BossesApart = 3f;
        public const float ClonesStand = 22f;
        public const float CosmoMemoryClonesAside = 4f;
        public const float CosmoMemoryClonesNorth = 14f;
        public const float OpticalUnitNorth = 45f;
        // UNVERIFIED: no Sagittarius Arrow was seen to hit anyone. The sheet's 10 y wide line, sparing whoever stands
        // within this of the middle, where every guide stacks the party.
        public const float ArrowSparesWithin = 5f;
        // UNVERIFIED: the sheet gives no angle for the Bladedance cones.
        public const float BladedanceHalfAngleDegrees = 45f;
        // UNVERIFIED which way it faces as it lands there: no log line turns it.
        public const float OmegaMStandsNorth = 10f;
        public const float ShieldCloneLandsShort = 5.5f;
    }

    public static class P2Duration
    {
        public const float PhysicalVulnerability = 1.96f;
        public const float MeteorMarker = 8f;
        public const float SolarRayVulnerability = 4f;
        // UNVERIFIED: its leap shows no move line, only where it stands at Pile Pitch.
        public const float ShieldCloneLandsAfter = 0.4f;
        public const float LaserShowersBar = 60f;
    }
}
