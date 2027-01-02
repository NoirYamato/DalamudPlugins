# Shared pieces and traps

Where to read about what more than one fight or feature needs. Each line only points: the file named has the rules. Paths
are under `guide/`. What isn't here is found by searching `guide/` for the name.

## Casts, areas and hits
- `Floor`, `TimedLine`, `PressTarget`, `OnlyThose`, `SimEnemy.Cast`'s `secondsLeft`: `upstream-changes.md`. `CastSpec.Interruptible`: `dsr/p1.md`.
- `SpawnedHelperPool`, TEA P1's alone now (new casts go from the zone's own pool): `merging.md`.
- `HelperCast`, `ExaflareLane`, `BaitedPuddles`, `Verdicts`, `PartyLimitBreakCast`, `EnemyActionTimes`:
  listed in `upstream-changes.md` under TOP P6 and used well beyond it; `Verdicts` and `PartyLimitBreakCast` are described in `top/p6.md`.
- `CastSpec.Rotation` against `AreaSpec.Rotation`, `AreaSpec.StartsBehind`, `AttachLockonVfx`, `ShowVfx`: `what-the-client-needs.md`.
- `UpToTheTarget` (a charge that stops at its target), `EnemyActionEffects.PushAlong` (a wind): `four-player.md`. `PushAwayFromLine` (a knockback away from a line): `upstream-changes.md`.
- `TeaBossCone` (a boss's cone at a player, and the animation lock each shot leaves), `TeaParty`, `TeaLiquidRage`: `tea/shared.md`.
- `TeaPlaints`, `TeaTankShare` (a buster shared round one point): `tea/p4.md`.
- `SimCast.NativeCast`, a bar that decides nothing: `tea/p3.md`.
- `ImpactDelay` counts from the bar's end, 0.3 s before the ActionEffect: `dsr/shared.md`.
- `atImpact`, `statusParam`, `FindStatus`, `ExclusionGroup`, `originator`, `ActionResolved`, `FormName`, as v0.5.3.0's engine has them: `merging.md`.
- `VulnSpec.Protections`, an invulnerability that outranks a lethal vulnerability: `dmu/p5.md`.
- `Scenarios/Mistakes.cs` and `JustStruck`, a mistake that is lived through: `ass/gladiator.md`; DSR's `DsrMistakes`: `dsr/shared.md`.

## Bosses, actors and the arena
- `BossAutoAttacks`, the swing timer of UWU, FRU P1 to P3, TEA P1 and P2, TOP P3 and most four-player fights: `uwu/p1.md`.
- `TeaBoss` (walk, held facing, Provoke, warps): `tea/shared.md`, its warps in `tea/p4.md`. `UmadBoss` (stances): `dmu/p3.md`.
- `EnemySpawnConfig.PartOf`, an enemy that is a part of a boss: `tfv/quantum-40.md`, `tea/p2-verdict.md`.
- `SimNpc.ShowHealth`, a health bar in a sim that holds no health: `dsr/shared.md`.
- `Warps.Play`, `Warps.OnceThere`, `HiddenUntilShown`: `what-the-client-needs.md`. `SpawnedAheadOfItsShow`: `tea/p4.md`.
- `ModelCharaId.Unseen`, for a caster nobody may see (`InvisibleHelper` hides no model): `ucob/shared.md`.
- `SimEventObject.FadeAway`, `BurnOut`, `PlayBeat`: `what-the-client-needs.md`. Spawn arguments to try for a puddle that draws nothing: `tea/p2-missile-command.md`.
- `UwuLight` (a fallen primal's light) and `UwuUtils.ChargeOrAwaken`: `uwu/p1.md`. Neurolinks, twisters, Liquid Hell and hatches: `ucob/p1.md`.
- Weather decides which of the arena's objects show: `ucob/shared.md`, `tea/p4.md`. Turning it mid-run: `UcobZone.TurnTo` (`ucob/shared.md`), `UwuZone.TurnTo` (`uwu/p2.md`).
- `SimWorld.LiftArenaBoundary`, `StopBotKnockbacksAt`: `top/p5.md`. `BossRoom.EdgeKills`, `JoinedRectanglesArena`: `four-player.md`.
- `RoomPortal`, and `ILayoutFunctions.IsShown` and `Hide`, which switch off a level object the client shows by itself: `four-player.md`.
- `IBattleCharaProxy.Appearance`, a copy that looks like its player: `tea/p4.md`.
- `PhaseMusic`, a track on the phase's clock: `dsr/shared.md`; its `ClientsDelay`: `top/p3.md`. `BgmSecondsAtStart`: `tea/p2.md`.
- `NpcYells`, `BattleTalkStyle`: `spoken-lines.md`. `FruBattleTalk`: `fru/p1.md`. `PartyMacros`, a strat's macros in party chat: `dmu/p4.md`.

## Bots and strats
- `ContactTraffic`, the contact planner: `contact-planner.md`; its tests: `tea/p2-chakrams.md`; `Plant`: `tea/p2-verdict.md`; DSR P4 uses it too: `dsr/p4.md`.
- `WalkPlan`: `amr/shishio.md`, and beside `WayRound` in `amt/lone-swordmaster.md`. `UcobP3PuddleMap`: `ucob/p3.md`.
- `NearestClear` is no shared piece: each UWU strat and TFV's has a method of its own by that name; Titan's: `uwu/p3.md`.
- `AiLooks`, `ClearFloor`, `SeatDeal`: `four-player.md`. `AiMove.BySeat` and `Stack`, `PhaseMoves`: `upstream-changes.md`.
- `BotLooks`, the race, face and hair of each seat's stand-in, and `BotWeapons`: `bot-looks.md`.
- `BotAttacks`, the bots' rotations for show, with `HoldFire`, `Spares` and `First` for a fight's rules: `bot-rotations.md`.
- `UmadBots`, which walks every bot to where its strat wants it each tick: how it drives them is in `dmu/p1.md`.
- `ForcedMarch`: `four-player.md`, with `atItsPace` in `aai/lala.md`; walking a human's client through a march: `tea/p4-final-word.md`;
  ending a walk the client was ordered onto: `starting-and-leaving.md`.
- `Automarks`, the signs of a raid's automarker, and `SignLog`: `top/p3.md`. The Automarkers setting: `upstream-changes-engine.md`.
- `FruLpdu` (waymarks, spread clock, colour pairs, light parties, which tank presses or takes what by job): `fru/p1.md`.
- A human walks at 6 y/s and a bot at 6.5 y/s: `uwu/p3.md`. A human's guessed walk, and how far ahead to look: `amr/shishio.md`.

## Presses, tanks and limit breaks
- `TopP6LimitBreaks`, the shared gauge and presses: `top/p6.md`. `HeldByLimitBreak`, `HoldForLimitBreak`: `limit-breaks.md`.
- `TankPresses`, a tank's invulnerability or limit break pressed for a seat: `ucob/shared.md`; a tank seat on a job without one: `top/p5.md`.
- `HeardInvulnerabilities`, a human's own: `dsr/shared.md`; a peer's: `dsr/p3.md`.
- `TeaPresses`, anti-knockback, cleanses, Provokes and hits: `tea/shared.md`; `TankLimitBreak3`: `tea/p3.md`. `TfvPresses`, heals and Esuna: `tfv/quantum-40.md`.
- What a press arrives with (`IUserActions.Acted`): when and at whom, `top/p6.md`, a cleanse's target, `tea/p1-living-liquid.md`; its id, `tea/p1-limit-cut.md`.
- `MinMit`, whom it is asked of: `ucob/p5.md`, `top/p6.md`. `TeaParty.ShortOfMitigation`: `tea/shared.md`.
- How the sim judges moving and standing still: `tea/p4-final-word.md`.
- `ActionLock`, `SyncedTankCooldowns` (what a cooldown gives in a synced duty), `GaugeTimer`, and `OwnActionsClient`, which plays a job's own presses in a test: `own-actions.md`.

## Settings and the menu
- What a settings row must survive to be kept and sent, and renaming or folding an entry (`ScenarioRenames`): `setup-memory.md`.
- `SettingsConflicts`, a Start refused on settings a scenario can't play: `top/p6.md`.
- `IStartsFromAPart`, `StartFromPick`: `start-from.md`. A part enum's numbers are what kept setups hold: `fru/p3.md`.
- Changing a config default for saved configs (`NoirMechVersion`), `SettingsGrid`: `interface.md`.
- Every way to start or refuse a run (`StartRefusal`, `StartBlockedReason`): `beside-anomech.md`.
- A first start's wait for its arena (`FirstStart`, `ArenaLoad`, `IZoneControl.HasLoaded`), the real party's news during a stay
  (`PartyWatch`, `ProtocolReceiver`), the client's return prompt after a death (`ReturnPrompt`): `starting-and-leaving.md`.

## Traps
- What is sent to an actor the client doesn't have yet is lost: `what-the-client-needs.md`.
- A bot's model may face its target while `Rotation` says otherwise, and may cast while `IsCasting` is false: `bot-rotations.md`.
- A model shows a turn a moment late, so turn a boss 0.1 s ahead of an instant hit: `tea/p1-limit-cut.md`, `tea/p2-super-jump.md`, `fru/p2.md`.
- A helper's cone is drawn along the helper's own facing: `fru/p1.md`. Its unseen model shows no firing animation: `fru/p2.md`.
- A cone from an unseen helper reaches less far than the same cone from the boss: `tea/p2-super-jump.md`.
- A phase that sets no weather keeps the last run's: `tea/p1-limit-cut.md`. A weather the zone's table lacks leaves the arena undrawn: `fru/p1.md`.
- One scenario instance plays every run of a session, and a press listener outlives its run: `ucob/shared.md`, `tea/p1-limit-cut.md`, `tea/p1-pull.md`.
- New rolls come from `rng.Fork`, or every later roll of a seed shifts: `tea/p1-living-liquid.md`.
- A status that runs out is gone before an event at its end, and events of one time fire in the order they were added: `tea/p1-living-liquid.md`.
- Schedule what reads a cast's result from that cast's own event, since a long frame can reorder them: `tea/p2.md`, `tea/p2-super-jump.md`.
- Schedule a mechanic's clean-up from its bar, not from its check, for godmode: `tea/p2-verdict.md`. Past the rim in godmode: `tea/p1-limit-cut.md`.
- A pause hides an omen shown late in its cast: `top/p4.md`. A bot inside an obstacle is pushed off its line: `tea/p2-verdict.md`.
- A fight's own Bind may hold nobody in the sim: `amr/moko.md`; `SimOnlyStatus.Held` and `Rooted`: `four-player.md`. Heavy: `tea/p2-missile-command.md`.
- A deferred `MoveTo` can't be cancelled: `strat-timing.md`, `testing.md` (`StratLintTests`).
- An action whose sheet row has no Omen draws nothing on the floor, in the game too: `uwu/p3.md`, `dsr/p1.md`. One lent by another row: `tea/p4-alpha.md`.
- Merging upstream: TOP P5 Delta's replay fields, `top/p5.md`; UCoB's files, `ucob/p5.md`. NoirMech's copies of upstream's
  timelines and strats merge clean and stay old when upstream changes the original, so compare them by hand: FRU's drills in P2
  to P5 (`fru/p2.md` to `fru/p5.md`), TOP P5 Omega's strat (`top/p5.md`), TOP P6's Cosmo Arrow 2 (`top/p6.md`).

## Tests
- `TimelineRun`, `ScenarioRun`, `NegativeRun`: listed in `upstream-changes.md`. `TimelineScenario`, `PracticeRun`: in `upstream-changes-engine.md`. What fails a run: `testing.md`.
- `ShownEnemiesTests`, `SentBeforeItLandsTests`: `what-the-client-needs.md`. `SpokenLinesTests`: `spoken-lines.md`. `StartFromTests`: `start-from.md`.
- `FakeUserActions.Act`, a human's presses in a headless run: `top/p6.md`. `FakePlayerPresses`: `tea/p4-final-word.md`. `UmadPlayed`: `dmu/p1.md`.
- `TeaP2BjccHuman`, a scripted human walking a whole phase: `tea/p2-super-jump.md`. A host's session with bot peers: `dsr/p3.md`.
- A filter that picks more than 2000 tests runs the whole assembly: `tea/p1-living-liquid.md`.
- A failed seed: its `summary.txt`, in the folder the failure names, holds the replay command (`ScenarioCatalogTests.ReplayFromParameters`).
  It rolls the player's seat from the seed, and leaves out what the failing test set itself: a seat, pinned rolls, pauses, a scripted
  human. Known flakes: `testing.md`.
- Tests a change to TEA's shared pieces needs: `tea/p2.md`, `tea/p3.md`, `tea/p4.md`.

## Reading logs
- When a player died, how exact positions are, and that logs are never copied: `pull-logs.md`.
- ACT's two clocks, how late a spawn shows, `SimSource`'s anchored lines: `pull-logs-tea.md`. Which hit killed (`LethalHits`): `pull-logs.md`.
- Public clears' clock, and a measure of a boss's swings (each stretch's first and the beat): `pull-logs-ucob.md`.
- Take auto-attacks from one clear's whole chain, and a bar's logged target with care: `aai/ketuduke.md`.
