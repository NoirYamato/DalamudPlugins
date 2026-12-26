# AAI Lala

`Scenarios/Aai/Lala/`, "Lala", in `AaiZone.LalasRoom` (territory 1180, floor height -300, 40 by 40 in 25 tiles; seen to open in
game, its music and look not): the whole fight from the pull to her last Inferno Theorem before the enrage in six parts
(`AaiLalaParts`, Start from), on the fight's clock from the pull. Savage's ids and timings, the medians of nine public clears.
Two `Party finder` strats on one base (`AaiLalaPartyFinderAi`, Planar Tactics and Symmetric Surge in its `.Surges.cs`): EU, the
default, off the "Lumpen Cheat Sheet v1.2" (a picture, no public address known), and NA (https://pastebin.com/RRSG6YAK). They
part at Symmetric Surge alone: who stands by the golems, and that NA's tank and melee drop their circles by the tiles they
turned blue where the golems burn the first row. Party-only, no solo or multiplayer; the enrage isn't played.
- A turning sign (`AaiLalaSign`): five quarters end one on with its arrow, three end one against it. Hers turns the quarter
  Arcane Blight leaves, a player's the side that is Unseen (before Targeted Light) or its march. The count comes first, as a
  status, and the arrow later: with Arcane Blight's bar over her, 5 to 6 s after the count over a player.
- The signs besides: a stack marker on both 5.1 s ahead of each pair of stacks, one on all at Arcane Point and at Explosive
  Theorem, one on the tank at Strategic Strike, tethers to her through Targeted Light, and a mark over each player after each
  Radiance and Targeted Light for whether its Unseen side took it.
- An Unseen side has to face the orb, or the middle at Targeted Light, within 45 degrees. The other three take a Damage Down. The
  status's param (663 to 666) draws the side on the player.
- To the middle she stands 0.4 s, runs there in 0.55 s facing the way she runs, and turns north 2.1 s on.
- Runs of pulses go tile by tile, two at a time (`AaiLalaRuns`): an Arcane Array's never touch the middle line, and the orbs
  and cubes on their tiles go off 0.17 s after the pulse that reaches them. A bright arrow lies where a run starts and a dim one
  wherever it turns, each the way of the next tile: two and four at an array, two and one at Arcane Plot (the dim ones at Spatial
  Tactics are UNVERIFIED).
- Planar Tactics: mines on eight of the nine inner tiles, 1, 2, 2 and 3 to set off by the march, 24 y in 6 s. One too many goes
  off as a Massive Explosion on its tile and wipes, and so does a stack left when its holder goes down. Everyone marches at one
  speed, since the order the mines go in hangs on it: the human's client, which walks a forced approach at 6 y/s, follows a
  mark that goes at the march's 4 (`atItsPace`). At 6 it reached a mine of the three's first.
- Spatial Tactics: the orb hits everyone and each cube its cross, 1 to 4 hits to take. One too many is a Damage Down, one left
  wipes (UNVERIFIED).
- Symmetric Surge: the pulses and Powerful Light, under each player, leave their tiles blue, which kill 2 s on until 239.0. The
  stacks are always on both DPS.
- Arcane Blight and the pulses kill. Any other mistake is lived through once with a Damage Down for 30 s and fails the run, a
  second in the same moment kills, as at ASS's bosses (`Scenarios/Mistakes.cs`), and so does one with a stack's or Powerful
  Light's Magic Vulnerability Up still on.
- Strategic Strike's three hits (0.6 to 0.7 s after the bar) are played as one, and it asks 25% of a tank.
- The bots look where a player goes: whether it starts Planar Tactics on the strat's routes or on their mirror image over the
  gap's diagonal, which they then all take; which of the two that set off two mines goes beside the one; which of the four
  tiles it stands on at Symmetric Surge (its partner takes the other of that half); which side of the tile it drops its circle
  on, which its partner copies; and where it stands for the last stack, where its partner comes to it.
- UNVERIFIED besides what the code marks: that the duty's track starts with the pull; the tiles' slots (13 to 37, row by row
  from the north-west), the edge's (38, shown at 11.2, at once in a later start) and all their beats; when the orbs, cubes and
  golems come (the arrows' time is known, and the first two are taken to come with them) and when any of the four goes; when the
  tethers go; how rarely the last orb goes off a beat early (1 in 12) and that either run has it as often; that the layouts seen
  are all there are; that a mine going down, Aero II, Telluric Theorem and a Spatial hit too many are lived through; that Alpha
  running out with a stack left wipes, and which explosion a stack of Beta left brings; that the edge kills; and that she says
  nothing (no line is known).
- Tests: `AaiLalaScenarioTests` (every cast, status and head marker at its time, each later start against the whole fight, one
  mistake at a time), `AaiLalaStateTests`, `AaiLalaPartyFinderAiTests` (each strat's tiles, and the bots beside a player who
  takes another's, its circle's other side or the mirrored routes) and the human suite `AaiLalaPartyFinderHumanTests` on
  `AaiLalaHuman` (both strats, every seat, walking or sprinting, up to half a second late, on its spots or a yalm off where
  there is room, its side up to 35 degrees off; every side, sign, count of mines and hits, corner, row and tile, in the tile's
  middle or to either side of it, its circle on either side, on either set of routes). It works out what is clear with geometry
  of its own. `HumanSeeds` (6) asks for more. Gate buckets `aai-lala-human`, `aai` and `catalog-aai`.
- In-game checks owed: the room and its music, the tiles' looks (the mines, the blue ones, the edge), the turning arrows over
  her and over players, the stack, spread, Arcane Point and buster markers, the marks for a side taken right or wrong, the
  tethers, the Unseen statuses' icons, the arrows, orbs, cubes and golems, the omens, her run to the middle, and the march:
  whether the status makes the client walk by itself, and how the paced walk looks and feels.
