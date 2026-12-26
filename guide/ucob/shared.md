# UCoB

Upstream's `Scenarios/Ucob/` (The Unending Coil of Bahamut: its zone, the `P5` phase and the P5 Exaflares drill) with
NoirMech's phases, built one at a time, one scenario per phase and no whole-fight run (the user's picks): P5 first, then
P1, P2, P4 and P3. Released all at once with UWU's, once both fights were built, in 0.5.2.14 (2026-12-12). A
release's full test run is in the cloud now, never on the user's PC (`guide/testing.md`).
- Visuals and boss auto-attacks are checked against the user's ACT logs and game data before a phase ships (the user's
  rule, after TEA P4's beta colours); what couldn't be confirmed is listed when asking to release.
- Seats (`UcobSeats`): the guides' spots, four left of the line the strat calls north (L1 to L4) and four right (R1 to
  R4): MT L1, OT R1, H1 L2, H2 R2, M1 L3, M2 R3, the physical ranged L4 (Liquid Hell's baiter), the caster R4.
- Waymarks: the user's "Neurolinks + Dives" first, so it is the default, then upstream's "Aether Markers".
- One scenario instance plays every run of a session, so a scenario makes its run's twisters, hatches and puddles in
  `Run`.
- The arena: the level shows its object sets by weather, so each phase plays on its own (Twintania's 2, Nael's 21,
  Bahamut Prime's 30, Twintania and Nael's 31, Golden Bahamut's 32, the five in the zone's list), fading over about 2 s
  as the weather turns. Until Dec 2026 every phase ran on upstream's P5 weather 32 and showed his floor and sky. P2
  opens on Twintania's and turns to Nael's with her music, 3.12 s before Heavensfall lands (`UcobZone.TurnTo`, from the
  scenario's `RunInstanceEvents`), a later start at once. The arena objects (EObj 2007457, bound by layout): the death
  wall turned on a second in, in every phase, as upstream's P5 had it; the Teraflare sky (Piece1) in P4 alone, a second
  in (it stands from before the favour until Teraflare); the Dalamud's sword (Piece4), which only Nael's weather shows,
  sinking in seven steps from -0.09 to 11.06 s after Heavensfall lands (`UcobZone.SinkTheSword`), a later start sending
  the last step a second in (UNVERIFIED that it shows the sword already sunk); P3's Heavensfall plays the same steps in
  the game, where weather 30 shows nothing, so P3 sends none. The weathers and the objects' cues are the game's files
  and the user's logs; when each turns, to the second, is UNVERIFIED. `UcobZoneTests` holds them. In-game checks owed:
  each phase's arena against the fight's, P2's turn with the music, the sword sinking and a later start's pose, and
  the Teraflare sky in P4.
- Unseen casters (a hidden Nael Geminus in P2 and P3, Tenstrike's unseen Twintania) take the helper's model 480
  (`ModelCharaId.Unseen`): `InvisibleHelper` hides no model, so they were drawn as Nael on Bahamut Prime.
  `UcobUnseenCastersTests` holds every UCoB scenario to it.
- `TankPresses` (Core): a strat presses a seat's invulnerability (Hallowed Ground, Holmgang, Living Dead, Superbolide)
  or its tank limit break 3 as a player does. With "Resolve your own actions" off their JobActions rows play nothing,
  so a bot's statuses are put on here (an invulnerability's 10 s, a limit break 3's 8 s on every living member); the
  player's seat is pressed through `UseAction`, which only a headless run's debug bot acts on. A limit break 3 needs a
  full gauge and empties it. Given a stand-in job (TOP's Run: Dynamis), a seat whose own job has no invulnerability
  takes that job's status with no press.
