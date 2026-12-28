# What the client needs from us

## What a hit shows before it lands
Whoever follows the fight by its packets works out where a hit lands from the cast, not from our areas. So what we send has to
agree with where we hit (every fight checked on 2026-12-24).
- A swipe or a cut that lands to a side of the caster's facing carries that turn in its cast (`CastSpec.Rotation`: Moko's cuts,
  Gladiator's halves, DMU P2's wings). `AreaSpec.Rotation` turns the area alone, for the few whose cast keeps the facing
  (FRU Twin Stillness' rear half, the line a dash leaves behind it).
- A line through its caster is cast from there with `AreaSpec.StartsBehind`, not from its far end. A rectangle with a bar and
  the plain omen (`general02f`) is cast from its back edge instead, since the client draws that omen forward from the cast's
  place (TFV's Blade of First Light, AAI Lala's mines). The logs mislead here, as they have the helper in the middle of what it
  hits. AAI's Angry Seas is cast from its back edge too, for whoever reads its line forward from there; its omen is another
  (`daiichiram_tossin01p`), and how the client draws that isn't known (in-game check owed: whether it covers the whole room).
  AMR's Rokujo Revel stays in the middle, and so does AAI's Saturate, cast from its crystal: where the real one is placed isn't
  known (in-game check owed: whether its omen covers the whole line).
- A cast's turn can tell what comes later, on a circle too, whose hit it doesn't change (TFV's icicles and blasts), so it is worth
  reading out of the logs, once per kind of cast.
- An event object that has gone off goes with `SimEventObject.FadeAway`: `FadeOut` alone leaves it standing unseen, and the next
  set is read with it. A `SimEnemy` leaves by itself. One the fight takes off with a beat of its own (`PlayBeat`: AMT Darya's
  deadly tiles, rings and bubbles) gets that beat first, since it is by the beat that others know it is gone. What burns
  on the floor (heat, a pillar, the fire under a rock) goes with `SimEventObject.BurnOut` instead, by its state.
- What goes off one after another is spawned in that order. Two that spawn on one frame reach the client in either.
- The sign over a boss for a line at one player names that player (`AttachLockonVfx(lockon, at)`: AMT Lone Swordmaster's Fangs,
  FRU P2's Hallowed Ray, TFV's Spinelash). Without it the line runs from the boss to himself.
- An icon over an actor that isn't a head marker is a VFX on that actor (`SimCharacter.ShowVfx`), not one placed on the ground
  where it stands, which nobody can tell whose it is.
- A boss that leaves and comes back within its fight stays one actor, untargetable and out of sight (AMT Pari's Doubling): a
  fight is over for whoever follows it once its boss is gone.
- What can be hit in the fight is targetable, its rocks too (AMT Lone Swordmaster), and a prop that lights up plays its timeline
  as well as its status.
- Who follows the fight hears nothing sent before it has begun, which is as its first boss can be targeted and is in combat. So the
  map effects a later start finds there wait for that (`TfvFight.OnceTakenUp`), and of two bosses the one it begins with is
  targetable last, once the client has the other (`Warps.OnceThere`).
- When a hit shows nothing in game, first look in dalamud.log for its caster: one the client never got casts into nothing, with
  a warning (Sent before a spawn lands).
- `CastRows.TurnedFromTheFacing` gives a test how far each cast went out from its caster's facing.

## An enemy's gear and body
The client takes a weapon, gear and a body only from an actor's spawn packet, never from its own sheets. Retail's packet
carries what the BNpcBase row's NpcEquip and BNpcCustomize rows say (upstream's captured FRU looks equal theirs). Without
them a human (ModelChara type 1) stands undressed in a T-pose, since his race picks his animations, a demihuman (type 2)
isn't drawn, and a monster with a weapon of its own has none.
- `SimEnemy` puts the row's `Looks` in every spawn that gives no `Appearance` and no `ModelCharaId`, so a scenario need
  not. That dressed UWU P4's Lahabrea, AAI's Lala and Statice, AMT's Lone Swordmaster and Moko's archers, and gave
  UCoB's Nael her weapon. All six are UNVERIFIED in game.
- `ShownEnemiesTests` fails on any human or demihuman of any fight on the menu, from the pull or a later start, that
  spawns with neither. `SpawnedLooksTests` has the rule itself.

## An enemy's name
The client colours an enemy's name by whether it is in combat and by who struck it first, which the server says in a packet
of its own: yellow out of combat, orange in combat and struck by nobody, red once struck by the player or their party.
No server says so in a run, where the player's and the bots' hits only show (`guide/bot-rotations.md`), so all stayed
orange. `SimEnemy` has every hostile one but the unseen helpers tagged by the client's own player
(`IBattleCharaProxy.SetTagger`), each frame, on a peer's client too. In-game check owed: red names and target rings in
every fight, on a peer too, and an ally's name as it was (FRU's Gaia and Ryne, and AMT's rocks, which the game's data
puts on the players' side).

## Sent before a spawn lands
The client has a spawned actor only 2 to 6 frames after its spawn packet, and drops every actor control and cast sent to
it before (`SimNpc.PacketSpawnPending`; `FakeBattleCharas.PacketSpawnFrames` models it, 0 frames unless a test asks).
- It makes three spawned actors a frame at most, in the order they were asked for, so the last of 62 takes 21 frames.
  `SimNpc` waits 90 frames before it gives one up; at upstream's 20, a phase that opens on more than 57 lost the last ones, and
  all they cast, with no sign but a line in the log (TOP P4's stack markers and line stacks). `FakeBattleCharas.SpawnsPerFrame`
  models it, and `ShownEnemiesTests` plays every strat so and fails on an enemy given up on. A cast from an actor the client
  doesn't have warns in the log (`EnemyActionHandler`).
- `SimEnemy` holds back its target and whether it can be targeted until the client has it, so a scenario may give both on
  the spawn's own frame. `ShownEnemiesTests` plays every strat on the menu and every later start with spawns landing
  late, and holds what each enemy shows to what the sim has. The `OnceThere` calls and the looks for a landed boss that
  some phases still wrap a target in are no longer needed for it.
- A bot's status list goes out again once the client has it (`SimPartyNpc`), so a later start may give statuses on its
  first frame.
- Anything else sent that early is still dropped, so wait for the spawn: a timeline through `Warps.Play` (a model spawned
  `HiddenUntilShown` stays unseen without its warp in, as Ifrit's dashing clones in UWU P2 and P4 did,
  `UwuIfritsClonesTests`), a cast, a model state or an enemy's `ShowHealth` through
  `Warps.OnceThere`, or give it in the spawn itself.
- Left dropped: the warp in of TOP P5 Delta's arm units (upstream's; they are spawned visible) and timeline 449 on UWU
  P3's four helpers (0.09 s after their spawn, as the logs have it, UNVERIFIED that it draws anything).
- `SentBeforeItLandsTests` plays every four-player fight, from the pull and from each later start, with spawns landing late and
  fails on anything sent to an actor too early, a cast's bar too. It doesn't see an instant cast, or a tether sent to an actor that
  is there and ends on one that isn't.
