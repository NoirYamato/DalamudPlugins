# ASS Silkie

`Scenarios/Ass/Silkie/`, "Silkie", in `AssZone`'s own room (territory 1076, floor height 471, map 804, BGM 936; each UNVERIFIED
until seen in game): the whole fight from the pull to the last Total Wash in five parts (`AssSilkieParts`, Start from), on the
fight's clock from the pull. Savage's ids and timings, the medians of ten public clears. One strat, EU/NA `Party finder`
(`AssSilkiePartyFinderAi`, https://pastebin.com/htyvm36x). Party-only, no solo or multiplayer; the two soaps after the last
Total Wash and the enrage aren't played, since no clear lives to see them.
- Everything goes off by one of three colours (`AssSuds`): green all round but within 5 y, blue in a cross 10 y wide, yellow in
  four cones on the diagonals of what it comes from. `AssSilkieActions.Soaped` and `Spree` hold each colour's action after a
  soap and at Soaping Spree, `Places` where each comes from.
- `AssSilkieState` holds the live fight for the strat: Silkie, her tail and each puff's place and colour. A sweep and a soap
  give the puffs they go over her colour, the ewers' water takes any off, and a duster leaves its puff with none
  (`OnActionResolved`), so what goes off at a Spree follows from where the party stood.
- Her tail goes as its soap's duster goes off, and about 6 s after a Spree's bar starts; at the first Spree she has none, so only
  the puffs go off there.
- A soap goes at the marked player and stops there: all four share the line, the marked one at its far end. She lands where the
  marked one has got to 1.6 s later (UNVERIFIED to a few tenths), so it can still draw her, and her duster goes off from there. A
  blue one freezes a player who stands still as it hits, a green one throws the line 15 y, a yellow one leaves Forked Lightning,
  whose end is a circle round each.
- A puff changes colour with the hit: a sweep's as its hit shows, a soap's and the ewers' water's at once. A player one sweep has
  hit dies to the next.
- A tethered puff jumps 10 y toward its player and turns the way it went, so its cross or cones turn with it; two that land within
  4 y of each other wipe the party (the distance UNVERIFIED).
- A mistake that is lived through once gives a Damage Down for 30 s and fails the run, a second in the same moment kills, as at the
  Gladiator. The purple border kills nobody: it bleeds while stood on and 15 s after, and fails the run too. It shows by a map
  effect (15.5, UNVERIFIED), at once in a later start.
- She follows the tank but for her warps to the middle (30.0, 113.6) and the north (243.0). Her swings (870) come every 3.02 s.
- The strat gives fixed spots where the board does and otherwise reads the floor (`ClearFloor` over the puffs and her tail as they
  are), every half second. In the soap's line the three in front stand between her and wherever a marked human stands, and the bots
  step to and fro as a blue one comes. The others take their spots off a marked human till she lands, and go round her only then.
  Under a blue tail they finish on the board's two marked squares. From 215.5 they go with a human tank wherever it takes her. The
  last Spree's spots by the north wall have only about 1.4 y to spare, less when a player drew its puff a yalm off.
- UNVERIFIED besides: when the puffs and the ewers come and leave, what she shows as she warps, that a soap takes all four, that
  the first two soaps never go at the tank, that the four row layouts seen are all there are, how fast the green soap throws and
  from when, how wide the first two sweeps are, that a second sweep kills, what Carpet Beater asks of a tank, and that she says
  nothing (no line is known).
- Tests: `AssSilkieScenarioTests` (every cast, status and tail at its time, the puffs' colours before each Spree, each later
  start against the whole fight, one mistake at a time), `AssSilkieStateTests`, `AssSilkiePartyFinderAiTests` (the marked
  squares, and the bots beside a player who takes her somewhere odd) and the human suite `AssSilkiePartyFinderHumanTests` on
  `AssSilkieHuman` (every seat, walking or sprinting, up to half a second late, on its spots or a yalm off; every puff it can
  draw, either end of the rows). It reads the floor with geometry of its own. `HumanSeeds` (6) asks for more. Gate buckets
  `ass-silkie-human`, `ass` and `catalog-ass`.
- In-game checks owed: the room and its music, her tail's and the puffs' colours, the puffs coming and leaving, their arrows, tethers
  and jumps, the ewers and their water, the soap's marker, her warps, the purple border, and the statuses' icons.
