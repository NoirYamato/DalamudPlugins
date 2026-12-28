# TEA P2: the Super Jump part

## Rules
- The Super Jump part, on its own clock (t = K - 136.5; the logs put Photon and the punch 0.2 s earlier, within the
  report's 0.25 s, and left them):
  - 0.0 in a run from J Kick the Verdict part's 60.1, the party on the Gavel line-up; a later start here opens on that
    line-up, the bosses where it leaves them, and at 0.5 each boss takes its tank;
  - 2.0 Photon: Cruise Chaser's 3 s bar, cast at nobody so that its end turns him nowhere; it goes out at 5.0 and he
    stands still until 8.1; at 5.36 a helper's hit on each living tank seat, harmless;
  - 9.0 Double Rocket Punch at Brute Justice's target: its bar ends and it is decided at 12.7, and it lands at 13.0; he
    stands still until 15.1;
  - 16.0 Super Jump's 3.9 s bar, from which Brute Justice keeps his spot and facing to the end, whatever his tank does;
    19.6 its bar ends and he picks the player farthest from his centre; 20.2 he is turned to the one he lands on; 20.3
    he lands where that player stands then, or on the farthest living one if it has died, and stays there;
  - 22.5 he is turned to the living player farthest from him; 22.6 Apocalyptic Ray starts, its direction set, and hits
    at 23.22, 24.29, 25.36, 26.43 and 27.5, each killing 0.18 s later, so a seat the fifth hit caught dies at 27.68;
  - 28.3 (K 164.8) both fall. No hit goes out and nothing is decided from then on, but a death a hit dealt before still
    comes (`ADeathARayHitDealtBeforeTheFallStillComesAfterIt`, on the piece). Both have faded out by 29.6, and the run
    ends a second later. Whirlwind 3 and the enrages come after the fall and aren't played.
- Double Rocket Punch is decided as its bar ends, round where the target it was cast at stands then, through
  `TeaTankShare` (TEA P4's Capital Punishment is decided by it too): each player within the sheet's 3 y of that dies
  of the first rule it breaks, a non-tank seat, fewer than two in it, or a human
  tank on a tank's job without 0.2 of mitigation up (`P2Rules.DoubleRocketPunchMitigation`, in
  `Mitigation.Effective`'s terms). The mitigation is asked through `TeaParty.ShortOfMitigation`, as Missile Command's
  mines ask theirs, only with "Require tank mitigation" and "Resolve your own actions" on, as the Gauntlet asks Cosmo
  Dive's and P1 Drainage's: a tank seat's
  human on another job, a bot and a debug-driven player pass. Rampart up as the bar ends is enough; Camouflage,
  Oblation, or what level 80 leaves of Heart of Corundum and Bloodwhetting alone is not. A tank under its invulnerability is spared
  all three and still counts as one of the two. With its target dead by then it decides nothing: its hit still shows
  round where that target fell, and kills nobody. The deaths are dealt through `Verdicts`, so godmode hears of each
  once; its damage shows a second after the bar's end (UNVERIFIED).
- Super Jump's landing kills everyone else within the sheet's 10 y of it at once, a tank under its invulnerability
  too: the death stands in for the fight's throw, by a distance nobody gives, which an invulnerability doesn't stop,
  and an anti-knockback saves nobody here either. The player landed on isn't hurt. A cast at a location never turns
  its caster, so he is turned toward the landing 0.1 s ahead, for his model, which shows a turn a flush late, and
  again as it is cast; it is cast from where he stands, so that the client's action carries both ends of the leap,
  and he is then stood on the spot. Its damage shows 0.98 s after it, as upstream's `TeaActions.SuperJumpHit` shows
  the same hit in P3's Wormhole.
- Apocalyptic Ray goes toward where the living player farthest from him stands as it starts, or the way he faces with
  nobody else alive: the logs aim it there, 0.7 degrees off on a median (n=23), and not at his target, up to 46.7
  degrees off it. Its five hits come from a helper on his spot, so each reaches the sheet's 25 y and the helper's
  half yalm, 25.5 y (cast by him from his own spot it would reach 30.4 y), 45 degrees either side of its line. Each
  kills whoever stands in it as it goes out, but for a tank under its invulnerability, the death showing 0.18 s
  later, as upstream's `TeaActions.ApocalypticRayHit` shows the same hit; a seat on his centre is in it, and godmode
  hears of a seat once for each hit.
- Both bosses fall without dying (`TeaBoss.Leave`): each turns untargetable, leaves the enemy list and fades out.
- Each death's reason states its rule: `NonTankInThePunch`, `PunchTakenAlone` and `PunchWithoutMitigation` (the
  punch), `StoodWhereHeLanded` (the landing), `TeaP2Actions.CaughtInTheRay` (which names neither the ray's aim nor its
  angle) and `TeaZone.WentPastTheRim`.
- The human's own presses decide a tank's cooldowns under the punch, and its invulnerability under the punch and the
  ray: read off its status, which `TeaPresses` adds itself as it hears the press, so it counts with "Resolve your
  own actions" off too, as in P1. The strat presses nothing for anyone in this part.
- The Super Jump part rolls nothing: Photon goes to the tank seats, the punch to his target, Super Jump and the ray to
  the farthest player, each read as the fight plays. No setting is the part's own.

## What the logs settle
- For the Super Jump part the fight settles, in `TeaP2Constants` without a mark, Photon's hits 0.36 s after its release;
  the landing 0.4 s after Super Jump goes out (4.31 s after its cast, n=23); the ray's five hits, the first 0.62 s after
  it starts and the rest 1.07 s apart; that Super Jump lands on the farthest player and the ray goes at the farthest as
  it starts; the landing's and the ray's damage delays are upstream's for the same hits. UNVERIFIED there: the ray's 45
  degrees (it hit players up to 41.8 degrees off its line and missed them from 44.2); the second after which the punch's
  damage shows; Brute Justice's 2.1 s hold after the punch; that two in the punch always live and one alone dies, and
  its 0.2. In the actions and the piece: that Photon 2's "tanks" are the tank seats, not whoever holds the bosses (the
  logs' were both); that a non-tank in the punch dies, and that it kills nobody once its target has died; when Super
  Jump's pick is read, and that the others near the landing die (nobody else was ever hit by it); and when both leave
  (at once here).

## Moves
- The Super Jump part's moves:
  - A later start at Super Jump only: both bosses stood where the line-up leaves them, Brute Justice on (-4.4, -3.9)
    turned to the main tank's spot and Cruise Chaser on (-8.1, 0) turned to the off tank's, and at 0 s every seat, the
    player's included, teleported onto the line-up.
  - 0.5: both tanks to their stack at the west wall, the main tank on (-16.8, -4.5) and the off tank 0.63 y outward of
    it; H1, H2, M1, M2 and R2 south of the bosses, 9.7 y and more from the main tank; R1 alone to the east wall, (18,
    0). Brute Justice comes to rest 7.9 y east of the main tank, and R1 is the farthest from him by 15 y and more.
  - From 9.25 to 12.5, every 0.25 s, the off tank looks for a main tank more than 0.5 y from where the stack was last
    taken and sprints to 0.65 y inside it, toward the middle, so never between it and the rim.
  - 16.5, as Super Jump's bar shows: the five walk west, past the ray's reach from the east wall.
  - From 20.4 to 21.4, every 0.25 s, the landing is looked for, since a long frame can bring it after a single look:
    once he has landed on R1, R1 steps 6.6 y from him, 75 degrees clockwise of the ray's line (to the living player
    farthest from him then, or his facing with nobody else alive), or counter-clockwise when that spot lies past r 19,
    or toward the middle when both do. An
    off tank a look moved walks back to its spot at the west wall once he has landed, unless he landed within 26.5 y of
    that spot, which the ray from there could reach.
  - With bots alone none of the off tank's looks fires, R1 steps on the first look for the landing, and no other look
    moves anyone or draws jitter.
- The stack, the five's spots and R1's bait are the split strat's board, and R1's side spot is the board's, put as a
  rule. A start here opens where a run of the Verdict part on the board's own roll leaves everyone (the Nisi on the
  supports; MT and R2 blue, H1 and R1 purple, H2 and M2 orange, the off tank and M1 green): each damage dealer on its
  colour's place, its support half a yalm north (H1, the off tank) or south (the main tank, H2) of it, Cruise Chaser
  7.5 y west of the off tank, and Brute Justice where the main tank's walk beside the line-up leaves him on most runs
  (the traffic it waits for on its way can leave him up to about 2.6 y off that). No source fixes what follows, all
  UNVERIFIED picks: the off tank's looks, their 0.5 y and its 0.65 y toward the middle, where the board has it outward
  of the main tank, and its way back with its 26.5 y; R1's counter-clockwise step and its step toward the middle; the
  0.15 y jitter, against the default 0.3, of the tanks' stack, R1's bait and step and the off tank's follow and way
  back; every move's time.

## Tests to keep green
- Change the Super Jump part's bot movement only with `TeaP2BjccSuperJumpLpduHumanTests`, `TeaP2BjccLpduMarginTests`
  and `TeaP2BjccLpduAiTests` green.
  - `TeaP2BjccLpduAiTests` reads the strat's spots against the stage's at each cue for every player seat, R1's side
    spot against the run's own landing, the bots-alone moves (those at 0.5, the five's at 16.5 and R1's at 20.4,
    nothing else), the off tank beside a human main tank along the wall, against the rim, at the north wall and on
    (12, -15), each way R1 steps, and R1's step after a long frame.
  - The margin suite measures, with each seat in turn the player's driven as a bot, against floors from the spots with
    every bot anywhere in its jitter, less a frame's walk (`MarginSeeds` asks for more runs): the tanks 1.9 y inside
    the punch and everyone else 6 y outside it; R1 14 y farther from Brute Justice than the next as he picks (the one
    floor a retune of the walk moves: a stop a yalm longer costs about 1.5 y); everyone else 21 y past the landing's
    10 y and 5.5 y past the ray's reach; R1 27 degrees outside the ray's edge and within 0.3 y of its side spot; both
    bosses at rest within 0.1 y past their stops; everyone 1.3 y inside the rim; two helpers at most.
  - The human suite (on `TeaP2BjccHuman`) seats a human from the first frame who sets off from what a player sees (the
    start, the punch's bar, Super Jump's bar, the landing) at the strat's beat and 0, 0.25 or 0.5 s later, walking at
    6 y/s or sprinting walks of 10 y and more at 7.8, on its spots or a yalm off them toward the edge of the rule each
    spot is for. A tank on a tank's job presses Rampart half a second after the punch's bar shows, or, in a run from J
    Kick with Rampart still recasting from the mines (90 s), its job's own long cooldown. It looks before it
    crosses: no step of its own ends within 2.5 y of where the client draws a walking seat it must keep clear of
    (0.2 s of that seat's walk behind its sim spot), and it waits instead; one standing in its way it goes round, 2.5 y
    off, or as far off as its spot lies from that seat when nearer (where its side of one comes within 2.5 y of another,
    as between a planted line's seats, it squeezes through that gap by the touch and half a yalm, and goes round the
    other side only when the gap is closed too), unless a leg walks straight
    through on purpose, and it aims at no point of its way within the touch and half a yalm of one, dropping such a point for the next whether
    the seat stood there as the leg set off or came to stand there later, nor steps within that of one standing where
    its walk ends (the seat it walks onto after its way included), but waits there. It is one record that each part extends
    (`TeaP2BjccHumanPlay`: the seat, its pace, its reaction and its stance; `AHumanFrom` leaves the seat the bots' until
    then, and `LeavesTheGavelLineUpAt` sets its first Super Jump walk off then, ahead of the bots, in a run from an
    earlier part), and it reads its cues off the actors that appear and the casts and hits the client is sent. A leg may
    go by way of points (`Via`) or onto a seat, aimed again at it every 0.25 s (`Onto`); a step into a circle its part
    or its play keeps it out of (`KeepsOutOf`) is not taken;
    a knockback has it until the slide lets go. Nobody may die playing the strat in any seat, nor where a tank or R1
    plays it another way the rules allow: a main tank 4 y along the wall, against the rim at r 19.6 on 285 or 270, at
    the north or south
    wall (r 19.6 on 3 or 177: the off tank's bot comes to it and goes back to the west wall once he has landed), or
    leaving the line-up only as the punch's bar shows; an off tank that sets off only then; a tank that never presses,
    on another job or with "Require tank mitigation" or the module off; one of the five that walks west only once he
    has landed, and H1 never (28.5 y from the landing); R1 that crosses after the punch or as Super Jump's bar shows,
    baits 2 y short of the wall or 3 y along it, or steps the other way or only 5 y. Each loss is its own test and says
    who dies of what:
    - a tank on a tank's job that presses nothing: it alone, of the punch at 12.7;
    - an off tank 4 y from the main tank's spot toward the middle: the main tank's bot, alone in the punch;
    - a tank that leaves the wall for (-4, 0) once the punch has landed: it alone, of the ray's first hit;
    - a main tank that waits on (10, 0) after the punch: it alone, of the landing; R1's bot, both side spots past
      r 19, steps toward the middle and lives;
    - a main tank that takes the punch beside the five on (-11.4, 6.2): H1, the one of them in it;
    - one of the five 1.5 y east of the main tank's spot for the punch: it alone;
    - M1 that never walks west from a yalm east of its spot: it alone, of the ray's first hit;
    - H1 that walks into the middle after the ray's second hit: it alone, of the fourth;
    - R1 that stays where he landed: it alone, of the first hit; R1 that never leaves the line-up: he lands on H1, and
      everyone but R1 dies, six of the landing and H1 of the ray's first hit on his centre (his target dead, the ray
      goes the way he faces); R1 that crosses only half-way, to (4, 1): the seven others, of the first hit;
    - one of the five that baits 3 y from R1's spot, farther from him: R1's bot, of the landing, and the human too, of
      the first hit, unless it steps aside as R1 would.
