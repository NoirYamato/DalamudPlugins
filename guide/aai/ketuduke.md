# AAI Ketuduke

`Scenarios/Aai/Ketuduke/`, "Ketuduke", in `AaiZone.KetudukesRoom` (territory 1180, 40 by 40, map 875, BGM 991; UNVERIFIED until
seen in game): the whole fight from the pull to his last Tidal Roar before the enrage in eight parts (`AaiKetudukeParts`, Start
from), on the fight's clock from the pull. Savage's ids and timings, the medians of sixteen public clears, normal and Savage,
which run on the same times. Two `Party finder` strats on one base (`AaiKetudukePartyFinderAi`): EU
(https://materiaraiding.com/dungeon/aai), the default, and NA (https://pastebin.com/RRSG6YAK). They part at Blowing Bubbles and
the snakes alone. Party-only, no solo or multiplayer; the enrage isn't played.
- Fluke Gale, twice (`AaiGale`): the first wind blows east or west over two quarters across from each other, the second north or
  south over the other two, 20 y each. Four crystals burn the row or column they lie along where the winds leave them, so what
  lies in a wind has to be read a move ahead. Both supports are in bubbles and go with the winds and both DPS are bound, or the
  other way round, and the last round is always the opposite of the first, its Hydro too. Four layouts of crystals for either pair
  of quarters. Every crystal lying across faces west but one, at (-5, 15) in the last layout with the north-west's wind first, which
  faces east in every clear that had it.
- Blowing Bubbles (`AaiBlownBubbles`): sixteen bubbles cross the floor, four from each wall, in one of two patterns that mirror
  each other, while six puddles go down where each stood and a stack and a spread go off among them, in either order. Each strat
  walks steps worked out for the rows as measured. EU's is the "constant flex": the DPS alone change sides, whichever comes first,
  and stack with the other support, tank with melee and healer with ranged. NA's tank and melee go round one way and its ranged
  and healer the other, and tank stacks with ranged and healer with melee.
- A bubble that touches a player holds it for a second and carries it past the wall, which kills. What it does is UNVERIFIED, and
  so is how near a touch is, 3.5 y here: in sixteen clears players stood that far off a blown bubble and further without being
  taken and none nearer, and the free bubble took its rider from 3.47 y. Its hold ends with the carry, so with God mode on whoever
  it took can walk back in.
- Strewn Bubbles and Twintides, twice: four rows go off and then the other four, under a near and a far tide in either order, and
  every row lies there for 10.7 s first, so all eight are down before any goes off. The bots stand north and south on the line down
  the middle, a step to its clear side. The last tides come the other way round from the first unless picked: UNVERIFIED, seen so
  in the four clears that showed both.
- The snakes (`AaiSnakes`): two of the four in bubbles and two players too. A snake turns to the nearest as its bar starts and
  lashes that way, its bar on itself: one in a bubble kills who is in one too, one on the floor who isn't, so each player takes a
  snake of the other kind. The logs name a player as the target of these bars, as they do for others whose packet names the caster.
  EU's take their turns clockwise
  from north in the order tank, healer, melee, ranged; NA's tank and ranged go clockwise from north, healer and melee the other
  way round from the west, tank and melee changing when tank and ranged share a debuff. Before it they spread clockwise of their
  snake, and look at the player from 170 to 175: one who goes counter-clockwise of its own, as a quarter of the parties did, takes
  them all round with it.
- Angry Seas: everyone within 5 y of the line down the middle dies and the rest are thrown 12 y off it. With the stack first the
  pairs stay by the line on their knockback immunity, with the spread first they let it throw them.
- Fluke Typhoon (`AaiOrbs`): two orbs of four cross the room on the wind, and so does whoever steps into the free bubble, to the
  tower nobody walks to. The towers show with the bubbles on the orbs (UNVERIFIED). The ranged rides from the east and the healer
  from the west. A bubble nobody took goes as the nets do
  (UNVERIFIED when: it was ridden in every clear).
- He waits 1.1 s before he runs at the tank, glides to the middle at 21.61 facing the way he goes, and stands there from then on,
  turning with the tank. His swings are one clear's whole chain, on the fight's clock by the casts around each: medians over
  clears that swung different chains leave gaps no fight has. The last four are the shared steps that chain had yet to reach. He
  swings only with the tank in reach, so the bots' tank misses some of them.
- A mistake that is lived through (a crystal, an orb, a puddle, a row, a tide) leaves Magic Vulnerability Up, a Damage Down for 30 s
  and fails the run (`Scenarios/Mistakes.cs`); the next magic hit under it kills, a stack or a spread's own 1.96 s of it too.
- Whoever is bound or in a bubble also carries `SimOnlyStatus.Held`, since the sheet rows of both hold nobody in the sim.
- What a hit does shows as long after it goes off as measured, by action. The far tide's 0.6 s and the first circle's 0.97 s are
  UNVERIFIED, since only the near tide was seen to hit anyone.
- UNVERIFIED besides what the code marks: that nobody else but the two bubbled gets Fluke Gale's stacks, that the layouts and
  patterns seen are all there are, how the crystals, orbs and snakes ride a wind, the animations, where the EU board puts anyone
  at the crystals beyond the halves (its sheet is a picture without an address), and that he says nothing (no line is known).
- Tests: `AaiKetudukeScenarioTests` (every cast, hit and status at its time, his walk, each later start against the whole fight,
  one mistake at a time), `AaiKetudukeStateTests`, `AaiKetudukePartyFinderAiTests` (each strat's snakes and which side of them
  they spread on, the pairs and the spreads among the bubbles) and the human suite `AaiKetudukePartyFinderHumanTests` on
  `AaiKetudukeHuman` (both strats, every seat, walking or sprinting, up to half a second late, on its spots or a yalm off where
  there is room; every gale, pattern, tide, pair of snakes, side of its snake and side of the orbs). It works out what is clear
  with geometry of its own but for the walk among the bubbles, which it takes from its strat, at most half a yalm off when it is
  half a second late. `HumanSeeds` (6) asks for more. Gate buckets `aai-ketuduke-human`, `aai` and `catalog-aai`.
- In-game checks owed: the room and its music, that a bound or bubbled player really can't move and can again after, the winds'
  signs, the crystals and the orbs landing, riding and bursting, the blowers and their bubbles, the rows, the snakes and which are
  in bubbles, the free bubble's ride, the towers' looks, his tides, that Angry Seas' omen covers the whole room from north to
  south, and the statuses' icons.
