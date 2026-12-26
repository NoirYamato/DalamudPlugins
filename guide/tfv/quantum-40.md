# TFV Quantum 40

`Scenarios/Tfv/`, "Eminent Grief" in `TfvZone.Instance` (territory 1311, 40 by 30): The Final Verse at forty offerings, one
fight against two bosses at once, from the pull to the last Unholy Darkness (543 s) in seven parts (`TfvParts`, Start from), on
the fight's clock from the pull. Ids and timings are the medians of fourteen public clears, the swings one clear's own chain.
One strat, EU/NA `Party finder` (`TfvPartyFinderAi`, https://pastebin.com/FH64TYyW, a file each for the opener, the gaol, Sin
Bearer with the chains after it, the Flameborn and the end). Party-only, no solo or multiplayer; the enrage isn't played.
- Each piece is a class of its own on `TfvFight`, which holds the run's clock, both bosses and what the pieces read of each
  other (`TfvBlaze`, `TfvBounds`, `TfvRings`, `TfvTowers`, `TfvCombos`, `TfvChains`, `TfvSpinelash`, `TfvShackles`, `TfvGaol`,
  `TfvLashings`, `TfvEruptions`, `TfvCrime`, `TfvDrain`, `TfvFlames`); `TfvScenario.Run` is the fight's timeline.
- Vengeance (`TfvVengeance`, `TfvPuddle`): a pool's colour is given or renewed as it is stepped into, for 60 s, and never by
  standing there. Light hurts Grief alone and Dark the Eater alone: a press of the player's at the wrong one is said in chat and
  fails nothing. Letting it run out fails the run and takes the player's hands off it for 5 s.
- Simplified on purpose, damage first: both bosses' health is a show (`TfvHealth`) and the 15% rule isn't played, a font falls
  to whoever has it in reach (`TfvGaol.FoughtBy`), the minions only show, for 16.8 s, and die by themselves, swings do nothing,
  and nobody is healed or dies of damage: a hit that a party would live through hurt is a Damage Down or nothing, as the clears
  have it. Two Flameborn bursting within 5 s, a chain held for 3.6 s, an empty Lashings tower and a tank alone in Spinelash
  without an invulnerability are the mistakes that kill. Spinelash asks for two in its line, whoever stands outside pays
  nothing, and what sharing it by fewer than four costs isn't played.
- The bosses' slides for Spinelash and their way home are half-second pushes one after another, which keep them facing south.
- The human presses, the fight listens (`TfvPresses`): a hit on a Flameborn makes it theirs, a heal or an ability under the
  Shackles goes off as it would land (0.7 s and 0.6 s after the press), once in 2.1 s, an Esuna takes Doom off. A human healer
  that doesn't press it is cleansed for, unless its job can't. Only heals that give health back at once and by the healer's own
  hand count: no regens, shields, pets or ground heals, which never set the Shackles off in the clears. The bots' own Shackles
  go off for show, whenever nobody else is in reach.
- The Devoured Eater is a part of Grief (`EnemySpawnConfig.PartOf`, slot 0, his BNpcParts row 75): the client keeps it 15 y
  ahead of him by itself (6.01 times his scale of 2.5, where the clears have it), its name 5 y up and its ring 15 y, and it has
  no model of its own. The part names him by his entity id, which is 0 until the client has made him, so the Eater is spawned
  once he is there, and what is planned at the start asks for it when its time comes (`TfvFight.Bar`). UNVERIFIED in game.
- Forty offerings are statuses of eight stacks, four on Grief, two on the Eater and one on each font
  (`TfvFight.GriefsOfferings`, `EatersOfferings`); another plugin reads the fight's strength from them, so they are there before
  he can be targeted. It looks for the Eater only until then too, so Grief waits for the Eater to land.
- The walls, windows and towers are map effects (`TfvConstants.MapEffect`), the crystals and the gaol event objects. The walls are
  the sim's own too: nobody comes nearer than 2.5 y to the middle of one, which shuts the ring but for a gap that hasn't got its
  wall yet, from 5 y to 8.5 y out.
- A start from Second towers falls between a Blaze's crystals and its blasts. Which way a crystal's row runs is told by the cast
  before it alone, so Grief performs both casts again, unseen, each ahead of its own six crystals (`TfvBlaze.TakeUp`). Without
  it a follower has rows with no direction, and works on them without end.
- The towers come 14.2 s before they go off, which is what another plugin counts on; the clears show them there from 12.1 s before
  at the latest.
- Bots walk by `TfvWalker`: beats and errands on the fight's clock, round every pool of the colour they mustn't take, round the
  Flameborn's rings and round the walls of Bounds of Sin. `TfvFlameLeads` works out where an owner has to stand for its
  Flameborn to walk past every pool but one, and the strat's Flameborn plans (`TfvFlamePlan`: one merge by default, two, or three into one) name who hits which, where
  they meet and where they burst; whoever's would burst too soon after the last takes the long way.
- The bots look at the human all along: the tower, the chain spot and its layout (either set, mirrored or not, the rest dealt so
  that both chains still break), the exit of Bounds of Sin, the window, the side of the gaol, the eruptions' corner, the ring to
  touch, Sin Bearer's place, and the Flameborn it took or left.
- The bots' own ways, where the deck leaves them open: rings in two pairs each time, the third combo left toward the towers when
  the middle is unsafe, sprints out of Bounds of Sin and to the third chains, and a window that is still whole for every
  Spinelash. A Flameborn that comes late is burst in the order that ends soonest (`InTheOrderTheyBurst`), and whoever it leaves
  too far from its side of the third combo takes the nearer side, and light from the pool by it.
- The tail's caster stands turned itself; every other line's turn is in the cast, as the clears show them.
- An icicle of Bounds of Sin faces the way its wall's arrow will, which tells the roll early, and every blast of Scourging Blaze
  after the crystals' own faces the way its row runs. The walls go as the end goes off. A Flameborn grows by its model's scale and
  not by its form alone, and an icon over both players tells that two rings of different colours met.
- UNVERIFIED besides what the code marks: what the Eater and Grief say (no line is known), whether the client holds a player under
  this fight's Bind by itself, the towers' leaving, what a Flameborn does in a pool of dark, and the room's weather and music.
- Tests: `TfvScenarioTests` (every bar, hit, status, marker and tether at its time, each later start against the whole fight),
  its `.Shown` (what a hit shows before it lands) and `.Mistakes` (each attack from just inside and just outside, one mistake at
  a time), `TfvStateTests`, `TfvPartyFinderAiTests` (the bots beside a human that does something else) and the human suite
  `TfvPartyFinderHumanTests` on `TfvHuman` (every seat, walking or sprinting, up to half a second late, on its spots or a yalm
  off, on the plan's spots or on the others that are as common). It reads the fight with geometry of its own, and a tank or melee
  whose Flameborn was taken hits the one that is left. `HumanSeeds` (4) asks for more. Gate buckets `tfv-human`, `tfv` and
  `catalog-tfv`.
- Known and left: at the second Bounds of Sin's chains, beside a human who is half a second late, a yalm off and on another
  seat's spot of the other set, a bot's cross can still catch it, once in the 640 runs that part was played with (20 seeds).
  What the fight casts from two hidden helpers of base 18540 (both Drain Aether hits, the swings that show) comes from plain ones.
- In-game checks owed: the offerings and what another plugin makes of them, that the Blade's omens run from the north wall to the
  south one, the walls, their arrows and whether they stop one, the windows, the towers, the crystals, the Bind, the bosses'
  slides, the line stack's sign, the icon as rings meet, the swords and tails that tell each roll, the gaol (event object
  0x1EBEC0) and the fonts, the Flameborn's sizes, rings and tethers, and the room's look and music.
