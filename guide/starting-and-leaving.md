# Starting and leaving a run

What stands between pressing Start and the first mechanic, what a death and the real party do meanwhile, and what comes back after.
The stay's safety (the two packet filters, the guard, the lift) is upstream's `ZoneControl` and `ZoneControl.Guard.cs`.

## Starting
- `Core/Game/Game.FirstStart.cs`: a stay's first start waits as one record, `firstStart`. The latest Start is the one that
  waits, and everything that ends a run (`EndRun`: Stop, Leave, another start) calls it off. Upstream hands the start to
  `Framework.RunOnTick` 2 s after the zone-in, which nothing can take back: a Stop or a second Start in those 2 s left the
  first to start anyway. The idea is SimGym's.
- The window shows a waiting start as "Starting" and offers Stop, which calls it off and stays in the arena. The party is
  seated all the same, as the zone takes packets.
- `Core/Game/ArenaLoad.cs`, one for each stay (`InstanceSession.Arena`): a run starts once the zone has taken packets for
  2 s (upstream's wait, for the party's doppels) and the client has had the arena loaded for 1 s. The client's word is
  `IZoneControl.HasLoaded`: `GameMain` reads territory 0 from a load's start until its models are up, and then the
  territory's own id. StandaloneSim reads the same, and saw up to 4 s on a fast PC.
- A client that never gives its word starts the run after 30 s (`PatienceSeconds`) with a warning in the log. A zone that
  takes no packets for 60 s is left again and the chat says so; it was 15 s, less than a slow disk needs. A multiplayer
  host waits for its slowest player's arena the same way (`PrepareRun`'s answer), up to 60 s, and a peer still loading as
  the host leaves goes with it at once.
- The log says `[ArenaLoad] The arena was loaded N s after the zone took packets.` at every zone-in, or the warning in its
  place. UNVERIFIED in game by NoirMech: that line, and that a cold load keeps its floor.
- Tests: `FirstStartTests`, `ArenaLoadTests`, `SlowArenaTests` (multiplayer); `FakeZoneControl.LoadFrames` and
  `TakesPackets` make a slow zone.

## Leaving
- A cooldown that ran out during the stay is ready on the server, so the lift ends it here too. `RecastTimes.Finish` also
  clears its total: with that left, an action with charges reads as having none (SimGym's fix; UNVERIFIED in game).
- What the player gave themselves (Sprint, a tank's cooldown) while a start waited, or after a Stop, comes off as they leave:
  `SimPlayer.Despawn` sends the emptied list. A run's own start and end do it too, and a leave before any run had neither.
- A walk the client was ordered onto ends with a stop, not with the end that lets go of it. A forced march and Confused's
  chase have the client walk its own player to a target (`PlayerMotion.ForceFollow`). The end packet only stops the walk being
  ordered anew: the last order stays, and until it is walked out the client ignores the movement keys. A death, the revive,
  `SetPosition` and the zone's revert leave it be (read from 2026.11.25's exe), so a player who died on a march went on
  walking, in the inn too after a leave. `ForceFollow(null)` sends `StopForcedMove` after the end, which cancels the order, a
  dead player's too (UNVERIFIED in game). Keep the end first. The stop leaves a push, a knockback or a carry that has just
  begun whole, so a Confused player who is let go as one begins still goes all the way (from the same exe). Tests:
  `ForcedWalkEndsTests`, on a fake client whose end leaves the walk on as the real one's does.

## A death during a run
- The client asks a dead player "Return to starting point?" wherever the duty's rules let one return. Seen in Another
  Merchant's Tale, where its Yes stopped the game; StandaloneSim saw it in Another Sil'dihn Subterrane.
- The rest here is read from 2026.11.25's exe. The Yes starts the fade and raises `BetweenAreas` at once, without waiting for
  the server, which is what the guard stops the game for. A No leaves the "Starting Point" notification up, and a click on
  that brings the window back. Where the territory has a timed return, the client starts the same transition by itself, with
  no window, once the countdown is at 0, and in a run it always is, as only the server sets it.
- The window, the notification and the timed return all come from the frame update of UIState's `Revive`, at least 3 s after
  the death. It has a switch of its own, a byte at +0x2F that ClientStructs has no name for: at 1 the update is skipped (but
  in its state Reviving, where it only closes up and goes back to Alive).
- `ReturnPrompt` holds the switch at 1 from before the arena's load until the lift, in every fight, and for a multiplayer
  peer too, whose stay is its own. It looks every frame, since the client turns the switch off itself as a cutscene ends. The
  guard is as it was.
- The switch doesn't stop the answer to a window already open, so the client's own reset comes before it: the state back to
  Alive and every window closed. The lift gives the switch back as it was, after another reset. Only the way back to the
  title clears it otherwise: left at 1 it would hide the window after a real death, and a real Raise's too.
- One signature finds the reset together with the two small functions after it that turn the switch off and on, so it also
  proves the places of the state and the switch. When a patch changes them nothing is touched, and the log says
  `[ReturnPrompt] The return prompt may open on a death in this stay`. Then read `Revive`'s update again from the exe (the
  object is at UIState +0x1360, the update is what UIState's own calls on it).
- Not enough by themselves: refusing the window as it opens (StandaloneSim's way) leaves the notification up and the timed
  return running; refusing the answer leaves the timed return; `AgentRevive`'s own Show and Update aren't on the way.
- UNVERIFIED in game by NoirMech: the log's `[ReturnPrompt] Held for the stay`, a death with no window, a real death's window
  after a run, and the timed return itself, with which duties have it.
- Known gap, older than this: a peer that unloads the plugin while dead in a run isn't revived on its own client
  (`Plugin.DisposeOnceOutOfStay` leaves with the peer's natives still in, which drop the revive), so the prompt opens in the inn.
- Tests: `ReturnPromptTests`, against a model of the client's update.

## The real party during a run
The receive filter keeps every party packet from the client, so the game shows no ready check and no change of party
until the run is left, and nothing the player does reaches the server. `PartyWatch` reads the packets the filter holds, in
the branch that holds them, and tells the player: a chat line for who joined, left or was removed, a disband and a
listing's end; a chat line, a toast and a sound for a ready check and for the last place filled.
- It only reads. No packet is let through, kept for later, answered or sent, no hook is added, and both filters are as they
  were. So a ready check can't be answered from a run, or brought back after it: the line says to leave and ask for
  another. AsuMech goes further: it replays the held packets at the lift, with six hooks that stay on outside the sim.
- Opcodes change with every patch. `ProtocolReceiver.cs` (AsuMech's, with its tests) reads them from the running game: it
  runs the client's own packet dispatch in a model, for every opcode, and gives each packet its place among the
  receiver's methods, an order patches keep. It reads the exe on disk, on a thread of its own, once a session, at the
  first stay; about a second.
- `PartyPacketMethods` (in `PartyNews.cs`) holds the places, for a protocol of 775 packets (the three versions from
  2026.10.06 to 2026.11.03) and for one of 776 (2026.11.25, which has one more, at 132). They are used only if the count
  is one of those and the two packets the filter lets through (`Configuration.ZoneDownOpcodes`, published for each game
  version by Hyperborea) sit where that count has them. Otherwise nothing is told and the log says why (`[PartyWatch] No
  ready check or party change is told during runs`), with the places of those two.
- After a patch that does so: read the new map from the game's exe (`ModuleImage.FromFile`, `ProtocolReceiver.Read`) and
  line it up with the last one in `ClientReceiverMaps`. karashiiro/FFXIVOpcodes names some 170 opcodes of every version, and
  a name whose place moved shows where a packet came or went; a list fresh after a patch can still be wrong. Then look at
  what the game does with each party packet, since that names it whatever its place. In 2026.11.25's exe all nine do what
  `PartyNews` reads: the receive switch (`PacketDispatcher.OnReceivePacket`) has a case of its own for the party event, the
  party list and the notice, and sends places 21 to 31, 33 to 37 and 39 on to a second switch on the opcode, in the
  cross-world party's handler, where each has its own code (the disband reads nothing of its packet, the ready check says
  log message 3790, the roster reads eight entries of 0x58).
- `PartyNews` turns packets into lines. It checks each one's contents (a name reads as a first and a last name, a content id
  is a member's or begins like the player's own, a listing's end is one of the game's eight messages for it), so a packet a
  patch moved there is passed over. Only a disband says nothing to check it by, so it counts only in a cross-world party.
  A party of one world is told by its whole list, whose ids are encoded, so names tell its members apart.
- UNVERIFIED in game by NoirMech: every line. The log says `[PartyWatch] Party packets known` or why not.
- Never log a member's name: the log says only what kind of change was told.
- Tests: `PartyNewsTests`, `PartyPacketMethodsTests`, `ProtocolReceiverTests`.
