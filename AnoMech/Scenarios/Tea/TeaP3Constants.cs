using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea;

// Ids and tunables of TEA's third phase, Alexander Prime, from Temporal Stasis on. Every value nobody has measured is
// marked UNVERIFIED here, with the bounds known, to be tuned in this one place; a time of the timeline is the
// scenario's literal, marked there. An id upstream's TeaConstants already names is taken from there.
public static class TeaP3Constants
{
    // The frozen-time look, from Temporal Stasis's end until the thaw; the phase's own Beyond Time before and after.
    public const byte WeatherWhileTimeStandsStill = 72;

    public static class P3Bgm
    {
        // UNVERIFIED: that BJCC's track plays on from their fall until time stands still.
        public const ushort BeforeTheStasis = TeaConstants.Bgm.P2;
        public const ushort WhileTimeStandsStill = 724;
        // The phase's own, from the thaw: upstream's Wormhole has it 115.2 s in at its own start.
        public const ushort FromTheThaw = TeaConstants.Bgm.P3;
    }

    public static class P3ActorId
    {
        public const uint AlexanderPrimeBase = TeaConstants.BNpcBaseId.AlexanderPrime;
        public const uint AlexanderPrimeName = TeaConstants.BNpcNameId.AlexanderPrime;
        public const uint AlexanderPrimeLayout = TeaConstants.BNpcLayoutId.AlexanderPrime;
        // Upstream's Wormhole spawns him in it.
        public const byte AlexanderPrimeModelState = 0x15;
        public const uint BruteJusticeBase = TeaConstants.BNpcBaseId.BruteJustice;
        public const uint BruteJusticeName = TeaConstants.BNpcNameId.BruteJustice;
        public const uint BruteJusticeLayout = TeaConstants.BNpcLayoutId.BruteJustice;
        public const uint CruiseChaserBase = TeaConstants.BNpcBaseId.CruiseChaser;
        public const uint CruiseChaserName = TeaConstants.BNpcNameId.CruiseChaser;
        public const uint CruiseChaserLayout = TeaConstants.BNpcLayoutId.CruiseChaser;
        // Upstream's: Brute Justice's as Divine Judgment's bar starts. UNVERIFIED what it shows.
        public const byte BruteJusticeModelStateForDivineJudgment = 4;
        public const uint PlasmasphereBase = 11344;
        public const uint PlasmasphereName = 9221;
        public const uint ShanoaBase = 11345;
        public const uint ShanoaName = 9222;
        public const uint TrueHeartBase = 11346;
        public const uint TrueHeartName = 9223;
        public const uint JudgmentCrystalBase = 11348;
        public const uint JudgmentCrystalName = 9224;
        // Divine Judgment's last blow comes from an unseen Alexander, and its countdown from an unseen helper under his
        // name; the countdown's lines are spoken under an older row also named Alexander.
        public const uint AlexanderBase = 6358;
        public const uint AlexanderName = 9225;
        public const uint Helper = 9020;
        public const uint CountdownSpeaker = 5174;
    }

    // Inception's puddles, drawn as upstream's duty data has them: each with the director's event, an entity id and an
    // argument of its own, faded by the director's EObj state 7.
    public static class P3EObjId
    {
        public const uint OrbZone = 0x1EA1C9;
        public const uint CrystalPuddle = 0x1E9E3C;
        public const uint DirectorEventId = TeaConstants.EObjId.DirectorEventId;
        public const uint OrbZonesEntityId = 0x4000EC24;
        public const uint CrystalPuddlesEntityId = 0x4000EC20;
        public const uint OrbZoneArg2 = 0x540003;
        public const uint CrystalPuddleArg2 = 0x500003;
        public const byte PuddleTargetableStatus = 5;
        public const uint PuddleFades = 7;
    }

    public static class P3ActionId
    {
        public const uint AutoAttack = 18812;                        // him at his target, instant
        public const uint TemporalStasis = 18522;                    // him, 8 s
        public const uint AlphaSword = 18539;                        // Cruise Chaser on himself, a cone at a player
        public const uint Flarethrower = 18540;                      // Brute Justice on himself, a cone at a player
        public const uint ChasteningHeat = 19072;                    // him at his target, 5 s, 5 y round it
        public const uint DivineSpear = 19074;                       // him at his target, instant, 17 y cone
        public const uint InceptionFormation = 18543;                // him, 4 s
        public const uint CruiseChasersInception = 18545;            // Cruise Chaser, instant, as the orbs come
        public const uint JudgmentCrystal = 18523;                   // him, 3 s
        public const uint JudgmentCrystalDrop = 18524;               // a helper at a marked player's spot, r5
        public const uint UndyingAffection = 19020;                  // Shanoa, instant
        public const uint Aetheroplasm = 18546;                      // an orb set off, r6 round it
        public const uint ElectromagneticBurst = 18548;              // two orbs' blasts overlapping, raidwide
        public const uint Burst = 18547;                             // an orb nobody set off, raidwide
        public const uint Tetrashatter = 19080;                      // a crystal the True Heart shatters, raidwide
        public const uint TetrashatterSetOff = 18525;                // a crystal set off on its own, 5.5 s, raidwide
        public const uint TrueHeartsShatter = 19023;                 // a helper at the True Heart, as it takes its fourth
        public const uint Inception = 18526;                         // him, 5 s, a cross nothing comes of
        public const uint TrueHeartsGift = 19024;                    // the gold True Heart, raidwide
        public const uint Sacrament = 18527;                         // him, instant, a cross 16 y wide
        public const uint SuperJump = TeaConstants.ActionId.SuperJump;            // Brute Justice, 3.9 s
        public const uint SuperJumpLanding = TeaConstants.ActionId.SuperJumpHit;  // Brute Justice at a location, r10
        // Wormhole's bars and visuals; what follows them plays on upstream's TeaActions.
        public const uint WormholeFormation = TeaConstants.ActionId.WormholeFormation;  // him, 4 s
        public const uint LimitCut = TeaConstants.ActionId.LimitCutP3;                  // Cruise Chaser, 2 s
        public const uint LinkUp = TeaConstants.ActionId.LinkUp;                        // Brute Justice, 3 s
        public const uint VoidOfRepentance = TeaConstants.ActionId.VoidOfRepentance;    // him, unseen, 3 s
        public const uint ApocalypticRay = TeaConstants.ActionId.ApocalypticRay;        // Brute Justice, instant, the ray's start
        public const uint MissileCommand = TeaConstants.ActionId.MissileCommand;        // Brute Justice, 3 s
        public const uint MegaHoly = 19075;                          // him, 4 s, raidwide
        public const uint SummonAlexander = 19029;                   // him, 3 s
        public const uint JStorm = 18550;                            // Brute Justice, instant, raidwide
        public const uint JWave = 18551;                             // a helper on Brute Justice, instant, raidwide
        public const uint EternalDarkness = 18549;                   // Cruise Chaser, 25 s, his enrage
        public const uint DivineJudgment = 18552;                    // him, 75 s, his enrage
        public const uint DivineJudgmentSuccess = 18553;             // him, instant, as he falls
        public const uint DivineJudgmentCountdown = 19034;           // the countdown's helper, 5 s
        public const uint DivineJudgmentsLastBlow = 18554;           // the unseen Alexander, instant, raidwide
    }

    // The human's own presses P3 reads beyond TeaPresses' P1 set: each tank job's limit break 3, and the status it leaves
    // on everyone within its 50 y.
    public static class P3PlayerActionId
    {
        public static readonly IReadOnlyDictionary<uint, ushort> TankLimitBreak3 = new Dictionary<uint, ushort>
        {
            [199] = 196,     // Last Bastion
            [4240] = 863,    // Land Waker
            [4241] = 864,    // Dark Force
            [17105] = 1931,  // Gunmetal Soul
        };
    }

    // InstanceContentTextData rows.
    public static class P3BattleTalkId
    {
        public const uint IAmAlexanderTheCreator = 24005;
        public const uint TimeOfJudgment = 24006;
        public const uint ExecutingJudgment = 24007;
        public const uint FiveSeconds = 24008;
        public const uint FourSeconds = 24009;
        public const uint ThreeSeconds = 24010;
        public const uint TwoSeconds = 24011;
        public const uint OneSecond = 24012;
    }

    // NpcYell rows Shanoa meows as she lays the True Heart, a second apart.
    public static class P3Yell
    {
        public const uint Meow = 9430;
        public const uint MeowPurr = 9431;
    }

    // The floor Summon Alexander's add phase sets as the robots turn targetable.
    public static class P3MapEffect
    {
        public const uint DivineJudgment = 0x00080004;
        public const byte DivineJudgmentSlot = 3;

        // Two arena pieces turn as P2 hands over to him, some seconds before Temporal Stasis's bar, then as time stands
        // still and again at the thaw.
        public const byte StasisSlot1 = 1;
        public const byte StasisSlot2 = 2;
        public const byte BeforeTheStasisSlot = 7;
        public const uint BeforeTheStasisSlot7 = 0x00020004;
        public const uint BeforeTheStasisSlot2 = 0x00020001;
        public const uint FrozenSlot1 = 0x00200010;
        public const uint FrozenSlot2 = 0x00800040;
        public const uint ThawSlot1 = 0x00020001;
        public const uint ThawSlot2 = 0x00200001;
    }

    public static class P3TetherId
    {
        public const ushort Plasmasphere = 12;
    }

    public static class P3LockonId
    {
        public const uint JudgmentCrystal = 96;
    }

    public static class P3StatusId
    {
        // Every player through the stasis: "Time is stopped.", locking movement, actions and control.
        public const ushort TemporalDisplacement = 1119;
        public const ushort FireResistanceDownII = 2098;
        public const ushort MagicVulnerabilityUp = TeaPlaintIds.MagicVulnerabilityUp;
        public const ushort PhysicalVulnerabilityUp = TeaPlaintIds.PhysicalVulnerabilityUp;
        // Whoever stands in an orb's zone, with its param: only slower.
        public const ushort Heavy = 1796;
        // Each orb's shrink stacks one, for 30 s.
        public const ushort DamageDown = 1016;
        // Whoever stands by a dropped crystal: only shown, since no health is played.
        public const ushort Bleeding = 320;
        // The True Heart gold, with its param, and its Vulnerability Down after each shatter.
        public const ushort EnigmaCodexHeart = 2147;
        public const ushort VulnerabilityDown = 406;
        // Him, once the True Heart has reached him.
        public const ushort DamageUp = 290;
        public const ushort HisVulnerabilityDown = 350;
        // Him while either robot stands through Divine Judgment; Brute Justice's, a stack after each J Wave, only shown.
        public const ushort Invincibility = 775;
        public const ushort DamageUpStacking = 443;
    }

    public static class P3Geometry
    {
        // Where he stands for the stasis (x east, z south), then the middle from his warp in. UNVERIFIED: the stasis's spot,
        // from a strategy board.
        public static readonly Placement AlexanderPrimeForTheStasis = new(new Vector3(0f, 0f, -12.5f), 0f);
        public static readonly Placement AlexanderPrimeInTheMiddle = new(Vector3.Zero, 0f);
        // Brute Justice and Cruise Chaser stand this far out on the west and east cardinals for the stasis, one each,
        // facing south as he does, each turning to a player only as its cone goes at it.
        public const float RobotsOutForTheStasis = 6f;
        public const float FacingSouth = 0f;
        // UNVERIFIED: both cones 45 degrees either side, upstream's pick; the sheet gives no angle.
        public const float AlphaSwordHalfAngle = MathF.PI / 4f;
        public const float FlarethrowerHalfAngle = MathF.PI / 4f;
        // UNVERIFIED: 45 degrees either side, upstream's pick; the sheet gives 17 y.
        public const float DivineSpearHalfAngle = MathF.PI / 4f;

        // Inception, written with him north of the middle and mirrored north to south when he stands south: he on the
        // rim's circle, Shanoa and the True Heart across from him, Brute Justice west and Cruise Chaser east, each facing
        // the middle. The circle is also where he stands for Sacrament.
        public const float InceptionRadius = 21.5f;
        public const float TrueHeartOut = 21f;
        // Each orb's spawn, the k-th tethered to the k-th orb holder.
        public static readonly Vector3[] OrbSpawnsWithHimNorth =
            [new(-19.10f, 0f, -10.08f), new(-20.63f, 0f, -6.38f), new(19.10f, 0f, 10.08f), new(20.63f, 0f, 6.38f)];
        public const float OrbSpeed = 3.8f;
        // UNVERIFIED: every orb went off 0.6 to 1.0 y from its player's centre.
        public const float OrbSetOffWithin = 1f;
        // Two orbs' 6 y blasts overlapping set off the burst.
        public const float OrbBlastsOverlapWithin = 12f;
        public const float OrbZoneRadius = 6f;
        // A crystal's zone touching another's, or his hitbox, sets it off.
        public const float CrystalZoneRadius = 5f;
        public const float CrystalBleedsWithin = 5f;
        public const float TrueHeartSpeed = 10f;
        // It shatters every crystal standing within this of its centre, looking only on its steps.
        public const float TrueHeartShattersWithin = 6f;
        // Sacrament's cross: the sheet's 16 y wide, along his facing and across it.
        public const float SacramentHalfWidth = 8f;
        public const float SacramentHalfLength = 100f;
        // Where Sacrament comes from: on the circle at 22.5 degrees plus 45 a spot, one of eight.
        public static Vector3 SacramentSpot(int spot) => TeaConstants.Geometry.OnCompass(22.5f + 45f * spot, InceptionRadius);

        // Wormhole, as upstream's Wormhole scenario lays it out: he south on the circle facing north, Brute Justice and
        // Cruise Chaser on the north intercardinals, one each, facing the middle, and the chakrams on the circle north and
        // on Brute Justice's side.
        public static readonly Placement AlexanderPrimeForWormhole = new(new Vector3(0f, 0f, InceptionRadius), MathF.PI);
        public const float RobotsOutForWormhole = 15.2f;
        public const float ChakramsOutForWormhole = 21.5f;

        // Summon Alexander's add phase: he north, Brute Justice south-west and Cruise Chaser south-east, all three facing
        // south. UNVERIFIED: the three spots and facings. The unseen Alexander strikes the last blow from beside him; the
        // countdown's helper stands high up beyond the north rim.
        public static readonly Placement AlexanderPrimeForDivineJudgment = new(new Vector3(0f, 0f, -12f), 0f);
        public static readonly Placement BruteJusticeForDivineJudgment = new(new Vector3(-9f, 0f, 6f), 0f);
        public static readonly Placement CruiseChaserForDivineJudgment = new(new Vector3(9f, 0f, 6f), 0f);
        public static readonly Placement AlexanderForTheLastBlow = new(new Vector3(9.83f, 0f, -11.16f), 0f);
        public static readonly Placement CountdownFrom = new(new Vector3(0f, 28.70f, -55.10f), 0f);
    }

    public static class P3Duration
    {
        // From the press as heard, as in P4: at most about 0.15 s after the Provoke's own line on him.
        public const float ProvokeTakesHold = 0.38f;
        // A later start's boss takes its target this long into the part.
        public const float TakeTargetsAt = 0.5f;
        // His auto-attacks (TeaP3AutoAttacks): one every AutoAttackEvery while he can reach his target, none sooner than
        // AutoAttackAfterAnAction after an action of his own lands, a bar's from its action and not its bar's end. The first
        // swing after he turns targetable is each warp-in's own: none after the stasis's until his first action, then
        // FirstAutoAttackAfterInception and FirstAutoAttackAfterWormhole.
        public const float AutoAttackEvery = 3.03f;
        public const float AutoAttackAfterAnAction = 2.0f;
        public const float NoAutoAttackUntilHisFirstAction = float.PositiveInfinity;
        public const float FirstAutoAttackAfterInception = 1.16f;
        public const float FirstAutoAttackAfterWormhole = 0.67f;

        // Time stands still from Temporal Displacement's landing, 1.09 s after Temporal Stasis goes out, until the thaw, with
        // which the phase's music starts: everyone frozen where they stand.
        public const float FrozenFor = 8.98f;
        // Each cone's death shows this long after it goes out, decided as it does.
        public const float AlphaSwordDeathShowsAfter = 0.3f;
        public const float FlarethrowerDeathShowsAfter = 0.8f;
        // A boss is turned toward its cone's target this long ahead, for its model, which shows a turn a flush late.
        public const float RobotTurnsAheadOfACone = 0.13f;
        // What a cone leaves on its target, running from the thaw.
        public const float AlphaSwordVulnerability = 5f;
        public const float FlarethrowerFireResistanceDown = 6f;
        // UNVERIFIED: when the debuffs come, before his bar; and that the robots show 2 s into it.
        public const float StasisDebuffsBeforeItsBar = 0.3f;
        public const float RobotsShowIntoTheBar = 2.0f;

        // Chastening Heat's Magic Vulnerability Up on the tanks it took in, landing this long after its action.
        public const float ChasteningHeatVulnerabilityLands = 0.8f;
        public const float ChasteningHeatVulnerability = 10f;
        public const float ChasteningHeatDeathShowsAfter = 1.1f;
        public const float DivineSpearDeathShowsAfter = 0.8f;
        // A boss's warp: untargetable at once, its timeline this much later.
        public const float WarpAfterTargetability = 0.09f;
        // Inception's layout: the robots show this long after him.
        public const float RobotsWarpInAfterHim = 0.10f;

        // An orb's blast's deaths show this long after it goes off; its zone lies from this long after it, fades this long
        // after it lay and is gone this long after; the orb falls this long after its blast and fades as a corpse after
        // that. The burst two blasts set off comes this long after the second.
        public const float AetheroplasmDeathShowsAfter = 0.31f;
        public const float OrbZoneAfterItsBlast = 0.5f;
        public const float OrbZoneFadesAfter = 18.9f;
        public const float OrbZoneGoneAfter = 21.9f;
        public const float OrbFallsAfterItsBlast = 1.2f;
        public const float OrbCorpseFadesAfter = 8.1f;
        public const float ElectromagneticBurstAfter = 0.35f;
        public const float ElectromagneticBurstDeathShowsAfter = 0.6f;
        public const float BurstDeathShowsAfter = 0.4f;
        public const float OrbDamageDown = 30f;

        public const float CrystalDropDeathShowsAfter = 0.6f;
        // Bleeding by a dropped crystal from this long after it lies.
        public const float CrystalBleedsAfter = 4.83f;
        public const float TetrashatterDeathShowsAfter = 0.8f;
        public const float TetrashatterSetOffDeathShowsAfter = 1.21f;
        // A spent crystal falls this long after, its puddle gone this long after.
        public const float CrystalFallsAfterItIsSpent = 2.0f;
        public const float CrystalPuddleGoneAfter = 3.1f;
        // The True Heart steps this often, on its walk's own clock.
        public const float TrueHeartStepsEvery = 0.31f;
        public const float TrueHeartGoldAfterItsFourth = 0.58f;
        public const float TrueHeartVulnerabilityDownAfterAShatter = 0.76f;
        public const float TrueHeartFallsAfterItsGift = 1.1f;
        public const float EnigmaCodexAfterTheGift = 0.8f;

        public const float SacramentDeathShowsAfter = 0.6f;
        // Super Jump lands this long after its bar ends, and its deaths show as P2's do.
        public const float SuperJumpLandsAfterItsBar = 0.24f;
        public const float SuperJumpDeathShowsAfter = 0.98f;

        // Wormhole's Super Jump: the server stands Brute Justice on his landing this long after its cast. Incinerating
        // Heat turns him to its target this long into its cast.
        public const float WormholeSuperJumpLandsAfterItsCast = 0.93f;
        public const float IncineratingHeatTurnsHimAfter = 0.23f;

        // Brute Justice gains a Damage Up this long after each J Wave.
        public const float DamageUpAfterAJWave = 0.54f;
        // A tank's limit break 3 status lasts the job's 8 s, and carries the party through a hit only once it has been up
        // TankLimitBreak3TakesHold. UNVERIFIED: the second, TOP P6's pick.
        public const float TankLimitBreak3Lasts = 8f;
        public const float TankLimitBreak3TakesHold = 1.0f;
        public const float LastBlowDeathShowsAfter = 0.18f;
    }

    public static class P3Rules
    {
        // No boss of the phase walks after its target: each stands where the fight puts it. UNVERIFIED for him, as in P4.
        public static readonly TeaBossWalk NoWalk = new(0f, 0f, float.PositiveInfinity);
        // How far past his hitbox an auto-attack of his reaches. UNVERIFIED.
        public const float AutoAttackReachPastHisHitbox = 3.5f;
        // The stasis's cones: Cruise Chaser's three at his closest not yet slashed, Brute Justice's two at his closest
        // not yet burnt.
        public const int AlphaSwords = 3;
        public const int Flarethrowers = 2;
        // A human tank's own mitigation under Chastening Heat, in Mitigation.Effective's terms. UNVERIFIED: P2's punch's.
        public const float ChasteningHeatMitigation = 0.2f;

        // Inception's: four orbs and four crystals, each a seat's; three Flarethrowers at Brute Justice's closest not yet
        // burnt, three Alpha Swords at Cruise Chaser's closest not yet slashed.
        public const int Orbs = 4;
        public const int Crystals = 4;
        public const int SacramentSpots = 8;
        public const int InceptionFlarethrowers = 3;
        public const int InceptionAlphaSwords = 3;
        // An orb's zone's Heavy param: 20 % slower.
        public const int OrbZoneSlowsBy = 20;

        // What each shatter hits everyone for, less a yalm's worth for each yalm from the crystal, never under the floor: a
        // player's shatters add up, and past its hit points kill it. A crystal set off on its own hits harder. A tank lives
        // through it on the mitigation that keeps the sum under its hit points. UNVERIFIED inside 10 y.
        public const float ShatterAtItsCentre = 52900f;
        public const float ShatterLessAYalm = 2370f;
        public const float SetOffShatterAtItsCentre = 86700f;
        public const float SetOffShatterLessAYalm = 3960f;
        public const float ShatterAtLeast = 3300f;

        // Each seat's hit points at the fight's item level.
        public static float HitPoints(PartyRole seat) => seat switch
        {
            PartyRole.MainTank or PartyRole.OffTank => 46500f,
            PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => 32300f,
            PartyRole.PhysRangedDps => 32200f,
            _ => 29300f,
        };

        // A human tank's own mitigation under Super Jump on a Physical Vulnerability Up. UNVERIFIED: P2's punch's.
        public const float SuperJumpOnAStruckMitigation = 0.2f;

        // The party's gauge stands full for Divine Judgment's last blow: a limit break 3's worth.
        public const int LimitBreak3Bars = 3;
    }
}
