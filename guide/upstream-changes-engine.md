# What NoirMech changes in upstream: the engine and the features

The part of NoirMech's changes to [AnoMech](https://github.com/anomek/AnoMech) that no one fight owns; the fights' and what
they brought to Core are in `guide/upstream-changes.md`, which says how the two are kept. In upstream's files and beside them:
- the rename (`guide/beside-anomech.md`);
- the user pause (`guide/pause-retry-drill.md`), with its `ActionsBlocked` in upstream's test fake `FakeLocalPlayerInput.cs` too;
- the bots' contact planner (`guide/contact-planner.md`), `Core/Game/Ai/ContactTraffic.cs` with `.Human.cs` and `.Path.cs`: it
  walks the bots between their spots so that no two that a touch would hand something on between come near each other,
  beside a human it guesses. It is in Core because more than one scenario needs one, and is written generic: its user
  hands it the rule of who must not meet whom, the clearances, the hazards (each with the seats it spares) and each
  order's lane. TEA P2's strat is its
  first user; TOP P3 Hello World's own planner, of the same shape, is to move onto it in a job of its own;
- the spoken lines (`guide/spoken-lines.md`):
  in upstream's `IInstanceContentDirector` and what stands behind it (`InstanceContentDirector.cs`,
  `InstanceContentDirectorHelper.cs`, `PacketDispatcherPointers.cs`, `MapController.BattleTalk`), a battle talk's
  `BattleTalkStyle` and `NpcYell`, whose print is `NpcYellHelper.cs`; and in multiplayer `BattleTalkPacket`'s style and
  `NpcYellPacket` (`GamePackets.cs`, `PacketRecorder.cs`, `PacketReplay.cs`, `PeerNatives.cs`);
- edits the merge of `bd24935` made in upstream's files (Merging): `ZoneControl.cs`'s unload safety stop,
  `ScenarioSession.cs`'s two chat lines name `Plugin.DisplayName`. Its two others are upstream's own
  since v0.5.2.0: `SpawnNpcPacket` carries the spawn's `AnimationState`, and `ProtocolTests`' peer types drop
  `peerDispelled` (`RelayWire.PeerMessageTypes` still lists it, harmlessly);
- Start from (`guide/start-from.md`), every whole-phase scenario's first row but TOP P4's: `Scenarios/StartFromSetting.cs` and
  `tests/AnoMech.Tests/Scenarios/StartFromTests.cs`; for the setup's row and the run bar's picker, each such scenario is an
  `IStartsFromAPart` and its settings window hands out a `StartFromPick` on its own row's labels (a line each);
- the signs of a raid's automarker (`Core/Game/Ai/Automarks.cs`, `guide/top/p3.md`), and
  the Automarkers setting (`Scenarios/Automarkers.cs`, On/Off, default On): a party-setup option rather than a
  roll, which TOP's P3 Intermission, P3 Monitors and both P5 Delta strats, UWU P3's and DMU P4's read to place signs;
- the stop that ends a forced walk (`guide/starting-and-leaving.md`): a call in upstream's `Core/Game/Motion/PlayerMotion.cs`, what
  the end leaves behind in the comments of `IBattleCharaProxy.cs` and `PacketDispatcherPointers.cs`, and the same in the test
  fake `FakeBattleChara.cs`;
- the limit breaks' lock (`guide/limit-breaks.md`): `Core/UserActions/LimitBreakLock.cs`, a hold in upstream's `SimCharacter`
  (`HeldByLimitBreak`, `HoldForLimitBreak`) that `SimPartyNpc`, `SimPlayer`, `ScenarioSession` and multiplayer's
  `PacketRecorder` and `MultiplayerManager.Acted.cs` read, and the lock in what `LimitBreakHandler` and
  `ActionEffectHandler` send;
- the player's own actions (`guide/own-actions.md`): in `Core/UserActions/`, `ActionLock.cs`, `ActionLevel.cs`,
  `SyncedTankCooldowns.cs`, `GaugeTimer.cs`, `OwnActionEffects.cs`, `Jobs/ReaperStateHandler.cs` and
  `Jobs/WarriorStateHandler.cs`, the last two in `UserActions.cs`' list; upstream's
  `Jobs/BlackMageStateHandler.cs`, `Jobs/SummonerStateHandler.cs` and `Jobs/SamuraiStateHandler.cs` rewritten in place (on a
  conflict keep ours and check the replays); the Codas, Apex Arrow and Repertoire in its `Jobs/BardStateHandler.cs`; Reawaken's end
  and the level of the twins and Legacies in its `Jobs/ViperStateHandler.cs`; rows of its `JobActions.cs`, whose costs, like its
  `PlayerCombo.cs`' prerequisites and its `CastTimeHandler.cs`' cast times, now come from `ActionRow` (`ComboFrom`,
  `PreservesCombo`, `CostType`, `Cost`, filled in `GameData.cs`) so that tests can run them; Meikyo and the added steps in
  `PlayerCombo.cs`; Lightspeed and Dualcast's right status in `CastTimeHandler.cs`; the level 70 to 90 cooldowns in its
  `Mitigation.cs`; and the pages in its `docs/`. In its test support, `FakeLocalPlayerInput.Execute` and an `ObjectTable` that
  knows nobody;
- the pull-log reports (`guide/pull-logs.md`, `guide/pull-logs-tea.md`,
  `guide/pull-logs-ucob.md`): three [Explicit] tests in `tests/AnoMech.Tests/Reports/`, one each for TOP, TEA and
  UCoB, that check their values, UNVERIFIED or settled, against the user's ACT logs, and the ACT log parser they read
  them with;
- Retry and Drill (`guide/pause-retry-drill.md`):
  `Core/Game/RollReplay.cs`, which upstream's `PracticeLoop` owns and reports every run to
  (it keeps a replayed roll off the streak and lets Drill make the restart); upstream's `RunController` is `partial`,
  with Retry in `RunController.Retry.cs` and a `checkSettings` flag on its `StartRefusal`; in upstream's `Plugin`,
  `/noirmech retry` and the Drill tick in `OnFrameworkUpdate`;
- the refusal to run while AnoMech is loaded (`guide/beside-anomech.md`):
  `AnoMechPresence.cs` and `AnoMechWatch.cs`; upstream's `Plugin`
  holds the presence (`Plugin.AnoMechPresence`) and the watch, which it starts and disposes with one line each; and a
  first check in `RunController.StartRefusal` and in `ZoneControl`'s `StartBlockedReason` and `HoldBlockedReason`;
- the refusal to run an install from anywhere but NoirMech's repository at its current address (`guide/beside-anomech.md`):
  `InstallSource.cs`; upstream's `Plugin` holds it (`Plugin.InstallSource`) and reads it as it loads, with one line
  each; and AnoMech's first check asks it too, after AnoMech, in the same line (`??`);
- the setup kept across game restarts and the Role pick Rotate (`guide/setup-memory.md`): `SetupMemory.cs`,
  `Core/Game/Party/SeatRotation.cs`, `ScenarioSelection.RotateSeats`, and `RunController.Rotate.cs`, whose `PartyFor`
  upstream's `RunController.Start` takes its party from. In `MainWindow`: "Rotate" is `RoleLabels[1]`, which moves
  every seat's label up one (index 2 is MT; `RolePick` maps both ways), `ReconcileSetup` clears Rotate in a session, and
  `SelectScenario` and `Dispose` keep the setup;
- the menu's renames (Setup memory and Rotate): `Scenarios/ScenarioRenames.cs`, which `SetupMemory.Load` and
  `Configuration.Upgrade` ask, so a setup kept under an entry's old name, and the last pick, follow it to its new one;
- the bots' looks (`guide/bot-looks.md`): `Core/Game/Party/BotLooks.cs` and `CharaMakeTypeRow.cs`; in upstream's `PartyMemberPreset`,
  `Customize`, which `BattleCharas.SpawnDoppel` writes in place of its Lalafell; `IPartyProvider.LooksSeed`, handed on by `Game`,
  `ScenarioSession` and `SimWorld` to `SimParty.Apply`, which deals the looks and gives them to `PartyCreator.Spawn`; in `IGameData`,
  `CharaMakeType` and `CharaMakeFeature`; and in the test fakes, their rows, the doppel's body and `FakeGame.LooksSeed`;
- the bots' weapons (`guide/bot-looks.md`): `Core/Game/Party/BotWeapons.cs`; in upstream's `PartyMemberPreset`, `Weapon`, which
  `PartyCreator` fills and `BattleCharas.WriteWeapon` writes; and `SimPartyNpc.WeaponDrawn`, set by `SimParty.SetInCombat`;
- the bots' rotations (`guide/bot-rotations.md`): `Core/Game/Ai/BotAttacks.cs`, `JobRotation.cs` and `JobRotations.cs`, and
  `Core/SimObjects/SimCast.Shown.cs`, for which upstream's `SimCast` is partial, lets a run's own cast take over from a shown one and
  sends the facing a bot shows; in `SimulatedMotion`, `LookAt`, `ShownRotation` and `Aimed`; in `SimPartyNpc`, the members under "The
  rotation it shows", and a Sprint pressed only without one running, the one that runs renewed instead (TOP P1's strat asked for it on
  every frame); in `SimWorld` and
  `ScenarioSession`, its tick, start and stop; in `ActionRow`, `Range`, `RecastSeconds` and `MaxCharges`; `PartyCreator.Level` internal;
  and `Configuration.BotRotations`, which upstream's test runs turn off;
- the interface (`guide/interface.md`),
  NoirMech's own from top to bottom since 2026-12-24: the kit in `Look/`, every file in `Windows/` but
  the debug windows, `Scenarios/SettingsGrid.cs` on the kit's rows and every `*SettingsWindow.cs` drawn through it;
  upstream's `ScenarioPanelWindow` and `PartyPanelWindow` are gone (`MainWindow.Sidebar.cs`, `PartyCard.cs`). A
  release that changes upstream's windows is ported by hand: keep NoirMech's file and carry the behaviour over. In
  `IGameData`, `ContentFinderConditionRow.Image` and `DutyImage`; in `Plugin`, `Fonts.Load` and `Dispose`; and in
  the csproj, the fonts as resources;
- the run bar (`guide/interface.md`), the compact run view of 2026-12-18: `MainWindow.Compact.cs` (with `CompactRunView` and
  `RunBarWindow`), upstream's `AutoCollapseWhileRunning` on by default, `Configuration.CompactRunViewSpot`, and
  `Configuration.NoirMechVersion` with its `Upgrade`, which `Plugin` runs as the config loads;
- the fight's BGM on by default (the user's ask, 2026-12-18): upstream's `SuppressBgm` defaults to off, and
  `Configuration.Upgrade` turned it off once for every config saved before `NoirMechVersion` 2, a saved On included;
- upstream's FRU P4 Crystallize Time settings window reads its "Your debuffs" pick back from the overrides every
  frame, as every other settings window does, so a kept setup, a replay or a host's settings show there (one line and
  a `using`);
- upstream's `Direction` (`Scenarios/ScenarioStates.cs`) names its constructor's parameter for its property
  (`radiansFromNorth`), so `System.Text.Json` reads one back: a row of it (UMAD's P2 Forsaken and P4 Kefka Says, TOP's
  Run: Dynamis) kept in a setup or sent to peers failed the whole scenario's settings as they were read;
- upstream's `ScenarioSettingsSync` leaves out only the rows it can't read, not the whole scenario's settings (Setup
  memory and Rotate);
- in upstream's `SimEventObject`, `FadeAway`, a fade that also takes the object off (What a hit shows before it lands);
- in upstream's `SimNpc`, a spawn is waited for 90 frames rather than 20 (Sent before a spawn lands,
  `guide/what-the-client-needs.md`); in its
  `SimWorld`, `LiftArenaBoundary` and `StopBotKnockbacksAt`, and a start offset on its change of track (TOP P5 Run: Dynamis
  and P3, `guide/top/p5.md` and `guide/top/p3.md`);
- in upstream's `SimEnemy`, a target or a `SetTargetable` given before the client has the enemy, or the target, goes out
  once it does (Sent before a spawn lands, `guide/what-the-client-needs.md`),
  and an enemy spawned without an `Appearance` or a model of the
  scenario's wears its own row's (An enemy's gear and body, `guide/what-the-client-needs.md`);
- in upstream's `IBattleCharaProxy` and what implements it, `SetTagger`, which `SimEnemy` calls each frame so that enemies'
  names are red (An enemy's name, `guide/what-the-client-needs.md`), with its `Tagger` in upstream's test fake `FakeCharacter.cs`; in its `InstanceContentDirectorHelper`, `Commence` leaves out
  0x4000000C, which the server sends only to a party with someone who hasn't cleared the duty and for which the client prints
  the tomestone bonus line;
- a hold that leaves a player free to act (`guide/fru/p1.md`): `SimOnlyStatus.Rooted`, read in upstream's `SimCharacter` and `SimPlayer`,
  `MovementHeld` in its `ILocalPlayerInput`, `LocalPlayerInputHooks` and test fake `FakeLocalPlayerInput.cs`, and
  `ScenarioSession`'s freeze letting them go. It isn't sent to a peer, as no
  fight that uses it plays in multiplayer;
- an enemy spawned as a part of a boss, which the client then places on it (Cruise Chaser's Plasma Shield,
  TEA P2, `guide/tea/p2-verdict.md`,
  and TFV's Devoured Eater): in upstream's `EnemySpawnConfig`, `PartOf` and `PartSlot`, which `BattleCharas.WritePart`
  puts in the spawn packet and `SpawnNpcPacket` carries to peers; and in upstream's `BattleCharas`, the line that wiped a
  captured packet's owner gone, since it would wipe the boss's id;
- `Core/Game/FightSoFar.cs` and each family's `<Family>FightSoFar.cs` (The fight so far,
  `guide/fight-so-far.md`), what a later phase's start
  shows of the phases before it;
- starting and leaving a run (`guide/starting-and-leaving.md`): in upstream's `Game.cs`, now partial, `EnterAndStart`,
  `PrepareRun`'s answer, `EndRun`, `ExitInstance` and the load's timeout go through `Game.FirstStart.cs`, and
  `ZoneInStartDelay` is gone; `Arena` in its `InstanceSession.cs`; `HasLoaded` in `IZoneControl`, `ZoneControl.cs` and
  multiplayer's two wrappers, whose host waits 60 s (`MultiplayerManager.Tick.cs`) and whose peer can leave an arena
  still loading (`MultiplayerManager.PeerSnapshot.cs`); `SimPlayer.Despawn` sending the player's emptied status list; `Start`'s
  refusals in chat in `RunController.cs`; `RecastTimes.Finish`, which `ZoneControl.Guard.cs` calls; and `PartyWatch` in `ZoneControl.cs`
  (begun with a stay, handed what the receive filter holds) and in the guard's tick, `ReturnPrompt` beside it (begun before a stay's load, ended by the lift in `TryLift`),
  with `Iced` referenced from
  Dalamud's folder in both project files; the warning in `README.md` and `ConfigWindow.cs`'s safe mode text; and in the
  tests' fakes a zone that loads slowly or never takes packets (`FakeZoneControl`, ticked by `FakeGame.Frame`);
- a boss room's way on, shut for the whole stay (`guide/four-player.md`): `Core/Game/RoomPortal.cs` ticked by upstream's
  `InstanceSession.cs`, `Portal` in its `IZone.cs`, and `IsShown` and `Hide` in its `ILayoutFunctions.cs`, `LayoutFunctions.cs`
  (by `Interop/LevelObjects.cs`) and test fakes `FakeLayoutFunctions.cs` and `FakeGame.cs`;
- test support for runs back to back: `FakeFramework` models `RunOnTick` on a clock `FakeGame.Frame` moves,
  `TimelineScenario` takes settings overrides and conflicts, and `tests/AnoMech.Tests/Support/PracticeRun.cs`;
- `tools/upstream-check.ps1`, a preview of merging an AnoMech ref (`guide/merging.md`);
- tests for all of these;
- the test gate (`guide/testing.md`): `tools/test.ps1`, `tools/cloud-gate.sh` (the gate in a cloud container), `StratLintTests`,
  and a `PauseSeeds` run parameter in upstream's `test.runsettings` for `GamePauseTests`' sweep;
- in upstream's test support, what every run spends its time on: `FakeCharacter` counts its timeline slots' time
  several at once, `DataminingGameData` builds a status row once, and `SimTimeline` sizes a row's dictionary for its
  columns;
- comment-only edits in six upstream files that dropped mentions of another plugin (expect comment conflicts when
  merging upstream releases).
