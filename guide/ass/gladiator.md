# ASS Gladiator

`Scenarios/Ass/Gladiator/`, "Gladiator of Sil'dih", in `AssZone`'s own room (territory 1076, floor height 521, map 805, BGM 936;
each UNVERIFIED until seen in game): the whole fight from the pull to his last Flash of Steel in six parts
(`AssGladiatorParts`, Start from), on the fight's clock from the pull. Savage's ids and timings, the medians of ten public
clears. One strat, EU/NA `Party finder` (`AssGladiatorPartyFinderAi`, https://pastebin.com/htyvm36x). Party-only, no solo or
multiplayer; the enrage isn't played.
- He follows the tank but for four warps to the middle, facing north, and goes on to the next living when the tank is down. His
  swings (870) come every 3.02 s.
- A mistake that is lived through once gives a Damage Down for 30 s and fails the run (`Scenarios/Mistakes.cs`, which DSR's
  `DsrMistakes` stands on too); a second hit in the same moment kills (`JustStruck`, a status of the sim's own). Only a tank
  lives through a rush or a ring.
- Specters of Might, four times, two from the north corners and two from the south: a mirage runs past the middle by its glows
  (`RunsPast`), and its halves come from the unseen caster at its end, the back one's cast turned round. The two glow counts are
  never the same.
- Curse of the Fallen: an Echo on all four, the stack on one who is never the tank (UNVERIFIED) and the puddle on another. The
  stack is lived through alone and five puddle hits in a row too, so neither asks for anything.
- Hateful and Accursed Visage bring eight heads in one of four ways (`AssVisages.All`), the two casts never the same way. A gold
  head burns out of its face and a silver one out of its back. Every quarter has one cell no flame crosses and one that two do.
  A Fate goes stack by stack to the other colour's flame, and kills as it runs out.
- Curse of the Monument: the chains always bind tank with healer and melee with ranged and break past 25 y (UNVERIFIED); nine
  circles, the middle first, then pairs turning clockwise; the towers wipe when left empty, and Scream's vulnerability kills
  whoever soaks with it on.
- UNVERIFIED besides: when the mirages, heads and Regrets come and go, that Sculptor's Passion takes all four, what Mighty Smite
  asks of a tank, and that he says nothing (no line is known).
- The strat keeps each seat in its own quarter (tank north-west, melee north-east, healer south-west, ranged south-east). Where
  a choice is anyone's, a bot looks where the human goes and takes the other: the two mixed cells, and the two sides of a pair's
  axis at the towers. The line at Sculptor's Passion turns toward a human healer.
- Tests: `AssGladiatorScenarioTests` (every cast and status at its time, each later start against the whole fight, one mistake
  at a time), `AssGladiatorStateTests`, `AssVisagesTests` and the human suite `AssGladiatorPartyFinderHumanTests` on
  `AssGladiatorHuman` (every seat, walking or sprinting, up to half a second late, on its spots or a yalm off; the step in
  between two circles goes by the beat, a quarter second late at most). `HumanSeeds` (6) asks for more. Gate buckets
  `ass-gladiator-human`, `ass` and `catalog-ass`.
- In-game checks owed: the room and its music, the mirages' glows and their run, the ring's glows, the heads' colours and which
  way each burns, the lines from the walls, the markers, the chains, the towers and the statuses' icons.
