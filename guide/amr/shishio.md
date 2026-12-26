# AMR Shishio

`Scenarios/Amr/Shishio/`, "Shishio", in `AmrZone.ShishiosRoom` (territory 1156; UNVERIFIED until seen in game): the whole fight
from the pull to the last Unnatural Wail in nine parts (`AmrShishioParts`, Start from), on the fight's clock from the pull.
Savage's ids and timings, the medians of eighteen public clears. Two `Party finder` strats on one base
(`AmrShishioPartyFinderAi`, the ghosts in its `.Ghosts.cs`): EU (https://raidplan.io/plan/JskbCtbstgovJQu6), the default, and NA
(https://pastebin.com/wZups8t2). They part at the Wails' spreads and stacks alone. Party-only, no solo or multiplayer; the
enrage isn't played.
- Stormcloud Summons: he eats clouds one to three times, and each breath makes what is left wider and adds a line. At the first
  and the third (`AmrRevel`) a line sets off the clouds within 7 y of it 1.07 s later, those set off whatever is in their reach,
  and so on. At the second and the fourth (`AmrCrossfire`) each cloud shoots a line at a spot it locks as its bar begins, some at
  a player. How long he stands in the middle after either hangs on how many he ate (`FreeAfterRevel`, `FreeAfterCrossfire`).
- Both are walked by `Core/Game/Ai/WalkPlan.cs`, as AMT Lone Swordmaster's Plummets are:
  a way over the floor past areas that go off one after
  another, worked out backwards over a grid from the last, one plan for every bot. It is made anew as another bar shows its
  area, about 12 ms in a release build and 70 the first time, and each bot asks it where to run ten times a second. Being
  inside at the very moment one goes off costs far more than being inside just before or after it, since a sweep of lanes may
  leave no other way.
- Noble Pursuit's rings show 0.2 s apart, in the order of his dashes (the gap UNVERIFIED), so that the order can be read.
- Haunting Cry's thralls leave one square (`AmrThrallSet`), the second always 135 degrees on from the first. A Wail's stack is
  always on the healer and one of the DPS, never the tank.
- The ghosts: four, each after its own player at 2 y a second, go off 6 y round themselves eight times, 2.05 s apart, and then
  two players each need a tower and a corner of their own. The bots plan the whole of it together (`PlanTheRoutes`) and lose
  nobody. Beside a human they plan again every 0.41 s from where it walks and where a sensible player would go on to, take what
  tower or corner it leaves and change with each other when one can't be reached. Its ghost and theirs follow walks nobody knows
  ahead, so about one run in thirty beside the suite's human still loses somebody to a ghost, and the suite lets one in six.
- Where a player ends is guessed from where it will be as the souls go off, never past that moment: guessed any further ahead, a
  player walking into its tower read as one on its way through it, and the bots left theirs.
- A mistake that is lived through once gives a Damage Down for 30 s and fails the run, a second in the same moment kills, as at
  ASS's bosses (`Scenarios/Mistakes.cs`).
- The edge shows by a map effect (12.5), and two more make the floor round at a Summons and square again after it
  (UNVERIFIED, each), at once in a later start.
- UNVERIFIED besides what the code marks: when the clouds and the thralls come and leave, that the thralls in the corners can leave
  the south, what a stack taken alone, an empty tower, Rokujo Revel and Lightning Bolt do, that two hits at once kill a tank too,
  and that he says nothing (no line is known).
- Tests: `AmrShishioScenarioTests` (every cast and status at its time for both strats, each later start against the whole fight,
  one mistake at a time), `AmrShishioStateTests`, `WalkPlanTests` and the human suite `AmrShishioPartyFinderHumanTests` on
  `AmrShishioHuman` (both strats, every seat, walking or sprinting, up to half a second late, on its spots or a yalm off; every
  order of the Wail, every number of breaths, either soul and either of two towers or corners). At the ghosts it keeps to the wall
  and is by its own tower or corner as early as players are in the clears. `HumanSeeds` (6) asks for more. Gate buckets
  `amr-shishio-human`, `amr` and `catalog-amr`.
- In-game checks owed: the room, its floor's changes and its music, the clouds, the lines and the bolts, his dashes and the
  rings, which arm a thrall raises, the ghosts and their tethers, the towers, the Wails' statuses' icons, and whether a plan is
  felt as a hitch.
