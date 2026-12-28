# The bots' rotations

Between mechanics every bot faces the boss and plays its job's rotation at it: cast bars, weaponskills, spells and abilities in the
order a player of the job would press them. For show only, as the user asked on 2026-12-28; no damage and no health, which the user
ruled out on 2026-12-11. "Bots play their rotation" in the settings (`Configuration.BotRotations`) is on by default and
applies at once to a standing run. The idea and the shape of the tables are SimGym's, another fork of AnoMech
(github.com/K1r0h/SimGym, AGPL-3.0). The weapons in their hands: `guide/bot-looks.md`.

## The rule it stands on
The run can't tell the show from nothing. It schedules no event, draws from streams of its own (`world.Stream("bot-attacks-<slot>")`)
and moves nobody; `Rotation`, `IsCasting`, `IsBusy` and the locks read as they would without it; and what the strat or the fight has
a bot use comes first. `BotAttacksCatalogTests` holds that for every strat in the catalog: one seed with the show off and on, and every
actor's place, facing and statuses on every frame, every row the fight sends and every press of a strat's have to be the same.
Whatever is added to it has to keep that suite green, and nothing of the sim's may read `ShownRotation` or `SimCast`'s `showing`.

Every other headless run has it off (`ScenarioRun`, `TimelineRun` and `PracticeRun` install a config with `BotRotations = false`), so that
a suite counts the fight's own casts. A test that wants it sets it in `Configure`.

## The pieces
- `Core/Game/Ai/BotAttacks.cs`, one a `SimWorld`, ticked before the party. `ScenarioSession` starts it once the party is seated and stops
  it as the run is judged. Only in a local session: in multiplayer a seat may be a player's, and the peers get what the host sends.
  A bot whose rotation throws stops for the run with a `[BotAttacks]` warning in the log, and the others go on.
- `Core/Game/Ai/JobRotations.cs`, the tables of the eight jobs `PartyPresets` seats, and `JobRotation.cs`, what a table is made of: the
  opener, then a burst whenever the action it opens on is ready again, and between them the loop. They are written for level 100.
  `Of` works out a lower level's: a button above the duty's level gives way to the one it came from (`Before`), or its step is left out;
  `OnlyWith` and `InstantFrom` are for a step that level changes. `Grants` is what an action needs pressed before it (a combo's proc, a
  form, a stance), `Prices` a gauge that fills with time (lilies, Polyglot) and `Pays` what adds to one, `Charges` those the level's
  traits add, and `Apart` how long to leave between two of a kind (a damage over time). `AsReady` is what goes out whenever it is off its
  recast, outside the opener and not in the last 8 s before a burst.
- `SimCast.Shown.cs`: `ShowCast`, `ShowAction` and `DropShown`. A cast or an action of the run's own (`NativeCast`, `NativeEffect`) takes a
  shown bar down first and tells `BotAttacks` how long the bot is busy (`TakenOver`).
- `SimulatedMotion.LookAt` turns the model alone. A walk, a placement, a forced move or a turn of the strat's ends it. `Aimed`: turned some
  way by the strat (`TurnTo`, `Face`, a `finalRotation`) and not walked since; such a bot keeps its facing and holds its fire if the
  target is behind it, so gaze dodges stay as they were. An order to where the bot already stands is no walk (`IsSentElsewhere`): several
  strats give one on every frame, and it ended the look, the aim and the cast each time.

## When a bot attacks
- It hits the nearest enemy that is targetable, hostile, seen by the client and not invincible (671, 775), and stays on it while it
  reaches it or no other is 3 y nearer. With none it waits, and a bar that is up comes down.
- It casts only once it has stood for 0.2 s and drops the bar if it walks before the last 0.5 s of it (a slidecast). On the walk it uses its
  instants, and a melee out of reach throws what it has; a monk waits. A dragoon's Jump waits until it stands, held by nothing (`Leaps`).
  Over the whole catalog about one cast in seven of a healer's and one in five of the black mage's is dropped so.
- One weave after a cast and two after an instant. After 15 s away from a burst, or 30 s from anything, it doesn't take up where it left:
  the string starts over, or the next one does if the burst's own action isn't ready again.
- It holds back under Pyretic, Amnesia, Pacification, Silence, DMU's Shackled Healing and Abilities (`Forbidding`), any status that locks
  actions or control, a limit break's lock, and in the last 2 s of an Acceleration Bomb.
- A fight's own rules go through three hooks (`BotAttacksInFightsTests`). A scenario sets the last two in its `Run`, and the end of the
  run clears them.
  - `HoldFire(seconds)`: nobody attacks for that long. TEA P4's Ordained Stillness.
  - `Spares`: who leaves whom alone. TOP P2's Packet Filters, by the form an Omega is in; DMU P3's Decisive Battles; TFV's two bosses, each
    hurt by one Vengeance, and the Flameborn; FRU P2's Crystals of Darkness; TEA P1's Jagd Dolls, but for a doll's own holder until it is
    ready to be fed.
  - `First`: what whoever reaches it hits before anything else. FRU P2's Crystals of Light, UWU's next Infernal Nail and the gaols of a
    healer (Titan) and of Suppression, and one's own Jagd Doll. UWU P2's melees stand out of the nails' reach and stay on Ifrit.
- In UCoB P4 both melees' spots are about 9 y from either boss for 73 s: the dragoon throws and the monk stands.
- Nothing in the tables moves its user for good, or needs what does: no Onslaught, Primal Rend, Intervene, Winged Glide, Dragonfire Dive,
  Stardiver, Thunderclap, Repelling Shot or Ley Lines. Nothing mitigates either, since a bot's mitigation is the strat's.

## A new job or fight
- A seat on another job needs a table of its own, or the bot stands there as before. `JobRotationsTests` checks every table at levels 70, 80,
  90 and 100: buttons the level has, none that moves its user, and each pressed within ten minutes.
- A new fight needs nothing, unless it punishes an action, has an enemy a player must leave alone or one to kill before the boss: then one
  of the three hooks, or a line in `Forbidding` for a status.

## UNVERIFIED in game
How the casts and hits look on a bot, the boss flinching without a number, the noise of eight rotations, what the battle log says of
them, the facing on a walk, and whether a bot's bar goes at once when it is dropped.
