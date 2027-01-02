# AMT Darya

`Scenarios/Amt/Darya/`, "Darya the Sea-maid", in `AmtZone.DaryasRoom` (territory 1317, floor height -29.5, 40 by 40 in 25
tiles; UNVERIFIED until seen in game): the whole fight from the pull to the last Piercing Plunge before the enrage in seven
parts (`AmtDaryaParts`, Start from), on the fight's clock from the pull. Its ids and timings, the medians of 44 public
pulls, ten of them read whole. One strat, EU/NA `Party finder` (`AmtDaryaPartyFinderAi`, https://pastebin.com/DpQmtAJC, a part
to a file). Party-only, no solo or multiplayer; the enrage isn't played.
- She looks north from the middle through most of it, and to her tank only from the swings that `SheLooks` names. With her tank
  down she turns to her next. A swing kills whoever isn't a tank, as at every other fight here, which is a simplification: in
  the fight they mostly live through one.
- Familiar Call (`AmtDaryaWave`): two rows and two columns of animals for each lane wave, two bombs or chickens facing each
  other on one axis for each cone wave. Echoed Serenade shows the order by one icon over her each, a VFX on her (`ShowVfx`) from
  half a second into the bar and every 2 s, and Echoed Reprise plays the same animals again with no icon, on other lanes. After
  Aqua Spear the lanes go round in one cycle, outer, inner, middle, and the fourth wave is the first again; the Reprise never
  starts where the Serenade did.
- Alluring Order: a march by each player's own arrow, 18 y in 3 s, and a Tidalspout on two of the four, for exactly two each:
  with one, three or four in it, it kills all but a tank. The first ends in the two corners Swimming in the Air left dry, clear
  of its puddles by under a yalm; the second in the rings of Sunken Treasure, whose cracked bubble goes off with them and the
  whole one 6.5 s later. She turns to a random wall before the first, from which the strat counts the corners.
- Ceaseless Current: a row and a column of water from one corner, five times a tile on, with Cross Current on the marked
  player's row and column and Surging Current's two pairs of quarters between them. The second pair, which comes on the heels
  of the cross, kills all but a tank.
- Aqua Spear: nine tiles of hers, both diagonals, and one of each player's stay deadly until the last Surging Current. Whoever
  steps on one dies (UNVERIFIED: from when, and when they go). Eight tiles are left to put the four on, so that each keeps
  three clear in a corner.
- Sea Shackles: Near Shore's two have to stand 10 y apart, Far Shore's two within 5 (UNVERIFIED: 3.8 y was in order and nobody
  was seen farther off). The game's names read the other way round from what they ask. Out of order it hurts both every 1.2 s
  from 286.31 and leaves Damage Down. When one of a pair falls, the other is hurt once and is free.
- A mistake that is lived through once gives a Damage Down for 30 s and fails the run, a second in the same moment kills, as at
  ASS's bosses (`Scenarios/Mistakes.cs`), and so does a hit within the 2 s of vulnerability most hits leave. A ring is such a
  mistake, so two at once kill, and one on top of a Tidalspout.
- The marches go at 6 y/s, the pace a forced approach has by itself (`ForcedMarch`), so a human's client gets there as a bot
  does.
- The bots look where a player goes: which quarter it takes at the first call, which way its arrow points at both marches,
  which of the eight tiles it puts its own on (the other three lay theirs out round it), and which side it sets off to with its
  shackle. A player near or behind the middle is read by its arrow alone, once it stands still, and its partner ends within 3.5
  y of where that leads. The tile is looked at again as it goes: if it isn't the one the player seemed to go for, a bot whose
  cross would share a row or column with the player's crosses a tile farther out. Far Shore's other one stays with a player
  from the shackles to the end, by her too, and the others wait at the rings' axis for it to choose one, until 297.5. A player
  tied by Near Shore is read as east or west only (it has to stand on one of those sides).
- Water rises past the floor's edge with the first raidwide, at 13.8, and the ground there kills from 16.6
  (`AmtFloorLights`, `guide/amt/lone-swordmaster.md`).
- UNVERIFIED besides what the code marks: the icons over her and the cracks of the rings and bubbles (from the notes alone),
  that the animals, rings and bubbles come as the bar ends and not a second later, that the duty's track starts with the pull,
  that the layouts and orders seen are all there are, what Piercing Plunge and her swings
  ask of a tank, and that she says nothing (no line is known).
- Tests: `AmtDaryaScenarioTests` (every cast, hit, status, marker, tether and move at its time, each later start against the
  whole fight, every area from just inside and just outside, one mistake at a time, and what a player God mode keeps up is left
  with), `AmtDaryaStateTests`, `AmtDaryaPartyFinderAiTests` (the bots beside a player who takes another's place) and the human
  suite `AmtDaryaPartyFinderHumanTests` on `AmtDaryaHuman` (every seat, walking or sprinting, up to half a second late, on its
  spots or a yalm off where there is room; every quarter, arrow, mark, corner, ring, tile, lane and shackle; marching from
  behind the middle, stepping over to its tile late, staying by her with Far Shore, in either ring). It works out what is clear
  with geometry of its own. `HumanSeeds` (6) asks for more. Gate buckets `amt-darya-human`, `amt` and `catalog-amt`.
- In-game checks owed: the room and its music, the water past the edge, the icons over her, the animals' looks and their
  coming and going, the arrows' statuses and whether the march's status makes the client walk by itself, the puddles, rings
  and bubbles and which one is cracked, the deadly tiles' look, the walls' omens, the tethers and the statuses' icons.
