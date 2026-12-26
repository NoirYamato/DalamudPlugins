# AMR Moko

`Scenarios/Amr/Moko/`, "Moko the Restless", in `AmrZone.MokosRoom` (territory 1156, map 853, BGM 974; UNVERIFIED until seen in
game): the whole fight from the pull to the last Kenki Release before the enrage in five parts (`AmrMokoParts`, Start from),
on the fight's clock from the pull. Savage's ids and timings, the medians of eighteen public clears, normal and Savage, which
run on the same times. Two `Party finder` strats on one base (`AmrMokoPartyFinderAi`, a file a mechanic): EU
(https://raidplan.io/plan/JskbCtbstgovJQu6), the default, and NA (https://pastebin.com/wZups8t2). They part at two places
alone, which wall each player takes at the shadows and at Soldiers of Death. Party-only, no solo or multiplayer; the enrage
isn't played.
- A cut covers three quarters of the floor, to the side of his facing its blade is on, its cast goes that way too, and he turns
  to that side for the next (`AmrBlade.Turn`). An orange one goes off 6 y round his feet too, a blue one everywhere but there. A
  Triple Kasumi-giri never has three cuts of one colour. The first two Triples take three different blades; in the last two the
  second is never the first again and the third is any. The first two go on from the facing he has, the last two start facing
  north.
- Fleeting and the shadows land behind their player, facing as it does at the jump, so the player's facing aims the cut.
  Fleeting never has its blade behind and a shadow's first is always ahead. The first cut waits for the turn from the way it
  jumped to that facing (1.11 s and 0.0041 s a degree), a set of shadows together for the one that turns most, and the
  shadows' second comes 3.12 s after it (`AmrMokoState.FirstCutLandsAt`, which the strats and the human read).
- Two shadows of a set that land within 6 y of each other are tied together, stay after their second cut and wipe the party
  with a Kenki Release of their own. The bots land theirs about 7 y apart at Soldiers of Death.
- The two pairs of Explosions leave one corner each, the second straight across north to south. One of the supports and one of
  the DPS has a Pyre beside the Flame all four have, and either debuff goes first.
- Clearout reaches 27 y, wider than its sheet row (22): what is left is a lens at each of the two walls between the claws. An
  edge goes at the two nearest or the two farthest from the middle and binds them for 3 s, so they stand through a shadow's
  first cut where they baited it.
- Upwell's four lines come in any of 24 orders and send five waves 5 y wide out both ways. The bots know the order from the
  start and walk a path worked out once (`BetweenTheWaves`); the human suite's player goes only by the lines that glow. No
  wave starts beyond the wall, so a row has one outward and five inward, 32 in all.
- Soldiers of Death: an archer by the east or the west wall shoots the far corner of its row, one by the north or the south
  wall the corner beside it, and one the middle; the one that is blue is never the middle's. The two walls away from the blue
  circle's corner stay clear. Nobody takes a Damage Down on purpose in either strat. The bots wait on the same sides every time
  until the second blades show.
- A mistake that is lived through once gives a Damage Down for 30 s and fails the run, a second in the same moment kills, as
  at ASS's bosses (`Scenarios/Mistakes.cs`), but not a tank (UNVERIFIED in Savage). A second Flame, Pyre or edge kills it too.
- EU's board gives a rule for the second set of the first Shadow-twin alone (supports west or north, DPS east or south, melees
  adjust); the bots play it at both. The adjusting ones are the tank and the melee, when both supports or both DPS are
  tethered.
- The floor changes by a map effect as the first Kenki Release goes off (16.70, UNVERIFIED), at once in a later start.
- UNVERIFIED besides what the code marks: which slot each blue line has, that nothing is sent as the lines leave, the
  soldiers' marks on the floor (left out), what Lateral Slice asks of a tank, that shadows that touch wipe at the first
  Shadow-twin too (only their tether was seen there), and that he says nothing (no line is known). His Bind is another row of
  the same name (564), since the fight's own holds nobody in the sim.
- Tests: `AmrMokoScenarioTests` (every cast and status at its time for both strats, the cuts that wait for a turn, each later
  start against the whole fight, one mistake at a time), `AmrMokoStateTests`, `AmrMokoPartyFinderAiTests` (each strat's walls,
  how far apart the shadows land, and that no bot gives away a side early) and the human suite
  `AmrMokoPartyFinderHumanTests` on `AmrMokoHuman` (both strats, every seat, walking or sprinting, up to half a second late,
  on its spots or a yalm off where there is room; every corner, blade, pair of shadows, order of lines and archer). It works
  out what is clear with geometry of its own. `HumanSeeds` (6) asks for more. Gate buckets `amr-moko-human`, `amr` and
  `catalog-amr`.
- In-game checks owed: the room and its music, his blades and his swords' colours, the shadows, the claws and the archers
  coming and leaving, the lines on the floor and which one glows, the tethers, the katanas of an edge, the jumps, and the
  statuses' icons.
