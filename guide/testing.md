# Build and test

- .NET 10 SDK. `dotnet build` from the repo root gives `AnoMech/bin/x64/Debug/NoirMech.dll`; load it through
  Dalamud's Dev Plugin Locations with any installed NoirMech or AnoMech disabled.
- `dotnet test` runs both test projects. For a soak, pass
  `-- 'TestRunParameters.Parameter(name="SunnySeeds", value="2000")'` from Git Bash (PowerShell 5.1 strips the
  inner quotes) and filter with `Name~Synergy` (NUnit filters can't contain spaces). The soak runs under the
  catalog name, so a two-word scenario needs each word: `Name~Blue&Name~Screen`, not `Name~BlueScreen`, which
  only matches the scenario's own test classes.
- `tools\test.ps1` is the gate (`powershell -ExecutionPolicy Bypass -File tools\test.ps1`; `-Plan` prints its
  shards and their filters and runs nothing). It builds once, then runs AnoMech.Tests as `-Shards` parallel
  `dotnet test --no-build` processes and AnoMech.Relay.Tests as one more, prints each process's counts and time
  and one summary, and exits non-zero on any failure.
  - A run is green only when no test failed or ran twice, every process exited 0 with a readable trx, and
    AnoMech.Tests ran tests; in a full or quick run, where every process holds tests, each must have run some.
    The NUnit adapter only logs it when it can't load the test assembly (a dependency missing, say), and every
    shard then exits 0 with a trx of no tests, so a count over all processes isn't enough: the relay's tests alone
    would pass it.
  - The build is optimized (`-p:Optimize=true`, the user's ask, 2026-12-25), which more than halves the run: a full
    one took 145 minutes on 4 CPUs without it, and takes 35 with it and the lighter test helpers. It is still a Debug
    build, so `DEBUG` code is compiled and tested, and what ships is optimized too (`publish.ps1` builds Release). An
    incremental build doesn't notice `Optimize` change and would leave the old assemblies in place, so it passes
    `--no-incremental` and builds from scratch each time, about a minute in the cloud. A `NoirMech.dll` of about 8.5
    MB is optimized, one of 9 MB isn't. A plain `dotnet test` is still unoptimized: pass `-p:Optimize=true` to a build
    of a clean checkout for a soak.
  - Gentle by default: before it starts any process, git included, it drops itself to Idle priority on the
    `-Affinity` CPUs (`0xF0`, 4 of the 16), so the build, every test process and the test hosts those start are
    born there, and `-Shards` defaults to one per CPU in the mask (4); it restores its own priority on its way
    out. The build passes `--disable-build-servers`: Roslyn starts its shared compiler server at normal priority
    whatever its parent runs at. `-Affinity 0xFF00` makes it 8 CPUs, so 8
    shards, but no gate runs on the development PC any more (the release gate and heavy runs, later in this file).
  - The shards are dealt from `$Buckets` by each bucket's time, heaviest onto the lightest shard. A shard takes what
    its buckets match that no earlier shard took and the shard holding the rest takes everything else, so every test
    runs once, a new one included. When the shards' times drift apart, refresh the bucket times or split a bucket, and
    give a new fight's tests buckets of their own, or they pile into the rest's shard (UCoB's and UWU's ran it about
    17 minutes past the others at 0.5.2.17); keep `[Explicit]` tests out of every bucket, since a filter that selects
    one can run it.
  - The catalog's sunny days are split by family: `catalog-top`, `catalog-dmu`, `catalog-fru`, `catalog-tea`,
    `catalog-uwu`, `catalog-ucob`, `catalog-dsr`, `catalog-ass`, `catalog-amr`, `catalog-aai`, `catalog-amt` and
    `catalog-tfv`. `catalog-other` is for a family without one, none now, so its 0 s leaves it to the rest. TOP's and TEA's phases have a bucket or more for
    each human suite, the Wormhole's included
    (`tea-p3-wormhole-human`), and most have one for their other classes. UWU's tests have `uwu-p4-human` (Ultima's
    human suite), `uwu-human` (the other primals') and `uwu` (every other `Uwu*` class), UCoB's `ucob`, FRU's `fru`
    (upstream's drills' and NoirMech's phases') and `fru-human` (the human suites of P2's crystals and Crystallize Time) and DMU's `dmu` (every `Umad*` class). DSR's have `dsr-p1-human` to
    `dsr-p7-human` and `dsr-rewind-human`, a phase's human suite each, and `dsr`, every other `Dsr*` class. ASS's have one for
    each boss's human suite (`ass-silkie-human` and the like) and `ass`, every other `Ass*` class; AMR's, AAI's, AMT's
    and TFV's go the same way.
    The tests that play every fight's scenarios aren't split by fight: `pause`, `peer-parity`, `debug-bot-replay`, and in the
    rest `StratLintTests`, `StartFromTests`, `ShownEnemiesTests`, `FallingBehindTests` and `ResultMarkTests`.
    Upstream's ignored `LinkInterruptionTests` (Merging) fall to the rest too, skipped.
  - A bucket that carries a phase stays out of any other phase's run (what that run wants of it, as a DSR phase does
    of `dsr`, goes to the rest's shard). TOP's carry `P1` to `P6`, every `tea-p*` one `TeaP1` to `TeaP4`, DSR's human
    suites `DsrP1` to `DsrP7` and `DsrRewind` and `dsr` `Dsr`, and UWU's, UCoB's, FRU's and DMU's `Uwu`, `Ucob`, `Fru`
    and `Dmu`, their sunny days' buckets included (`catalog-top`, `catalog-tea` and `catalog-dsr` carry none).
  - Every bucket's time, and the rest's quick time (its part outside the human suites), is the sum of its tests'
    durations in the cloud gate at 5713aa96, optimized and with every shard busy, so `-Plan`'s seconds are a 4-CPU
    cloud container's. To refresh them, add up each bucket's `UnitTestResult` durations over a green full gate's
    `shard*.trx`.
  - `-Preset full` (the default) runs everything at the run settings' seeds: the tests' own times sum to about 2
    hours, which the buckets deal into 4 shards of about 31 minutes each. `-Preset quick` drops the `*HumanTests`
    suites and runs 4 sunny-day seeds and 1 pause seed (about 5 minutes a shard).
  - `-Phase P3` runs one TOP phase's `TopP3*` classes and the catalog-wide tests' cases for its scenarios, `-Phase
    TeaP3` TEA P3's `TeaP3*` classes, Wormhole's and Alexander Prime's, and the catalog-wide cases for Alexander
    Prime, `-Phase TeaP4` TEA P4's `TeaP4*` classes and the catalog-wide cases for "Perfect Alexander", and `-Phase
    DsrP1` to `DsrP7` and `DsrRewind` a DSR phase's `DsrP1*` to `DsrP7*` or `DsrRewind*` classes and the catalog-wide
    cases for its entry (about 3 minutes each with `-Shards 2`, DSR P2's and P5's about 5; a family's shared pieces'
    tests, `TeaPlaintsTests` or `DsrZoneTests`, are in none of them). `-Preset quick` goes with any of them, and
    `-SunnySeeds 2000` makes any of them a soak.
- A green full run of a clean tree writes `green <HEAD> full` to `TestResults\green-stamp.txt` (gitignored), which
  `publish.ps1` requires. A full run deletes it first, and one with uncommitted changes, `-NoBuild` or
  `-SunnySeeds`, or one HEAD moved under, writes none.
- The release gate runs in the cloud, never on the development PC, which hard-froze under full gates (the user's
  ask, 2026-12-18). `tools/cloud-gate.sh`, run from the root of a clean checkout of the commit in a Linux cloud
  container, installs what the container lacks (the .NET 10 SDK from Ubuntu's apt, pwsh 7.6.0 as a .NET tool, since
  7.7's package doesn't run, and Dalamud's dev files as `DALAMUD_HOME`) and runs `pwsh tools/test.ps1` on every CPU,
  passing on any arguments (`--setup` only installs). Its green full run writes the stamp in the cloud checkout; to
  publish, that file goes unchanged into the PC checkout's `TestResults` folder, where `publish.ps1` reads it. The
  stamp names the commit, so it gates only a `noirmech-stable` whose head is that commit (a fast-forward onto it
  keeps it). A cloud session reaps a background process when its turn ends: start the gate in the background and
  wait for it in the same turn. GitHub's proxy for cloud sessions refuses commit statuses, so the stamp can't travel
  as one.
- `test.runsettings` sets the seeds: `SunnySeeds` (40) for each catalog strat's sunny day and `PauseSeeds` (5) for
  `GamePauseTests`' sweep of every catalog strat with pauses; override either as above.
- `$LeftOut` lists upstream tests every gate leaves out for a fault of upstream's own; it is empty now. It held
  upstream's FRU P3 Ultimate Relativity [NA] sunny day and pause sweep until NoirMech's FRU phases took that drill off
  the menu: since upstream's `18a58e5e` (in bd24935) moved a 10 s DPS's eruption rewind toward its hourglass, the first
  laser the long DPS baits there can catch that DPS on the bots' jitter, and with its Dark Fire's Fire Resistance Down
  it dies to Sinbound Meltdown at 28.62 (2 sunny-day seeds of 3000). Ten of upstream's
  `FruP3UltimateRelativityScenarioTests` cases draw fresh seeds and play the strat unchanged up to that laser, so a
  full gate still fails on one of them about 1 run in 270 (`ThirdStackHoldsWithTheIceDpsInIt` on seed 2140715920 at
  the v0.5.2.0 merge, which fails on upstream's own code too). They stay in as that scenario's rule tests: a gate that
  fails on one with that death is run again. NoirMech doesn't fix upstream's FRU strats; its own FRU phases play
  LPDU's.
- A failure met in a gate while TEA P4 was built, not looked into or left out:
  `TeaP2BjccVerdictLpduAiTests.StandsOnItsSpotsAsEachCueIsRead` on a fresh seed.
- `StratLintTests` runs every catalog strat on 3 fixed seeds (`LintSeeds`) and reads `AiManager`'s move lines in
  each trace. A `Move` with an `arrivalTime` measures its bots' departures from where they stand as it fires, and
  the deferred `MoveTo` can't be cancelled, so the lint fails when a bot's deferred departure lands at or after
  that bot's next move, or when a deferred move is planned while its bot still walks from the one before (the 10s
  Party Synergy flex), naming both sites. `Known` holds the findings let stand, none now: upstream's DSR P3 Nidhogg
  strats left it once their walks were LPDU's, and its FRU entries (upstream's P3 Apocalypse [NA] and P2 Light Rampant
  [JP · Mana]) once NoirMech's own FRU phases took those drills off the menu, since the lint reads only catalog
  strats. An entry fails the test once it's no longer found.
- `TimelineRun` fails a run on `HelperPoolExhausted` and on a mechanic upstream's `SimWorld.Fail` failed (its
  `MechanicFailures`), as `ScenarioRun` does, so a timeline test on a zone's pool can't drop a cast unseen and one on
  a piece that fails a mechanic without a death can't pass (`TimelineRunTests`).

- Heavy runs (a 2000-seed soak, the P3 Hello World human tests) take 5-15 minutes each. Several test processes
  at normal priority on every CPU have frozen the development PC: run them in the cloud, through
  `tools/cloud-gate.sh` or `pwsh tools/test.ps1` there, and on the PC never more than one `dotnet test` at a time at
  Idle priority on a few CPUs (the pull-log reports, which read the user's logs there).
