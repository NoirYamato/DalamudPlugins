# Pull-log report: TEA

- TEA's report is `Reports/TeaPullLogs/TeaPullLogReport.cs` (`TeaUnverifiedValues`, run the same way (`guide/pull-logs.md`) with
  `--filter Name=TeaUnverifiedValues`, writing `pull-logs/tea-unverified.txt`). Its measure classes
  (`TeaPullLogReport.Measures`) cover P1: the timeline, the actors, the Protean Waves, the Liquid Hand and the cleaves,
  the dolls and Emboli, Drainage and Throttle, Limit Cut and the deaths; P2; P3; and P4 (P2's, P3's and P4's bullets
  close this list).
  `TeaPullLogReportTests` is its companion. `TeaSource` names the files its findings look in; the two on the Liquid's
  facing lock (it keeps its facing and stands still through a Protean sequence) look in `TeaBoss.cs`, where the lock is
  played (`KeepItsFacing`).
  - What the three reports share is in `Reports/PullLogs/`: `PullLog` (a pull as typed events; `TopPull`, `TeaPull`
    and `UcobPull` derive from it), `LogFinding`, `SimSource`, `LethalHits` (TOP's and TEA's) and the report's text.
  - A fifth verdict, "measured, not in the sim", is for what the fight does that no scenario plays: a doll killed,
    health (maximum hit points, the Liquid's halving at the split, Hand of Pain's gap) and the like. Such a finding points at the scenario's own note that it isn't played, so building it,
    which rewords the note, fails `TeaPullLogReportTests` for every finding that then has a value to check.
  - A part's literals are read from its `fight.X(start + 4.8f)` lines (`SimSource.PartTime`) and held against the
    event's time after the cast the part is timed by: the Liquid's telegraphed cast for Protean 1, Cascade 2's cast for
    Cascade 2, the first Hawk Blaster pair for Limit Cut. The pull's lines take no `start` (`fight.X(38.6f)`,
    `SimSource.FightTime`) and are held against the combat flag, which also gives each part's place on the fight's
    clock; a pull the log joined after its start (the Living Liquid not at full health as it opened) is left out of
    those.
  - The pull's findings are held against the sim: its timeline, the Liquid before the pull and the Hand's appearing,
    a Provoke taking hold (the Hand's set-off after the main tank's Provoke), the dolls' spots, tethers, Exhausts,
    stand-off and walking speed, an untouched doll a boss passes, and the feed. A doll's tether is held to its delay
    after the first player's action on it (the median within 0.15 s of `DollTethersAfterItsFirstHit`). The feed's
    distance is held as a line, not a mean: dolls walk in across it, so the finding differs when a feed went out
    from beyond `DollIsFedWithin`, and, with 20 feeds or more, when none came within a quarter yalm of it. The
    cleaves' damage is listed with what covered it and reads inconclusive: a tank lived through a bare Fluid Swing,
    no Fluid Strike was taken bare and no non-tank was hit by either, so the sim asks for no cooldown.
  - A pull carries what stood as it opened (`ActPull.Standing`: each combatant's 03 line, each object's 261 Add and
    the map effects since the last pull), which is where the Liquid's spot before the pull, the helpers and the
    entrance barrier are read from; a combatant of the pull before can linger there, so the report takes what joined
    with the pull's own Living Liquid. The plugin's own runs are left out by asking for a cast or an ability of the
    fight's own actors: a fairy's ids sit among the enemies'. The barrier's and the map effects' findings read
    upstream's zone files by path (`TeaReplayData.cs`, `TeaConstants.ArenaStates`), since `TeaSource` holds
    NoirMech's: each pull's resets are held against the seven slots every run sets as it starts.
  - A boss's own spot and facing on a cast, an ability or a move line are the server's. "Closest" and "farthest"
    among players are told apart no finer than a yalm, and a player's bearing from a boss a few yalms away turns by
    ten degrees for a yalm of error. A player just raised (Transcendent) is left out of kill rules as one under a
    tank's invulnerability is; the wave and Cruise Chaser rules also leave out a hit on a player an earlier hit had
    already left at 0 HP.
  - Two clocks. ACT stamps the lines it writes from memory (a combatant's or an object's add and remove, the combat
    flag) before the packet lines of the same moment. `PullLog.LagOfMemoryLines` measures by how much, per pull: the
    median over the memory lines that two packet lines less than 0.1 s apart bracket, 0.35 to 0.44 s in these logs,
    and nothing with fewer than 20 readings. `TeaPull` moves its memory lines onto the packets' clock
    (`alignMemoryLines`), so what is timed from the flag or from an actor's appearing sits on the clock of the casts;
    the report prints each pull's lag. TOP's pulls are read as before.
  - A hit carries its own effects (`ActHit.Applies`, `KnockbackRow`): the statuses it applied and the Knockback
    sheet's row it threw by. A debuff is tied to the hit that left it and timed from that line, and a throw is read
    as its row's distance, with the measured slides beside it. `ActMusic` is the duty's change of BGM row, kept in a
    pull's `Standing` when it comes between pulls.
  - Limit Cut's findings hold the charge's facing rule and the vulnerabilities' clear. The first takes the charge's
    hits on players who lived and held nothing, and sets whether each was thrown against how far off its facing he
    stood, read on the hit's line and again on its effect result half a second on, since the facing a log gives
    another player trails a turn: it matches while each one not thrown faced within 55 degrees of him on one reading
    and each one thrown 35 or more off on one. The second times the stamp after the last charge at which a living
    player loses a vulnerability of his before it runs out, and counts those that outlast it. Both are tested on
    made-up pulls only.
  - What the sim plays on its own terms is measured as the sim asks it: a boss's stand-off from its target as the
    distance past their two hitboxes while the target stood still, an Embolus's contact as the distance past the
    toucher's hitbox, the rim by who was seen past it and who came back.
  - A verdict reads matches only where a sample could have said otherwise. A slam's distance needs slams on both
    sides of it, and its finding prints the room the pulls leave for the line; with every slam on one side it reads
    inconclusive. The rim under Cruise Chaser's throws counts every player a hit left alive whose named row ends a
    yalm and more past the rim, and reads DIFFERS if one that was seen to slide lived on; one that lived without
    sliding is listed and left out, as is a throw's length taken from a hit that names no row.
  - A finding over several literals (Limit Cut's series of blasts, cleaves and charges) names every row's line, so a
    literal the scenario no longer holds shows as `:?` and "not found in the scenario", and `TeaPullLogReportTests`
    fails on it. That test also feeds every measure pulls that show little (a wipe in the first seconds, one boss
    alone, an Embolus on two move lines) and fails on a NaN in any measured or detail line.
  - The retune of both TEA scenarios took its values from this report, which then read matches for them,
    "inconclusive" for what one or two pulls showed (those keep an UNVERIFIED mark with the bounds seen) and "measured,
    not in the sim" for health and the auto-attacks. The pull was built from the same report, and three of its unmarked
    constants were read off its rows by hand; on the logs P2 was measured from they read matches: `ProvokeTakesHold`
    (0.67, the Hand's median set-off), `DollStopsPastTheHitboxes` (a median 3.3 y; 3.28) and
    `DollTethersAfterItsFirstHit` (0.6, a median 0.63). The Provokes seen on the Living Liquid are not measured, since
    the finding reads the Hand's set-off only. Those logs read eleven of P1's findings DIFFERS, most a few pulls against
    many. Three are settled since (this file's last bullet): the Hand's form against the bosses' distance, the slam of
    state 20 and the feed's line (dolls fed from up to 4.85 y). Nobody has settled the others, so P1 plays them as it
    did: the unseen set's four closest and a wave on a carrier of the debuff, the Embolus's walk and Outburst killing
    everyone, two tornadoes tethering and Throttle's count, and Limit Cut's Hawk Blasters killing and their reach.
  - P2's measures (`TeaP2*PullLogs`, after P1's in `Measures`, with `TeaP2Source` naming P2's files): the timeline, the
    bosses, the Nisi, the water and the lightning, the chakrams with the Hawk Blasters, Photon and Spin Crusher, the
    tornadoes, Missile Command, the Verdict part (the shield, Flarethrower, Propeller Wind), Super Jump and the ray, and
    the deaths. Each reads a pull from J Kick's first hit (`TeaP2Fight`, whose `BruteJustice` is that hit's source) on
    the fight's clock K, seconds from that line, and, where a boss's doings over a dead party would count, leaves out
    what follows the party's wipe (`Wiped`). P1's tornado sets, Drainage tethers and deaths end at J Kick, since P2's
    tornadoes rise and tether by P1's ids, and a pull's track and map effects as it opens are each the last set before
    it: the tail after a pull can carry the next phase's before the reset sets the first's again.
  - A part's literal is read from its `fight.X(start + 4.8f)` line and put on K by where its part starts
    (`TeaP2Source.Part`, through `TeaP2BjccParts.FightClock`), so each timeline row is held against K itself. A row
    timed from another event says so (Gavel's clearing, from Gavel's own release, and the gaol's leaving, from Propeller
    Wind's), and one whose time is the party's doing (the shield's break, the bosses' leaving) is a pick and reads
    inconclusive. An actor appears on the client's add line 0.1 to 0.45 s after the server made it, so an appearing
    matches from 0.15 s before the sim's time to 0.55 s after it.
  - A rule's distances are read off players standing still around the moment (`StillAround`: still half a second either
    side, since another player's drawn track trails the server's); the Nisi's touch also off the logging player walking
    in on one standing still while their distance falls: its own spot runs ahead of the server's, so its reading bounds
    the touch from below, and only while it closes in, since a touch's status line can come after it. A kill rule the
    sim plays without health (a stack's count, Drainage, Flarethrower's harmless cone) counts only players whole as the
    hit landed (`TeaP2Fight.Whole`: not just raised, with neither Weakness nor Brink of Death, and at four fifths of
    their hit points or more). A boss's hold after a bar runs from the bar's release to its first own line that moves or
    turns it, and times the hold only where its target needed it before the hold ran out (more than 20 degrees off its
    facing or 3 y past the two hitboxes) and no bar of its own came first; otherwise the release bounds the hold from
    below.
  - The parser reads three more things for P2: a 261 line's model status (`ActModelStatus`, the chakrams' fade), the
    count a status line carries (`ActStatus.Stacks`, Heavy's 40) and a hit the game nullified (`ActHit.Nullified`, one
    on the shield's back).
  - P2 was built on three of the user's logs, 127 TEA pulls (51 past J Kick, 5 at Gavel); the oldest has since been
    archived, so a run on ACT's folder read two, 99 pulls (41 past J Kick, 4 at Gavel), until TEA P4's logs joined them
    (below). On those two P2's 180
    values read 130 matches, 6 DIFFERS, 15 inconclusive, 2 measured but not in the sim and 27 not in these logs (no pull
    reached Photon 2, so nothing of the Super Jump part is measured, and nobody was hit by an Earth Missile, a Shrapnel
    or a non-tank's Spin Crusher), and P1's 173 read 132 matches, 11 DIFFERS, 18 inconclusive, 9 measured but not in
    the sim and 3 not in these logs, as on three. The six DIFFERS are rules the sim plays
    as they are, each marked UNVERIFIED where it is played with the counts against it, and the user kept every one
    (2026-11-29). Two change nothing a run plays, since a death freezes the run 5 s later and godmode keeps everyone
    up: a dead member of the group takes no colour and nobody takes it (in two of four such landings it went to a
    player of the other group), and a Punishing wipes the party (three of the five seen alone did). The others: a water
    stack of fewer than three kills everyone in it (the user's rule; four of six two-player waves killed nobody, six of
    eight on three logs); Drainage kills a whole player (the same rule; a tank lived through one of six, one of eleven
    on three logs); Drainage goes out 0.3 s after its tether (the eight on two logs came 0.09 to 0.22 s after theirs;
    the three logs' 0.67 s kept it inconclusive); an Enumeration must hold three (upstream's Wormhole's rule; of eight
    circles of one or two by the client's positions only one, a pair, was hit, and lone marked players never were).
    The tornado's tether, the user's rule as it was, read DIFFERS on the strict beat (four of thirteen tethers fell 0.1
    to 0.34 s off it, each a tornado's first) and the user took it as it is now: a tornado with nobody in its reach as
    a check falls due tethers whoever comes in first, at once, and checks again 0.76 s after each tether. On two logs
    five of eight tethers came after the tornado could tether, four of them off a strict 0.76 s beat from the first
    check, which that beat cannot give, and none on a player drawn more than a yalm inside its reach at that moment or
    half a second before its tether (8.2 to 9.6 y and 8.6 to 9.5 y): the finding reads matches only on such a late
    tether off the beat, and inconclusive where every tether fits the strict beat too. A tornado's first check is timed
    only by a first tether on a player drawn in its reach as it falls due (4.68 to 4.70 s after the wave).
    The inconclusives are bounds the sim's value sits inside (the set-off, J Kick's hold, the grown ice's reach, when a
    Hawk Blaster reads its spot, where a walking carrier's tornado rises), rules seen once or never put to the test (the
    sludge, a crowded thunder, a mine's blast on others or set off by a non-tank, anyone in Cruise Chaser's sight at
    Propeller Wind), the party's doing (whom each boss takes, the shield's break) and the deaths' two listings. Two
    shields never broke: their Invincibility ended at Limit Cut's cast + 11.05 s (K 96.8), with Damage Up on Cruise
    Chaser, which the sim now plays on a shield left standing, though it judges the shield at 96.06 (the user left
    moving the judgment for later: the bots hold in front of the shield until it, and the third pass waits for it). One
    tornado the cone missed flooded the arena 25.73 s after its wave, which the sim plays for any tornado left standing
    (`TornadoFloodsAfterItsWave`, with a finding of its own).
  - P3's measures (`TeaP3*PullLogs`, after P2's in `Measures`, with `TeaP3Source` naming P3's files): the timeline (every
    cast, ability, add line, status, tether, marker and the music change of the four parts, each kind numbered within the
    part it falls in, each bar's release after its cast line against the sheet's seconds, the thaw read off the players
    living on, since a player's statuses go with its death, the orbs' tethers read off the orbs whatever their id, with a
    finding of the id, timed only where most pulls that ran past them log a tether line on an orb (the others are listed
    with every tether line round the orbs' window), and the countdown and the last blow held from Divine Judgment's
    success, the party's doing, rather than on S), the robots' cones (each at its closest living player it has not yet gone
    at, the player each went at read as the nearest living one within 20 degrees of the hit's own heading, so a cone that
    missed a player standing on the robot's centre still names it, with a count of the picks where one it had gone at
    stood nearest of all and whether it went back at that one, and whom each hit killed against the Stasis's and
    Inception's rules),
    Divine Judgment's last blow (the tank limit break 3's status and its 1.0 s before the blow) and the deaths. Each reads a
    pull from Temporal Stasis's cast line (`TeaP3Fight`) on the fight's clock S, as the scenario lays its parts out, until
    Perfect Alexander first turns targetable where a pull reaches P4 (`Ends`). A part's literal is read from its
    `fight.X(start + 4.8f)` line, or its `wormhole.` or `judgment.` line, and put on S by where its part starts
    (`TeaP3Source.Part`); an appearing matches from 0.15 s before the sim's time to 0.55 s after it, as P2's do, and a row
    whose time is the party's doing (the robots' and his falls, Divine Judgment's success) is a pick and reads
    inconclusive.
  - P3 was first measured on ACT's folder and its archive: 107 logs, 401 TEA pulls, 26 reaching P3 and 3 of those P4. Its
    timeline's DIFFERS were retuned: time stands still as Temporal Displacement lands, 1.09 s after Temporal Stasis goes
    out (S 9.09), the weather and the track turning as the cast goes out (S 8.0, the music measured at 7.97), and the thaw
    comes at S 18.07; at Divine Judgment he turns untargetable with the add phase's layout (j 28.84), not as his warp
    starts (26.64); and three of the report's own rows were wrong (Wormhole's Sacrament and Incinerating Heat held as
    hits against their casts, the countdown and the last blow on S). Of the cones, 222 of 227 went at the closest and 2 at
    another, both cones that missed a player standing on the robot's centre, which the heading now reads. The Stasis's
    rule read DIFFERS: a player caught beside the bait carrying nothing lived about 6 times in 10, and the user took the
    rule as it is now (2026-12-10): a cone kills only whom it finds carrying a cone's or Severity's vulnerability, in the
    Stasis and at Inception's Alpha Swords, as Inception's Flarethrowers already did, so it reads DIFFERS on the players a
    cone killed unhit. On the same logs after the retune P3's values read 103 matches, 4 DIFFERS (those cone rules), 7
    inconclusive (the orbs' tethers, the party's doing and the deaths' two listings) and 3 not in these logs. Only 1 of
    the 22 pulls that ran past the orbs' tethers logs a tether line on one, so their id is likely sent with the orbs'
    spawn (UNVERIFIED). Of the cones' picks, 36 found one they had gone at nearest of all, and went back at it once and on
    to the next 35 times.
  - P4's measures (`TeaP4*PullLogs`, after P3's in `Measures`, with `TeaP4Source` naming P4's files): as P4 begins (the
    music, the arena's slots, where he stands and faces, Enigma Codex, his clones), the timeline, the Final Word (its
    statuses, both orders, the march), Optical Sight, alpha (the clones and the projections, their tethers, who casts
    each shown row, the Plaints, the crosses, the slots and his model state), beta, the busters (Capital Punishment's
    hits, Ordained Punishment and its debuff, a Provoke on him) and the deaths. Each reads a pull from his first
    targetable line (`TeaP4Fight`), on the fight's clock P, seconds from that line; his clones share his base, and the
    projections and clones may reach the log as memory lines alone, so actors are told apart by the base either kind of
    line names. A part's literal is read from its `fight.X(start + 4.8f)` line and put on P by where its part starts
    (`TeaP4Source.Part`). Beta's timeline rows are held on beta's own clock, each pull's put on P by the sim's Fate
    Projection beta (`OnBetasClock`); where beta begins on P (its cast, and the alpha part's end) is the party's doing
    and reads inconclusive.
  - Beta's own measures (`TeaP4BetaPullLogs`): who casts each shown and real row, the clones on alpha's bearings at both
    warp-ins, the jumpers landing 18.99 y across the middle and standing there, the shown Radiant Sacrament from its
    jumper's landing, each show on its roles' projections, the tethers between projections from the dark one, the
    futures on the players, the pairs judged, a Shared Sentence of three or more, Solidarity's statuses, Surety's death
    delay, each J Jump on the farthest living player, two landings, the splash, a single landing on a carrier of 695 (a
    single inside another's 10 y counted as a splash), when each J Jump reads its player (bounded from the landed-on
    players' drawn tracks, their lag counted), the deaths' delay and the landings' 695, and Radiant Sacrament's 8 y.
  - What the report's pieces gained for P4: `SimSource.LineOnce`, an anchor that reads `:?` when its file holds the
    text twice, which beta's rows use (on P4's files and `TeaPlaints.cs`), so a copy of an anchored line elsewhere in
    its file fails `TeaPullLogReportTests` and such a line must stay unique; `SimSource.PartTime`'s `literal`, the
    literal-th `start + x` of a line that holds several; `ActPositions.Samples`, an actor's own samples between two
    times, which a walk's speed is read from so the straight line drawn across a gap does not smear it; and a cast
    target on the test lines' `ActLogLines.Cast`.
  - ACT's folder now holds five logs, 118 TEA pulls, three of which reach P4 and one of which is the clear, which goes
    on past beta. On them P4's 214 values read 189 matches, 4 DIFFERS, 15 inconclusive, 3 measured but not in the sim
    and 3 not in these logs: as P4 begins 4 matches and 1 measured, the timeline 103 matches, 1 DIFFERS and 2
    inconclusive, the Final Word 14, 1, 3 and 1 measured, Optical Sight 5, 1 and 3, alpha 23 matches, 1 measured and 1
    not in these logs, beta 32, 1 and 2, the busters 8 matches, 3 inconclusive and 2 not in these logs, and the deaths'
    two listings inconclusive. The four DIFFERS are played as they are: a turn alone keeping Ordained Stillness (one
    player of 23 failed it turning 168 degrees in place, two others kept it turning 139 and 50) and the spread's markers
    on every living player, both the user's answers (2026-12-05); a pair member judged where its fallen partner fell
    (one House Arrest survivor 4.0 y from where its partner fell died), the family's rule kept UNVERIFIED until a second
    sighting by the user's answer (B-D9 C, 2026-12-05); and the dark long's projection leaving beta at 32.87 (32.36 to
    32.88 s into the part on three pulls), kept UNVERIFIED with its bounds, the user's to take. Measured but not in the
    sim: whom an order judges (the sim judges the player's seat alone), the projections' walk (no projection walked then,
    the user's answer; they do since 2026-12-10, `guide/tea/p4.md`) and his clones from the phase's start. Not in these
    logs: the projections' colour status (in alpha, where
    the report looks for it in status-gain lines; beta's comes in status-list lines, `guide/tea/p4-beta.md`) and Ordained
    Punishment's two kills (no pull showed its debuff carried into it, nor anyone near its target).
  - The clear also reaches P2's Super Jump part, and on the five logs P2's 180 values read 131 matches, 24 DIFFERS, 16
    inconclusive, 2 measured but not in the sim and 7 not in these logs, and P1's 173 read 133 matches, 8 DIFFERS, 19
    inconclusive, 8 measured but not in the sim and 5 not in these logs. Besides the six the user kept, P2's DIFFERS
    were left for a P2 retune, made since (this file's last bullet). The clear's own: Photon 2 cast at K 138.24 (n 21,
    138.11 to 138.42), 0.26 s
    before the sim's 138.50, its hits with it; Super Jump's landing, which none of the 10 hits seen killed whom it hit;
    and the ray, which went toward the farthest player (0.9 degrees off its bearing on average, n 33) rather than his
    target (17.2), as the sim's does since that retune.
    The others read so on the logs added since P2 was measured: the bosses' walk, hold and Provoke,
    the stacks' counts and moves, Photon's hits on the living, Missile Command's markers and Ice Missile, Heavy's
    count, the shield's front, Whirlwind 2 and Flarethrower's pick.
- The first run on both folders (`guide/pull-logs.md`; December 2026, 401 TEA pulls, 23 to 26 of them through Super Jump) retuned
  what differed: the Super Jump part (landing 4.31 s after its cast, the ray at the living player farthest from Brute
  Justice, its hits 0.62 s in and 1.07 s apart), the tornado's 7 y reach (the bots still keep out of 7.6 y) and P1's
  Hand slams (palm 6.4 y, fist 16 y). Left as they were, each with its reason by its value: Photon and Divine Ray
  Punishment 0.2 s early in the logs (within the 0.25 s tolerance), the Hand forms' misfits and the dolls fed past
  4.6 y (client lag), Flarethrower's three cones that left their target (by the target, 1.6 degrees off it on
  average), Provoke's 0.38 s, and the six the user kept.
