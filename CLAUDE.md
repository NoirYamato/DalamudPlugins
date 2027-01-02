@AGENTS.md

# NoirMech

NoirMech is a fork of [AnoMech](https://github.com/anomek/AnoMech). `AGENTS.md` above is upstream's guide. This file is
the start of NoirMech's own: the rules every job follows and where the rest is. The rest is in `guide/`, one file a
topic, and nothing loads it by itself.

## Before you change anything
- Find the job in the lists below and read its files whole. For a fight that is its phase's file and its family's
  `shared.md` where there is one; most phases also play on pieces that another file describes.
- Look up a class, a helper or a trap that isn't the fight's own in `guide/shared-pieces.md`, or search `guide/` for its name.
- A title in brackets in these files, such as (Start from), is a title in the lists below. A fight's may carry its family's
  name: (TOP P6) is P6 under TOP, (AMT Pari) is Pari on AMT's line.
- UNVERIFIED marks what was never seen in the game or its logs.

## Rules for every job
- Keep upstream's files as close to upstream as possible, so release merges stay easy: NoirMech's code goes in files of its
  own. List an edit in an upstream file in `guide/upstream-changes.md` (a fight's) or `guide/upstream-changes-engine.md`.
  `AGENTS.md` stays byte-identical to upstream but for its one bullet on cloud sessions.
- Namespaces, project and folder names keep the AnoMech name. Text a player sees says NoirMech, through
  `Plugin.DisplayName` (Rename).
- Both repositories are public through the plugin repo. Commit as `65841618+NoirYamato@users.noreply.github.com`, and never
  write one of the user's identity terms into either (Repos, branches, releases).
- `noirmech-stable` is pushed to `NoirYamato/DalamudPlugins` only, never to the private fork. A release needs the user's
  go-ahead. Don't bump `<Version>` by hand.
- The full test gate and every heavy run go in the cloud (`tools/cloud-gate.sh`), never on the development PC, which
  freezes under them; there, at most one `dotnet test` at a time, at Idle priority and on a few CPUs. A cloud session
  loses a background run as its turn ends, so wait for it in the same turn (Build and test).
- The user's ACT logs hold other players' names: read them where they are, never copy them, and put no log line in the repo.
- Change a strat's bot movement only with the suites its fight's file names for it green: a human suite, a margin suite,
  sometimes more. Bots alone don't show what goes wrong beside a human. UCoB, DMU and FRU have no human suite but
  FRU's P2 crystals and Crystallize Time.
- Before a new phase ships, its visuals and the boss's auto-attacks are checked against the user's logs and the game's data,
  and what couldn't be confirmed is listed when asking to release.
- A new phase also has its Start from, its spoken lines, buckets of its own in the gate (Build and test) and, but for a
  fight's first, The fight so far. No test fails when one of them is missing.

## Keeping the guide
- This file loads whole at the start of a session only while it is short. Keep it, without `AGENTS.md`, under 200 lines and
  25,000 characters: a new fight or feature gets one line in the lists, and its detail goes in its own file in `guide/`.
- Keep each file in `guide/` under 40,000 characters, about what the Read tool gives of one at once (a shell's `cat` is cut
  sooner), and split one that grows past it.
- Put a finding in the file of the fight or feature it is about, and correct what it makes untrue rather than adding beside
  it. A piece or a trap that other work needs gets its line in `guide/shared-pieces.md`.
- Name another file by its path from the root, such as `guide/top/p6.md`, never as "above" or "below".
- A branch from before the split (2026-12-26) still has the old single `CLAUDE.md`. When merging one, keep this file and
  move what the branch added into the topic's file.

## Working on the project
- Shared pieces and traps: `guide/shared-pieces.md`. Which file describes a class, helper, test tool or trap that more than one fight needs.
- What NoirMech changes in upstream: `guide/upstream-changes.md` by fight, `guide/upstream-changes-engine.md` by feature. New files and
  edits in AnoMech's files. DMU's and some Core pieces aren't in them; `git diff v0.5.3.0` shows everything.
- Merging AnoMech's next release: `guide/merging.md`. `upstream-check.ps1`, how past conflicts were settled, what v0.5.3.0's engine changed.
- Repos, branches, releases: `guide/releases.md`. `publish.ps1`, the version number, the green stamp, the identity scan.
- Build and test: `guide/testing.md`. `dotnet test`, `tools/test.ps1`'s shards, buckets and `-Phase`, the cloud gate, soaks, `StratLintTests`.
- Pull-log report: `guide/pull-logs.md` (how to run one, reading ACT logs, TOP), `guide/pull-logs-tea.md`,
  `guide/pull-logs-ucob.md` (each with its own filter's name).
- Rename, AnoMech alongside, Install source: `guide/beside-anomech.md`. What keeps AnoMech's name, and when NoirMech refuses to run.

## Features and the engine
- Start from: `guide/start-from.md`. Later starts within a phase, `PhaseClock`, `LastSpots`, statuses carried in.
- The fight so far: `guide/fight-so-far.md`. The earlier phases' stand-ins at a later phase's start.
- What a hit shows before it lands, An enemy's gear and body, An enemy's name, Sent before a spawn lands: `guide/what-the-client-needs.md`. What the
  game client must be sent, and when, for casts, looks and signs to show.
- Spoken lines: `guide/spoken-lines.md`. Boss lines in a box, in chat and as barks, and the tables that hold them.
- Limit breaks' lock: `guide/limit-breaks.md`. How long each limit break holds its user.
- The player's own actions: `guide/own-actions.md`. Animation locks, tank cooldowns by a duty's level, job gauges, `JobReplayTests`.
- LPDU strat timing: `guide/strat-timing.md`. `arrivalTime`, the deferred `MoveTo`, the order of `AiStrats`; TOP P2's symbol flex.
- The bots' contact planner: `guide/contact-planner.md`. `ContactTraffic`: walking bots past each other and a human.
- Four-player duties: `guide/four-player.md`. Criterion and Quantum rooms, light parties, the pieces their fights share.
- Starting and leaving a run: `guide/starting-and-leaving.md`. The first start's wait for the arena, cooldowns and forced walks
  after a run, ready checks and party changes told during one, the return prompt kept shut (`ReturnPrompt`).
- Pause, Retry and Drill: `guide/pause-retry-drill.md`. Halts and `ActorFreeze`; replaying a roll, auto-restart, the streak.
- Setup memory and Rotate: `guide/setup-memory.md`. `setup.json`, what a settings row must survive, seat rotation, renamed entries.
- The bots' looks: `guide/bot-looks.md`. `BotLooks`: a random body for every seat, once a stay; what `CharaMakeType` offers; `BotWeapons`.
- The bots' rotations: `guide/bot-rotations.md`. `BotAttacks`: jobs' actions at the boss, for show; `HoldFire`, `Spares` and `First` for a fight's rules.
- Interface, Run bar: `guide/interface.md`. The `Look/` kit, `SettingsGrid`, the main window, `tools/ui-preview.sh`, the compact run view.

## Fights
TOP, The Omega Protocol (`Scenarios/Top/`)
- P1 Omega: `guide/top/p1.md`. Program Loop, Pantokrator, Wave Cannon Kyrios.
- P2 Omega-M and Omega-F: `guide/top/p2.md`. Firewall, Solar Rays, Party Synergy, Limitless Synergy, Cosmo Memory.
- P3 Omega Reconfigured: `guide/top/p3.md`. Intermission, Hello World, Monitors; `Automarks`.
- P4 Blue Screen: `guide/top/p4.md`. Wave Cannon rounds, line stacks, the melee limit break.
- P5 Run: Dynamis: `guide/top/p5.md`. Delta, Sigma, Omega, Solar Rays, Blind Faith.
- P6 Alpha Omega, "the P6 Gauntlet" in code: `guide/top/p6.md`. Its parts, the limit break plan and gauge (`TopP6LimitBreaks`).

DSR, Dragonsong's Reprise (`Scenarios/Dsr/`)
- What its phases share: `guide/dsr/shared.md`. `DsrZone`, actors, mistakes, health bars, music.
- P1 Adelphel, Grinnaux and Charibert: `guide/dsr/p1.md`. Hyperdimensional Slash, Heavensflame, interrupts.
- P2 King Thordan: `guide/dsr/p2.md`. Strength and Sanctity of the Ward, Skyward Leap, comets.
- P3 Nidhogg: `guide/dsr/p3.md`. Dive from Grace, towers, Drachenlance, Soul Tethers.
- P4 The Eyes: `guide/dsr/p4.md`. Hatebound trades, orbs, Mirage Dive, Steep in Rage.
- Rewind: `guide/dsr/rewind.md`. Planar Prison, the limit break on Haurchefant, the spear.
- P5 King Thordan II: `guide/dsr/p5.md`. Wrath and Death of the Heavens, Doom, Meteor Circles.
- P6 Nidhogg and Hraesvelgr: `guide/dsr/p6.md`. Wyrmsbreath, Mortal Vow, Akh Afah, Hallowed Wings, Wroth Flames.
- P7 Dragon-king Thordan: `guide/dsr/p7.md`. The Edges, Exaflare, Akh Morn, Gigaflare, Trinity.

TEA, The Epic of Alexander (`Scenarios/Tea/`)
- What its phases share: `guide/tea/shared.md`. `TeaPresses`, `TeaBoss`, `TeaLiquidRage`, `TeaParty`, `TeaBossCone`.
- TEA P1: `guide/tea/p1-limit-cut.md`. The zone, its rim, waymarks and weather, and Limit Cut.
- TEA P1 Living Liquid: `guide/tea/p1-living-liquid.md`. Protean 1, Cascade 2, tornado water, Throttle, the Liquid Hand.
- TEA P1 Living Liquid, the pull: `guide/tea/p1-pull.md`. Fluid Swing and Strike, Jagd Dolls, the Provoke swap.
- TEA P2 BJCC: `guide/tea/p2.md`. The whole phase: both bosses, Nisi, the compressed debuffs, tornadoes, handovers, tests. Read it with
  the part's own file:
  - `guide/tea/p2-chakrams.md`: Judgment Nisi, first water and lightning, Steam Chakrams, Hawk Blasters.
  - `guide/tea/p2-missile-command.md`: missiles, mines, ice, sludge, Enumerations, the second Nisi pass.
  - `guide/tea/p2-verdict.md`: Final Judgments, Plasma Shield, Flarethrower, Propeller Wind, Gavel.
  - `guide/tea/p2-super-jump.md`: Photon 2, Double Rocket Punch, Super Jump, Apocalyptic Ray, the scripted human.
- TEA P3 Alexander Prime, TEA P3 Wormhole: `guide/tea/p3.md`. Temporal Stasis, Inception, Wormhole, Divine Judgment.
- TEA P4 Perfect Alexander: `guide/tea/p4.md`. The whole phase: clock, weather, autos, `TeaPlaints`, `TeaTankShare`, tests. Then the part:
  - `guide/tea/p4-final-word.md`: the march, Ordained Motion and Stillness, Optical Sight.
  - `guide/tea/p4-alpha.md`, `guide/tea/p4-beta.md`: both Fate Calibrations.
  - `guide/tea/p4-judgment.md`: Almighty Judgment, Irresistible Grace, Temporal Prison.

UCoB, The Unending Coil of Bahamut (`Scenarios/Ucob/`)
- UCoB, what its phases share: `guide/ucob/shared.md`. Seats, waymarks, weathers, unseen casters, `TankPresses`.
- P1 Twintania: `guide/ucob/p1.md`. Neurolinks, twisters, Liquid Hell, hatches.
- P2 Nael deus Darnus: `guide/ucob/p2.md`. Quotes, Thunder, Fire and Ice, Doom, divebombs, Hypernova.
- P3 Bahamut Prime: `guide/ucob/p3.md`. The trios, Tenstrike, Grand Octet.
- P4 Twintania and Nael: `guide/ucob/p4.md`. P5 Golden Bahamut: `guide/ucob/p5.md` (Morn Afah, Akh Morn, Exaflares).

UWU, The Weapon's Refrain (`Scenarios/Uwu/`)
- P1 Garuda: `guide/uwu/p1.md`. Also `BossAutoAttacks` and `UwuLight`, which other phases and fights play on.
- P2 Ifrit: `guide/uwu/p2.md`. Nails, Searing Wind, dashes. Also `UwuZone.TurnTo`.
- P3 Titan: `guide/uwu/p3.md`. Geocrush, gaols, Tumults. Also Titan's bots' `NearestClear`.
- P4 Ultima: `guide/uwu/p4.md`. Predation, Annihilation, Suppression, Aetheric Boom, Primal Roulette.

DMU, Dancing Mad, `Umad` in code (`Scenarios/Umad/`)
- P1 Kefka: `guide/dmu/p1.md`. P2 Forsaken Kefka: `guide/dmu/p2.md`. P3 Exdeath and Chaos: `guide/dmu/p3.md`.
- P4 Kefka Says: `guide/dmu/p4.md`. P5 Ultima Kefka: `guide/dmu/p5.md`.

FRU, Futures Rewritten (`Scenarios/Fru/`)
- P1 Fatebreaker: `guide/fru/p1.md`. Utopian Sky, Fall of Faith, towers. Also `FruLpdu`, which every phase reads.
- P2 Usurper of Frost: `guide/fru/p2.md`. Diamond Dust, Mirror Mirror, Light Rampant, the ice veil.
- P3 Oracle of Darkness: `guide/fru/p3.md`. Ultimate Relativity, Apocalypse.
- P4 Usurper and Oracle: `guide/fru/p4.md`. Akh Rhai, Darklit Dragonsong, Crystallize Time.
- P5 Pandora: `guide/fru/p5.md`. Fulgent Blade, Paradise Regained, Polarizing Strikes.

Four-player fights, each with `guide/four-player.md`
- ASS, Another Sil'dihn Subterrane: Silkie `guide/ass/silkie.md`, Gladiator `guide/ass/gladiator.md`, Zeless Gah `guide/ass/zeless-gah.md`.
- AMR, Another Mount Rokkon: Shishio `guide/amr/shishio.md`, Gorai `guide/amr/gorai.md`, Moko `guide/amr/moko.md`.
- AAI, Another Aloalo Island: Ketuduke `guide/aai/ketuduke.md`, Lala `guide/aai/lala.md`, Statice `guide/aai/statice.md`.
- AMT, Another Merchant's Tale: Darya `guide/amt/darya.md`, Lone Swordmaster `guide/amt/lone-swordmaster.md`, Pari `guide/amt/pari.md`.
- TFV Quantum 40, The Final Verse at forty offerings: `guide/tfv/quantum-40.md`.
