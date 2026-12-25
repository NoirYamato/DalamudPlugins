using System.Collections.Generic;

namespace AnoMech.Scenarios.Top;

// NoirMech's TOP P6 ids and tunables, kept out of TopConstants so upstream release merges stay clean. P6 reuses
// upstream's Alpha Omega, its P6 action and status ids (Cosmo Memory, Cosmo Arrow, Cosmo Dive, the Wave Cannons,
// the autos) and TopZone.P6.
public static class TopP6Constants
{
    public static class P6BNpcBaseId
    {
        public const uint CosmoMeteor = 15726;                      // hitbox 3; two
        public const uint CosmoComet = 15727;                       // hitbox 1; six
    }

    public static class P6BNpcNameId
    {
        public const uint CosmoMeteor = 12259;
        public const uint CosmoComet = 12260;
    }

    public static class P6ActionId
    {
        public const uint CosmoMeteor = 31664;                      // boss->self, 5s
        public const uint CosmoMeteorFinish = 31665;                // boss->self, instant visual, 1s after the flares
        public const uint CosmoMeteorBait = 31666;                  // helper at a location, 4s, r10, omen
        public const uint CosmoMeteorStack = 31667;                 // helper->player, r6, unmarked
        public const uint CosmoMeteorFlare = 31668;                 // helper->player, r100, weaker further out
        // add->self, r100: the adds' enrage. UNVERIFIED that both kinds cast it.
        public const uint CosmoMeteorEnrage = 31669;
        public const uint CosmoMeteorSpread = 32699;                // helper->player, r5
        public const uint MagicNumber = 31670;                      // boss->self, 5s, r100
        public const uint RunMi = 31648;                            // Run: ****mi*, boss->self, 16s, r100: the enrage
    }

    public static class P6StatusId
    {
        // Each Magic Number's mark: its holder dies as it runs out, unless a healer's limit break 3 removes it.
        public const ushort MagicNumber = 3532;
        // Brilliant Dynamis becomes it once its holder's limit break has given the gauge back; it gives nothing back.
        public const ushort SparkOfDynamis = 3448;

        // Each tank's limit break 3 (Last Bastion, Land Waker, Dark Force, Gunmetal Soul) and the status it puts on
        // everyone it reaches, as upstream's JobActions has them.
        public static readonly IReadOnlyDictionary<uint, ushort> TankLimitBreak3Of = new Dictionary<uint, ushort>
        {
            [199] = 196,
            [4240] = 863,
            [4241] = 864,
            [17105] = 1931,
        };

        public static readonly IReadOnlyList<ushort> TankLimitBreak3 = [.. TankLimitBreak3Of.Values];
    }

    public static class P6LockonId
    {
        public const uint Flare = 346;                              // the flare lands 8.1s after it
    }

    // InstanceContentTextData lines Alpha Omega says, 6 s each: 0.1 s before the bars of the first Cosmo Memory, Cosmo
    // Arrow, Cosmo Dive and Unlimited Wave Cannon, of Cosmo Meteor, each Magic Number and Run: ****mi*, TestNearsItsEnd
    // 7.6 s before Cosmo Meteor's and Proof 10 s after Run: ****mi*'s.
    public static class P6BattleTalkId
    {
        public const uint PathThroughTheExpanse = 35828;            // 0x8BF4, Cosmo Memory
        public const uint TenMillionSuns = 35829;                   // 0x8BF5, Cosmo Arrow
        public const uint FlamesOfTheDragonstar = 35830;            // 0x8BF6, Unlimited Wave Cannon
        public const uint VelocityOfAWyrm = 35831;                  // 0x8BF7, Cosmo Dive
        public const uint TestNearsItsEnd = 35832;                  // 0x8BF8
        public const uint ColossalImpact = 35833;                   // 0x8BF9, Cosmo Meteor
        public const uint FeebleSpecies = 35834;                    // 0x8BFA, Magic Number 1
        public const uint IncomprehensibleStrength = 35835;         // 0x8BFB, Magic Number 2
        public const uint AlphasInsight = 35836;                    // 0x8BFC, Run: ****mi*
        public const uint Proof = 35837;                            // 0x8BFD
        public const uint DurationMs = 6000;
        public const float BeforeTheBar = 0.1f;
        public const float TestNearsItsEndBeforeCosmoMeteor = 7.6f;
        public const float ProofAfterRunMi = 10.0f;
    }

    // How Cosmo Meteor looks, in seconds from its cast start: Alpha Omega takes a visual-effect status, then a form,
    // while eight arena pieces fall in with the adds and a ninth comes on; the first six go off one by one, then the
    // last two, and the form and the status end with the cast's last visual. UNVERIFIED: whether the pieces go off on a
    // clock, as here, or some seconds after the adds' deaths (4.9 s after the comets', 2.6 s after the meteors' once).
    public static class P6CosmoMeteorLook
    {
        public const ushort VisualEffectStatus = 2056;
        public const int VisualEffectParam = 0x229;
        public const float StatusOn = 5.0f;
        public const float StatusOff = 29.3f;
        public const byte ModelState = 0x1C;
        public const byte ModelStateAfter = 0;
        public const float ModelStateOn = 7.6f;
        public const float ModelStateOff = 30.1f;
        public const uint PieceOn = 0x00020004;
        public const uint PieceOff = 0x00080004;
        public const uint NinthPieceOn = 0x00020001;
        public static readonly IReadOnlyList<byte> Pieces = [0x0C, 0x0D, 0x0E, 0x0F, 0x10, 0x11, 0x12, 0x13];
        public const float PiecesOn = 8.1f;
        public const byte NinthPiece = 0x15;
        public const float NinthPieceOnAt = 8.4f;
        public static readonly IReadOnlyList<(byte Piece, float At)> PiecesOff =
        [
            (0x11, 16.6f), (0x10, 16.8f), (0x0C, 16.9f), (0x0F, 17.0f), (0x0D, 17.2f), (0x0E, 17.3f), (0x12, 25.3f), (0x13, 25.6f),
        ];
    }

    public static class P6Geometry
    {
        // Each exaflare starts on a compass point this far out, so its first explosion only clips the rim, then
        // goes off every ExaflareAdvance through the centre to the far side.
        public const float ExaflareStartRadius = 24f;
        public const float ExaflareAdvance = 8f;
        public const int ExaflareExplosions = 7;

        // Every exasquare line covers both axes: the cross at 0, the outer lines at ±15. Each set rolls on in 5 y
        // lines, the first ExasquareFirstRoll from its line, then one ExasquareRoll further every 2 s.
        public const float ExasquareOuterLine = 15f;
        public const float ExasquareFirstRoll = 7.5f;
        public const float ExasquareRoll = 5f;

        public const float CosmoMeteorDistance = 10f;
        public const float CosmoCometDistance = 13f;

        // Compass degrees: the meteors north and south, the comets a hexagon round them, 30 degrees either side of each
        // meteor and east and west.
        public static readonly IReadOnlyList<float> CosmoMeteorBearings = [0f, 180f];
        public static readonly IReadOnlyList<float> CosmoCometBearings = [30f, 90f, 150f, 210f, 270f, 330f];

        // UNVERIFIED: how the flare's damage falls off; inside this it kills everyone but its target.
        public const float FlareLethalWithin = 20f;
    }

    public static class P6Duration
    {
        // The autos: Flash Gale follows Alpha Omega's visual, and the second auto the first.
        public const float FlashGaleAfterAuto = 0.8f;
        public const float SecondAuto = 3.12f;
        // Alpha Omega's Code: ****mi* lands this long after Cosmo Memory's action.
        public const float CodeMiAfterCosmoMemory = 2.28f;

        public const float CosmoDiveHitsAfterCast = 2.4f;
        // The hits take their targets as they land, not as the cast ends.
        public const float CosmoDiveTargetsBeforeHits = 0f;

        // From Cosmo Arrow's cast start: the second set of lines, and the first lines rolling on, every 2 s after.
        public const float SecondExasquareSet = 2.01f;
        public const float FirstRollingLines = 10.01f;
        public const float RollingLineInterval = 2f;

        // From Unlimited Wave Cannon's cast start: each puddle set's drop, 2 s apart. A puddle's blast goes off as its 3 s
        // cast ends.
        public static readonly IReadOnlyList<float> PuddleDrops = [10.0f, 12.0f, 14.0f, 16.0f, 18.0f, 20.0f];
        public const float ExaflaresApart = 1f;
        // An exaflare's second explosion follows its first by ExaflareFirstStep, and each later one the one before by
        // ExaflareStep.
        public const float ExaflareFirstStep = 1.1f;
        public const float ExaflareStep = 1.0f;
        public const float ExaflareOmenDelay = 4.5f;                // UNVERIFIED

        // The Magic Vulnerability Up each Cosmo Meteor spread leaves on its target with the hit.
        public const float SpreadVulnerability = 2f;

        // From Wave Cannon's cast start: the lasers at four players, then at the other four, and Wild Charge.
        public static readonly IReadOnlyList<float> LasersAfterWaveCannon = [3.0f, 5.0f];
        public const float WildChargeAfterWaveCannon = 11.3f;

        // From Cosmo Meteor's cast start: the adds spawn hidden, then show, targetable; the spreads, four and the other
        // four a second later, twice; the flare markers; the flares and the stack; the last visual.
        public const float CosmoMeteorAddsSpawn = 7.4f;
        public const float CosmoMeteorAddsShow = 8.2f;
        public static readonly IReadOnlyList<float> CosmoMeteorSpreads = [10.1f, 11.1f, 16.1f, 17.1f];
        public const float CosmoMeteorFlareMarkers = 20.0f;
        public const float CosmoMeteorFlaresAndStack = 28.1f;
        public const float CosmoMeteorFinish = 29.1f;

        // UNVERIFIED: from Cosmo Meteor's cast start, the comets' enrage and the meteors', each only while an add of its
        // kind lives.
        public const float CometsEnrage = 20.3f;
        public const float MeteorsEnrage = 30.4f;

        // UNVERIFIED: a tank's limit break 3 counts for a hit only if it went up this long before the hit decides, and only
        // while its status lasts, 8 s, as upstream's JobActions has it, though the game's tooltip says 12 s.
        public const float TankLimitBreak3TakesHold = 1.0f;
        public const float TankLimitBreak3Lasts = 8.0f;

        // Magic Number's mark lands this long after the hit's ActionEffect, and lasts this long.
        public const float MagicNumberMarkAfterTheHit = 2.1f;
        public const float MagicNumberMark = 6.0f;

        // Run: ****mi*'s damage, this long after its cast starts; its own hit as the bar ends harms nobody. The last melee
        // limit break 3 must land before it.
        public const float RunMiLands = 30.0f;

        // No health is played, so once that limit break has landed Alpha Omega stands until this long before the damage.
        public const float FallsBeforeRunMiLands = 3.0f;

        // UNVERIFIED: the party's own limit break generation refills the gauge evenly from Cosmo Memory's hit (its bar
        // end) to Cosmo Dive 2's bar end; nothing else adds to it but Brilliant Dynamis.
        public const float GaugeRebuild = 142.9f;

        // UNVERIFIED, the Gauntlet's own windows for the human's melee limit breaks 3, from Cosmo Dive 2's bar end: the
        // second must start by SecondDiveMeleeLatestPress (its lock then ends 2 s before Cosmo Meteor's baits land, as late
        // as clears press it) and the first leaves it a 4.5 s cast to do so. The enrage's must land after Run: ****mi*'s
        // cast starts and before its damage.
        public const float FirstDiveMeleeLatestPress = 11.2f;
        public const float SecondDiveMeleeLatestPress = 15.7f;
    }

    public static class P6Rules
    {
        public const int CosmoDiveStack = 6;
        public const int CosmoMeteorStack = 5;                      // UNVERIFIED

        // UNVERIFIED, since no damage is known: the mitigation (Mitigation.Effective, against the hits' magic damage) a
        // human tank needs under a Cosmo Dive buster and at Wild Charge's front, with "Require tank mitigation" on. Set so
        // every LPDU tank set passes, reaching at least 0.388 and 0.49 (an invuln 1). Rampart with one short cooldown
        // reaches 0.28 to 0.36, or up to 0.42 within the 4 s of Stem the Flow, Clarity of Corundum or Knight's Resolve:
        // enough for a buster only then, and never for Wild Charge.
        public const float CosmoDiveBusterMitigation = 0.38f;
        public const float WildChargeFrontMitigation = 0.45f;
    }
}
