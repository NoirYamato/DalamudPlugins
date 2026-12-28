# The rename, AnoMech alongside and the install source

## Rename
`AssemblyName` is `NoirMech`, which gives `NoirMech.dll`, the `NoirMech.json` manifest (InternalName `NoirMech`)
and a Dalamud config separate from AnoMech's. `Plugin.DisplayName` holds the user-facing name; commands are
`/noirmech` and `/noir`. These deliberately keep the AnoMech name:
- `RootNamespace`, every namespace, the solution, project and folder names (`publish.ps1` builds
  `AnoMech\AnoMech.csproj`), and both `InternalsVisibleTo` entries;
- the relay protocol (`X-AnoMech-*` headers, `RelayWire.Version`, capability names, `anomech-probe://`,
  `ANOMECH_RELAY_*`), so NoirMech players can use AnoMech relays, and upstream's relay pieces:
  `MultiplayerUi.RelayReadmeUrl` (its relay host's README) and `DefaultRelay` (upstream's public server, which the
  user kept as NoirMech's default; a saved custom relay must be picked again under "Custom server");
- log file names and the `# AnoMech build=` header the log rotation parses, the other log headers (the event log's,
  the damage debug dump's), the `[AnoMechWatch]` log tag, the damage debug texture's name, ImGui `###AnoMech*` and
  `##AnoMech*` ids (`##AnoMechFailureBanner` among them), and the `.github/workflows/*` (upstream's: `pr-build.yml`
  runs, harmlessly, on every push to the plugin repo; the release workflows can't run there).

`PluginDisplayNameTests` reads every string literal in `AnoMech/` and fails on one that names AnoMech outside these
kinds (`AnoMechPresence.cs`, about AnoMech itself, aside), so a merge that brings new text naming AnoMech fails until
it is renamed or kept on purpose.

NoirMech must not run alongside AnoMech: they install the same hooks and share ImGui window ids. While AnoMech is
loaded NoirMech still loads and hooks, but refuses every zone-in and start and leaves a stay already up (see AnoMech
alongside).

## AnoMech alongside
- `AnoMechPresence` decides from plain data (`InstalledPlugin(InternalName, IsLoaded)`) whether AnoMech is loaded.
  `AnoMechWatch` reads `PluginInterface.InstalledPlugins` at load and on `ActivePluginsChanged` (on the framework
  thread) and prints one chat line each time it finds AnoMech newly loaded; the main window shows the reason in red.
- While AnoMech is loaded, `RunController.StartRefusal` and `ZoneControl.StartBlockedReason` refuse first, with that
  reason (`Refusal`, and `StartBlock` worded as the start gate's other reasons). Every zone-in and start asks the
  latter: Start, Retry, Drill, Auto-restart, the multiplayer start check, `ScenarioSession` and `ZoneControl.Enter`.
  The debug send hold is refused the same way (`ZoneControl.HoldBlockedReason`).
- NoirMech's guard and firewall act only in its own stays. Every trip check, `GuardTerritoryChanged` and
  `GuardLogout` need `guardArmed`, which only `ZoneControl.Enter` sets; the rest of `TickGuard` times NoirMech's own
  start gate and tells what `PartyWatch` heard of the packets its own stay held; the firewall hooks are on only in a stay and under the debug send hold. Its always-on hooks act only
  for its own sim (the UseAction block in its user pause, `UserActions` while its own map is in an instance, steering
  when its sim steers) or only log. So while AnoMech runs its sim and NoirMech has no stay, NoirMech stays inert. The
  overlap is a NoirMech stay already up when AnoMech loads: a zone load of AnoMech's could trip NoirMech's guard (a
  zone transition or a territory drift under its firewall), which stops the game.
- On detection the watch ends such a stay and releases a debug send hold. A local stay, or a host's, ends through
  `RunController.Leave` (the inn reload and the verified lift); a host's party goes back to the inn with it, since the
  host's sim is theirs. A peer leaves its session and its own stay at once, as Disconnect does: its Leave would only
  ask the host to end the run, and its own stay would stay up until the host answered. The host then ends the run it
  lost a player from, as it does for any peer that leaves mid-run.
- `AnoMechPresenceTests`, `AnoMechWatchTests`, `RunControllerTests`, `RunControllerRetryTests` and
  `ZoneControlStartGateTests` (the start gate's and the debug send hold's).

## Install source
- NoirMech's repository is `NoirYamato/DalamudPlugins`, at the address README.md gives. Its GitHub account was renamed,
  and an install from the repository's old address still updates through GitHub's redirect from the old name, so
  nothing else would tell its player to move: such an install runs nothing until its player installs it again from
  the current address. The check names only the current address, never an old one.
- `InstallSource` decides from plain data, Dalamud's `SourceRepository` for this load: a URL on
  raw.githubusercontent.com or github.com, http or https, whose path starts with `/NoirYamato/DalamudPlugins/` in any
  case (any branch or file) is current, and so is a dev plugin (`SpecialPluginSource.DevPlugin`). Anything else is
  moved: another host or owner, a near miss (`NoirYamatoX`), the main repository's `SpecialPluginSource.MainRepo`,
  null and empty.
- `Plugin` reads it once, as it loads (`InstallSource.ReadAtLoad`), after starting the AnoMech watch. A moved install
  prints one chat line then, or, when it loads with the game before anyone logs in, at the first login
  (`IClientState.Login`), since Dalamud prints a queued line at the title screen too and the chat log may keep nothing
  from before login. The main window shows the reason in red below AnoMech's, and every zone-in and start is refused
  with it after AnoMech's reason, through AnoMech's gates (`RunController.StartRefusal` and `RetryRefusal`,
  `ZoneControl.StartBlockedReason` and the debug send hold's `HoldBlockedReason`). `Refusal` names the current address
  and the steps: remove NoirMech in /xlplugins, remove the old address from Dalamud's custom plugin repositories,
  restart the game, add the current address and install NoirMech again. `StartBlock`, worded as the start gate's other
  reasons, names the address and points at the main window. A dev build and an install from the current address play
  exactly as before.
- Until the read `Plugin` holds `InstallSource.Unread`, a dev build's, and no test loads `Plugin`, so every test plays
  as a dev build does. `InstallSourceTests` therefore reads `Plugin.cs` for the read in its constructor: a merge that
  drops that line would leave the game on `Unread` too, and an install from the old address would play.
- `InstallSourceTests` (every case of the decision, the chat line once, at load or at the first login, the harness, and
  the reasons against README.md's address), and the refusals and their order beside AnoMech's in `RunControllerTests`,
  `RunControllerRetryTests` and `ZoneControlStartGateTests`.
- In-game checks owed: the chat line at the first login when NoirMech loads with the game, and at once when it loads
  while logged in (as the update that brings the check reloads it), and all three on an install from the old address.
