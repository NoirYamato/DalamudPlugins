using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea;

// Ids and tunables of TEA's fourth phase, Perfect Alexander. Every value nobody has measured is marked UNVERIFIED here,
// with the bounds known, to be tuned in this one place; a time of the timeline is the scenario's literal, marked there.
// An id upstream's TeaConstants already names (Enigma Codex, the arena's objects) is taken from there.
public static class TeaP4Constants
{
    // TEA's level (d2az) shows P4's own layer, boss4 with its 14 spotlights, only under weathers 108 and 132 (both "Fair
    // Skies"), and P3's sky dome only under Beyond Time (71, 72), so a P4 on 71 kept P3's dome and none of its own lights.
    // UNVERIFIED which of the two the fight sends, since ACT logs no weather: 108 is the first in the level's list, and
    // 132 differs from it only in fake specular (0.2 against 0.1), global lighting (1.1 against 1.0) and wetness.
    public static readonly byte? Weather = 108;
    // The fight starts it in the cutscene before P4, which is not played; a run starts on it.
    public const ushort Bgm = 726;

    // The arena as P4 begins: its slots as the thaw leaves them, and its eight clocks started. No director update: the
    // 0x40000007 (0, 1) upstream's P3 sends is the duty's own timer line, which no pull sends as P4 begins.
    public static void TheArenaAsP4Begins(SimWorld world)
    {
        foreach (var (state, slot) in P4MapEffect.AfterTheThaw) world.Map.AddEffect(state, slot);
        world.Events.Add(P4ArenaClock.StartedAt, () =>
        {
            foreach (var clock in world.Children.OfType<SimEventObject>().Where(eobj => eobj.IsAlive && eobj.EObjRowId == P4ActorId.ArenaObject))
                clock.PlayBeat(P4ArenaClock.Started, P4ArenaClock.StartedMask);
        });
    }

    // The arena's eight objects are P4's clocks (the level's sgbg_d2az_p4_cka0, seven, and ckb0, one): the zone spawns
    // them stopped (timeline state 4, clock1_off), and every pull that reached P4 starts them with ActorControl 413 (1, 2:
    // clock1_on, then clock1_on_a) 0.13 s after Divine Judgment's last blow, 57.7 s before P. A run plays it once their
    // shared groups have attached, about 1 s after the zone spawns them (UcobZone's arena beat).
    public static class P4ArenaClock
    {
        public const uint Started = 0x1, StartedMask = 0x2;
        public const float StartedAt = 1.0f;
    }

    public static class P4MapEffect
    {
        // Slot 6 stays as the zone sets it.
        public static readonly (uint State, byte Slot)[] AfterTheThaw =
            [(0x00020001, 1), (0x00080004, 2), (0x00020001, 3), (0x00020001, 4), (0x00020001, 5), (0x00020004, 7)];
        // As a Fate Calibration's clones come, and as it ends.
        public static readonly (uint State, byte Slot)[] Calibrating = [(0x00800040, 1), (0x00800040, 4), (0x00800040, 5)];
        public static readonly (uint State, byte Slot)[] AfterACalibration = [(0x00020001, 1), (0x00200001, 4), (0x00200001, 5)];
        // Slot 6, 0.58 s ahead of the second Almighty Judgment's bar, held through the prison (his fall, never played,
        // puts it back). Seen on the one clear alone; the first Judgment sends nothing.
        public static readonly (uint State, byte Slot) AheadOfTheSecondJudgment = (0x00020001, 6);
    }

    // His own model state through a Fate Calibration, and after it.
    public static class P4ModelState
    {
        public const byte Standing = 0;
        public const byte Calibrating = 4;
    }

    public static class P4ActorId
    {
        public const uint PerfectAlexanderBase = 11349;              // him and his clones
        public const uint PerfectAlexanderName = 9042;
        public const uint Projection = 11350;
        public const uint ArenaObject = TeaConstants.ArenaEObjId;    // each jail is one of the arena's eight
    }

    // InstanceContentTextData lines he says, each shown 4 s: 13.75 s before the Final Word, and just before Fate
    // Projection alpha's bar and Temporal Interference's.
    public static class P4BattleTalkId
    {
        public const uint IAmAlexanderTheAssembled = 24016;
        public const uint FutureSimulation = 24017;
        public const uint TemporalPrison = 24018;
        public const uint DurationMs = 4000;
    }

    public static class P4ActionId
    {
        public const uint AutoAttack = 19083;                        // him at his target, instant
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
        // At a follower the march kills, from a helper.
        public const uint DivineRetributionLight = 18562;
        public const uint DivineRetributionDark = 18563;
        public const uint JJump = 18565;                             // a clone at a location, instant, r10
        public const uint RadiantSacrament = 18566;                  // a clone->self, instant, donut 60
        public const uint Sacrament = 18569;                         // a clone->self, instant, cross 100 x 16
        public const uint IndividualReprobation = 18572;             // instant, r6
        public const uint CollectiveReprobation = 18573;             // instant, r6
        public const uint AlmightyJudgment = 18574;                  // him, 3 s
        public const uint AlmightyJudgmentTelegraph = 18575;         // a helper->self, 1.5 s, r6
        public const uint AlmightyJudgmentHit = 18576;               // a helper->self, instant, r6
        public const uint Punishment = 18577;                        // him at a player, 5 s, r5
        public const uint CapitalPunishment = 18578;                 // him, 3 s
        public const uint CapitalPunishmentHit = 18579;              // at his target, instant, r4
        public const uint IrresistibleGrace = 18580;                 // him at a player, 5 s, r6
        public const uint TemporalInterference = 18582;              // him, 5 s
        public const uint TemporalPrison = 18583;                    // him, 42 s, r100: the enrage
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
        public const uint FateProjectionBeta = 19219;                // him, 5 s
        public const uint FateCalibrationBeta = 19220;               // him, 35 s
        // Beta's shows, each instant and at a projection or from a clone, deciding nothing: the dark and light resolves, the
        // shown J Jump at a location, the shown Radiant Sacrament and Optical Sight from a clone, and the shown
        // Reprobations. UNVERIFIED: ShownCollectiveReprobation, the game data's reading of the stack's show; only the
        // spread's was seen.
        public const uint ShownLightResolve = 18587;
        public const uint ShownDarkResolve = 18588;
        public const uint ShownJJump = 18589;
        public const uint ShownRadiantSacrament = 18590;
        public const uint ShownOpticalSightSpread = 18592;
        public const uint ShownOpticalSightStack = 18593;
        public const uint ShownIndividualReprobation = 18594;
        public const uint ShownCollectiveReprobation = 18595;
        public const uint FateProjectionAlpha = 18555;               // him, 5 s
        public const uint FateCalibrationAlpha = 18556;              // him, 22 s
        public const uint AheadOfAFateProjection = 18581;            // him->self, instant, no effect
        // Another fight's cross, 16 y wide, cast from a helper on a firing clone for its omen alone: P4's own show
        // (18591) is instant and draws no cross. UNVERIFIED: that 18591 shows no cross of its own in the client, and
        // that the borrowed row's name shows on no bar, the helper being unseen and off the enemy list. Its bar ends as
        // the Sacrament fires, and its release then sends the borrowed row's own ActionEffect, carrying no effect;
        // UNVERIFIED what the client shows for it. Should it show anything, the fallback is to cancel the omen's cast as
        // its bar ends.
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
        // With Temporal Displacement on a jailed player, the jail's look, with param JailedLook. UNVERIFIED what the
        // client draws for it.
        public const ushort Jailed = 2056;
        public const ushort JailedLook = 0x86;
        public const ushort TemporalDisplacementOfStasis = 1119;     // P3's Temporal Stasis
        public const ushort Stun = 4163;
        public const ushort MagicVulnerabilityUp = 1138;             // on whoever a Reprobation hits
        // On a projection, with param ProjectionLight or ProjectionDark, for P4Duration.ProjectionColourLasts. A beacon's
        // takes its colour's param as its followers' do: nothing marks a beacon's projection but its standing still.
        public const ushort ProjectionColour = 2195;
        public const ushort ProjectionLight = 0x84;
        public const ushort ProjectionDark = 0x85;
    }

    public static class P4TetherId
    {
        public const ushort Projection = 98;                         // a player to its own projection
        public const ushort HouseArrest = TeaPlaintIds.HouseArrestTether;
        public const ushort RestrainingOrder = TeaPlaintIds.RestrainingOrderTether;
    }

    public static class P4LockonId
    {
        public const uint Spread = 139;
        public const uint Stack = 62;
    }

    // A projection is drawn as its player is, in the player's own gear and weapons; this is the look of one whose player
    // the client has not drawn yet: BNpcCustomize row 221's bytes, which BNpcBase 11350 names, with no weapons and no
    // equipment, as its NpcEquip 0 has it.
    public static class P4Appearance
    {
        public static readonly NpcAppearance Projection = new(
            Customize: [2, 0, 1, 50, 3, 1, 4, 1, 10, 38, 5, 0, 0, 1, 0, 38, 130, 0, 0, 0, 0, 50, 1, 50, 0, 1]);
    }

    public static class P4Geometry
    {
        // Where a Fate Calibration's projections walk, at a run's pace, each turning to the middle where it stops (x east,
        // z south). Alpha's shuffle: to a spot of the two huddles, out to the ring, back to the huddles, each projection
        // to its own spot, dealt anew each leg. UNVERIFIED: the legs back to the huddles were seen cut short, the fight's
        // shows coming as they walk.
        public const float ProjectionsWalk = 6f;
        public static readonly Vector2[] AlphaHuddles =
        [
            new(-9.2f, -3.1f), new(-8.7f, -0.2f), new(-7.5f, 0.4f), new(-8.7f, 3.0f),
            new(6.8f, -3.1f), new(7.3f, -0.2f), new(8.4f, 0.4f), new(7.3f, 3.0f),
        ];
        public static readonly Vector2[] AlphaRing = [.. Enumerable.Range(0, 8).Select(k => OnBearing(22.5f + 45f * k, 10f))];
        // Beta's: first to a spot of the huddle in the south, each its own, then by role to where its future plays out,
        // then the futures' walk (BetaFutureWalk), then the beacons a few steps in.
        public static readonly Vector2[] BetaHuddle =
        [
            new(-10.4f, 7.3f), new(-7.3f, 7.9f), new(-6.5f, 7.5f), new(-5.3f, 5.7f),
            new(3.8f, 7.3f), new(6.9f, 7.9f), new(7.6f, 7.5f), new(8.8f, 5.7f),
        ];
        // Beta's role spots with the light beacon's projection in the east; the fight mirrors them west to east with the
        // light beacon in the west, as it does when the north clone stands north-north-west (BetaMirror).
        public static Vector2 BetaRoleSpot(TeaP4BetaRole role) => role switch
        {
            TeaP4BetaRole.LightBeacon => new(17.5f, 7.3f),
            TeaP4BetaRole.DarkBeacon => new(7.3f, 17.5f),
            TeaP4BetaRole.LightLong => new(0f, 10f),
            TeaP4BetaRole.LightShort => new(7.07f, -7.07f),
            TeaP4BetaRole.DarkLong => new(-7.07f, 7.07f),
            TeaP4BetaRole.DarkShort => new(7.07f, 7.07f),
            TeaP4BetaRole.LightSharedSentence => new(-9.24f, -3.83f),
            _ => new(4.6f, 16.4f),
        };
        // The futures' walk: the light ones to the light beacon's projection, the dark ones straight away from the dark
        // beacon's until they stand this far out. Each stops where its show comes.
        public const float BetaFuturesWalkOutTo = 19f;
        // The beacons' projections step in this far just before their Reprobations show.
        public const float BetaBeaconsStepIn = 5.5f;
        public static float BetaMirror(float northClone) => northClone == 22.5f ? 1f : -1f;

        public static Vector2 OnBearing(float bearing, float radius)
            => new(radius * MathF.Sin(float.DegreesToRadians(bearing)), -radius * MathF.Cos(float.DegreesToRadians(bearing)));

        // In the middle, facing north.
        public static readonly Placement AlexanderInTheMiddle = new(Vector3.Zero, MathF.PI);
        // South, as he casts a Fate Projection.
        public const float AlexanderFacesForAFateProjection = 0f;
        public const float AlexandersHitbox = 10.8f;
        // Fate Calibration alpha's four clones stand this far out, past the rim, on these bearings, facing the middle.
        public const float CloneRadius = 23.5f;
        public static readonly float[] AlphaCloneBearings = [292.5f, 337.5f, 22.5f, 67.5f];
        // The clone that tells alpha's first order and casts it: the end clone beside the safe one, the westernmost
        // with the safe clone on 337.5 and the easternmost with it on 22.5. UNVERIFIED that it never comes from the
        // other end.
        public static float FirstOrdersClone(float safeClone)
            => MathF.Abs(MathF.IEEERemainder(AlphaCloneBearings[0] - safeClone, 360f))
               <= MathF.Abs(MathF.IEEERemainder(AlphaCloneBearings[^1] - safeClone, 360f))
                ? AlphaCloneBearings[0]
                : AlphaCloneBearings[^1];
        // UNVERIFIED: one source gives the safe inner radius 8; the sheet gives only the outer 60.
        public const float RadiantSacramentSafeWithin = 8f;

        // How far the march pushes each follower. UNVERIFIED within a yalm, which is as good as a drawn position is:
        // followers were drawn marching 18.75 to 19.93 y.
        public const float MarchLength = 20f;
        // A follower nearer its beacon than this has no direction from it, and is pushed backward along its own facing,
        // as the engine pushes a bot standing on a push's source. UNVERIFIED: what the game does with one there.
        public const float OnItsBeaconWithin = 0.01f;
        // A light follower dies whose centre comes this near its beacon's. UNVERIFIED: the two players' hitboxes, taken
        // for a touch; one source says only that a touch kills, and another's 22 y start is a hint, not a line.
        public const float LightFollowerTouchesWithin = 1.0f;
        // A dark follower dies that stood farther than this from its beacon as the march was ordained. UNVERIFIED: followers
        // lived from up to 4.06 y and died from 4.25 y, read at the Ordain; read at the set-off, which the fight does not
        // tell apart from it, they died from 4.50 y.
        public const float DarkFollowerReach = 4.15f;
        // Almighty Judgment's squares: the arena's 5 x 5 grid of cells 8 y apart round the middle, each wave a third of it,
        // as (column, row) from the north-west, x east and z south. The waves come in this order, the first any of the
        // three (UNVERIFIED: the two Judgments seen started on the first and the second). Each goes off as the sheet's r6
        // circle on its cell's centre.
        public const float AlmightyJudgmentCell = 8f;
        public static readonly (int Column, int Row)[][] AlmightyJudgmentWaves =
        [
            [(3, 4), (1, 4), (2, 3), (0, 3), (4, 2), (1, 1), (0, 1), (2, 0)],
            [(4, 4), (0, 4), (1, 3), (3, 2), (2, 2), (1, 2), (3, 1), (4, 0), (0, 0)],
            [(2, 4), (4, 3), (3, 3), (0, 2), (4, 1), (2, 1), (3, 0), (1, 0)],
        ];
        public static Vector2 AlmightyJudgmentCellAt((int Column, int Row) cell)
            => new((cell.Column - 2) * AlmightyJudgmentCell, (cell.Row - 2) * AlmightyJudgmentCell);
        public const float AlmightyJudgmentRadius = 6f;
        // Irresistible Grace's circle round its target, the sheet's.
        public const float GraceRadius = 6f;
        // Temporal Prison's jails: the floor spot of each of the arena's clocks, this far out, in the order the zone spawns
        // the clocks (TeaConstants.ArenaLayouts), which is the order they light: clockwise from the north-east, the north
        // last. A jail shuts on whoever stands within JailReach of its spot. UNVERIFIED: the reach; the jailed stood up
        // to 2.4 y from their spots.
        public const float JailsOut = 12f;
        public static readonly Vector2[] JailSpots = [.. Enumerable.Range(1, 8).Select(k => OnBearing(45f * k, JailsOut))];
        public const float JailReach = 3f;

        // Individual and Collective Reprobation's circles, the sheet's.
        public const float ReprobationRadius = 6.0f;
        // A J Jump's circle round where it lands, the sheet's.
        public const float JJumpReach = 10f;
        // Each of beta's shown J Jumps lands this far out, across the middle from its clone, where the fight's projections
        // stood by then. UNVERIFIED that it lands there wherever they stand: the fight's walked there on a set path, which
        // is not played, and the sim's stand on their players.
        public const float ShownJJumpLandsOut = 18.99f;
    }

    public static class P4Duration
    {
        // From the press as heard. UNVERIFIED for him: P2's value. Only upper bounds are known, each a polled target line
        // after the Provoke's own line: at most about 0.15 s on Alexander Prime in P3, about 0.03 s on P2's bosses, and the
        // press comes before that line by the client's round trip, which nobody measured. Nothing in the part hangs on it
        // closer than 0.3 s.
        public const float ProvokeTakesHold = 0.38f;
        // His auto-attacks (TeaP4AutoAttacks): one every AutoAttackEvery while he can reach his target. A bar of his own
        // stops the beat where it stands, and once its action lands the next swing comes when what was left of the beat
        // has run, never sooner than AutoAttackAfterALanding. The first swing after he turns targetable is each turn's
        // own: FirstAutoAttack as the phase opens, FirstAutoAttackAfterBetasWarpIn as he comes back from beta, and none
        // after alpha's warp-in until Ordained Punishment has landed, AutoAttackAfterPunishment after its action.
        public const float AutoAttackEvery = 3.03f;
        public const float FirstAutoAttack = 5.07f;
        public const float FirstAutoAttackAfterBetasWarpIn = 2.18f;
        public const float NoAutoAttackUntilPunishment = float.PositiveInfinity;
        public const float AutoAttackAfterALanding = 0.98f;
        public const float AutoAttackAfterPunishment = 3.07f;
        // A later start's boss takes its target this long into the part.
        public const float TakeTargetsAt = 0.5f;
        // The engine's, not the fight's: a projection or a clone is spawned hidden this long before the first thing sent
        // to it, since the client has a packet-spawned actor only some frames later, drops what is sent to it before and
        // never redraws a tether drawn to it then. Past the spawn's 20-frame timeout at 10 frames a second.
        public const float SpawnedAheadOfItsShow = 2.0f;

        // Each projection's colour, from the futures' tethers.
        public const float ProjectionColourLasts = 4.0f;
        // The Final Word's statuses last from their landing to the Ordained statuses that replace them.
        public const float FinalWordStatusesLast = 10.0f;
        // Almighty Judgment: from his bar's start, each of its three waves' telegraphs comes this long after it (1.5 s bars
        // from helpers on its squares), and each wave goes off this long after it, in the same order. Read on the user's
        // one clear (two Judgments, the waves within 0.03 s of each other).
        public static readonly float[] AlmightyJudgmentTelegraphs = [6.12f, 8.09f, 10.10f];
        public static readonly float[] AlmightyJudgmentGoesOff = [14.13f, 16.14f, 18.15f];
        // Irresistible Grace's bar starts this long after Almighty Judgment's.
        public const float GraceAfterAJudgment = 14.19f;
        // Temporal Prison: a jail starts lighting this long after its bar's start, the next every JailsEvery, and each
        // shuts JailLightsFor after it starts, but the eighth, which shuts LastJailShutsAfterThePrison into the bar, 1.6 s
        // after the bar's end, as the enrage lands. UNVERIFIED: the jails' lighting past the fourth, and the eighth's beat,
        // whose jailing alone is known.
        public const float FirstJailLightsAfterThePrison = 1.88f;
        public const float JailsEvery = 5.0f;
        public const float JailLightsFor = 8.0f;
        public const float LastJailShutsAfterThePrison = 43.26f;

        // The march stands still this long under the Ordained statuses, then pushes for MarchPush, at one speed, the
        // statuses running out as it ends. UNVERIFIED: that the client slides the human at one speed too, which would
        // move only the moment a follower crosses the rim or touches its light beacon, never who dies.
        public const float MarchStandstill = 1.0f;
        public const float MarchPush = 4.0f;
        // A dark follower too far from its beacon is struck this long after the Ordain, its Ordained status taken off
        // DarkFollowersStatusGoesBefore ahead of the strike.
        public const float DarkFollowerStruckAfterTheOrdain = 4.72f;
        public const float DarkFollowersStatusGoesBefore = 0.09f;
        // Each Reprobation's Magic Vulnerability Up on whoever it hits.
        public const float ReprobationVulnerability = 3.96f;

        // Each of beta's jumping clones reads the living player farthest from it this long before its J Jump goes out.
        // UNVERIFIED: the one double landing seen came down where its player had stood 0 to 0.33 s before.
        public const float JJumpTargetReadBefore = 0f;
        // A clone is turned toward the player it leaps at this long ahead, for its model, which shows a turn a flush late.
        public const float CloneTurnsAheadOfAJJump = 0.1f;
        // A J Jump's Physical Vulnerability Up on everyone it hits.
        public const float JJumpVulnerability = 4.96f;
        // A J Jump's deaths show this long after it lands, decided as it lands: 1.16 to 1.21 s.
        public const float JJumpDeathShowsAfter = 1.18f;

        // He turns untargetable this long before his warp-out's timeline, and his warp-in's timeline comes this long after
        // he turns targetable again.
        public const float WarpAfterTargetability = 0.09f;

        // Ordained Capital Punishment's three hits, this long after its ability.
        public static readonly float[] CapitalPunishmentHits = [3.13f, 4.2f, 5.27f];
        // Ordained Punishment's Physical Vulnerability Up lands on its target this long after its hit, and runs
        // PunishmentVulnerability from its landing.
        public const float PunishmentVulnerabilityLands = 1.16f;
        public const float PunishmentVulnerability = 30f;
        // The engine's, not the fight's: a Capital Punishment hit due within this of Ordained Punishment's line is settled
        // before the line picks its target, so float rounding between the two times never decides which comes first.
        public const float SameMoment = 0.001f;
    }

    public static class P4Rules
    {
        // UNVERIFIED that he never walks: no source shows him walk.
        public static readonly TeaBossWalk NoWalk = new(0f, 0f, float.PositiveInfinity);
        // How far past his hitbox's edge his auto-attack reaches a target's centre. UNVERIFIED: the pulls show him
        // stop swinging at a tank the march carries 20 y off, and nobody measured the edge.
        public const float AutoAttackReachPastHisHitbox = 3.5f;
        // A Collective Reprobation holding fewer kills everyone in it. UNVERIFIED pick: three were seen to live, and the
        // sources call fewer than four lenient without saying where it stops.
        public const int AStackNeedsAtLeast = 3;
        public const int StackMarkers = 2;
        // Irresistible Grace kills everyone sharing it when fewer than this stand in it. UNVERIFIED pick: all eight took it
        // in the one clear; it is a party stack.
        public const int GraceNeedsAtLeast = 5;
        // A human tank in one of Ordained Capital Punishment's hits needs this much of its own mitigation up, in
        // Mitigation.Effective's terms; a hit taken alone kills nobody. UNVERIFIED, P2's punch's line: every tank's own
        // cooldowns reach 0.28 or more, so the line sits under that. The one hit seen taken alone, under cooldowns, left
        // its tank with 83 % of its health.
        public const float CapitalPunishmentMitigation = 0.2f;
        // A J Jump's throw on whom it hits but does not land on, the Knockback sheet's row it names: straight away from the
        // landing. UNVERIFIED that it throws a tank its invulnerability spares: seen once, on a player the splash killed,
        // with Stun, which is not played.
        public const float JJumpKnockback = 30f;
        public const float JJumpKnockbackSpeed = 30f;
    }
}
