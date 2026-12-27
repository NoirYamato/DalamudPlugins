# MitCue plugin: how it works and how to test it

This page describes the Dalamud side of MitCue (`src/MitCue`) as it is implemented, and gives the in-game
test checklist. The requirements and the core logic (plan format, sync engine, timing rules, importer) are in
[DESIGN.md](DESIGN.md), and the design of the windows is in [UI.md](UI.md). Installing is covered in
[INSTALL.md](INSTALL.md), and everyday use in the [README](../README.md).

- [1. How it works](#1-how-it-works)
- [2. In-game test checklist](#2-in-game-test-checklist)

---

## 1. How it works

### 1.1 Overview

```
 game client ──────────────────────────────────────────────────────────────────────────────────────────────
   enemy cast bars     ActionEffect packets      InCombat     duty wipe / recommence /     /countdown agent
   (object table)      (hook, read-only)         condition    complete, zone change        ActionManager, gauges
        │                     │                      │                   │                         │
        ▼                     ▼                      ▼                   ▼                         │
 ┌─ GameEventSource (Game/) ────────────────────────────────────────────────────────────┐          │
 │  CastStarted · AbilityResolved · CombatStateChanged · DutyReset · countdown          │          │
 │  + own action uses (you and your pet) · other players' uses                          │          │
 └──────────────────────────────┬───────────────────────────────────────────────────────┘          │
                                │ FrameContext (once per framework tick)        CooldownProvider ◄─┘
          ┌─────────────────────┼─────────────────────────┐   (recast, charges, Lily/Aetherflow…,
          ▼                     ▼                         ▼    usage fallback)
   PullRecorder          SessionManager             PreviewDriver
   (.jsonl, optional)    live EncounterSession      simulated EncounterSession (FightSimulator)
                         ┌────────────────────────────────────────────────────┐
                         │ EncounterSession = TimelinePlayer (cactbot sync)   │  MitCue.Core
                         │   → timeline time → ReminderScheduler → Reminder[] │  (no Dalamud)
                         └────────────────────────────────────────────────────┘
                                │                         │
                                ▼                         ▼
                         OverlayModel.Build (snapshot, framework thread) ──► OverlayWindow.Draw (UiBuilder.Draw)
                         chat summary · sound (<se.N>)                      ConfigWindow (General/Overlay/Plans/Debug/About)

 CoreData (fights, timelines, actions, aliases) and PlanStore (bundled and user plans) load on the first tick.

 ImportWindow (UI/, main thread) ──── job ────► BackgroundJobs (thread pool, one job at a time)
   1. Source: link, pasted cells, plan YAML        ImportPipeline: download (SheetFetcher), read the workbook or
   2. Options: fight, tabs, columns, preset        the pasted cells, trial import and import (core PlanImporter),
   3. Review: ReviewModel, ReviewValidator         read the AI's YAML
   4. Save: PlanStore         ◄──── result or error, through IFramework.RunOnFrameworkThread ────┘
```

Everything runs on the game's main thread, in `IFramework.Update` or in Draw, with these exceptions:

- the ActionEffect hook detour and Dalamud's duty and territory events only put data into a concurrent queue,
  which the next framework tick empties;
- the import window's slow steps (downloads, reading a workbook or a document, the trial import, the import,
  reading plan YAML) run on the thread pool, and their results come back on the main thread (§1.7).

### 1.2 Components

| Component | File | Responsibility |
|-----------|------|----------------|
| `Plugin` | `Plugin.cs` | Entry point (`IDalamudPlugin`). Gets Dalamud services through `[PluginService]`, creates every component, registers `/mitcue` (`import`, `overlay`, `preview`, `reset`, `debug`), runs the per-frame `Tick` and hosts the three windows |
| `Configuration` | `Configuration.cs` | Settings, saved by Dalamud as `pluginConfigs/MitCue.json`, including the active plans, column choices and personal aliases. `Sanitize()` clamps values after loading. Collections use `ObjectCreationHandling.Replace`. Every change bumps `Revision`, and the runtime watches that number. `Version` is 2 since the first MitCue with a bundled TEA plan; `PlanStore` brings version 1 settings up to date once, on the first load that reads every plan file (§1.5) |
| `FrameContext` | `Runtime/FrameContext.cs` | Game state sampled once per tick: logged in, territory, client language, local entity id, job, effective (synced) level from `IPlayerState`, InCombat, bound by duty, countdown, this frame's events and uses, and the party's jobs (`IPartyList`) |
| `GameEventSource` | `Game/GameEventSource.cs` | Turns game state into core `GameEvent`s stamped with MitCue's monotonic clock (§1.4) |
| `ActionEffectHook` | `Game/ActionEffectHook.cs` | Read-only hook on `ActionEffectHandler.Receive`. Copies the caster, action, targets and sequence, then always calls the original |
| `CooldownProvider` | `Game/CooldownProvider.cs` | `ICooldownProvider` for the scheduler: seconds until an action is ready (`ActionManager`, including upgraded actions), job resources from the gauges (Lily, Blood Lily, Aetherflow, Addersgall, Addersting), and the usage fallback (§1.5) |
| `OwnUse`, `OwnUseDeduper`, `PetActions` | `Game/` | Detected action uses. Merges duplicates found by different paths. Maps fairy and Seraph actions to the Scholar command that triggered them |
| `PullRecorder` | `Game/PullRecorder.cs` | Optional JSON-lines log of every event, one file per zone visit, only in a duty or a fight zone (§2.7) |
| `SoundPlayer` | `Game/SoundPlayer.cs` | Plays chat sound effect `<se.N>` through `UIGlobals.PlaySoundEffect` |
| `CoreData` | `Data/CoreData.cs` | Loads the fight library (`data/fights`, cactbot timelines), action catalog and alias dictionary embedded in `MitCue.Core.dll`, and adds the personal aliases. Loads on the first tick, and again on the tick after **Reload data**. Every call is guarded |
| `GameData` | `Data/GameData.cs` | Lumina lookups: action names in the client language, icons, the GCD flag, job abbreviations, zone names (cached) |
| `PlanStore` | `Plans/PlanStore.cs` | The bundled plans (embedded, read-only) plus user plans (`pluginConfigs/MitCue/plans/*.json`); a user plan with a bundled plan's id takes its place. Stores slot synonyms (`T1`, `T2`, `ST`, `D1`–`D4`) as the standard slots, and gives an entry with no job the job of its column when the column has one (`PlanNormalizer.Normalize`, as every plan reader of the core does). Works out the active plan per fight and job and "my column" (§1.5, with the core's `ColumnSuggestion`), and what to tell the player when their seat in a plan is a guess (`SeatHint`). Imports and exports share codes. Loads on the first tick, after `CoreData`, and again with **Reload plans** |
| `PlanChecks` | `Plans/PlanChecks.cs` | Checks plans that skip the import review (share codes and plan files in the plans folder) with the review's `ReviewValidator`, and keeps only what makes a call impossible: a mechanic the fight lacks, an unknown action, an action (or every option of an either/or) the entry's job or slot cannot use, or not at the sync level. It also reports calls the runtime never shows, or not at their mechanic: an offset that is NaN or +∞ (never shown) or −∞ (shown at the start of the countdown or pull instead), and a call for no job whose slot is not a party slot (never shown) |
| `SessionManager` | `Runtime/SessionManager.cs` | Owns the live `EncounterSession`: builds it, rebuilds it when something changes, feeds it every frame, prints the pull summary and asks for the sound |
| `EncounterSession` | `Runtime/EncounterSession.cs` | One fight, plan and player: a core `TimelinePlayer` plus a `ReminderScheduler` for your entries and an optional one for the co-healer's. Handles the countdown, pull start and pull end |
| `TimelineSyncEngine` | `Runtime/SyncEngine.cs` | The core `TimelinePlayer` behind an interface, so tests can drive a session with a scripted engine |
| `PartnerSelection`, `PartyJobs` | `Runtime/` | The co-healer's calls (§1.5); the party's jobs as a bit mask |
| `PreviewDriver` | `Runtime/PreviewDriver.cs` | `/mitcue preview`: the core `FightSimulator` produces a pull, which plays through a separate `EncounterSession` |
| `OverlayModel`, `ReminderText` | `Runtime/` | The overlay snapshot built each tick, with display strings cached per reminder; the chat summary |
| `OverlayWindow`, `ConfigWindow`, `DebugReport` | `UI/` | The overlay, the settings window and the text of its Debug page (§1.10) |
| `ImportWindow` | `UI/ImportWindow.cs`, `UI/ImportWindow.Review.cs` | The import window's four steps (§1.7) |
| `TextBox` | `UI/TextBox.cs` | The large paste boxes (pasted cells, the AI's answer) |
| `Ui` | `UI/Kit/` | What the three windows are drawn with (§1.10; the design is in [UI.md](UI.md)): theme, layout and text (`Ui.cs`), buttons, switches, checkboxes, fields, menus and sliders (`Ui.Controls.cs`), cards, statuses, banners, tabs, steps, navigation, pages and dialogs (`Ui.Blocks.cs`), table headers and rows (`Ui.Tables.cs`), distances, sizes and the two palettes (`Tokens.cs`), the fonts (`UiFonts.cs`) and the icons (`Icons.cs`) |
| `BackgroundJobs` | `Import/BackgroundJobs.cs` | Runs one slow import step at a time on the thread pool and hands its result or error to the main thread |
| `ImportPipeline` | `Import/ImportPipeline.cs` | The slow steps: download and read a link, read pasted cells, the trial import, the import, read plan YAML. Every failure becomes a message for the player |
| `GoogleLinks`, `SheetFetcher` | `Import/` | Parse the Google Sheets and Docs links people paste and download their exports from `docs.google.com`: 20 s time limit, 25 MB cap, cancellable. A sign-in page instead of the file means the file is not shared |
| `DocHtmlReader`, `DocTextReader` | `Import/` | Google Docs: the web page export (each table becomes a tab, the other paragraphs a "Text" tab), or the plain-text export when the page is too large or too slow |
| `ImportAnalysis`, `TrialImportTracker` | `Import/` | The Options step's trial import: tabs, columns and entry counts (the calls of a column for anyone, such as "Extras", counted apart: always imported), and the tabs and columns ticked by default |
| `ReviewModel`, `ReviewValidator` | `Import/` | The review's rows, edits and undo; the checks of each entry (unknown mechanics or actions, actions the job can't use at the sync level, missing who, odd offsets) |
| `ImportColumns` | `Import/ImportColumns.cs` | The column choice saved with an imported plan, how many entries the overlay will show (in the player's party and slot, as the overlay chooses) and how many of them are the player's calls, not notes for everyone, and which of the player's calls the choice leaves out, by column |
| `LlmPrompt`, `SheetText` | `Import/` | The AI prompt: the plan format and rules (with the importer's readings of the loaded sheet: `X/Y`, and a plain "Seraph" in a sheet that numbers its Seraph calls), the fight's mechanics, the chosen jobs' actions and aliases, and the loaded sheet as text. Reads the YAML out of the AI's answer |
| `PersonalAliases` | `Import/PersonalAliases.cs` | Review fixes remembered as personal aliases |
| `ErrorReporter` | `Util/ErrorReporter.cs` | Collects problems. Each distinct problem is logged once to Dalamud's log and listed under **Problems** (a banner on every settings page) and in the debug report |

### 1.3 One framework tick

`Plugin.Tick` runs once per `IFramework.Update`, inside a try/catch:

1. **Load.** `CoreData.EnsureLoaded` and `PlanStore.EnsureLoaded`. They load the fight data and the plans on
   the first tick, and the fight data again after **Reload data**; otherwise they return at once.
2. **Sample** the game state into `FrameContext`. A zone change clears the use de-duplicator and the cooldown
   tracking.
3. **Events.** `GameEventSource.Poll` collects this frame's events in time order. Cast polling and ActionEffect
   capture only run while something needs them: a live session, a preview, or a recording.
4. **Own uses.** It takes the ActionEffect uses first, then the cooldown fallback for the actions the live
   session and the preview track. A use counts once: reports of one use by different paths (your
   ActionEffect, your pet's ActionEffect, the recast change) within 1 s, or 5 s for the pet's, are merged
   (`OwnUseDeduper`). Two uses seen by the same path always count, such as both charges of Divine Benison
   0.6 s apart.
5. **Recorder.** With **Record pulls** on, in a duty or a fight zone, the frame's events, own uses and
   countdown changes are written.
6. **Live session.** `SessionManager.Update` feeds the events and uses to the session, rebuilds it if needed,
   and advances the reminders to now.
7. **Preview.** `PreviewDriver.Update` plays the simulated events up to the simulated clock.
8. **Overlay snapshot.** `OverlayModel.Build` picks what to show: the preview first, then the live session,
   then the sample rows (with **Always show**), otherwise nothing.
9. **Sound.** If a reminder turned *Now* this frame, or **Test sound** was clicked, the sound plays.

`UiBuilder.Draw` then draws the windows from the snapshot. Icons are fetched every frame with
`ITextureProvider.GetFromGameIcon(...).GetWrapOrEmpty()` and never cached.

### 1.4 Game events

| Event | Source | Details |
|-------|--------|---------|
| `CombatStateChanged` | `ICondition[InCombat]` | Emitted on changes only. The state at plugin load is taken as is, without inventing a combat start |
| `CastStarted` | Object table slots 0–199, hostile battle NPCs (not pets, chocobos, trusts or minions) | Emitted once per cast. The time is moved back by the cast time already elapsed, so it matches the cast start. Carries the NPC name, total cast time and target |
| `AbilityResolved` | ActionEffect hook | Queued by the detour (at most 4096 waiting), emptied every tick, de-duplicated by the server sequence number. The caster is classified as player, a player's pet, or NPC. NPC names are filled in on the framework thread |
| `DutyReset` | `IDutyState.DutyWiped` / `DutyRecommenced` / `DutyCompleted`, `IClientState.TerritoryChanged` | Ends the pull. The reason (*wipe*, *duty recommenced*, *cleared*, *left the zone*) appears in the chat summary |
| countdown | `AgentCountDownSettingDialog` (`Active`, `TimeRemaining`) | Read every tick. No chat parsing |

The core `TimelinePlayer` matches these against the fight's cactbot timeline syncs (`StartsUsing`, `Ability`,
`InCombat`). It matches by ability ID always, and by source name only when the client is English, because
cactbot's names are English. When an event matches a sync inside that sync's window, the fight clock snaps
to it, or jumps for phase pushes. In TOP, the phases are entered through these syncs in
`data/timelines/the_omega_protocol.txt`:

| Phase | Sync | Timeline time |
|-------|------|---------------|
| P1 | `InCombat` | 0.0 |
| P2 | `StartsUsing 7B40` (Firewall cast). The real P2 start is a `MapEffect`, which v1 does not use | 203.4 (window 210 s back, 5 s ahead) |
| P3 | `Ability 7B13` | 400.0 |
| P4 | `Ability 7B47` | 600.0 |
| P5 | `Ability 7B7C` (the Blue Screen hit) | 700.0 |
| P6 | `Ability 7F72` (the Blind Faith hit) | 1100.0 |

`data/fights/top.yaml` adds one sync (`timeline_additions`, appended to the timeline when it loads): the P2 Cosmo
Memory raidwide, `Ability 7B24` at 320.2 with a window of 1 s either way, which cactbot does not list. It is the
second hit of LPDU's "Limitless" calls. Its time comes from BossMod and has not been checked against logs yet.

TEA's phases also start on syncs MitCue sees: `Ability 4830` (Hawk Blaster) at 200.0, `StartsUsing 485A`
(Temporal Stasis) at 492.0 and `Ability 4A8B` at 900.0. cactbot folds the J Waves of TEA's P3 DPS check into
one entry, so `data/fights/tea.yaml` adds a sync per wave (`timeline_additions`, appended to the timeline when
it loads): `Ability 4877` every 3 s from 710.9 to 755.9, each with a window of 1.4 s either way, the anchors
of LPDU's "Jwaves (N)" rows. It also adds the first Inception crystal explosion, which cactbot does not list:
`Ability 4A88` (Tetrashatter, from a "Judgment Crystal") at 564.5, with a window of 2 s before and none after,
since the explosions are player-timed. It can only move the clock forward, by at most 2 s, once, and the next
boss sync (Inception, 581.0) corrects any error. These times come from BossMod and TEA guides and have not
been checked against logs yet. In DMU, cactbot syncs the P2 (297.4) and P4 (1087.7) starts only on
`ActorControl` lines, which MitCue does not see. `data/fights/dmu.yaml` therefore adds two fallback syncs:
`StartsUsing C24C` (Ultimate Embrace) at 315.1 for P2 and `StartsUsing C2DC` (Kefka Says) at 1095.0 for P4.
They are derived from cast data and have not been checked against logs yet. DMU's P3 (597.0) and P5 (1355.6)
are entered through cactbot's own jumps.

### 1.5 Sessions, pulls and reminders

**When there is a live session.** You must be logged in, in a zone that has a fight definition (TOP 1122,
TEA 887, DMU 1363), on a combat job, and there must be an active plan for that fight and job. Otherwise the
status line, under the title of every settings page, says what is missing.

**The plan.** `PlanStore.ActivePlanFor` takes the plan chosen on the Plans page (`ActivePlans["top/WHM"]`; an
empty value means "no plan"). Without a choice it is automatic: the bundled plan meant for the job
(`PlanStore.BundledDefaults`, by plan id: `top/WHM` → *NoirMit - WHM*, `top/SCH` → *LPDU TOP Mitigation*, so
*Carry the Clear - SCH*, first by name, is never automatic), else the first bundled plan for the job by
name (a share code of a bundled plan counts as that plan: `PlanStore` remembers the bundled plans' ids), else
the player's first own plan for the fight that has a column or entries for the job. A bundled plan in
`PlanStore.OptInBundled` is never automatic: *LPDU TEA Heal/Mit*, TEA's only bundled plan, is used only when
chosen (since 0.1.0.8; 0.1.0.7 made it the automatic plan of every job it names), so in TEA the player's own
plan is the automatic one, and a user plan with its id (its share code, or LPDU's sheet imported in game)
ranks among the player's own plans. DMU ships no plan. A choice of a plan that is gone (*Carry the Clear – WHM + SCH*, bundled in 0.1.0.1 only)
counts as automatic. An imported plan replaces a bundled plan only when chosen: the import window's **Make it
my active plan for … as …**, the **Make it my active plan as …** of the Plans page's *Import a share code*
(`PlanStore.ImportShareCode` with the current job; it sets the plan only when it has calls for that job,
counted by `PlanStore.CallsFor` as the overlay would select them, without the notes for everyone, entries with
no job, slot or column such as the TEA plan's "Use Personals" (`PlanSelection.ForEveryone`), which every
player of the plan gets; for a sheet whose calls for the job are only in other slots' job-less columns, its
message names those slots and says to choose the plan and then the slot's column, or, only while **My usual
party slot** is not set at all, to set it first: the message reads the setting itself, so a usual slot of
another role, which the column below does not use, also gets the column hint and the player's main job keeps
its slot), or the **Active plan** menu. A share code of a bundled plan has that plan's id and takes its
place, also in the automatic choice: it stays the automatic plan of the job the bundled plan is meant for. A
copy of an opt-in plan (*LPDU TEA Heal/Mit*) is one of the player's own plans, in their order.

**Settings version 2.** `Configuration.Version` is 2 since the first MitCue with a bundled TEA plan. On the first
load of version 1 settings (MitCue up to 0.1.0.6) that reads every plan file, `PlanStore.MigrateFromVersion1`
works out, for every fight and job of the plans, the plan version 1 chose automatically (without the plans bundled
since, LPDU TEA, and with a share code of a bundled plan among the player's own plans). Where the job has no
choice and now gets another plan, that plan is chosen for it: an own plan that version 1 put before a copy of a
bundled plan (in 0.1.0.7, where LPDU TEA was automatic, also the player's own TEA plan; since 0.1.0.8 LPDU TEA is
opt-in, so TEA's automatic plans are version 1's again). Choices stay,
"no plan" included, and the settings are saved as version 2, so it happens once; new settings start at version 2.
When the plans folder cannot be listed or a plan file cannot be read (`File.ReadAllText` throws: another program
holds it, its cloud folder is offline, a link's target is gone), the migration waits: no choice is set, `Version`
stays 1 and nothing is saved; **Problems** lists *Reading saved plan <file>*, and every `Reload` (the next start,
**Reload plans**, a delete) tries again. Until then `ActivePlanFor` gives each job the plan version 1 gave it,
from the plans that could be read (`Version1Plan`), so LPDU TEA goes only to jobs version 1 gave no plan. A file
that reads but does not parse is no plan in any version and does not hold the migration up.

**The column.** `PlanStore.MappingFor` takes the column chosen for that plan and job. Without a choice it
uses the core's `ColumnSuggestion.Suggest`, which the CLI shares: the job's column (`JobColumn`: the job's
column, the one in the configured slot when there are several, else the first; else the slot's column). The
configured slot (**My usual party slot**) counts only on a job of its role (`Slots.ForJob`: MT/OT for tanks,
H1/H2 for healers, M1/M2 for melee, R1/R2 for ranged): on another job the column and the calls are chosen as
if it were not set, while a column chosen on the Plans page keeps its own slot. Without a column for the job
and a slot (LPDU's ranged jobs, whose calls are per job in "R1" and "R2"), the slot is the first one of the
job's role that its calls name (`SeatOfCalls`), passing over a slot the party gives another job
(`PartySeats`: the one party job whose calls are all in it): a Red Mage gets "Any column for my job in slot
R1", 9 entries, or R2 next to a Bard, 13; *Any column for my job* still shows both (22). Calls that name
no job give no slot: LPDU's melee jobs, whose calls are in the job-less "M1" and "M2", get none of them
without the usual slot (M1 or M2) or a chosen column, and the same goes for the TEA plan's job-less "Melee 1"
and "Melee 2". On that plan, whose tank calls are per job in the seats "Tank 1" (MT) and "Tank 2" (OT), a
tank without the usual slot gets MT; the calls of its role columns "Phys Range" and "Caster" name no slot,
so their jobs get "Any column for my job", all of them; and its "Extras" calls, in no column, apply
whatever the column. Any column, chosen or suggested, also shows other columns' calls for the player's slot
that are for their job, or for no job when the slot is one of the job's role (`PlanSelection.Applies`); an
entry with no job in a column with a job is that job's (every plan reader gives it the column's job:
`PlanNormalizer.JobsFromColumns`). When the job's calls are in several of its columns (one per phase or per
tab), it suggests the narrowest choice that has them all and no call of another column (`Complete`: "any
column for my job in my slot", or one of the player's columns). Columns for team compositions (keys naming two
or more jobs, also the xlsx form "WARDRK WAR": `IsComposition`) are alternatives, never combined; one
composition split over per-phase tabs ("WHM/SCH P1 WHM" and "WHM/SCH P3 WHM") is one seat (`SameComposition`).
One of them counts with the job's other columns when it adds calls at other mechanics (a general tab and one
pair tab), not when it repeats them, whichever tab comes first (Carry the Clear's combined tab next to its
White Mage tab: an import of every tab stays at 57 and 69 entries; with the combined tab first, the White Mage
and the Scholar get its columns, 58 and 69 entries, and the job tabs' copies of those calls are not added).
Without a saved choice, the live session, the preview, the import's Save step and the Plans page for the
current job take the alternative with the party's co-tank (a Warrior next to a Paladin: "WAR/PLD WAR", a
Paladin next to a Dark Knight: "DRK/PLD PLD"), or, when the party plays none of them, the job's first column
that is no composition (with Carry the Clear's combined tab first, "White Mage" for a White Mage next to a
Sage); outside a party, and in the CLI, which knows none, the first. On the bundled LPDU plan the H2 Scholar
gets "H2 SCH": 31 entries, including the job-less "H2" calls of P1 and P2 (the H1 White Mage gets "H1 WHM",
11). A Warrior gets "WAR/DRK WAR" outside a party, with the "MT" or "OT" calls for WAR and for any tank
(Reprisal, Rampart): 35 entries in MT, 28 in OT, 9 without a slot (Dark Knight, Gunbreaker, Paladin: 34, 27,
8). The "CM LB Tank" and "CM Rep Tank" columns are left out: tanks pick them on the Plans page.

**Seats MitCue cannot know.** The automatic choice stays, but the player is told when it cannot know their
seat (`ColumnSuggestion.SeatUnknown`, only while no column is saved and the usual slot is none of the job's
role): when it guesses, because the plan has no column for the job and the job's calls name several slots of
its role that the party does not settle (the TEA tanks: "Tank 1" or "Tank 2"; LPDU's Red Mage or Pictomancer
outside a party or next to each other), or when it gives no slot while the plan has calls for whoever plays a
slot of the role (the TEA Monk: the "Melee 1" and "Melee 2" Feints; LPDU's job-less MT and OT calls for a tank
in a pair column). `PlanStore.SeatHint` writes the text, *Your slot is a guess: MT (the plan has WAR calls in
MT and OT). If you play OT, …* or *Your slot (M1 or M2) is not known, so its calls are not shown: …*, and
names the fix: "My usual party slot", plus the slot's column under "My column" where that column has the job's
calls (the plan has no column for the job), or only that column while the usual slot is another role's. The
text ends the status line, is printed in chat once per plan and job while the plugin is loaded (`SessionManager`
keeps the record in memory, so a reload or a game restart prints it again), ends the preview's start message,
and stands under the Plans page's **My column** menu, after the note *Suggested, a guess* or *Suggested, no
slot*.

**The co-healer's calls.** With **Show my co-healer's calls** on, `PartnerSelection` adds the entries
that are not the player's, from the player's role group (tank, healer or DPS), but not those for the player's
own seat (their job or their slot in another column, such as LPDU's "H2 SGE" for the H2 Scholar), nor the
partner job's columns for team compositions without the player's job (a Warrior sees "WAR/DRK DRK", not
"DRK/GNB DRK" or "DRK/PLD DRK"). The partner's columns that are not a team composition are kept (a general
"DRK" column next to "WAR/DRK DRK"); a composition column that repeats the partner's other column (Carry the
Clear's combined tab next to its Scholar tab) is shown once, from the copy that goes with the player's own
column. Columns for a role without a seat (LPDU's "CM LB Tank" and "CM Rep Tank": no job, no slot) are left
out, as they are for the player, unless the player follows one of them in **My column**: then the other one
is the co-tank's. A job's calls in such a column are kept when the job has no column of its own, as they are
its seat (the TEA plan's "Phys Range" and "Caster": a DPS sees the other ranged jobs' calls there, whichever
column the player follows). When the party is known, columns of jobs nobody in the party plays are left out
too (LPDU's "H1 AST" next to a White Mage), and so is a job's call in a slot the party gives another job
(`ColumnSuggestion.PartySeats`: LPDU's Red Mage R1 calls next to a Bard, whose calls are all in R1). While the
option is on, a change in the party's jobs rebuilds the session.

**Rebuilds.** The session is rebuilt when what it was built from changes: the zone, job, synced level or
client language; the active plan, or the column and slot used for the player (**My column**, **My usual
party slot**, and the party when it changes the suggested column or slot: a tank's pair, a Red Mage's
ranged seat); the plans themselves (a save, a delete, **Reload plans**); **Show my co-healer's calls**;
and, while that option is on, the party's jobs.

- A change of zone, job or login rebuilds it straight away.
- The other changes wait while the session is busy (`EncounterSession.IsBusy`): during a pull, from the frame
  combat starts; after a countdown that reaches zero, through the hold before the pull and through the pull
  (or until 20 s after "0" when no pull starts); and during a countdown once a reminder, the player's or the
  co-healer's, has been shown or done, so a pre-pull call already shown or pressed stays as it is. Before
  that, a change during a countdown rebuilds at once (the new session takes the countdown up), so a co-tank
  who joins the party after `/countdown` still gives the pull their pair's column. A cancelled countdown
  ends the wait.
- The timing sliders (*Show reminders this early*, *Turn "Now" this early*) and *Show skipped calls* apply
  immediately, even in the middle of a pull. The other settings don't need a rebuild.
- **Reload data** (Debug page) does not rebuild it: the session keeps the fight data it was built with, and a
  running pull carries on. The next rebuild, or `/mitcue reset`, uses the reloaded data.

**Countdown.** While `/countdown` runs, the session uses a timeline time of minus the time left, so pre-pull
entries such as shields count down too. A restarted countdown starts again from a clean state. A countdown
stopped with more than 1 s left counts as cancelled and clears everything. When the countdown reaches zero,
the pre-pull reminders wait at time 0 for up to 20 s for the pull to start.

**Pull.** The pull starts when the timeline starts, at the `InCombat` sync. It ends on any of these:

- a `DutyReset` event;
- a sync that stops the timeline (cactbot's reset);
- the timeline has stopped and you are out of combat (*combat ended*);
- more than 10 s out of combat while the timeline still runs, with no enemy cast or ability for 10 s
  either. Enemy activity keeps the pull alive while you are dead.

At the end, if anything was done, missed or skipped, the summary goes to chat when **Track done and missed
calls** and **Print a summary after each pull** are on. Then the session rewinds for the next pull.

**Reminders.** The core `ReminderScheduler` turns your plan entries into reminders: Pending, then Upcoming,
then Due (*Now*), and finally Done, Missed, Skipped, or Passed for notes and optional entries. The timing rules
are in [DESIGN.md](DESIGN.md) §5: an entry without a time gets the automatic press time of
`TimingRules.ForEntry`, the one the import review and the CLI show too, item by item (an item may wait for a
series floor or a later hit of its own, a step of a sequence for the step before it, and Passage of Arms comes
after the others). A reminder turns due **Turn "Now" this early** before its press, but never before its due
floor (DESIGN.md §5.2): a series floor (a written press keeps only one it is at or after), with an automatic
press the earliest use that still reaches a later hit, for Passage of Arms the other items' due floors, for a
step of a sequence the step before it's, or, when the default 1.5 s would turn it due before `hit − D + 1` (its
earliest use that is not early, for its duration D), that time, never after the press (The Blackest Night beside
a Rampart at −6 s: due 6 s before the hit, not 7.5 s). A press written before `hit − D + 1` asks for an early
press and keeps its plain *Now* cue, and a use on it is early (*Carry the Clear - SCH*'s Protraction 14 s before
Pantokrator). Done and missed rows stay visible for 3 s, or vanish at once with **Track done and missed
calls** off; skipped rows show for 3 s only with **Show skipped calls**. The overlay
(`OverlayModel.Select`) shows the player's active rows that fit in **Maximum rows** (the earliest), then, in the
room left, those of the player's finished rows still listed that come last in the scheduler's order (the latest
press times, not the latest to finish), all in that order (press time, then plan order, an item pressed last
after the other items of its entry, item order), whatever their state, so a row keeps its place when it is
done; the co-healer's rows, chosen the same way in the room the player's rows leave, are merged in by press
time, the player's first on a tie, and *+N more* counts the player's active rows that did not fit. At the
lookahead time the cooldown provider is asked whether the action will be ready, which produces *Ready in N s*
and *No Lily*.

**Recognising your presses.**

1. **ActionEffect:** you are the caster. Your pet counts as well, so the fairy's Whispering Dawn (803) and
   Seraph's Angel's Whisper (16550) both count as the Scholar command Whispering Dawn (16537). The same
   mapping covers Fey Illumination, Fey Blessing and Consolation.
2. **Cooldown fallback:** for the actions of the current reminders (GCDs excluded), a recast that starts, an
   elapsed time that resets, or a charge that drops counts as a use. This covers anything the first path
   misses.

Other players' uses only mark the co-healer's dimmed rows.

**Errors.** Every call into MitCue.Core and every game read is guarded. A failure is listed under **Problems**
and does not break the frame. If the live session itself throws, it stops ("Stopped after an error … Use
/mitcue reset to retry.") until `/mitcue reset` or the next rebuild.

### 1.6 Preview

`PreviewDriver.Start(fight, phase)` checks the fight, phase, timeline and plan, then generates a pull with
`FightSimulator`. It keeps only the event kinds MitCue sees in game (`GameVisibleEvents`: combat changes, cast
starts, resolved abilities, duty resets), so the preview syncs and follows phases the way a live pull does:
TOP's P2 is entered by the 7B40 cast at 203.4, not by the `MapEffect` at 200.0. Then:

- **Plan.** The plan and column the live session would use for the current job in the current party (of a
  job's tank pairs, the one with the party's co-tank; outside a party, the first). Without one (a crafter;
  in TOP, a melee job without a chosen plan; in TEA, such a job other than the Monk), the first plan for the
  fight (user plans first, then bundled, each by name), as the current job when the plan names it, else as
  the job of the column saved for it, else as its first job: in TOP without user plans, *Carry the Clear -
  SCH*; in TEA, *LPDU TEA Heal/Mit* (opt-in, so the player can try it before choosing it).
  The co-healer's calls are chosen as in §1.5; the party is used only when the preview plays the current
  job, so outside a party, or as another job, no column is left out for a job nobody in the party plays
  (LPDU's "H1 AST" shows for the Scholar). When the seat is a guess or not known (§1.5), the start message
  ends with the same hint as the status line.
- **Clock.** The pull happens at simulated clock 1000. A whole-fight preview starts 10 s earlier, with a
  simulated countdown. A phase preview starts 2 s before the pull, without a countdown. It drops the earlier
  phases' events, so P1 starts at the pull and the chosen phase begins 2 s after it, where the phase's own
  sync jumps the timeline. The earlier phases' reminders are marked skipped, not missed.
- **Separate session.** The preview has its own `EncounterSession`, with English name matching, because the
  simulated names come from the timeline. Simulated events never reach the live session.
- **Your presses.** Your real action uses are forwarded at the simulated time, so you can test usage tracking
  on a striking dummy. The cooldown warnings are off in previews.
- **End.** It stops 5 s after the last event once the timeline has stopped, or 60 s after the last event at
  the latest. Then it prints the summary (with the summary settings on) and *Preview finished.*

### 1.7 Import window

`/mitcue import` (or **Import from sheet…** on the Plans page) opens *MitCue: import a plan*. Its four steps
stand above the page, and a step the player can go to is a link. The step's main buttons are in a bar at the
bottom of the window, and a message about the last task (a failed download, a warning) is a banner above the
page. The steps:

1. **Source**, with a tab for each way to load a plan.
   - *Google Sheets or Docs link*: `GoogleLinks.TryParse` accepts the shapes people paste (address bar, *Copy
     link*, `/u/0/`, `htmlview`, `gid=`, published-to-web links, bare ids). **Fetch** runs
     `ImportPipeline.LoadLinkAsync`. A sheet is downloaded whole as `.xlsx` (`export?format=xlsx`) and read
     by the core `SheetReaders.FromXlsx` with its colours. When the link names a tab (`gid=`), the one-tab
     export finds which one. The `htmlview` page gives back the tab names the export changes (`P1P2` →
     `P1/P2`, `WARDRK` → `WAR/DRK`), best effort: it is requested together with the workbook, and once the
     workbook is in, the import waits at most 3 s more for it (`ImportPipeline.TabListGrace`), then keeps
     the export's names. A doc is read from its web page export, or from its plain-text export when the page
     is too large or too slow (it inlines every image).
   - *Paste cells*: `ImportPipeline.LoadPasted` reads tab- or comma-separated text, one tab per paste; **Add
     as another tab** adds the next tab to the same document. A paste with the header rows of several tabs
     gets a warning to paste one tab at a time (`SeveralTabsWarning`); a header row that names the same
     columns in the same places as the one before it (LPDU's TEA tabs repeat theirs for each phase) starts no
     other tab, as the rows below it are read against the same columns.
   - *AI route*: **Copy AI prompt** puts `LlmPrompt.Build`'s prompt on the clipboard: the
     plan format and rules, the fight's mechanics, the chosen jobs' actions at the sync level and their
     aliases, and, when a sheet is loaded and *Include the text of …* is ticked, its chosen tabs as text
     (`SheetText`). Its rule for `X/Y` between one job's actions is the importer's per-sheet reading; with the
     sheet's text, it also says which reading MitCue's importer uses for that sheet
     (`ImportWindow.PromptSlashes`): the Options step's **Slashes** choice, else the sheet's own reading from the
     trial import (`ImportResult.DocumentSlashes`), else none. The rule names every way of joining actions the
     importer counts, with *a "|" inside a cell*, since the prompt's sheet text separates cells with " | ". With
     the sheet's text, and when the trial import found that the sheet numbers its Seraph calls
     (`ImportResult.SeraphNumbered`, `ImportWindow.PromptSeraph`), a prompt for the Scholar's calls (or every
     job's) adds the per-sheet Seraph reading right after that rule: a plain "Seraph" is "Seraph1", Summon Seraph
     then Consolation, and one while the Seraph summoned before is still out (22 s) is "Seraph2", the other
     Consolation; the aliases alone read a plain "Seraph" as Summon Seraph. **Check the YAML and review** reads
     the answer (`ImportPipeline.ParseYaml`: the YAML block of the answer, `PlanSerializer.FromYaml`,
     `ReviewValidator.Repair`) and goes straight to the review.
2. **Options.** A trial import of every tab and column (`ImportPipeline.Analyze` → `ImportAnalysis`, once per
   source and fight, `TrialImportTracker`) fills the tab and column lists and ticks the player's. A column
   for anyone ("Extras", "Other", "Misc", "Utility": `ImportResult.AnyoneColumns`) is no column to choose:
   its calls, entries with no assignee for the jobs whose action they name or notes for everyone, are counted
   apart (`TabStats.AnyoneEntries`) and listed as *Always imported: Extras, N calls for the jobs they name*.
   **Slashes** sets what `X/Y` between two actions of one job means (`ImportOptions.Slashes`): *Automatic*,
   *Either one (TBN/Oblation)* or *All of them (Soil/Succor)*; the text of its info icon
   (`ImportWindow.SlashesHelp`) gives the automatic rule exactly and says that the cells of every tab count,
   whichever tabs and columns are imported, and the review lists the importer's `slash-reading` note under
   **Notes**, with the others about the whole import.
   **Import and review** runs the core `PlanImporter` with the chosen fight, tabs, columns, plan name,
   calibration preset and slash reading; the trial import builds its options the same way, with every tab and
   column (`ImportWindow.OptionsFor`), from the preset and slash reading of the moment it runs (a new source
   sets **Slashes** back to automatic). A later change of either applies to **Import and review**, and a
   **Slashes** choice also to the reading **Copy AI prompt** states (`PromptSlashes` takes the choice over the
   trial's reading); the lists and their entry counts keep the trial's reading.
3. **Review.** `ReviewModel` holds one row per entry with the importer's diagnostics and `ReviewValidator`'s
   checks, which run again after each edit. Beside the table (below it in a narrow or low window) are the form for
   the chosen entry (**Entry**), the notes about the whole import (**Notes**) and where each phase starts
   (**Phase times**). An entry without a time shows the automatic offset (*-7.2 s auto*) and press time the
   overlay will use (`TimingRules.ForEntry`), and its form lists the items the overlay presses later than the
   entry (`ReviewModel.ItemPressTimes`): an item that waits for a series floor or a later hit of its own, a step
   of a sequence that waits for the step before it, and Passage of Arms, pressed with the last item (the
   Scholar's J Wave 5 call: *Pressed later: Sacred Soil, Summon Seraph, Consolation at 12:00.2 (-2.7 s)*). An
   offset the importer wrote shows as set (*-1.5 s*, without *auto*): `(Late)`, a press it moved so that a buff
   still lasts (`still-active`: its note is on the row of the later call it keeps up, such as *Temperance (still
   active)* at 'LL/BJCC'!G46 for the Hidden Mines Temperance at G44, *-3.5 s*), or one its recast fit moved so
   that the action is ready again (`recast-fit`, DESIGN.md §6 step 7, with its note on the row itself). A
   change of the entry's offset (a drag, a typed value, *Automatic (from the action)*, *At the hit (0 s)*),
   mechanic or hit (**Hit**) removes the recast-fit note, as a change of the offset removes the importer's notes
   about the sheet's time and one of the mechanic those about the mechanic; choosing the hit the entry already has
   changes nothing. When the action is ready only too late, the entry keeps its press: `mitcue check` reports the
   recast, and in game the reminder shows *Ready in N s*. The player can change the mechanic, hit, offset, flags,
   target, note and items in the form, and delete entries in the table (with undo). Replacing a note with an
   action offers to remember it (**Remember it**): `PersonalAliases` saves it in `Configuration.UserAliases`,
   and `CoreData.ApplyUserAliases` adds it to the alias dictionary for later imports.
4. **Save.** The player's calls come first, then the plan's name. `PlanStore.Save` writes the user plan. **Save as** offers the earlier imports of the same sheet
   and tabs, and pre-selects one when it is the only one with the same columns; tab names and column keys
   compare in their xlsx export form (`P1P2` = `P1/P2`, `WARDRK WAR` = `WAR/DRK WAR`), and the replaced
   plan's column choices follow a renamed column (`PlanStore.CarryOver`). The step's count (*N entries apply
   to you as <JOB>.*) and the review's *My calls* filter take the column the overlay will use in the player's
   current party (§1.5), and count the player's calls in that column's slot (LPDU's "H2 SCH" in H2, also for
   a Scholar whose usual slot is H1). Notes for everyone (`PlanSelection.ForEveryone`) are in N but are no call
   of the player's (`ColumnChoice.Seat`): when only they apply, the line reads *Only N notes for everyone apply
   to you as <JOB>: check the columns you imported.*, and **Make it my active plan for …** starts unticked, as it
   does when nothing applies. When the job's calls are in several of its columns (one per phase or
   per tab), `ImportColumns` saves the suggestion that has them all (`PlanStore.SetMapping`); LPDU needs
   none, since a column shows the job-less calls of its slot. When a column choice leaves out some of the
   player's calls (the replaced plan's, or the job's general column next to several tank-pair columns: no
   choice has the general column's calls and one pair's without the other pairs'), the step warns and names
   the columns of the calls left out. With **Make it my active plan for …** ticked, `PlanStore.SetActive` makes
   it the active plan. Chat says *Saved plan "…" (N entries, active for TOP as WHM)*, or *…; your active plan
   for TOP as WHM stays "…", choose this one in /mitcue > Plans to use it)*, and the window closes.

**Threading.** The slow steps (download, reading a workbook or a document, reading pasted cells, the trial
import, the import, reading YAML) run through `BackgroundJobs`:

- one job at a time, on the thread pool (`Task.Run`); starting a job cancels the running one;
- **Cancel**, beside the running job's name at the right of the steps, and closing the window cancel it; results
  of a cancelled or replaced job are dropped (their exceptions are still observed);
- the result or the error comes back through `IFramework.RunOnFrameworkThread`, so the window's state is only
  touched on the main thread. The work itself touches no UI or game state;
- the Options step's choices are locked while a job runs, so an import always matches the options shown.

### 1.8 Safety and threading rules

- **Reminder-only.** Nothing in `src/` uses actions, sends chat commands or targets. `IChatGui.Print` only
  writes to your own chat log. The ActionEffect detour only reads the packet, copies what it needs first, and
  always calls the original.
- **Network.** Only `SheetFetcher` connects to anything: after **Fetch**, to `docs.google.com` (following
  Google's redirects to its download servers). Nothing else in MitCue uses the network.
- **Constructor.** The constructor runs off the main thread, so it touches neither the object table nor
  textures.
- **No game objects kept.** No `IGameObject` survives from one frame to the next; only entity IDs are stored,
  because the object table reuses its wrapper objects.
- **Dev mode.** Running as a dev plugin turns on Dalamud's dev-mode main-thread checks. A violation shows as a
  Dalamud error, which is worth reporting (Dalamud plans to make these checks mandatory in API 16).

### 1.9 Data, files and packaging

- **Embedded data.** `MitCue.Core.dll` contains `data/**` (fight catalogs, cactbot timelines, action data,
  aliases) as `MitCue.data/...`, and `plans/**/*.yaml`, the bundled plans (three for TOP, one for TEA), as
  `MitCue.plans/...`. **Reload data** on the Debug page stops a running preview and drops the fight data,
  actions and aliases; the next tick loads them again. It does not rebuild the live session (§1.5), so a
  running pull carries on. It does not touch plans: **Plans** > **Reload plans** re-reads them.
- **Files.** Settings are in `pluginConfigs/MitCue.json`. User plans are in `pluginConfigs/MitCue/plans/`.
  Recordings are in `pluginConfigs/MitCue/recordings/`. See [INSTALL.md](INSTALL.md#where-mitcue-keeps-its-files).
- **Package.** `src/MitCue/MitCue.csproj` uses `Dalamud.NET.Sdk/15.0.0`. DalamudPackager turns the csproj
  properties into the manifest (`InternalName` = assembly name `MitCue`, `DalamudApiLevel` 15). A Release
  build writes `bin/Release/MitCue/MitCue.json` and `bin/Release/MitCue/latest.zip`. The zip holds
  `MitCue.dll`, `MitCue.json`, `MitCue.deps.json`, `MitCue.Core.dll` (with its `.pdb` and `.xml`),
  `YamlDotNet.dll`, and the four libraries of the `.xlsx` reader: `DocumentFormat.OpenXml.dll`,
  `DocumentFormat.OpenXml.Framework.dll`, `System.IO.Packaging.dll` and `ExcelNumberFormat.dll`
  ([INSTALL.md](INSTALL.md#what-the-plugin-zip-contains)). Dalamud's own assemblies are not included.
- **Publishing.** Players install MitCue from the shared repository file
  `https://raw.githubusercontent.com/NoirYamato/DalamudPlugins/main/repo.json`. `publish-mitcue.ps1` in that
  repository publishes a build: [PUBLISHING.md](PUBLISHING.md). CI checks the zip and a sample `repo.json`
  written by `tools/make-repo-json.py` with `tools/RepoJsonCheck`, which uses Dalamud's own manifest types.
  Dalamud 15.0.4.0 downloads `DownloadLinkInstall` for installs and updates alike. After download it requires
  the zip's `MitCue.json` to have exactly the same `InternalName` and `AssemblyVersion` as `repo.json`.

### 1.10 Drawing the windows

[UI.md](UI.md) describes the design and its values. The three windows share one `Ui` (`src/MitCue/UI/Kit`),
which `Plugin` creates:

- **Theme.** A window pushes MitCue's colours, sizes and fonts in `PreDraw` and pops them in `PostDraw`
  (`Ui.PushTheme`, `PushOverlayTheme`, `PopTheme`), so the player's Dalamud style only decides between the light
  and the dark palette: light when that style's window background is light (`Palette.For`). With **Background
  opacity** below 0.5 the overlay always has the dark one, as its light text reads better on the game's picture.
- **Fonts.** `UiFonts` has Dalamud build Segoe UI from the Windows fonts folder, with Dalamud's Noto Sans for
  Japanese and for computers without Segoe UI. They are built in the background, and again when Dalamud's global
  scale changes; until they are ready, text is in Dalamud's own font. The overlay's fonts are built at its
  **Size**, once the slider is let go.
- **Settings window.** Its pages (General, Overlay, Plans, Debug, About) are chosen in a rail at the left, in a
  bar at the bottom of a window narrower than 600 pixels (at 100% scale), or in a sidebar from 1200. Each page
  starts with its title and the status line (`SessionManager.Status`), then a banner while a preview runs and one
  for **Problems**, with **Show problems**, while there are any. What the last plan action did is a banner above
  the Plans page until the player closes it. A change applies at once, and the settings are saved when no control is
  being used.
- **Import window.** See §1.7.
- **Overlay.** The header has the fight, with the phase and the clock, *Pull in N s*, or *Waiting for the pull*
  and the plan's name; a preview adds *Preview 1x* or *Preview 4x*, and the rows of **Always show** have
  *Sample*. A row has the action with its icon, the mechanic, target and note under it, and at its end the time
  left, *Now*, or how it ended: *Done* (*Done early* before its useful window), *Missed* or *Skipped*; a note or
  an optional call goes once its time has passed. The player's row to press now is filled with the accent
  colour. The overlay is as wide as its widest text so far, so nothing moves sideways during a pull; longer
  texts wrap. Its rows are higher than up to 0.1.0.10: a position saved before that is moved up once when the
  last rows would be below the screen (`Configuration.OverlayPositionFitted`).

---

## 2. In-game test checklist

Work through the sections in order. Write down anything that differs from the expected result: what you
saw, the phase, and roughly the fight time. Attach the debug report and, for TOP, the recording (§2.7).

### 2.0 Before you start

- [ ] Install MitCue (either route in [INSTALL.md](INSTALL.md)). In `/mitcue` > **About**, note the version.
- [ ] In `/mitcue` > **Debug**, click **Clear problems**, so that new problems stand out.

### 2.1 Loading and settings (20 minutes, anywhere)

- [ ] `/mitcue` opens the settings window with the pages **General, Overlay, Plans, Debug, About** in a rail at
      the left (in a bar at the bottom when the window is narrow). `/mitcue` again closes it. MitCue's buttons in
      `/xlplugins` open it too.
- [ ] The status line, under the title of every page, makes sense for where you are. In town: *No supported
      fight in this zone (…)*, also right after a game start or a plugin reload.
- [ ] **Debug** > *Data*: `fights: dmu (territory 1363, level 100, 5 phases, 63 mechanics), tea (territory
      887, level 80, 4 phases, 83 mechanics), top (territory 1122, level 90, 6 phases, 79 mechanics)`,
      `action catalog: loaded; aliases: loaded` and `plans: 4 (0 user) in …` (before any import).
- [ ] **Plans** lists the four bundled plans under *All plans (4)*, marked *bundled, google-sheet*. Under *Active
      plans*, **Job** shows your current job; you can pick the others there. With **My usual party slot**
      (**General**) set to your seat (H1 as White Mage, H2 as Scholar; for the Scholar, no slot gives the same
      result):
  - [ ] as White Mage, the TOP row: *NoirMit - WHM* with *Automatic* under it, column *White Mage (WHM)* with
        *Suggested* under it;
  - [ ] as Scholar, the TOP row: *LPDU TOP Mitigation* (*Automatic*), column *H2 SCH (H2, SCH)* (*Suggested*).
        *Carry the Clear - SCH* is in the **Active plan** menu but never automatic: choosing it shows column
        *Scholar (SCH)* (*Suggested*); then set the row back to *Automatic (the bundled plan for this job, else
        my own)*;
  - [ ] the TEA row: *No plan* (*Automatic*), or your own TEA plan if you have one; *LPDU TEA Heal/Mit* is in
        the **Active plan** menu but never automatic. Choose it as White Mage: column *White Mage (WHM)*
        (*Suggested*); as Scholar: column *Scholar (SCH)* (*Suggested*). Under **Job**, pick a tank and then the
        Monk, and choose it for them too before the next check;
  - [ ] the TEA row of the tank: column *Any column for my job in slot MT* (*Suggested, a guess*; hover the menu
        when its text is cut), and under it a warning sign with *Your slot is a guess: MT (the plan has WAR calls
        in MT and OT). If you play OT, choose "Tank 2" under "My column" in /mitcue > Plans.* (with the job you
        picked; without a usual slot, it names *"My usual party slot"* first). The Monk's TEA row: *Any column for
        my job* (*Suggested, no slot*), and the text under it names *"Melee 1" or "Melee 2"*;
  - [ ] the DMU row: *No plans for this fight yet*.
- [ ] **General** > **Test sound** plays the sound. Try two different **Sound effect** numbers.
- [ ] Turn **Track done and missed calls** off: **Print a summary after each pull** is greyed out. Turn it on
      again.
- [ ] Change a few settings, switch MitCue off and on in `/xlplugins` (or restart the game), and check they
      are kept.
- [ ] No page has a **Problems** banner. If there is one, **Show problems** lists them; send the debug report
      (**Debug** > **Copy to clipboard**), which has them too.

The look of the windows ([UI.md](UI.md) describes the design). Open the import window beside the settings window
(`/mitcue import`), and turn on **Overlay** > **Always show** for sample rows in the overlay:

- [ ] The three windows look alike: MitCue's own dark colours with light blue for what is chosen, round corners,
      no text cut off without a "…", nothing on top of something else. Hovering a text that ends in "…" shows all
      of it.
- [ ] **Dalamud style.** In `/xlsettings` > **Look & Feel** > **Open Style Editor**, add a style of your own (the
      built-in ones can't be changed) and change its button and text colours: MitCue's windows stay the same. Make
      its *WindowBg* white: MitCue's three windows turn light at once. In the light colours, too, every text is
      easy to read: hints, menus, what is greyed out, banners, and the overlay's rows. Set your style back.
- [ ] **Global scale.** In `/xlsettings` > **Look & Feel**, set **Global Font Scale** to 150%: after a moment
      the text is sharp at the new size, and controls and distances have grown with it. Go through every page and
      the import window's first step, then set it back.
- [ ] **Small window.** Make the settings window as small as it goes: the pages move to a bar at the bottom, the
      page scrolls, and under *Active plans* each fight has its two menus below its name. Make the window very
      wide: section titles stand beside their settings, and at last the rail becomes a list with the names beside
      the icons. In the import window at its smallest, **Fetch** stays in view at the bottom.
- [ ] **Fonts.** On Windows, the text is Segoe UI and so looks different from Dalamud's own windows. Without that
      font (Wine, macOS), it is Dalamud's Noto Sans. Japanese action names (Japanese client) show no boxes or
      question marks.
- [ ] **Keyboard.** Ctrl+click a slider in **General**: it becomes a field for a typed value, and Tab goes on to
      the next slider. In the form of the import's review (§2.3), Tab goes from the offset to **Target** and
      **Note**, and the field you are in has a blue outline. Escape closes a dialog (*Delete this plan?*, §2.3)
      and leaves the window open, also when you hold the key; press it again and the window closes. With a
      controller, **Control plugins via gamepad** on in **Look & Feel** and L1+L3 pressed, a blue outline shows
      which control you are on.
- [ ] **Title-bar menu.** The menu in the title bar (pin, click-through, opacity) has MitCue's colours, and its
      boxes, its button and its slider are easy to see, also when the window is collapsed.
- [ ] **Overlay size and opacity.** **Size** makes the whole overlay larger or smaller, and its text is sharp
      again soon after you let go of the slider. **Background opacity** fades only the background: at 0, the
      texts, the icons, the blue *Now* row and *Done*, *Missed* and *Ready in 3 s* are still there and easy to
      read. With a light Dalamud style, the overlay's text turns light below 0.50.
- [ ] Set **Size** and **Background opacity** back as you like them, and turn **Always show** off.

### 2.2 `/mitcue preview top` (15–20 minutes, near a striking dummy)

- [ ] `/mitcue preview top` prints *Preview started: TOP, "<plan>" as <JOB>, column "<column>", 1x; N entries
      are yours.* As White Mage: `"NoirMit - WHM" as WHM, column "White Mage"`, 57 entries. As Scholar:
      `"LPDU TOP Mitigation" as SCH, column "H2 SCH"`, 31 entries. N must not be 0. If chat says *No entries
      match*, fix **My column** first.
- [ ] The overlay's header shows *Preview 1x*, *TOP* and *Pull in 10.0 s*, and counts down. Any pre-pull entries
      appear during the countdown.
- [ ] At zero the header changes to *TOP · P1: …* and, at the right, the clock *0:00*, which runs in real time.
- [ ] Each reminder appears about 15 s before its press time and counts down. About 1.5 s before, its row turns
      blue and shows *Now*, and the sound plays once (later for a call whose effect, used 1.5 s before its press
      time, would end less than 1 s after the hit: then once a use lasts that long, or at its press time).
- [ ] Icons, action names in your client language, and the mechanic names and targets/notes (*on MT*) under them
      look right for your plan.
- [ ] At the striking dummy, use an action while it shows *Now*: its row then shows *Done* with a check mark. Let
      another one pass: it shows *Missed* with an exclamation mark when its window ends: just before the hit for
      mitigation, shields and heals placed before the damage (Liturgy of the Bell, Excogitation), 5 s after the
      press for heals used after the hit. Both disappear after about 3 s.
- [ ] Use an action long before its reminder. Note whether the reminder later shows *Done early* or stays open.
- [ ] `/mitcue preview top p3` (also try `p5` and `p6`): the preview restarts, and about 2 s after the
      simulated pull the clock jumps to the phase (P3 starts at 6:40). Earlier phases' reminders are skipped.
- [ ] **General** > turn on **Run previews at 4x speed**, then restart: the header shows *Preview 4x*. Let one
      preview run to the end: chat says `[Preview] TOP pull ended (preview finished): … done, …
      missed …`, then *Preview finished.*
- [ ] `/mitcue preview` while a preview runs prints *Preview stopped.*, and the overlay goes back to what it
      showed before (usually nothing).
- [ ] `/mitcue preview tea` plays *LPDU TEA Heal/Mit*: as White Mage `"LPDU TEA Heal/Mit" as WHM, column
      "White Mage"`, as Scholar `"LPDU TEA Heal/Mit" as SCH, column "Scholar"`. With `/mitcue preview tea
      p3`, the DPS check's calls show their J Wave as the mechanic: the sheet's *Jwaves (4)* row is *J Wave 5
      (Brute Justice at 4 Damage Up stacks)*. As White Mage, its Temperance turns *Now* only once J Wave 4 has
      hit (at 720.2, 12:00 on the clock), without the usual 1.5 s lead. With `/mitcue preview tea p2`, the
      *Photon* calls (White Mage: Asylum and Plenary Indulgence; Scholar: Indomitability, Recitation,
      Deployment Tactics, Dissipation) are its heal-up: **Debug** > *reminders* lists them with press 263.5
      and hit 262.5. They still turn *Now* 1.5 s before the press, at 262.0 (4:22 on the clock), just before
      Photon lands.
- [ ] `/mitcue preview dmu` says *No plan for Dancing Mad (Ultimate). Import one in /mitcue > Plans.*
- [ ] **Overlay** page:
  - [ ] dragging the overlay works and the position is kept after a reload;
  - [ ] **Lock the position** stops dragging;
  - [ ] **Click-through** lets clicks reach the game;
  - [ ] **Size**, **Background opacity**, **Maximum rows** and each switch under *Shown in the overlay* change
        the overlay;
  - [ ] after the update from 0.1.0.10, an overlay that was close to the bottom of the screen shows all its rows
        (they are higher now), and stays where you drag it from then on;
  - [ ] **Reset position** moves it back;
  - [ ] **Always show** shows sample rows under a header with *Sample* and *Drag to move* when nothing runs. Turn
        it off again: while it is on, the overlay shows these sample rows in §2.4 and instead of *Waiting for the
        pull* in §2.5.
- [ ] **General** > turn on **Show my co-healer's calls**, then restart the preview. As Scholar on LPDU, the H1
      columns' calls appear dimmed with their column before the action, like *H1 WHM · Temperance* (outside a
      party *H1 AST* too; in a party, *H1* and only the columns of the party's jobs), never *H2 SGE*. As White
      Mage, *NoirMit - WHM* has no Scholar column, so first choose *LPDU TOP Mitigation* under **Active plan**
      (your own calls are then LPDU's *H1 WHM*, 11 entries): the H2 columns' calls appear dimmed with *H2 SCH*
      (outside a party *H2 SGE* too), never *H1 AST*. All rows are in press-time order (rows for the same
      moment: yours first, then your co-healer's, each in the plan's order, done or not; as Scholar, your
      Expedient and Summon Seraph for P3's Hello World round 2 come before the White Mage's Temperance, which is
      first in the plan), and your own rows are never pushed out. White Mage: afterwards, set **Active plan**
      back to *Automatic (the bundled plan for this job, else my own)*.
- [ ] **Debug** during a preview: the *Preview* section shows *sim clock …; events played/total*, and the
      reminder list changes state as the preview runs.

Cooldown and resource warnings (*Ready in N s*, *No Lily*) never appear in previews. They are checked in §2.5.

### 2.3 Import (20 minutes, anywhere)

- [ ] `/mitcue import` opens *MitCue: import a plan* at its first step, **Source**. **Import from sheet…** on the
      **Plans** page does the same.
- [ ] **Google Sheets or Docs link**: paste the link of the LPDU sheet and click **Fetch**. *Downloading the
      sheet... (N s)* and **Cancel** show at the right of the steps, then **Options** opens, with *Source: Google
      Sheet "…" (N tabs)* under its title. The tab list shows `P1/P2` and `WAR/DRK`, not `P1P2` and `WARDRK`
      (those mean Google's tab list did not arrive within 3 s of the sheet, or could not be read: note it).
- [ ] A link to a sheet that is not shared publicly gives a message about sharing (*Anyone with the link*) in a
      banner above the page.
- [ ] **Options**: after *Looking at the tabs...*, your tabs and columns are ticked, and your columns are
      marked *You*. **Import and review**: the review lists the entries, and next to its title are the counts of
      entries with errors and warnings, and of warnings in **Notes**.
- [ ] **Review**: filter with the search box, the column menu (*My calls (<JOB>)*) and the menu beside it (*Only
      problems*). Select a row: its form shows beside the table, or under it when the window is narrow. In the
      form, drag the number under **Seconds from the hit** (*Automatic (from the action)* in the menu beside it
      sets it back), choose another **Mechanic** and tick **Optional**. Delete an entry with the bin in its row,
      then click **Undo delete (1)** under the table. Each change re-checks the row.
- [ ] Replace a note with an action (click the note under **Press** and choose the action): *Read "…" = … in
      later imports too?* appears. Click **Remember it**, then import again (**Back**, **Import and review**,
      **Replace the review**): that shorthand is now read as the action. **Forget it**, which takes the button's
      place after **Remember it**, removes it.
- [ ] **Continue to save**: *N entries apply to you as <JOB>.* shows, and **Make it my active plan for … as …** is
      ticked. **Save plan**: chat says *[MitCue] Saved plan "…" (N entries, active for TOP as <JOB>…)* and the
      window closes. The **Plans** page lists the plan as *user, google-sheet* and shows it, without *Automatic*
      under it, for your job.
- [ ] Import the same sheet again: at **Save**, **Save as** offers *Replace "…"*.
- [ ] **Paste cells**: copy one tab's cells (with the header row) in Google Sheets, **Paste from clipboard**,
      **Read the cells**; then **Change source**, paste another tab and **Add as another tab**. Pasting two tabs
      with different header rows at once (LPDU's P1/P2 and P3) warns about several header rows; one tab of LPDU's
      TEA sheet, which repeats its header for each phase, gives no warning.
- [ ] **AI route**: choose the fight and your job, **Copy AI prompt**, paste it into an AI chat with the plan,
      paste the answer back, **Check the YAML and review**. Unknown mechanics or actions show as errors in the
      review.
- [ ] The link of LPDU's TEA sheet, **Fetch**, and in **Options** the fight *The Epic of Alexander (Ultimate)*:
      the column list ends with *Always imported: Extras, N calls for the jobs they name*, and **Slashes** shows
      *Automatic*. **Import and review**:
  - [ ] **Notes** (beside **Entry**, above the form) says that `/` between actions of one job is read as 'and'.
  - [ ] As White Mage, type *G52* into the search box: the Gavel Asylum ('LL/BJCC'!G52) shows the offset
        *-1.5 s*, without *auto*, and its form the note *Asylum at p2.gavel is planned 85.8 s after the Asylum
        at p2.photon_1 (recast 90.0 s): it is pressed 1.5 s before its hit instead of 7.2 s, so that its Now cue
        comes when Asylum is ready again.*
  - [ ] As Scholar, *E46*: the Water 2 Sacred Soil shows *-2.4 s* with such a note. *E21*: the form of the J
        Wave 5 call ('Alex Prime/PA'!E21) reads *Pressed later: Sacred Soil, Summon Seraph, Consolation at
        12:00.2 (-2.7 s)*.
  - [ ] Choose *Automatic (from the action)* in the menu beside that offset (G52 or E46): the row now shows
        *auto*, and the note is gone.
  - [ ] **Back**, set **Slashes** to *Either one (TBN/Oblation)* and import again (**Replace the review** when it
        asks): the note says 'either one', and your column's `Asylum/Plenary` ('LL/BJCC'!G40, as White Mage) or
        `Soil/Reci/Deploy/Whisper` ('LL/BJCC'!E13, as Scholar) is one call with a choice of its actions instead
        of two or four actions.
  - [ ] **Back**: hovering the info icon (a circled *i*) next to **Slashes** shows the automatic rule and says
        that the cells of every tab count.
  - [ ] **Use the AI route** (under *Not reading it right?*), then **Copy AI prompt**: the prompt says *For the
        plan below, the player chose in MitCue's import options to read "/" between actions of one job as either
        one: do the same.* As Scholar, the next rule begins *This sheet numbers its Seraph calls*. Close the
        window without saving.
- [ ] Close the window during a download: it is cancelled, and reopening shows the window as you left it.
- [ ] **Share codes** (**Plans** > *Import a share code*): **Make it my active plan as <JOB>** shows under the
      box, above **Import share code**, unticked. Tick it. **Copy share code** of your job's automatic plan
      (*NoirMit - WHM* as White Mage, *LPDU TOP Mitigation* as Scholar), paste it into **Share code**, **Import
      share code**: it is listed as *user* instead of *bundled*, and the message above the page ends *It is your
      active plan for TOP as <JOB>.* Delete it (the bin in its row, then **Delete plan** in the dialog): the
      bundled plan is back. A damaged code gives a message under the box instead
      of a plan.
- [ ] Untick **Make it my active plan as <JOB>** and import the co-healer's plan's code. As White Mage, *LPDU TOP
      Mitigation*'s: the message ends *Your active plan for TOP as WHM stays "NoirMit - WHM": choose this one
      under "Active plans" to use it.*, and with the **Job** menu on WHM the TOP row still shows *NoirMit - WHM*.
      As Scholar, *NoirMit - WHM*'s: *It has no calls for SCH: choose it under "Active plans" for the job it is
      for.*
- [ ] No **Problems** banner shows, apart from plan-check warnings you caused on purpose.
- [ ] Clean up before §2.5: delete every plan you saved in this section (the bin, then **Delete plan**). Since the
      share-code step, the TOP row for your job reads *NoirMit - WHM* (White Mage) or *LPDU TOP Mitigation*
      (Scholar) without *Automatic* under it: deleting the share-code copy of a bundled plan leaves that bundled
      plan chosen (deleting any other plan you made active sets the row back to automatic). Choose *Automatic (the
      bundled plan for this job, else my own)*: the row must then read *NoirMit - WHM* or *LPDU TOP Mitigation*
      with *Automatic* under it.

### 2.4 A simple fight (10 minutes: a dungeon boss or a trial)

This checks the game event capture outside MitCue's fights. MitCue shows no reminders here. Event capture
for a recording, and the recording itself, only run in a duty or a fight zone: a striking dummy in a town or
the open world records nothing.

- [ ] Before you pull, turn on **General** > **Record pulls**. Inside the duty this also switches event capture
      on.
- [ ] The status line reads *No supported fight in this zone (…)*. The overlay stays hidden unless a preview runs
      (with **Always show** off).
- [ ] **Debug** > *Game*:
  - [ ] `ActionEffect hook: enabled at 0x…`. Anything else (*unavailable*, *failed*) is a bug to report;
  - [ ] `observed` goes up as people use actions;
  - [ ] `cast polling True; casts seen …` goes up when enemies cast;
  - [ ] `effective level` shows the synced level in a level-synced duty;
  - [ ] `in combat` follows the fight.
- [ ] **Debug** > *Last 50 events*:
  - [ ] boss casts appear as `StartsUsing <id> <action> by "<enemy>" 3.0s`;
  - [ ] your own actions appear as `Ability … by you`;
  - [ ] pulls show `InCombat 1` / `InCombat 0`;
  - [ ] a wipe or leaving the zone shows `Reset Wipe` / `Reset LeftZone`.
- [ ] **Debug** > *Recent own uses* lists your actions `via ActionEffect`. As Scholar, use Whispering Dawn:
      it is listed once, never twice. Usually that is `via ActionEffect`, because your own command's effect
      arrives before the fairy's, and the fairy's then counts as the same use. If the command itself sends no
      effect, it is `via Pet`. Note which one you saw.
- [ ] Type `/countdown 10`: **Debug** shows `countdown 9.6` counting down, then `-` after the pull.
- [ ] The **General** page shows *Recording to <zone>-<date>-<time>.jsonl (N lines)* under **Record pulls**, and N
      goes up. Open the file in a text editor: the first line is a `Header` with the zone id and MitCue version.
      Check that no player names appear anywhere in it.
- [ ] No **Problems** banner shows.

### 2.5 TOP

Before the first pull (turn on **Record pulls** before you zone in):

- [ ] The status line reads *Ready: NoirMit - WHM (57 of 57 entries are yours).* as White Mage, *Ready: LPDU
      TOP Mitigation (31 of 475 entries are yours).* as Scholar. Other values mean another plan or column is in
      use (see the clean-up at the end of §2.3). The overlay shows *TOP* and *Waiting for the pull*, with the
      plan's name below.
- [ ] **Debug** > *Live session*: `player: WHM level 90, slot H1, column White Mage; entries 57 own` (as
      Scholar: `player: SCH level 90, slot H2, column H2 SCH; entries 31 own`), and `plan automatic True`.
- [ ] Type `/countdown 20`: the header shows *TOP* and *Pull in 19.x s*, and counts down. The bundled plans have
      no pre-pull calls, so no reminder is listed yet; the first ones appear about 25 s after the pull (6 s on
      *Carry the Clear - SCH*). Cancel the countdown: the header goes back to *Waiting for the pull*. On a plan
      with pre-pull calls (such as shields), they count down with the countdown, clear when it is cancelled
      and start over with a new one.

During pulls:

- [ ] At the pull, the header switches to *TOP · P1: …* with the clock at *0:00*, within about a second of combat
      starting. **Debug** > *last syncs* shows a line ending in `(start)`.
- [ ] P1 reminders line up with the mechanics. For any reminder that feels early or late, note the mechanic
      and the difference in seconds.
- [ ] At each phase change (P2 at the Firewall cast, P3, P4, P5 at Blue Screen, P6 at Blind Faith) the clock
      jumps to the new phase. *last syncs* shows `(jump)` lines and the `jumps` count goes up. Reminders from
      the skipped stretch do not fire (with **Show skipped calls** on, they show *Skipped*). A call for the end
      of a phase turns *Now* at the jump that cuts that phase short: on *Carry the Clear - SCH* (if the Scholar
      chooses it under **Active plan**), *Deploy just before P3 ends*.
- [ ] Holding a long cooldown so that it is not back in time shows *Ready in N s* in amber. Running out of
      Lilies or Aetherflow shows *No Lily* / *No Aetherflow*.
- [ ] Your presses turn rows to *Done*. With **Show my co-healer's calls** on: as Scholar on LPDU next to a White
      Mage, only the White Mage's columns show (*H1* and *H1 WHM*, no *H1 AST*), and those rows turn to *Done*
      when the White Mage presses. As White Mage on *NoirMit - WHM*, no co-healer rows show: that plan has no
      Scholar column.
- [ ] If you die, the reminders keep running until the wipe.
- [ ] After a wipe: chat shows `TOP pull ended (wipe): N done, M missed. Missed: …`, the overlay goes back to
      *Waiting for the pull*, and the next pull starts cleanly.
- [ ] Switch plan or column between pulls: the status line updates. Switching during a countdown takes
      effect at once while no reminder is listed (the bundled plans have no pre-pull calls); switching during
      a pull, or after the countdown's "0", only takes effect after the pull. Switch back to the automatic
      plan and the suggested column afterwards.
- [ ] `/mitcue reset` during a pull clears the reminders without a summary. Note whether MitCue picks the
      fight up again before the pull ends. The next pull must work normally.
- [ ] Optional: `/xlstats` opens Dalamud's plugin statistics. It lists no plugins until you switch tracking
      on: tick **Enable Draw Time Tracking** on the **Draw times** tab and **Enable Framework Update
      Tracking** on the **Framework times** tab. Play for a few minutes, then read MitCue's rows and note
      anything noticeably high.

After the session:

- [ ] Turn off **Record pulls**, or leave the zone, so the recording file is closed.
- [ ] Send the recording and a debug report copied right after a problem pull (§2.7), with your notes.

### 2.6 Reading the Debug page

The Debug page rebuilds its text four times a second. **Copy to clipboard** copies the whole report.

| Section | What good looks like |
|---------|----------------------|
| **Game** | Logged in, the right zone name, job and synced level. `ActionEffect hook: enabled`. `observed` and `casts seen` go up in fights |
| **Data** | Every fight listed with its zone, level, phases and mechanics. Action catalog and aliases *loaded*. The plan count and the plans folder |
| **Live session** | The fight, plan, player (job, level, slot, column), own and other entry counts. `faulted False`; `rebuild pending True` only while a change waits for the pull to end; `plan automatic` tells whether the plan was chosen for you. Then `mode` (Idle, Countdown, Running), `timeline running`, `time`, `phase` |
| **last syncs** | One line per sync: `[clock] from -> to line N "entry" <sync>`, with `(start)` at the pull and `(jump)` at phase pushes. Large `from -> to` differences outside phase changes mean the sync is off. Report them |
| **reminders** | Every reminder with its state, `press`, `hit`, the `[earliest, latest]` window, the action, the mechanic id and, if used, `used <time>` with `(early)`. `readyIn` and `no-resource` show the warnings. Then `entries not scheduled` (entries whose mechanic the fight doesn't have) and `own uses seen by the scheduler`, with the reminder each use counted for |
| **Preview** | `not running`, or the preview's description, simulated clock and events played |
| **Recorder** | Whether it is enabled and active, the current file, the line count and the folder |
| **Last 50 events** | Enemy casts and abilities, your own abilities, combat changes and resets, with their clock times. Other players' and pets' actions are left out; your pet's show under *Recent own uses* |
| **Recent own uses** | Each detected use of yours and how it was found: `ActionEffect`, `Pet` or `Recast` |
| **Problems** | `none`, or each problem with when it last happened and how often |

Buttons:

- **Reset live session**: the same as `/mitcue reset`.
- **Reload data**: drops the fights, timelines, actions and aliases; they load again on the next frame. It
  stops a running preview. The live session keeps the data it was built with and a running pull carries on;
  `/mitcue reset` rebuilds the session with the reloaded data. Plans are not affected: **Plans** > **Reload
  plans** re-reads them.
- **Clear problems**: empties the list.

### 2.7 Sending a recording

1. Turn on **Record pulls** *before* you enter the zone. A file starts when you zone in, and every pull of that
   visit goes into it.
2. When you're done, turn off **Record pulls** or leave the zone. This closes the file. MitCue also writes to
   it every couple of seconds while it is open.
3. Open the folder shown under the switch, or under *Recorder* in the debug report. On Windows that is
   `%AppData%\XIVLauncher\pluginConfigs\MitCue\recordings\`.
4. Pick the file by zone and time: `1122-20261111-203015.jsonl` is TOP, entered at 20:30:15. TEA files start
   with `887-`, DMU files with `1363-`.
5. Zip it, since these files compress well, and send it together with:
   - the debug report copied right after the pull in question;
   - which pull(s) and roughly what fight time;
   - what you expected and what you saw.

Format: one JSON object per line. The first line is a `Header` (format version, zone id, start time, client
language, MitCue version). After that come `CombatStateChanged`, `CastStarted` (action id, caster id and
name, cast time, target id), `AbilityResolved` (action id, caster id, player/local flags, NPC name only for
non-players, target ids), `DutyReset`, `CountdownStarted`/`CountdownEnded` and `OwnUse` (action id and how
it was detected), each with the monotonic time `t` in seconds. Player names are never written.
