# The interface and the run bar

## Interface
Dark glass, white type, colour only for state (the user's ask, 2026-12-24: "ultra premium apple style UI overhaul, while
keeping in mind simplicity of use"). The windows look the same whatever Dalamud style the player runs.
- `Look/` is the kit, and the only place that names a colour, a size or a font: `Theme` (colours, sizes in points at 1x,
  `Px` to scale them, the style pushed before `Begin` and inside), `Fonts` (Inter under the SIL Open Font License, cut
  to Latin, and the icons: one not in `Icon.All` isn't in the font; a text with the game's own names goes through
  `Fonts.For`, since a Japanese client's are drawn in Dalamud's font), `Motion` (values that ease, one for each ImGui
  id), `Paint` (glass, shadow, rim, banner art, text), `Ui` (the controls), `Rows` (cards of rows), `DutyArt` (the Duty
  Finder's banner of a duty) and `GlassWindow` (a window with no title bar, dragged by any part that isn't a control).
- `Rows` draws a row as the next one starts, when all it holds is known, so labels and controls line up with no table.
  A click is therefore handed to the call that made the control in the frame after. A row's choices are segments when
  they fit beside its label and a menu when they don't; a menu of up to four short choices is drawn as segments too.
  Each segment is an item of its own, for a controller to step through.
- `SettingsGrid` is what a scenario's settings window draws with, never ImGui itself: `Reset`, `Begin`/`End`, `Section`,
  `Row`/`PlayerRow`, then `Option`, `Pick`, `Toggle`, `Switch`, `Button`, `Note` and `Tip` (`OptionTip` for one choice
  alone) in the row, or a whole row
  (`Combo`, `Radios`, `PlayerRadios`, `Either`, `Seat`, `Directions`). Solo, a player's own row reads "Your ...".
- The main window (`MainWindow.*.cs`): the duties in a sidebar (`ShortName` for what players call one), the duty's
  banner behind the scenario's name, its phases, the run's switches, Setup (Start from first, with the scenario's own
  `Tip`, which `StartFromSetting.Row` then leaves out of the settings; in a session it is there instead), the fight
  settings folded away with how many are changed, and the run buttons on a bar that stays put. `RunButtons` is the one
  list both bars draw. In a session its cards sit on the page, the party's (`PartyCard`) among them.
- `tools/ui-preview.sh` draws the real windows to PNGs, headless on Linux, over a stand-in backdrop
  (`tests/AnoMech.Tests/Windows/Preview/`, [Explicit], in no gate): Dalamud's own ImGui, fonts and window host, drawn by
  a software rasterizer, failing on any ImGui assert or exception a window raises. Look at its pictures after any change here.
- `Paint.Frost`'s blur ignores clipping, so what it frosts has to lie within its window at every frame of an animation (the
  sidebar closes into its button for that); the previews fail on a blur past its window.
- `DutySidebarTests` holds each duty's short name and that it has a banner.
- In-game checks owed: the glass over the game (its blur, tint and shadow), the fonts at the player's scale, the banners,
  dragging and resizing with no title bar, menus and tooltips, the run bar's place and its way back, the failure
  banner, and the frame cost of the three blurs.

## Run bar
While a run stands the main window makes way for a small bar with its run buttons alone (the user's ask, 2026-12-18, as the
compact run view): Start or Restart, Retry, Stop and Pause, or Leave once the run froze or ended. The whole window comes back
once no run stands (Stop, Leave, or a session's run ending). A frozen or cleared run still stands, so the bar stays through
the freeze and Drill's replay.
- Each run that starts with the setting on brings the bar up, a restart, Retry or Drill's replay of a standing run
  included (`Game.LastRun` changing), even after the whole window was asked for in the run before. A button at either
  bar's end switches by hand during a run, and the setting applies at once to a standing run.
- The setting is "Shrink to the run bar during runs" (`AutoCollapseWhileRunning`), on by default, and
  `Configuration.Upgrade` turned it on once for every config saved before `NoirMechVersion` 1, a saved Off included (the
  user's ask); NoirMech keeps its own version beside upstream's `Version`. Version 2 did the same for the fight's BGM
  (`SuppressBgm` off), each step only for configs older than it.
- During a local run the bar has a "From" picker for a scenario that offers Start from: the same pick as the setup's
  row, which the next Start, Restart or Retry plays from (Retry keeps the pick, Retry and Drill). Not in a session, whose
  Start from is the host's. The user's pick from the QoL ideas offered (2026-12-18), as is the bar's own spot; the
  death reason, a run timer and a countdown on it were offered and turned down.
- The dot at the bar's start is how the run stands, as the pill on the whole window has it, with what went wrong on hover.
- The bar is a window of its own (`RunBarWindow`), so the main window never moves. Its spot is `CompactRunView.RowSpot`,
  read off it as it is drawn (`Seen`) and saved in `Configuration.CompactRunViewSpot` once it is left and as the plugin
  unloads, not every frame of a drag; the first ever comes up where the main window stands.
- `CompactRunViewTests` (the views, the spots and the moves), `ConfigurationTests` (the bar's spot through the
  config's JSON as Dalamud saves it), `StartFromTests` and `RollReplayTests`
  (`RetryPlaysTheRollFromThePartStartFromPicksNow`).
