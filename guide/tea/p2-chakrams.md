# TEA P2: the Chakrams part

## Rules
- The Chakrams part, on its own clock (t = K + 2), from J Kick to the first water: its rules, its rolls and its settings
  are tested on the stage, whose header has its timeline, and its strat's spots and margins on every roll. Each time
  below is the fight's but where it is marked:
  - 0.0 both bosses stand unseen, untargetable and off the enemy list on their J Kick spots; 1.95 Cruise Chaser warps
    in; 2.0 Brute Justice's own J Kick, a raidwide that hurts nobody, shows him and sets the arena's slot 7, and holds
    him to 5.1; 5.0 both turn targetable, join the enemy list and take their tanks;
  - 10.2 Whirlwind, harmless (Cruise Chaser held to 17.3); 13.2 Judgment Nisi (Brute Justice held to 19.3), the four
    Final Decree Nisi landing on the rolled group at 18.0 for 36 s; 20.3 Link-up (held to 25.4): at 24.1 Compressed
    Water on a healer and Compressed Lightning on a damage dealer, 29 s each with their head markers, and the two Steam
    Chakrams spawning 21.5 y out on the rolled axis, untargetable, each facing the first living seat of its order, which
    lays its lane there and then; 25.1 they pop in and join the enemy list, which shows their bars;
  - 26.2 Eye of the Chakram, decided at 31.9: 3 y either side of each lane's centre line, 73 y long (the sheet's 70 and
    the chakram's 3 y hitbox), kills but a tank under its invulnerability (UNVERIFIED: nobody under one was seen in a
    lane), which, a human short of its anti-knockback, it throws 30 y away from the chakram; the chakrams fade a second
    after their hit, at 33.2, their lanes and axis gone with the fade;
  - 29.3 Optical Sight (Cruise Chaser held to 41.5, on into Photon's bar): at 31.3 each living seat's spot is read
    (UNVERIFIED: not at the blasters' casts, 0.2 s later), and at 31.5 a Hawk Blaster goes under each, 10 y, decided at
    36.2, which kills whoever it holds but a tank under its invulnerability (UNVERIFIED: nobody under one was seen in a
    blast), its damage shown 0.97 s later; 35.4 Photon on all eight, harmless;
  - 45.6 Spin Crusher on himself along the facing he has as its bar begins, 10 y (the sheet's 5 and his hitbox), 45
    degrees either side, a quarter circle in all (UNVERIFIED): a tank buster, so a non-tank seat in it dies and a tank
    seat on any job lives, asked for no cooldown, a human thrown 3.5 y away from him short of its anti-knockback
    (UNVERIFIED);
  - 53.2 the water and the lightning go off, and a tornado rises 1.0 s after the water where its old carrier stood 0.5 s
    after it (UNVERIFIED: between 0.3 and 1.0 s); 55.5, in a run pinned to end with the part, the timeline ends
    (`EndsHere`): the piece is `Over`, nothing decides or walks from then on, and the run reports a second later.
- Each death's reason states its rule: `TeaP2Actions.CaughtInAChakramsLane`, `CaughtInAHawkBlaster` and
  `CaughtInSpinCrusher`; `TeaP2Nisi.TookASecondNisi`; `TeaP2Compressed`'s `WaterSharedByTooFew`, `SecondCrashingWave`,
  `NobodyToTakeTheWater`, `ThunderCaughtTooMany`, `SecondCrashingThunder`, `NobodyToTakeTheLightning`,
  `WaterCarrierDied`, `LightningCarrierDied` and `TookBothCompressed`; `TeaP2Tornado.DrainedByATornado` and
  `InATornadosDrainage`.
- The Chakrams part's rolls, from a fork of their own (`"tea-p2-chakrams"`), in the fight's order: the Nisi's group and
  its four colours, dealt in seat order; the first water's healer (with neither healer alive the water is not played,
  no stack and no tornado: UNVERIFIED); the first lightning's order of the damage dealers,
  then the main tank and the off tank, who take it only with no damage dealer alive (UNVERIFIED as a rule: the main
  tank was seen to take it once so, the off tank never); the chakrams' axis and each chakram's order of seats; whom the
  first water moves to (UNVERIFIED: that the game draws each evenly). Settings:
  Nisi start on, Chakrams, and per seat Your Nisi (a colour puts the Nisi on that seat's group) and Your compressed
  debuff (a healer's the water, a damage dealer's the lightning; a refusal puts it last). A local run shows only the
  player's own row; a row per seat needs a host's session, which the scenario doesn't support (no multiplayer), so
  the per-seat rows, `HasPerPlayerSettings` and the seats' conflicts are there for that day and are reached only by
  tests (`PerRole.ForceSeats`). `Validate` refuses a combination no seating can honour, and in a local run Nisi start
  on beside Your Nisi.

## What the logs settle
- For the Chakrams part, and for both bosses, the fight settles every time of its timeline, both bosses' J Kick spots
  and facings, their walk and stop, their holds (Brute Justice 2.1 s after his bars and 3.1 s after J Kick, Cruise
  Chaser 3.1 s, and 4.2 s after Optical Sight), Cruise Chaser's warp-in 0.05 s before J Kick and the slot J Kick sets,
  the Nisi's 0.8 s and 36 s, its 1.0 y contact and copy rule, the compressed debuffs' 0.8 s and 29 s and the Resistance
  Downs' 31 s with their 0.625 s and 0.67 s, whom each debuff lands on and moves to, the chakrams' ring, aim, lanes,
  pop-in and fade and the lane's 30 y throw, the stacks' 8 y, the tornado's rise 1.0 s after the wave, its first check
  and its second 0.76 s on, Drainage's 6.5 y and its throw, and the Punishing's 0.09 s; a Hawk Blaster killing whoever
  it hits, its damage 0.97 s after its bar ends, and a carrier of a Resistance Down dying in its element's next stack.
  UNVERIFIED, with the bounds the fight leaves: the walk's set-off (past the 2.48 y a boss free to walk lets a still
  target stand) and what J Kick's slot 7 shows; in `TeaP2Constants`, Spin Crusher's 45 degrees (under 71 if it reaches
  5.75 y or more) and its 3.5 y throw, a hit nobody was seen to take; the damage delays of the lane (1.15 s) and Spin
  Crusher (1 s, the engine's placeholder); the blaster helper's 0.6 s lock; the tornado's reach, 7 y (between 5.30 and
  7.23 by players standing still), the moment its spot is read, 0.5 s after the wave (between 0.3 and 1.0 s), what it does between its checks (a
  player coming in tethered at once; four first tethers of thirteen fell off a strict beat), and its Drainage 0.3 s
  after its tether (between 0.09 and 0.67 s; 0.09 to 0.22 s on two logs); Provoke taking hold 0.38 s after the press
  (between 0.03 and 1.28 s, a median 0.45); and that two in the water die (six waves of two of eight killed nobody)
  and three in the lightning (it was never seen crowded). In the actions and the pieces: that a
  non-tank in Spin Crusher dies; that the blasters' spots are read as Optical Sight goes out, not 0.2 s later as their
  casts start; that a lane, a blast, a stack or Drainage spares a tank under its invulnerability, and that Drainage
  kills a tank (one was seen to live through it); the lightning's pick among three or more; both debuffs on one seat
  killing everyone; a lone Punishing's wipe; the lightning on the main tank, then the off tank, with no damage dealer
  alive, and no water with neither healer alive; that a player with no colour touching two dies alone; that a colour can
  be taken again the moment its own runs out (any immunity after a run-out is under 3.4 s); that the living keep the
  colours dealt them when a seat of the group has died (the fight was seen giving them alpha, then beta); that a freeze
  stops a Drainage already tethered; and every roll's odds.

## Moves
- The Chakrams part's moves (`TeaP2BjccLpduAi.Chakrams.cs`), on t, LPDU's split strat board's spots:
  - 0.0 everyone teleported into the middle as Limit Cut leaves them; 0.5 the main tank to (7.9, 0) and the off tank to
    (-7.5, 0), across the middle from their bosses, which walk onto the centre once they take them (5.0); 6.0 everyone to
    the clock, 3.9 y out (MT 0, M1 45, H2 90, R2 135, OT 180, R1 225, H1 270, M2 315; `TeaP2BjccPlan.ClockBearing`):
    plain AiManager moves, before the Nisi land, jitter 0.15.
  - From the Nisi's landing every move goes through the planner (`guide/contact-planner.md`), a single seat's too, and the watch
    looks at the human every 0.1 s from 18.0. From then the human's seat is expected on its clock spot, passing with its partner
    (`PassesWith`, which its orders carry until the pass), so that its partner's bot never steps aside from it, nor makes
    way for a pass it makes early; and next at its spot at the edge for the rolled axis, so that one leaving the clock
    before the bars is guessed heading there. 26.2, as the chakrams' bars show: each seat to the edge, 17.5 y out on its
    bearing for the axis (`TeaP2BjccPlan.WallBearing`: 50 degrees or more off the axis and 12 or more from its neighbours
    in clock order, the melee either side of the main tank). North and south is the strat's own rule: MT 50, M1 62, M2
    74, H2 90, R2 130, OT 230, R1 243, H1 270. On the other three axes each seat keeps its clock bearing unless it lies
    within 50 degrees of an end, where it moves round to 50 away from that end (from an end itself, clockwise); of two
    then within 12 degrees, the one whose clock bearing lies further that way moves on 12 more; and the melee stand 12
    degrees either side of the main tank, M2 counter-clockwise and M1 clockwise, the three moved together until all are
    50 off: north-east and south-west MT 343, M1 355, M2 331, H2 95, R2 135, OT 175, R1 275, H1 287; east and west MT 0,
    M1 12, M2 348, H2 140, R2 152, OT 180, R1 220, H1 320; south-east and north-west MT 17, M1 29, M2 5, H2 85, R2 185,
    OT 197, R1 225, H1 265. Jitter 0.3, the north-south M2 by way of (1, 1), never cutting it, with bots alone or beside
    a human main tank, M1 or M2, whose clock spots M2's straight line passes 0.85 and 0.58 y from; beside a human in any
    other seat it goes straight, the main tank's and M1's bots leaving with it, since (1, 1)'s last leg runs over H2's
    clock spot and within 2.3 and 2.8 y of R2's and H1's, and the straight line keeps 3.4 y and more off each. A bot's
    spot within 4.5 y of a lane's centre line moves round the wall 12 degrees at a time, pushing on with it every bot
    within 12 degrees ahead, until every bot's spot is clear, so that no spot passes another; the human's spot, its
    seat's own, never moves, and a push that would reach it turns the move the other way: only a
    player far off its clock spot as the chakrams spawn lays a lane there. Each boss walks out after its tank and rests
    its stop short of it, Cruise Chaser before Optical Sight's bar holds him, and no move leads either back to the
    centre: Brute Justice stays about 9.5 y north of it (after north-south chakrams, which leave him north-east, he
    walks again as the main tank takes the north wall, to about 10 y north-north-east), and Cruise Chaser about 10 y
    out between south and south-west, where the off tank keeps him.
  - 31.6, once Optical Sight has read the blasters' spots: back to the clock, jitter 0.15, but the north-south M2, which
    waits at the edge until the main tank and M1 stand within a yalm of their clock spots, at the latest 34.4, and then
    sprints round the north by way of (-3.5, -7.5). Beside a human main tank or M1 still more than 9 y from its clock
    spot at 34.4 (one that left the edge 1.2 or 1.4 s or more after the chakrams' hit), whose walk in would cross that way
    within about half a second of M2, as both must leave the edge then for their blasts, M2 sprints instead to (7, 1),
    east of the clock and south of their walks, and once the two are back (at the latest 38.9) sprints round the north by
    way of (6.5, -4.5), (2.5, -7.5), (-3.5, -7.5) and (-5.6, -4.6), the last coming at its clock spot from beyond the
    main tank's.
  - From 39.0, every 0.25 s to 48.0: each bot damage dealer walks onto the support counter-clockwise of it (M1 the main
    tank, M2 H1, R1 the off tank, R2 H2; `TeaP2BjccPlan.PassPartner`), the planner's follow order, until a support
    carries its colour; one whose partner can't give or take a colour goes, of the supports no other bot goes to, to the
    one that would otherwise go without, and with none such keeps its colour, or goes without one. Supports stand. A
    pair goes to its spots once it carries one colour, the off tank alone by 43.5 and every pair by 48.0, in one batch
    per look, due by 45.7 when the off tank goes in it and otherwise by 52.7 (a batch past its due time would take the
    fastest walk, through whoever stands in it), and a pair that goes without carrying one colour, one of the two still
    holding it, may still meet (`PassesWith`): the main tank to (0, -15.9), jitter 0.15; the off tank 5.5 y due south of
    Cruise Chaser, 0.15; the water's healer exactly on D (-13.8, 0), unjittered, where a start at Missile Command has
    the water go off; the other healer 4.3 y north of it, R1 4.3 y south and R2 4.3 y south-east of it, those not
    carrying the lightning, 0.3; each melee 5.3 y from where Brute Justice will rest once the main tank stands at the
    north wall (where he stands if within his set-off of it, else his stop short of it), at his 135 and 225, or at his
    150 and 90 where M2's spot would lie within 3.5 y of the main tank's walk north, 0.3; the lightning's carrier on the
    18 y circle 5 y from the main tank's spot (a human main tank's: where it stands once 13 y or more from the centre,
    before that the north wall's), on the side whose nearest other seat is farther, within a yalm its own start's side
    (clockwise of the main tank, east at the north wall, for M1 and R2), 0.15, a ranged one by way of Brute Justice's
    rest + (9, 3.7) on the clockwise side, or (-9, 3.7) on the other. From 42.0 to 53.0, every 0.25 s, a bot carrier
    moves when the main tank stands a yalm from where its spot was taken or the side has changed, the side kept unless
    the other is 2 y roomier (the look reads everyone where it stands, and the bots' jitter, with the debug-driven seat
    a frame's step short, moves the two rooms up to about 0.9 y from the split's, so with bots alone a split within a
    yalm of a tie keeps its side), and from 49.2, when a walk round the main tank to the other side would no longer end
    before the stacks' hold, the one nearer its spot whatever the room; a ranged one still south of its side's lane
    point keeps the lane. Its spot and side are remembered as the look that sends it gives them, and only then.
  - 45.7, as Spin Crusher's bar shows: the off tank to 4 y from Cruise Chaser, 80 degrees counter-clockwise of his
    facing (his east side, the bar's cone pointing south).
  - 53.3: the water's members but its carrier 9 y from where it went off, each along its stack spot's bearing from D (the
    other healer 0, R1 180, R2 130), 0.3; 54.25, once the tornado has risen under it, its carrier along 80, sprinting,
    and a water bot still within 8.5 y of the tornado's centre on along its own bearing from it to 9 y.
  - With bots alone the planner defers no departure by more than 0.4 s (two of its 0.2 s waits), no look of the
    lightning's moves anyone and nobody steps aside.
- The Chakrams part's clock, wall, split and water spots are the board's, the north-south wall order the strat's own
  rule, and no measured rule moved one (the measured touch only widens their room). No source fixes these, UNVERIFIED
  picks: the tanks' crossing spots, the stops of the walk rule; the wall bearings on the other three axes (one reading
  of the north-south rule: in clock order, 50 degrees off the axis, 12 between neighbours) and the 4.5 y and 12 degrees
  a spot a lane was laid over moves by; the north-south M2's two routes and its wait for the main tank and M1; the split
  by pairs, the off tank by 43.5 and everyone by 48.0, where the board draws one picture; the melee's 150 and 90 and
  their 3.5 y; the lightning's side rule, its yalm of a tie, a look's 2 y and the ranged's lane; R2's water spot
  south-east of D; the off tank's step, 4 y and 80 degrees, to his east side where the board draws it; the exits'
  bearings and 9 y, and the water's carrier exactly on D and holding its spot through the tornado's rise, which keeps
  the tornado on D; the jitters; every move's time; and the planner's clearances (2 and 3 y), waits, corners, sprint and
  corner penalties, hazard margins (0.5 y and 0.5 s ahead) and the watch's 2.6 y.

## Tests to keep green
- Change the Chakrams part's bot movement, or the planner, only with `TeaP2BjccChakramsLpduAiTests`,
  `TeaP2BjccChakramsLpduMarginTests`, `TeaP2BjccChakramsLpduHumanTests` and `ContactTrafficTests` green.
  - `TeaP2BjccChakramsLpduAiTests` reads every seat's spot on every roll (the four axes, the Nisi on either group, the
    water on either healer, the lightning on any damage dealer: 64, the chakrams aimed at two seats the roll picks) at
    each cue, against the stage's spots and the strat's rules written out: the clock at 22.0 with both bosses on the
    centre, the edge at 30.5, the clock at 37.5, each pair's colour by 39.5 and the four copies of the pairs, the split at
    50.0, the exits at 55.4 round the tornado on where the water went off; no step aside, no look of the lightning's
    moving anyone and no sign. A wall spot a lane was laid over (R2's bot 12 y out on its bearing, the chakram aimed at
    it) moves 4.5 y off the lane; with every seat in turn a human 2 to 6 y out on its way to the edge as the chakrams
    spawn, either chakram aimed at it, every bot's spot is clear of both lanes and 12 degrees from every other, the
    human's own among them; a human main tank 5 y east along the north wall or on A has the lightning's bot beside it,
    9 y from every third seat, and one that steps 3 y along the wall toward the lightning's side at 50.0 has the bot
    keep its side, past 49.2; with a support's bot dead before the pass, its damage dealer keeps its colour and no bot
    takes another pair's partner; and with the Nisi on the supports and M1's and the off tank's bots dead before the
    pass, R1, its partner gone, takes the colour of the main tank, whose own damage dealer is gone too, and the two other
    pairs their own.
  - The margin suite plays every roll with the player's seat by turns, driven as a bot, against floors from the spots
    with every bot anywhere in its jitter and each boss anywhere its tank's jitter rests it, less a frame's walk
    (`MarginSeeds` asks for more runs): two who must not meet 1.5 y apart (the touch and half a yalm, below the
    planner's 2 y), pass partners aside while they pass; any two 2.1 y apart as the first Nisi run out (the off tank on
    Cruise Chaser's side and R2 out of the water, after north-south chakrams, come nearest); everyone 2.5 y past the
    lanes' edges at the edge and 2 y as they are decided; the
    blasts laid 16.9 y out and everyone 2 y past them as they are decided; both bosses within 0.5 y of the centre at
    10.2 and 13.2, never walking as a bar of their own starts nor moving or turning in a hold; the copies between 39.0 and
    39.5; every seat within 10.5 y of Cruise Chaser 25 degrees outside Spin Crusher's edge; the water 3 or 4 in it, each
    of its members by the roll (its carrier, the other healer and each ranged without the lightning) under 5.5 y from its
    carrier and every other seat 8.05 y or more from it, in it or not (M2 on Brute Justice's flank after north-east /
    south-west chakrams, 8.16 y at the jitters' worst); the lightning's main tank under 5.5 y and its nearest third seat
    over 9; the tornado within 0.35 y of where the water went off and everyone 0.4 y past its reach at the part's end
    (that M2 again, a part before the tornado's first check); everyone 1.5 y inside the rim; no deferred departure over
    0.4 s, two of the planner's 0.2 s waits, but the north-south M2's way back; no order given to a seat still due from
    the one before, no order short, no planner warning, no tornado tether, no sign, and eight helpers at most.
  - `ContactTrafficTests` plays the planner on a bare timeline with a rule of its own: two walks that cross, a human
    standing on a straight line, a human let go first, and one a full second late that only the guess covers, the
    follow order onto a partner that walks, a follower waiting for one bot to go by that waits on for a walk planned
    round it waiting, a departure a newer order or `StandDown` cancels, a lane kept, a hazard at
    its decision, a seat in a live hazard, no clear route, a pass's seats kept from whom the other must not meet, the
    watch's step aside and back and a hold, a follow sent again after a step aside, two clock neighbours beside a human,
    a still human owed the touch and a yalm (2.5 y clear, 1.5 y short), a bot with no clear way back from a step aside
    on its spot before the hold, a bot planned round a human again each time the human steps into its guess on its
    spot by the decision that holds it, a bot whose spot a human stands on (back for a hold short of it, else staying
    aside once its order is overdue, the run ending), a bot on its way making way for a seat sent later onto its line,
    and one whose walk passes where a human stops short of its spot, taking it as its own; a bot sent beside the spot a
    still human is sent to, owing it only the two spots' gap, the human staying a point and not its whole way there; a
    bot the human met before its first order stepping back onto the spot it stood on; a seat a hazard spares walking
    through it, and two seats one hazard spares, beside a third that goes round; a strip's and a cone's depth at their
    edges; a human that leaves its last spot guessed heading for the one given after it, so that a bot sent across its
    way waits or goes round, keeping the 3 y owed it (with nothing given after it, the bot sets off straight into it);
    where no route clears a still human's stay, the one clear of its walks taken; a human walking before it has been
    sent anywhere, guessed keeping its heading, the bot standing in its way stepping aside, and back once it has passed;
    a next part's rules going on with a walk already planned, which keeps its route, and keeping apart two the new rule
    names; and the watch telling whether the human has stood still a second.
  - `TeaP2BjccChakramsLpduHumanTests` seats a human from the part's start on the scripted human the Super Jump suite
    plays (`guide/tea/p2-super-jump.md`), which sees what a player sees: J Kick, its boss on the centre, the chakrams appearing
    with the debuffs, their bars, Optical Sight's bar, their hit, Photon's hits, the colours in the party list, Spin Crusher's
    bar, the stacks going off and the tornado rising. A tank crosses the middle as J Kick lands and takes the clock
    once its boss stands on the centre, the others 4 s after J Kick; out to its spot at the edge as the bars
    show and back once the chakrams have gone off (the north-south M2 by (1, 1) out, and back round the north
    by (-3.5, -7.5) once the main tank and M1 are back, sprinting); a damage dealer walks onto its partner a
    quarter second after Photon's hits, aimed again every 0.25 s; each goes to its spot for the split once its pair
    carries one colour, a ranged lightning carrier by its lane; the off tank steps out a tenth after the bar; the water's
    members leave along their bearings a tenth after it goes off, its carrier once the tornado has risen, sprinting. It
    waits for a walking seat a touch would hand a Nisi on to or from and goes round a standing one 2.5 y off, but the
    seat it passes with; a knockback has it until the slide lets go. Each run plays the next axis by turns, its other
    rolls the seed's, each case its own seeds (4; `HumanSeeds` asks for more). Nobody may die, every pair must carry one
    colour at 53.9, the lightning must move on from its first carrier, and the Nisi must go only where the split strat
    sends them: before the first Nisi run out, four copies, each between a damage dealer and its partner after Photon's
    hits; after it only a partner's again; and at the part's end every colour on its own pair: in every seat at either
    pace and 0 to 0.5 s late, on its spots or a yalm toward each one's edge (on the clock toward its clockwise neighbour,
    coming back a support toward its other one; at the edge a yalm in and a yalm toward the nearer lane; the main tank
    toward Brute Justice, the lightning's carrier away from the main tank, a melee toward the lightning, the water's
    members away from its carrier, the off tank's step toward his facing, out of the water 0.4 y short); coming back as
    Optical Sight's bar ends; leaving for the edge as the chakrams appear; a damage dealer passing late (M1, M2 and R2 at
    47.0, R1 at 43.0), onto a partner walking off (M1 at 48.2) or where its partner stands or is walking to (49.0, from
    the side away from the lightning, walking straight back off); a support leaving for its split spot as the pass
    begins, or standing 2 y in from its clock spot; a tank staying beside its boss at the start, who then stays off the
    centre; a main tank 3 y either way along the north wall or on A; an off tank stepping out 1.5 s late, never (thrown
    3.5 y, or held by its Arm's Length), to his west side off north-south, or on another job; a melee standing by
    compass point at the edge of his target circle; the first water on each healer and the first
    lightning on each damage dealer, on every axis, at either pace, on its spots or a yalm off, 0 or 0.5 s late; a human
    main tank beside a ranged lightning carrier's bot, which goes up its own side by its lane point, never the other's;
    and the planner's watch: the north-south M2 straight through the main tank's and M1's clock spots out or back, or out
    as the chakrams appear, before any order (their bots step aside); H2 leaving for the edge 1 or 1.5 s after the bars
    on north-south chakrams (M2's bot goes straight, 2 y and more from it); the main tank or M1 coming back 2 or 2.2 s
    after the chakrams' hit (M2's bot waits on (7, 1), 2 y and more from it); a damage dealer walking onto its partner as
    Photon's bar ends on screen or as its hits land (the partner's bot holds its spot); a ranged lightning carrier
    straight to the main tank, a water member leaving toward the middle, or for 1.5 y short of the other healer's
    exit, the water's carrier leaving D as it goes off (the water's bots 8.4 y or more from the tornado at the part's
    end, through a long frame over the go-off too, the tornado rising on the run's clock), and M1 due east of Brute
    Justice after north-south or south-east / north-west chakrams, beside M2's spot (M2's bot keeps clear of it, and
    goes back for the stacks only as near as a human standing there is owed). A mistake whose cost the fight plays
    later costs nobody in the part, and nothing is said of it in chat from the mistake to the part's end, each its own
    test reading what it left: a damage dealer that never passes (its pair's colour held by its first holder alone,
    and by nobody from 54.0), passes onto the wrong support with the Nisi on the supports (R1 onto H1, the water's
    carrier, from its spot in the water: the off tank's colour held by nobody from 54.0) or passes early on the clock
    (its copy about 3 s from running out at the end); R1 that takes the lightning 10 y from the main tank (alone in
    it, it takes it back, with its Resistance Down); R1 staying on its stack spot (the tornado checks only in the next
    part). Each loss is its own test and says who dies of what; a touch a case needs is scripted for when every bot
    holds its spot for the stacks (a walk that reaches it from 51.4), so that no step aside can spare it:
    - M2 never passing onto H1, with the Nisi on the damage dealers, and walking onto the main tank, which carries M1's
      colour: the two, of a second colour, as they touch;
    - the main tank walking into M2 after its pass, with the Nisi on the supports: the two, of a second colour;
    - one going out on its own clock bearing along the axis, both chakrams aimed at it: it alone, of the lane (one that
      stays on its clock spot dies of the lane too, but lays its blast over the clock the others come back to, and whom
      it catches there is the seed's);
    - one never coming back in: it alone, of its blast (a support, with the Nisi on the damage dealers, also leaves its
      damage dealer's bot its colour, no bot taking another pair's partner);
    - H2 with the water 6 y out from the centre before Optical Sight goes out: everyone, of its blast or its Punishing;
    - the off tank sprinting back as Optical Sight's bar ends after north-south chakrams, the north one aimed at H1: it
      alone, of the lane;
    - the off tank turning Cruise Chaser toward the water after north-south chakrams: R1 alone, of Spin Crusher;
    - the other healer leaving the water before it goes off, three in it: the two left, and everyone else of nobody to
      take it;
    - the water's healer taking it 9 y east of D after south-east / north-west chakrams: it, and everyone else;
    - M1 standing with the main tank and the lightning: the three, and everyone else.
