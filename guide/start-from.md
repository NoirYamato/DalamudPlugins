# Start from

Every scenario that plays a whole phase but TOP P4 Blue Screen (the user's ask, 2026-12-25) offers "Start from", the
first row of the window's Setup, or of the settings in a session (the user's ask, 2026-12-15): the phase's parts in the
fight's order, each a named mechanic, the first playing the whole phase. A later
start puts the bosses, the party (the player too, teleported as a bot is), the arena and what the phase so far carries
(statuses, adds, puddles, the gauge) where that part begins, and plays on to the phase's end; each scenario's file in `guide/`
says what it puts in place.
- Each scenario's overrides hold a public `StartFrom`, its part enum made nullable: null, the first part, plays the
  whole phase. It travels to peers, shows in the summary and is kept by `SetupMemory` as any setting is; a kept or sent
  value the build doesn't know reads as null (`StartFromSetting.Of`). Tests pin both ends with each scenario's internal
  `Parts`, which wins over Start from. The row is `StartFromSetting.Row`, with a tooltip naming what a later start puts
  in place.
- A phase written as one flat timeline (TOP P1, P2 and P5, UWU P1 to P3 and every UCoB, DSR, FRU, DMU and
  four-player one) keeps its times on the phase's own clock and schedules them through `Core/Game/PhaseClock.cs`, which
  plays nothing before the run's start and turns a phase time into a run time (`RunTime`, for an auto-attack hold);
  state the strat reads (puddles, hazards) stays on the phase's clock. A strat written in beats shifts every beat at or
  after the start by the start and puts each seat where its last beat before the start sent it
  (`Core/Game/Ai/LastSpots.cs`); one asked at every moment where each seat should stand, as DMU's are, puts it where it
  should stand at the start. In UWU P1 to P3 and UCoB each part's setup was checked against a whole run at the same
  moment (party statuses and stacks, the enemies up, where they stand and what they carry, tethers, the floor).
- They are TOP P1 Omega, P2 Omega-M and Omega-F, P3 Omega Reconfigured, P5 Run: Dynamis and P6 Alpha Omega (the
  Gauntlet), every DSR phase and its Rewind, every TEA phase (Living Liquid with Limit Cut, BJCC, Alexander Prime,
  Perfect Alexander), every UWU, UCoB, DMU and FRU phase, ASS's Silkie, Gladiator and Zeless Gah, AMR's Shishio,
  Gorai and Moko, AAI's Ketuduke, Lala and Statice, AMT's Darya, Lone Swordmaster and Pari, and TFV Quantum 40.
- A status carried into a later start runs from when it shows: one an action puts on as its bar releases (a buster's
  vulnerability) from the release (`EnemyAction.ReleasesAfter`), one its hit's effect result shows
  (`atImpact`, UCoB P2's Fire and Ice) from the resolve plus the impact delay. Timed from the hit instead,
  a carried buster vulnerability ran about 0.6 s long.
- Upstream's TEA P3 Wormhole left the menu again for Alexander Prime's Start from at Wormhole (the user's ask), and
  NoirMech's P1 Limit Cut for Living Liquid's at Limit Cut, which plays it after the Living Liquid falls.
- The run bar offers the same pick beside its run buttons (Run bar): each scenario that offers it
  is an `IStartsFromAPart`, whose `StartFrom` (a `StartFromPick`, `StartFromSetting.Pick`) reads and writes the
  overrides' `StartFrom` by the index into its settings row's labels.
- `StartFromTests` lists the scenarios that offer it and plays every later part with the bots alone on
  `StartFromSeeds` seeds (2 by default; a run parameter as `SunnySeeds` is), each a sunny day of its own;
  `EveryWholePhaseOffersItsStartFromToTheCompactRow` holds every one of them to that pick, and
  `TheCompactRowsPickIsTheSettingsStartFrom` the pick to the overrides both ways.
