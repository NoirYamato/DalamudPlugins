# Repos, branches, releases

- Upstream is `anomek/AnoMech`. Merge only its **release tags** into `noirmech-stable`; its `master` holds
  unreleased work. Take upstream's side of engine conflicts and re-port NoirMech's changes on top (see the
  `Merge AnoMech v0.5.0.0` commit). One recorded exception: at the user's request (2026-11-26), `master` at
  `bd24935`, 74 commits past v0.5.1.0, was merged ahead of a release to ship upstream's TEA Wormhole in 0.5.1.15
  (`Merge AnoMech master at bd24935 ahead of its release`). Its release, v0.5.2.0 (`edfe74f`, 11 commits past
  bd24935), then merged as usual (`Merge AnoMech v0.5.2.0`), as did v0.5.3.0 (`75bbf5e`, 22 commits on;
  `Merge AnoMech v0.5.3.0`), so NoirMech stands on a release tag.
- `noirmech-stable` lives on `NoirYamato/DalamudPlugins` as its own branch. The private fork
  `NoirYamato/AnoMech` holds `master` and old PR branches only; never push `noirmech-stable` there.
- Both are public through the plugin repo, so commits use the GitHub noreply address
  `65841618+NoirYamato@users.noreply.github.com` (set as `user.email` in both checkouts).
- Releases come from a sibling checkout of `NoirYamato/DalamudPlugins` (`main`) with its `publish.ps1`. It
  expects this repo at `..\Anomech` on `noirmech-stable` with a clean tree, builds Release with
  `-p:Version=<csproj major.minor.build>.<n>` (`n` = previous revision + 1, reset to 1 when the base changes),
  copies the zip, manifest and a `git archive` source zip into `plugins/NoirMech/`, then commits and pushes
  `main`. It never pushes `noirmech-stable`: push source commits separately, and first, since it publishes only
  a commit in `plugins/noirmech-stable` as last fetched (`-Fetch` fetches it). Don't bump `<Version>` by hand;
  it tracks the upstream base.
- `publish.ps1` also refuses without `-Changelog`, without `TestResults\green-stamp.txt` saying
  `green <HEAD> full` (`guide/testing.md`; since the PC runs no gate, it is the cloud gate's stamp, copied there), and unless its
  identity scan comes back clean. The scan reads the built plugin zip
  and the source zip, entry names, DLL strings and each DLL's embedded PDB included, as ASCII, UTF-8 and UTF-16,
  for the terms in `%APPDATA%\NoirMech\identity-terms.txt` in any case (a missing or empty file refuses too), and
  must find its controls, so a scan that reads nothing can't pass: NAudio's own build path, UTF-16 strings and
  `/_/` paths in `NoirMech.dll`, a NoirMech file name and `/_/` in its PDB, and NoirMech source. The terms live
  outside both repos; never write them into either. `-DryRun` runs every gate, the build and the scan, and stops
  before copying anything. It also refuses unless its own checkout is on `main` with nothing uncommitted or
  untracked, and its commit takes only `plugins/NoirMech` and `repo.json`.
- `publish.ps1` is gentle the way `tools\test.ps1` is (`guide/testing.md`): before it starts any process it drops itself to
  Idle priority on its `-Affinity` CPUs (`0xF0`), and its build skips the build servers, so all of it runs there.
  Run it plainly: `cmd /c start /wait` hands back `start`'s exit code, 0, so a refusal there reads as a pass.
