# The player's own actions

"Resolve your own actions" (`Core/UserActions/`, upstream's) plays the server for the player's own presses: gauges, statuses,
combos, procs, locks. What each job's actions give, and what is missing, is a page a job in `AnoMech/Core/UserActions/docs/`.
This file is what NoirMech added or rewrote there.

## Animation locks
- `ActionLock` holds the lock of every action: 0.6 s, a table of the ones that differ, `LimitBreakLock` for limit breaks
  (`guide/limit-breaks.md`). Those marked UNVERIFIED there were seen in no log. There is no simulated latency: the lock is
  what a player with none would have.
- The client starts a lock of 0.5 s by itself at a press; the resolve's `ActionEffectData` carries the real one, which the
  client takes since the packet names the press (`SourceSequence`).
- A cast's lock is 0.1 s from the end of its bar. The packet carries 0 for it and `ActionEffectHandler` writes the 0.1 into
  `ActionManager.AnimationLock` itself: a plugin that takes latency out of locks reads a small lock in a packet as latency. An
  action queued behind the cast can already have its own lock by then, so the longer of the two stays.

## Which level an action follows
- `ActionLevel.OfPlayer`, the player's own, for what an action unlocks (`Unlocks` in `JobActions`, the handlers): the sim doesn't
  sync the buttons, so a level 100 player in TOP presses level 100 ones.
- `ActionLevel.InDuty`, the duty's, for how strong a tank's cooldown is. `SyncedTankCooldowns` holds the older form of each by
  the level its trait comes at, under both the old id and the one it upgrades into: the 30% ones below 92 (UCoB, UWU, TEA,
  DSR, TOP), the short ones below 82 and Sheltron's 4 s below 74, Reprisal's 10 s below 98. `Mitigation` knows them all.
- So "Require tank mitigation" sees 30% in those five fights. A bar set against LPDU's cooldown sheets has to hold at that:
  TOP P6's Wild Charge asks 0.365 and DSR P1's Holy Shield Bash 0.66 for it, and DSR P3's tether takes every cooldown at once,
  as the sheet has it. The status ids in a fight's test of such a sheet are the duty's level's.
- In TEA no short cooldown but The Blackest Night reaches the 0.2 its busters ask.

## Job gauges
- A state handler writes what the server sends. The client counts a gauge's own timers down by itself, through a pause too:
  `GaugeTimer` keeps the sim's time for what happens at the end and shows it again when the two are half a second apart.
- An element of the Black Mage's lasts until something changes it. The 30 s on its gauge is Enochian's, a Polyglot each time.
- A demi-summon gives the three Arcana and its trance's end moves on to the next one. A summon ends the attunement and the
  Favors the one before left.
- Samurai: each iaijutsu readies its own Tsubame-gaeshi with a status of its own, and the gauge's Kaeshi and its timer are
  Namikiri's alone. Meikyo Shisui counts as the combo met for every step after the first (`PlayerCombo.IsActiveContinuation`).
- `PlayerCombo.ComboForms` holds the starters the sheet doesn't chain: Viper's Reaving Fangs and Maw beside the enchanted
  melee's.
- Arcane Circle's Immortal Sacrifice comes two seconds later, a stack for each living member: in the game each member's next
  action adds one.
- Lightspeed's 2.5 s are taken off in the client's own cast-time question (`CastTimeHandler.AdjustCastTime`), as Dualcast's are.
  UNVERIFIED whether the client would do it by itself with only the status.
- Not played: Tengentsu's Kenki for a hit taken, the time a Viper's coil window or Generation runs out by itself, and the
  pages' own lists.

## Tests
- `OwnActionsClient` runs the real module without a game: a job, a level and a duty, the gauge with its countdowns, the combo, a
  press. `JobStateTests`, `SyncedTankCooldownsTests`, `CastTimeTests` and `PlayerComboTests` play on it.
- `JobReplayTests` plays a real pull's presses for seven jobs and compares the gauge and the job's buffs at each step
  (`Replays/<Job>.txt`: times, action ids, gauge bytes, status ids; no names). A job without one goes by its tooltips.
- In-game looks owed: the lock's feel, Tsubame-gaeshi's button, the gems lighting up, a long Astral Fire, Plentiful Harvest,
  Primal Wrath, the codas, Lightspeed's shorter bar, the 30% cooldowns' icons.

## Credit
The Black Mage's and the Summoner's handlers are adapted from Gauntlet (github.com/Lestoli/Gauntlet), which also gave the idea of
the replays. Animation locks came from SimGym (github.com/K1r0h/SimGym), and several of the gaps were found in it and in AsuMech
(github.com/Asunnya/AsuMech). All three are AGPL-3.0, as NoirMech is.
