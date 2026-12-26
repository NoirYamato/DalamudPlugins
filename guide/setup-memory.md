# Setup memory and Rotate

- `SetupMemory` keeps the main window's setup in `setup.json` in the plugin's config folder
  (`%APPDATA%\XIVLauncher\pluginConfigs\NoirMech\`), not in upstream's `Configuration`: the Role pick by label, the
  seat Rotate last gave (below), and per scenario (by `FullName`) its region, its strat by name and its settings
  overrides as `ScenarioSettingsSync` serializes them, which leaves out the internal test pins. At load
  `MainWindow.RestoreSetup` puts back the Role pick, Rotate's seat and each scenario's region and settings, before the
  last scenario is selected again; a scenario's strat comes back by name as it is selected, and one it no longer has in
  that region leaves the region's first.
- `MainWindow.RememberSetup` runs every frame from `PreOpenCheck` and saves what changed (the settings are read every
  0.5s), and before `SelectScenario` switches scenario, so a setting changed just before is kept for its own. On
  unload and after a session it also reads every kept scenario's settings again (`SetupMemory.RememberSettings`); a
  scenario never shown has no entry, since only the shown one's settings can be changed.
- A multiplayer session overrides part of the setup, and `SetupMemory` keeps that part out of the file (`Track` tells
  it the window's session every frame): the Role pick, which a session resets, for everyone; and everything of a
  scenario for a guest, who plays the host's scenario, strat and settings. A host's region, strat and settings are
  kept as they change. When the session ends `Track` says so once, and the window puts back the kept Role pick and,
  for a guest, the selected scenario's region and strat; a guest's own settings come back through
  `MultiplayerManager`'s restore, as before.
- Every settings window reads its picks back from the overrides every frame, so a kept setup, a replay or a host's
  settings show there. Upstream's FRU P4 Crystallize Time window alone kept its "Your debuffs" pick in a field and
  showed "Random" over restored debuffs; it reads the pick back now too.
- A row's value must survive `ScenarioSettingsSync`'s plain JSON both ways: one that can't be written (upstream's
  `GlitchType`, which holds a predicate) drops the scenario's kept setup and its sync, and one that can't be read back
  is left as it is while the rest are read. NoirMech's whole phases show such a row as an enum of their
  own (TOP P2's `TopP2Glitch`, Run: Dynamis's `TopP5SigmaGlitch`) and turn it into the part's value.
- A row whose type changes under a kept name (DMU P4's `BlizzardReal`, a list in the drill and one pick in the phase) is
  lost from the setups kept before, that row alone (`ScenarioSettingsSyncTests`, `SetupMemoryTests`).
- Rotate, a Role pick: tanks alternate MT and OT and melee M1 and M2 on each local run, from the seat Auto gives;
  healers and ranged keep their job's seat. Start seats the run through a `RotatingPartyProvider` on
  `RunController.Seats`, asked again for every run started from it, so Auto-restart and Drill's fresh rolls rotate
  too; the rotation moves on as such a run starts (`RollReplay.Started`). A replay keeps the seat it played and leaves
  the rotation alone. Multiplayer seats stay the Party panel's.
- Rotate goes on across game restarts. `SetupMemory` keeps the tank or melee seat the rotation last gave
  (`SeatRotation.Last`, by its label in `RotateSeat`; a healer or ranged run after it leaves it be), and `RestoreSetup`
  hands it back to `RunController.Seats` as a seat played, so that role goes on alternating from it, on any job of the
  role. The other role starts from the seat Auto gives, even if it had a turn before the restart.
- Beside the pick the window shows the player's seat: the one the next Start gives on the current job ("You: M2"),
  or during a run that run's, with Rotate followed by the next fresh roll's ("You: MT (next OT)") unless Drill will
  play the roll again (`RollReplay.DrillReplays`). Retry plays the seat its run gave.
- The P6 Gauntlet builds its limit break plan each run from the seats and the human's client job, so a rotated tank
  or melee gets its duties by job priority against the bot beside it (a PLD: Cosmo Memory and Magic Number 1 in MT
  beside the OT PLD bot, Magic Number 2 in OT beside the MT WAR bot). Every seat Rotate gives fits the job, so the
  human presses its seat's duties itself (`TopP6GauntletLimitBreakPlanTests`).
- TEA P4's rows are kept as every scenario's are, its Final Word, alpha and beta rows among them; its internal pins
  (the parts, each part's dealing, the stack's marked pair, the crosses drawn ahead, beta's north clone and Radiant
  jumper, the Judgments' waves and Grace's targets) are not.
- An entry renamed (`ScenarioRenames.Renamed`; TOP's "P6 Gauntlet" became "P6 Alpha Omega", the fight's own name for
  the phase, at the user's ask, 2026-12-18) keeps its setup: `SetupMemory.Load` moves what was kept under the old
  `FullName` to the new one, unless the new one has its own already, and `Configuration.Upgrade` moves the last pick
  on every load, whatever `NoirMechVersion` says. An entry folded into a whole phase (`FoldedInto`: TOP's Party Synergy
  into Omega-M and Omega-F, its three P3 entries into Omega Reconfigured, its three P5 into Run: Dynamis) hands on only
  the last pick: its settings are the part's, laid out apart, so they stay where they were and the whole phase opens on
  its own. DMU's drills and DSR's four of v0.5.3.0 are folded the same way. Add an entry's old name
  whenever one is renamed or folded: `ScenarioRenamesTests` holds every old name off the menu and every new one on it.
- `SetupMemoryTests` (every catalog scenario's settings, off their defaults, survive a save and a load, a row of a
  type that names its own values, such as `Direction.N`, set to one of them; TEA P4's alpha
  and beta rows come back without its pins; what a session keeps; Rotate's seat across a restart; a setup kept under a
  renamed entry's old name) and `SeatRotationTests`.
