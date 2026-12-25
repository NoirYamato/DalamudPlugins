using System;
using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.Tea;

// Ids and tunables of TEA's second phase, Brute Justice and Cruise Chaser. A time, a distance or a rule the Action sheet
// does not give and the fight has not been seen to settle is UNVERIFIED here, with the bounds seen where there are any,
// to be tuned in this one place. The Super Jump part has never been seen: every value of its own is UNVERIFIED. An id
// upstream's TeaConstants already names is taken from there, and the ray's two go by upstream's names.
public static class TeaP2Constants
{
    public const byte Level = TeaP1Constants.Level;

    public static class P2BNpcBaseId
    {
        public const uint BruteJustice = TeaConstants.BNpcBaseId.BruteJustice;
        public const uint SteamChakram = TeaConstants.BNpcBaseId.SteamChakram;
        public const uint CruiseChaser = TeaConstants.BNpcBaseId.CruiseChaser;     // the same actor as Limit Cut's
        public const uint PlasmaShield = 11343;
        public const uint GelidGaol = 11393;
        public const uint Helper = 9020;
    }

    public static class P2BNpcNameId
    {
        public const uint BruteJustice = TeaConstants.BNpcNameId.BruteJustice;
        public const uint SteamChakram = TeaConstants.BNpcNameId.SteamChakram;
        public const uint CruiseChaser = TeaConstants.BNpcNameId.CruiseChaser;
        public const uint GelidGaol = 9219;

        public const uint PlasmaShield = 8658;
    }

    public static class P2EObjId
    {
        public const uint Sludge = 2004364;
        public const uint SmallIce = 2004365;
        public const uint LargeIce = 2004366;
    }

    public static class P2ActionId
    {
        public const uint JKick = TeaConstants.ActionId.JKick;                          // Brute Justice, instant raidwide
        public const uint Whirlwind = 18882;                        // Cruise Chaser, 4 s, raidwide
        public const uint BruteJusticeAutoAttack = 18811;           // him at his target, instant
        public const uint CruiseChaserAutoAttack = 18810;
        public const uint JudgmentNisi = 18494;                     // Brute Justice, 4 s
        public const uint LinkUp = TeaConstants.ActionId.LinkUp;                        // Brute Justice, 3 s
        public const uint EyeOfTheChakram = TeaConstants.ActionId.EyeOfTheChakram;      // a chakram->self, 6 s, line 70 x 6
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
        public const uint MissileCommand = TeaConstants.ActionId.MissileCommand;        // Brute Justice, 3 s
        public const uint EarthMissile = 18510;                     // 3 s, r5
        public const uint EarthMissileIce = 18511;                  // at a player, instant, r6
        public const uint Enumeration = TeaConstants.ActionId.Enumeration;              // instant, r5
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
        public const uint SevereContamination = 18891;              // a tornado->self, instant, r80
        public const uint DoubleRocketPunch = 18503;                // Brute Justice at a player, 4 s, r3 round it
        public const uint SuperJump = TeaConstants.ActionId.SuperJump;                  // Brute Justice->self, 3.9 s
        public const uint SuperJumpLanding = TeaConstants.ActionId.SuperJumpHit;        // Brute Justice at a location, instant, r10
        public const uint ApocalypticRay = TeaConstants.ActionId.ApocalypticRay;        // Brute Justice->self, instant: the ray's start
        public const uint ApocalypticRayHit = TeaConstants.ActionId.ApocalypticRayHit;  // helper->self, instant, cone 25 + hitbox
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
        public const ushort WaterResistanceDown = 2144;
        public const ushort LightningResistanceDown = 2145;
        public const ushort Sludge = 287;
        public const ushort Heavy = 1796;

        // Each lands with every Final Judgment, with no timer. UNVERIFIED: what Penalty III does.
        public const ushort FinalJudgmentPenaltyIII = 1035;
        public const ushort Invincibility = 775;
        public const ushort DirectionalInvincibility = 1125;
        // What Cruise Chaser gains as his Invincibility ends with his shield left standing.
        public const ushort DamageUp = 290;
        public const ushort FireResistanceDownII = 2098;
    }

    public static class P2LockonId
    {
        public const uint CompressedWater = 68;
        public const uint CompressedLightning = 69;
        public const uint Enumeration = TeaConstants.LockonId.Enumeration;
        public const uint IceMissile = 67;
    }

    // Each boss's auto-attacks at its target (BossAutoAttacks), which only show: one each Every while it can reach the
    // target, the beat standing still through a bar of its own, the first FirstAfterTurningTargetable after it turns
    // targetable.
    public static class P2AutoAttack
    {
        public const float Every = 3.03f;
        public const float FirstAfterTurningTargetable = 5.03f;
    }

    // InstanceContentTextData lines Brute Justice says, each shown 4 s: just before J Kick, just before Verdict's bar and
    // 5 s into Gavel's bar, where a player without the Nisi it was judged for draws the last in place of the third.
    public static class P2BattleTalkId
    {
        public const uint TemporalInterlopers = 24001;
        public const uint CommenceFinalJudgment = 24002;
        public const uint FinalJudgmentPassed = 24003;
        public const uint FinalJudgmentFailed = 24004;
        public const uint DurationMs = 4000;
    }

    // What shows Cruise Chaser's Plasma Shield raised in front of him: his own model lights it, from these two states of
    // his, while the shield's actor, which has no model, stands on the floor below. UNVERIFIED: which of the two lights
    // it.
    public static class P2ModelState
    {
        public const byte Standing = 0;
        public const byte Shielded = 4;
    }

    public static class P2AnimationState
    {
        public const byte ShieldSlot = 0;
        public const byte LimitCutSlot = 1;                         // from his Invincibility until Whirlwind. UNVERIFIED: what it shows
        public const byte Off = 0;
        public const byte On = 1;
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
        // A Final Decree Nisi passes on a touch: two centres this close, their two half-yalm hitboxes meeting.
        public const float NisiContact = 1f;
        // The two Steam Chakrams stand this far out, past the rim.
        public const float ChakramRing = 21.5f;
        // UNVERIFIED: not on the sheet, and one source; under 71 degrees if its reach is 5.75 y or more.
        public const float SpinCrusherHalfAngle = MathF.PI / 4f;
        // A tornado tethers the nearest player within this of its centre. UNVERIFIED: between 5.30 y, the farthest a player
        // standing still was seen tethered from, and 7.23 y, the nearest one standing still that a free tornado passed
        // over; its 4 y hitbox and 3 past it taken. The bots, and the strat's checks, keep out of the second.
        public const float TornadoReach = 7f;
        public const float BotsKeepOutOfATornado = 7.6f;
        // Drainage hits everyone within this of the player its tornado tethered, centre to centre: the sheet's 6 and a
        // player's hitbox.
        public const float DrainageReach = 6.5f;
        // The sludge an Earth Missile leaves holds whoever stands this near its centre: the missile's own 5. UNVERIFIED:
        // about 4 to 6 y on the one stay seen.
        public const float SludgeRadius = 5f;
        // A hidden mine goes off once a player's centre comes this near its own: the minefield's own circle. UNVERIFIED:
        // between 4.9 and 5.45 y.
        public const float MineStep = 5f;
        // The ice's puddles for a player, the small one first and then the one it grows into: the Ice Missile's own 6, and
        // 10. UNVERIFIED: nobody was seen in either.
        public const float SmallIceRadius = 6f;
        public const float GrownIceRadius = 10f;
        // Each puddle freezes a tornado whose centre stands this near its own, as it settles and as it grows: the
        // puddle's radius and the tornado's 4 y hitbox. UNVERIFIED: the small one froze tornadoes up to 9.19 y off and none
        // from 10.37 y; the grown one froze them up to 11.87 y off.
        public const float SmallIceFreezesWithin = 10f;
        public const float GrownIceFreezesWithin = 14f;
        // An Enumeration holds whoever stands this near its marked player as it goes off: the sheet's range, whose shape
        // the sheet leaves to the fight. UNVERIFIED: between 4.86 and 6.20 y.
        public const float EnumerationRadius = 5f;
        // UNVERIFIED: not on the sheet, and the sources disagree; a quarter circle here. Players were seen hit up to 41.8
        // degrees off its line and missed from 44.2, by their centres.
        public const float ApocalypticRayHalfAngle = MathF.PI / 4f;

        // The Plasma Shield stands this far ahead of Cruise Chaser's centre along the facing he had as Limit Cut's cast
        // began, and this far to its right. Only its front takes damage, seen from its own centre: UNVERIFIED between
        // 34.7 and 52.6 degrees either side. A player on its centre faces no side of it.
        public const float ShieldAhead = 4.25f;
        public const float ShieldRight = 0.3f;
        public const float ShieldFrontHalfAngle = MathF.PI / 4f;
        public const float ShieldCountsFrom = 0.5f;
        // UNVERIFIED: between 44.5 and 53.4 degrees either side.
        public const float FlarethrowerHalfAngle = MathF.PI / 4f;
        // A tornado's hitbox. UNVERIFIED: that a cone burns a tornado anywhere on it, as the engine hits an NPC.
        public const float TornadoHitbox = 4f;
        // The Gelid Gaol's hitbox, which hides players from Cruise Chaser as Propeller Wind goes off. UNVERIFIED: how the
        // game tests his sight past it (TeaP2GelidGaol.HiddenFrom).
        public const float GelidGaolShadow = 2.88f;
    }

    public static class P2Duration
    {
        // The fight's clock, from J Kick, as the Chakrams part starts: 2 s before J Kick.
        public const float ChakramsPartStartsAt = -2f;
        // The fight's clock as the Missile Command part starts: 2 s before Missile Command's bar.
        public const float MissileCommandPartStartsAt = 53.5f;
        // The fight's clock, from J Kick, as the Verdict part starts: 2.3 s before Verdict's bar.
        public const float VerdictPartStartsAt = 76.4f;
        // The fight's clock, from J Kick, as the Super Jump part starts: 2 s before Photon 2's bar. UNVERIFIED, as every
        // time of the part's timeline: set 5.3 s after Gavel goes out, at K 131.2.
        public const float SuperJumpPartStartsAt = 136.5f;
        // After each release a boss keeps its spot and facing this long: each action's Cast.AnimationLock. Brute
        // Justice's is his other bars', UNVERIFIED for Double Rocket Punch; Missile Command holds him as long as Cruise
        // Chaser's bars hold Cruise Chaser. Optical Sight's holds Cruise Chaser on into Photon's bar, and J Kick's holds
        // Brute Justice until both take their targets.
        public const float CruiseChaserHolds = 3.1f;
        public const float BruteJusticeHolds = 2.1f;
        public const float BruteJusticeHoldsAfterMissileCommand = 3.1f;
        public const float CruiseChaserHoldsThroughOpticalSight = 4.2f;
        public const float JKickHolds = 3.1f;
        public const float CruiseChaserShowsBeforeJKick = 0.05f;
        // The Final Decree Nisi land this long after Judgment Nisi goes out, and each one, a copy included, runs this
        // long from its own gain.
        public const float NisiLandAfterItsBar = 0.8f;
        public const float Nisi = 36f;
        // Compressed Water and Lightning land this long after Link-up goes out, each to run out a moment before its
        // element goes off; as one goes off its carrier takes its Resistance Down, and the debuff moves on to its
        // next carrier.
        public const float CompressedLandAfterLinkUp = 0.8f;
        public const float FirstCompressed = 29f;
        public const float CompressedAfterItMoves = 29f;
        public const float ResistanceDownAfterItGoesOff = 0.625f;
        public const float ResistanceDown = 31f;
        public const float CompressedMovesAfterItGoesOff = 0.67f;
        // A dead carrier's Punishing goes out this long after its death.
        public const float PunishingAfterItsCarrierDies = 0.09f;
        // A tornado rises this long after the Crashing Wave that raises it, where the wave's old carrier stood
        // TornadoTakesItsSpotAfterTheWater after it (UNVERIFIED: between 0.3 and 1.0 s). It first checks for a player
        // to tether TornadoFirstChecksAfterTheWave after the wave; finding nobody in its reach, it tethers whoever comes
        // in first, as soon as one does, and after each tether it checks again TornadoChecksEvery later (UNVERIFIED: four
        // first tethers of thirteen fell 0.1 to 0.34 s after their check, which a player coming in then would explain).
        // Its Drainage goes out DrainageAfterItsTether after each tether (UNVERIFIED: between 0.09 and 0.67 s).
        public const float TornadoTakesItsSpotAfterTheWater = 0.5f;
        public const float TornadoRisesAfterTheWater = 1f;
        public const float TornadoFirstChecksAfterTheWave = 4.69f;
        public const float TornadoChecksEvery = 0.76f;
        public const float DrainageAfterItsTether = 0.3f;
        // The chakrams pop in this long after they spawn, and fade this long after their hit goes out.
        public const float ChakramPopsInAfterItSpawns = 1f;
        public const float ChakramsLeaveAfterTheirHit = 1f;
        // How long after each is decided, as its bar ends, its damage shows: a Hawk Blaster's as the fight shows it.
        // UNVERIFIED for the lane, and for Spin Crusher, which nobody was seen hit by: the engine's placeholder.
        public const float ChakramDamageDelay = 1.15f;
        public const float HawkBlasterDamageDelay = 0.97f;
        public const float CruiseChaserDamageDelay = 1f;
        // A Hawk Blaster's helper is busy this long after it goes out. UNVERIFIED: the engine's lock.
        public const float HawkBlasterAnimationLock = 0.6f;
        // A boss takes whoever Provoked it for its target this long after the press. UNVERIFIED: between 0.03 and 1.28 s,
        // a median 0.45.
        public const float ProvokeTakesHold = 0.38f;
        // Photon's hits go out this long after its release.
        public const float PhotonHitsAfterItsBar = 0.36f;
        // Brute Justice lands on the farthest player this long after Super Jump goes out; the ray's first hit this long
        // after it starts, and the rest this far apart.
        public const float SuperJumpLandsAfterItsBar = 0.4f;
        public const float ApocalypticRayFirstHitAfterItStarts = 0.62f;
        public const float ApocalypticRayHitEvery = 1.07f;
        // His model is turned this long before the landing and the ray, and again as each goes out: a cast's release
        // plays along the model's facing, which a turn reaches a flush late.
        public const float BruteJusticeTurnsAhead = 0.1f;
        // UNVERIFIED: how long after Double Rocket Punch is decided, as its bar ends (0.3 s before it goes out), its
        // damage shows. Whom it kills falls at once, decided in the piece.
        public const float DoubleRocketPunchDamageDelay = 1f;
        // The two farthest from Brute Justice are read as the server places a helper under each: this long before Earth
        // Missile's cast, and before Hidden Minefield's, as the head markers show.
        public const float EarthMissilesAreReadBeforeTheirCast = 0.045f;
        public const float TheMinefieldIsReadBeforeItsCast = 0.09f;
        // UNVERIFIED: how long after Earth Missile and Hidden Minefield are decided, as their bars end, their damage shows:
        // 0.63 s after the hit goes out, as the minefield's one kill showed; Earth Missile was never seen to kill.
        public const float EarthMissileDamageDelay = 0.93f;
        // UNVERIFIED: the engine's placeholder; the Ice Missile was never seen to kill.
        public const float IceMissileDamageDelay = 1f;
        // A sludge lies on its missile's spot this long after the missile lands, and fades this long after it appeared.
        public const float SludgeAfterItsMissile = 0.9f;
        public const float SludgeLasts = 11.7f;
        // The ice's small puddle lies where the Ice Missile landed this long after it, and fades this long after it
        // appeared; the one it grows into fades this long after it grew.
        public const float IcePuddleAfterTheMissile = 0.8f;
        public const float SmallIceLasts = 6.95f;
        public const float GrownIceLasts = 5.8f;
        // UNVERIFIED, both: whoever stays this long in a sludge or in the ice dies. The fight's hurt over time, and the
        // one stay in a sludge seen, 1.25 s, took no tick.
        public const float SludgeKillsAfter = 2f;
        public const float IceKillsAfter = 2f;
        // A tornado the ice froze leaves this long after its Gelid Gaol stands.
        public const float FrozenTornadoLeavesAfter = 1f;
        // A tornado the ice did not freeze, or Flarethrower did not burn, floods the arena this long after the wave that
        // raised it, so the second one floods well after the cone missed it. UNVERIFIED for the first, which was never
        // seen left standing; the third leaves with the Gelid Gaol before it would.
        public const float TornadoFloodsAfterItsWave = 25.73f;

        // Each counted from when the action named goes out: the Final Judgments after Verdict; Cruise Chaser's
        // Invincibility and his Plasma Shield after Limit Cut, and the end of what Limit Cut lit on him after Whirlwind;
        // Flarethrower's cone after its bar, and a tornado it burnt leaving after the cone; the Gelid Gaol and the third
        // tornado starting to fade after Propeller Wind, both gone half a second on; and Gavel's clearing taking the statuses.
        public const float FinalJudgmentAfterVerdict = 0.8f;
        public const float InvincibleAfterLimitCut = 0.62f;
        public const float PlasmaShieldAfterLimitCut = 3.2f;
        public const float LimitCutLookEndsAfterWhirlwind = 0.8f;
        public const float FlarethrowerConeAfterItsBar = 0.36f;
        public const float BurntTornadoLeavesAfter = 1.24f;
        public const float GelidGaolFadesAfterTheWind = 3.1f;
        public const float GavelClearsAfter = 2.05f;
        public const float FinalJudgmentAfterGavelsCast = 4.98f;
        // Limit Cut holds Cruise Chaser on into Whirlwind's bar, as Optical Sight holds him into Photon's. UNVERIFIED: that
        // the hold is the bar's own.
        public const float CruiseChaserHoldsAfterLimitCut = 10.2f;
        public const float FireResistanceDown = 5.96f;
    }

    public static class P2Rules
    {
        public const int ApocalypticRayHits = 5;                    // UNVERIFIED
        // Both bosses' walk after a target out of reach (TeaBossWalk): at 9 y/s, until 2 y past the two hitboxes. The
        // set-off, 3 y past them, is UNVERIFIED: a boss free to walk lets a still target stand 2.48 y past them.
        public const float BossWalkSpeed = 9f;
        public const float BossStopsPastTheHitboxes = 2f;
        public const float BossSetsOffPastTheHitboxes = 3f;
        // Crashing Wave needs this many or more in it, and Crashing Thunder exactly this many. UNVERIFIED: that two in a
        // wave die (six waves of two of eight killed nobody, five of them with both at full health, and two killed both),
        // and that three in a thunder die (never seen crowded).
        public const int CrashingWaveNeeds = 3;
        public const int CrashingThunderTakes = 2;
        // Eye of the Chakram's throw and Drainage's, each the Knockback sheet's row its hit names.
        public const float ChakramKnockback = 30f;
        public const float ChakramKnockbackSpeed = 30f;
        public const float DrainageKnockback = 10f;
        public const float DrainageKnockbackSpeed = 20f;
        // UNVERIFIED: how far Spin Crusher throws a tank, which nobody was seen hit by: short, so that a tank baiting it
        // from within the arena lands inside the rim.
        public const float SpinCrusherKnockback = 3.5f;
        public const float SpinCrusherKnockbackSpeed = 30f;
        // Double Rocket Punch is shared: with fewer in it, whoever took it dies. UNVERIFIED: that two always live.
        public const int DoubleRocketPunchNeeds = 2;
        // UNVERIFIED: one cooldown, in the engine's own terms.
        public const float DoubleRocketPunchMitigation = 0.2f;
        // Whoever stands in a sludge carries Heavy with this param: 40 % slower.
        public const int SludgeSlowsBy = 40;
        // A hidden mine asks a human tank on a tank's job for this much mitigation, counting no invulnerability.
        // UNVERIFIED: one cooldown, in the engine's own terms; the fight hit only whoever set a mine off, under two to
        // four of its cooldowns.
        public const float HiddenMineMitigation = 0.2f;
        // Missile Command marks this many damage dealers for Enumeration, and each Enumeration must hold exactly this many,
        // its marked player among them. UNVERIFIED that fewer die: of eight circles seen holding one or two by the
        // client's positions, one, a pair, was hit; four in one were all killed.
        public const int EnumerationMarkers = 2;
        public const int EnumerationHolds = 3;

        // The Plasma Shield breaks with this many or more living players in front of it as Cruise Chaser's invincibility
        // ends. UNVERIFIED: no damage is played, so this stands in for the party breaking it.
        public const int ShieldBreaksWith = 3;
    }
}
