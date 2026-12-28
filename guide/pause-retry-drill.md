# Pause, Retry and Drill

## Pause
`/noirmech pause|resume|toggle` and the Pause/Resume button of the bar and the run bar toggle `Game.UserPaused` through
`Game.Pause`/`Resume`/`TogglePause` (all via `Framework.Run`). The button shows while a run is live, and on one that has
ended for as long as it can still be paused; the window's status reads Paused.
- Refused with a chat line (`Game.PauseRefusal`) when there is no run, in a multiplayer session (only `Local`
  runs pause), or during the death freeze (`Paused`). Redundant requests do nothing. A run that has ended still
  pauses, from the button or the command, and Drill waits the pause out (Retry and Drill).
- While halted (`IsHalted` = user pause or death freeze) the scheduler, children and `IScenario.Tick` don't
  run. In Local runs `SimWorld.BeginHalt`/`HoldHalted`/`EndHalt` hold the scene: `SimCast` writes the native
  cast time back every frame (near the end it holds 0.45s short so the omen stays drawn), statuses are resent so
  their timers stand still, bots and NPCs get one settle move to where the sim stopped them, and
  `ActorFreeze` stops the animations of every enemy and doppel (never the local player). Both halts hold the
  scene; only the user pause also locks the player. A halted run gets no `SimWorld.Tick`, so upstream's sim events
  (`IWorldEventListener`) queue nothing new and reach the scenario after the resume.
- The player can walk, unless a status holds them (the death freeze lets a `Rooted` one go), but not act (`ILocalPlayerInput.ActionsBlocked` in the UseAction detours); auto-attacks
  stop. `UserActions` skips handler timers except those with `RunsWhilePaused` (`CastInterruptHandler`). On
  resume the player's activity is sampled before any event runs; standing outside the arena ring kills on the
  first resumed tick.
- `ActorFreeze` hooks the engine's animation-speed recompute. The hook is created on the first freeze and
  enabled only while its entity-id set is non-empty; its signature is optional, so a miss just leaves actors
  animating.
- A paused run doesn't count toward the streak. Known gaps: knockbacks and carries finish during the pause,
  BGM runs on, short head-marker VFX can expire, and GCD and cooldowns keep running.
- `tests/AnoMech.Tests/Core/Game/GamePauseTests.cs` covers this headlessly.

## Retry and Drill
`Core/Game/RollReplay.cs`, owned by upstream's `PracticeLoop` (`Plugin.Practice.Rolls`), which reports each run's
start to it, and its end while Drill is on. `MainWindow.RunControls.cs` draws both.
- Auto-restart rolls fresh. Upstream's `Game.EnterAndStart` draws no seed before a zone-in since v0.5.2.0 (the party's
  ring is no longer jittered), so `RunStarted` reports the params as asked and a run without a seed draws a fresh one
  as it starts, after a Start from the inn too; NoirMech's own fix for a drawn seed sticking (`StartScenarioNow`'s
  `asked`) went with the merge. A seed the player asked for (the debug build's Seed field) still repeats.
- `RollReplay.Last` is the last local run as it played (`PlayedRun`): `Fresh`, what it started from; `AsPlayed`, the
  same with the seed it played (`World.Rng.Seed` at `RunStarted`) and the player's seat pinned, Solo kept; `Settings`,
  its scenario's overrides as `ScenarioSettingsSync` serialized them as it started. `Replay()` puts those settings
  back on the scenario, where its panel shows them, but Start from, which keeps the part picked now
  (`StartFromSetting.PutBackKeepingThePick`), so a roll can be played again from another part, which the run bar's
  picker is for (a reading of the user's ask for it, 2026-12-18); it returns a copy of `AsPlayed` that `RunStarted` hands back by
  reference, which makes the run a replay (`Replaying`). A fresh roll after a replay starts from its `Fresh`.
- Retry: "Retry this roll" beside Start (or Stop and Pause during a run), `/noirmech retry` and `/noir retry`, in
  `RunController.Retry.cs`. `RetryRefusal` refuses, with a chat line from the command and as the button's tooltip:
  first while AnoMech is loaded, then for an install from elsewhere than NoirMech's repository (Install source), then
  in a multiplayer session or stay, with no local run yet this session, in another zone's stay, and wherever Start
  would, asking `StartRefusal` with the last run's selection.
- Retry puts the run's settings back before it starts, so a conflict in the live settings refuses it only when they
  are the run's own (`StartRefusal`'s `checkSettings`). `Retry` asks `StartRefusal` again once `Replay()` has put them
  back, so a conflict they don't fix (the P6 Gauntlet's module check) still refuses before anything zones in, and
  leaves the run's settings in place. It ends Sprint, Peloton and Smudge (`ZoneControl.EndSpeedBuffs`) before its
  start gate, as upstream's Start does, starts through `EnterAndStart` as Start does, zoning in from the inn and
  waiting out a settle, and the window first selects the retried scenario.
- Drill (beside Auto-restart, in every build; forced off in a session): a run in which anyone died plays its roll
  again 3 s after it freezes (`RollReplay.FreezeHoldSeconds`), so the player sees the frozen scene, or, when godmode
  kept everyone up, as soon as it ends; a run upstream's `SimWorld.Fail` failed without a freeze plays again 3 s
  after it ends (`CompletedFailed`, which raises no `RunFinished`, and `DrillReplays` counts it); a clean run moves on
  to a fresh roll. Deaths switch Auto-restart off but not Drill, and with Drill on Drill makes the restart. A run
  stopped before it froze isn't played again.
- The freeze is polled: `Rolls.Tick` runs after `Game.Tick` in `Plugin.OnFrameworkUpdate` and counts the hold on the
  frame's own seconds, since the sim's clock stands still through the freeze. Drill ticked on during a freeze replays
  3 s after the tick. Whatever ends or replaces the frozen run within the 3 s drops the replay (Stop or Reset, Start,
  Retry, Leave, the zone going away), and so does ticking Drill off; Pause is refused through the freeze. A run that
  ended failed still takes the user's pause (the button or the command), which drops the count too: its roll
  plays again 3 s after the resume, so nothing restarts a paused run (a halted run raises no `RunFinished` either).
- A replayed roll (Retry, or Drill's repeat) doesn't add to the streak; a death still resets it.
- `PracticeLoopTests` and `RollReplayTests` play runs back to back on a `TimelineScenario`
  (`tests/AnoMech.Tests/Support/PracticeRun.cs`), Drill in a host's stay included; `RunControllerRetryTests` covers
  Retry's refusals and their chat lines. `ZoneControl.StartBlockedReason` can't pass headless (it reads "not logged
  in"), so no test reaches Retry's second ask, after the settings are back.
