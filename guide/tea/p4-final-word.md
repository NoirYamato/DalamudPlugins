# TEA P4: the Final Word

The part `FinalWord`, from 2 s before he turns targetable to 2 s before Fate Projection alpha, on its own clock t = P +
2 (`TheFinalWordIntoOpticalSight`):
- 2.0 he turns targetable, joins the enemy list and takes the main tank; 12.1 The Final Word (4 s bar); 16.9 its four
  statuses land, for 10.0 s (the light beacon's Contact Regulation 2153 and its three followers' Contact Prohibition
  2152, the dark beacon's Escape Detection 2155 and its three's Escape Prohibition 2154; UNVERIFIED that the client
  shows a timer); 19.29 the first order's bar, resolved 23.27; 26.85 the
  march ordained; 30.46 the second order's bar, resolved 34.42; 41.6 Optical Sight 1's markers and bar together, its
  Reprobation 46.7; 47.77 Optical Sight 2's, 52.87; 58.02 his ability on his own spot ahead of a Fate Projection
  (18581; the next Fate Projection comes about 2.58 or 2.82 s later, most often the later, here 2.82, UNVERIFIED what
  picks one); 58.84 the part ends when alpha
  isn't played.
- The march (`TeaP4March`): at the Ordain each member's Final Word status gives way to its shown Ordained one (the
  light beacon's 3056 and its followers' 3055, the dark beacon's 3058 and its followers' 3057), a follower's shown as
  from its beacon; a follower's locks it, stands still 1.0 s (`MarchStandstill`) and is pushed 20 y over 4.0 s at one
  speed (`MarchLength`, UNVERIFIED within a yalm: followers were drawn marching 18.75 to 19.93 y; `MarchPush`), a light
  one toward where its beacon stands as the push starts and a dark one away from it, the statuses running out as it
  ends. A follower on its beacon goes backward along its own facing (UNVERIFIED for the game). A bot walks it
  (`ForcedMove.March`: a move with the walk flag, facing its way at the march's 5 y/s, stopping where it falls; sent
  unflagged the model was seen to slide), as the fight's players are seen to; the real statuses lock control and their
  followers' clients walk them about 5 y/s. The human's client does not walk its own under the shown status alone (the
  user saw it slide on the fallback push), so at the Ordain an unseen mark (`SpawnMark`, a helper) is spawned for the
  human and at the push it is placed the march's length plus both hitboxes ahead and the human sent a forced approach
  to it (`SimPlayer.ForceFollow`), released and the mark taken away as the push ends; one that has not moved a yalm
  0.5 s into the push is pushed the march's length in the time left (UNVERIFIED how the fight walks it). A beacon is never
  pushed or judged. Rules (`TeaP4FinalWord`), none sparing an invulnerable tank (the march is a rule, UNVERIFIED): a
  light follower dies as the push brings its centre within 1.0 y of its beacon's (`TouchedItsLightBeacon`; UNVERIFIED,
  the two hitboxes taken for a touch); a dark follower that stood more than 4.15 y from its beacon as the march was
  ordained is struck 4.72 s after the Ordain, its status off 0.09 s before (`TooFarFromItsDarkBeacon`; UNVERIFIED
  between 4.06 lived and 4.25 died); as a beacon falls, the followers still carrying its colour's statuses die at once,
  the other colour marching on (`ItsBeaconFell`; UNVERIFIED, both beacons were seen to fall together); the rim kills as
  everywhere. Each death is shown with Divine Retribution (18562 light, 18563 dark) at it.
- Ordained Motion and Stillness (`TeaP4Ordained`): only the player's seat is judged, a bot being taken to keep every
  order, as the engine samples it at the end of the frame before the resolve (UNVERIFIED which frame the game reads):
  movement input, an action pressed that frame, a jump (`SimPlayer` reads the client's jump flag; the user's answer 4
  keeps it so, and whether a jump in place shows as moving in game is an in-game check owed, the rule changing only if
  it does not) and a forced move's hold are moving, a cast counts under both
  orders, an auto-attack only against Stillness, and a turn alone is not moving, so it keeps Stillness (the user's
  answer 5 B: one player seen turning 168 degrees in place failed it, two turning 139 and 50 kept it). A broken order
  kills, no invulnerability sparing it (`StoodStillUnderMotion`, `MovedUnderStillness`, cast 18560 / 18561 at the
  player from a helper); a kept one only shows (19039 / 19040). The bots stop attacking 1.5 s before Stillness resolves
  (`BotAttacks.HoldFire`, `guide/bot-rotations.md`), as the player has to.
- Optical Sight (`TeaP4OpticalSight`): a spread marks every living seat (139; the user's answer 3 B, where the pulls
  read otherwise) and each Individual Reprobation (6 y) kills another player in it (`InAnotherSpread`); a stack marks
  the first two living seats of the stack order (62), and each Collective Reprobation (6 y) kills a player in both
  (`InBothStacks`) and everyone in one holding fewer than three (`TooFewInAStack`, UNVERIFIED pick: three lived, and the
  sources call fewer than four lenient), and a stack taken alone sets off Faithlessness, which wipes the party
  (`AStackTakenAlone`). A tank under its invulnerability is spared all but Faithlessness (UNVERIFIED). Whoever a
  Reprobation hits shows Magic Vulnerability Up (1138, 3.96 s). A stack with fewer than two living marks nobody, and a
  dead target's stack does not go (UNVERIFIED).
- Rows: per seat its Final Word (light beacon, light, dark beacon, dark) and its stack marker (Yes, No), which order
  and which Optical Sight come first; tests pin the whole dealing (`FinalWordDeal`) and the marked pair
  (`StackMarked`).
- The strat (`TeaP4PerfectAlexanderLpduAi.FinalWord.cs`), on t: 17.2 the light beacon sprints to the north wall (0,
  -17.9), the dark beacon to (0, 12.9) inside C, all six followers to the knot at C's edge (0, 9.6), unjittered for the
  beacons and the dark followers; under the first Motion everyone steps 4.2 y at 22.97 (west the north group, MT, H2,
  M1 and R2; east the others) and back at 23.67; from 24.25 to 25.5, every 0.25 s, the bot dark followers stand 3.3 y
  from a human dark beacon that has stood still and stands more than 0.3 y and at most 3.5 y off its spot, toward
  where the march ends (0, -10.4), sent again when that moves more than 0.3 y; under the second Motion at 34.12 the
  followers walk 4.2 y south and the beacons to the wait; 34.72 everyone to the wait (0, -7), jitter 1.5; 41.9 and
  48.07 the Optical Sight spots (the spreads jittered 0.15, the stacks 0.3, each group on its stack, M1 north and R1
  south-east the flexers: with both marked in one group a marked flexer trades with the other flexer, else the later
  marked seat does, `TeaP4PerfectAlexanderPlan.StackGroups`, UNVERIFIED as LPDU's rule); 53.07 the uptime layout.
- UNVERIFIED picks, no source fixing them: every spot above (the knot, the beacons', the wait, the spread and stack
  spots), the dark followers' 3.3 y and their looks, the 4.2 y step, every move's time and jitter.
- Tests: `TeaP4FinalWordScenarioTests` (each rule, one mistake at a time, on `TeaP4PerfectAlexanderStage`, whose header
  has the timeline), `TeaP4FinalWordTests`, `TeaP4OrdainedTests` and `TeaP4OpticalSightTests` (the pieces on
  `TimelineRun`, long frames round the orders' resolve and a pause between frames among them),
  `...FinalWordStateTests`, `...StateTests` (the parts and the forks), `...FinalWordLpduAiTests`,
  `...FinalWordLpduMarginTests` (a dark follower 0.7 y inside its reach, Motion's step 2.0 y clear) and
  `...SpawnTests`. The human suite (`TeaP4PerfectAlexanderFinalWordLpduHumanTests`, on
  `TeaP4PerfectAlexanderHuman.FinalWord.cs` and `FakePlayerPresses`, which holds a jump or an auto-attack, or presses
  an action on a sampled frame, for the human, and has `FakePlayerPressesTests` of its own, in `rest`) seats a human
  from the first frame who sees only what a player sees (its party list, his bars, the head markers, the hits, the
  tethers, its own lock) and sets off at the strat's beat and 0 to 0.5 s late, walking at 6 y/s or sprinting walks of
  10 y and more at 7.8, Motion and the spread first by turns. Nobody may die playing the strat
  as any of the four Final Words in any seat, marked beside any partner, nor where it stands where the rules leave room
  (where the march leaves room, half a yalm toward a spread neighbour, a yalm toward the other stack, in no stack or
  the other group's unmarked, a marked R2 3 y toward the other stack, hard-casting through Motion, stepping just as the
  bar ends). Each loss is its own test and says who dies of what and when: each order broken (standing still under
  Motion, walking or hard-casting or auto-attacking under Stillness; a light beacon standing still under the first
  Motion, or a dark beacon walking under the first Stillness, takes its followers with it), a light follower too near
  its beacon, a dark follower too far or south of it (carried past the rim), a light beacon in the middle, a dark
  beacon at the south rim, a spread on a neighbour, a marked main tank on the off tank's spot (five in both stacks) or
  alone (everyone), and a marked human that does not take its trade.
