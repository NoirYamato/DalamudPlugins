# AMT Lone Swordmaster

`Scenarios/Amt/Swordmaster/`, "Lone Swordmaster", in `AmtZone.SwordmastersRoom` (territory 1317, 40 by 40; UNVERIFIED until
seen in game): the whole fight from the pull to the last Malefic Quartering before the enrage in six parts
(`AmtSwordmasterParts`, Start from), on the fight's clock from the pull. Its ids and timings, the medians of 43 public
pulls. One strat, EU/NA `Party finder` (`AmtSwordmasterPartyFinderAi`, https://pastebin.com/DpQmtAJC, a file for the floor,
the Quarterings and the player beside the bots). Party-only, no solo or multiplayer; the enrage isn't played.
- A Malefic side is a compass side, whichever way its player faces (`AmtSides`, statuses 4773 to 4787, one for each set of
  sides). A hit comes from the side it travels from, not from where its caster stands (`AmtSwordmasterActions.ComesFrom`), and
  one from a shut side kills whoever is under no invulnerability, and leaves a Damage Down on whoever is. An open side takes
  it for nothing.
- Near and Far from Heaven, three times: a jump on the Prey, one sword for it alone or two for two of them, then a circle and
  a ring on the first and the second mark. A hit leaves its player vulnerable, and nobody lives through a second one. Whoever
  shares the Prey's one sword dies with a Damage Down and the Prey is left clean; one alone under two dies too.
- Unyielding Will (`AmtBentLine`) runs along a row or a column to the joint beside its player and from there at the player, so
  the last leg comes from another side than the first, by a sword of its own that comes up at the joint (`Bent.LastSword`).
  Within 1.7 y of the lane there is no last leg, and the tether from the joint to its player is gone while it stands there.
- Quartering 1 leaves each player one side, two players to each of two. Whoever has a line is tethered from its open side too,
  and hands the tether to the other with that side. Quartering 2 leaves two across from each other, 3 two next to each other,
  all four different, of which a tether then shuts one, and 4 leaves one, all four different. The last shuts all.
  With each hit of Malefic Portent comes the Malefic Influence that shuts the side its tether was on.
- The floor's edge catches fire with the first raidwide, at 16.2, and burns on, and the ground past it kills from 19.1. In all
  three rooms the edge lights up with the first raidwide, about 3 s before it kills (seen on video to a few tenths). Each edge
  is an event object in the middle (`Scenarios/Amt/AmtFloorLights.cs`), not a map effect: the duty's sixteen filled slots are
  all in Pari's room, so a map effect sent here lights something there. His is `EObjId.BurningEdge` (`sgvf_m6d1_b3832.sgb`,
  square rings of fire from 20 to 25 y out), Darya's water (`b3827`), Pari's a purple glow (`b3826`). Their files name their
  states as the lava's does; that the fight sends the same beat is UNVERIFIED. `AmtFloorLightsTests` has all four.
- The lava leaves the middle and a cubby at each wall from 120.9 to 225.2 (`AmtFloors.InTheLava`) and kills at once. It is an
  event object's beat too (`LightsTheFloor`). A later start spawns what burns by then in its burning state,
  as a beat sent within about a second of the spawn is lost. At Quartering 2 a line and a small sword run down each cubby, and
  each player needs one of its own; one whose line comes from one of its open sides has one cubby alone.
- Four waves of small swords cross the middle in Quartering 3, two over every spot, and only one over a cubby, where the last
  is taken with the one side left. Four of large ones cross it in Quartering 4, two over every spot, one of which a rock has
  to stop (`IsInARocksShadow`, 1.8 y to each side of its middle, all the way behind it). Each four stand at the walls 7 s before
  they hit, so the next show before the last have gone off. Of a set's first four the two along his first cones come 1.9 s
  ahead of the others.
- A Lash of Light takes 3% of a rock's health and a large sword 12%, so that the last wave breaks the two that stand
  (`WearTheRocksDown`). An arm of the last stars over a rock breaks it at once. Its fire goes with it.
- His cones, Echoes, wounds and rocks leave a Damage Down for 30 s when lived through once, which fails the run, and kill at
  the second in the same moment, but not a tank, as at ASS's bosses (`Scenarios/Mistakes.cs`). The largest rock kills a tank
  within 15 y and the others within 24, which takes in the middle.
- Maw of the Wolf goes at any one of them, a roll for each of the two (`AmtSwordmasterState.MawsAt`), and he turns to that one
  as the bar begins. His Fangs all go at the healer, whom the sign over him names (What a hit shows before it lands).
- A bond screams as it runs out, and at whoever is left of it as soon as the other falls.
- He stands 1.1 s after the pull before he runs, glides to the middle before each set of cones and onto whom he jumps at, and
  turns to the tank as the next bar starts, but holds his facing through it. For his cones, Waiting Wounds and Malefic
  Alignment, all from the middle, he turns toward the tank but no further than 32 degrees off north, and the last Quartering
  he casts due north (`TurnNorthward`).
- The bots look where a player goes: the whole layout of Near and Far turns round with it, and it can take any tile at Silent
  Eight, either wall and either cubby at Quartering 2 and either corner with its bond. At Quartering 1 they take its tether
  however near him it holds it, and then keep clear of wherever along the row it bends its line. They walk the lava, the heat
  and the rocks by `WayRound` and past the Plummets by `WalkPlan`, planned anew as more rocks show.
- They set off for the next swords about 2 s after the last have gone off, and wait out the heat before they run for the last
  wave's cubby, since a player's can lie at its mouth (`WayRound` walks into a hole that its goal lies in).
- Two walks leave next to no time to spare: back from Silent Eight's tiles, about 0.3 s on foot, and from between a star's
  arms right across to the last Waiting Wounds. The human suite goes by the beat at both.
- UNVERIFIED besides what the code marks: where the smaller Plummets fall (no log shows it; they lie as the notes have them,
  in one of two ways), when the first four small swords come up, that a rock's fire goes with it, and that
  he says nothing (no line is known).
- Tests: `AmtSwordmasterScenarioTests` (every cast, hit, status, marker and tether at its time, his moves and facings, each
  later start against the whole fight, who each attack hits and spares, one mistake at a time, a player in God mode),
  `AmtSwordmasterStateTests`, `AmtSwordmasterPartyFinderAiTests` (where the strat puts each at every puzzle, and what the bots
  do beside a player who takes the other place), `JoinedRectanglesArenaTests`, `WayRoundTests` and the human suite
  `AmtSwordmasterPartyFinderHumanTests` on `AmtSwordmasterHuman` (every seat, walking or sprinting, up to half a second late,
  on its spots or a yalm off where there is room, either way round, its line bent anywhere along the row and its heat dropped
  14 to 18 y deep; every mark, side, line, cubby, corner and bond). It works out what is clear with geometry of its own.
  `HumanSeeds` (6) asks for more. Gate buckets `amt-swordmaster-human`, `amt` and `catalog-amt`.
- In-game checks owed: the room and its music, the burning edge, that the portal is gone from the floor (`guide/four-player.md`),
  the lava and its edges, the swords, the joints and their lines, the statuses'
  icons and the signs a hit shows, the tethers and their sides, his glides, the heat, the rocks and their fires, and the
  bonds.
