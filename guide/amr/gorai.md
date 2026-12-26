# AMR Gorai

`Scenarios/Amr/Gorai/`, "Gorai the Uncaged", in `AmrZone.GoraisRoom` (territory 1156, 40 by 40; UNVERIFIED until seen in game):
the whole fight from the pull to the last Unenlightenment before the enrage in seven parts (`AmrGoraiParts`, Start from), on the
fight's clock from the pull. Savage's ids and timings, the medians of ten public clears. Two `Party finder` strats on one base
(`AmrGoraiPartyFinderAi`, both Reincarnations in its `.Reincarnations.cs`): EU (https://raidplan.io/plan/JskbCtbstgovJQu6), the
default, and NA (https://pastebin.com/wZups8t2). They part at Fighting Spirits' numbers alone. Party-only, no solo or multiplayer;
the enrage isn't played.
- A seal (`AmrSeal`): six rocks in one of four layouts, a red ballad (big rocks, one wide line a flame) or a blue one (rings,
  and eight narrow lines, five from the north and three from the west, two of them laid twice), and a stack on two of the four.
  The two ballads are never of one colour, and the two seals never have the same rocks (UNVERIFIED). Each leaves two open
  corners across from each other, a pair and a stack in each. Its rocks and flames are gone before the next.
- A player who dies with a stack or a spread on sets it off at once on somebody else (UNVERIFIED: on whom), and the tether of
  one who dies at the first Reincarnation goes on to a living player who holds none.
- At Flintlock only the healer behind the tank is spared the whole of the line: a third player in it dies (UNVERIFIED).
- He runs to the middle in 0.65 s and turns back to the tank half a second later. After a ballad's fires, after Impure Purgation
  and after the Humble Hammer he turns to the tank without walking, however far off it is, until he goes after it again (59.5,
  84.3).
- The first towers (`AmrFirstHand`): a colour and a turn for each, a second tower two turns on in the other colour, and a tether
  on the two who don't soak, which goes to whoever stands in its way. Its cone leaves the vulnerability a tower kills on, 0.1 s
  before the towers go off, so a cone over a tower kills. An empty tower wipes, and so does one a hand not due stands in alone.
- The last towers: half the room is one colour's. Each drops a tower of its first colour on the other half, and takes an inner, a
  corner and a dropped one on its own, with the walls' lines right behind them (`AmrFlicker`). Two dropped towers within 8 y of
  each other wipe the party (UNVERIFIED).
- Fighting Spirits throws everyone 16 y, so EU's number one, by the middle, needs its knockback immunity. He jumps at one to four
  and the middle, and his cross is turned the way he jumped. Out of one cross and clear of the next is 2.4 s of the 2.6 there are
  on foot, so a player has to go at once.
- The set towers and the floor are sent as map effects and the dropped towers as event objects, as the fight does it. The floor
  changes once the first Unenlightenment's bar is over (14.78, UNVERIFIED), and at once in a later start.
- The room's edge burns and doesn't kill, as at Zeless Gah's (`BossRoom.EdgeKills` false). It fails the run, as does every mistake
  that is lived through (`Scenarios/Mistakes.cs`).
- The bots look where a player goes. At a seal the pairs change corners with it, at Impure Purgation and the last towers they
  take what it leaves, and at the first towers each takes the tether the player doesn't go to and passes the player's own
  outside its holder, never between it and him. The one a player shares a stack with stands by it wherever it waits, at a seal
  within its corner and at Cloud to Ground wherever the lanes let it through, and after a stack by the wall takes the spot the
  player leaves.
- UNVERIFIED besides what the code marks: when the rocks, flames, orbs and towers come and go, that the four rock layouts and the
  two of the flickering lines are all there are, that Shock is lived through, and that he says nothing (no line is known).
- Tests: `AmrGoraiScenarioTests` (every cast and status at its time for both strats, the map effects, each later start against
  the whole fight, one mistake at a time), `AmrGoraiStateTests`, `AmrGoraiPartyFinderAiTests` (each strat's numbers, and the
  bots beside a player who takes another's place or waits off the plan's spot) and the human suite
  `AmrGoraiPartyFinderHumanTests` on `AmrGoraiHuman` (every seat, walking or sprinting, up to half a second late but a quarter
  at the crosses, on its spots or a yalm off where there is room; every seal, lone ball, hand, set of lanes and number, and
  stacks taken by the wall). It works out what is clear with geometry of its own. `HumanSeeds` (6) asks for more. Gate buckets
  `amr-gorai-human`, `amr` and `catalog-amr`.
- In-game checks owed: the room, its floor's change and its music, the rocks and the flames in either colour, the orbs and the
  shrunk one, the hands over the players, the towers' looks and when they show, the tethers, the exaflares' arrows, the numbers
  and his jumps, the lines from the walls, the edge's Burns and the statuses' icons.
