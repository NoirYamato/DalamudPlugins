# Merging AnoMech's next release

`powershell -ExecutionPolicy Bypass -File tools\upstream-check.ps1 [-Ref <tag>] [-Base <commit>]` (default
`upstream/master`) previews a merge without making one: the files that would conflict, and NoirMech's own lines
(changed or added since the AnoMech commit last merged) that use a declaration the ref deletes. Its base defaults to
the merge base of HEAD and the ref, v0.5.3.0 (`75bbf5e`) for any ref that contains it, which is also the newest tag
HEAD contains (`-Base v0.5.3.0` says so outright). It greps, so also build and test a trial merge in a throwaway
detached worktree.
- Conflicts come wherever upstream edits, after v0.5.3.0, the NoirMech lines in its files (the lists in
  `guide/upstream-changes.md` and `guide/upstream-changes-engine.md`). The v0.5.3.0 merge settled its twenty so, the record
  for the next:
  - `Configuration.cs`, `EnemyActionEffect.cs`, `ScenarioSession.cs`, `SimStatus.cs`, `MainWindow.cs` and
    `FakeCharacter.cs`: both sides. NoirMech's `PushFromTarget` and `PushAwayFromLine` beside upstream's `Gaze` with an
    `onFail`; upstream's "(Solo)" condition and `FailureSettled` with `Plugin.DisplayName`; NoirMech's `ShowsTimer`
    beside upstream's `replaces` and `listed`; Drill's row after upstream's auto-restart tooltip; NoirMech's per-slot
    timers on upstream's `StatusSlots`;
  - `PracticeLoop.cs`: NoirMech's streak rule and Drill, with upstream's new `RunFailed` heard by `OnRunFailed`, which
    leaves the restart to Drill while Drill is on;
  - `ScenarioCatalog.cs`: NoirMech's list, with upstream's four new DSR drills after its P3 (since folded into its own
    phases);
  - `TopP2PartySynergyScenario.cs`: upstream's `Run_*(solo)` calls and its own solo Spotlight skip, NoirMech's `??=`
    spawns; `TopP5OmegaScenario.cs`: upstream's spawn when Omega isn't already up, NoirMech's fields and Dynamis pin;
    `TopP5SigmaScenario.cs`, `UmadP3LimitCutScenario.cs` and `DsrP3NidhoggScenario.cs`: NoirMech's, the last without
    `PlacePlayersInCenter` (upstream now spawns the player at `DutyInitData.PlayerSpawn`);
  - `TopActions.cs`: the lasers' `atImpact`; `UwuActions.cs`: Inferno Howl on NoirMech's lock with upstream's Searing
    Wind, Geocrush on `JumpLethalWithin`, the woken Landslide sparing the gaoled; `UmadActions.cs`: both sides;
  - `UmadP3BlackHoleScenario.cs` and `UmadP4KefkaSaysScenario.cs`: NoirMech's clocks with upstream's new actions
    (`KefkaRest`, `KefkaUnrest`, `ManaCharge`); `UmadP3BlackHoleScenarioObjects.cs` and
    `UmadP1TeleTrouncingScenarioTests.cs`: upstream's.
- The v0.5.2.0 merge settled its five so:
  - `Game.cs`: v0.5.2.0's `EnterAndStart`, which draws no seed before a zone-in now that the party's ring is no longer
    jittered, so `RunStarted` hands on the params as asked by itself and NoirMech's `asked` went; NoirMech's pause,
    holds and fall check (`!UserPaused`) stay (its fixed wait after a zone-in has since gone,
    `guide/starting-and-leaving.md`);
  - `GamePackets.cs` and `PacketReplay.cs`: v0.5.2.0's, whose `SpawnNpcPacket` carries the spawn's `AnimationState`
    itself, as NoirMech's did (`PacketRecorder.cs` merged clean on the same line);
  - `ScenarioCatalog.cs`: upstream's DSR P3 Nidhogg after TOP, where upstream puts it, with TEA still last and
    without upstream's I1 Limit Cut;
  - `TeaZone.cs`: upstream's zone on its `CircleArena`, with NoirMech's P1 and P2 phases, EU preset first and rim
    reason.
- The bd24935 merge settled its twelve so:
  - `Game.cs`: upstream's `TickZoneLoad` first, then NoirMech's fall check (`!UserPaused`);
  - `ScenarioSession.cs` and `SimWorld.cs`: both sides, the pause's members and halt methods beside upstream's
    `Issues`, `Ended` and `SimEvents`;
  - `LocalPlayerInputHooks.cs`: the `ActionsBlocked` return first, ahead of upstream's `GetAdjustedActionId` line;
  - `MainWindow.cs`: upstream's run controls, title (`Title(failed)`, set every frame) and status (`RunStatus`), with
    NoirMech's Pause beside the solo Stop, Retry after the start buttons, `PausedTitle` over upstream's title and a
    Paused status; upstream's Failed covers NoirMech's Frozen;
  - `TopP2PartySynergyScenario.cs`: upstream's side of both hunks, with the solo skip in its `Run_Spotlight`.
    Resolve the conflicts, not the file: `AiStrats` (LPDU first) merges clean, and upstream's whole file would put
    its NA strat back at index 0;
  - `TopP5DeltaAi.cs`: upstream's `virtual` `Name` and NoirMech's `Group => "NA"`; `TopP5DeltaScenario.cs`: LPDU,
    Standard, Tuufless;
  - `ScenarioCatalog.cs`: TEA last, without upstream's I1 Limit Cut; `TeaZone.cs`, which both sides added:
    upstream's file with NoirMech's P1 phase (and P2's beside it), EU preset first and rim reason;
  - `README.md`: NoirMech's blocks with upstream's credits; `ScenarioRun.cs`: NoirMech's catalog-less construction,
    `RunUntilStopped` and `probe.Stopped` beside upstream's four-argument `PartyMemberKilled`, `MechanicFailed`,
    `HelperPoolExhausted` and `CompletedFailed`.
- What v0.5.3.0's engine changed under scenarios that still compiled or needed only a rename, each found by a failing
  test and worth looking for in any code written before it:
  - `DamageDelay` is `ImpactDelay`, `delayToEffectResult` is `atImpact` (in effect at once, its full time from when it
    shows) and `AddStatusParam` is `AddStatus` with a `statusParam`. A status holds its param apart from its stacks: a
    status that doesn't stack reads `Stacks` 1 and keeps the rest (Heavy's 40) in `StatusParam`, and a `statusParam` on
    one that stacks adds that many;
  - `FindStatus` and `HasStatus` find a status only by its own source (none unless given), and a status takes the place of
    one in its `ExclusionGroup`;
  - a cast with neither target nor place goes at its caster, and a single-target one then hits it: name whoever a pulse
    comes from as its `originator` (UWU's Searing Wind and FRU P3's Shadoweye killed their own holder);
  - an action hits the NPCs that can be hit (FRU P4's Fragment of Fate, the Granite Gaols), so each one the Fragment
    outlives is in `FragmentSurvives`;
  - an ActionEffect names everyone its area caught, unhurt ones too, so a test reads harm off the damage shown and not
    off the list; whom an `AreaSpec.AdjustTargets` drops (a stack's own holder) is in neither it nor `ActionResolved.Hits`,
    so a count of those hit no longer counts them (Double-Trouble Trap's lost check);
  - adding a status its holder already carries announces it again, so a part that takes up the bosses of the part before
    leaves their forms alone (Party Synergy's Omegas);
  - a helper's name and a line's speaker follow the caster's form (`SimEnemy.FormName`), so another speaker is named
    outright through `world.Map.BattleTalk`;
  - every cast raises `ActionResolved`, one without effects too.
- What merged clean but needed NoirMech's hand, each in its topic's file. In v0.5.3.0: FRU P2's chains, which link from where
  the players stand as upstream's Light Rampant now does, and its line-up; UWU's Searing Wind and Thermal High, now
  upstream's own actions' (`InfernoHowlUnwoken` for the 18 s before he is woken); Omega's changes of form in Sigma, now
  its own actions', and the pull-log reports' lines for them; and DMU P3's Kefka, who takes his resting pose from
  upstream's `KefkaRest`. In v0.5.2.0: the lint's `Known`, for the finding
  both of upstream's DSR P3 Nidhogg strats had, and its read of `AiManager.RunSpeed`, which v0.5.2.0 makes public;
  `PracticeLoopTests`' note on a Start from the inn, which draws no seed now; and README's list, which gains DSR P3
  Nidhogg after TOP. Checked and left as merged: Retry and Drill on upstream's `EnterAndStart` (Auto-restart rolls
  fresh, Retry and Drill replay the roll played, a seed the player asked for repeats); upstream's Provoke
  (`ProvokeEffect`, resolved with "Resolve your own actions" off too) turns only an enemy a scenario made provokable
  (`SimEnemy.SetProvokable`), which no TEA boss or doll is, so TEA hears each Provoke through `TeaPresses` alone,
  taking hold 0.67 s after the press in P1 and 0.38 s in P2; the boundary's `IArenaShape`, which TOP's and TEA's zones
  set as circles of their radius, as before, TEA's with its rim reason; upstream's own move of Wave Cannon 2's second
  set to 21.00 s, beside NoirMech's lasers' edit, which the P6 Gauntlet still needs (TOP P6); no new string naming
  AnoMech; and the csproj's Version, upstream's 0.5.2.0. In bd24935: `TimelineRun.cs` (upstream's four-argument
  `PartyMemberKilled`, and a run fails on `HelperPoolExhausted` and `MechanicFailed`), the P6 Gauntlet's limit breaks
  on upstream's `JobActions` and its helpers on TOP's zone pool, the lasers' vulnerability, Drill on a run that ends
  failed without a freeze, Retry ending the speed buffs, the TEA report's barrier and map-effect findings, the lint's
  `Known`, a Throttle the engine's Esuna takes off, and the multiplayer spawn's animation state, upstream's own since
  v0.5.2.0.
- Still optional: P3 and P4 spawn their own 9020 helpers beside TOP's zone pool (Intermission 10, Hello World 12,
  Monitors 14, Blue Screen 19) and play the same with it; casting through `omega.CastFromHelper(action, target,
  at: ...)` would drop them (Hello World would then keep its towers' placements itself, which its resolve reads off
  the tower helpers). TEA P1's own `SpawnedHelperPool`s (Living Liquid 17, Limit Cut 3) stand beside the zone's 17:
  `TeaP1LivingLiquid.CastFromHelper` can become `Liquid?.CastFromHelper(...)` and the Hawk Blasters Cruise Chaser's,
  which leaves `SpawnedHelperPool` no user. P2 and P4 cast from the zone's pool.
- TEA P2 edits two upstream files, `TeaZone.cs` (its `P2` phase, between `P1` and `I1`) and `ScenarioCatalog.cs` (a
  `using` and its entry after Living Liquid), and reads upstream's TEA declarations: `TeaConstants`' ids of both bosses and
  the Steam Chakrams and of the casts upstream's Wormhole plays too (J Kick, Link-up, Eye of the Chakram, Missile
  Command, Enumeration, Super Jump and the ray, with their hits), its P2 weather and BGM, the arena's radius and the
  compass, and `TeaActions`' J Kick, Enumeration and the hits of Super Jump and the ray. A release that changes one
  changes P2 with it: `upstream-check.ps1` names a P2 line that uses one the ref deletes, and a retimed hit or a moved
  id is found only by P2's tests on the trial merge. An upstream P2 of its own would take the same `P2` phase name.
- TEA P4 edits the same two upstream files, `TeaZone.cs` (its `P4` phase, after `P3`) and `ScenarioCatalog.cs` (a
  `using` and its entry after Alexander Prime), and reads upstream's `Level`, `StatusId.EnigmaCodex`, `ArenaEObjId` and
  `Geometry.OnCompass`; its start (`TheArenaAsP4Begins`) writes the arena's slots itself, beside the `ArenaStates` every
  TEA run sets, and starts the eight arena objects upstream's zone spawns (no director update: upstream's P3 sends
  0x40000007, the duty's own timer line, which no pull sends as P4 begins). A
  release that changes one, or brings an upstream P4 (which would take the same `P4` phase name), changes P4 with it,
  found as P2's are. `TeaZoneTests` holds both edits: the P4 phase's floor after the thaw on the arena's resets, its
  weather, BGM and clocks and no director update (`P4SetsTheFloorAfterTheThawOnTheArenasResets`), its rim reason (the `P4` case of
  `GoingPastTheRimKillsWithItsReasonInEveryPhase`) and the menu's order
  (`...ThenAlexanderPrimeThenPerfectAlexanderAndNoStandaloneLimitCutOrWormhole`).
- TEA P3 Alexander Prime edits one upstream file, `ScenarioCatalog.cs` (a `using` and its entry after BJCC, upstream's
  Wormhole's `using` and entry dropped), plays in
  upstream's `TeaZone.P3` phase as Wormhole does, and reads upstream's TEA declarations: `TeaConstants`' ids of the
  three bosses (base, name and layout), `Level`, `Bgm.P3`, `Weather.BeyondTime`, `StatusId.EnigmaCodex`,
  `Geometry.OnCompass` and `EObjId.DirectorEventId`, and, in `TeaP3Wormhole.cs`, which takes `TeaConstants` whole, the
  Wormhole casts' ids; `TeaActions`' Wormhole rows (the chakrams, the Repentances, Sacrament, Super Jump and the ray,
  Incinerating Heat, Enumeration, Confession, the P3 Super Blassty Charge); and upstream's `LimitCut`. Its Wormhole part
  is upstream's Wormhole scenario's timeline and rules on the run's own bosses, so a release that retimes upstream's
  Wormhole or changes those rows changes the part with it: `TeaP3AlexanderPrimeWormholeTests`, which play upstream's
  `TeaP3WormholeScenarioTests`' cases on the part at the same times, find it on the trial merge.
- DSR edits upstream's whole `Scenarios/Dsr/`, so a release that touches its P3 or one of its four drills conflicts,
  or merges clean into a phase that plays the drill: `DsrP3NidhoggScenarioTests`, the drills' own test classes and the
  timeline tests of P5, P6 and P7 find a retimed hit or a changed rule on the trial merge. P5 plays
  `P5WrathOfTheHeavens/` and `P5DeathOfTheHeavens/`, P6 `P6WrothFlames/` and P7 `P7ExaflaresEdge/`. An upstream P1, P2
  or P4 of its own would take the same phase names in `DsrZone.cs`. `DsrZoneTests` holds each phase's map,
  `ScenarioCatalogTests.TheMenuListsDragonsongsRepriseInTheFightsOrder` the menu.
- `LinkInterruptionTests`: upstream's `d1554f5` marks the whole fixture `[Ignore("Too slow")]`. NoirMech keeps the
  skip, so no gate runs the dropped-link coverage of every multiplayer message, NoirMech's P5 Delta replay fields
  and the Wormhole strats' included; `[Explicit("Too slow")]` and a bucket of its own would bring it back.
