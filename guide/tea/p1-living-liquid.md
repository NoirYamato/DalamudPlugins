# TEA P1 Living Liquid

`Scenarios/Tea/P1LivingLiquid/`, "Living Liquid", first under TEA: the fight from the pull to the Living Liquid's death
and on through Limit Cut to J Kick, in four parts (`TeaP1LivingLiquidParts`), each on its own clock: the pull (the
fight's clock, from the first hit on the Living Liquid), Protean 1 (60.9), Cascade 2 (84.8, so 23.9 s into a run from
Protean 1) and Limit Cut (121.7, its clock as the TEA P1 section has it, so the Liquid falls 2.8 s into it). A run plays
from Start from (Start from), the pull by default, through the kill, 124.5 s from the pull, to J Kick, 155.75 s from
it, its track from where the fight's clock stands as it starts. A headless run can pin both ends with the internal `Parts`, as the P6 Gauntlet's: never
shown, never serialized and never kept by `SetupMemory`. One strat, EU `[LPDU] Light PF`; party-only, no solo or
multiplayer. The pull has its own section, `guide/tea/p1-pull.md`; this one is about Protean 1, Cascade 2,
what those two share with the pull, and how Limit Cut follows them.
- Script and check: no enmity and no health are played. The raidwides (Cascade, Splash, both Hands) hurt nobody,
  Hand of Pain never fails, and the Living Liquid falls on the timeline, 39.7 s into Cascade 2, where Limit Cut takes
  over (below); the enrage isn't played. Positions are played for real and the human's own presses are heard. A mistake kills by
  the fight's own rule, with the reason, never a strat spot. No run talks the player through the fight: nothing in
  chat names a seat's duties, and a run with nobody dead prints nothing but the session's start line, as
  `TeaP1LivingLiquidChatTests` holds with bots alone and with a human from the first frame, a damage dealer that feeds
  its Jagd Doll by the doll's bar among them (the pull, `guide/tea/p1-pull.md`).
- `TeaP1LivingLiquid` (`TeaP1Mechanics.cs`) is the one piece that plays both bosses and every attack, as
  `TopP6AlphaOmega` does for P6, each boss a `TeaBoss` and each tornado a `TeaLiquidRage`; it ticks them, as it decides
  everything else, only while its `Played` holds (until the Liquid falls). The scenario's three methods read as the
  timeline (the pull's is in `guide/tea/p1-pull.md`):
  - Protean 1: the telegraphed Protean Wave's cast 4.8 (lands 7.8), Hand of Pain 5.0, the first unseen set and the
    Sluices 9.9 (the Sluices land 12.9), the second set 13.0, the Drainage tethers 17.5, six Splashes from 19.1,
    1.12 s apart, Drainage 24.7, with which the first tornadoes leave;
  - Cascade 2: Hand of Pain 0.25 (24.15 in a run of both parts), Cascade 1.9, landing at 5.9, and the second
    tornadoes 1.4 s after that; Liquid Gaol 10.05 and Throttle 10.5, running out at 20.5; Protean Wave 18.15 (lands
    21.15), Hand of Pain 20.1, the first set and the Sluices 23.25, the tornadoes' telegraphed waves aimed 24.2 (land
    27.2), the second set 26.3, the tornadoes' unseen waves 29.25, the Hand's glow 33.15, Pressurize 33.2, with its
    two Emboli showing 0.7 s later and setting off at 38.75, the slam 38.25, the Liquid falls 39.7 and the Hand
    leaves 1.3 s later. Protean 1's Drainage and its last Splash fall 0.8 s into this part's clock: a run that starts
    here has no first tornadoes and goes without both.
  - A cast with a bar decides whom it hits as the bar ends, 0.3 s before the time it lands. No Fluid Swing or Fluid
    Strike falls in these two parts; the pull has five.
  - Its 17 invisible 9020 helpers, the fight's own count, are a `SpawnedHelperPool`, every helper cast going through
    `CastFromHelper`; the most busy at once is 11, in Cascade 2, and 3 in the pull
    (`TeaP1LivingLiquidHelperBudgetTests`). They stand beside the zone's own 17, which P1 doesn't cast from yet
    (Merging).
  - The bosses, and a Protean 1 start's tornadoes, are spawned in `Run` itself, ahead of the strat's `Run`: the
    strat's first move reads where the Liquid stands, and events of one time fire in the order they were added.
- The tornadoes (`TeaP1Tornadoes`, `TeaP1TornadoLayout`): three Liquid Rages 15 y out on three quarters, each with
  a puddle, and the quarter without one names the frame everything is written in (relative north; the tornadoes are
  then West, Middle and East). A puddle (7.6 y, UNVERIFIED: at least about 7.4 and under 9.0) holds Dropsy (289, which
  shows no time and which no cleanse takes off) on whoever stands in it, and one tick of Dropsy kills, short of a
  tank's invulnerability. Dropsy goes as they step out, so whoever is out before the tick is unhurt. Each seat ticks
  every 3 s on a clock of its own, whenever it stepped in, so the first tick falls at once or up to 3 s later: the
  State rolls the eight clocks from a fork (`"tea-p1-dropsy-ticks"`, `DropsyTicks`, which a headless run pins for all).
  In 352 stays in public pulls (Dec 2026) the first tick came 0.0 to 2.98 s in and a second 3.0 s after it. The first
  killed 93, for about a million each; the 67 it spared were all warriors and dark knights, taken to be under their
  invulnerability; and the 192 stays that ended before a tick hurt nobody. New water gives nobody Dropsy for 2.8 s
  after its tornadoes show, 4.2 s after the Cascade (no gain in 17 pulls came sooner than 4.22 s after it); a start at
  Protean 1 counts the same 2.8 s from the run's start, though its water has long stood by then. Bots walk round each
  puddle as an obstacle, from the moment it shows. The first set leaves with Drainage and the second as the
  Liquid falls, water and all (UNVERIFIED when the fight's second set goes; the first set's water still gave one player
  Dropsy 0.2 s after Drainage, and its tick killed them 0.9 s later, which isn't played).
- Targets: the Living Liquid on the main tank's seat and the Liquid Hand on the off tank's, from 0.5. A boss stands
  still, turned to its target, while that target is within 3 y past their two hitboxes (7.0 y from the Liquid's
  centre, 5.1 y from the Hand's), and beyond that walks after it at 9 y/s until it is within 2 y past them (6.0 y,
  4.1 y): `TeaBoss`, on a `TeaBossWalk` of `P1Rules`' three values, from the scenario's `Tick`, since the engine's
  `Follow` walks up to the hitboxes whatever the distance. The Hand's stop and the walk speed were measured; the
  Liquid's stop was seen twice and both set-off distances are taken for an auto-attack's reach (UNVERIFIED). A
  Provoke on either boss gives it to whoever pressed it (the pull, `guide/tea/p1-pull.md`); nothing else changes a target.
  - A main tank that steps more than 7 y from the Liquid drags it, and its tether fetch does: the bot's by up to
    2.7 y, most where its own tether is the second to come free (the west one starts on the main tank itself, or its
    own starts on the off tank). Protean 2's spots, round the Liquid and beside the tornadoes, are spaced for a
    Liquid on the middle. The bot leads it back when it stands more than 0.7 y off; no move of the strat's reaches
    a human, which leads it back itself or not at all. The suite's human drags it a yalm and a half taking
    its tether where the line is nearest, and 2.2 y taking it by its tornado; left there it costs nobody. A Liquid
    left farther off than that is not played.
- The facing lock: from a telegraphed Protean Wave's cast until 3 s after its second unseen set, when its next
  auto-attack would go off, the Liquid keeps its facing whatever its target does, and stands still.
- Protean Waves (15 degrees either side, UNVERIFIED, 40 y): the telegraphed cast aims one along the Liquid's facing
  and one at every player but the Liquid's own target as it starts; an unseen set has one straight ahead and one at
  each of the four closest; the tornadoes aim one each at their closest player, telegraphed at 24.2 and unseen at
  29.25. Every wave leaves Water Resistance Down (1025) for 3.96 s, and a wave on someone who carries it kills, bots
  included, short of a tank's invulnerability; a first wave never does, but for an unseen set's wave straight ahead,
  which kills whoever it hits, carrier or not (UNVERIFIED that a tank's cooldowns don't take one through it). Two
  waves that catch one player in one frame are a first and a second. That a telegraphed row leaves the debuff at all
  is UNVERIFIED, since none was seen to hit anyone: the rows seen to leave it are the unseen ones, the Liquid's own
  cone, both cleaves and a Sluice that does not kill. A death in the pull hangs on it (`guide/tea/p1-pull.md`).
  In the fight the tornadoes' telegraphed waves land 3.88 to 3.98 s after Protean 2's first unseen set, either side
  of the debuff's 3.96 s, and none ever hit anyone: whether one kills a carrier of that set's wave there is a coin's
  toss nobody saw. Here a bar decides as it ends, 3.65 s after the set (24.2 + 2.7 against 23.25), so it always
  kills; retune the 3.96 s or either literal with that pair in mind.
  The telegraphed rows also knock back 10 y straight away from their source (UNVERIFIED: none was seen to hit
  anyone): bots are not pushed, nor is a human whose anti-knockback is up as the bar ends. Whom a wave throws is
  decided then, with the hit; the slide starts as the wave goes out, 0.3 s later, when the client would slide its
  player, the whole 10 y from where the human stands by then (`TeaP1Actions`' own effect,
  `ThrownAsTheWaveGoesOut`), and a throw that ends past the rim kills.
- Sluice: a 5 y circle under each of the four farthest from the Liquid as the first set goes off, lethal 3 s later,
  short of a tank's invulnerability, as a second wave is.
- Drainage: two of the three tornadoes tether a player each at 17.5, 7.2 s before it goes off. The tethers are
  passable and declared player first, as P5 Omega's Blaster tethers are: only a tether's source carries it, and a
  pass skips whoever carries one, so nobody can hold both, a free tank can take a tether from a tank that holds it,
  and two holding tanks can't swap. The fight draws the channel from the tornado to the player; declared this way it
  shows from the player to the tornado. At 24.7 a non-tank seat that holds one dies, so does anyone but the holder
  within 6 y of a holder (a tank seat that holds none too, where the fight's one buster would likely leave a tank
  alive), and a tank seat in two circles, none of which kills a seat under a tank's invulnerability
  (`TeaParty.Invulnerable`); a human tank on a tank's job needs a cooldown under its own
  (`P1Rules.DrainageMitigation`, asked through `DamageCheck.LethalCause` only with "Require tank mitigation" and
  "Resolve your own actions" on, as the Gauntlet asks Cosmo Dive's). In the stack a tether that starts on one of the
  six passes at once to whoever of them stands in its line.
- Throttle: Liquid Gaol, which all three tornadoes cast, puts it on six 0.45 s later for 10 s, and whoever still
  carries it then dies. An Esuna or a Warden's Paean heard on a carrier as it resolves takes it off (`TeaPresses`
  reports the cleanse, with "Resolve your own actions" on or off; one aimed at no party member counts for the
  player). The piece keeps its own list of carriers: a status that runs out is gone before anything scheduled at its
  end can see it, a frame early on a long frame. It drops a carrier whose Throttle the sim took off
  (`StatusLossReason.Removed`, heard through the scenario's `OnStatusLost`): with the module on, upstream's
  `JobActions` gives Esuna and the Warden's Paean their own `DispelEffect`, which lifts the recipient's first
  dispellable status 1.11 s after the press, Throttle being the only one in P1, and reads the recipient off the press
  itself, so a press aimed at the client's current-target stand-in goes to its caster there and to the player's target
  in `TeaPresses`. Either cleanse counts, so a healer's own icon never goes while the run still counts it. The order
  of the cleanses is nobody's rule. A cleanse on a seat that
  carries none takes nothing off, an Esuna pressed before Throttle lands included; the Warden's Paean then leaves its
  30 s barrier on that seat instead, and Throttle doesn't land on a seat one covers (`TeaCleanse.ActionId` tells
  the two apart; UNVERIFIED that the barrier stops Throttle).
- The Hand's last slam: as it glows it takes one of two forms by how far apart the bosses' centres are, the far one
  beyond 15.6 y (it showed the close one up to 15.15 y, never past it, but 14 of 413 far ones showed at 10.80 to
  15.50 y, ten of them on the second Hand). The far form, the sim's palm, slams as Hand of Parting and kills everyone
  unless the bosses are within 6.4 y by then (UNVERIFIED where between 5.58 and 7.15 y the fight's line lies: of 390
  palms, none past 5.58 y killed nobody and none from 7.15 y spared anyone, Dec 2026; the middle taken); the close
  form, its fist, slams as Hand of Prayer and kills everyone within 16 y (UNVERIFIED: all 12 seen killed, the
  farthest 15.75 y apart). Which model state looks a fist and which a palm is UNVERIFIED. The Hand sends animation
  state (0,1) with its form and (0,0) with the slam, and the Living Liquid (0,1) 1.19 s after each Cascade lands; what
  either shows is UNVERIFIED (only the palm's was seen). With the Living Liquid on
  the middle no off tank alone can take the Hand 16 y from it: a fist needs both tanks to part the bosses.
- Emboli: two pairs, one from the pull's Pressurize and one from Cascade 2's. Two orbs show on two tornadoes 0.7 s
  after Pressurize, wait there, and set off 5.55 s after it (the fight's first move line of one comes at 5.67 s, with
  it 0.2 y on its way), at 1.92 y/s, through where a boss stood at the cast and on out of the arena, where each is
  faded out, once, 21.5 y out. One bursts on a player or a boss whose hitbox comes within 1 y of its centre, and
  kills everyone (the Living Liquid was seen to burst them so; UNVERIFIED for the Hand and for a player). In
  Cascade 2 the Liquid falls 0.95 s after they set off, so they can hardly be touched: the rule tests pin faster
  ones. The pull's cross the arena for some 17 s.
- Each death's reason states its rule: a second Protean Wave on a carrier of Water Resistance Down; an unseen set's
  wave straight ahead; a Sluice going off; Dropsy's tick in a Liquid Rage's water; a Drainage tether held by a
  non-tank, a Drainage aimed at someone else, two Drainages, and Drainage without a tank's cooldown; Throttle running out; the palm's slam
  with the bosses apart and the fist's with them together; a touched Embolus; going past the rim. A wave's or a
  Sluice's death shows a second after the hit, as its damage does; what the piece decides itself (Dropsy's tick,
  Drainage, Throttle, the slam, an Embolus) kills at once. Nothing kills once the Liquid has fallen.
- Rolls, each drawn whether or not it is forced: both tornado layouts (8 each; the second may repeat the first), the
  tornado without a tether and the two seats the tethers start on, Throttle's six, the tornado without an Embolus
  and which orb heads for which boss. The pull's own roll, its Emboli, is drawn from a fork of the run's stream
  (`rng.Fork`), never from the stream itself: a draw added there would shift every later roll of a seed, and the
  stream is drawn from again after the State (a tether rolled onto a dead seat). So a later start at Protean 1 or
  Cascade 2 rolls and plays what it did before the pull existed. Settings: each part's Tornadoes (Auto or the open
  quarter); Drainage tethers start on (Auto, The tanks, Others); Your Throttle (Auto, Yes, No). The per-seat Throttle
  rows need a host's session, as Limit Cut's numbers do, and are reached only by tests.
- A later start puts both bosses in the middle, the Liquid turned to relative south-east and the Hand beside it to the
  south-west, in the first tornadoes' frame, which a run from Cascade 2 never shows; the strat's 0 s teleport places
  the party, the player's seat included.
- Limit Cut, the last part, is `TeaP1LimitCut` (the TEA P1 section) on its own clock from 121.7: in a run that played
  the Liquid, its Cruise Chaser and Brute Justice's helper spawn as the Liquid falls (2.8 s in,
  `P1Duration.LiquidFallsIntoLimitCut`) and the bots gather in the middle then; a start at Limit Cut spawns no Liquid
  or Hand, takes no targets and teleports the party onto the middle's 1 y ring at 0, gathering at 0.5, as the
  standalone scenario does. Its rolls (the numbers and the first pair's axis) come from a fork of their own
  (`"tea-p1-limit-cut"`), so a seed rolls the Liquid's parts as before and Limit Cut alike from the pull or from Limit
  Cut. Its rows (First blasters; per seat Limit Cut number, the player's alone shown solo, two seats on one number a
  conflict) sit under "Limit Cut" in the settings. `TeaP1LivingLiquidLimitCutTests` plays both ways in, the forks and
  the rows; the standalone's suites (rules, margins, the human suite) play the piece. The pinned seed rows of
  `TeaP1LivingLiquidHandoverTests` end each run at the Liquid's fall (`Parts` to Cascade 2): the gather would draw
  from the jitter stream.
- The strat (`TeaP1LivingLiquidLpduAi`) writes every spot with the open quarter north and turns it with the
  tornadoes standing then; a bait round the Liquid hangs off where it stands as the move is called.
  - The main tank holds the Liquid by standing 3.9 y from it, well inside its 7 y, whenever it is free to walk. Its
    Drainage spot is an arena point 3.9 y south-east of the middle. At Cascade 2's 6.4, if its fetch has dragged the
    Liquid more than 0.7 y off the middle, it walks across the middle to the far side from the Liquid, 6 y out or as
    far as it takes to stand 7.4 y from the Liquid, which follows onto the middle; at 9.5 it turns the Liquid north.
  - Each tank fetches its own tether (`Intercept`, every 0.25 s from 17.75) and walks it to its spot: the east
    tornado's is the main tank's and the west one's the off tank's, and the middle one's goes to the tank whose side
    has none. A free tank takes its own even off the other tank; only both tanks crossed from the start stay so.
  - Before Cascade 2 lands everyone gathers within 6 y of the middle, inside any new puddle's reach (7.4 y). The
    main tank, leading the Liquid back, then stands up to 6.7 y out until it turns the Liquid at 9.5, with the new
    puddles lethal from 10.1.
  - The healers cleanse at 11.2, 13.7, 16.2 and 18.7, each itself first, then H1 down the party list and H2 up it.
  - Protean 2's two stacks are taken at 12.0 on the Liquid's north-south line, and again, every 0.25 s until 17.75,
    whenever the Liquid stands more than 0.25 y from where they were last taken. The telegraphs are aimed at the
    stacks as the bar shows (18.15) and the 18.7 spots hang off the Liquid, so stacks left where a human main tank's
    Liquid stood at 12.0 put those spots inside the telegraphs. With bots alone the Liquid stands still from before
    12.0 and nothing is taken again.
  - In Protean 2 the healers and ranged bait the tornadoes' aim 8.4 to 8.5 y from a tornado and then sprint in to be
    the second set's four closest, the tightest move of the strat; the main tank backs out to 8.5 y for that set, and
    the off tank leaves for its tornado at 25.4, 1.2 s after the melee, clear of the middle tornado's telegraph.
  - For the last hand the tanks hold the bosses about 22 y apart, and as the palm shows each walks through the
    middle and stops its boss's stopping distance beyond it (6 y, 4.1 y), which leaves each bot tank on the side the
    other tank comes in from. Under a fist the bot tanks stay where they are: only a human tank can bring one about
    (an off tank that waits for the glow in the middle shows one), and where it stands the bosses are 13.6 y apart,
    inside the fist's 16 y: it must step 12 y away from the Living Liquid to save the party.
  - No move brings a bot's boss onto a human tank's. A human off tank that stops on the middle has the Hand within
    the palm's 6.4 y, by two yalms; a human main tank that stops there leaves the Liquid 6.0 to 6.2 y short, inside
    the 6.4 y, and lives; one that stops a yalm beside the other tank is short of the middle and leaves them about
    10 y apart: everyone dies. A bot tank that
    walked its boss onto the other boss's live spot would cover that, and would also carry an off tank that never
    brings the Hand in, which the rule's test expects to lose: not made, the user's to pick.
- `TeaP1LivingLiquidPlan` holds LPDU's choices that the strat and the scripted humans read: the tether each tank takes
  (`TetherOf`), each healer's cleanse order (`CleanseOrder`), the doll each damage dealer takes (`DollOf`), and
  whether the human tanks or cleanses on its job (`HumanTanks`, `HumanCleanses`). The scenario reads none of it. A
  healer's seat on a job without Esuna is held to no cleanse: the run cleanses for it. The strat presses nothing for a
  human in its seat that its job can press. In headless runs the debug driver walks the player's seat and presses
  nothing, so the strat presses for it too (its cleanses, and in the pull its Provokes, invulnerability and doll),
  unless a test sets the internal `PlayerPressesItsOwnActions`. The human suites leave that off: the seat a human from
  the first frame is all that tells the strat, as in the plugin.
- UNVERIFIED in `TeaP1Constants`: the puddle's 7.6 y and that its object takes no spawn arguments, the waves' and
  cleaves' half-angles, the telegraphed wave's knockback (10 y, its speed, straight away from its source), the
  Liquid's 6.0 y stop and both set-off distances, where between 15.15 and 16.13 y the
  Hand's form changes and which form looks which, the palm's 6.4 y (between 5.58 and 7.15) and the fist's 16 y,
  Drainage's 0.2 mitigation, the second after which a wave's, a Sluice's and Drainage's damage shows, an Embolus's
  1 y for the Hand and a player, and where a start puts the bosses. In the State, the actions and the mechanics: the
  odds of every roll and whom the tethers pick, that a holder can't take the second tether, that one Drainage circle
  kills a tank that holds no tether, that a telegraphed wave leaves Water Resistance Down and kills no more than a
  second wave does, that a tank's cooldowns don't take it through the wave straight ahead, that the Warden's Paean's
  barrier stops Throttle, and when the second tornadoes leave. In the plan: that the client's party list shows the
  seats in the order the cleanses go by (MT, OT, H1, H2, M1, M2, R1, R2); it may sort each role by job.
- No source fixes these strat values, so they are UNVERIFIED picks. Protean 1's spots, the six's Drainage stack, the
  last hand's and the kill's are the guide's drawing; these depart from it or fill what it leaves open, each for
  the margin named, and the margin suite's floors hold them:
  - the main tank 3.9 y from the Liquid whenever it is free to walk, where the guide draws it 7.4 y out ((5.0, 5.5)
    for Drainage, (-0.8, -7.4) for Protean 2's stack): the Liquid walks after a tank more than 7.0 y away;
  - everyone inside r 6 for Cascade 2's cast, where the guide keeps the six stacked at r 7 to 9.4: a new puddle
    reaches in to r 7.4 (the main tank up to r 6.7 while it leads the Liquid back);
  - Protean 2's two stacks on the Liquid's north-south line (H1 5.7 and R2 7.5 y north of it; H2 3.2, M1 3.8, R1
    4.4, M2 5.0 and the off tank 5.6 y south), where the guide scatters them: two narrow bundles of telegraphs;
  - M1 aside at bearing 215 for the telegraph and onto its south bait at 21.3: that bait is inside the south
    bundle;
  - the first set's baits: M2 at bearing 85 (the guide's 91), so R1 beside the east tornado is outside its cone, and
    the off tank 4.0 y west (5.1), farther from the west tornado than H1, which that tornado has to aim at;
  - the second set's baits: R2 4.0 y out at 275 (4.4 at 269) and R1 at 95 (92), so the off tank by the west tornado
    and M2 by the east one clear their cones; the main tank out to 8.5 y at 43 (8.1), so the four that run in are
    nearer by 3 y;
  - every tornado spot 8.4 to 8.5 y from its tornado (8.2 to 8.8), outside its water after the jitter, on bearings
    from it that keep the arena points they had with the ring at 14.5 y, so the run in is no longer and M1's cone, a
    yalm aside, still misses H2: H1 at 17.3 and R2, 10 y out, at 17.8 from the west one, H2 at 273.4 from the middle
    one, R1 at 175.4 from the east one, and for the tornadoes' unseen waves M2 at 8.7 from the east one and the off
    tank at 187.7 from the west one. M1 stands at 80 from the middle one, 16 degrees outside the east tornado's
    telegraph at R1 and with M2 still 30 degrees outside the wave it draws. The off tank leaves for its own at 25.4,
    1.2 s after the melee;
  - the tanks' spots for the last hand, (10.2, -11.9) and (-13.0, 10.8), inside the rim and with the bosses 6 y past
    the form's 15.6 y line;
  - every move's time; the fetch from 17.75 every 0.25 s, to 1.5 y short of either end of the tether; the lead back
    at 6.4, its 0.7 y threshold and its 7.4 y; the cleanses' 11.2, 13.7, 16.2 and 18.7; the stacks' follow every
    0.25 s from 12.25 to 17.75 and its 0.25 y threshold.
- Change bot movement only with `TeaP1LivingLiquidLpduMarginTests` and both human suites green.
  - The rule tests play no strat (`TeaP1LivingLiquidStage` teleports every seat cue by cue; its header has the
    timeline). `TeaP1LivingLiquidLpduAiTests` reads the strat's spots against the stage's on every layout, and the
    fetch from all 21 starts.
  - The margin suite holds every pick by distance, every cone, Sluice and puddle, Drainage and the last hand to
    floors derived from the spots (`MarginSeeds` asks for more runs). The thinnest is the tornadoes' aim, the next
    closest 0.75 y and more behind the baiter. Through every start of the tethers both are on their tanks by 22.5
    (about 21 in the slowest, where the main tank takes the middle one off the off tank before the off tank can
    fetch the west one), both tanks are on their spots at Drainage, and the Liquid is at most 3.5 y off the middle
    then (2.7 y in these runs).
  - The human suites (`TeaP1LivingLiquidProtean1LpduHumanTests`, `...Cascade2LpduHumanTests`, on
    `TeaP1LivingLiquidHuman`) seat a human from the first frame who reads its north off the tornadoes and sets off
    from what a player sees (each telegraph's bar, each unseen set landing, the tethers, Cascade landing, the
    Throttle icons, the palm), the strat's beat and 0, 0.25 or 0.5 s later, walking or sprinting, round the water,
    on every layout. A tank walks into its own tether wherever both start and presses Rampart; a healer presses
    Esuna every 2.5 s; the main tank also plays the guides' 7.4 y spots, dragging the Liquid 1.4 y, and turns it up
    to 20 degrees off south for Protean 1 and off north for Protean 2. In both parts a walking human also stands a
    yalm farther from the Liquid, or a yalm aside, on every spot it baits from, short of the water. Nobody may die,
    but in these cases, each its own test:
    - a tank that never takes its tether (the six die); a healer that never cleanses (two die) or starts three GCDs
      late (one);
    - a healer or a ranged that stands in its own telegraphed wave in Protean 1 without its anti-knockback: thrown
      out of the arena, it dies past the rim, alone;
    - the last hand: either tank that never brings its boss in, and either tank that stops a yalm beside the other
      (everyone, to the palm). A main tank that stops on the middle, the Liquid 6 y short of it but inside the palm's
      6.4 y, loses nobody, nor does an off tank that stops there. An off tank that waits for the glow in the middle is
      shown a fist, with the bosses
      12 to 16 y apart: staying, walking on toward the Liquid, or stepping 8 or 10 y away loses everyone to the fist,
      which needs them more than 16 y apart, and stepping 12 or 14 y away loses nobody;
    - a main tank that never leads the Liquid back onto the middle: nobody, however its tether comes to it (from the
      stack, once the off tank has taken the other one off it, or off the off tank), with the Liquid a yalm and a
      half off, or 2.2 y for one that takes its tether by its tornado. One that leads it back 2 to 7 s late loses
      nobody either; that is played from the stack's starts alone;
    - a main tank that never turns the Liquid and waits for the bar where the start put it. In Protean 1 the Liquid's
      own wave throws it down the Liquid's facing, where the first set's wave straight ahead kills it; the Sluice
      that drops under it and the cone that goes to another in its place cost three more. In Protean 2 the Liquid
      faces any eighth of the second frame, and whoever's spot is in its face as either set goes off dies of that
      set's wave straight ahead, and whoever then draws a wave too many of a second wave: nobody at the open
      quarter; itself and M2 at 45; M2 and R1 at 90; M1 at 135, walking through it to its tornado, and with it the
      four in the middle; M1 and H2 at 180; M1, H2 on its edge and the main tank at 225; the off tank and R2 at 270;
      H1, R2 and both tanks at 315;
    - the run in walked 0.5 s late: R1 from its spot or a yalm farther out and H2 from a yalm farther out are still
      farther from the Liquid than the main tank as the second set goes off (the main tank dies; 0.25 s late they
      are in time); R1 from a yalm aside is in time on some rolls; and R2 from a yalm aside is still on its way in,
      along H1's wave, on a few (both die).
- Change a rule, a roll or a press only with the strat-free tests green: `TeaP1LivingLiquidScenarioTests` (each rule,
  one mistake at a time, and each part on its own), `TeaP1LivingLiquidTankTests` (when a boss stands and when it
  walks, the facing lock, the cleaves, a tank's cooldown under Drainage), `TeaP1LivingLiquidThrottleTests` (a human's
  cleanses), `TeaP1LivingLiquidStateTests` (the rolls and the settings), `TeaP1LivingLiquidActionsTests` (each attack
  alone), `TeaPressesTests`, `TeaP1LivingLiquidSecondRunTests` (one scenario instance plays every run of a session,
  and `Run` replaces the listener and the piece) and `TeaP1LivingLiquidHelperBudgetTests`;
  `TeaP1LivingLiquidPlanTests` for the plan, and `TeaP1LivingLiquidChatTests` for what a run says in chat. A change
  to a shared piece also needs its own tests green (`TeaPressesTests`, `TeaBossTests`, `TeaLiquidRageTests`,
  `TeaPartyTests`), and, P1 being meant to play on as it did, the seed pins of `TeaP1LivingLiquidHandoverTests`.
- The gate's buckets are `tea-p1-pull-human`, `tea-p1-protean-human`, `tea-p1-cascade-human` and `tea-p1-liquid`
  (the rest of the scenario's tests). The soak filter is
  `FullyQualifiedName~ScenarioCatalogTests&Name~Alexander&Name~Living&Name~Liquid`; it plays the whole fight from
  the pull, and `TeaP1LivingLiquidHandoverTests` plays each later start. A hand-run filter that selects more than
  2000 tests makes the NUnit adapter run the whole assembly: add `-- NUnit.AssemblySelectLimit=1000000` to a filter
  as wide as `FullyQualifiedName~Tea`, as `tools\test.ps1` does for every shard.
