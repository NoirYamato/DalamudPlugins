# TEA P1

`Scenarios/Tea/`: upstream's `TeaZone` (The Epic of Alexander, territory 887) with NoirMech's `P1` phase beside
upstream's `I1` and `P3`, `P1LivingLiquid/`, the phase's fight from the pull to the kill (`guide/tea/p1-living-liquid.md`), and
`P1LimitCut/`, the intermission that ends the phase, which the rest of this section is about: `TeaP1LimitCut`, the piece
that plays it, which Living Liquid plays as its last part (Living Liquid's section), and its own scenario, off the menu
since then, whose tests play the piece alone. Ids and tunables are in
`TeaP1Constants.cs`, beside upstream's `TeaConstants.cs`: NoirMech's nested classes are all `P1`-prefixed and its
fields always qualified, so the two don't collide. Both scenarios were retuned to the pull-log report (`guide/pull-logs-tea.md`):
what it could not settle keeps an UNVERIFIED mark there, in `TeaP1Actions.cs` and in the scenarios, with the bounds the
pulls leave it.
- The arena has no wall, and whoever goes past its rim (r 20, the zone's `TeaConstants.Geometry.ArenaRadius`, which
  `P1Geometry.ArenaRadius` names) dies at once: `TeaZone.Run` asks the world for the boundary, with NoirMech's reason
  (`WentPastTheRim`) in every phase; upstream's own TEA tests read the environment's action alone.
- The zone's duty data is upstream's (`TeaReplayData`): the entrance barrier (EObj 2000182 at (0, 15)) as the zone
  loads; the arena's slots in one snapshot as the zone loads and again as each later run starts; and 17 invisible 9020
  helpers at every run's start (`ScenarioSession.Start`), torn down with the run, beside P1's own. Every run also sets
  the arena's eight objects and its seven slots one by one (`TeaConstants.ArenaStates`) as it starts. Two waymark
  presets: NoirMech's "EU" first, so it is the default and kept setups don't move, then upstream's "PF Trines", the
  same layout within about a yalm but for 3: EU's 3 stands by the north-west rim, (-6.7, -15.4), where Fate Calibration
  beta's light beacon stands, as LPDU's updated marker set has it (Dec 2026), and PF Trines' south of the middle.
- P1 plays Fair Skies (`TeaConstants.Weather.FairSkies`, 2), the fight's weather until J Kick: a phase that sets none
  keeps the stay's last run's, so a stay that played Wormhole (Beyond Time) would have kept that into P1, since a
  start in the same zone starts in place. The phase's BGM is 706; the fight changes to 723 with J Kick, which ends
  the run here, so that isn't played.
- Limit Cut's clock starts 8 s before the first Hawk Blaster, 2.8 s before the Living Liquid falls, and it ends after
  J Kick; a start at Limit Cut, or the standalone scenario, has the party in the middle and no boss up. Brute Justice
  and Cruise Chaser turning targetable isn't played. Party-only: no solo, no multiplayer.
  - The numbers show from 5.95, the first two together and each later one 0.045 s on.
  - Hawk Blasters (r 10, centred 14 y out, no omen, from 3 invisible 9020 helpers in a `SpawnedHelperPool`) go off in
    pairs on opposite spots at 8.0, 10.2, 12.4, 14.6 and 19.0, 21.2, 23.45, 25.6, each pair 45 degrees clockwise of
    the last and the fifth on the first's spots, and in the middle at 16.8 and 27.8.
  - Cruise Chaser, hidden until he first lands and shown by a warp-in at every landing, cleaves the odd numbers (Alpha
    Sword at 15.4, 20.05, 24.7, 29.35) and charges the even ones (Super Blassty Charge at 16.9, 21.55, 26.2, 30.85).
    He lands behind the odd number, by the reverse of that player's facing, 1.17 s before the cleave, and turns to
    that player again 0.1 s before it, so a number can't step out of its own cleave; he charges from the same spot,
    turned to the even number 0.1 s before, and stays there. The turn 0.1 s ahead is for his model, which shows a turn
    a flush late; he is turned once more as each hit goes off, so a number that crosses his centre inside that 0.1 s
    is still hit. A dead number's hit goes to a random living player. Dead means fallen: a blast's death shows 1 s
    after it (`P1Duration.HawkBlasterDamageDelay`), so a number a blast killed inside the second before he lands or
    aims still draws its own hit.
  - He lands 2 y behind (UNVERIFIED: the logs place him against a running player only as the logging client shows
    that player, a yalm or two behind the server's, which leaves 2 to 4 y).
  - J Kick at 34.05 hurts nobody. Brute Justice casts it himself in the fight, landing at (-6, 0); he isn't drawn
    here, so an unseen helper under his name casts it from there.
- Rolls: the numbers (a permutation of the party) and the first pair's axis, one of four. The settings pin the
  axis and the player's number. TEA has no automarkers: the user removed Limit Cut's (the setting, the State's field
  and the strat's signs), and a setup kept with the old setting still loads, its value skipped.
- A number for another seat needs a host's session, which the scenario doesn't support: a local run shows only
  "Your number". The per-seat rows, `HasPerPlayerSettings` and the one-seat-per-number conflict are there for that
  day and are reached only by tests (`PerRole.ForceSeats`).
- A Hawk Blaster kills. A hit from Cruise Chaser leaves Magic Vulnerability Up (1138, 9.96 s) and Physical
  Vulnerability Up (695, 16.96 s), and a second hit on a carrier of the physical one kills, so each cleave and charge
  may catch only its own number. Both go from everyone as Limit Cut ends, at 32.85, 2.0 s after the last charge. Each
  death's reason states the fight's rule.
- Both of his hits knock back straight away from him, the cleave 5 y at 10 y/s and the charge 20 y at 40 y/s (the
  Knockback sheet's rows 2 and 3), the whole distance: a throw that ends past the rim kills there. The charge throws
  only whoever does not face him as it goes off: one with his centre within 45 degrees of its own facing is not
  thrown, whatever it holds (the engine's `On(NotFacingCaster, …)` round the charge's push; UNVERIFIED where the edge lies,
  between about 43 and 45 degrees). The cleave pushes its odd number whichever way it faces. From the strat's spots a
  charge throws an even number that faces away from him out of the arena, so an even number faces him or holds the
  charge off; one that walked straight onto its spot already faces him. Bots are taken to be immune and hold their
  spots, a headless run's debug-driven player among them. A human is thrown unless it faces him (the charge alone),
  its own Arm's Length or Surecast was pressed in the 6 s before, or a warrior's Inner Release, whose Inner Strength
  holds 15 s: `TeaPresses` hears the press through `IUserActions.Acted`, with "Resolve your own actions" on or off, and
  times it on the run's clock, so the rule holds the same either way: upstream's `JobActions` shows Arm's Length's and
  Surecast's statuses (1209, 160) with the module on or off, but Inner Strength (2663) only with it on, and the rule
  never reads them (the push keeps `ignoresKbi`). It doesn't ask the job: only a warrior's client can report Inner
  Release. Since the merge, upstream's `283e864` reports a press as the id its button is adjusted to, so Inner Release
  comes as 7389 alone: the arm for 38, the Berserk a button may have been placed as, does nothing now, and is left to
  drop with the next change to P1's presses.
- In godmode a player past the rim isn't killed, and the engine's boundary reports it again on every tick it stays
  there (upstream's behaviour, left as it is).
- One scenario instance plays every run of a session. `Run` clears what the last run left on it and replaces the
  press listener, which a scenario can't dispose of as its run ends (`TeaP1LimitCutSecondRunTests`).
- One strat, EU `[LPDU] Light PF` (`TeaP1LimitCutLpduAi`). Numbers 1, 2, 5, 6 take the first pair's blaster in the
  west-to-north-east half and 3, 4, 7, 8 the opposite one, and each group follows the blasts round clockwise, its
  spot k 45k degrees on from its first. On a spot at bearing b the pair hit next stands 14 y out, the odd at b - 2
  turned clockwise along the rim and the even at b - 30, and the group's other pair waits 19.3 y out at b - 4 and
  b - 7 (a charge aimed at an even 1.5 y outward of its spot reaches b - 8 now and then). #1 and #2 are hit on their
  group's spot 2, #5 and #6 on its spot 5, #3 and #4 on their group's spot 3 and #7 and #8 on its spot 6. A cleaved
  odd walks on at once, onto the outer lane.
  - He lands 14.23 into the run for #1, 1.8 s after the blast that frees its spot, so #1 and #2 sprint that walk
    (12.5, arriving about 13.8); every other number has a round or more. Nothing tells a human number 1 so: no run
    talks the player through the fight, and a run with nobody dead prints nothing in chat but the session's start
    line, as `TeaP1LimitCutChatTests` holds with bots alone and with a human number 1 from the first frame. #2, not
    charged until 16.9, needs no sprint.
- The strat turns its odd bots along the rim, but nothing turns a human or puts it exactly on a spot, and both of
  Cruise Chaser's hits pass close to the group's other pair, waiting at the rim:
  - Landing 2 y behind, an odd number's cleave reaches its group's waiting odd bot from about 30 degrees outward of
    the rim, and #5's reaches #4, crossing ahead of it, from about 20 degrees inward (the other odds have 35 or
    more). A step sideways after he lands turns the cleave the same way, 0.75 y for 20 degrees. The waiting odd's
    b - 4 sets the outward limit.
  - A human that stops facing the way it walked in, along the chord from its last spot, faces 22.5 degrees
    outward: on its spot exactly, its cleave still clears the waiting odd bot, by about 0.95 y.
  - A #1 still walking in as he lands has him land behind its walk, short of its spot, and its cleave follows the
    chord from further back: sprinting half a second late it still clears the waiting odd bot, by 0.44 y; walking
    a quarter second late or more it doesn't always (below).
  - A bot caught carries the vulnerability and dies at its own cleave, or at once if it had been hit already.
  - An even number's room is a wedge round its spot, and the other group sets its near and inner edges. He lands
    at about b - 10 on the lane and turns to the even for the charge, so an even within about a yalm of where he
    lands, or inside the lane near it, turns the charge across the arena into the other group (group A, leaving
    its spot 4, for #4's). On the lane it is clear from about 11 degrees behind the spot's bearing; on its spot's
    own bearing from 11 y out to about 15.5, where the charge reaches the group's waiting even bot; at b - 20 it is
    clear from about 12.25 y out. Landing further behind closes the wedge from the odd's side (at 4.5 y, b - 22 on
    the lane is caught in most runs). The human suite holds the lane at b - 20, where the guides draw the even, and
    12.5 and 15.5 y out on the spot's bearing, where its charge clears the waiting even bot by 0.3 y; the other
    edges come from replaying the strat's geometry, not from a test.
- UNVERIFIED in `TeaP1Constants`: the 2 y landing, that an anti-knockback holds from the press and that Inner
  Strength holds his throws off, the 1 s after which each hit's damage shows and the 0.6 s a blast keeps its helper
  (the engine's placeholders). In `TeaP1Actions`: where the charge's facing edge lies. In the State and the scenario:
  how often each axis comes up, that he turns to his number again before the cleave, and that a dead number's hit
  goes to anyone living.
- No source fixes these strat values, so they are UNVERIFIED picks: the run-out from the middle 12 degrees behind
  the first spot for the odds and 16 for the waiting even, the 1 y ring everyone waits on in the middle and the
  2.5 y one for J Kick, when each odd turns along the rim (13.95, 18.6, 23.25, 27.9) and every move's time. The
  turns are literals 0.28 s before he lands: `P1Duration.CruiseChaserLandsBeforeAlphaSword` can't pass about 1.4 s
  without moving the turns and #1's walk (`EachOddFacesClockwiseAlongTheRimAsCruiseChaserLandsBehindIt` fails).
- Change bot movement only with `TeaP1LimitCutLpduHumanTests` and `TeaP1LimitCutLpduMarginTests` green.
  - The human suite plays every number as a human from the first frame, walking or sprinting (#1 and #2 sprint the
    walk onto their hit spot at either pace), reacting 0, 0.25 or 0.5 s late, pressing its anti-knockback or not,
    over every seat. On the spot it is hit on, an odd number faces along the rim, 10 degrees inward or outward of
    it, or the way it walked in, and an even number stands on its spot, 1.5 y outward or inward of it, or on the
    lane at b - 20; one that does not press faces the way it walked in, which faces him from its spot, from inside
    it and from the lane but not from outward of it, or turns to face the rim. Nobody may die, but in these cases,
    each its own test:
    - an even number that neither faces him nor presses: thrown out of the arena, it dies past the rim, and nobody
      else may, nor may its charge catch anyone else, whom a later hit of his would kill after the run has ended;
    - a #1 or a #2 that walks the leg onto its hit spot (`ANumberOneOrTwoThatWalksOntoItsHitSpot...`): #2 loses
      nobody at any reaction time, nor does a #1 that sets off the moment the blast goes off; a walking #1 a quarter
      second late is short of its spot as he lands, and its cleave catches its group's waiting odd bot in 12 of the
      40 runs on the usual rolls, half a second late in all 40, and the case loses exactly those, and only bots to a
      second hit of his.
    Both counts hang on where he lands against a number still walking (the 2 y, and that he takes its facing),
    neither of which is measured: the test holds them exactly, so a change to either fails it until they are counted
    again.
  - The margin suite measures the bots' clearance from every blast, cleave and charge on every axis, with him
    landing 1.5, 2, 3 and 4.5 y behind and the odd number turned 5 degrees either way. Its `Usual` rows hold at
    `P1Geometry.CruiseChaserLandsBehind` and were measured at 2 y: retune them with it. A middle blast is held apart
    for #6, which walks out from its spot 5 to the outer lane through the inner lane's inside as the second one goes
    off (3.94 y outside it on its line, against 4.0 for a bot on the lane). At that distance it also
    turns the odd 15 degrees either way, held only to catching nobody. A turned case fails unless he cleaves
    along the turn it gave the odd, so one the strat's own turn overrode can't pass as measured.
  - The rule tests play no strat (`TeaP1LimitCutStage` puts every seat where the fight asks) and pin the landing
    at 3 y, whatever the constant says.
- The gate has no `-Phase` for TEA P1; its human suite is the `tea-p1-human` bucket. Off the menu, it has no sunny day
  of its own: Living Liquid's plays it after the fall.
- In-game checks owed: he lands 2 y behind each odd number; an even number that faces him stays put under the
  charge, and one turned away is thrown; both vulnerabilities leave the party list about a second before J Kick.
