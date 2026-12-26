# Limit breaks' lock

Whoever uses a limit break, bot or human, stands still and does nothing else through its cast bar and the animation lock
after it, in every fight. `LimitBreakLock.Seconds` holds the locks by action; they start as the bar ends:

| Limit break 3 | bar | lock | in all |
|---|---|---|---|
| healer | 2.0 s | 8.1 s | 10.1 s |
| caster | 4.5 s | 8.1 s | 12.6 s |
| melee, physical ranged | 4.5 s | 3.7 s | 8.2 s |
| tank | none | 3.86 s | 3.86 s |

- Limit breaks 1 and 2: tank 1.93 and 3.86 s, melee 3.86 and 3.86, caster 3.1 and 5.1, healer 2.1 and 5.13, physical
  ranged 3.1 and 3.1. The ACT logs, public clears and akhmorning's table agree on every limit break 3; not every 1 and 2
  was seen, and those stand on the table.
- `SimCharacter.HoldForLimitBreak` is the hold. A held bot's walk waits and sets off as the hold ends, and a Sprint it was
  told to press waits with it (`SimPartyNpc`). A forced move still takes it along, and death lets go.
- Who starts it: `PartyLimitBreakCast` for a press the run makes (the bar and the lock; a cancelled bar lets go),
  `SimPartyNpc.UseAction` for a tank's from a strat, and `ScenarioSession` for a human's, from the resolve on, since their
  own client plays the bar (the host's from `IUserActions.Acted`, a peer's from `SimParty.ActedElsewhere`).
- What ends it early: a pause lets the player walk and keeps the rest of the lock for the resume (`SimPlayer.BeginHalt`),
  the freeze after a death lets every human go for good (one heard from a peer in it holds nobody), and a run's end lets
  everyone go, which the host tells its peers before the end goes out. A start and the way back to the inn also clear the
  client's own `ActionManager.AnimationLock`, which a limit break's resolve sets and which would outlast the run
  (`ResetHandler`, `ZoneControl`'s `RestoreClientCounters`).
- The client is told too: the resolve carries the lock, and 0x48's third parameter is the lock in tenths of a second less
  one (UNVERIFIED for limit breaks 1 and 2 but the tanks'). UNVERIFIED whether the client roots its player through a limit
  break's lock by itself, so the hold sets the conditions `SimPlayer` sets for a lock.
- A strat must not need a seat elsewhere before its lock is over. A new press is timed by the table, and a test that walks a
  human or reads a bot's spot asks `HeldByLimitBreak` first.
- `LimitBreakLockTests`: each lock, the walk and the Sprint that wait, the forced move, death, a cancelled bar and a human's
  own press.
- In-game checks owed: a bot's animation playing out where it stands.
