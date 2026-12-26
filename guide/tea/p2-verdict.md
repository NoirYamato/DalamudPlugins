# TEA P2: the Verdict part

## Rules
- The Verdict part, on its own clock (t = K - 76.4), from 2.3 s before Verdict's bar to 2 s before Photon 2's; a run
  from Missile Command goes on into it at its own 22.9. Its rules, rolls and settings are tested on the stage, whose
  header has its timeline, and its strat's spots and margins on every roll. Each time below is the fight's:
  - 0.0 a later start here puts what Missile Command left in place (below); 0.9 the grown ice fades, as it does in a run
    from Missile Command;
  - 2.3 Verdict, Brute Justice's 4 s bar, cast at nobody, which holds him to 8.4; 0.8 s after it goes out (7.1) each
    living seat takes its Final Judgment and Penalty III, both with no timer (`TeaP2Nisi.Judge`): each colour on one
    support and one damage dealer, the State's roll; the piece keeps each seat's colour, a seat dead by then taking
    neither status. Penalty III only shows (UNVERIFIED what it does);
  - 4.53 the second water (on its carrier on B, three in it) and lightning (on the main tank, with the first water's
    healer) go off by the Chakrams part's rule, the water to the first seat of the State's order in it and the lightning
    to the other of its two; tornado 2 rises at 5.53 where the water's carrier stood at 5.03 and checks from 9.22 by
    the Chakrams part's tornado rule;
  - 9.42 Limit Cut, Cruise Chaser's 2 s bar at nobody: the placement he has as it begins (facing his tank) is kept for
    the shield, and the bar's hold, 10.2 s from its release (UNVERIFIED that the hold is the bar's own), keeps his spot
    and facing on into Whirlwind's bar and its hold, to 28.64, whatever his tank does; Invincibility (775) 0.62 s after
    it goes out, with his animation slot 1 (`P2AnimationState.LimitCutSlot`), the Plasma Shield 3.2 s after it (14.62);
  - 9.44 Flarethrower, Brute Justice's 3.9 s bar at nobody: as it ends (13.04) he picks the closest living player, and
    0.36 s after it goes out (13.70) fires the cone toward where that player stands then (below); he is held to 15.8;
  - 19.66 the shield is judged, at the moment the fight's invincibility ended as it broke (below);
  - 21.54 Whirlwind, Cruise Chaser's raidwide, harmless, unless the shield stood: then everyone dies as its bar ends
    (25.24), no invulnerability sparing them; his slot 1 goes off 0.8 s after it goes out (26.34);
  - 34.26 the third water (on its carrier just west of B, four in it) and lightning (on the first water's healer, with
    the off tank) go off; neither debuff they move on goes off again before Gavel's clearing; tornado 3 rises at 35.26
    and checks from 38.95 until it leaves with the gaol;
  - 46.69 Propeller Wind, Cruise Chaser's 6 s bar from where he stands, cast at nobody (held to 55.79): as it ends
    (52.39) everyone he sees dies (below), and 3.1 s after it goes off (55.79) the gaol and tornado 3 fade;
  - 49.81 Gavel, Brute Justice's 5 s bar, a raidwide that hurts nobody: as it ends (54.51) the Final Judgments are read
    (below), and 2.05 s after it goes out (56.86) the clearing, whatever was read;
  - 60.1 (K 136.5) the Super Jump part begins, or in a run pinned to end with the part the timeline ends (`EndsHere`).
- `TeaP2PlasmaShield`: 3.2 s after Limit Cut goes out the shield (BNpc 11343, named 8658) stands 4.25 y ahead of Cruise
  Chaser's centre along his Limit Cut facing and 0.3 y to its right, turned as he was, targetable, listed and carrying
  Directional Invincibility (1125). It is spawned as a part of Cruise Chaser (`EnemySpawnConfig.PartOf`, his entity id,
  slot 0), as the fight's is, and the client then places it itself every frame from his BNpcParts row (42, times his
  scale, 0.85): 4.25 y ahead of him and 0.3 to the side on the floor, turned as he is, its name plate 5.6 y up, its model
  hung on his and its hitbox 2.55 y. Spawned as an enemy of its own (up to 0.5.3.2) it lay on the floor, name and all,
  with a 5 y hitbox. So never raise its position: the fight's own is on the floor too, and the client writes over it. His
  own model shows the raised shield, lit by model state 4 and animation slot 0 on him (`P2ModelState`,
  `P2AnimationState.ShieldSlot`; UNVERIFIED which of the two lights it) as it stands and put out as his Invincibility
  ends. No damage is played, so it is judged at 19.66: with three or more living players in
  front of it (within 45 degrees of its facing, seen from its own centre, and half a yalm or more from it: one on its
  centre faces no side of it) it breaks (`Defeat`) and he loses his Invincibility; with fewer it stands, he loses his
  Invincibility and gains Damage Up (290), as the fight leaves him once an unbroken shield's time is up, and Whirlwind
  kills everyone. Nothing is said either way. In the fight his Invincibility ends where the party breaks the shield, or
  with Damage Up at Limit Cut's cast + 11.05 s (K 96.8, the part's 20.47) where it never breaks; the sim judges at K
  96.06, where one party broke it (plan D 8.4 item 1 A, a default), 0.8 s before that deadline, and the deadline is the
  user's to take. UNVERIFIED: the count of three, which stands in for the party's damage, what Whirlwind does with the
  shield standing, and the front's 45 degrees (between 34.7 and 52.6).
- Flarethrower, through `TeaBossCone` (`BruteJusticesCone` on the piece): the pick is the closest living player as the
  bar ends, his target or not, or the closest living one if it has died by the cone; he is turned to it 0.1 s ahead for
  his model. The cone (18502) is the sheet's 100 y from his own spot with no hitbox added, 45 degrees either side
  (UNVERIFIED: between 44.5 and 53.4), hurts nobody and leaves Fire Resistance Down II (2098, 5.96 s) on whom it covers;
  its own hold, 2.1 s (UNVERIFIED, his other bars'), replaces what the bar left. Every tornado still checking whose 4 y
  hitbox it reaches is burnt: it checks no more and leaves 1.24 s after the cone (UNVERIFIED that the hitbox is what
  counts, the engine's reading of an NPC). One it does not reach is left standing (`TheTornadoWasNotBurnt`): it checks
  on and floods the arena 25.73 s after its wave (30.26), once, if it still stands unfrozen and the fight still plays
  (`TeaP2Tornado`). With nobody alive no cone goes out.
- Propeller Wind, cast with no effect, so it shows no hit on anyone: as its bar ends every living player Cruise Chaser
  can see from where he stands dies (`TeaP2GelidGaol.SeenByCruiseChaser`, through one `Verdicts`), short of a tank's
  invulnerability, the presses heard just before caught up first. Only the Gelid Gaol hides anyone
  (`TeaP2GelidGaol.HiddenFrom`): everyone while his centre stands within its 2.88 y hitbox of its centre, since every
  sight line from there starts inside it; beyond that, whoever stands farther from him than its centre and within
  asin(2.88 / d) of its bearing, d his distance from it; nobody once it has left. 3.1 s after it goes off the gaol
  fades, and every tornado still standing with it (`GelidGaolFadesAfterTheWind`): the client drops both on one tick 3.3
  to 3.8 s after the wind, once half a second's fade is over. The wind's own schedule, so Gavel's reading can't leave
  the gaol standing. In the fight that is about 1.6 s after Gavel goes out, so which of the two takes them can't be
  told. UNVERIFIED: the model of his sight past the gaol and that the wind kills whom he sees (the guides'; the one pull
  seen had its one living player hidden).
- Gavel: as its bar ends, a living player that does not carry the Final Decree Nisi its Final Judgment names kills
  everyone (`TeaP2Nisi.NotHeldAsJudged`, each death as Final Sentence, 18493, through `WipeAllPlayers`, so no
  invulnerability spares it), unless every seat judged that colour has died too: Gavel reads the living. Nothing is cast
  for it (18493 is a single-target row, and cast at nobody would hit its caster). So every colour lost anywhere in the
  fight is paid for here, and nowhere before. Either way, 2.05 s after it goes out, the clearing takes off every Nisi,
  Final Judgment, Penalty III, compressed debuff and Resistance Down (in the fight the first four go in one instant);
  until then the Nisi still pass and clash. From the clearing nothing is carried, so a death sets nothing off. It is scheduled as the bar
  starts, never from the reading: a miss under godmode is reported and the run plays on, and a clearing skipped there
  left the Nisi on to clash in the Super Jump part. UNVERIFIED: that a miss wipes (the guides', never seen).
- The third pass and the line-up are the Nisi's own rule (`guide/tea/p2.md`), nothing added: each of group A holds its own colour
  from the second pass until that copy runs out (26.75 s into the part with the bots' timing, and later for the tanks'
  pairs); in the third pass each of group B takes its Final Judgment's colour from the seat of A that holds it (the Nisi
  on the supports), or each of A gives the colour it holds to the seat of B judged it (on the damage dealers), so that
  every seat of B then holds its own judgment's colour past Gavel; a giver whose copy runs out while its partner still
  touches it takes the colour back with a fresh 36 s. In the line-up each of A takes its judgment's colour from the
  carrier of B judged it, and one that touches another carrier first takes that colour and dies with its own at their
  touch.
- Each death's reason states its rule: `TeaP2PlasmaShield.ThePlasmaShieldStood`, the piece's `TheTornadoWasNotBurnt`,
  `TeaP2GelidGaol.SeenByCruiseChaser` and `TeaP2Nisi.NotHeldAsJudged`, besides the Nisi's, the compressed debuffs' and
  the tornadoes' (the Chakrams part's).
- The Verdict part's rolls, from a fork of their own (`"tea-p2-verdict"`), each drawn whether forced or not, in the
  fight's order: whom the second water moves to (an order of every seat), the Final Judgments (the four colours shuffled
  onto the supports in seat order and again onto the damage dealers, so each colour falls on one of each), and whom the
  third water moves to (UNVERIFIED: each roll's odds; which support shares a colour with which damage dealer looks
  random). Settings: per seat Your Verdict (Auto or a colour), which gives the seat that colour, traded with whoever of
  its group had it, `Validate` refusing two seats of one group asking for one colour; the per-seat rows are for a host's
  session, as the other parts' are. Tests pin the three through the internal `VerdictColours`, `SecondWaterMovesTo` and
  `ThirdWaterMovesTo`.
- A later start at Verdict (the strat's `Run`, through the pieces' public methods; the spots are in the part's moves,
  below) stands both bosses, the gaol on D and the grown ice on the ice drop to fade 0.9 s in, gives group A its own
  colours back with the seconds the bots' second pass leaves them, lands the second water on its carrier and the
  lightning on the main tank with 4.47 s and each Resistance Down on its last carrier with 6.425 s, as the fight's
  constants leave them, and stands every seat where Missile Command leaves it; at 0.5 each boss takes its tank
  (`TakeTargets`).
- What stands at K 136.5 (60.1), which a start at Super Jump puts in place: nothing carried, no gaol and no tornado, the
  planner idle since its stand-down at 57.05, both bosses free and on their tanks, Brute Justice where the main tank's
  walk beside the line-up left him, Cruise Chaser west of the off tank, and every seat on the line-up, each carrier on
  its colour's place and its partner half a yalm north or south of it. A run that plays Super Jump goes on from there at
  the part's 0.5; one that does not ends at 60.1 and reports a second later.

## What the logs settle
- For the Verdict part the fight settles every time of its timeline (the shield's breaking, Whirlwind, the third stacks,
  Propeller Wind and Gavel each seen once), Brute Justice's hold after Verdict and Cruise Chaser's after Propeller Wind,
  the closest player as Flarethrower's pick whether his target or not, a tornado the cone missed flooding the arena
  25.73 s after its wave, an unbroken shield's Invincibility ending at Limit Cut's cast + 11.05 s with Damage Up (290),
  the Final Judgments 0.8 s after Verdict, one colour on one support and one damage dealer, shown with Penalty III and
  no timer, the second and third stacks' carriers, counts and moves, Limit Cut's facing on his tank, the invincibility
  0.62 s after it and the shield 3.2 s after it on his centre + 4.25 y ahead + 0.3 y right, only the shield's front
  taking damage, seen from its centre, the cone 0.36 s after its bar along the pick, Fire Resistance Down II's 5.96 s,
  the tornado's 4 y hitbox and its leaving 1.24 s after the cone, the gaol's 2.88 y hitbox, Propeller Wind hitting
  nobody hidden, the gaol and tornado 3 gone 3.6 s after it, Gavel's clearing 2.05 s after Gavel, that Gavel reads the
  living and that no cone goes out with nobody alive. UNVERIFIED, besides those above: Brute Justice's hold after
  Flarethrower's and Gavel's bars (2.1 s, his other bars').

## Moves
- The Verdict part's moves (`TeaP2BjccLpduAi.Verdict.cs`, on its own clock t = K - 76.4), LPDU's split strat board's
  steps 12 to 18, every move through the planner under the part's own rules ("P2 Verdict"), a run from an earlier part
  keeping its planner (`GoesOnUnder`):
  - A later start here (its `Run`) stands Brute Justice 7.9 y short of the main tank's ice drop (by the axis, as Missile
    Command's bots leave him) or on his rest with the off tank's ice, Cruise Chaser on (0.5, 10.5), the gaol on D and
    the grown ice on the drop to fade 0.9 s in, group A's own colours back with the seconds the second pass leaves them
    (26.75 for the healers' pairs, the main tank's 29.95 or 28.2 and the off tank's 29.3 or 29.55 by the ice tank), the
    second water on its carrier and the lightning on the main tank (4.47 s) and each Resistance Down on its last carrier
    (6.425 s), as the fight's constants leave them, and every seat on the second stacks' spots as Missile Command leaves
    them: the main tank on its spot at the wall by the ice, the first water's healer beside it and the melee off where
    the ice landed.
  - 0.1 (0.95 with the off tank's ice, once its puddle has faded) the off tank drags Cruise Chaser 7.5 y past the
    board's (-8.39, 7.26), so that he rests there, and once he rests turns him from 5.8 y on his 54; 4.6 the melee 5.11
    and 8.30 y from Brute Justice on 240.3 and 233.0, in a batch of their own, then the healers to the line (H2 (-0.49,
    -1.90), H1 (-0.56, 1.62)) and R1 and R2 to their waits (4.09, 5.92) and (5.85, 2.40); 5.55 the second water's
    carrier, once its tornado has risen under it, first out of that tornado toward its spot and only then on, since the
    bots' steering pushes a bot inside an obstacle off the planned line; 5.6 the main tank baits Flarethrower 3 y from
    Brute Justice's centre toward the tornado, or, where he stands within 12 y of it, first drags him to 12 y from it
    past its own 0.15 y jitter, so that its bait keeps 9 y from the tornado (the farther of the tornado + 20.05 y and
    him + 9.2 y, inside r 18.5), and baits once he rests, the melee re-sent off where he will rest; 9.5 the off tank on
    the shield's line, 0.6 y in front of its centre (4.85 y ahead of Cruise Chaser along his Limit Cut facing and 0.3 y
    to its right), as the board has it, exact, since the shield counts nobody within 0.5 y of its centre; 9.5 to 12.6,
    beside a human main tank baiting farther out, the melee 1.5 y past it, M2 3.19 y beyond M1; 13.8 the main tank onto
    the line (-0.56, -5.57).
  - From 19.9, once the shield is down, every 0.25 s to 26.0, each damage dealer takes its Final Judgment's colour in
    the line from the support that holds it, or gives its own to the support judged it, by the lane 2.5 y off the
    support at its z, west for a melee and east for a ranged, then onto it; each pair splits to its third stack as it
    shares the colour: the lightning's healer (-11.77, 6.69) and the off tank (-11.77, 11.06), the third water's carrier
    (11.70, -9.16) with M1 (7.33, -13.18), M2 (6.06, -7.89) and the trio's third (12.89, -4.58), the second water's
    carrier alone on marker 4 (7.26, 7.12), the main tank on (-3.10, -11.84); 26.1 whoever is left. A melee that carries
    the second water (a human that took it out of the first) stays on marker 4, its spot in the third water going to the
    trio's other seat; a seat whose pair has shared its colour is not sent to take its judgment again, given a spot or
    not; and a bot whose third-stack spot lies within a tornado's reach that was left standing (one the cone missed,
    which floods the arena before the third stacks) holds where it stands.
  - 34.35 the line-up: each carrier onto its colour's place (blue -9.5, purple -6.4, orange -3.5, green -0.6, on z 0),
    the third water's carrier once its tornado has risen, out of it first; the water's partners 7.5 y north of their
    places; the main tank 0.97 y east and 1.83 y south of its colour's place, so that Brute Justice rests beside the
    line-up, then onto its place or its carrier; the off tank along the west wall (r 18.8 from 215 through 275 to
    (-17.19, -6.91)), so that Cruise Chaser rests inside the gaol's radius, the lane's last point and the park moved by
    the gaol's offset from D (kept within r 18.8 and r 19), since the gaol stands where the first water's carrier stood
    as tornado 1 rose. From 35.6 to 54.0 each partner joins its carrier once that stands still on its place (a human
    carrier still 0.5 s within 2.5 y of it, where it stands), by the lane 2.5 y north or south of it (from the south the
    main tank, the lightning's healer and the second water's carrier), onto half a yalm short. 46.75, as Propeller
    Wind's bar shows, the off tank leaves him: a carrier sprints onto its place by (x, -2.5), its partner coming in at
    once by its lane to half a yalm short of that place, and a partner sprints to (x, -2.5) for its join. 57.05 the
    planner stands down.
  - The hazards: each tornado from its rise and again from its first check less 0.3 s, and from the go-off where the
    next one will rise under the water's last carrier, sparing that carrier, so that nobody stands inside its obstacle
    as it rises; the grown ice until it fades. The holds: the second stacks' five at 4.53, the off tank at Limit Cut's
    facing, the main tank and the melee at Flarethrower's pick, everyone at the shield's count, all but the main tank at
    the third stacks, and everyone from 1.5 s before Propeller Wind's decision to Gavel's clearing. A human that stands
    on a bot's spot of its set (the line's places, the waits, the melee's spots beside Brute Justice, the third water's
    and the third lightning's) hands that bot its own (`TheSpotsGoToWhoeverStandsOnThem`, the Missile Command part's).
    The conga lines stand planted for the human, as in the fight (`ContactTraffic.Plant`): from 15.0 to 29.6 a support
    bot not yet sent to its third stack, and from 38.4 to 57.05 a bot whose spot lies within 1 y of its colour's place
    on the line-up, never steps aside once at rest there, so a human that walks into the line touches whoever stands
    in it. A bot walking onto a planted seat it passes with, the human standing within 3.5 y of that seat, owes the
    human only the touch and half a yalm, so a human beside the line can't hold a pass off for good.
    No spot of those sets lies within 2 y of a support's spot where a colour is shared, in this part or in Missile
    Command's second pass (2.8 y at the nearest: M2's beside Brute Justice and the left stack's healer spot), so the
    Missile Command part's guard for a human standing where it passed is not needed here. A human's third-pass partner
    is handed to the planner as the Final Judgments show (7.25, since a human may pass before the shield breaks; the
    melee's spots sent again at 9.5 keep it), and a human partner's carrier once that stands still on its place, so the
    watch never steps that seat aside from the human; a bot partner's join names its human carrier itself. Not sooner: a
    pair that met on the way would split again, and a carrier whose own copy runs out before Gavel takes its colour back
    only from a partner still beside it. The human is expected where the strat sends a bot of its role: a damage dealer
    onto its support by the point 2.5 y off it and then on its third stack, a support next on its third stack, in case
    it leaves before its partner has come; on the line-up a carrier by its lane 4 y off the line, a partner from the third water 7.5 y north of its
    place, and every partner by its join's lane, half a yalm short of its carrier's place. A pair whose third pass is
    still to come at 26.1 (the colour still there to pass between them) is left on its way and sent to its third stacks
    once it has passed, looked for every 0.25 s to 29.6, when the last colour that could pass has run out. A partner's
    join waits until its own colour, if it holds another, would run out before it walks in at a bot's 6.5 y/s, and the
    partner waiting on the off tank's place goes to a human off tank that stands still off its place, within 2.5 y of
    it, without its colour. A carrier leaving the tornado that rose under it exits on the tornado's ring at the nearest
    bearing, 15 degrees at a time, whose point no seat it must not meet stands within 2 y of.
- The Verdict part's spots are the board's steps 12 to 18, read at 2.819 y a square, every one within 0.05 y of the
  board but where said here: where the off tank's drag rests Cruise Chaser, (-8.39, 7.26), and its spot on the shield's
  line, 0.6 y in front of the shield's centre, exact since the shield counts nobody within half a yalm of its centre;
  the melee 5.11 and 8.30 y from Brute Justice on 240.3 and 233.0; the line's places, the ranged waits, the third
  stacks' spots and marker 4; the line-up's places, 2.9 to 3.1 y apart on z 0; the main tank's spot beside its place
  (its step 17, which brings Brute Justice beside the line-up); and the park, (-17.19, -6.91). These depart from the
  board, the user's to keep or take back: the main tank's bait 3 y from Brute Justice's centre toward the tornado, where
  step 14 draws it 4.52 y on 85.5 (the closest is the one Flarethrower picks); the line-up's partners half a yalm north
  or south of their carriers' places, where the board draws each pair 1.0 to 1.3 y apart (the measured 1.0 y touch
  passes the colour); the side each partner joins from, its own side of the line as it waits (plan D 8.4 item 6's
  default: from the south the main tank, the lightning's healer and the second water's carrier), where the board's roll
  draws the main tank north of R2 and H1, the third water's carrier, south of R1; and step 13's nudges of the melee
  (0.36 and 0.81 y), which no move plays: the melee hold Missile Command's ends until 4.6. The off tank's run along the
  west wall and the main tank's drag of Brute Justice off tornado 2 are the measured walk rule's and the tornado's
  reach's, which the board does not draw. No source fixes these, so they are UNVERIFIED picks: the drag's 12 y from the
  tornado past the main tank's 0.15 y jitter, the 1.3 y it takes him past where he stood and its r 18.5; the off tank's
  7.5 y past the rest, its turn from 5.8 y on 54 and its looks from 1.6 to 6; the melee 1.5 y past a human main tank
  baiting farther out; the passes' and the joins' 2.5 y lanes, the carriers' 4 y and the water's partners' 7.5 y north;
  the third pass's 3 y follow and its looks every 0.25 s from 19.9 to 26.0, a late one's to 29.6; the joins from 35.6 to
  54.0 and at once from 50.9; the park's r 18.8 by 215 to 275, and the park moved with the gaol off D within r 19; the
  carriers' tornado exits, 0.65 y past the edge and turned 15 degrees at a time; a human carrier joined once still 0.5 s
  within 2.5 y of its place; the tornado hazards' 0.2 y and 0.35 y; the holds' 1.4 s reach back; the jitters; and every
  move's time.

## Tests to keep green
- Change the Verdict part's bot movement only with `TeaP2BjccVerdictLpduAiTests`, `TeaP2BjccVerdictLpduMarginTests` and
  `TeaP2BjccVerdictLpduHumanTests` green.
  - `TeaP2BjccVerdictLpduAiTests` reads a start at Verdict on every axis and ice tank, every seat's spot at each cue on
    thirty rolls, and the bots beside a human: a main tank baiting farther out, a second water's carrier raising its
    tornado off B, an off tank turning Cruise Chaser north or east, a support off its place in the line, a carrier off
    its place in the line-up and a human on a bot's spot of its set. `TeaP2BjccVerdictLpduMarginTests` plays 96 rolls,
    the player's seat by turns, against floors from the spots and their jitters (`MarginSeeds` asks for more runs).
  - `TeaP2BjccVerdictLpduHumanTests` seats a human from a start at Verdict (`TeaP2BjccHuman.Verdict.cs`) who sets off at
    the strat's beats and 0, 0.25 or 0.5 s later from what a player sees (the stacks going off and the tornadoes rising,
    the large puddle fading, Limit Cut's and Flarethrower's bars and the cone, both bosses walking and stopping, the
    shield breaking, its colour on its pair, its carrier on its place, Propeller Wind's bar), walking or sprinting, on
    its spots or a yalm toward a rule's edge, over the spots Missile Command leaves Brute Justice on and both groups by
    turns. Nobody may die in the strat's play, in the other ways the rules allow, or in the mistakes the bots' watch
    repairs; each loss holds who dies of what, a touch made inside a hold among them. A damage dealer walking down the
    line, or a carrier or a partner along the line-up from the east, finds the line planted: no bot in it steps aside
    (`TheLineStandsPlanted`, whatever that walk costs), nor beside a human that plays the strat. A colour an earlier part lost (a
    damage dealer that never passed, passed early or passed onto the wrong support in the Chakrams part, or passed late,
    onto the wrong support or a second into Missile Command) is paid for at Gavel and nowhere before, a lone lightning
    carrier at the lightning's next go-off; each such case plays the earlier part's mistake and this part's spots after
    it, the scripted human walking back onto the spot Missile Command ends on as the part begins.
