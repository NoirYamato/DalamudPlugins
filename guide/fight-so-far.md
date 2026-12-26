# The fight so far

Whatever follows a fight by its actors, a plugin the player runs beside NoirMech, starts at the pull, so it saw nothing in a run
that starts on a later phase. `Core/Game/FightSoFar.cs` shows it what the phases before would have left (the user's ask,
2026-12-24, for TEA and TOP first and then for every fight), and it then takes up the phase the run starts in.
- Each phase before is a `PhaseBefore`: its bosses' stand-ins turn targetable, the pull's for half a second and every later one's
  for a tenth, do what the phase waits for (`Acts`: a bar called off, an action performed on nobody, a status, a change of
  targetable), and leave as they did (`Leaving`: gone on the last point of health, dead, or there to the end). Each step sets the
  next going, so no frame holds two. A fight's phases are its `<Family>FightSoFar.cs`, or in the scenario where there is little
  to say (UWU, DMU).
- Which phases wait for what follows from how the fight tells its phases apart: most by a boss gone, some by casts and hits
  (TEA's Limit Cut, TOP's Blue Screen, DSR's dragons, UCoB's rebirth, FRU's Junction). An `Acts` list is as long as that takes,
  about 3.5 s at most (DSR P7).
- The stand-ins have no model, no name and no place on the enemy list, and stand 60 y beneath the floor. The sim reads nothing of
  them. A performed action has a hit clip alone for its animation (`ShowsNothing`), so nothing of it is seen or heard. DSR P7 also
  sends the director's step for the Dragon King, as the fight does.
- `Again` is the scenario's own actor for a boss the fight sees again (Ifrit in UWU P4), out of reach until its turn; `Second`
  spawns a boss's own actor only once the client has its stand-in, and `Beneath` keeps the stand-in under it (Kefka in DMU P3,
  Nael in UCoB P3), since the first of a kind is taken for the boss. He comes 0.1 s or more into the run then, so what is due
  of him before that has to wait for him (`unsaid` in DMU P3). The phase's own bosses that end the phase before (TEA P3's
  robots, TOP P3's two Omegas, TOP P4's Omega, UWU P4's Titan) show their last point of health with it and are healed.
- Played from every whole phase's own start but the pull's, bar three, and at UWU P4's Suppression, where the fight turns a phase
  too. The three: TOP P6 (what TOP P5 asks takes longer than Cosmo Memory's bar and a debuff on the party), and FRU P4 and UCoB
  P4, which open in the middle of a longer phase. DSR P2 needs nothing. A later part of a phase (Start from) shows none of it:
  the follower would count from the phase's start by the casts of the boss the player is looking at.
- `Throughout`, one there from the pull to the end (TOP's eye), keeps beneath the scenario's own of its kind, so a scenario that
  spawns one ticks its `FightSoFar`: the eye's laser in TOP P2 and P5 is otherwise read from the middle of the arena.
- What it asks of the sim: TOP P4's Omega turns targetable about 1 s into the run rather than at once, 2 s before he shuts
  down, and FRU P3 starts 2.5 s
  before Ultimate Relativity's cast rather than 1, with that bar begun and called off once just before it, in place of Hell's
  Judgment.
- `FightSoFarTests` holds the order, the steps, the acts, the health, the leaving and which starts play it.
- In-game checks owed: that nothing of the stand-ins shows and no key or click targets the one that stands for the half second,
  that the client counts it as targetable by then, that `ShowHealth` reaches the client, that a performed action shows, sounds
  and logs nothing (UNVERIFIED: the animation taken from the header's own field), and FRU P3's bar.
