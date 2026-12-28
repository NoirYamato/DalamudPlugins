# The bots' looks

The party's stand-ins, bots and other players' puppets alike, each have a body of their own: no two of one race, with a random
tribe, sex, face, hair, colours and build. Upstream's are eight female Lalafells. The gear stays the job's own
(`PartyPresets`), since it is what tells the seats apart. The user's ask, 2026-12-28.

- `Core/Game/Party/BotLooks.cs` deals the eight bodies from one seed, as the 26 customize bytes a spawn packet carries. Each is
  drawn from what the character creator offers its tribe and sex (`CharaMakeType`), so nobody has another race's face or hair. Left
  off by choice: face paint, lipstick, small irises, and eyes of two colours.
- They are dealt once a stay in the zone (`SimParty.looks`): a restart, Retry, Drill and a change of seat keep every seat's face, and
  the next zone-in brings another party. The looks are no part of a `PartySlot`, whose equality decides who is respawned.
- In multiplayer each client spawns its own stand-ins, so all deal from the session's code
  (`IPartyProvider.LooksSeed`): one party for the whole session, the same on every client, and nothing on the wire.
- The seed is not the run's, so a run's rolls don't change with the looks. Under `FakeGame` it is fixed (`FakeGame.LooksSeed`),
  because TEA P4's copies are sent wearing their player's body and a test's packets have to repeat.
- Nothing in the sim reads a body: every race has the same hitbox. A body the sheet can't make falls back to upstream's Lalafell,
  with a `[BotLooks]` warning in the log if it threw.
- `dalamud.log` and NoirMech's own log name each body as it spawns (`[BattleCharas.SpawnDoppel] ... body <hex>`), in the
  packet's order: race, sex, body type, height, tribe, face, hairstyle.
- UNVERIFIED in game: that every body draws, and what the job gear's hats do on a Viera and a Hrothgar.

## CharaMakeType
A row a tribe and sex, `(tribe - 1) * 2 + sex`, with up to 28 menus. `Customize` is the byte a menu sets, but for two: the voice's menu
says 0, and the menu for the size of the irises says 15, the left eye's colour. By `SubMenuType`:
- 0 and 1, a list: the byte is `SubMenuGraphic[choice]`. A Hrothgar's faces are 5 to 8. Hairstyles and face paint have it as the
  `FeatureID` of the `CharaMakeCustomize` row that `SubMenuParam[choice]` names.
- 2, a palette of `SubMenuNum` colours, and 3, the eyes', which has both.
- 4, checkmarks, a bit each: five in the first menu and the next two in the second.
- 5, a slider from 0 to 100.
