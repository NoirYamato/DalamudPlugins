# TEA P4: beta

The part `Beta`, on its own clock t = P - 131.8, to 75.0 (`FateCalibrationBetaIntoTheReturn`):
- 2.0 Fate Projection beta, facing south; 8.08 the slots to 0x00800040; 8.12 each living seat's projection on its
  player, tethered and shown, with his model state 4; 8.17 the clones shown on alpha's bearings; 10.13 Fate Calibration
  beta (35 s bar); 11.17 the projections walk to a south huddle (`BetaHuddle`), 15.19 to their roles' spots
  (`BetaRoleSpot`, mirrored east to west with the north clone on 337.5), and from 20.20 the light ones to the light
  beacon's spot and the dark ones straight away from the dark beacon's out to r 19, each stopping at its show; 32.25
  the beacons step 5.5 y in (all measured on the user's pulls); 20.16 the futures between projections, each from the dark one (House Arrest, tether 28, between the
  shorts'; Restraining Order, 29, between the longs'), and each projection's colour for 4 s (2195, 0x84 light, 0x85
  dark, a beacon's as its colour's followers': nothing on a projection marks a beacon but its standing still; read by
  hand off the two betas in the user's logs, where the game sends it in the status-list line (38) alone, which the
  report doesn't parse, 10.0 s into Fate Calibration beta's bar with the futures' tethers, from E0000000, 4.00 s, on all
  eight projections of both pulls); the shown resolves, the dark long's 22.40 (UNVERIFIED:
  22.02 to 22.41 on three pulls), the dark short's 23.25, the light pair's 23.30; 24.37 the shown Shared Sentence; 25.27
  the shown J Jumps, each clone but the north one stood 18.99 y across the middle from its bearing (UNVERIFIED wherever
  the projections stand); 30.77 the shown Optical Sight
  from the north clone; 32.87 the shown Reprobations on the beacons' projections (the stack's shown row, 18595,
  UNVERIFIED: the game data's reading, only the spread's was seen); the projections leave in five groups, each group's
  tethers first: the dark long's 32.87 (UNVERIFIED: 32.36 to 32.88; the report's DIFFERS, the literal kept inside the
  pulls' bounds as recommended, the user's to take), the two pairs' others 33.69, the light Shared Sentence's 34.91, the
  dark nothing's 36.14, the beacons' 42.93; 36.32 the shown Radiant Sacrament from its clone's shown landing; 41.33 the
  clones out, back on their bearings at 45.13 and in at 45.26; 46.25 the slots back and 46.29 his model state 0; 48.22
  he warps out; 50.19 the march ordained (the Final Word's, on beta's beacons) with House Arrest (1123) and Restraining
  Order (1124) on the pairs, tethered from the light member, off the living at 57.21 (UNVERIFIED that the tethers go
  with the statuses); 57.30 the Plaints judged; 58.29 the J Jumps; 62.31 Optical Sight's visual from the north clone;
  64.41 the Reprobations; 69.31 Radiant Sacrament; 73.32 the clones out; 74.31 he warps in, on the off tank; 75.0 the
  end.
- Roles (`TeaP4BetaRole`): the two beacons, the two pairs (light long and dark long, light short and dark short), the
  light Shared Sentence and the dark nothing. The light four march on the light beacon, the dark four on the dark one.
- Rules, each judging where everyone stands at its moment and sparing a tank under its invulnerability, the march's
  excepted (UNVERIFIED for the Plaints, the J Jumps and Radiant Sacrament, TEA's rule for a hit nobody was seen to take
  so):
  - the march's are the Final Word's;
  - the Plaints are `TeaPlaints`': House Arrest kills both beyond 5 y (`HouseArrestPulledApart`; UNVERIFIED: pairs lived
    up to 3.79 y and died from 5.45 y), Restraining Order both within 30 y (`RestrainingOrderHeldTooClose`; UNVERIFIED:
    pairs died at 9.37 y and lived from 32.17 y), the Shared Sentence its 4 y with fewer than three in it (UNVERIFIED,
    as alpha's); a pair member fallen before is judged where it fell (UNVERIFIED for P4: one House Arrest survivor
    4.0 y from where its partner fell died, the report's DIFFERS, kept as the family's rule until a second sighting by
    the user's answer, B-D9 C, 2026-12-05); one Surety a pair, from a helper on its first living member, naming both;
  - each jumper reads the farthest living player as its J Jump goes out (the earlier seat of two; UNVERIFIED when: the
    one double landing seen came down where its player stood 0 to 0.33 s before), is turned to it 0.1 s ahead, leaps
    onto it and stands there at once, where the fight's clones slide onto their landings over about 0.9 to 1.1 s (kept
    so by the user's answer 4, the look an in-game check owed): two landings on one kill it (`TwoJJumpsOnOne`), anyone
    else within a landing's 10 y dies (`CaughtInAJJump`, UNVERIFIED), a single landing kills a carrier of 695, which
    Solidarity leaves (`JJumpOnAVulnerable`, UNVERIFIED), the deaths shown 1.18 s after the landing; every landing is
    decided at once, and each leaves 695 for 4.96 s, only shown (nothing reads it before it runs out);
    a tank its invulnerability spares there is thrown 30 y at 30 y/s straight away from the landing, a human short of
    its own anti-knockback (`TeaParty.Thrown`), the rim deciding (UNVERIFIED; the Stun is not played);
  - the Reprobations are the Final Word's, a spread on every living player or a stack on each beacon;
  - Radiant Sacrament kills everyone more than 8 y from its clone's centre (`OutsideRadiantSacrament`, UNVERIFIED: one
    source's 8, nobody seen between 4.42 and 24.80 y).
- Rows: per seat its role in beta, Optical Sight (Auto, Spread, Stack) and Radiant Sacrament (Auto, West, South, East,
  the side the strat lands it on); tests pin the dealing (`BetaOrderPin`), the north clone (`BetaNorthClone`) and the
  jumper (`BetaRadiantJumper`).
- The strat (`TeaP4PerfectAlexanderLpduAi.Beta.cs`, the toolbox's steps 11 to 17 on the sim's waymarks), on t, gives
  no order from 48.19 to a frame after the push ends: 24.8 each seat to its spot before the march (the light beacon on
  the dot (-6.90, -15.80); the dark beacon (13.80, -0.10) with its three 3.4 to 3.8 y round it, unjittered; the light
  three about 22 y from the dot, jitter 0.3); 47.9 the dark followers hung off a human dark beacon off its spot, the
  light ones off a human light beacon within 2 y of the dot; 55.39 the baiters (dark nothing west, dark long south, out
  to 30.6 y from the light long where it stands, at most r 18.8, dark beacon east); 58.59 the spreads (the middle to a
  healer that baits nothing, H2 first, traded with the light short; jitter 0.15) or the stacks (light (-2.9, -14.9),
  dark (0.2, 0.1)); from 58.59 to 63.39, every 0.25 s, sending from 59.34, a stack's bots onto a human beacon that has
  stood still 0.5 s more than 1 y off its stack and 12 y or more from the other, again when it moves more than 1 y, and
  home once it is back within 1 y of its stack spot, sprinting from 20 y; 64.61 the Radiant point, a yalm in from where
  the jumper landed (at most r 16.5, jitter 1.5, sprinting from 20 y); 69.81 the uptime layout. The dark long stands
  3.80 y from the dark beacon, 0.35 y inside the march's 4.15 y reach (the dark short and the dark nothing 0.75 y): the
  spot is LPDU's, kept by the user's answer (B-D10 A, 2026-12-05) rather than moved in, so a human dark long that
  drifts more than 0.35 y outward is struck.
- UNVERIFIED picks: every spot and bait above, the trade for the middle, the follows' and looks' distances and times,
  and every move's time and jitter.
- Tests: `TeaP4PerfectAlexanderBetaTests` (each rule on the stage, one mistake at a time), `...BetaStateTests`,
  `...BetaLpduAiTests`, `...BetaLpduMarginTests`, the pieces' (`TeaP4ProjectionsTests`' beta and clones cases,
  `TeaPlaintsTests`), `...HelperBudgetTests`, `...SecondRunTests` and `...ChatTests`. The human suite
  (`TeaP4PerfectAlexanderBetaLpduHumanTests`, on `TeaP4PerfectAlexanderHuman.Beta.cs`) seats a human from the first
  frame of a start at Beta that reads only what a player sees (the tethers, the shown rows, its own futures, his warp
  out, the landings, the Reprobations and Radiant Sacrament going out) and sets off at the strat's beats and up to
  0.5 s later, walking or sprinting, and sprinting a Radiant walk of 20 y whatever its pace; its roles are the toolbox's
  deal unless a case names another. Nobody may die: every role at either pace; both sides of the middle's trade, and the
  healer the middle names taking it; where the rules leave room (a beacon a yalm off its spot, the dark beacon at the
  east wall before the march or staying on waymark 2 for the jumps, a light follower a yalm off, the dark nothing 0.6 y,
  the dark long 0.3 y (0.5 y on 135), the dark short 0.3 y, a baiter a yalm in or 2 y along its wall, the dark long
  baiting after the Plaints or never, the dark short or the light Shared Sentence in the other colour's stack, a beacon
  standing still for its stack, leaving for it up to 1.5 s late or stepping 4 y off and back, the light beacon up to 2 y
  south of the dot, the dark beacon a quarter second late to Radiant Sacrament); every Radiant walk however far; every
  seat from the start into beta. Each loss is its own test and says who dies of what: a follower or a beacon off its
  spot (pushed past the rim, marched into its beacon, struck, or House Arrest pulled apart, two J Jumps then left on a
  baiter), a dark nothing walking into the middle instead of baiting, a pair member leaving as the march ends, the
  middle's healer on its own spread spot, a light beacon in the dark stack, the light Shared Sentence on the light
  stack's spot in a spread, and the Radiant walk to the wrong side, never or half a second late.
