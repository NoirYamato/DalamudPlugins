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
- An item has no packet and locks for the usual 0.6 s (`ActionLock.OfItem`), potions too.

## Which level an action follows
- The zone load syncs the player down to the duty's level (`LevelSync`), and with it the buttons: 70 in UCoB and UWU, 80 in TEA,
  90 in DSR, TOP, ASS, AMR and AAI, 100 in the rest. `ActionLevel.OfPlayer` is that level.
- So what an action opens has to exist there. In `JobActions`, `Unlocks(id, ...)` gives something from the level of the action it
  opens, `Before(id, ...)` what the action gave until then (Gluttony's Soul Reaver), `FromLevel` a trait's part. A lower button is
  an action of its own and needs its own row (Hakaze beside Gyofu, Summon Ifrit beside Ifrit II).
- `ActionLevel.InDuty` is the same for a bot, which has no client. `SyncedTankCooldowns` holds the older form of each tank
  cooldown by the level its trait comes at, under both the old id and the one it upgrades into: the 30% ones below 92, the short
  ones below 82 and Sheltron's 4 s below 74, Reprisal's 10 s below 98. `Mitigation` knows them all.
- "Require tank mitigation" sees 30% in those duties. A bar set against LPDU's cooldown sheets has to hold at that: TOP P6's Wild
  Charge asks 0.40 for it, where a warrior's Rampart and Bloodwhetting reach 0.389 at best, and DSR P1's Holy Shield Bash 0.65,
  just under a dark knight's or gunbreaker's whole kit. DSR P3's tether takes every cooldown at once, as the sheet has it. AAI's
  Shocking Abandon asks 0.37, so there the big cooldown needs another beside it. The status ids in a fight's test of such a sheet
  are the duty's level's.
- In TEA no short cooldown but The Blackest Night reaches the 0.2 its busters ask.

## Job gauges
- A state handler writes what the server sends. The client counts a gauge's own timers down by itself, through a pause too:
  `GaugeTimer` keeps the sim's time for what happens at the end and shows it again when the two are half a second apart.
- An element of the Black Mage's lasts until something changes it. The 30 s on its gauge is Enochian's, a Polyglot each time.
- A demi-summon gives the three Arcana and its trance's end moves on to the next one. A summon ends the attunement and the
  Favors the one before left.
- Samurai: each iaijutsu readies its own Tsubame-gaeshi with a status of its own, and the gauge's Kaeshi and its timer are
  Namikiri's alone. Meikyo Shisui counts as the combo met for every step after the first (`PlayerCombo.IsActiveContinuation`).
- `PlayerCombo.ComboForms` holds the steps the sheet doesn't chain: Viper's Reaving Fangs and Maw and Swiftskin's Bite, beside the
  enchanted melee's. An action the sheet marks `PreservesCombo` (Gnashing Fang's route, the Blades, Vicewinder's coils, the
  Generations) has no part in the combo, though some chain in the sheet: it leaves the one under way as it is.
- The client's combo outlives a run, so a scenario's start clears it.
- What a real pull shows and a tooltip reader would miss: Soul Reaver is given afresh, never stacked, and any other weaponskill ends
  it; an Enshroud ends with its last Lemure Shroud; Surging Tempest adds up to 60 s; each Fell Cleave brings Infuriate 5 s closer; a
  song brings its Repertoire with no damage over time on the enemy.
- Arcane Circle's Immortal Sacrifice comes two seconds later, a stack for each living member: in the game each member's next
  action adds one.
- Lightspeed's 2.5 s are taken off in the client's own cast-time question (`CastTimeHandler.AdjustCastTime`), as Dualcast's are.
  UNVERIFIED whether the client would do it by itself with only the status. The answer is the sheet's time less 2.5 s, without the
  player's Spell Speed. Under Swiftcast the client is left its own answer, an instant.
- Ley Lines' haste is a status of its own, Circle of Power, given every 3 s to a player within 3 y of the spot, which Retrace
  moves. UNVERIFIED that the client quickens anything by a haste granted here.
- `OwnActionEffects.cs` holds the effects upstream's `ActionEffect.cs` lacks: the two level wrappers, a buff that adds to its time,
  a recast run on.
- Not played: Tengentsu's Kenki for a hit taken, a Viper's coil window or Generation running out by itself, Enhanced Harpe's cut of
  Hell's Ingress and Egress, Intervention's extra 10% under Rampart or Guardian, and the pages' own lists.

## Tests
- `OwnActionsClient` runs the real module without a game: a job, a level and a duty, the gauge with its countdowns, the combo, a
  press. `JobStateTests`, `SyncedTankCooldownsTests`, `CastTimeTests` and `PlayerComboTests` play on it.
- `JobReplayTests` plays a real pull's presses for seven jobs and compares the gauge and the job's buffs at each step
  (`Replays/<Job>.txt`: times, action ids, gauge bytes, status ids; no names). A buff the game gives with the press itself has to be
  there at once; one that ends or comes by itself may be a little early or late. A job without a replay goes by its tooltips, and
  the replays are level 100 only: what a lower level gives is in `JobStateTests`.
- In-game looks owed: the lock's feel, Tsubame-gaeshi's button, the gems lighting up, a long Astral Fire, Plentiful Harvest,
  Primal Wrath, the codas, Lightspeed's shorter bar, Ley Lines' speed, the 30% cooldowns' icons, and which buttons a level 100
  player has in TOP.

## Credit
The Black Mage's and the Summoner's handlers are adapted from Gauntlet (github.com/Lestoli/Gauntlet), which also gave the idea of
the replays. Animation locks came from SimGym (github.com/K1r0h/SimGym), and several of the gaps were found in it and in AsuMech
(github.com/Asunnya/AsuMech). All three are AGPL-3.0, as NoirMech is.
