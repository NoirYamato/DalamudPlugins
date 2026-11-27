using System;
using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.Tea;

// Ids and tunables of TEA's second phase, Brute Justice and Cruise Chaser. A time, a distance or a rule the Action sheet
// does not give and the fight has not been seen to settle is UNVERIFIED here, with the bounds seen where there are any,
// to be tuned in this one place. The Super Jump part has never been seen: every value of its own is UNVERIFIED.
public static class TeaP2Constants
{
    public const byte Level = TeaP1Constants.Level;

    public static class P2BNpcBaseId
    {
        public const uint BruteJustice = 11340;
        public const uint SteamChakram = 11341;
        public const uint CruiseChaser = 11342;                     // the same actor as Limit Cut's
        public const uint PlasmaShield = 11343;
        public const uint GelidGaol = 11393;
        public const uint Helper = 9020;
    }

    public static class P2BNpcNameId
    {
        public const uint BruteJustice = 9216;
        public const uint SteamChakram = 9217;
        public const uint CruiseChaser = 9218;
        public const uint GelidGaol = 9219;
    }

    public static class P2EObjId
    {
        public const uint Sludge = 2004364;
        public const uint SmallIce = 2004365;
        public const uint LargeIce = 2004366;
    }

    public static class P2ActionId
    {
        public const uint JKick = 18516;                            // Brute Justice, instant raidwide
        public const uint Whirlwind = 18882;                        // Cruise Chaser, 4 s, raidwide
        public const uint JudgmentNisi = 18494;                     // Brute Justice, 4 s
        public const uint LinkUp = 18495;                           // Brute Justice, 3 s
        public const uint EyeOfTheChakram = 18517;                  // a chakram->self, 6 s, line 70 x 6
        public const uint OpticalSight = 18479;                     // Cruise Chaser, 2 s
        public const uint HawkBlaster = 18481;                      // helper at a location, 5 s, r10
        public const uint Photon = 18486;                           // Cruise Chaser->self, 3 s
        public const uint PhotonHit = 18487;                        // helper at a player, instant
        public const uint SpinCrusher = 19058;                      // Cruise Chaser->self, 3 s, cone 5 + hitbox
        public const uint CrashingWave = 18496;                     // instant, r8
        public const uint CrashingThunder = 18497;                  // instant, r8
        public const uint PunishingWave = 18498;                    // instant, raidwide
        public const uint PunishingThunder = 18499;                 // instant, raidwide
        public const uint Drainage = 18500;                         // a tornado at a player, instant, r6
        public const uint MissileCommand = 18509;                   // Brute Justice, 3 s
        public const uint EarthMissile = 18510;                     // 3 s, r5
        public const uint EarthMissileIce = 18511;                  // at a player, instant, r6
        public const uint Enumeration = 18512;                      // instant, r5
        public const uint HiddenMinefield = 18513;                  // 3 s, r5
        public const uint HiddenMine = 18514;                       // instant, r8
        public const uint Shrapnel = 18515;                         // instant, raidwide
        public const uint Verdict = 18491;                          // Brute Justice, 4 s
        public const uint LimitCut = 18483;                         // Cruise Chaser, 2 s
        public const uint Flarethrower = 18501;                     // Brute Justice, 3.9 s
        public const uint FlarethrowerCone = 18502;                 // Brute Justice, instant, cone 100
        public const uint PropellerWind = 18482;                    // Cruise Chaser, 6 s, r50
        public const uint Gavel = 18492;                            // Brute Justice, 5 s, raidwide
        public const uint FinalSentenceInstant = 18493;             // Brute Justice, instant
        public const uint DoubleRocketPunch = 18503;                // Brute Justice at a player, 4 s, r3 round it
        public const uint SuperJump = 18505;                        // Brute Justice->self, 3.9 s
        public const uint SuperJumpLanding = 18506;                 // Brute Justice at a location, instant, r10
        public const uint ApocalypticRayStart = 18507;              // Brute Justice->self, instant
        public const uint ApocalypticRay = 18508;                   // helper->self, instant, cone 25 + hitbox
    }

    public static class P2StatusId
    {
        public const ushort FinalDecreeNisiAlpha = 2222;
        public const ushort FinalDecreeNisiBeta = 2223;
        public const ushort FinalDecreeNisiGamma = 2137;
        public const ushort FinalDecreeNisiDelta = 2138;
        public const ushort FinalJudgmentDecreeNisiAlpha = 2224;
        public const ushort FinalJudgmentDecreeNisiBeta = 2225;
        public const ushort FinalJudgmentDecreeNisiGamma = 2139;
        public const ushort FinalJudgmentDecreeNisiDelta = 2140;
        public const ushort CompressedWater = 2142;
        public const ushort CompressedLightning = 2143;
    }

    // J Kick's change to the arena, which stands from J Kick on. UNVERIFIED: what it shows.
    public static class P2MapEffect
    {
        public const byte JKickSlot = 7;
        public const uint JKick = 0x00020004;
    }

    public static class P2Geometry
    {
        // Where each stands at J Kick, both facing south.
        public static readonly Placement BruteJusticeAtJKick = new(new Vector3(-6f, 0f, 0f), 0f);
        public static readonly Placement CruiseChaserAtJKick = new(new Vector3(4f, 0f, 0f), 0f);
        // UNVERIFIED: not on the sheet, and the sources disagree; a quarter circle here.
        public const float ApocalypticRayHalfAngle = MathF.PI / 4f;
    }

    public static class P2Duration
    {
        // The fight's clock, from J Kick, as the Super Jump part starts: 2 s before Photon 2's bar. UNVERIFIED, as every
        // time of the part's timeline: set 5.3 s after Gavel goes out, at K 131.2.
        public const float SuperJumpPartStartsAt = 136.5f;
        // After each release a boss keeps its spot and facing this long: each action's Cast.AnimationLock. Brute
        // Justice's is his other bars', UNVERIFIED for Double Rocket Punch.
        public const float CruiseChaserHolds = 3.1f;
        public const float BruteJusticeHolds = 2.1f;
        // A boss takes whoever Provoked it for its target this long after the press. UNVERIFIED: between 0.08 and 0.87 s.
        public const float ProvokeTakesHold = 0.38f;
        // Photon's hits go out this long after its release.
        public const float PhotonHitsAfterItsBar = 0.36f;
        // UNVERIFIED, all three, each counted from when the action named goes out: Brute Justice landing on the farthest
        // player, the ray's first hit and the time between its hits.
        public const float SuperJumpLandsAfterItsBar = 0.4f;
        public const float ApocalypticRayFirstHitAfterItStarts = 0.6f;
        public const float ApocalypticRayHitEvery = 1.1f;
        // His model is turned this long before the landing and the ray, and again as each goes out: a cast's release
        // plays along the model's facing, which a turn reaches a flush late.
        public const float BruteJusticeTurnsAhead = 0.1f;
        // UNVERIFIED: how long after Double Rocket Punch is decided, as its bar ends (0.3 s before it goes out), its
        // damage shows. Whom it kills falls at once, decided in the piece.
        public const float DoubleRocketPunchDamageDelay = 1f;
    }

    public static class P2Rules
    {
        public const int ApocalypticRayHits = 5;                    // UNVERIFIED
        // Both bosses' walk after a target out of reach (TeaBossWalk): at 9 y/s, until 2 y past the two hitboxes. The
        // set-off, 3 y past them, is UNVERIFIED: a boss free to walk lets a still target stand 2.48 y past them.
        public const float BossWalkSpeed = 9f;
        public const float BossStopsPastTheHitboxes = 2f;
        public const float BossSetsOffPastTheHitboxes = 3f;
        // Double Rocket Punch is shared: with fewer in it, whoever took it dies. UNVERIFIED: that two always live.
        public const int DoubleRocketPunchNeeds = 2;
        // UNVERIFIED: one cooldown, in the engine's own terms.
        public const float DoubleRocketPunchMitigation = 0.2f;
    }
}
