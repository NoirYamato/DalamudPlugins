# DSR: what its phases share

`Scenarios/Dsr/`: Dragonsong's Reprise whole, in eight entries in the fight's order, the Intermission's Rewind between
P4 and P5. All but P3 are the fork's; P5, P6 and P7 play upstream's four drills of v0.5.3.0 as parts of themselves,
and the drills left the menu (`ScenarioRenames.FoldedInto`) with their files, strats and tests kept, so only tests
reach them. Every phase has the EU strat `[LPDU] Light PF`, from LPDU's Strats post, then its toolbox plan where the
post is silent, then where the public clears stand; P3 has upstream's NA Westhogg (NAUR) beside it and is the only one
that is multiplayer. The rest are party-only, no solo.
- Times, here and in the code, are the medians of the public clears' pulls, on each phase's own clock (`PhaseClock`,
  whose zero its `guide/dsr/` file names): a bar's start or a hit's ActionEffect. A barred action's `ImpactDelay` counts from
  its bar's end, 0.3 s before its ActionEffect, so it is the lag seen after the ActionEffect plus 0.3. The strats'
  groups are G1 MT, H1, M1, R1 and G2 OT, H2, M2, R2 (`DsrLpdu`).
- `DsrZone`: every floor is in the one layout and the weather picks it. P1, P3, P4, the Rewind and P6 are on the
  square (22 y to a wall), P2, P5 and P7 on the round one (21 y); each phase's start says which with the edge's rule
  and the minimap's row (director update `DsrConstants.DirectorMap`, 758 or 765, a peer's too). P1 and the Rewind open
  on the waymarks "LPDU P1", the others on "LPDU" (`Phase`'s `defaultWaymarks`).
- The fight's people: `DsrActors` and `DsrKnights`, each a `DsrActor` (name, base, name row, layout) that spawns
  itself and says its lines, in what the game's sheets give its row (`BNpcBaseRow.Looks`: NpcEquip gear, BNpcCustomize
  body). `DsrBackgroundBattle` is the fighting south of the floor, out of reach, as data: one battle for P3 and P4,
  with Hraesvelgr lying behind it, and another for P6.
- P1's prison and the Rewind's are one: `DsrPlanarPrison` (the pull, the shackles, a ring that kills past 9 y from
  (-11, 0), the slow, and `TheKnightsComeAndGo`), `DsrBrightwings` (one a run, handed `OnStatusLost`: Charibert's four
  cuts, the Skyblind puddles, a second cut within 17.96 s killing, and `CutAlready` for a later start),
  `DsrBrightwingsLpdu` (the pairs' baits) and `DsrHaurchefant` (Zephirin, the spear, and `heldUp`, asked as it lands).
- P1's and P5's Burning Chains are one (`DsrBurningChains`). A chain has no one length: it breaks once its pair stands
  30 y farther apart than when it bound them. Two pushed 16 y opposite ways gain 32, so the push alone does it; two
  pushed askew, or bound far apart and then stepping in, have to walk on.
- `DsrActions` holds what more than one phase casts: Thordan's swing, his Mights, Heavenly Heel, Ancient Quaga, the
  bash, the Bladedance, Faith Unmoving, `Buster` (the share "Require tank mitigation" asks, only of a tank's seat on a
  tank's job, a peer's too) and `SwingPastTheTanks` (why a boss's swing went at anyone else: both tanks are down).
- A mistake that costs a Damage Down and not a life fails the run and lets it play on (`DsrMistakes`). A throw or push
  marks whoever it moves (`DsrThrows`, sim-only statuses), so a death past the edge names it; who holds against it
  isn't marked. A human's own presses count with "Resolve your own actions" on or off (`HeardInvulnerabilities`,
  `IUserActions.Acted`).
- The sim holds no boss health. Every bar that moves follows a set course through `SimNpc.ShowHealth`, which sends it
  with the actor's statuses, and nothing hangs on it but in P4. What a boss does at a health threshold goes by the
  clock, and so do the falls.
- Settings: an unset roll reads "Auto". Except in P3 and P5, a roll is drawn whether or not it is picked, so a pick
  moves no other. A mechanic that never picks a tank says so on a tank's seat and drops its pick (`DsrSettings`).
  Picks no deal can give are `SettingsConflicts`. `Parts` on a phase's overrides (internal) pins where a headless run
  starts.
- `PhaseMusic` (`Scenarios/`, TOP's phases too) brings a phase's track in on its clock, a later start as far into it.
- Tests: for each phase `Dsr<phase>ScenarioTests` (every cast, hit, status, marker and tether at its time, one mistake
  at a time, each later start against the whole run of its seed), some with a `StateTests` for the rolls, and the
  human suite `Dsr<phase>LpduHumanTests`: a human in every seat, up to half a second late, on its spots or a yalm off,
  with the choices its `guide/dsr/` file names. Change bot movement only with that one green. `HumanSeeds` asks for more seeds
  than the 4 it plays (6 in P4 and P5). The shared pieces have `DsrBrightwingsTests`, `DsrBurningChainsTests`,
  `DsrKnightsTests`, `DsrZoneTests`, `DsrActionsTests` and `DsrSettingsTests`; `SpokenLinesTests` holds every line.
- Soak: `ScenarioCatalogTests` with `Name~Reprise` is the whole fight; one phase by `Name~Adelphel` (P1), `~Nidhogg`
  (P3 and P6), `~Eyes`, `~Rewind`, `~Thordan` (P2, P5 and P7), `~Hraesvelgr` (P6) or `~Dragon-king` (P7). Later
  starts: `StartFromTests` with the same words and `StartFromSeeds`.
- UNVERIFIED in more than one phase, with what settles it:
  - Burning Chains' 30 y (P1, P5), good to about a yalm. The logs fit no fixed length: pairs bound 3 y apart were free
    and at rest 36 y apart, pairs bound 6 y apart still chained at 37. In game: a pair bound close and one bound
    10 y apart, each walked out slowly.
  - P7's minimap row, 765 as P2's and P5's: a log that reaches P7.
  - That the client's bars follow `ShowHealth`, and which lines are voiced (all are sent as chat lines and boxes; the
    voice ids of P5's two shouts, 8201185 and 8201187, are unheard): in game.
  - The tank shares asked: worked out from the hits' size and what LPDU's tank sheet reaches.
  - The layout instances of Adelphel, King Thordan, Janlenoux, Hermenost and Haumeric (left out): how they look in
    game beside a recording.
  - The 22.5 degree half-angle of Holy Shield Bash's second hit (P1, P2): the client's cones.
- Owed in game for every phase: one run from its start and one from each later start, for the actors' looks, warps and
  first frames, the minimap switching between square and round, the lines' speakers and boxes, the music's start and
  the settings rows. Each phase's file adds its own.
