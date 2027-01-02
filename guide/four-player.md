# Four-player duties

The Criterion dungeons and Quantum fights. Each boss room is a `BossRoom`, an `IZone` of its own on the dungeon's name and
territory, with its floor's middle as the origin (height included, 533 at Zeless Gah's and -300 at Lala's), so a stay, a
helper pool and an arena belong to one room.
- `IZone.Seats` is the party its fights are played with, `PartySeats.Full` unless a zone says otherwise. A light party is
  MT, H1, M1 and R1; rosters stay eight long and indexed by `PartyRole`, the other four empty. The player's job or pick folds
  into its pair's seat (`PartySeats.Fold`), and the start gate counts only the zone's seats as empty.
- Rolls draw from the party's seats: use `RoleList`, `RoleListBuilder` and `SimParty.GetRandom`, never `Rng.NextRole` and its
  like, which name all eight. A per-seat setting is read with `PerRoleSetting.Resolve(world.Party)`, and a strat places its
  four with `AiMove.Light` (or `Create(four).Assignments(four roles)`).
- The menu groups zones by `ZoneKind`, then by name (`ScenarioCatalog.Duties`). Picking a boss only selects it; Start in
  another room of the same dungeon leaves the room and enters the next (`RunController.LeavesARoomFor`, Retry and Drill's
  replays through it too). The settle in the inn between them waits out up to 5 s of what would refuse a start, a jump or
  a cast (`SettleWait`'s `patience`), and what refuses it after that is said in chat. Another duty still asks for a Leave.
- The Role pick for these fights is its own (`SetupMemory.LightRole`: Tank, Healer, Melee, Ranged), so it never changes the
  eight-player one; Rotate has nothing to alternate there and is left out.
- No replay of these duties exists yet, so `BossRoom` leaves out the spawn wall and guesses every map effect slot at rest at
  4 (UNVERIFIED).
- The Aetherial Flow to the next room (a dark whirl with a magenta and a light blue ring, about 1 y south of the middle at the
  Swordmaster's) is a level object of the first two rooms of each dungeon. Its file (`sgvf_w_lvd_b0186.sgb`) has no timeline and
  no row among the map effects, so it plays from the moment the room is loaded, where the duty's server keeps it shut until the
  boss is dead (on video at the Swordmaster's and Darya's; the other six read from the game's files alone). `BossRoom.Portal` names
  it by its layout id and `Core/Game/RoomPortal.cs` switches it off for the whole stay, a late or returning one too (the client
  brings an effect that it streams back in up again by itself, `Interop/LevelObjects.cs`); the log says
  `[RoomPortal] Shut the portal N.` once, or warns that the room has none. The last rooms and TFV's have none. Look for such an
  object when a room shows something nobody cast. In-game check owed: that it is gone from all eight floors.
- They are other kinds of instance than every ultimate (InstanceContent type 20 for Criterion, 9 for The Final Verse, 1 for the
  ultimates). `ZoneControl.IsReady` logs what the zone still lacks each time that changes, and a stay's end drops an
  InDeepDungeon condition the reload left up, which would refuse the next start.
- What their fights share beside upstream's pieces, for any fight: `Scenarios/SeatDeal.cs` (one card for each seat, every deal
  as likely as the next, picks kept), `Core/Game/Ai/AiLooks.cs` (a strat that looks at its spots again and again sends only the
  bots that have somewhere to go), `Core/Game/Ai/ClearFloor.cs` (the nearest spot clear of what is about to go off, for safe
  spots that follow from where things stand), `WalkPlan.cs` beside it (a way past areas that go off one after another, AMR
  Shishio and AMT Lone Swordmaster),
  `WayRound.cs` there (the shortest way round the corners of a floor and what lies on it, AMT Lone Swordmaster),
  `Core/Map/JoinedRectanglesArena.cs` (a floor of joined rectangles), `Core/Game/ForcedMarch.cs` (a march the fight makes a
  player walk; TEA P4's too, and with `atItsPace` a human's client gets nowhere sooner than a bot, AAI Lala),
  `Floor.ToTheWall` (how far a rectangle's wall is), `Core/EnemyActions/UpToTheTarget.cs` (a charge that stops at its target,
  DSR's Holy Shield Bash too), `EnemyActionEffects.PushAlong` (a push the way the action runs, the same for everyone: a wind)
  and `SimOnlyStatus.Held` (a player or an enemy held where it stands beside a status whose sheet row the sim reads no hold
  from). `Held` stops a human's actions too; `SimOnlyStatus.Rooted` holds only the walking (`guide/fru/p1.md`).
- A forced march's status walks the player's own client by itself: 1257, 1681, 3719 (at a speed of 4), 3737 and 5174, five ids fixed
  in 2026.11.25's exe and no sheet column. Losing it, by a status list too, halts them, and it cuts a push short, so `ForcedMarch`'s
  fallback push may not show (UNVERIFIED in game, like what such a status does through a pause).
- `BossRoom.EdgeKills` false is a floor whose edge does less than kill; its fight then plays the edge itself.
- `BossRoomTests`, `BossRoomMoveTests`, `RoomPortalTests`, `PartySeatsTests`, `RoleListTests`, `SeatDealTests`, `AiLooksTests`,
  and `ClearFloorTests`; the fakes load any zone
  at once, so nothing headless shows that the client opens one.
- Both kinds of duty open and load their room round the player (seen in game, 2026-12-24). In-game checks owed: Leave and a start
  after it, the floor's height for casts, markers, bots and event objects, the arena's look, the party list with four, and the menu.
