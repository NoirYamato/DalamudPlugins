using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea;

// Ids and tunables of TEA's fourth phase, Perfect Alexander. Every value nobody has measured is marked UNVERIFIED here,
// with the bounds known, to be tuned in this one place; a time of the timeline is the scenario's literal, marked there.
// An id upstream's TeaConstants already names (Enigma Codex, the arena's objects) is taken from there.
public static class TeaP4Constants
{
    // UNVERIFIED: no source names P4's weather; the floor is P3's.
    public static readonly byte? Weather = TeaConstants.Weather.BeyondTime;
    // UNVERIFIED that it starts with the run: the fight starts it as the cutscene before P4 ends, which is not played.
    public const ushort Bgm = 726;

    // The arena as P3 leaves it, the floor after Temporal Stasis' thaw, then upstream's P3 director update. UNVERIFIED for
    // P4: no pull reached it, and the cutscene between P3 and P4 may set the floor again.
    public static void TheFloorAfterTheThaw(SimWorld world)
    {
        foreach (var (state, slot) in P4MapEffect.AfterTheThaw) world.Map.AddEffect(state, slot);
        world.Map.DirectorUpdate(0x40000007, 0x0, 0x1);
    }

    public static class P4MapEffect
    {
        // J Kick's slot 7, and slots 1 and 2 as the thaw leaves them; nothing changes them again to the end of P3.
        public static readonly (uint State, byte Slot)[] AfterTheThaw = [(0x00020001, 1), (0x00200001, 2), (0x00020004, 7)];
    }

    public static class P4ActorId
    {
        public const uint PerfectAlexanderBase = 11349;              // him and his clones
        public const uint PerfectAlexanderName = 9042;
        public const uint Projection = 11350;
        public const uint ArenaObject = TeaConstants.ArenaEObjId;    // each jail is one of the arena's eight
    }

    public static class P4ActionId
    {
        public const uint FinalWord = 18557;                         // him, 4 s
        public const uint OrdainedMotion = 18558;                    // him, 4 s
        public const uint OrdainedStillness = 18559;                 // him, 4 s
        public const uint OrdainedMotionFailed = 18560;              // a helper at a player who stood still
        public const uint OrdainedStillnessFailed = 18561;           // a helper at a player who moved
        public const uint OrdainedMotionKept = 19039;                // a helper at a player who kept it, no damage
        public const uint OrdainedStillnessKept = 19040;
        public const uint OpticalSightSpread = 18570;                // him, 3 s
        public const uint OpticalSightStack = 18571;                 // him, 3 s
        public const uint Faithlessness = 19073;                     // r100, after a stack taken alone
        // At a follower the march kills, from a helper. UNVERIFIED: which row goes with which colour.
        public const uint DivineRetributionLight = 18562;
        public const uint DivineRetributionDark = 18563;
        public const uint JJump = 18565;                             // a clone at a location, instant, r10
        public const uint RadiantSacrament = 18566;                  // a clone->self, instant, donut 60
        public const uint Sacrament = 18569;                         // a clone->self, instant, cross 100 x 16
        public const uint IndividualReprobation = 18572;             // instant, r6
        public const uint CollectiveReprobation = 18573;             // instant, r6
        public const uint AlmightyJudgmentTelegraph = 18575;         // a helper->self, 1.5 s, r6
        public const uint AlmightyJudgmentHit = 18576;               // a helper->self, instant, r6
        public const uint Punishment = 18577;                        // him at a player, 5 s, r5
        public const uint CapitalPunishment = 18578;                 // him, 3 s
        public const uint CapitalPunishmentHit = 18579;              // at his target, instant, r4
        public const uint IrresistibleGrace = 18580;                 // him at a player, 5 s, r6
        public const uint CloneFirstTell = 18584;                    // a clone->self, 1 s
        public const uint ShownSecondMotion = 18585;
        public const uint ShownSecondStillness = 18586;
        public const uint ShownCross = 18591;                        // a clone->self, instant
        public const uint ShownDefamation = 18596;
        public const uint ShownAssault = 18597;
        public const uint ShownSharedSentence = 18598;
        public const uint SafeCloneTell = 18858;                     // a clone->self, 1 s
        public const uint AlphaMotion = 18859;                       // him->self, instant
        public const uint AlphaStillness = 18860;                    // him->self, instant
        public const uint BetaOpticalSightSpread = 18861;            // ->self, instant
        public const uint BetaOpticalSightStack = 18862;             // ->self, instant
        public const uint ShownFirstMotion = 19213;
        public const uint ShownFirstStillness = 19214;
        public const uint FateProjectionAlpha = 18555;               // him, 5 s
        public const uint FateCalibrationAlpha = 18556;              // him, 22 s
        // Another fight's cross, 16 y wide, cast from a helper on a firing clone for its omen alone: P4's own show
        // (18591) is instant and draws no cross. UNVERIFIED: that 18591 shows no cross of its own in the client, and
        // that the borrowed row's name shows on no bar, the helper being unseen and off the enemy list.
        public const uint CrossOmen = 48366;
    }

    public static class P4StatusId
    {
        public const ushort ContactProhibition = 2152;               // the light follower's
        public const ushort ContactRegulation = 2153;                // the light beacon's
        public const ushort EscapeProhibition = 2154;                // the dark follower's
        public const ushort EscapeDetection = 2155;                  // the dark beacon's
        public const ushort ContactProhibitionOrdained = 3055;
        public const ushort ContactRegulationOrdained = 3056;
        public const ushort EscapeProhibitionOrdained = 3057;
        public const ushort EscapeDetectionOrdained = 3058;
        public const ushort TemporalDisplacement = 2165;             // a jailed player
        public const ushort TemporalDisplacementOfStasis = 1119;     // P3's Temporal Stasis
        public const ushort Stun = 4163;
        // On a projection, with param ProjectionLight or ProjectionDark. UNVERIFIED: one source gives both params.
        public const ushort ProjectionColour = 2195;
        public const ushort ProjectionLight = 0x84;
        public const ushort ProjectionDark = 0x85;
    }

    public static class P4TetherId
    {
        public const ushort Projection = 98;                         // a player to its own projection
        public const ushort HouseArrest = 28;
        public const ushort RestrainingOrder = 29;
    }

    public static class P4LockonId
    {
        public const uint Spread = 139;
        public const uint Stack = 62;
    }

    // The look every projection is drawn with: BNpcCustomize row 221's bytes, which BNpcBase 11350 names, with no weapons
    // and no equipment, as its NpcEquip 0 has it. UNVERIFIED until one is seen drawn.
    public static class P4Appearance
    {
        public static readonly NpcAppearance Projection = new(
            Customize: [2, 0, 1, 50, 3, 1, 4, 1, 10, 38, 5, 0, 0, 1, 0, 38, 130, 0, 0, 0, 0, 50, 1, 50, 0, 1]);
    }

    public static class P4Geometry
    {
        // In the middle, facing north. UNVERIFIED: where the cutscene before P4 leaves him.
        public static readonly Placement AlexanderInTheMiddle = new(Vector3.Zero, MathF.PI);
        public const float AlexandersHitbox = 10.8f;
        // Fate Calibration alpha's four clones stand this far out, past the rim, on these bearings, facing the middle.
        // UNVERIFIED: that they face the middle.
        public const float CloneRadius = 23.5f;
        public static readonly float[] AlphaCloneBearings = [292.5f, 337.5f, 22.5f, 67.5f];
        // Each projection is stood this far east of its player, facing as its player faces. UNVERIFIED: "next to each
        // player" is all the sources give.
        public const float ProjectionBeside = 1.0f;
        // UNVERIFIED: one source gives the safe inner radius 8; the sheet gives only the outer 60.
        public const float RadiantSacramentSafeWithin = 8f;

        // How far the march pushes each follower. UNVERIFIED: one source's hint; a player in the air for part of it was
        // seen to march about 17 y.
        public const float MarchLength = 20f;
        // A follower nearer its beacon than this has no direction from it, and is pushed backward along its own facing,
        // as the engine pushes a bot standing on a push's source. UNVERIFIED: what the game does with one there.
        public const float OnItsBeaconWithin = 0.01f;
        // A light follower dies whose centre comes this near its beacon's. UNVERIFIED: the two players' hitboxes, taken
        // for a touch; one source says only that a touch kills, and another's 22 y start is a hint, not a line.
        public const float LightFollowerTouchesWithin = 1.0f;
        // A dark follower dies that stood farther than this from its beacon as the march began. UNVERIFIED: one source's
        // hint; another says only that one too far dies.
        public const float DarkFollowerReach = 5.0f;
        // Individual and Collective Reprobation's circles, the sheet's.
        public const float ReprobationRadius = 6.0f;
    }

    public static class P4Duration
    {
        // From the press as heard. UNVERIFIED for him: P2's value. Only upper bounds are known, each a polled target line
        // after the Provoke's own line: at most about 0.15 s on Alexander Prime in P3, about 0.03 s on P2's bosses, and the
        // press comes before that line by the client's round trip, which nobody measured. Nothing in the part hangs on it
        // closer than 0.3 s.
        public const float ProvokeTakesHold = 0.38f;
        // A later start's boss takes its target this long into the part.
        public const float TakeTargetsAt = 0.5f;
        // The engine's, not the fight's: a projection or a clone is spawned hidden this long before the first thing sent
        // to it, since the client has a packet-spawned actor only some frames later, drops what is sent to it before and
        // never redraws a tether drawn to it then. Past the spawn's 20-frame timeout at 10 frames a second.
        public const float SpawnedAheadOfItsShow = 2.0f;

        // UNVERIFIED, every one of these: no pull of P4 has been measured.
        // The Final Word's statuses last from their landing to the Ordained statuses that replace them, the scenario's
        // 16.9 to 26.6 (whether the client shows a timer on them at all is unknown).
        public const float FinalWordStatusesLast = 9.7f;
        // The march stands still this long under the Ordained statuses, then pushes for MarchPush: from the statuses to
        // the march's end lie 4.1 to 5.0 s, and the push may run up to 4.3 s. The push eases out as the engine eases a
        // bot's slide, 1 - (1 - t)^2 of the way at t of its time; the client's slide of the human may run otherwise,
        // which moves only the moment a follower crosses the rim or touches its light beacon, never who dies.
        public const float MarchStandstill = 0.7f;
        public const float MarchPush = 3.4f;

        // Ordained Capital Punishment's three hits, this long after its bar ends. UNVERIFIED: one source's timing.
        public static readonly float[] CapitalPunishmentHits = [3.1f, 4.2f, 5.3f];
        // Ordained Punishment's Physical Vulnerability Up on its target. UNVERIFIED: the design's 10 s; the one reading of
        // the same status in P3 ran 10.96 s.
        public const float PunishmentVulnerability = 10f;
        // The engine's, not the fight's: a Capital Punishment hit due within this of Ordained Punishment's line is settled
        // before the line picks its target, so float rounding between the two times never decides which comes first.
        public const float SameMoment = 0.001f;
    }

    public static class P4Rules
    {
        // UNVERIFIED that he never walks: no source shows him walk.
        public static readonly TeaBossWalk NoWalk = new(0f, 0f, float.PositiveInfinity);
        // A Collective Reprobation holding fewer kills everyone in it. UNVERIFIED pick: three were seen to live, and the
        // sources call fewer than four lenient without saying where it stops.
        public const int AStackNeedsAtLeast = 3;
        public const int StackMarkers = 2;
        // Each of Ordained Capital Punishment's hits must be shared by this many, each human tank with this much of its
        // own mitigation up, in Mitigation.Effective's terms. UNVERIFIED, both P2's punch's: nobody was seen to take one
        // alone, and every tank's own cooldowns reach 0.28 or more, so the line sits under that.
        public const int CapitalPunishmentNeeds = 2;
        public const float CapitalPunishmentMitigation = 0.2f;
    }
}
