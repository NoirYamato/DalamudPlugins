# TEA P2: the Missile Command part

## Rules
- The Missile Command part, on its own clock (t = K - 53.5), from 2 s before Missile Command's bar to 2.3 s before
  Verdict's; a run from the Chakrams part goes on into it at its own 55.5. Its rules, rolls and settings are tested on
  the stage, whose header has its timeline, and its strat's spots and margins on every roll. Each time below is the
  fight's but where it is marked:
  - 0.0 a later start here puts what the first water left in place (below); 2.0 Missile Command, Brute Justice's 3 s
    bar, cast at nobody, which holds him to 8.1 and starts nothing itself: each attack of the part comes at its own
    time; 2.39 the first check of tornado 1, the Chakrams part's (its wave + 4.69), then by the Chakrams part's
    tornado rule until the ice freezes it;
  - 6.16 Earth Missile: the two living players farthest from Brute Justice's centre are read 0.045 s before, as the
    server places a helper under each, and a helper casts the sheet's 5 y circle on the spot each stood on then
    (`P2Duration.EarthMissilesAreReadBeforeTheirCast`); decided as its bar ends, at 8.86, it kills whoever stands in it
    then but a tank under its invulnerability, its damage shown 0.93 s later (UNVERIFIED: 0.63 s after the hit goes
    out); it lands at 9.16, and 0.9 s later a sludge lies on each spot, until 21.76;
  - 8.08 the head markers, the ice (67) on the State's tank and Enumeration (65) on its two damage dealers, those alive,
    with which the two farthest are read again; 8.17 Hidden Minefield on the spots they stood on then
    (`P2Duration.TheMinefieldIsReadBeforeItsCast`, 0.09 s), decided at 10.87 as the missiles are, which lands at 11.17
    and leaves an unseen mine on each circle's centre;
  - 13.2 the Ice Missile from a helper round the living ice tank where it stands then, the sheet's 6 y: its tank takes a
    plain hit and whoever else it catches dies a second later, but a tank under its invulnerability (UNVERIFIED: that a
    second player dies, and the engine's 1 s); and the Enumerations resolve. 14.0 the small ice settles where the Ice
    Missile landed, to 20.95; 15.5 its freeze; 18.0 the ice grows on the same centre, the two standing together until
    the small one fades; 19.45 the grown ice's freeze; it fades at 23.8 in a run that plays the Verdict part and stands
    to the run's end otherwise;
  - 19.7, no event: group B's first-pass copies run out; 20.2 a mine still live goes off as Hidden Mine Shrapnel from a
    helper and kills everyone, once (UNVERIFIED: no mine was seen left); 22.9 (K 76.4), in a run pinned to end with the
    part, the timeline ends (`EndsHere`): nothing decides or walks from then on, and the run reports a second after the
    last sludge's despawn at 23.06. A tornado neither puddle froze is left standing and checks on; in a run that plays
    the Verdict part it floods the arena with Severe Contamination at 23.43 (K 76.93, the Verdict part's 0.53), 25.73 s
    after its wave, and kills everyone (UNVERIFIED for this tornado, never seen left standing: the second one's flood,
    timed so from its own wave), and a run pinned to end with the part ends before it.
- `TeaP2Sludge`: EObj 2004364 on its missile's spot from 0.9 s after it lands until it fades 11.7 s after it appeared,
  despawned 1.3 s on, the bots walking round it 0.2 y wider than its 5 y (UNVERIFIED: about 4 to 6 y on the one stay
  seen). Whoever living stands within 5 y of one carries Sludge (287) and Heavy (1796, its param 40: 40 % slower) from
  its entry, as the fight gives them, both taken off as it leaves, dies or the sludge fades round it; one that stays
  2.0 s dies of it, once a stay, but a tank under its invulnerability (UNVERIFIED, the grace and the kill: the fight
  hurts over time, and the one stay seen, 1.25 s, took no tick). The engine slows a seat it walks, a bot or the
  debug-driven player, by Heavy's param (`MovementSpeed`), and the bots never enter a sludge; whether the client slows
  the human for the sim's Heavy is an in-game check, and the human's slow stays unplayed if it does not.
- `TeaP2Mines` (each a `TeaP2Mine`): laid at the minefield's landing on each circle's centre, drawn as nothing, with no
  obstacle, since the off tank sets them off. Each tick the first living player in seat order whose centre comes within
  5 y of a live mine's (`P2Geometry.MineStep`, the minefield's own circle; UNVERIFIED: between 4.9 and 5.45 y) sets it
  off, once, the presses heard just before caught up first: Hidden Mine from a helper at the mine shows the hit, and
  into one `Verdicts` the stepper dies on a non-tank seat, or as a human tank on a tank's job short of 0.2 of its own
  mitigation counting no invulnerability (`P2Rules.HiddenMineMitigation`, through `TeaParty.ShortOfMitigation`: Rampart,
  Bulwark or Dark Mind alone is enough, an invulnerability alone is not), and everyone else within the sheet's 8 y of
  the mine's centre, not the stepper's, dies; no invulnerability spares anyone (UNVERIFIED: the fight was only seen to
  hit whoever set a mine off, under its cooldowns; the blast's kill on others, a non-tank's death and the 0.2 are
  picks). A mine walked onto before it lies does nothing, and a seat still within 5 y of its own minefield's centre as
  the mine lies sets it off on the first tick.
- `TeaP2Ice` and the freeze. The Ice Missile's landing (`Lands`) sets where the ice landed; the small puddle (EObj
  2004365, 6 y, the bots' obstacle 0.2 y wider) settles there 0.8 s later and fades 6.95 s after it settled; `Grows`
  lays the grown one (EObj 2004366, 10 y, 0.2 y wider for the bots) on the same centre, which fades 5.8 s later only
  when told it leaves; nothing grows where no ice landed. Whoever living stays 2.0 s within the radius standing (6,
  then 10 once grown) of where it landed dies of it, once a stay, but a tank under its invulnerability (UNVERIFIED: the
  radii for a player, the grace and the kill; nobody was seen in either). Two checks freeze the standing tornado: as
  the small puddle has settled (15.5, the Ice Missile + 2.3), if its centre lies within 10 y of where the ice landed
  (`P2Geometry.SmallIceFreezesWithin`, the puddle's 6 and the tornado's 4 y hitbox; UNVERIFIED: the small puddle froze
  tornadoes up to 9.19 y off and none from 10.37 y), and as the grown one has grown (19.45, + 6.27), within 14 y
  (`GrownIceFreezesWithin`; UNVERIFIED past 11.87 y). A freeze stands the Gelid Gaol on the tornado's centre and has it
  `Freeze`, checking no more, and `Leave` 1.0 s later; one still unfrozen after the grown check is left standing
  (`TheTornadoWasNotFrozen`) and floods the arena 25.73 s after its wave, if it still stands and the fight still plays
  (`TeaP2Tornado`). A dead ice tank leaves no ice, so no freeze. `LayTheGrown(at, secondsLeft)` is a later start's.
- `TeaP2GelidGaol`: BNpc 11393 (name 9219) on the frozen tornado's exact centre, seen, untargetable and never on the
  enemy list, once a run (`StandsOn`, `Enemy`); it decides nothing, and stands until it fades after Propeller Wind in
  the Verdict part.
- `TeaP2Enumerations`: `Mark` puts the markers on the living of the State's two damage dealers; `Resolve`, 5.1 s later,
  casts Enumeration from a helper on each living marked player where it stands then (a row with no effect, so a right
  count shows no hit, on upstream's lock for the same row) and takes in everyone within 5 y of it, the marked one among
  them (`P2Geometry.EnumerationRadius`, the sheet's range; UNVERIFIED: between 4.86 and 6.20 y). Into one `Verdicts`:
  anyone in both kills everyone in either (UNVERIFIED: never seen; upstream's TEA kills that player alone), else a
  circle holding other than three kills everyone in it, a tank under its invulnerability too, as upstream's Wormhole
  plays the same row (UNVERIFIED: nobody under one was seen in a circle; four were seen to die of one; and that fewer
  than three die, since of eight circles seen holding one or two by the client's positions only one, a pair, was hit:
  lone marked players never were). A marked player dead by then has no circle.
- The second pass is the Nisi's own rule (`guide/tea/p2.md`): group B carries the first-pass copies to 19.7, and each colour copies
  back to group A at the 1.0 y touch. From 19.7 group B holds none, and a touch with a carrier, its own partner
  included, would hand it a fresh copy too early for the third pass, so each pair parts once it carries one colour. A
  colour left with no holder kills nobody here and is said nowhere: Gavel, in the Verdict part, is where it costs, so a
  run pinned to Missile Command alone shows only that its colour has no holder. A dead carrier of a compressed debuff
  still sets off its Punishing; neither goes off in this part (the next go-off is the Verdict part's, at its 4.53, 27.43
  s into this one). Brute Justice and Cruise Chaser walk after their tanks by `TeaBoss`'s rule, Brute Justice held from
  2.0 to 8.1; Cruise Chaser casts nothing here.
- Each death's reason states its rule: `TeaP2Actions.CaughtInAnEarthMissile`, `CaughtInHiddenMinefield` and
  `CaughtInTheIceMissile`; `TeaP2Sludge.StoodInSludge`; `TeaP2Mines`' `NonTankOnAMine`, `MineWithoutMitigation`,
  `InAMinesBlast` and `AMineWasLeft`; `TeaP2Ice.StoodInTheIce`; `TheTornadoWasNotFrozen`, the piece's; and
  `TeaP2Enumerations`' `AnEnumerationHeldTheWrongCount` and `InBothEnumerations`; besides the tornado's and the
  compressed debuffs'. None names the mine's step distance or the touch.
- Missile Command's rolls, from a fork of their own (`"tea-p2-missile-command"`), each drawn whether forced or not, in
  the fight's order: the ice tank, a coin between the two tank seats, and the Enumeration pair, the four damage dealers
  shuffled with the seats asked for moved to the front and those refused to the back, the first two (UNVERIFIED: each
  roll's odds). Settings: Ice on (Auto, Main tank, Off tank) and per damage dealer's seat Your Enumeration (Auto, Yes,
  No), `Validate` refusing three seats or more asking for one or refusing one; the per-seat rows are for a host's
  session, as the Chakrams part's are. Tests pin both through the internal `IceTank` and `EnumerationPair`.
- A later start at Missile Command (the strat's `Run`, through the pieces' public methods) stands both bosses where the
  first water left them for the axis, Brute Justice on (4.4, -9.3), (-2.6, -9.2), (0, -9.6) or (2.6, -9.2) for
  north-south, north-east / south-west, east-west and south-east / north-west chakrams, turned to the main tank's spot,
  and Cruise Chaser on (-7.3, 6.9), (0.8, 10.0), (0, 10.0) or (-2.7, 9.6), turned to the off tank's. At 0 every seat
  stands where the first water left it, exactly and facing the middle: the main tank on (0, -15.9), the off tank 4 y
  from Cruise Chaser on his 100, the first water's healer 9 y from D on 80, the other healer on 0, R1 on 180 and R2 on
  130 (those of them the first lightning missed), the first lightning's damage dealer on the 18 y circle 5 y from the
  main tank's spot (east for M1 or R2 after north-east / south-west or east-west chakrams, west otherwise) and each
  other melee on its spot off Brute Justice's rest; but a human R1 that had the first lightning, a human from the first
  frame, stands 13.8 y along its walk from there to its bait, facing it (a bot R1 starts at the wall). The tornado rises
  on D as one that rose 1.3 s before, first checking at 2.39; each first-pass copy goes on group B with 19.7 s, the
  second water on the first seat of its order that the first water hit but that water's healer and the lightning on the
  main tank, each with the 27.37 s the fight's constants leave after the go-off 2.3 s before the part, and each
  Resistance Down on its last carrier with 29.325 s.
- What stands at K 76.4 (22.9), which a start at Verdict will put in place: with the bots' drops the tornado frozen at
  15.5 and gone at 16.5, its gaol on its centre; the grown ice on the drop, the small one and the sludge gone; both
  mines gone, the later by about 15.2; group A carrying its own colours back, with about 26.75 s for the healers' pairs,
  29.95 for the main tank's (28.2 after the off tank's ice) and 29.3 for the off tank's (29.55), and group B none; the
  compressed debuffs with 4.47 s and the Resistance Downs with 6.425 s; Brute Justice 7.9 y short of the main tank's
  ice drop, on (-2.76, -9.93), (-2.60, -9.20), (-2.65, -9.36) or (-2.67, -9.47) by the axis, or on his rest after the
  off tank's ice, turned to the main tank, and Cruise Chaser about (0.5, 10.5), turned to the off tank; and every seat
  on its spot for the second water and lightning (the strat's moves, below).

## What the logs settle
- For Missile Command the fight settles every time of its timeline but the mines' 20.2 and the part's end (the bar at
  2.0, Brute Justice's 3.1 s hold after its release, the missiles at 6.16, the markers at 8.08, the minefield at 8.17,
  Enumeration and the Ice Missile at 13.2, the freezes 2.3 and 6.27 s after it and the growth 4.8 s after it), the two
  farthest from Brute Justice's centre read as the server places a helper under each, 0.045 s before Earth Missile's
  cast and 0.09 s before Hidden Minefield's, with the markers, the sludge's 0.9 and 11.7 s and its two statuses with
  Heavy's 40, the ice's 0.8, 6.95 and 5.8 s and its grown puddle a second object on the same centre, the gaol on the
  tornado's centre and the tornado leaving 1.0 s after it, the markers on a tank and on two damage dealers 5.1 s before
  the Enumerations, three in one hitting nobody and four killing all four, and the Ice Missile on its tank alone.
  UNVERIFIED in `TeaP2Constants`, with the bounds the fight leaves, besides the reaches above (the sludge's, the mine's,
  the two freezes' and Enumeration's): the puddles' 6 and 10 y for a player, the sludge's and the ice's 2 s, a mine's
  0.2, the missiles' and the minefield's 0.93 s and the Ice Missile's 1 s, the 25.73 s after its wave at which an
  unfrozen tornado floods (the second tornado's, timed from its own wave), the part's end 2.3 s before Verdict's bar,
  and that the three puddles draw spawned with an id and a placement only (upstream's TEA spawns its voidzones with the
  content director's `EventId` 0x80037586, an `EntityId`, `TargetableStatus` 5, a per-object `Arg2` and `TimelineState`
  4, the arguments to try). In the actions and the pieces: that the missiles' and the minefield's circles reach the
  sheet's 5 y and kill there, that the Ice Missile kills a second player, that a mine's blast kills those near it and a
  non-tank that sets it off, that the sludge and the ice kill, that one in both Enumerations kills everyone in either,
  that fewer than three in one die and that an invulnerability takes nobody through a wrong count, that a mine left goes
  off at 20.2, an unfrozen tornado's flood, that the client slows a player for the sim's Heavy, and every roll's odds.

## Moves
- The Missile Command part's moves (`TeaP2BjccLpduAi.MissileCommand.cs`, on t), LPDU's split strat board's steps 8 to
  12 but where a measured rule moves a spot (below), every move through the planner under the part's own rules ("P2
  Missile Command"), a run from J Kick keeping the Chakrams part's planner (`GoesOnUnder`), and the watch looking at the
  human every 0.1 s to 22.9:
  - 0.1 the off tank and R1 to their baits at the south wall, (-4.5, 16.9) and (3.2, 17.3), the two farthest from Brute
    Justice as the missiles and the minefield are read, by 5.8 (a lightning R1's bot from the north wall, the farthest
    of its batch and planned first, through the middle); the other five to their waits by the stacks, by 7.8: H1 on
    (-5.00, -0.92), H2 on (9.80, -5.85), R2 on (7.12, -1.76), M1 on (3.52, -5.29) and M2 on (-4.09, -5.22), the melee
    in a batch ahead of the healers' and R2's, so that M1 is not planned round H2's walk from the first water, which
    passes its wait, and sent by way of the south wall. The main tank stays on (0, -15.9). Jitter 0.15.
  - 6.2 each baiter a missile was cast under, read off the missiles' spots, to 6.5 y north of it, exact.
  - 8.2 each stack round its marked player, by 11.6 (`TeaP2BjccPlan.TrioOf`: H1, M2 and M1 left, H2, R2 and R1 right,
    M1 and R1 trading when both markers fall on one stack's damage dealers; the marked on the centre, the healer on its
    spot, the flexer on the inner spot when unmarked, and the healer's partner on the partner's spot when the flexer is
    marked, else on the centre as the marked one), jitter 0.15; the ice tank to its drop 8.8 y from the tornado's live
    centre, the main tank on its 22 and the off tank on its 173, exact; the off tank without the ice 6.5 y west of its
    own mine, 1.5 y out of its minefield circle as it is decided and of its mine's 5 y as it lies. The stacks' centres
    are (-3.3, -4.0) and (6.9, -3.8), the healers' and the partners' spots 3.2 y round and the flexers' 2.89 y (left)
    and 2.8 y (right): the healer's on 218 and 42, the flexer's on 86 and 237, the partner's on 150 and 110.
  - From 8.45 to 12.45, every 0.25 s, beside a human marked player: while it stands within 2.5 y of its stack's centre,
    its stack's bots take their spots round where it stands, each moved straight away from where the other stack's
    marked player will stand to 5.4 y from it when nearer (its circle and 0.4 y: the left flexer's inner spot is 7.3 y
    from the right centre, so a human 2 y toward the other stack would otherwise take it into both), sent again when it
    moves over half a yalm; a bot whose own spot lies within 5.5 y of a human marked player of the other stack, once
    that player has taken its spot (moved since the markers and stood still 0.5 s), steps to 5.5 y from it on the line
    through its own spot, unless that is within 2 y of a seat it must not meet, steps out again from its own spot, not
    from where it stepped to, once that player has moved over half a yalm, and goes back to its own spot once that
    player stands 6 y from it. The looks run on 0.75 s into the stacks' hold, which stops step-asides only, so that a
    human R1 half a second late from its mine, still from about 11.3, is read in time.
  - From 13.3, every 0.25 s (the mines and the passes until 19.55): the iced main tank back to (-0.21, -14.87), a yalm
    south of where it held Brute Justice, jitter 0.15; R1 to wait on (11.0, 4.5), 10 y from its mine, while a mine
    lives, and with the main tank's ice M1 on (3.9, -10.3) until the main tank has settled, in one batch with that
    look's passes. The main tank has settled once it has stood still 0.5 s (0.1 y over a look) outside the small ice's
    6 y after the Ice Missile, or from 16.0 at the latest; without the ice, from 13.3.
  - The off tank's bot through the mines, the nearer first as the looks begin, its own first with its ice: for each live
    mine to its hold point 5.5 y from the mine's centre on its line, and in to a yalm inside its 5 y once a look finds
    nobody else within 8.5 y of the mine; regardless once its walk still ahead over the live mines, at 6.5 y/s, would end
    after its deadline less a look, 17.5 while R1 and it do not yet carry one colour and 19.5 once they do; with its own
    ice straight from its drop into its own mine as the Ice Missile lands, setting it off about 13.8, before the small
    ice settles over its hold point; then to (8.0, 11.1), jitter 0.15. With bots alone its own goes off at 13.6 (13.75 to
    13.85 from its drop) and R1's at 14.85 (15.1).
  - The second pass is the Chakrams part's pass rule again, on the live table: a bot damage dealer goes to a spot half
    the touch from its support on its own side, `PassesWith` it, sent again when the support has moved over half a yalm,
    and within 3 y follows it: onto its pair's support, or, where that one can't give or take a colour, of the supports
    no other bot goes to, onto the one that would otherwise go without, the nearest first, and with none such it keeps
    its colour, or goes without one. Supports stand. R1 goes only once both mines have gone off, M1 only once the main
    tank has settled, and a bot heading for the off tank waits while a mine lives. With bots alone M2 and R2 copy at
    about 13.55 to 13.7, M1 at 14.9 to 15.4 (the off tank's ice) or 16.6 to 17.0 (the main tank's), and R1 at 16.1 to
    16.55.
  - Each pair that carries one colour from a copy of this part goes to its spots for the second water and lightning,
    the tanks staying: the first water's healer 4.3 y east of the main tank where it stands, or west where that lies
    within 9 y of B or past r 18 (kept within r 18), taken from the main tank's spot at the wall ((-0.21, -14.87) with
    its ice, (0, -15.9) without) until an iced main tank has settled and sent again when the spot moves over a yalm,
    jitter 0.15; the second water's carrier on B (12.8, -8.6), the other healer on its west slot B + (-2.9, 3.3), R1 on
    its east slot B + (1.6, 3.9) and R2 on whichever of the two its carrier leaves, so that nobody crosses, or, with
    another seat carrying it (a human melee or off tank that stood in the first water), both slots taken, on the right
    stack's partner spot by H2's, 2.6 y from the west slot; M1 on (-0.56, -3.95) and M2 on (-2.11, -2.04), each moved
    straight away from where the ice landed to 10.85 y when nearer, the bots' 10.55 y round the grown ice and the 0.3 y
    jitter (with the main tank's ice M1 by 0.05 y to (-0.51, -3.93) and M2 by 0.47 y to (-1.74, -1.77); with the off
    tank's both stand as drawn), M2 then straight away from a live mine within 9 y of it to 9 y and back once that mine
    has gone off; jitter 0.3. A bot goes only once no seat it must not meet still waits within 2 y of its spot; every
    pair goes by 19.75 at the latest, R1 not while a mine lives, and from 16.5 whoever of the six stands where the ice
    will grow, a bot on its way to its pass aside. A human of the water's group that has stood still a second within 2 y
    of a bot's slot takes it, the bot sent the human's own (`TheSpotsGoToWhoeverStandsOnThem`, which later parts' sets
    of spots use too), but not while it stands within 2 y of where it shared its colour on its pass: the west slot is
    1.2 y from the right stack's healer spot, where R2 passes.
  - Two who must not meet are the Nisi's rule's and two holders of one colour whose seconds left differ by more than a
    second, so that a pair keeps apart once it has passed. The hazards, each a circle read as each walk is planned: the
    tornado at its obstacle's 7.8 y and 0.35 more from the part's start, and again from its first check less 0.3 s while
    unfrozen, so that a bot the Chakrams part left inside its reach is walked out first; each missile and minefield
    circle, 5.2 y, from its cast to its decision and again, sparing nobody, for its last 0.5 s, so that its baiter is out
    by then; each sludge, 5.55 y, from 10.06 to 21.76; each mine at 5.2 y from the minefield's cast and its blast at
    8.5 y from 11.17, until it goes off, sparing the off tank; the Ice Missile, 6.3 y round the ice tank's drop or
    where a human ice tank stands, and each Enumeration, 5.4 y round its marked bot's stack centre or where a human
    marked player stands, from 12.7 to 13.25, sparing that stack's three; the small ice, 6.55 y, from 14.0 sparing the
    ice tank and from 16.0 sparing only the off tank while a mine lives; the grown ice, 10.55 y, from 18.0, handed to
    the planner from 16.5 and sparing the off tank while a mine lives. The holds: the off tank and R1 at the missiles'
    and the minefield's picks, every seat but the tank without the ice at Enumeration, and every seat at 22.9, so that a
    bot that stepped aside is back on its spot for the Verdict part; the planner stands down at 22.9 when Verdict isn't
    played.
  - The human: from the markers on its orders carry `PassesWith` its pass partner until the two carry one colour, and at
    each cue the planner is told its spot and the next (the bait and, a baiter, its step north; its stack spot, wait or
    drop; its wait or partner after Enumeration; its spot for the second water and lightning). The Chakrams part hands it
    its first spot of this part after its last there, so that a lightning R1 leaving the north wall as its lightning goes
    off is guessed heading for its bait.
  - With bots alone nobody steps aside and no spot moves for a mine or a human; the latest deferred departure is R2's
    1.6 s as the pairs leave for the second water and lightning, waiting for H1, the second water's carrier, to cross
    to B.
- Missile Command's baits, the step north, the off tank's wait west of its mine, the five's waits by the stacks, the
  stacks' centres, their spots' radii and their healers' and flexers' bearings, the main tank's spot at the wall after
  its ice, the off tank's spot for the second pass, B and the melee's ends are the board's steps 8 to 12, read at
  2.819 y a square, and the main tank's ice on the board's bearing from the tornado. The board draws M1 and M2 on Brute
  Justice's flanks as he stands in its picture; the bots wait where it draws them, (3.52, -5.29) and (-4.09, -5.22),
  wherever the axis left him. One rule moves a spot of the board's, as the user asked: the grown ice's 10 y (UNVERIFIED
  for a player: nobody was seen in it), which the bots keep 10.55 y from. The melee's ends as drawn lie 10.80 y and
  10.39 y from where the main tank's ice lands, M2's inside that 10.55 y: each is moved straight away from where the
  ice landed to 10.85 y, so that its 0.3 y jitter keeps it outside, M1 by 0.05 y and M2 by 0.47 y, to (-1.74, -1.77),
  0.3 y past the least move that clears the 10.55 y itself, about (-1.98, -1.94). With the off tank's ice both stand as
  drawn. A start at Verdict puts both melee on these ends. These depart from the board with no measured rule behind
  them, the user's to keep or take back: the first water's healer 4.3 y due east of the main tank, where the board draws
  it 4.29 y on 76 from the main tank's spot after its ice (put back, the human suite lost everyone where the side rule
  turned the healer's bot west across a human main tank near the wall); and the water's slots by side, where the board
  draws the other healer east of B and R1 west of it, crossing on their way. No source fixes these, so they are
  UNVERIFIED picks: the ice drops' 8.8 y from the tornado's centre, between its reach and the small puddle's freeze, and
  the off tank's bearing, 173; the partners' spots; R1's wait and M1's wait for an iced main tank; the first water's
  healer's side rule (9 y from B, r 18); M2's 9 y from a live mine; the 5.4 y a stack's bots keep from the other stack's
  marked player as they follow a human; the 2 y from where a human passed within which it takes no bot's slot; the
  off tank's hold points 5.5 y out, its yalm in, its look's 8.5 y and its 17.5 and 19.5; the settled main tank's 0.5 s,
  0.1 y and 16.0; the 2.5 y a human marked player is followed within, and the step out of a circle's 5.5 y, 2 y, 0.5 s
  and 6 y; the 2 y from a seat still waiting by a stack spot; the fallbacks at 19.75 and 16.5; the hazards' margins
  (0.2 y round the circles and a mine, 0.5 round its blast, 0.3 round the Ice Missile, 0.4 round an Enumeration, 0.55
  round the puddles, 0.5 s before a decision and 0.3 s before a tornado's first check); the jitters; and every move's
  time.

## Tests to keep green
- Change the Missile Command part's bot movement only with `TeaP2BjccMissileCommandLpduAiTests`,
  `TeaP2BjccMissileCommandLpduMarginTests`, `TeaP2BjccMissileCommandLpduHumanTests` and `ContactTrafficTests` green, and
  `TeaP2BjccHandoverTests`' rows for the part retaken where a change means to move them.
  - `TeaP2BjccMissileCommandLpduAiTests` reads a start at Missile Command on every axis with every first lightning
    (every seat, both bosses, the tornado, the copies and the debuffs with their seconds) and a human lightning R1 on its
    way, and every seat's spot at each cue on thirty rolls (the six pairs with both ice tanks after north-south chakrams,
    each pair on the other three axes with the ice by turns): the baiters by 5.8 and the others by 7.8, each baiter 6.5 y
    north of its missile at 7.7, the stacks, the ice drop and the off tank's wait at 13.0, M1's wait for the settled main
    tank, the off tank into each mine within a look of its hold point and each going off with it 5 y out, its own
    straight from its drop with its ice, every pair's colour by 17.3 and the four copies of the pairs, the tornado frozen
    at 15.5 and gone at 16.5 with nobody tethered, the end spots and both bosses at 22.8, and no step aside; and the bots
    beside a human: a marked player 2 y and 3 y off its centre, one 2.2 y toward the other stack and then a yalm aside
    (M1 stepping out along the line through its own spot both times), a main tank 4 y east or 3 y west at the wall, an
    iced main tank kept on its drop to 15.0 and then at the wall 4 y west or east of A (M1 on its wait by then, and off
    it only once the main tank has stood still there), R1 6 y north of the off tank's mine, or 8.2 y north of it with
    the off tank's ice, an off tank 2 s late through the mines or staying on its wait (the mines left wipe the party at
    20.2, R1 never leaving its wait), and R1 on the other healer's water slot.
  - The margin suite plays every roll (the four axes, either group, either ice tank, every pair: 96) with the player's
    seat by turns, driven as a bot, against floors from the spots with every bot anywhere in its jitter, less a frame's
    walk (`MarginSeeds` asks for more runs): two who must not meet 1.5 y apart and a pair 2 y apart once its old copy has
    run out; the farthest two 11.4 y farther than the third from Brute Justice as the missiles are read and 4.9 y as the
    minefield is; every seat 1.3 y past a missile and 1.2 y past a minefield circle as they are decided; each Enumeration
    holding three, its farthest member 1.3 y inside and its nearest outsider 1.5 y past; every other seat 2 y past the
    Ice Missile; the drop 1.1 y past the tornado's reach and 1.1 y inside the small puddle's freeze; every seat 0.35 y
    past the tornado's reach from its first check less 0.3 s until frozen; every other seat 0.65 y past a mine's blast as
    it goes off, R1 0.65 y past a live mine's 8 y and every seat but the off tank 3.3 y past a live mine's 5; the off tank
    into a mine within 0.4 s of its hold point; every seat 0.9 y past the sludge, 0.4 y past the ice and 1.8 y inside the
    rim; the latest copy by 17.8 and the later mine by 15.9; every seat within 0.5 y of its end spot, three in the second
    water and its nearest other seat 10.0 y off, and the second lightning's nearest third seat 10.3 y off; no order given
    to a seat still due from the one before, no order short, no tornado tether, and four helpers at most.
  - The human suite (`TeaP2BjccMissileCommandLpduHumanTests`, on `TeaP2BjccHuman`) seats a human from the first frame of
    a start at Missile Command, who sees what a player sees (a missile or the minefield cast under it, the head
    markers, the mines landing, Enumeration and the Ice Missile, each mine going off and both gone, an iced main tank
    standing still at the wall, its colour on both seats after its pass) and sets off at the strat's beats and 0, 0.25 or
    0.5 s later, walking or sprinting, on its spots or a yalm toward a rule's edge. It walks round each missile's and
    minefield circle at 5.5 y while it shows, a live mine at 8.5 y (the off tank aside; 5.5 y for an R1 that comes onto
    the off tank before the mines) and the tornado at 7.85 y from its first check until frozen, aims a walk onto a seat
    outside them, and stops where going round one would bring it beside someone standing it must not meet; the other
    healer goes round the tornado by points 8.4 y out; a human off tank on a tank's job presses Rampart half a second
    before its first mine (still recasting at the punch, in a run on into Super Jump). Each run plays the next axis by
    turns and a tank seat the ice on itself and on the other tank by turns, its other rolls the seed's (4; `HumanSeeds`
    asks for more). Nobody may die and the four colours must end on
    group A, one each: in every seat at either pace and 0 to 0.5 s late, on its spots or a yalm off them; where a seat
    plays the part another way the rules allow (an off tank pressing nothing on another job or with the setting or the
    module off, pressing Rampart before its first mine, up to 2.5 s late through the mines with the main tank's ice or a
    second late with its own, or setting both off as they lie; R1 onto the off tank before the mines; a support
    wandering after Enumeration; an early pass in the stack; a main tank 4 y east along the wall, back with the ice 4 y
    either side of A (M1's bot on its wait, and off it only once the main tank has stood still at the wall, or from
    16.0), or dropping the ice 8 degrees east of the strat's; an ice tank 11 y from the tornado, which the grown ice
    freezes; a baiter baiting short or stepping far north; a lightning R1 on its way; the other healer straight past the
    tornado half a second late; the human in either trade; every marked seat of every pair 2.2 y from its stack's
    centre toward the other's, 0 or 0.5 s late, three in each circle; a damage dealer staying beside where it passed a
    second and a half, within 2 y of a bot's water slot, the bot never sent to its own); where the bots' pass rule
    repairs a mistake (a flexer on its healer; a pair that stays together, the main tank's bot stepping away before its
    copy runs out); and where it walks straight through the bots (the other healer to its water slot, M1 onto an iced
    main tank through the left stack, R1 from the left stack to its wait, the first water's H2 to its stack, a lightning
    R1 to its bait, R1 into the left stack in the ranged trade). A run from J Kick, the human playing the Chakrams part on
    into this one, is held the same way to this part's end: every seat walking a quarter second late; a lightning R1
    leaving the north wall as its lightning goes off, guessed heading for its bait as it leaves and on it before the
    missiles are read; a main tank 2 y outward of its clock spot for the first pass after north-south chakrams, leaving
    for the wall as the pass begins, which crosses the pairs on most rolls, each colour this part begins with ending on
    group A (a colour the crossed first pass leaves to nobody is the Chakrams part's: M1's follow onto H1 can wait for
    good where M2 stands 1.9 y off its way, inside the 2 y the planner keeps, 1 run in 24 at 12 seeds); and a melee that
    stands in the first water and takes the second, R2 then taking the right stack's partner spot and R1 its slot. A
    mistake whose cost the fight plays later costs nobody in the part and nothing is said of it: a damage dealer passing
    too late or onto the wrong support leaves its pair's colour to nobody, for Gavel. Each loss is its own test and says
    who dies of what:
    - an off tank that never sets off the mines, or misses one: everyone, of the mine left;
    - R1 walking onto its own mine: it and the off tank; an off tank on a tank's job without a cooldown: it alone, at its
      first mine; an off tank with its own ice 2 or 2.5 s late through the mines: it, of the small ice at 16.0, and
      everyone else of the mine left;
    - either ice tank 15 y from the tornado: everyone, of the flood; the main tank too near it: drained, and the
      lightning's Punishing kills everyone else; the off tank too near it: drained alone; the main tank staying on the
      ice: it, and the lightning's Punishing everyone else;
    - a marked player far off its stack: it alone, of the count; a flexer or a healer in the wrong stack: both stacks,
      and the water's Punishing the tanks; a marked player taking a seat into both circles: everyone; the main tank
      taking the ice toward A: it, M2, H1 and M1 of the left stack's count, and the lightning's Punishing the rest;
    - a damage dealer staying where the ice grows, or one in the Ice Missile (standing there from the part's start: one
      that walks there from its wait at the markers crosses the left stack as M2's bot takes its centre): it alone;
    - the other healer straight past the tornado late: drained, with whoever stands within 6.5 y of it then.
