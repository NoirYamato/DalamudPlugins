# AAI Statice

`Scenarios/Aai/Statice/`, "Statice", in `AaiZone.StaticesRoom` (territory 1180, map 877, BGM 991, a circle of 20 y; UNVERIFIED
until seen in game): the whole fight from the pull to her last swing before the enrage in six parts (`AaiStaticeParts`, Start
from), on the fight's clock from the pull. Savage's ids and timings, the medians of nine public Savage clears; the normal duty
runs 0.15 s ahead of them from the balloons to Shocking Abandon and the same elsewhere. Two `Party finder` strats on one base
(`AaiStaticePartyFinderAi`, with a file each for the spreads, the dartboards and the presents): EU, the default, and NA
(https://pastebin.com/RRSG6YAK). They part at two places alone: where a march into a stack starts and ends, and which side of the
arm each player goes to at the last dartboard. Party-only, no solo or multiplayer; the enrage isn't played.
- The gun (`AaiGun`): of eight rounds one of the first and the last misloads, and one in between. A first that misloads makes the
  next Trapshooting a stack and the one after it a spread, a last the other way round. The other one's number, less one, is the
  slice Trigger Happy leaves blank. The two Trapshootings look the same, so the rounds are all there is to go by. A start between
  a reload and what it was read for says the misloads in chat (`TellTheMisloads`).
- Bombs (`AaiBombs`): one in the middle and five round it in two linked threes, one of which goes off. A single bomb of that three
  glows, 17.4 s before they go off at every set, and the links, up from 3.8 s after the bar, tell the other two; both threes' links
  look alike. At the first dartboard the outer ones turn three or four places on, each drawn by a helper of its own that stands
  where it goes, five helpers a step, and slide there facing south all along. At the first presents the middle one always goes off,
  and two of its ten pairs never do.
- The dartboard (`AaiDartboard`): two rings of twelve cells in three colours, the inner one a cell on from the outer. Two darts on
  one colour kill everyone on it, as does one on the colour the homing pattern is on (that it takes those on the colour alone is
  UNVERIFIED). Two casts from the middle land them all: 35185, a small hit on everybody, and 36035, which goes out every time and
  hits nobody where no dart is wrong. A dart whose holder went down lands where it lies and counts with the others.
- At the first presents a missile and a claw each go after their player at 2.1 y a second from 194.65 and kill that player alone
  on touch, 2 y off, until a second after the rings. The two with a missile are chained, and a chain breaks once they are 34 y
  further apart than they were as it came on. One still whole as the fireworks go off, 5.1 s after it came on, kills both with a
  hit of its own (36033); its icon counts down from 15 s and says nothing of that. The chained ones' circles reach 20 y, and the
  stack beside them is the other two's. A bot with a claw goes 17 degrees along the wall away from it once the rings are over.
- The fire arms (`AaiArms`) turn ten degrees at a time from 8 y out to the wall. The bots go behind the arm between the two
  allowed colours, the pair by the wall close to its line, and a chained one that has to pass an arm goes round inside it. The
  first and the fourth slice either way are of one colour, so a dart on the chain and one on the pair have to go to different
  sides.
- The staffs turn to one and the same player as their bars start (the healer here, UNVERIFIED), and the ball of fire the way she
  faces.
- The needles and the balloons' bursts are harmless: everybody stands in the blank slice under its knockback immunity.
- A forced march (`Core/Game/ForcedMarch.cs`) is 12 y in 2 s by the way the player faces. At the last presents two march at 306.53
  and two at 317.55, each pair one way; the bots end theirs where the rings and the bombs leave room.
- She stands for 1.1 s at the pull. For each run to the middle she stands 0.75 s after the cast, is there half a second later and
  turns north once the next bar is up. Her swings (`Swings`) are one real chain, not medians over several: 213.1, 216.1, 219.1 and
  225.2 go on to 231.2.
- Trigger Happy and an arm lived through once give a Damage Down for 30 s and fail the run, as at ASS's bosses
  (`Scenarios/Mistakes.cs`). A second slice in the same moment kills. So does an arm's next step on whoever stays in it, and any
  arm within the 2 s the fireworks leave everybody open to fire (241.75). Everything else that hits somebody it shouldn't kills,
  and is at least a player's whole health in the fight: two trap hits at once, a pair stack taken alone, a bomb, a ring, a touch,
  a chain and a wrong dart. A tank has the health for two trap spreads or two steps of an arm and lives through them; the sim
  doesn't count further, so it lives through four as well. A trap stack of three kills too here, though the normal duty's is lived
  through by three (UNVERIFIED in Savage).
- Shocking Abandon asks a tank for 37% mitigation (`AbandonMitigation`): it is about 210k bare on 132k. The big cooldown is 30%
  at the duty's level 90, so it needs another beside it.
- The bots look where a player stands: they share out what is left of the floor at a spread, go with the player at a stack that no
  march of the player's leads into, take the colour the player leaves, and at both chains take the end the player doesn't go to. A
  player who steps to and fro within a yalm stands there too (`WatchTheHuman`). One chained to the player waits in the middle at the
  last dartboard until the player has gone 3 y out to one side, or till 236.8.
- A stack on the first dartboard gathers in the middle, where three slices beside each other are three colours, unless the middle
  bomb goes off, and then on a line between two bombs. Once the bombs are spent each dart takes the nearest cell of its colour to
  where the player stands.
- At both fireworks the bot that shares the pair's stack with the player comes within its reach: along the wall at the presents,
  and as far out and as near the arm's line as the player at the last dartboard. Its own dart keeps it on the colour the other
  dart leaves. With the player more than 1.6 y over on the other side it goes there too, and the chained dart lands nine degrees
  short of its end instead, on the next colour. A chained bot with the other dart does the same whichever colour the player's is
  on.
- Nothing says what shows the two balloons: the sim lays out her cushion from the island's story route in their place.
- UNVERIFIED besides what the code marks: that the EU sheet's silence at the first dartboard means NA's colours, that the threes
  of bombs seen at the presents are all there are, and that she says nothing (no line is known).
- Tests: `AaiStaticeScenarioTests` (every cast and status at its time for both strats, each later start against the whole fight,
  one mistake at a time, nothing left on a player God mode keeps up), `AaiStaticeStateTests`, `AaiDartboardTests`,
  `AaiStaticePartyFinderAiTests` (each strat's march and sides, and the bots beside a player who picks its own: every side of the
  arm with every deal of the darts, every place to stack) and the human suite `AaiStaticePartyFinderHumanTests` on
  `AaiStaticeHuman` (both strats, every seat, walking or sprinting, up to half a second late, on its spots or a yalm off where
  there is room, and going the other way or to another place where that is as good; every gun, dart, march, chaser, set of bombs
  and arm). It works out what is clear with geometry of its own. `HumanSeeds` (6) asks for more. Gate buckets `aai-statice-human`,
  `aai` and `catalog-aai`.
- In-game checks owed: the room and its music, the rounds and the misloads on her gun, the numbers over the slices, the bombs,
  their links and the one that glows, how they turn, the dartboard's colours, the homing pattern and the darts, the balloons and the
  needles, the presents, who chases whom, the staffs, the chains, the ball of fire's arrow and the arms, the marches and the
  statuses' icons.
