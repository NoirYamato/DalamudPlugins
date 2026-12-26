# ASS Zeless Gah

`Scenarios/Ass/ZelessGah/`, "Shadowcaster Zeless Gah", in `AssZone.ZelessGahsRoom` (territory 1076, floor height 533, 30 by 40; seen to
open in game, its music and look not): the whole fight from the pull in six parts, the pull and the five Infern Brands
(`AssZelessGahParts`, Start from), on the fight's clock from the pull. Savage's ids and timings, the medians of ten public
clears. One strat, EU/NA `Party finder` (`AssZelessGahPartyFinderAi`, https://pastebin.com/htyvm36x, the wires in its
`.Wires.cs`). Party-only, no solo or multiplayer.
- He falls at 295.6, after two of the fifth Brand's rods, as a party that ignores its wires brings him down. The "Last wires" row plays
  them out instead, to 331.0: all eight cut, four rods, two sets of cones and a buster. The enrage isn't played.
- Portals (`AssPortal`): a pair 10 y long that turns a quarter by its arrows, orange clockwise, and then carries what stands on
  its pivot. They carry the balls of Brand 1 and the fonts of Brand 4 (the party has Forbidden Passage then), and the party itself
  in Brand 3, where only one of a half's two ends on the floor. Each player's own portal then throws it 10 y back.
- Wires (`AssWires`): orange north to south, blue west to east, cut in order, each by its number's holder. A wrong touch stuns and
  wipes 5 s later; a Flame that runs out or a holder's death wipes too. A cut leaves 8 s of Magic Vulnerability Up, which the next
  hit kills on. Which colour goes first follows from the wall the first fonts stand at.
- Rods shoot a 90 degree cone at each of their two nearest, and leave 2 s of the same vulnerability. At Banishment the outer rods'
  cones cross the whole floor, so whoever stands to the side has to stand wide: the bots leave a player a yalm of room there.
- Firesteel Strike goes at two players and throws the rest within 10 y into the fire past the wall; everyone it hits is left
  vulnerable for 12 s. Blessed Beacon goes at the same two in the same order, and somebody else who is not vulnerable has to stand
  in front of each, or a tank under its invulnerability, which lives through both.
- The bots' pairs for it are tank with melee and healer with ranged, unless the two struck are such a pair themselves: then tank
  with healer and melee with ranged. They line up on the human's bearing.
- He does not swing while he stands in the middle in the second and the third Brand (99.4 to 109.6, 152.9 to 191).
- The room's edge burns and doesn't kill (`BossRoom.EdgeKills` false, `TheEdge`). It fails the run, as does every mistake that is
  lived through (`Scenarios/Mistakes.cs`). It lights by a map effect (16.4, UNVERIFIED), at once in a later start.
- UNVERIFIED besides what the code marks: the portals' beats and when they come and go, that a wire does nothing until the
  Flames come, how near a touch is, how long a laser and a wire stun, Trespasser's Pyre, Brandfire, the wire failure and Big
  Burst as a whole (no log shows them), where he waits, that the four wire orders seen are all, that either axis can come first in
  Brand 5, how a rod about to go off lights up, and that he says nothing (no line is known).
- Tests: `AssZelessGahScenarioTests` (every cast and status at its time with both ends, each later start against the whole
  fight, one mistake at a time), `AssZelessGahStateTests`, `AssZelessGahPartyFinderAiTests` (the pairs, and the bots beside a
  player at the wall) and the human suite `AssZelessGahPartyFinderHumanTests` on `AssZelessGahHuman` (every seat, walking or
  sprinting, up to half a second late, on its spots or a yalm off where there is room; every way the balls go, every number at
  both sets of wires, every portal, every place at the strikes). It reads the arrows, the fonts and the cones with geometry of
  its own. `HumanSeeds` (6) asks for more. Gate buckets `ass-zeless-human`, `ass` and `catalog-ass`.
- In-game checks owed: the portals and their arrows, the wires' and the rods' colours and numbers, the numbers and Flames over the
  players, the lasers before and after they light, the carries and the stun, the jumps, the cones' and the fonts' omens, the
  edge's Burns, his warps and the room's music.
