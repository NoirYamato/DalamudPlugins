# AMT Pari

`Scenarios/Amt/Pari/`, "Pari of Plenty", in `AmtZone.ParisRoom` (territory 1317, floor height -54, 40 by 40 in 16 tiles;
UNVERIFIED until seen in game): the whole fight from the pull to the last Spurning Flames before the enrage in seven parts
(`AmtPariParts`, Start from), on the fight's clock from the pull. Its ids and timings, the medians of public clears. Two
EU/NA strats on one base (`AmtPariPartyFinderAi`, https://pastebin.com/DpQmtAJC, a file a group of mechanics): `Party finder,
Braindead`, the default, and `Party finder, corner puddles`, which part at Spurning Flames alone (the walk past the stains and
the ends of the chains), each with a waymark preset of its own. Party-only, no solo or multiplayer; the enrage isn't played.
- She goes from place to place by a warp or on her carpet, a slide of 0.4 or 0.28 s after she turns the way she goes. A strip
  of fire runs from the side of the arm that glows, and a carpet's ride burns everything on that side of its way.
- Fireflight's stack goes at the healer, at any other with the healer down, and takes three to live through. The Wheel's spread
  turns with its clear corner: looking in from it the healer is on the left and the melee on the right.
- A cut of half the floor goes in front of her or behind her while she keeps her facing, north, south, north and south for a
  set of four, by the sign over her for each. The half changes once a set (`AmtChange`).
- Four Long Nights: near and far come twice each and never swap back and forth (`AmtBaits`). Fell Firework leaves the
  resistance that kills on a second one, so it is somebody else every time, and Fire Well needs the other three together. The
  well lands first and leaves a vulnerability, so whoever stands in both dies of the bait, a tank too; the baiter and anybody
  else in the bait alone live. The bots go by tank, melee, ranged, healer for the near ones and the other way round for the
  far ones, and leave a bait to a player who goes for it out of turn.
- Pari's Curse: the ice always hides under the middle carpet, and the carpets fly three times to spots of their own
  (`AmtShuffle.All`, twelve ways, which each fix the clone's arm and the two fires too). Three tiles stay clear of the clone's
  half and of the fires, two of them iced. Either both Solitudes burn or the stack with one Solitude; whoever burns needs the
  ice and whoever doesn't is hurt by it, and a curse of fire that runs out kills.
- Spurning Flames: four waves of four stains on tiles that leave two walls' middles clear one after the other (`AmtStains`),
  and four pairs of pillars, 10 y round where their player stood as the bar began. The chains tie a tank with any of the other
  three (`AmtChained`) and break once the two are 35 y further apart than they stood as they came.
- A bauble lights up by a timeline and gets its status 0.4 s later. A rug's two ends lie there a second before the line
  between them.
- Doubling: she is gone from 237.26 to 255.43, untargetable and out of sight but the same actor (What a hit shows before it
  lands). Each clone takes a player of its own, all four as near to theirs as can be, so the walls the party stands by decide
  who has which. It goes from its wall by where its player stood as the bar began, and its half, on the side of its arm, unlike
  her own rides burns past that player and off the floor (`AmtWall.RidesTo`, 40 y). The board's rule (`Towers`): a player with a
  clone that is about to move takes the tower in the quarter on that clone's arm and stands to that side in it, steps across
  once the spot is locked, and the two others take what is left. A tower's hit and a cut come 0.7 s apart, and both kill all
  but a tank; an empty tower wipes.
- The last Kindled Flame: the bots share it near and far, as parties play it. The document has the supports left and the DPS
  right looking in, the tank and the melee trading for both flames on one side; beside a player who stands so they do that.
- A mistake that is lived through once gives a Damage Down for 30 s and fails the run (`Scenarios/Mistakes.cs`). Any two hits
  within a second kill all but a tank. A strip, ride, cut, cross or Sun Circlet leaves its mark for about 3 s (`StruckHard`)
  against another of them and against a full spread or stack, but not against Fire Well, Fell Firework or a tower. Any hit
  within the 2 s of vulnerability that a player's own fire leaves kills a tank too; a cut and Fireflight's stack leave none.
  A stain kills outright, but not a tank. The edge of the floor glows purple from the first raidwide, at 14.8, and kills from
  17.5 on (`AmtFloorLights`, `guide/amt/lone-swordmaster.md`).
- What goes off in order comes in order: the baubles of Charmed Flight set by set and Doubling's two clones that move first
  ahead of the others, 0.2 s apart (UNVERIFIED).
- The bots look where a player goes: which of four spots it takes, which side of her it stands on for the cuts, which iced
  tile, which tower and which end of a chain, as long as the rest can still be played from there. One on its way somewhere
  counts by the spot it has come nearer to since it set off, not by the one it passes (`SpotItGoesTo`). Bots with chains walk
  round the pillars that still burn (`RoundThePillars`), and the tank is back in her reach between them before she swings at
  226 s.
- UNVERIFIED besides what the code marks: that the duty's track starts with the pull,
  that the layouts and shuffles seen are all there are, what Fire of Victory and her swings ask of a tank, and that she says
  nothing (no line is known).
- Tests: `AmtPariScenarioTests` (every cast, hit, status, marker, tether, swing and move at its time for both strats, each
  later start against the whole fight, every area from just inside and just outside, one mistake at a time, and what a player
  God mode keeps up is left with), `AmtPariStateTests`, `AmtPariPartyFinderAiTests` (who baits, who takes which tile, tower
  and end, and the bots beside a player who takes another's) and the human suite `AmtPariPartyFinderHumanTests` on
  `AmtPariHuman` (both strats, every seat, walking or sprinting, up to half a second late, on its spots or a yalm off where
  there is room, and laid out the other way round; every ride, wheel, set of cuts and baits, shuffle and curse, set of stains,
  pair of clones, set of towers and bauble, and the last Kindled Flame left and right too). It works out what is clear with
  geometry of its own. `HumanSeeds` (6) asks for more. Gate buckets `amt-pari-human`, `amt` and `catalog-amt`.
- In-game checks owed: the room and its music, the glow of the edge, her arms' glows and the signs over her, the carpets, the
  ice under one and how long a flight takes, the rugs between the walls, the baubles' lights and their crosses, the stains and
  the pillars, the letters and the chains, the clones coming and leaving, the towers, and the statuses' icons.
