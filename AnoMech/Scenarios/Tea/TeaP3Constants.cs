using System;
using System.Numerics;
using AnoMech.Core.Game;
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
    }

    public static class P3StatusId
    {
        // Every player through the stasis: "Time is stopped.", locking movement, actions and control.
        public const ushort TemporalDisplacement = 1119;
        public const ushort FireResistanceDownII = 2098;
        public const ushort MagicVulnerabilityUp = TeaPlaintIds.MagicVulnerabilityUp;
        public const ushort PhysicalVulnerabilityUp = TeaPlaintIds.PhysicalVulnerabilityUp;
    }

    public static class P3Geometry
    {
        // Where he stands for the stasis (x east, z south), then the middle from his warp in. UNVERIFIED: the stasis's spot,
        // from a strategy board.
        public static readonly Placement AlexanderPrimeForTheStasis = new(new Vector3(0f, 0f, -12.5f), 0f);
        public static readonly Placement AlexanderPrimeInTheMiddle = new(Vector3.Zero, 0f);
        // Brute Justice and Cruise Chaser stand this far out on the west and east cardinals for the stasis, one each,
        // facing the middle. UNVERIFIED: from a strategy board.
        public const float RobotsOutForTheStasis = 8.5f;
        // UNVERIFIED: both cones 45 degrees either side, upstream's pick; the sheet gives no angle.
        public const float AlphaSwordHalfAngle = MathF.PI / 4f;
        public const float FlarethrowerHalfAngle = MathF.PI / 4f;
        // UNVERIFIED: 45 degrees either side, upstream's pick; the sheet gives 17 y.
        public const float DivineSpearHalfAngle = MathF.PI / 4f;
    }

    public static class P3Duration
    {
        // From the press as heard, as in P4: at most about 0.15 s after the Provoke's own line on him.
        public const float ProvokeTakesHold = 0.38f;
        // A later start's boss takes its target this long into the part.
        public const float TakeTargetsAt = 0.5f;
        // His auto-attacks: one every AutoAttackEvery while he can reach his target, none sooner than AutoAttackAfterAnAction
        // after an action of his own lands, none after his warp in before the stasis's busters until his first action, and
        // the first FirstAutoAttackAfterAWarpIn after a later warp in.
        public const float AutoAttackEvery = 3.03f;
        public const float AutoAttackAfterAnAction = 2.0f;
        public const float FirstAutoAttackAfterAWarpIn = 1.12f;

        // Time stands still from Temporal Stasis's end until the thaw: everyone frozen where they stand. UNVERIFIED: the
        // thaw, taken where the phase's music starts, 2 s before his warp in.
        public const float FrozenFor = 9.25f;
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

        // Chastening Heat's Magic Vulnerability Up on its target, from the hit.
        public const float ChasteningHeatVulnerability = 10f;
        public const float ChasteningHeatDeathShowsAfter = 1.1f;
        public const float DivineSpearDeathShowsAfter = 0.8f;
        // A boss's warp: untargetable at once, its timeline this much later.
        public const float WarpAfterTargetability = 0.09f;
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
    }
}
