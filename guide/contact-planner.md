# The bots' contact planner

- The planner, `ContactTraffic` (`Core/Game/Ai/`), is handed `ContactRules`: whom a touch would hand something on
  between (two of different Nisi colours, and everyone from the exits at 53.3), the clearances, 2 y between bots and 3 y
  from a guess of the human, the touch, 1 y, the arena, and the hazards, read as each walk is planned (each lane 3.5 y
  either side of its centre line and each blast 10.5 y round, from 0.5 s before it is decided until then, Spin Crusher's
  cone likewise, and each tornado from its rise at the bots' 7.8 y and 0.35 more, as the navigator steers; a hazard spares
  the seats it names, `Spares`, a set). A look's
  orders go as one batch, planned farthest first, each against the routes planned before it and the human's likely
  walks, sampled every 0.05 s to the last arrival among them: the straight walk when it keeps the clearance from
  everyone it must not meet and stays out of every live hazard, else the earliest clear wait (up to 4 s), lane or corner
  (rings of 3 to 16.5 y, every 15 degrees), walking or sprinting, and with none the least short of those that keep out
  of the touch of every bot it must not meet, else the least short, with a warning (a sum of shortfalls would weigh a
  touch, which hands on or kills, like a shortfall from a clearance); a route a
  later seat of the batch could not plan clear of is planned once more against the batch as planned, and a seat still
  short has the bots on their way that it falls short of plan their walks once more round it, where each finds a clear
  one, and is planned once more itself (their walks were planned before its spot was known). Two spots closer
  than the clearance owe each other only their gap (a human's spot is where any of its guesses ends: where it is sent,
  or where it stands if it stays), a pair already closer only not closing in (under rules that keep apart once apart,
  the Verdict part's, only until the two have drawn the clearance apart: what they carry may change on the way, as a
  third-pass giver whose copy runs out takes its colour back from its partner), and a seat in a live hazard only going no
  deeper; a human is owed at least the touch and half a yalm whatever the gap, so no route ends in its touch, and its
  stay is owed apart from its walks, so that where no route clears the stay, one clear of the walks counts for less. A
  deferred departure carries its seat's order version, so a newer order cancels it. A pass's two (`Follows`,
  `PassesWith`) may meet, and each keeps clear of whoever the other must not meet. The follower, re-aimed every frame
  half the touch short of its partner, walks on while its next step comes within the clearance of no seat it must not
  meet and its walk keeps the room it owes every bot's plan; else it waits where it stands while that keeps the room it
  owes them (a bot planned while it waited was planned round it waiting there, so it never sets off into that bot's walk,
  nor stops in one planned round its own walk); else it takes whichever of the two risks the touch least, warning when
  that falls short of the room. A follower whose seat dies stops where it is, planned standing there, and the bots on
  their way that this falls short of plan theirs once more round it, as they do for a step back. The human is guessed,
  never ordered: walking straight to the strat's next spot for it
  from now to a second late, or sprinting, keeping its heading a while once off its guess (and one walking before the
  strat has given it any spot keeps its heading a while, and may stop anywhere along it), and once it has stood a second
  staying where it stands too, a guess of its own rather than a point anywhere along its way, owed the touch and a
  yalm then; one that leaves a spot it reached heads for the next the strat expects of
  it (`ExpectTheHumanToVisit`, to which a later part's strat adds its own first spots, `ThenExpectTheHumanToVisit`, for a
  human that sets off before that part begins). A bot whose route comes within 2 y of a guess goes round, by a way that
  arrives by the next decision that holds it (each way round may come a little later than the walk it replaces, so a
  human that steps into its guess again and again would otherwise push the bot past that decision), or steps aside,
  2.6 y and more from it, owing the human on its way there only the touch and half a yalm (the touch and a yalm once it
  has stood a second) and kept out of only the hazards live before the human has passed, and back once it can (one the
  planner has not sent anywhere yet back to the spot it stood on,
  an order due there at once), or, finding no clear way back, anyway, early enough to sprint the rest of
  its way before a decision that holds it or a hazard goes live where it stands, and short of the human standing on its
  spot by the touch and a yalm, the bots
  on their way that this way back falls short of planning theirs once more round it, as a batch's do; with no
  decision ahead to hold it, it stops trying once its order is overdue (past its due time and the 1.5 s a route may
  arrive late) and stays where it stepped, so no step back keeps a run going; with neither a clear way on nor a clear
  spot aside, a walking bot keeps its walk, takes the best way on or, unless a decision holds it, stops where it is as
  a step aside: first whichever keeps out of the touch and half a yalm of every bot, then of the guess of the human (a
  human sees a walk coming and may wait for it, a bot keeps to its plan), then the least short. A human whose guessed
  walks have all ended is in a bot's way only while it stands, but from the first moment it does, and one that stops
  within 3 y of its spot has taken its own there, where the watch looks at once for whoever is in its way; no step aside
  starts from 1.5 s before a decision that reads where it stands (`Hold`: the lanes, the blasts, the stacks, the cone
  for the off tank, the tornado's rise for the water's carrier). The debug-driven player's seat is planned as a bot.
  `StandDown` drops every pending move and ends the watch; the Chakrams part's strat stands it down as the part ends
  when Missile Command isn't played, the Missile Command part's as it ends when Verdict isn't, and the Verdict part's
  just after Gavel's clearing, whatever follows. A run that plays several parts keeps one planner: as Missile Command
  begins, the Chakrams part's goes on under that part's rules, and as Verdict begins under Verdict's
  (`GoesOnUnder`), every walk, departure, follow, guess of the human and hold carrying over, so that a bot still on its
  way is planned round as it walks and a human that leaves its last spot of the Chakrams part early is guessed heading
  for its first of Missile Command (`ThenExpectTheHumanToVisit`). `TheHumanHasStoodStillFor` tells a strat whether the
  watch has seen the human stand still for so long, and `TheHumanPassesWith` names the seat the human passes something
  with before the strat sends it there, so the watch never steps that seat aside from the human.
