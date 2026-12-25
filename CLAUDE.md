@AGENTS.md

# NoirMech

NoirMech is a fork of [AnoMech](https://github.com/anomek/AnoMech). `AGENTS.md` above is upstream's guide and stays
byte-identical to upstream but for one bullet of NoirMech's, on cloud sessions; this file adds only what NoirMech
changes. NoirMech stands on upstream's release v0.5.3.0 (`75bbf5e`), so `git diff v0.5.3.0` shows every NoirMech
change:
- the rename (below);
- TOP P1 (below): the Omega scenario (`Scenarios/Top/P1Omega/`) with an `[LPDU] Light PF` strat and Start from, the
  `TopZone.P1` phase, `TopP1Constants.cs` and `TopP1Actions.cs` (P1 ids and actions, kept out of upstream's
  `TopConstants.cs` and `TopActions.cs`); in upstream's `ScenarioCatalog.cs`, a `using` and its entry ahead of P2;
- TOP P2 (below): "Omega-M and Omega-F" (`Scenarios/Top/P2OmegaMF/`), the whole phase as one scenario in upstream's
  `TopZone.P2` phase, upstream's Party Synergy entry off the menu, its files and tests kept; `TopP2Constants.cs` and
  `TopP2Actions.cs` (P2 ids and actions beyond Party Synergy's, kept out of upstream's `TopConstants.cs` and
  `TopActions.cs`); in upstream's `TopP2PartySynergyScenario.cs`, `Run` split into an internal `Play` that takes up the
  run's two Omegas and rolls from a stream it is handed, and its Optical Laser's unseen caster on the eye's own side; and
  in upstream's Party Synergy, NoirMech's EU strat:
  the EU `[LPDU] BPOG/GOPB` strat (`TopP2PartySynergyLpduAi`), listed first in
  `AiStrats` so EU and it are the default pick (upstream's NA strat is index 1), and `Group => "NA"` on upstream's
  strat. Its eye-spread spots are
  Alninio's: on Remote Glitch the corners stand on the diagonal shurikens (45° and 135° from the eye) and the
  middle rows 15° either side of the side shuriken, all 19.4y out; on Mid Glitch the corners are 35° off the
  eye line at the rim and the middle rows sit halfway between waymarks;
- the user pause (below), with its `ActionsBlocked` in upstream's test fake `FakeLocalPlayerInput.cs` too;
- TOP P3 (below): the Intermission, Hello World and Monitors scenarios with `[LPDU] Light PF` strats, played as one,
  "Omega Reconfigured" (`Scenarios/Top/P3OmegaReconfigured/`), the three off the menu, the `TopZone.P3` phase,
  `TopP3Constants.cs` and `TopP3Actions.cs` (P3 ids and actions, kept out of upstream's `TopConstants.cs` and
  `TopActions.cs`);
- TOP P4 (below): the whole phase as one scenario, Blue Screen, with an `[LPDU] Light PF` strat, the `TopZone.P4` phase,
  `TopP4Constants.cs` and `TopP4Actions.cs` (P4 ids and actions, kept out of upstream's `TopConstants.cs` and
  `TopActions.cs`);
- TOP P5 Delta (below):
  - the EU `[LPDU] Light PF` strat (`TopP5DeltaLpduAi`), listed first in `AiStrats` so EU and it are the default
    pick; upstream's strat is index 1 and gains `Group => "NA"`, the automarkers and a turn by the eye's `Turn` in
    `AdjustEyePosition`, all of which upstream's Tuufless strat, its subclass at index 2, inherits;
  - `TopP5DeltaCloseJobs.cs` (below), called once each from upstream's `SeatTethers` and `Validate`;
  - small edits to upstream's Delta State, overrides, settings window and scenario and to
    `Multiplayer/Protocol.cs`: the Automarkers setting, the State's forced-band flags and their replay fields, the
    tether seating order, and the eye on all four cardinals. For the eye, `NorthSouth` gains `Turn`, `East`,
    `West`, `Cardinals` and `WithEffectIndex`; the State rolls one of the four; the scenario turns the beetle, the
    Final, the eye unit and the arm units by `Turn` and, for eye S, mirrors the arms' facing with their spots; and
    the replay's `EyeSpawnIsNorth` became `EyeSpawnEffectIndex`;
- TOP P5 Omega (below): the EU `[LPDU] Light PF` strat (`TopP5OmegaLpduAi`), listed first in `AiStrats` so EU and
  it are the default pick; upstream's strat is index 1 and gains `Group => "NA"`, and its scenario tests pass
  `NaStrat = 1`;
- TOP P5 Sigma (below, played only in Run: Dynamis): the EU `[LPDU] Light PF` strat (`TopP5SigmaLpduAi`), upstream's
  strat under LPDU's name and group, listed first in `AiStrats`; upstream's strat is index 1 and gains
  `Group => "NA"`, which its Tuufless strat, a subclass at index 2, inherits;
- TOP P5 Run: Dynamis (below): upstream's Delta, Sigma and Omega played as one, "Run: Dynamis"
  (`Scenarios/Top/P5RunDynamis/`), with Omega's Solar Rays and swings between them and Blind Faith after them (`TopP5Actions.cs` and
  `TopP5Constants.cs`, kept out of upstream's `TopActions.cs` and `TopConstants.cs`); in upstream's three scenarios a `Play` that takes up the Omega the part before left and
  rolls from a fork of the run's stream, in Omega's the second Hello World's order dealt as the first goes off, a hook in
  Sigma's strat for its signs (`PlaceSigns`), and in Sigma's and Omega's overrides and States a pin of the seats the part
  before left Quickening Dynamis on (`TopDynamis.cs`); upstream's three entries off the menu, their files and tests
  kept; in Core, `Core/Game/Party/HeardInvulnerabilities.cs` (a human tank's own invulnerability heard with "Resolve
  your own actions" off) and, in `TankPresses`, a debug-driven player's invulnerability status put on as a bot's is,
  `HasAnInvulnerability`, and a stand-in tank job whose status is put on a seat whose own job has none;
- TOP P6 (below), in upstream's `TopZone.P6` phase:
  - the P6 Gauntlet (`Scenarios/Top/P6Gauntlet/`, shown as "Alpha Omega"), all of P6 as one scenario with an
    `[LPDU] Light PF` strat. It
    takes the place of every P6 entry in `ScenarioCatalog`, upstream's Exasquares/WC2 included: upstream's
    `P6WaveCannon2/` files are as v0.5.3.0 has them, off the menu, and their tests still run because
    `tests/AnoMech.Tests/Support/ScenarioRun.cs` constructs a scenario the catalog lacks;
  - in upstream's `TopActions.WaveCannonProtean`, `atImpact` on the lasers' Magic Vulnerability Up, so a laser of the
    next set still finds it (below);
  - `TopP6Constants.cs` and `TopP6Actions.cs` (P6 ids and actions, kept out of upstream's `TopConstants.cs` and
    `TopActions.cs`), `TopP6Mechanics.cs` (Alpha Omega and the attacks it plays), `TopP6LimitBreaks.cs` (a run's
    limit breaks and their gauge), `TopP6LpduAi.cs` (strat pieces) and `TopP6UnlimitedWaveCannonRows.cs` (settings
    rows);
  - a human tank's own mitigation at Cosmo Dive and Wild Charge, asked only of a tank's job (below): Cosmo Dive calls
    upstream's `DamageCheck.LethalCause`, and `TopP6Actions.WildCharge` copies upstream's Wild Charge effects (and
    `TopActions`' private `MagicVulns`) with a `MinMit` on its front hit, wrapping upstream's Wild Charge split in a
    `Distribution` of its own that drops the `MinMit` for a player on another job;
  - new Core pieces: `SpawnedHelperPool`, `HelperCast`, `ExaflareLane`, `BaitedPuddles` and `Verdicts` in
    `Core/Game/`, `PartyLimitBreakCast` in `Core/Game/Party/`, and `EnemyActionTimes` in `Core/EnemyActions/`;
  - one check in upstream's `RunController.StartRefusal`: a local Start is refused, with the reason, while the
    selected scenario reports `SettingsConflicts`, as the host's Start already is (a local run can report the
    Gauntlet's module check, TEA P2's Nisi start on beside Your Nisi and, in DSR, picks of the player's own that no
    roll deals: the other checks read a host's seats);
  - `IBattleCharaProxy.CastTargetLocation`, the client's `CastInfo.TargetLocation`, for where the player's own caster
    LB3 goes down: one member there, a getter in `BattleCharaProxy` like its other cast getters, and one line each in
    `PacketRecorder`, `PeerNatives`, `FakeBattleChara` and `FakeCharacter`;
  - a test harness for timelines no catalog scenario plays: `tests/AnoMech.Tests/Support/TimelineRun.cs` and
    `tests/AnoMech.Tests/Scenarios/Fakes/TimelineScenario.cs`;
- TEA P1 (below): in upstream's `TeaZone.cs`, NoirMech's `P1` phase (Fair Skies, BGM 706) beside upstream's `I1`
  and `P3`, its EU waymark preset ahead of upstream's PF Trines, and its reason for a death past the rim
  (`WentPastTheRim`); `TeaP1Constants.cs`, `TeaP1Actions.cs`, `TeaP1Mechanics.cs` (the Living Liquid, the Liquid
  Hand, the tornadoes and the attacks they play), `TeaP1JagdDolls.cs` (the pull's four dolls), the pieces later phases
  share with it (`TeaPresses.cs`, the human's own anti-knockback presses, cleanses, Provokes, invulnerability and hits
  on an enemy; `TeaBoss.cs`, a boss on its one target that walks after it out of reach and goes to whoever Provokes it;
  `TeaLiquidRage.cs`, a tornado, in its water or on none; `TeaParty.cs`, what every TEA rule reads of the party and
  whom a hit throws), and two scenarios, each with an `[LPDU] Light PF` strat: `P1LivingLiquid/`, the fight from the
  pull through Limit Cut to J Kick (the strat's pull is in `TeaP1LivingLiquidLpduAi.Pull.cs`, and the scenario's
  `OnStatusLost` hears a Throttle the engine takes off), and `P1LimitCut/`, the intermission (`TeaP1LimitCut.cs`, the
  piece Living Liquid plays as its last part), on the rules upstream's I1 Limit Cut plays for where Cruise Chaser lands,
  whom his charge throws (the engine's `On(NotFacingCaster, …)`) and when his vulnerabilities go, on its own clock, its own
  scenario off the menu. In upstream's `ScenarioCatalog.cs` TEA comes after DSR and ahead of UWU and UCoB: Living
  Liquid, then P2's, then NoirMech's P3 Alexander Prime, then P4's; NoirMech's Limit Cut and upstream's I1 Limit Cut and
  P3 Wormhole are left off the menu, their files and tests kept (they run through the catalog-less `ScenarioRun`);
- TEA P2 (below), in a `P2` phase of NoirMech's in upstream's `TeaZone.cs`, between `P1` and `I1`, on upstream's
  `TeaConstants.Weather.FairSkiesP2` and `TeaConstants.Bgm.P2`: `TeaP2Constants.cs`, `TeaP2Actions.cs`,
  `TeaP2Mechanics.cs` (Brute Justice, Cruise Chaser and the attacks they play), `TeaP2Nisi.cs`, `TeaP2Compressed.cs` and
  `TeaP2Tornado.cs` (the Final Decree Nisi, the compressed debuffs and the phase's tornadoes), `TeaP2Sludge.cs`,
  `TeaP2Mines.cs`, `TeaP2Ice.cs`, `TeaP2GelidGaol.cs` and `TeaP2Enumerations.cs` (Missile Command's sludge, unseen
  mines, ice, Gelid Gaol and Enumerations), `TeaP2PlasmaShield.cs` (the Verdict part's Plasma Shield), `TeaBossCone.cs`
  (a boss's cone fired at a player, the Verdict part's Flarethrower, a piece TEA's later phases are to share) and one
  scenario, `P2Bjcc/`, "P2 BJCC", with an `[LPDU] Light PF` strat, which plays the phase from J Kick to both bosses'
  fall in four parts; in upstream's `ScenarioCatalog.cs`, a `using` and one entry, after Living Liquid;
- the bots' contact planner (below, in TEA P2), `Core/Game/Ai/ContactTraffic.cs` with `.Human.cs` and `.Path.cs`: it
  walks the bots between their spots so that no two that a touch would hand something on between come near each other,
  beside a human it guesses. It is in Core because more than one scenario needs one, and is written generic: its user
  hands it the rule of who must not meet whom, the clearances, the hazards (each with the seats it spares) and each
  order's lane. TEA P2's strat is its
  first user; TOP P3 Hello World's own planner, of the same shape, is to move onto it in a job of its own;
- `Core/EnemyActions/OnlyThose.cs`, an `ITargetAdjustment` for an area that hits only whom the scenario knows (UCoB's
  Tempest Wing on its tethers' holders, TEA P4's Surety on one pair of several);
- TEA P3 Wormhole (below), off the menu since Alexander Prime plays it: the EU `[LPDU] Light PF` strat
  (`TeaP3WormholeLpduAi`), listed first in upstream's `AiStrats`; upstream's NAUR strat is index 1 and gains
  `Group => "NA"`, and upstream's `TeaP3WormholeScenarioTests` pass `NaStrat = 1` and read the run's scenario off
  `Game.ActiveScenario` rather than the catalog;
- TEA P3 Alexander Prime (below), in upstream's `TeaZone.P3` phase: `TeaP3Constants.cs`, `TeaP3Actions.cs`,
  `TeaP3Mechanics.cs` (Alexander Prime, Brute Justice, Cruise Chaser and their comings and goings), `TeaP3Stasis.cs`,
  `TeaP3Busters.cs`, `TeaP3AutoAttacks.cs`, `TeaP3Plasmaspheres.cs`, `TeaP3TrueHeart.cs`, `TeaP3Inception.cs`,
  `TeaP3Wormhole.cs` (upstream's Wormhole on the run's own bosses, through upstream's `TeaActions` and `LimitCut`) and
  `TeaP3DivineJudgment.cs`; in `TeaPresses.cs`, a tank's limit break 3 (`TankLimitBreak3`, and a human's heard press
  covering the party); and one scenario, `P3AlexanderPrime/`, "Alexander Prime", with an `[LPDU] Light PF` strat, which
  plays the phase from Temporal Stasis to Divine Judgment's last blow in four parts; in upstream's `ScenarioCatalog.cs`,
  a `using` and one entry, after BJCC, in place of upstream's Wormhole; in upstream's `README.md`, its line under TEA;
  and in `tools/test.ps1`, `-Phase TeaP3` and its buckets;
- TEA P4 (below), in a `P4` phase of NoirMech's in upstream's `TeaZone.cs`, after `P3`, on weather 108 (UNVERIFIED
  against 132), BGM 726, the floor P3's thaw leaves and the arena's clocks started: `TeaP4Constants.cs`,
  `TeaP4Actions.cs`,
  `TeaP4Mechanics.cs` (Perfect Alexander and the attacks he plays), `TeaP4AutoAttacks.cs`, `TeaP4FinalWord.cs`, `TeaP4Ordained.cs` and
  `TeaP4OpticalSight.cs` (the Final Word's march, Ordained Motion and Stillness and the Reprobations),
  `TeaP4Projections.cs` (Fate Calibration's projections and clones: the crosses, the J Jumps, Radiant Sacrament),
  `TeaP4Busters.cs` (Ordained Capital Punishment and Ordained Punishment), two pieces TEA's later phases are to share,
  `TeaPlaints.cs` (the Plaints) and `TeaTankShare.cs` (a tank buster shared round one point, through which P2's Double
  Rocket Punch in `TeaP2Mechanics.cs` is now decided), three members of `TeaBoss.cs` (`TurnUntargetable`, `WarpOut`,
  `WarpIn`), `TeaP4Judgment.cs` (Almighty Judgment, Irresistible Grace and Temporal Prison), and one scenario,
  `P4PerfectAlexander/`, "Perfect Alexander", with an `[LPDU] Light PF` strat, which plays the phase from his turning
  targetable to the end of his enrage in five parts; in upstream's
  `ScenarioCatalog.cs`, a `using` and one entry, after Wormhole; in upstream's `README.md`, its line under TEA, as P1's
  to P3's have theirs; in `tools/test.ps1`, `-Phase TeaP4`, P4's buckets and a
  TEA phase on every TEA bucket; and in the test support, `TimelineRun`'s `LongFrames` and `EachFrame` and
  `tests/AnoMech.Tests/Core/Native/Fakes/FakePlayerPresses.cs`;
- UWU P1 Garuda (below), in a `Garuda` phase of NoirMech's in upstream's `UwuZone.cs` ("P1", ahead of `Titan`), with its
  "LPDU v2.0" waymark preset first: `UwuLight.cs` (a fallen primal's light), a primal's swings (now
  `Core/Game/BossAutoAttacks.cs`, which FRU's bosses share) and one scenario, `P1Garuda/`, "Garuda", with an `[LPDU] Light PF` strat, from the pull to her fall; in upstream's
  `UwuConstants.cs` the LPDU waymarks, two status ids, the bubble's and the light's EObj ids, Garuda's auto-attack and
  her lines; in `UwuActions.cs` Garuda's P1 attacks and Gigastorm's bar; in `UwuUtils.cs` `IsWoken`,
  `ChargeOrAwaken` and `ChargesToAwaken`; in `ScenarioCatalog.cs`, a `using` and one entry ahead of upstream's Titan
  Gaols; in upstream's `README.md`, its line under UWU;
- UWU P2 Ifrit (below), in NoirMech's `Ifrit` phase of upstream's `UwuZone.cs` ("P2", after Garuda's): one scenario,
  `P2Ifrit/`, "Ifrit", with an `[LPDU] Light PF` strat, from his first dash to his fall; in upstream's
  `UwuConstants.cs` his lines, auto-attack and nail summon; in `UwuActions.cs` his P2 attacks, his swing and nail
  summon, Incinerate's impact delay, Inferno Howl's lock and its form before he is woken; in `ScenarioCatalog.cs`, a `using` and one entry after
  Garuda's; in upstream's `README.md`, its line under UWU;
- UWU P3 Titan (below), in upstream's `Titan` phase of `UwuZone.cs` ("P3"), with `ArenasSwitchedAfterTitan` there (the
  arenas his fall switches): one scenario, `P3Titan/`, "Titan", with an `[LPDU] Light PF` strat, from his landing to
  his fall; in upstream's `UwuConstants.cs` a helper's BNpcBase and his four lines; in `UwuActions.cs` his P3 attacks
  (the landing Geocrush, Earthen Fury, the busters, his Weight of the Land and Landslide bars, P3's Tumult) and Rock
  Throw's lock (2.1 to 0.9 s, as his swings show); in `ScenarioCatalog.cs` its entry in place of upstream's Titan
  Gaols, whose files and tests stay, off the menu; in upstream's `README.md`, its line under UWU in place of Titan
  Gaols';
- UWU P4 Ultima (below), in NoirMech's `UltimaWeapon` phase of upstream's `UwuZone.cs` ("P4", after Titan's): one
  scenario, `P4Ultima/`, "Ultima Weapon", with an `[LPDU] Light PF` strat, from Titan's fall to Ultima's in five parts
  and a "Start from" row; in upstream's `UwuConstants.cs` Lahabrea's and the bits' rows, his lines, P4's action and
  status ids and the Ultima Aether gauge's; in `UwuZone.cs`'s `Run`, what takes P4's gold and gauge off before every UWU
  run; in `UwuActions.cs` P4's attacks and limit breaks; in `ScenarioCatalog.cs` its entry in place of
  upstream's Ultimate Predation, Annihilation and Suppression, whose files and tests stay, off the menu (upstream's
  `UltimatePredationScenarioTests` reads `ActiveScenario` for it); in upstream's `README.md`, its line under UWU in
  place of those three;
- FRU P1 Fatebreaker (below), in a `P1` phase of NoirMech's in upstream's `FruZone.cs` (ahead of upstream's `P2`), with
  NoirMech's "LPDU" waymark preset first: `FruLpdu.cs` (the LPDU strat's preset, spread clock, colour pairs and light
  parties, which every FRU phase of NoirMech's reads), and one scenario, `P1Fatebreaker/`, "Fatebreaker", with an
  `[LPDU] Light PF` strat, from the pull to his fall in four parts and a "Start from" row, its ids and actions in
  `FruP1Constants.cs` and `FruP1Actions.cs` (kept out of upstream's `FruConstants.cs`); in `ScenarioCatalog.cs`, a
  `using` and one entry ahead of upstream's Diamond Dust; in upstream's Core, a knockback away from a line
  (`EnemyActionEffects.PushAwayFromLine`, through a `source` on `KnockbackEffect` and `EnemyActionContext.Knockback`);
  in upstream's `README.md`, its line under FRU;
- FRU P2 Usurper (below), in upstream's `FruZone.P2` phase: one scenario, `P2Usurper/`, "Usurper of Frost", with an
  `[LPDU] Light PF` strat, from her arrival to the ice veil's fall in five parts and a "Start from" row, playing
  upstream's Diamond Dust and Light Rampant on its own clock through their States, actions and puddles, its own ids
  and actions in `FruP2Constants.cs` and `FruP2Actions.cs`; in `ScenarioCatalog.cs` its entry in place of upstream's
  Diamond Dust and Light Rampant, whose files and tests stay, off the menu; `Scenarios/NpcYells.cs` (a boss's line
  printed in chat from the NpcYell sheet), which UCoB's `UcobQuotes.cs` now calls too; in upstream's
  `README.md`, its line under FRU in place of those two;
- FRU P3 Oracle (below), in upstream's `FruZone.P3` phase: one scenario, `P3Oracle/`, "Oracle of Darkness", with an
  `[LPDU] Light PF` strat, from Junction to Memory's End in three parts and a "Start from" row, playing upstream's
  Ultimate Relativity and Apocalypse on its own clock through their States, its own ids and actions in
  `FruP3Constants.cs` and `FruP3Actions.cs`; in `ScenarioCatalog.cs` its entry in place of upstream's Ultimate
  Relativity and Apocalypse, whose files and tests stay, off the menu; in upstream's `README.md`, its line under FRU in
  place of those two;
- FRU P4 Usurper and Oracle (below), in upstream's `FruZone.P4` phase: one scenario, `P4UsurperOracle/`, "Usurper
  and Oracle", with an `[LPDU] Light PF` strat, from Materialization to their fall in three parts and a "Start from"
  row, playing upstream's Darklit Dragonsong and Crystallize Time on its own clock through their States, its own ids
  and actions in `FruP4Constants.cs` and `FruP4Actions.cs`; in `ScenarioCatalog.cs` its entry in place of upstream's
  Darklit Dragonsong and Crystallize Time, whose files and tests stay, off the menu; in upstream's `README.md`, its
  line under FRU in place of those two;
- FRU P5 Pandora (below), in upstream's `FruZone.P5` phase: one scenario, `P5Pandora/`, "Pandora", with an
  `[LPDU] Light PF` strat, from her turning targetable to her fall, all three cycles, in six parts and a "Start from"
  row, playing upstream's Fulgent Blade and Paradise Regained on its own clock through their States, with TOP P6's
  `TopP6LimitBreaks` for the gauge and the limit breaks, its own ids and actions in `FruP5Constants.cs` and
  `FruP5Actions.cs`; in `ScenarioCatalog.cs` its entry in place of upstream's Fulgent Blade and Paradise Regained,
  whose files and tests stay, off the menu; in upstream's `README.md`, its line under FRU in place of those two;
- DSR (below), `Scenarios/Dsr/`: seven whole-phase scenarios of NoirMech's, each with an `[LPDU] Light PF` strat
  (`P1TheVault/`, `P2KingThordan/`, `P4Eyes/`, `IntermissionRewind/`, `P5KingThordan/`, `P6NidhoggHraesvelgr/` and
  `P7DragonKing/`), with the pieces they share beside upstream's files, and in upstream's:
  - `P3Nidhogg/`: the phase carried on to his fall and Start from; its Easthogg, now the LPDU strat, listed first in
    `AiStrats` so EU and it are the default pick, its Westhogg (NAUR) at index 1, both `DsrP3NidhoggAi`, which gains a
    `Group`. Upstream's `DsrP3NidhoggScenarioTests` pass `NaStrat = 1`;
  - the four drills of v0.5.3.0 (P5 Wrath of the Heavens and Death of the Heavens, P6 Wroth Flames, P7 Exaflare's
    Edge), off the menu, files and tests kept: a `Play` or an `Attach` that takes up the phase's actors and rolls, and
    what they had wrong put right;
  - `DsrZone.cs`: the P1, P2, P4 and Intermission phases, the two LPDU waymark presets ahead of upstream's NAUR one,
    each floor's map row and its reasons for a death past the edge; ids and actions in `DsrConstants.cs` and
    `DsrActions.cs`; in `ScenarioCatalog.cs`, the eight entries in the fight's order; in `README.md`, their lines; and
    in `tools/test.ps1`, `-Phase DsrP1` to `DsrP7` and `DsrRewind` with their buckets;
- what DSR's phases brought to Core and the test support, for any fight:
  - `Core/Game/Floor.cs` (a spot on the floor and back), `TimedLine.cs` (a value on straight lines between moments)
    and `Core/UserActions/PressTarget.cs` (whom a press on "the current target" went at, which TEA and TOP P6 read
    too);
  - in upstream's actions: `CastSpec.Interruptible`, `SimEnemy.Cast`'s `secondsLeft` (a bar a later start finds part
    gone), a cancelled bar's steps leaving the queue (`EventScheduler.Remove`), and `DamageCheck` naming a missing
    invulnerability only to a tank whose job has it;
  - in upstream's actors and party: `SimNpc.ShowHealth`, `BNpcBaseRow.Looks` and `IGameData.ModelScaleRow` (a row's
    gear and body, a model's size), `End.Passable`'s `interceptForward`, a bot's status list sent again once the
    client has it (`SimPartyNpc`), a reason of its own for each who leaves the arena (`EnforceArenaBoundary`), and
    `SimParty`'s `Living`, `FirstLiving`, `IsHuman`, `FirstHuman`, `IsBotDriven` by seat and `ActedElsewhere`, a
    peer's own press, which `MultiplayerManager.Acted.cs` feeds;
  - for strats: `AiMove.BySeat` and `Stack`, `LastSpots.Put` and `PhaseMoves.PutEveryoneOnTheirStartSpots` (a later
    start's spots; TOP P2, Run: Dynamis and UCoB P5 too), `Warps.OnceThere`, `PhaseClock`'s `endsAt` and `Every`, and
    `TankPresses.Provoke` and `OnATankJob`, which TEA, TOP P6 and DMU P5 use;
  - for settings: `SettingsGrid`'s rows for a roll (`Combo`, `Radios`, `PlayerRadios`, `Either`, `Seat`, `Directions`;
    FRU's and DMU's windows use them), `Rng.NextValue`, and `IPhase.DefaultWaymarks`, the preset a phase opens on,
    which `MainWindow` remembers apart from the zone's other phases';
  - in `PacketRules.DirectorCategories`, 0x8000001F, the minimap's row;
  - in the tests, `NegativeRun`'s `Because` and `ShouldFail(why)`, `TimelineRun`'s `Listener`, and the BNpcCustomize
    and NpcEquip sheets in `DataminingGameData`;
- the four-player duties (below): a zone's kind, room and seats on upstream's `IZone`, the party's seats
  (`Core/Game/Party/PartySeats.cs`) through upstream's roster, party, rolls and strat moves, `RectangleArena`,
  `Scenarios/BossRoom.cs`, the menu by kind and duty and the light Role pick in `MainWindow`, and the move between a
  dungeon's rooms in `RunController`; and their fights, so far Another Sil'dihn Subterrane's Silkie, Gladiator and
  Zeless Gah (below), in `Scenarios/Ass/`, Another Mount Rokkon's Shishio, Gorai and Moko
  (below), in `Scenarios/Amr/`, Another Aloalo Island's Ketuduke, Lala and Statice (below), in `Scenarios/Aai/`, Another
  Merchant's Tale's Darya, Lone Swordmaster and Pari (below), in `Scenarios/Amt/`, and The Final Verse at forty offerings
  (below), in `Scenarios/Tfv/`;
- the spoken lines (below): in upstream's `IInstanceContentDirector` and what stands behind it (`InstanceContentDirector.cs`,
  `InstanceContentDirectorHelper.cs`, `PacketDispatcherPointers.cs`, `MapController.BattleTalk`), a battle talk's
  `BattleTalkStyle` and `NpcYell`, whose print is `NpcYellHelper.cs`; and in multiplayer `BattleTalkPacket`'s style and
  `NpcYellPacket` (`GamePackets.cs`, `PacketRecorder.cs`, `PacketReplay.cs`, `PeerNatives.cs`);
- UCoB (below), in upstream's `UcobZone` and its `P5` phase: NoirMech's "Neurolinks + Dives" waymark preset ahead of
  upstream's Aether Markers, the seats every UCoB strat places by (`UcobSeats.cs`), P5's ids and actions added to
  upstream's `UcobConstants.cs` and `UcobActions.cs`, `Core/Game/Party/TankPresses.cs` (a tank's invulnerability and
  limit break 3, pressed for a seat as a player presses them), P1's fight-wide pieces (`UcobNeurolinks.cs`,
  `UcobTwisters.cs`, `UcobLiquidHell.cs`, `UcobHatches.cs`), P2's (`UcobElements.cs`, `UcobPuddles.cs`,
  `UcobQuotes.cs`) and five scenarios, `P1Twintania/` "Twintania", `P2Nael/` "Nael deus Darnus",
  `P3BahamutPrime/` "Bahamut Prime", `P4TwintaniaNael/` "Twintania and Nael" and `P5GoldenBahamut/` "Golden Bahamut",
  each with an `[LPDU] Light PF` strat, and `UcobZone.P1`, `UcobZone.P2`, `UcobZone.P3` and `UcobZone.P4`, each on its
  own weather (`UcobZone.TwintaniasWeather` and the rest, with `UcobZone.TurnTo` and the arena objects' beats each phase
  plays, UCoB below), and in upstream's `UcobConstants.cs` the helper's model the unseen casters take
  (`ModelCharaId.Unseen`) and the bosses' own timelines (`TimelineId`: Twintania's armour breaking, the dragons
  leaving, Bahamut Prime's arrival, rise and Golden Bahamut's show), played with the warps through
  `Core/Game/Warps.cs`, which waits for a spawn to land before it plays one. In upstream's `ScenarioCatalog.cs` they take the place of
  upstream's P5 Exaflares drill (their `using`s and entries, P1 first); the drill's State takes its boss cast's time and its strat a spot along the lanes to hold and the run's start on Golden Bahamut's clock (`runStartsAt`), all defaulting to upstream's,
  so its files and tests stay, off the menu; and in upstream's `README.md`, their lines under UCoB in place of the
  drill's;
- edits the merge of `bd24935` made in upstream's files (Merging): `ZoneControl.cs`'s unload safety stop,
  `ScenarioSession.cs`'s two chat lines name `Plugin.DisplayName`. Its two others are upstream's own
  since v0.5.2.0: `SpawnNpcPacket` carries the spawn's `AnimationState`, and `ProtocolTests`' peer types drop
  `peerDispelled` (`RelayWire.PeerMessageTypes` still lists it, harmlessly);
- Start from (below), every whole-phase scenario's first row: `Scenarios/StartFromSetting.cs` and
  `tests/AnoMech.Tests/Scenarios/StartFromTests.cs`; for the setup's row and the run bar's picker, each such scenario is an
  `IStartsFromAPart` and its settings window hands out a `StartFromPick` on its own row's labels (a line each);
- the signs of a raid's automarker (`Core/Game/Ai/Automarks.cs`, below), and
  the Automarkers setting (`Scenarios/Automarkers.cs`, On/Off, default On): a party-setup option rather than a
  roll, which the P3 Intermission, P3 Monitors and both P5 Delta strats read to place signs;
- the limit breaks' lock (below): `Core/UserActions/LimitBreakLock.cs`, a hold in upstream's `SimCharacter`
  (`HeldByLimitBreak`, `HoldForLimitBreak`) that `SimPartyNpc`, `SimPlayer`, `ScenarioSession` and multiplayer's
  `PacketRecorder` and `MultiplayerManager.Acted.cs` read, and the lock in what `LimitBreakHandler` and
  `ActionEffectHandler` send;
- the pull-log reports (below): three [Explicit] tests in `tests/AnoMech.Tests/Reports/`, one each for TOP, TEA and
  UCoB, that check their values, UNVERIFIED or settled, against the user's ACT logs, and the ACT log parser they read
  them with;
- Retry and Drill (below): `Core/Game/RollReplay.cs`, which upstream's `PracticeLoop` owns and reports every run to
  (it keeps a replayed roll off the streak and lets Drill make the restart); upstream's `RunController` is `partial`,
  with Retry in `RunController.Retry.cs` and a `checkSettings` flag on its `StartRefusal`; in upstream's `Plugin`,
  `/noirmech retry` and the Drill tick in `OnFrameworkUpdate`;
- the refusal to run while AnoMech is loaded (below): `AnoMechPresence.cs` and `AnoMechWatch.cs`; upstream's `Plugin`
  holds the presence (`Plugin.AnoMechPresence`) and the watch, which it starts and disposes with one line each; and a
  first check in `RunController.StartRefusal` and in `ZoneControl`'s `StartBlockedReason` and `HoldBlockedReason`;
- the refusal to run an install from anywhere but NoirMech's repository at its current address (below):
  `InstallSource.cs`; upstream's `Plugin` holds it (`Plugin.InstallSource`) and reads it as it loads, with one line
  each; and AnoMech's first check asks it too, after AnoMech, in the same line (`??`);
- the setup kept across game restarts and the Role pick Rotate (below): `SetupMemory.cs`,
  `Core/Game/Party/SeatRotation.cs`, `ScenarioSelection.RotateSeats`, and `RunController.Rotate.cs`, whose `PartyFor`
  upstream's `RunController.Start` takes its party from. In `MainWindow`: "Rotate" is `RoleLabels[1]`, which moves
  every seat's label up one (index 2 is MT; `RolePick` maps both ways), `ReconcileSetup` clears Rotate in a session, and
  `SelectScenario` and `Dispose` keep the setup;
- the menu's renames (Setup memory and Rotate): `Scenarios/ScenarioRenames.cs`, which `SetupMemory.Load` and
  `Configuration.Upgrade` ask, so a setup kept under an entry's old name, and the last pick, follow it to its new one;
- the interface (below), NoirMech's own from top to bottom since 2026-12-24: the kit in `Look/`, every file in `Windows/` but
  the debug windows, `Scenarios/SettingsGrid.cs` on the kit's rows and every `*SettingsWindow.cs` drawn through it;
  upstream's `ScenarioPanelWindow` and `PartyPanelWindow` are gone (`MainWindow.Sidebar.cs`, `PartyCard.cs`). A
  release that changes upstream's windows is ported by hand: keep NoirMech's file and carry the behaviour over. In
  `IGameData`, `ContentFinderConditionRow.Image` and `DutyImage`; in `Plugin`, `Fonts.Load` and `Dispose`; and in
  the csproj, the fonts as resources;
- the run bar (below), the compact run view of 2026-12-18: `MainWindow.Compact.cs` (with `CompactRunView` and
  `RunBarWindow`), upstream's `AutoCollapseWhileRunning` on by default, `Configuration.CompactRunViewSpot`, and
  `Configuration.NoirMechVersion` with its `Upgrade`, which `Plugin` runs as the config loads;
- the fight's BGM on by default (the user's ask, 2026-12-18): upstream's `SuppressBgm` defaults to off, and
  `Configuration.Upgrade` turned it off once for every config saved before `NoirMechVersion` 2, a saved On included;
- upstream's FRU P4 Crystallize Time settings window reads its "Your debuffs" pick back from the overrides every
  frame, as every other settings window does, so a kept setup, a replay or a host's settings show there (one line and
  a `using`);
- upstream's `Direction` (`Scenarios/ScenarioStates.cs`) names its constructor's parameter for its property
  (`radiansFromNorth`), so `System.Text.Json` reads one back: a row of it (UMAD's P2 Forsaken and P4 Kefka Says, TOP's
  Run: Dynamis) kept in a setup or sent to peers failed the whole scenario's settings as they were read;
- upstream's `ScenarioSettingsSync` leaves out only the rows it can't read, not the whole scenario's settings (Setup
  memory and Rotate);
- in upstream's `SimEventObject`, `FadeAway`, a fade that also takes the object off (What a hit shows before it lands);
- in upstream's `SimNpc`, a spawn is waited for 90 frames rather than 20 (Sent before a spawn lands, below); in its
  `SimWorld`, `LiftArenaBoundary` and `StopBotKnockbacksAt`, and a start offset on its change of track (TOP P5 Run: Dynamis
  and P3, below);
- in upstream's `SimEnemy`, a target or a `SetTargetable` given before the client has the enemy, or the target, goes out
  once it does (Sent before a spawn lands, below), and an enemy spawned without an `Appearance` or a model of the
  scenario's wears its own row's (An enemy's gear and body, below);
- an enemy spawned as a part of a boss, which the client then places on it (Cruise Chaser's Plasma Shield, TEA P2 below,
  and TFV's Devoured Eater): in upstream's `EnemySpawnConfig`, `PartOf` and `PartSlot`, which `BattleCharas.WritePart`
  puts in the spawn packet and `SpawnNpcPacket` carries to peers; and in upstream's `BattleCharas`, the line that wiped a
  captured packet's owner gone, since it would wipe the boss's id;
- `Core/Game/FightSoFar.cs` and each family's `<Family>FightSoFar.cs` (The fight so far, below), what a later phase's start
  shows of the phases before it;
- test support for runs back to back: `FakeFramework` models `RunOnTick` on a clock `FakeGame.Frame` moves,
  `TimelineScenario` takes settings overrides and conflicts, and `tests/AnoMech.Tests/Support/PracticeRun.cs`;
- `tools/upstream-check.ps1`, a preview of merging an AnoMech ref (below);
- tests for all of these;
- the test gate (below): `tools/test.ps1`, `tools/cloud-gate.sh` (the gate in a cloud container), `StratLintTests`,
  and a `PauseSeeds` run parameter in upstream's `test.runsettings` for `GamePauseTests`' sweep;
- in upstream's test support, what every run spends its time on: `FakeCharacter` counts its timeline slots' time
  several at once, `DataminingGameData` builds a status row once, and `SimTimeline` sizes a row's dictionary for its
  columns;
- comment-only edits in six upstream files that dropped mentions of another plugin (expect comment conflicts when
  merging upstream releases).

Keep upstream files as close to upstream as possible so release merges stay easy.

## Rename
`AssemblyName` is `NoirMech`, which gives `NoirMech.dll`, the `NoirMech.json` manifest (InternalName `NoirMech`)
and a Dalamud config separate from AnoMech's. `Plugin.DisplayName` holds the user-facing name; commands are
`/noirmech` and `/noir`. These deliberately keep the AnoMech name:
- `RootNamespace`, every namespace, the solution, project and folder names (`publish.ps1` builds
  `AnoMech\AnoMech.csproj`), and both `InternalsVisibleTo` entries;
- the relay protocol (`X-AnoMech-*` headers, `RelayWire.Version`, capability names, `anomech-probe://`,
  `ANOMECH_RELAY_*`), so NoirMech players can use AnoMech relays, and upstream's relay pieces:
  `MultiplayerUi.RelayReadmeUrl` (its relay host's README) and `DefaultRelay` (upstream's public server, which the
  user kept as NoirMech's default; a saved custom relay must be picked again under "Custom server");
- log file names and the `# AnoMech build=` header the log rotation parses, the other log headers (the event log's,
  the damage debug dump's), the `[AnoMechWatch]` log tag, the damage debug texture's name, ImGui `###AnoMech*` and
  `##AnoMech*` ids (`##AnoMechFailureBanner` among them), and the `.github/workflows/*` (upstream's: `pr-build.yml`
  runs, harmlessly, on every push to the plugin repo; the release workflows can't run there).

`PluginDisplayNameTests` reads every string literal in `AnoMech/` and fails on one that names AnoMech outside these
kinds (`AnoMechPresence.cs`, about AnoMech itself, aside), so a merge that brings new text naming AnoMech fails until
it is renamed or kept on purpose.

NoirMech must not run alongside AnoMech: they install the same hooks and share ImGui window ids. While AnoMech is
loaded NoirMech still loads and hooks, but refuses every zone-in and start and leaves a stay already up (see AnoMech
alongside).

## Repos, branches, releases
- Upstream is `anomek/AnoMech`. Merge only its **release tags** into `noirmech-stable`; its `master` holds
  unreleased work. Take upstream's side of engine conflicts and re-port NoirMech's changes on top (see the
  `Merge AnoMech v0.5.0.0` commit). One recorded exception: at the user's request (2026-11-26), `master` at
  `bd24935`, 74 commits past v0.5.1.0, was merged ahead of a release to ship upstream's TEA Wormhole in 0.5.1.15
  (`Merge AnoMech master at bd24935 ahead of its release`). Its release, v0.5.2.0 (`edfe74f`, 11 commits past
  bd24935), then merged as usual (`Merge AnoMech v0.5.2.0`), as did v0.5.3.0 (`75bbf5e`, 22 commits on;
  `Merge AnoMech v0.5.3.0`), so NoirMech stands on a release tag.
- `noirmech-stable` lives on `NoirYamato/DalamudPlugins` as its own branch. The private fork
  `NoirYamato/AnoMech` holds `master` and old PR branches only; never push `noirmech-stable` there.
- Both are public through the plugin repo, so commits use the GitHub noreply address
  `65841618+NoirYamato@users.noreply.github.com` (set as `user.email` in both checkouts).
- Releases come from a sibling checkout of `NoirYamato/DalamudPlugins` (`main`) with its `publish.ps1`. It
  expects this repo at `..\Anomech` on `noirmech-stable` with a clean tree, builds Release with
  `-p:Version=<csproj major.minor.build>.<n>` (`n` = previous revision + 1, reset to 1 when the base changes),
  copies the zip, manifest and a `git archive` source zip into `plugins/NoirMech/`, then commits and pushes
  `main`. It never pushes `noirmech-stable`: push source commits separately, and first, since it publishes only
  a commit in `plugins/noirmech-stable` as last fetched (`-Fetch` fetches it). Don't bump `<Version>` by hand;
  it tracks the upstream base.
- `publish.ps1` also refuses without `-Changelog`, without `TestResults\green-stamp.txt` saying
  `green <HEAD> full` (below; since the PC runs no gate, it is the cloud gate's stamp, copied there), and unless its
  identity scan comes back clean. The scan reads the built plugin zip
  and the source zip, entry names, DLL strings and each DLL's embedded PDB included, as ASCII, UTF-8 and UTF-16,
  for the terms in `%APPDATA%\NoirMech\identity-terms.txt` in any case (a missing or empty file refuses too), and
  must find its controls, so a scan that reads nothing can't pass: NAudio's own build path, UTF-16 strings and
  `/_/` paths in `NoirMech.dll`, a NoirMech file name and `/_/` in its PDB, and NoirMech source. The terms live
  outside both repos; never write them into either. `-DryRun` runs every gate, the build and the scan, and stops
  before copying anything. It also refuses unless its own checkout is on `main` with nothing uncommitted or
  untracked, and its commit takes only `plugins/NoirMech` and `repo.json`.
- `publish.ps1` is gentle the way `tools\test.ps1` is (below): before it starts any process it drops itself to
  Idle priority on its `-Affinity` CPUs (`0xF0`), and its build skips the build servers, so all of it runs there.
  Run it plainly: `cmd /c start /wait` hands back `start`'s exit code, 0, so a refusal there reads as a pass.

## Merging AnoMech's next release
`powershell -ExecutionPolicy Bypass -File tools\upstream-check.ps1 [-Ref <tag>] [-Base <commit>]` (default
`upstream/master`) previews a merge without making one: the files that would conflict, and NoirMech's own lines
(changed or added since the AnoMech commit last merged) that use a declaration the ref deletes. Its base defaults to
the merge base of HEAD and the ref, v0.5.3.0 (`75bbf5e`) for any ref that contains it, which is also the newest tag
HEAD contains (`-Base v0.5.3.0` says so outright). It greps, so also build and test a trial merge in a throwaway
detached worktree.
- Conflicts come wherever upstream edits, after v0.5.3.0, the NoirMech lines in its files (the list above). The
  v0.5.3.0 merge settled its twenty so, the record for the next:
  - `Configuration.cs`, `EnemyActionEffect.cs`, `ScenarioSession.cs`, `SimStatus.cs`, `MainWindow.cs` and
    `FakeCharacter.cs`: both sides. NoirMech's `PushFromTarget` and `PushAwayFromLine` beside upstream's `Gaze` with an
    `onFail`; upstream's "(Solo)" condition and `FailureSettled` with `Plugin.DisplayName`; NoirMech's `ShowsTimer`
    beside upstream's `replaces` and `listed`; Drill's row after upstream's auto-restart tooltip; NoirMech's per-slot
    timers on upstream's `StatusSlots`;
  - `PracticeLoop.cs`: NoirMech's streak rule and Drill, with upstream's new `RunFailed` heard by `OnRunFailed`, which
    leaves the restart to Drill while Drill is on;
  - `ScenarioCatalog.cs`: NoirMech's list, with upstream's four new DSR drills after its P3 (since folded into its own
    phases);
  - `TopP2PartySynergyScenario.cs`: upstream's `Run_*(solo)` calls and its own solo Spotlight skip, NoirMech's `??=`
    spawns; `TopP5OmegaScenario.cs`: upstream's spawn when Omega isn't already up, NoirMech's fields and Dynamis pin;
    `TopP5SigmaScenario.cs`, `UmadP3LimitCutScenario.cs` and `DsrP3NidhoggScenario.cs`: NoirMech's, the last without
    `PlacePlayersInCenter` (upstream now spawns the player at `DutyInitData.PlayerSpawn`);
  - `TopActions.cs`: the lasers' `atImpact`; `UwuActions.cs`: Inferno Howl on NoirMech's lock with upstream's Searing
    Wind, Geocrush on `JumpLethalWithin`, the woken Landslide sparing the gaoled; `UmadActions.cs`: both sides;
  - `UmadP3BlackHoleScenario.cs` and `UmadP4KefkaSaysScenario.cs`: NoirMech's clocks with upstream's new actions
    (`KefkaRest`, `KefkaUnrest`, `ManaCharge`); `UmadP3BlackHoleScenarioObjects.cs` and
    `UmadP1TeleTrouncingScenarioTests.cs`: upstream's.
- The v0.5.2.0 merge settled its five so:
  - `Game.cs`: v0.5.2.0's `EnterAndStart`, which draws no seed before a zone-in now that the party's ring is no longer
    jittered, so `RunStarted` hands on the params as asked by itself and NoirMech's `asked` went; NoirMech's pause,
    holds and fall check (`!UserPaused`) stay;
  - `GamePackets.cs` and `PacketReplay.cs`: v0.5.2.0's, whose `SpawnNpcPacket` carries the spawn's `AnimationState`
    itself, as NoirMech's did (`PacketRecorder.cs` merged clean on the same line);
  - `ScenarioCatalog.cs`: upstream's DSR P3 Nidhogg after TOP, where upstream puts it, with TEA still last and
    without upstream's I1 Limit Cut;
  - `TeaZone.cs`: upstream's zone on its `CircleArena`, with NoirMech's P1 and P2 phases, EU preset first and rim
    reason.
- The bd24935 merge settled its twelve so:
  - `Game.cs`: upstream's `TickZoneLoad` first, then NoirMech's fall check (`!UserPaused`);
  - `ScenarioSession.cs` and `SimWorld.cs`: both sides, the pause's members and halt methods beside upstream's
    `Issues`, `Ended` and `SimEvents`;
  - `LocalPlayerInputHooks.cs`: the `ActionsBlocked` return first, ahead of upstream's `GetAdjustedActionId` line;
  - `MainWindow.cs`: upstream's run controls, title (`Title(failed)`, set every frame) and status (`RunStatus`), with
    NoirMech's Pause beside the solo Stop, Retry after the start buttons, `PausedTitle` over upstream's title and a
    Paused status; upstream's Failed covers NoirMech's Frozen;
  - `TopP2PartySynergyScenario.cs`: upstream's side of both hunks, with the solo skip in its `Run_Spotlight`.
    Resolve the conflicts, not the file: `AiStrats` (LPDU first) merges clean, and upstream's whole file would put
    its NA strat back at index 0;
  - `TopP5DeltaAi.cs`: upstream's `virtual` `Name` and NoirMech's `Group => "NA"`; `TopP5DeltaScenario.cs`: LPDU,
    Standard, Tuufless;
  - `ScenarioCatalog.cs`: TEA last, without upstream's I1 Limit Cut; `TeaZone.cs`, which both sides added:
    upstream's file with NoirMech's P1 phase (and P2's beside it), EU preset first and rim reason;
  - `README.md`: NoirMech's blocks with upstream's credits; `ScenarioRun.cs`: NoirMech's catalog-less construction,
    `RunUntilStopped` and `probe.Stopped` beside upstream's four-argument `PartyMemberKilled`, `MechanicFailed`,
    `HelperPoolExhausted` and `CompletedFailed`.
- What v0.5.3.0's engine changed under scenarios that still compiled or needed only a rename, each found by a failing
  test and worth looking for in any code written before it:
  - `DamageDelay` is `ImpactDelay`, `delayToEffectResult` is `atImpact` (in effect at once, its full time from when it
    shows) and `AddStatusParam` is `AddStatus` with a `statusParam`. A status holds its param apart from its stacks: a
    status that doesn't stack reads `Stacks` 1 and keeps the rest (Heavy's 40) in `StatusParam`, and a `statusParam` on
    one that stacks adds that many;
  - `FindStatus` and `HasStatus` find a status only by its own source (none unless given), and a status takes the place of
    one in its `ExclusionGroup`;
  - a cast with neither target nor place goes at its caster, and a single-target one then hits it: name whoever a pulse
    comes from as its `originator` (UWU's Searing Wind and FRU P3's Shadoweye killed their own holder);
  - an action hits the NPCs that can be hit (FRU P4's Fragment of Fate, the Granite Gaols), so each one the Fragment
    outlives is in `FragmentSurvives`;
  - an ActionEffect names everyone its area caught, unhurt ones too, so a test reads harm off the damage shown and not
    off the list; whom an `AreaSpec.AdjustTargets` drops (a stack's own holder) is in neither it nor `ActionResolved.Hits`,
    so a count of those hit no longer counts them (Double-Trouble Trap's lost check);
  - adding a status its holder already carries announces it again, so a part that takes up the bosses of the part before
    leaves their forms alone (Party Synergy's Omegas);
  - a helper's name and a line's speaker follow the caster's form (`SimEnemy.FormName`), so another speaker is named
    outright through `world.Map.BattleTalk`;
  - every cast raises `ActionResolved`, one without effects too.
- What merged clean but needed NoirMech's hand, each in its section. In v0.5.3.0: FRU P2's chains, which link from where
  the players stand as upstream's Light Rampant now does, and its line-up; UWU's Searing Wind and Thermal High, now
  upstream's own actions' (`InfernoHowlUnwoken` for the 18 s before he is woken); Omega's changes of form in Sigma, now
  its own actions', and the pull-log reports' lines for them; and DMU P3's Kefka, who takes his resting pose from
  upstream's `KefkaRest`. In v0.5.2.0: the lint's `Known`, for the finding
  both of upstream's DSR P3 Nidhogg strats had, and its read of `AiManager.RunSpeed`, which v0.5.2.0 makes public;
  `PracticeLoopTests`' note on a Start from the inn, which draws no seed now; and README's list, which gains DSR P3
  Nidhogg after TOP. Checked and left as merged: Retry and Drill on upstream's `EnterAndStart` (Auto-restart rolls
  fresh, Retry and Drill replay the roll played, a seed the player asked for repeats); upstream's Provoke
  (`ProvokeEffect`, resolved with "Resolve your own actions" off too) turns only an enemy a scenario made provokable
  (`SimEnemy.SetProvokable`), which no TEA boss or doll is, so TEA hears each Provoke through `TeaPresses` alone,
  taking hold 0.67 s after the press in P1 and 0.38 s in P2; the boundary's `IArenaShape`, which TOP's and TEA's zones
  set as circles of their radius, as before, TEA's with its rim reason; upstream's own move of Wave Cannon 2's second
  set to 21.00 s, beside NoirMech's lasers' edit, which the P6 Gauntlet still needs (TOP P6); no new string naming
  AnoMech; and the csproj's Version, upstream's 0.5.2.0. In bd24935: `TimelineRun.cs` (upstream's four-argument
  `PartyMemberKilled`, and a run fails on `HelperPoolExhausted` and `MechanicFailed`), the P6 Gauntlet's limit breaks
  on upstream's `JobActions` and its helpers on TOP's zone pool, the lasers' vulnerability, Drill on a run that ends
  failed without a freeze, Retry ending the speed buffs, the TEA report's barrier and map-effect findings, the lint's
  `Known`, a Throttle the engine's Esuna takes off, and the multiplayer spawn's animation state, upstream's own since
  v0.5.2.0.
- Still optional: P3 and P4 spawn their own 9020 helpers beside TOP's zone pool (Intermission 10, Hello World 12,
  Monitors 14, Blue Screen 19) and play the same with it; casting through `omega.CastFromHelper(action, target,
  at: ...)` would drop them (Hello World would then keep its towers' placements itself, which its resolve reads off
  the tower helpers). TEA P1's own `SpawnedHelperPool`s (Living Liquid 17, Limit Cut 3) stand beside the zone's 17:
  `TeaP1LivingLiquid.CastFromHelper` can become `Liquid?.CastFromHelper(...)` and the Hawk Blasters Cruise Chaser's,
  which leaves `SpawnedHelperPool` no user. P2 and P4 cast from the zone's pool.
- TEA P2 edits two upstream files, `TeaZone.cs` (its `P2` phase, between `P1` and `I1`) and `ScenarioCatalog.cs` (a
  `using` and its entry after Living Liquid), and reads upstream's TEA declarations: `TeaConstants`' ids of both bosses and
  the Steam Chakrams and of the casts upstream's Wormhole plays too (J Kick, Link-up, Eye of the Chakram, Missile
  Command, Enumeration, Super Jump and the ray, with their hits), its P2 weather and BGM, the arena's radius and the
  compass, and `TeaActions`' J Kick, Enumeration and the hits of Super Jump and the ray. A release that changes one
  changes P2 with it: `upstream-check.ps1` names a P2 line that uses one the ref deletes, and a retimed hit or a moved
  id is found only by P2's tests on the trial merge. An upstream P2 of its own would take the same `P2` phase name.
- TEA P4 edits the same two upstream files, `TeaZone.cs` (its `P4` phase, after `P3`) and `ScenarioCatalog.cs` (a
  `using` and its entry after Wormhole), and reads upstream's `Level`, `StatusId.EnigmaCodex`, `ArenaEObjId` and
  `Geometry.OnCompass`; its start (`TheArenaAsP4Begins`) writes the arena's slots itself, beside the `ArenaStates` every
  TEA run sets, and starts the eight arena objects upstream's zone spawns (no director update: upstream's P3 sends
  0x40000007, the duty's own timer line, which no pull sends as P4 begins). A
  release that changes one, or brings an upstream P4 (which would take the same `P4` phase name), changes P4 with it,
  found as P2's are. `TeaZoneTests` holds both edits: the P4 phase's floor after the thaw on the arena's resets, its
  weather, BGM and clocks and no director update (`P4SetsTheFloorAfterTheThawOnTheArenasResets`), its rim reason (the `P4` case of
  `GoingPastTheRimKillsWithItsReasonInEveryPhase`) and the menu's order
  (`...ThenAlexanderPrimeThenPerfectAlexanderAndNoStandaloneLimitCutOrWormhole`).
- TEA P3 Alexander Prime edits one upstream file, `ScenarioCatalog.cs` (a `using` and its entry after BJCC, upstream's
  Wormhole's `using` and entry dropped), plays in
  upstream's `TeaZone.P3` phase as Wormhole does, and reads upstream's TEA declarations: `TeaConstants`' ids of the
  three bosses (base, name and layout), `Level`, `Bgm.P3`, `Weather.BeyondTime`, `StatusId.EnigmaCodex`,
  `Geometry.OnCompass` and `EObjId.DirectorEventId`, and, in `TeaP3Wormhole.cs`, which takes `TeaConstants` whole, the
  Wormhole casts' ids; `TeaActions`' Wormhole rows (the chakrams, the Repentances, Sacrament, Super Jump and the ray,
  Incinerating Heat, Enumeration, Confession, the P3 Super Blassty Charge); and upstream's `LimitCut`. Its Wormhole part
  is upstream's Wormhole scenario's timeline and rules on the run's own bosses, so a release that retimes upstream's
  Wormhole or changes those rows changes the part with it: `TeaP3AlexanderPrimeWormholeTests`, which play upstream's
  `TeaP3WormholeScenarioTests`' cases on the part at the same times, find it on the trial merge.
- DSR edits upstream's whole `Scenarios/Dsr/`, so a release that touches its P3 or one of its four drills conflicts,
  or merges clean into a phase that plays the drill: `DsrP3NidhoggScenarioTests`, the drills' own test classes and the
  timeline tests of P5, P6 and P7 find a retimed hit or a changed rule on the trial merge. P5 plays
  `P5WrathOfTheHeavens/` and `P5DeathOfTheHeavens/`, P6 `P6WrothFlames/` and P7 `P7ExaflaresEdge/`. An upstream P1, P2
  or P4 of its own would take the same phase names in `DsrZone.cs`. `DsrZoneTests` holds each phase's map,
  `ScenarioCatalogTests.TheMenuListsDragonsongsRepriseInTheFightsOrder` the menu.
- `LinkInterruptionTests`: upstream's `d1554f5` marks the whole fixture `[Ignore("Too slow")]`. NoirMech keeps the
  skip, so no gate runs the dropped-link coverage of every multiplayer message, NoirMech's P5 Delta replay fields
  and the Wormhole strats' included; `[Explicit("Too slow")]` and a bucket of its own would bring it back.

## Build and test
- .NET 10 SDK. `dotnet build` from the repo root gives `AnoMech/bin/x64/Debug/NoirMech.dll`; load it through
  Dalamud's Dev Plugin Locations with any installed NoirMech or AnoMech disabled.
- `dotnet test` runs both test projects. For a soak, pass
  `-- 'TestRunParameters.Parameter(name="SunnySeeds", value="2000")'` from Git Bash (PowerShell 5.1 strips the
  inner quotes) and filter with `Name~Synergy` (NUnit filters can't contain spaces). The soak runs under the
  catalog name, so a two-word scenario needs each word: `Name~Blue&Name~Screen`, not `Name~BlueScreen`, which
  only matches the scenario's own test classes.
- `tools\test.ps1` is the gate (`powershell -ExecutionPolicy Bypass -File tools\test.ps1`; `-Plan` prints its
  shards and their filters and runs nothing). It builds once, then runs AnoMech.Tests as `-Shards` parallel
  `dotnet test --no-build` processes and AnoMech.Relay.Tests as one more, prints each process's counts and time
  and one summary, and exits non-zero on any failure.
  - A run is green only when no test failed or ran twice, every process exited 0 with a readable trx, and
    AnoMech.Tests ran tests; in a full or quick run, where every process holds tests, each must have run some.
    The NUnit adapter only logs it when it can't load the test assembly (a dependency missing, say), and every
    shard then exits 0 with a trx of no tests, so a count over all processes isn't enough: the relay's tests alone
    would pass it.
  - The build is optimized (`-p:Optimize=true`, the user's ask, 2026-12-25), which plays the tests about 2.2 times as
    fast. It is still a Debug build, so `DEBUG` code is compiled and tested, and what ships is optimized too
    (`publish.ps1` builds Release). An incremental build doesn't notice `Optimize` change and would leave the old
    assemblies in place, so it passes `--no-incremental` and builds from scratch each time, about a minute in the
    cloud. A `NoirMech.dll` of about 8.5 MB is optimized, one of 9 MB isn't. A plain `dotnet test` is still
    unoptimized: pass `-p:Optimize=true` to a build of a clean checkout for a soak.
  - Gentle by default: before it starts any process, git included, it drops itself to Idle priority on the
    `-Affinity` CPUs (`0xF0`, 4 of the 16), so the build, every test process and the test hosts those start are
    born there, and `-Shards` defaults to one per CPU in the mask (4); it restores its own priority on its way
    out. The build passes `--disable-build-servers`: Roslyn starts its shared compiler server at normal priority
    whatever its parent runs at. `-Affinity 0xFF00` (8 CPUs, so 8 shards) is faster when nobody needs the PC.
  - The shards are dealt from `$Buckets` by each bucket's time, heaviest onto the lightest shard. A shard takes what
    its buckets match that no earlier shard took and the shard holding the rest takes everything else, so every test
    runs once, a new one included. When the shards' times drift apart, refresh the bucket times or split a bucket, and
    give a new fight's tests buckets of their own, or they pile into the rest's shard (UCoB's and UWU's ran it about
    17 minutes past the others at 0.5.2.17); keep `[Explicit]` tests out of every bucket, since a filter that selects
    one can run it.
  - The catalog's sunny days are split by family: `catalog-top`, `catalog-dmu`, `catalog-fru`, `catalog-tea`,
    `catalog-uwu`, `catalog-ucob`, `catalog-dsr`, `catalog-ass`, `catalog-amr`, `catalog-aai`, `catalog-amt` and
    `catalog-tfv`. `catalog-other` is for a family without one, none now, so its 0 s leaves it to the rest. TOP's and TEA's phases have a bucket or more for
    each human suite, the Wormhole's included
    (`tea-p3-wormhole-human`), and most have one for their other classes. UWU's tests have `uwu-p4-human` (Ultima's
    human suite), `uwu-human` (the other primals') and `uwu` (every other `Uwu*` class), UCoB's `ucob`, FRU's `fru`
    (upstream's drills' and NoirMech's phases') and DMU's `dmu` (every `Umad*` class). DSR's have `dsr-p1-human` to
    `dsr-p7-human` and `dsr-rewind-human`, a phase's human suite each, and `dsr`, every other `Dsr*` class. ASS's have one for
    each boss's human suite (`ass-silkie-human` and the like) and `ass`, every other `Ass*` class; AMR's, AAI's, AMT's
    and TFV's go the same way.
    The tests that play every fight's scenarios aren't split by fight: `pause`, `peer-parity`, `debug-bot-replay`, and in the
    rest `StratLintTests`, `StartFromTests`, `ShownEnemiesTests`, `FallingBehindTests` and `ResultMarkTests`.
    Upstream's ignored `LinkInterruptionTests` (Merging) fall to the rest too, skipped.
  - A bucket that carries a phase stays out of any other phase's run (what that run wants of it, as a DSR phase does
    of `dsr`, goes to the rest's shard). TOP's carry `P1` to `P6`, every `tea-p*` one `TeaP1` to `TeaP4`, DSR's human
    suites `DsrP1` to `DsrP7` and `DsrRewind` and `dsr` `Dsr`, and UWU's, UCoB's, FRU's and DMU's `Uwu`, `Ucob`, `Fru`
    and `Dmu`, their sunny days' buckets included (`catalog-top`, `catalog-tea` and `catalog-dsr` carry none).
  - Every bucket's time, and the rest's quick time (its part outside the human suites), is the sum of its tests'
    durations with every shard busy in the PC's full gate at 3e601160 (0.5.2.17,
    `TestResults\gate\20261216-014019-full`), so `-Plan`'s seconds are the PC gate's. A test that ran after the other
    shards had finished ran about 1.5 times as fast there (likely as the mask's 4 CPUs are two cores' hyperthreads, so
    a shard left alone has a core to itself): those (about 17 minutes of the rest's shard, UCoB's and UWU's tests
    among them) count at their time in a cloud gate's busy stretch at b86ddacd, times 1.14, the PC's time over the
    cloud's for the tests both ran busy. To refresh them, add up each bucket's `UnitTestResult` durations over a green
    full gate's `shard*.trx`, counting a test that ran after the first shard finished as above. Estimates, to refresh
    from a cloud gate's times scaled as above:
    - `fru`'s 250 s, from its 187 s in a cloud process of its own, and `dmu`'s and `catalog-dmu`'s, from theirs beside
      it; the rest's lost upstream's FRU tests' 20 s and the DMU drills' 28 s and gained `ShownEnemiesTests`' 80 s;
    - DSR's, from a cloud process each at 9816541c, times 0.64: the PC's time over that container's for
      `tea-p3-human`, `tea-p2-whole-human` and `p4-human`, run between them, whose test files haven't changed since
      the PC's gate. DSR's cases of the tests above, timed the same way, gave `pause` 12 s and the rest 25, less the
      about 10 s of upstream's own DSR P3 tests; `peer-parity` and `debug-bot-replay` hold P3's alone, which the PC's
      gate had.
  - `-Preset full` (the default) runs everything at the run settings' seeds: the tests' own times sum to about 190
    minutes on the PC with every shard busy, which the buckets deal into its 4 default shards of about 48 minutes
    each, the PC's CPU load staying under a quarter. `-Preset quick` drops the `*HumanTests` suites and runs 4
    sunny-day seeds and 1 pause seed (the plan gives 4 shards about 9 minutes each).
  - `-Phase P3` runs one TOP phase's `TopP3*` classes and the catalog-wide tests' cases for its scenarios, `-Phase
    TeaP3` TEA P3's `TeaP3*` classes, Wormhole's and Alexander Prime's, and the catalog-wide cases for Alexander
    Prime, `-Phase TeaP4` TEA P4's `TeaP4*` classes and the catalog-wide cases for "Perfect Alexander", and `-Phase
    DsrP1` to `DsrP7` and `DsrRewind` a DSR phase's `DsrP1*` to `DsrP7*` or `DsrRewind*` classes and the catalog-wide
    cases for its entry (about 3 minutes each with `-Shards 2`, DSR P2's and P5's about 5; a family's shared pieces'
    tests, `TeaPlaintsTests` or `DsrZoneTests`, are in none of them). `-Preset quick` goes with any of them, and
    `-SunnySeeds 2000` makes any of them a soak.
- A green full run of a clean tree writes `green <HEAD> full` to `TestResults\green-stamp.txt` (gitignored), which
  `publish.ps1` requires. A full run deletes it first, and one with uncommitted changes, `-NoBuild` or
  `-SunnySeeds`, or one HEAD moved under, writes none.
- The release gate runs in the cloud, never on the development PC, which hard-froze under full gates (the user's
  ask, 2026-12-18). `tools/cloud-gate.sh`, run from the root of a clean checkout of the commit in a Linux cloud
  container, installs what the container lacks (the .NET 10 SDK from Ubuntu's apt, pwsh 7.6.0 as a .NET tool, since
  7.7's package doesn't run, and Dalamud's dev files as `DALAMUD_HOME`) and runs `pwsh tools/test.ps1` on every CPU,
  passing on any arguments (`--setup` only installs). Its green full run writes the stamp in the cloud checkout; to
  publish, that file goes unchanged into the PC checkout's `TestResults` folder, where `publish.ps1` reads it. The
  stamp names the commit, so it gates only a `noirmech-stable` whose head is that commit (a fast-forward onto it
  keeps it). A cloud session reaps a background process when its turn ends: start the gate in the background and
  wait for it in the same turn. GitHub's proxy for cloud sessions refuses commit statuses, so the stamp can't travel
  as one.
- `test.runsettings` sets the seeds: `SunnySeeds` (40) for each catalog strat's sunny day and `PauseSeeds` (5) for
  `GamePauseTests`' sweep of every catalog strat with pauses; override either as above.
- `$LeftOut` lists upstream tests every gate leaves out for a fault of upstream's own; it is empty now. It held
  upstream's FRU P3 Ultimate Relativity [NA] sunny day and pause sweep until NoirMech's FRU phases took that drill off
  the menu: since upstream's `18a58e5e` (in bd24935) moved a 10 s DPS's eruption rewind toward its hourglass, the first
  laser the long DPS baits there can catch that DPS on the bots' jitter, and with its Dark Fire's Fire Resistance Down
  it dies to Sinbound Meltdown at 28.62 (2 sunny-day seeds of 3000). Ten of upstream's
  `FruP3UltimateRelativityScenarioTests` cases draw fresh seeds and play the strat unchanged up to that laser, so a
  full gate still fails on one of them about 1 run in 270 (`ThirdStackHoldsWithTheIceDpsInIt` on seed 2140715920 at
  the v0.5.2.0 merge, which fails on upstream's own code too). They stay in as that scenario's rule tests: a gate that
  fails on one with that death is run again. NoirMech doesn't fix upstream's FRU strats; its own FRU phases play
  LPDU's.
- A failure met in a gate while TEA P4 was built, not looked into or left out:
  `TeaP2BjccVerdictLpduAiTests.StandsOnItsSpotsAsEachCueIsRead` on a fresh seed.
- `StratLintTests` runs every catalog strat on 3 fixed seeds (`LintSeeds`) and reads `AiManager`'s move lines in
  each trace. A `Move` with an `arrivalTime` measures its bots' departures from where they stand as it fires, and
  the deferred `MoveTo` can't be cancelled, so the lint fails when a bot's deferred departure lands at or after
  that bot's next move, or when a deferred move is planned while its bot still walks from the one before (the 10s
  Party Synergy flex), naming both sites. `Known` holds the findings let stand, none now: upstream's DSR P3 Nidhogg
  strats left it once their walks were LPDU's, and its FRU entries (upstream's P3 Apocalypse [NA] and P2 Light Rampant
  [JP · Mana]) once NoirMech's own FRU phases took those drills off the menu, since the lint reads only catalog
  strats. An entry fails the test once it's no longer found.
- `TimelineRun` fails a run on `HelperPoolExhausted` and on a mechanic upstream's `SimWorld.Fail` failed (its
  `MechanicFailures`), as `ScenarioRun` does, so a timeline test on a zone's pool can't drop a cast unseen and one on
  a piece that fails a mechanic without a death can't pass (`TimelineRunTests`).

- Heavy runs (a 2000-seed soak, the P3 Hello World human tests) take 5-15 minutes each. Several test processes
  at normal priority on every CPU have frozen the development PC: run them in the cloud, through
  `tools/cloud-gate.sh` or `pwsh tools/test.ps1` there, and on the PC never more than one `dotnet test` at a time at
  Idle priority on a few CPUs (the pull-log reports, which read the user's logs there).

## Pull-log report
`tests/AnoMech.Tests/Reports/TopPullLogs/TopPullLogReport.cs` (`TopUnverifiedValues`, [Explicit]) reads every
ACT network log in the folders the `PullLogs` parameter names, separated by `;` (`PullLogFolders`: ACT's
`Network_<version>_<day>.log` and its archive's `Archive-<stamp>-Network_...` copies, each day once, oldest first; ACT's
folder is `%APPDATA%\Advanced Combat Tracker\FFXIVLogs` and its archive the `fflogsarchive` folder in it),
splits out the TOP pulls and checks NoirMech's TOP values against them, UNVERIFIED or settled. Without the parameter
it is skipped. From Git Bash, after a build:
`dotnet test tests/AnoMech.Tests --no-build --filter Name=TopUnverifiedValues -- 'TestRunParameters.Parameter(name="PullLogs", value="<folder>")'`.
It takes seconds and writes `pull-logs/top-unverified.txt` in the test run's output folder (`bin/`, ignored by git).
It reads the logs where they are, the one ACT is still writing included, so ACT can stay open; never copy the logs
anywhere, since they hold other players' names.
- Each value prints its constant (file:line, found by the line's text), the sim's value, the measured values with
  their count and spread, and a verdict: matches, differs, inconclusive or not in these logs. Constants and event
  times (from the scenario's `world.Events.Add` lines) are read from the code of the checkout the tests were built
  in, so the report follows their edits; a rule or layout the measure class describes in words has to be updated
  with the sim. The report changes no sim value.
- `TopPullLogReportTests` fails, naming the finding, when an edit drops the text a finding looks for. A finding on a
  constant looks for its declaration and one on an event time for its `world.Events.Add` line, so dropping an
  UNVERIFIED mark beside them fails nothing; the finding on the void zone's spawn arguments looks for their
  UNVERIFIED note instead. A finding on a rule described in words looks for the rule's UNVERIFIED note while it has
  one and for the code line that plays it once settled, so settling the rule fails there and changing a settled one
  usually does. The findings on the Sniper Cannon and two-beam kills look for their death reasons and the one on the
  line stacks' aim for its comment, so a change to those rules can pass with their wording stale.
- `Reports/ActLogs/` is the parser: pulls split as upstream's `tools/parser.py` splits them (the game's combat flag
  on 260 lines, else the duty director's codes), and the line types the report reads as typed events. It blanks
  every name field as it reads a line and the report names players by job; never copy log lines into the repo.
  A combat segment where no enemy cast or used an ability (the plugin's own runs make them) is listed and left out.
- Deaths: a player is dead from its first 0-HP line (37/38/39); the death line (25) comes about 2 s later. A hit
  killed when its effect result (the 37 line with its sequence) left the target at 0 HP, or, with none logged, when
  the target died within 3 s. A hit on a player under an invulnerability (Hallowed Ground, Holmgang, Living Dead,
  Walking Dead, Superbolide, Undead Rebirth) is listed but left out of every kill rule.
- When something stops killing is told from players who stood in it and lived on, not from when its object leaves
  the client's object table: the P3 void zone's object stands until about 24.5 s, but players lived within the
  sim's 6 y from about 23.2 s.
- Positions: the logging player's own run a little ahead of the server's and the other players' trail it by a few
  tenths of a second, so a distance between players is good to about a yalm. Server placements (271 lines) and cast
  locations (263 lines) are exact to about 0.03 y, and the report measures from them where it can.
- The measures cover P3, P4 Blue Screen, P5 and P6; a phase's values need a measure class beside the others, listed
  in `TopPullLogReport.Measures`.
  - P5's (`TopP5PullLogs`): each Run: ****mi* version's steps from its own cast against the scenario's
    `world.Events.Add` lines (a step is the first cast or ability of its actions), the Delta eye's map effect slot (its 257
    line, `TopPull.MapEffects`), and Sigma's towers, each where its Storage Violation's hit line puts its helper
    (its 264 line is an ability on itself, with a location of no meaning): a set of three pairs and two solos is far,
    its apex the pair farthest from the other two, and one of two pairs and four solos mid.
  - P6's (`TopP6GauntletPullLogs`): Alpha Omega's casts from Cosmo Memory's, each held against its part's start
    (`TopP6GauntletParts.GauntletStart`) plus the part's literal, less Cosmo Memory's 1.9 s; then each mechanic from
    its own cast. Cosmo Dive's targets are judged by the two players closest to Alpha Omega at the hit and at the bar's
    end; an exaflare's lane runs from where its first cast stands toward the centre, and each explosion (where its hit
    line puts its helper, `ActHit.SourcePosition`, since one helper serves many spots) belongs to the lane it lies on,
    its step how far along over 8 y (one at the centre, where the lanes cross, to none), the first step timed apart
    from the rest, both judged by their median (a reused helper's hit line now and then names another lane's spot, so
    a lane lists another's explosion as its own: two of 58 lanes showed a 3.1 s first step that way); Cosmo Arrow's rolling lines have no cast, only hits; the adds' join lines are put on the packets'
    clock by `TopPull.LagOfMemory` and held against their showing; Run: ****mi*'s damage has no hit line, so it is read
    off the party dying together after its bar, its own bar's hit checked apart, and its details list all that others
    (pets too) did after its cast; a flare's target is the marked player it hit hardest, and the lethal
    reach is read off each other player's nearest flare target and whether a flare killed them.
- TEA's report is `Reports/TeaPullLogs/TeaPullLogReport.cs` (`TeaUnverifiedValues`, run the same way with
  `--filter Name=TeaUnverifiedValues`, writing `pull-logs/tea-unverified.txt`). Its measure classes
  (`TeaPullLogReport.Measures`) cover P1: the timeline, the actors, the Protean Waves, the Liquid Hand and the cleaves,
  the dolls and Emboli, Drainage and Throttle, Limit Cut and the deaths; P2; P3; and P4 (P2's, P3's and P4's bullets
  close this list).
  `TeaPullLogReportTests` is its companion. `TeaSource` names the files its findings look in; the two on the Liquid's
  facing lock (it keeps its facing and stands still through a Protean sequence) look in `TeaBoss.cs`, where the lock is
  played (`KeepItsFacing`).
  - What both reports share is in `Reports/PullLogs/`: `PullLog` (a pull as typed events; `TopPull` and `TeaPull`
    derive from it), `LogFinding`, `SimSource`, `LethalHits` and the report's text.
  - A fifth verdict, "measured, not in the sim", is for what the fight does that no scenario plays: a doll killed,
    health (maximum hit points, the Liquid's halving at the split, Hand of Pain's gap) and the like. Such a finding points at the scenario's own note that it isn't played, so building it,
    which rewords the note, fails `TeaPullLogReportTests` for every finding that then has a value to check.
  - A part's literals are read from its `fight.X(start + 4.8f)` lines (`SimSource.PartTime`) and held against the
    event's time after the cast the part is timed by: the Liquid's telegraphed cast for Protean 1, Cascade 2's cast for
    Cascade 2, the first Hawk Blaster pair for Limit Cut. The pull's lines take no `start` (`fight.X(38.6f)`,
    `SimSource.FightTime`) and are held against the combat flag, which also gives each part's place on the fight's
    clock; a pull the log joined after its start (the Living Liquid not at full health as it opened) is left out of
    those.
  - The pull's findings are held against the sim: its timeline, the Liquid before the pull and the Hand's appearing,
    a Provoke taking hold (the Hand's set-off after the main tank's Provoke), the dolls' spots, tethers, Exhausts,
    stand-off and walking speed, an untouched doll a boss passes, and the feed. A doll's tether is held to its delay
    after the first player's action on it (the median within 0.15 s of `DollTethersAfterItsFirstHit`). The feed's
    distance is held as a line, not a mean: dolls walk in across it, so the finding differs when a feed went out
    from beyond `DollIsFedWithin`, and, with 20 feeds or more, when none came within a quarter yalm of it. The
    cleaves' damage is listed with what covered it and reads inconclusive: a tank lived through a bare Fluid Swing,
    no Fluid Strike was taken bare and no non-tank was hit by either, so the sim asks for no cooldown.
  - A pull carries what stood as it opened (`ActPull.Standing`: each combatant's 03 line, each object's 261 Add and
    the map effects since the last pull), which is where the Liquid's spot before the pull, the helpers and the
    entrance barrier are read from; a combatant of the pull before can linger there, so the report takes what joined
    with the pull's own Living Liquid. The plugin's own runs are left out by asking for a cast or an ability of the
    fight's own actors: a fairy's ids sit among the enemies'. The barrier's and the map effects' findings read
    upstream's zone files by path (`TeaReplayData.cs`, `TeaConstants.ArenaStates`), since `TeaSource` holds
    NoirMech's: each pull's resets are held against the seven slots every run sets as it starts.
  - A boss's own spot and facing on a cast, an ability or a move line are the server's. "Closest" and "farthest"
    among players are told apart no finer than a yalm, and a player's bearing from a boss a few yalms away turns by
    ten degrees for a yalm of error. A player just raised (Transcendent) is left out of kill rules as one under a
    tank's invulnerability is; the wave and Cruise Chaser rules also leave out a hit on a player an earlier hit had
    already left at 0 HP.
  - Two clocks. ACT stamps the lines it writes from memory (a combatant's or an object's add and remove, the combat
    flag) before the packet lines of the same moment. `PullLog.LagOfMemoryLines` measures by how much, per pull: the
    median over the memory lines that two packet lines less than 0.1 s apart bracket, 0.35 to 0.44 s in these logs,
    and nothing with fewer than 20 readings. `TeaPull` moves its memory lines onto the packets' clock
    (`alignMemoryLines`), so what is timed from the flag or from an actor's appearing sits on the clock of the casts;
    the report prints each pull's lag. TOP's pulls are read as before.
  - A hit carries its own effects (`ActHit.Applies`, `KnockbackRow`): the statuses it applied and the Knockback
    sheet's row it threw by. A debuff is tied to the hit that left it and timed from that line, and a throw is read
    as its row's distance, with the measured slides beside it. `ActMusic` is the duty's change of BGM row, kept in a
    pull's `Standing` when it comes between pulls.
  - Limit Cut's findings hold the charge's facing rule and the vulnerabilities' clear. The first takes the charge's
    hits on players who lived and held nothing, and sets whether each was thrown against how far off its facing he
    stood, read on the hit's line and again on its effect result half a second on, since the facing a log gives
    another player trails a turn: it matches while each one not thrown faced within 55 degrees of him on one reading
    and each one thrown 35 or more off on one. The second times the stamp after the last charge at which a living
    player loses a vulnerability of his before it runs out, and counts those that outlast it. Both are tested on
    made-up pulls only.
  - What the sim plays on its own terms is measured as the sim asks it: a boss's stand-off from its target as the
    distance past their two hitboxes while the target stood still, an Embolus's contact as the distance past the
    toucher's hitbox, the rim by who was seen past it and who came back.
  - A verdict reads matches only where a sample could have said otherwise. A slam's distance needs slams on both
    sides of it, and its finding prints the room the pulls leave for the line; with every slam on one side it reads
    inconclusive. The rim under Cruise Chaser's throws counts every player a hit left alive whose named row ends a
    yalm and more past the rim, and reads DIFFERS if one that was seen to slide lived on; one that lived without
    sliding is listed and left out, as is a throw's length taken from a hit that names no row.
  - A finding over several literals (Limit Cut's series of blasts, cleaves and charges) names every row's line, so a
    literal the scenario no longer holds shows as `:?` and "not found in the scenario", and `TeaPullLogReportTests`
    fails on it. That test also feeds every measure pulls that show little (a wipe in the first seconds, one boss
    alone, an Embolus on two move lines) and fails on a NaN in any measured or detail line.
  - The retune of both TEA scenarios took its values from this report, which then read matches for them,
    "inconclusive" for what one or two pulls showed (those keep an UNVERIFIED mark with the bounds seen) and "measured,
    not in the sim" for health and the auto-attacks. The pull was built from the same report, and three of its unmarked
    constants were read off its rows by hand; on the logs P2 was measured from they read matches: `ProvokeTakesHold`
    (0.67, the Hand's median set-off), `DollStopsPastTheHitboxes` (a median 3.3 y; 3.28) and
    `DollTethersAfterItsFirstHit` (0.6, a median 0.63). The Provokes seen on the Living Liquid are not measured, since
    the finding reads the Hand's set-off only. Those logs read eleven of P1's findings DIFFERS, most a few pulls against
    many, which nobody has settled, so P1 plays as it did: the unseen set's four closest and a wave on a carrier of the
    debuff, the Hand's form against the bosses' distance and the slam of state 20, the feed's line (dolls fed from up
    to 4.85 y), the Embolus's walk and Outburst killing everyone, two tornadoes tethering and Throttle's count, and
    Limit Cut's Hawk Blasters killing and their reach.
  - P2's measures (`TeaP2*PullLogs`, after P1's in `Measures`, with `TeaP2Source` naming P2's files): the timeline, the
    bosses, the Nisi, the water and the lightning, the chakrams with the Hawk Blasters, Photon and Spin Crusher, the
    tornadoes, Missile Command, the Verdict part (the shield, Flarethrower, Propeller Wind), Super Jump and the ray, and
    the deaths. Each reads a pull from J Kick's first hit (`TeaP2Fight`, whose `BruteJustice` is that hit's source) on
    the fight's clock K, seconds from that line, and, where a boss's doings over a dead party would count, leaves out
    what follows the party's wipe (`Wiped`). P1's tornado sets, Drainage tethers and deaths end at J Kick, since P2's
    tornadoes rise and tether by P1's ids, and a pull's track and map effects as it opens are each the last set before
    it: the tail after a pull can carry the next phase's before the reset sets the first's again.
  - A part's literal is read from its `fight.X(start + 4.8f)` line and put on K by where its part starts
    (`TeaP2Source.Part`, through `TeaP2BjccParts.FightClock`), so each timeline row is held against K itself. A row
    timed from another event says so (Gavel's clearing, from Gavel's own release, and the gaol's leaving, from Propeller
    Wind's), and one whose time is the party's doing (the shield's break, the bosses' leaving) is a pick and reads
    inconclusive. An actor appears on the client's add line 0.1 to 0.45 s after the server made it, so an appearing
    matches from 0.15 s before the sim's time to 0.55 s after it.
  - A rule's distances are read off players standing still around the moment (`StillAround`: still half a second either
    side, since another player's drawn track trails the server's); the Nisi's touch also off the logging player walking
    in on one standing still while their distance falls: its own spot runs ahead of the server's, so its reading bounds
    the touch from below, and only while it closes in, since a touch's status line can come after it. A kill rule the
    sim plays without health (a stack's count, Drainage, Flarethrower's harmless cone) counts only players whole as the
    hit landed (`TeaP2Fight.Whole`: not just raised, with neither Weakness nor Brink of Death, and at four fifths of
    their hit points or more). A boss's hold after a bar runs from the bar's release to its first own line that moves or
    turns it, and times the hold only where its target needed it before the hold ran out (more than 20 degrees off its
    facing or 3 y past the two hitboxes) and no bar of its own came first; otherwise the release bounds the hold from
    below.
  - The parser reads three more things for P2: a 261 line's model status (`ActModelStatus`, the chakrams' fade), the
    count a status line carries (`ActStatus.Stacks`, Heavy's 40) and a hit the game nullified (`ActHit.Nullified`, one
    on the shield's back).
  - P2 was built on three of the user's logs, 127 TEA pulls (51 past J Kick, 5 at Gavel); the oldest has since been
    archived, so a run on ACT's folder read two, 99 pulls (41 past J Kick, 4 at Gavel), until TEA P4's logs joined them
    (below). On those two P2's 180
    values read 130 matches, 6 DIFFERS, 15 inconclusive, 2 measured but not in the sim and 27 not in these logs (no pull
    reached Photon 2, so nothing of the Super Jump part is measured, and nobody was hit by an Earth Missile, a Shrapnel
    or a non-tank's Spin Crusher), and P1's 173 read 132 matches, 11 DIFFERS, 18 inconclusive, 9 measured but not in
    the sim and 3 not in these logs, as on three. The six DIFFERS are rules the sim plays
    as they are, each marked UNVERIFIED where it is played with the counts against it, and the user kept every one
    (2026-11-29). Two change nothing a run plays, since a death freezes the run 5 s later and godmode keeps everyone
    up: a dead member of the group takes no colour and nobody takes it (in two of four such landings it went to a
    player of the other group), and a Punishing wipes the party (three of the five seen alone did). The others: a water
    stack of fewer than three kills everyone in it (the user's rule; four of six two-player waves killed nobody, six of
    eight on three logs); Drainage kills a whole player (the same rule; a tank lived through one of six, one of eleven
    on three logs); Drainage goes out 0.3 s after its tether (the eight on two logs came 0.09 to 0.22 s after theirs;
    the three logs' 0.67 s kept it inconclusive); an Enumeration must hold three (upstream's Wormhole's rule; of eight
    circles of one or two by the client's positions only one, a pair, was hit, and lone marked players never were).
    The tornado's tether, the user's rule as it was, read DIFFERS on the strict beat (four of thirteen tethers fell 0.1
    to 0.34 s off it, each a tornado's first) and the user took it as it is now: a tornado with nobody in its reach as
    a check falls due tethers whoever comes in first, at once, and checks again 0.76 s after each tether. On two logs
    five of eight tethers came after the tornado could tether, four of them off a strict 0.76 s beat from the first
    check, which that beat cannot give, and none on a player drawn more than a yalm inside its reach at that moment or
    half a second before its tether (8.2 to 9.6 y and 8.6 to 9.5 y): the finding reads matches only on such a late
    tether off the beat, and inconclusive where every tether fits the strict beat too. A tornado's first check is timed
    only by a first tether on a player drawn in its reach as it falls due (4.68 to 4.70 s after the wave).
    The inconclusives are bounds the sim's value sits inside (the set-off, J Kick's hold, the grown ice's reach, when a
    Hawk Blaster reads its spot, where a walking carrier's tornado rises), rules seen once or never put to the test (the
    sludge, a crowded thunder, a mine's blast on others or set off by a non-tank, anyone in Cruise Chaser's sight at
    Propeller Wind), the party's doing (whom each boss takes, the shield's break) and the deaths' two listings. Two
    shields never broke: their Invincibility ended at Limit Cut's cast + 11.05 s (K 96.8), with Damage Up on Cruise
    Chaser, which the sim now plays on a shield left standing, though it judges the shield at 96.06 (the user left
    moving the judgment for later: the bots hold in front of the shield until it, and the third pass waits for it). One
    tornado the cone missed flooded the arena 25.73 s after its wave, which the sim plays for any tornado left standing
    (`TornadoFloodsAfterItsWave`, with a finding of its own).
  - P3's measures (`TeaP3*PullLogs`, after P2's in `Measures`, with `TeaP3Source` naming P3's files): the timeline (every
    cast, ability, add line, status, tether, marker and the music change of the four parts, each kind numbered within the
    part it falls in, each bar's release after its cast line against the sheet's seconds, the thaw read off the players
    living on, since a player's statuses go with its death, the orbs' tethers read off the orbs whatever their id, with a
    finding of the id, timed only where most pulls that ran past them log a tether line on an orb (the others are listed
    with every tether line round the orbs' window), and the countdown and the last blow held from Divine Judgment's
    success, the party's doing, rather than on S), the robots' cones (each at its closest living player it has not yet gone
    at, the player each went at read as the nearest living one within 20 degrees of the hit's own heading, so a cone that
    missed a player standing on the robot's centre still names it, with a count of the picks where one it had gone at
    stood nearest of all and whether it went back at that one, and whom each hit killed against the Stasis's and
    Inception's rules),
    Divine Judgment's last blow (the tank limit break 3's status and its 1.0 s before the blow) and the deaths. Each reads a
    pull from Temporal Stasis's cast line (`TeaP3Fight`) on the fight's clock S, as the scenario lays its parts out, until
    Perfect Alexander first turns targetable where a pull reaches P4 (`Ends`). A part's literal is read from its
    `fight.X(start + 4.8f)` line, or its `wormhole.` or `judgment.` line, and put on S by where its part starts
    (`TeaP3Source.Part`); an appearing matches from 0.15 s before the sim's time to 0.55 s after it, as P2's do, and a row
    whose time is the party's doing (the robots' and his falls, Divine Judgment's success) is a pick and reads
    inconclusive.
  - P3 was first measured on ACT's folder and its archive: 107 logs, 401 TEA pulls, 26 reaching P3 and 3 of those P4. Its
    timeline's DIFFERS were retuned: time stands still as Temporal Displacement lands, 1.09 s after Temporal Stasis goes
    out (S 9.09), the weather and the track turning as the cast goes out (S 8.0, the music measured at 7.97), and the thaw
    comes at S 18.07; at Divine Judgment he turns untargetable with the add phase's layout (j 28.84), not as his warp
    starts (26.64); and three of the report's own rows were wrong (Wormhole's Sacrament and Incinerating Heat held as
    hits against their casts, the countdown and the last blow on S). Of the cones, 222 of 227 went at the closest and 2 at
    another, both cones that missed a player standing on the robot's centre, which the heading now reads. The Stasis's
    rule read DIFFERS: a player caught beside the bait carrying nothing lived about 6 times in 10, and the user took the
    rule as it is now (2026-12-10): a cone kills only whom it finds carrying a cone's or Severity's vulnerability, in the
    Stasis and at Inception's Alpha Swords, as Inception's Flarethrowers already did, so it reads DIFFERS on the players a
    cone killed unhit. On the same logs after the retune P3's values read 103 matches, 4 DIFFERS (those cone rules), 7
    inconclusive (the orbs' tethers, the party's doing and the deaths' two listings) and 3 not in these logs. Only 1 of
    the 22 pulls that ran past the orbs' tethers logs a tether line on one, so their id is likely sent with the orbs'
    spawn (UNVERIFIED). Of the cones' picks, 36 found one they had gone at nearest of all, and went back at it once and on
    to the next 35 times.
  - P4's measures (`TeaP4*PullLogs`, after P3's in `Measures`, with `TeaP4Source` naming P4's files): as P4 begins (the
    music, the arena's slots, where he stands and faces, Enigma Codex, his clones), the timeline, the Final Word (its
    statuses, both orders, the march), Optical Sight, alpha (the clones and the projections, their tethers, who casts
    each shown row, the Plaints, the crosses, the slots and his model state), beta, the busters (Capital Punishment's
    hits, Ordained Punishment and its debuff, a Provoke on him) and the deaths. Each reads a pull from his first
    targetable line (`TeaP4Fight`), on the fight's clock P, seconds from that line; his clones share his base, and the
    projections and clones may reach the log as memory lines alone, so actors are told apart by the base either kind of
    line names. A part's literal is read from its `fight.X(start + 4.8f)` line and put on P by where its part starts
    (`TeaP4Source.Part`). Beta's timeline rows are held on beta's own clock, each pull's put on P by the sim's Fate
    Projection beta (`OnBetasClock`); where beta begins on P (its cast, and the alpha part's end) is the party's doing
    and reads inconclusive.
  - Beta's own measures (`TeaP4BetaPullLogs`): who casts each shown and real row, the clones on alpha's bearings at both
    warp-ins, the jumpers landing 18.99 y across the middle and standing there, the shown Radiant Sacrament from its
    jumper's landing, each show on its roles' projections, the tethers between projections from the dark one, the
    futures on the players, the pairs judged, a Shared Sentence of three or more, Solidarity's statuses, Surety's death
    delay, each J Jump on the farthest living player, two landings, the splash, a single landing on a carrier of 695 (a
    single inside another's 10 y counted as a splash), when each J Jump reads its player (bounded from the landed-on
    players' drawn tracks, their lag counted), the deaths' delay and the landings' 695, and Radiant Sacrament's 8 y.
  - What the report's pieces gained for P4: `SimSource.LineOnce`, an anchor that reads `:?` when its file holds the
    text twice, which beta's rows use (on P4's files and `TeaPlaints.cs`), so a copy of an anchored line elsewhere in
    its file fails `TeaPullLogReportTests` and such a line must stay unique; `SimSource.PartTime`'s `literal`, the
    literal-th `start + x` of a line that holds several; `ActPositions.Samples`, an actor's own samples between two
    times, which a walk's speed is read from so the straight line drawn across a gap does not smear it; and a cast
    target on the test lines' `ActLogLines.Cast`.
  - ACT's folder now holds five logs, 118 TEA pulls, three of which reach P4 and one of which is the clear, which goes
    on past beta. On them P4's 214 values read 189 matches, 4 DIFFERS, 15 inconclusive, 3 measured but not in the sim
    and 3 not in these logs: as P4 begins 4 matches and 1 measured, the timeline 103 matches, 1 DIFFERS and 2
    inconclusive, the Final Word 14, 1, 3 and 1 measured, Optical Sight 5, 1 and 3, alpha 23 matches, 1 measured and 1
    not in these logs, beta 32, 1 and 2, the busters 8 matches, 3 inconclusive and 2 not in these logs, and the deaths'
    two listings inconclusive. The four DIFFERS are played as they are: a turn alone keeping Ordained Stillness (one
    player of 23 failed it turning 168 degrees in place, two others kept it turning 139 and 50) and the spread's markers
    on every living player, both the user's answers (2026-12-05); a pair member judged where its fallen partner fell
    (one House Arrest survivor 4.0 y from where its partner fell died), the family's rule kept UNVERIFIED until a second
    sighting by the user's answer (B-D9 C, 2026-12-05); and the dark long's projection leaving beta at 32.87 (32.36 to
    32.88 s into the part on three pulls), kept UNVERIFIED with its bounds, the user's to take. Measured but not in the
    sim: whom an order judges (the sim judges the player's seat alone), the projections' walk (no projection walks, the
    user's answer) and his clones from the phase's start. Not in these logs: the projections' colour status (in alpha, where
    the report looks for it in status-gain lines; beta's comes in status-list lines, below) and Ordained Punishment's two
    kills (no pull showed its debuff carried into it, nor anyone near its target).
  - The clear also reaches P2's Super Jump part, and on the five logs P2's 180 values read 131 matches, 24 DIFFERS, 16
    inconclusive, 2 measured but not in the sim and 7 not in these logs, and P1's 173 read 133 matches, 8 DIFFERS, 19
    inconclusive, 8 measured but not in the sim and 5 not in these logs. Besides the six the user kept, P2's DIFFERS are
    left for a P2 retune, unreviewed. The clear's own: Photon 2 cast at K 138.24 (n 21, 138.11 to 138.42), 0.26 s
    before the sim's 138.50, its hits with it; Super Jump's landing, which none of the 10 hits seen killed whom it hit;
    and the ray, which went toward the farthest player (0.9 degrees off its bearing on average, n 33) rather than his
    target (17.2). The others read so on the logs added since P2 was measured: the bosses' walk, hold and Provoke,
    the stacks' counts and moves, Photon's hits on the living, Missile Command's markers and Ice Missile, Heavy's
    count, the shield's front, Whirlwind 2 and Flarethrower's pick.
- UCoB's report is `Reports/UcobPullLogs/UcobPullLogReport.cs` (`UcobUnverifiedValues`, run the same way with
  `--filter Name=UcobUnverifiedValues`, writing `pull-logs/ucob-unverified.txt`); `UcobPullLogsTests` is its companion.
  Its measures (`UcobPullLogReport.Measures`) are each phase's timeline and the bosses' auto-attacks. A timeline row
  holds an event's time into its part against the sim's, on the part's own clock as the scenario counts it (the
  report's notes name them: P1's pull from the combat flag and each later stretch from its neurolink's appearing, P2's
  N and D, P3's T and each trio's bar, P4's A, P5's first Morn Afah's bar, since nothing marks the run's start 40 s
  after Teraflare), the row's occurrence-th event of its kind in the part; a part's lines under 0.2 s apart are one
  event. A row points at the line that holds its time: P1's and P5's literals are read off that line's own text in
  `Run` (a `clock.Add` line since Start from), or off the constant's own line where `Run` names one
  (`UcobTimelineRow.Literal`), so an edit to one leaves its line unfound and fails `UcobPullLogsTests`; P2's, P3's and
  P4's are their scenarios' public constants. The auto-attacks: each stretch's first swing (a timeline row,
  P3's in `UcobP3AutosPullLogs` with none in Grand Octet) and each boss's beat, the gaps under 4 s between its swings
  with nothing else of its own between them. Unlike TEA's, UCoB's pulls are read on ACT's own stamps, the lines
  written from the client's memory (the combat flag, a neurolink's or a twister's appearing) left a few tenths of a
  second ahead of the packets', as the scenarios' times were measured. Only the UCoB-era archives (`Network_2730`)
  hold UCoB pulls, so it runs on the PC. A row the party's damage can bring early (`UcobTimelineRow.PlayedFirst`: P1's
  second and third neurolinks, her leaving and the third Generate) is held only against the pulls that played the
  row before it in its part, since the sim plays a party that pushes nothing early; the pulls pushed past it are
  listed apart. Each Thunder's bursts are read 5 to 8 s after their own Chain Lightning, since bursts also come
  between rounds in the logs. A row whose samples spread over 0.25 s also prints its median and quantiles.
- Its first runs on the logs retuned what differed: P2's Hypernovas (5.21, 6.77, 8.42 and 9.98 s after the first
  divebomb marker, each puddle a second after its cast) and P1's second neurolink (44.87 s after the first, in the
  pulls that played that stretch's twisters before it; 44.50 was the median over pushed pulls too). Left as they
  are: P4 Nael's first swing (A + 2.44 in two of the three pulls into P4, 1.42 in the third; public clears show both,
  about half each), and her leaving and the third neurolink, which match the unpushed pulls (medians 67.66 and 68.61 s
  after N2) though their spread is wide.
- P2's divebombs (D) are timed from Nael's first divebomb marker before Seventh Umbral Era: Grand Octet's dives take
  the same marker, and a pull that brings her down before her divebombs has none of hers.
- The report also reads public FFLogs clears turned into ACT lines (a converter kept outside the repo, with no player
  names). FFLogs starts a fight about 0.5 s before ACT's combat flag, so rows timed from the pull read that much late
  there.
- ACT's folder may hold only recent logs: older ones have been moved out of it into an archive folder and renamed,
  and the reports read the network logs in the folders they are given. Name both (`<FFXIVLogs>;<FFXIVLogs>\fflogsarchive`)
  to read every pull; the archive held 104 logs, 7.7 GB, in December 2026.
- The first run on both folders (December 2026, 401 TEA pulls, 23 to 26 of them through Super Jump) retuned what
  differed: the Super Jump part (landing 4.31 s after its cast, the ray at the living player farthest from Brute
  Justice, its hits 0.62 s in and 1.07 s apart), the tornado's 7 y reach (the bots still keep out of 7.6 y) and P1's
  Hand slams (palm 6.4 y, fist 16 y). Left as they were, each with its reason by its value: Photon and Divine Ray
  Punishment 0.2 s early in the logs (within the 0.25 s tolerance), the Hand forms' misfits and the dolls fed past
  4.6 y (client lag), Flarethrower's three cones that left their target (by the target, 1.6 degrees off it on
  average), Provoke's 0.38 s, and the six the user kept.

## LPDU strat timing
Moves are timed like upstream's NA strat; the symbol flex at 8.5s is the only extra step. The flexers sprint the flex
alone, with no `arrivalTime`, while the rest hold their spots, so it is done before the dodge is planned (a flex across
can be 18.4 y): `AiManager`'s deferred `MoveTo` can't be cancelled and measures its delay from where the bot stands
when the move fires, so a flex still walking at 11s made the dodge's 14.8s deadline lose a bot in 21-29% of seeds, and
a walk still going as the next move is planned fails the strat lint. Keep each `arrivalTime` before the next move,
and give every strat a `Group`. `selectedAi` is an index into `AiStrats`, and the main window opens a scenario on
the first strat and its region unless `SetupMemory` kept a pick for it, so the order sets the default. Reorder only
after updating every test that passes a strat index (the scenario's own tests, `GamePauseTests`); the index isn't
saved across sessions (a kept pick goes by name), but it is sent to multiplayer peers, so both sides need the same
build.

## Spoken lines
Every phase speaks the lines its fight does, by the right speaker, for as long and when the fight shows them (the user's ask,
2026-12-18 and 2026-12-22), checked against the user's ACT logs (lines 267 and 266), public clears and, for DMU, clear videos.
- Three ways. The box at the top of the screen: the server's BattleTalk packet (`IInstanceContentDirector.BattleTalk`, a row
  of InstanceContentTextData, the speaker's BNpcName, a length) in TEA, TOP, UCoB, UWU and DSR, or in FRU and DMU a
  DirectorUpdate 0x80000027 whose line the client looks up, shows and voices itself. A line in chat: NpcYell
  (`NpcYells.Say`, `IInstanceContentDirector.NpcYell`). A bark without a box: the actor control `VoiceLine` (0x46).
  All three reach multiplayer peers (`BattleTalkPacket`, `NpcYellPacket`).
- The older fights' boxes have no recording: none of about 600 voice files listened to, over ids 8201000 to 8203683, says a line
  of TEA, TOP, UCoB or UWU. DSR's Nidhogg speaks dragonspeak, so which file goes with which line can't be told by ear;
  King Thordan's two shouts in P5 go out with 8201185 and 8201187, which nobody has listened to beside them.
- `BattleTalkStyle.Dark` is the narrator's box (the Wandering Minstrel's in DSR): his packet is the one that differs in the
  logs. UNVERIFIED what it looks like.
- `SpokenLinesTests` holds every phase's lines in order with their speaker, length and time; `FruLinesTests` FRU's. A line that moves
  or is added goes into its table.
- Not played, since the fight says them outside what the sims play: TEA 24013 to 24015 (between P3 and P4), TOP 35816
  (after P4), 35821 (5 s before P6 opens), Kefka's 45520 (7 s before
  DMU P3), 45534 to 45536 (between DMU P4 and P5), 45546 (after the end of our P3), 45545 (after the end of our P5), DSR
  32615 (between P6 and P7) and 32613 (after P7's fall), and what only an enrage or a wipe draws.
- In-game checks owed: that the boxes, chat lines and barks come once each, the narrator's box, the barks' voices.

## Start from
Every scenario that plays a whole phase offers "Start from", the first row of the window's Setup, or of the settings in a session (the user's ask,
2026-12-15): the phase's parts in the fight's order, each a named mechanic, the first playing the whole phase. A later
start puts the bosses, the party (the player too, teleported as a bot is), the arena and what the phase so far carries
(statuses, adds, puddles, the gauge) where that part begins, and plays on to the phase's end; each scenario's section
says what it puts in place.
- Each scenario's overrides hold a public `StartFrom`, its part enum made nullable: null, the first part, plays the
  whole phase. It travels to peers, shows in the summary and is kept by `SetupMemory` as any setting is; a kept or sent
  value the build doesn't know reads as null (`StartFromSetting.Of`). Tests pin both ends with each scenario's internal
  `Parts`, which wins over Start from. The row is `StartFromSetting.Row`, with a tooltip naming what a later start puts
  in place.
- A phase written as one flat timeline (UWU P1 to P3, UCoB) keeps its times on the phase's own clock and schedules
  them through `Core/Game/PhaseClock.cs`, which plays nothing before the run's start and turns a phase time into a run
  time (`RunTime`, for an auto-attack hold); state the strat reads (puddles, hazards) stays on the phase's clock. Its
  strat shifts every beat at or after the start by the start and puts each seat where its last beat before the start
  sent it (`Core/Game/Ai/LastSpots.cs`). Each part's setup was checked against a whole run at the same moment (party
  statuses and stacks, the enemies up, where they stand and what they carry, tethers, the floor).
- They are TOP P1 Omega, P2 Omega-M and Omega-F, P3 Omega Reconfigured, P5 Run: Dynamis and P6 Alpha Omega (the
  Gauntlet), every DSR phase and its Rewind, every TEA phase (Living Liquid with Limit Cut, BJCC, Alexander Prime,
  Perfect Alexander), every UWU, UCoB, DMU and FRU phase, ASS's Silkie, Gladiator and Zeless Gah, AMR's Shishio,
  Gorai and Moko, AAI's Ketuduke, Lala and Statice, AMT's Darya, Lone Swordmaster and Pari, and TFV Quantum 40.
- A status carried into a later start runs from when it shows: one an action puts on as its bar releases (a buster's
  vulnerability) from the release (`EnemyAction.ReleasesAfter`), one its hit's effect result shows
  (`atImpact`, UCoB P2's Fire and Ice) from the resolve plus the impact delay. Timed from the hit instead,
  a carried buster vulnerability ran about 0.6 s long.
- Upstream's TEA P3 Wormhole left the menu again for Alexander Prime's Start from at Wormhole (the user's ask), and
  NoirMech's P1 Limit Cut for Living Liquid's at Limit Cut, which plays it after the Living Liquid falls.
- The run bar offers the same pick beside its run buttons (Run bar): each scenario that offers it
  is an `IStartsFromAPart`, whose `StartFrom` (a `StartFromPick`, `StartFromSetting.Pick`) reads and writes the
  overrides' `StartFrom` by the index into its settings row's labels.
- `StartFromTests` lists the scenarios that offer it and plays every later part with the bots alone on
  `StartFromSeeds` seeds (2 by default; a run parameter as `SunnySeeds` is), each a sunny day of its own;
  `EveryWholePhaseOffersItsStartFromToTheCompactRow` holds every one of them to that pick, and
  `TheCompactRowsPickIsTheSettingsStartFrom` the pick to the overrides both ways.

## Pause
`/noirmech pause|resume|toggle` and the Pause/Resume button of the bar and the run bar toggle `Game.UserPaused` through
`Game.Pause`/`Resume`/`TogglePause` (all via `Framework.Run`). The button shows while a run is live, and on one that has
ended for as long as it can still be paused; the window's status reads Paused.
- Refused with a chat line (`Game.PauseRefusal`) when there is no run, in a multiplayer session (only `Local`
  runs pause), or during the death freeze (`Paused`). Redundant requests do nothing. A run that has ended still
  pauses, from the button or the command, and Drill waits the pause out (Retry and Drill).
- While halted (`IsHalted` = user pause or death freeze) the scheduler, children and `IScenario.Tick` don't
  run. In Local runs `SimWorld.BeginHalt`/`HoldHalted`/`EndHalt` hold the scene: `SimCast` writes the native
  cast time back every frame (near the end it holds 0.45s short so the omen stays drawn), statuses are resent so
  their timers stand still, bots and NPCs get one settle move to where the sim stopped them, and
  `ActorFreeze` stops the animations of every enemy and doppel (never the local player). Both halts hold the
  scene; only the user pause also locks the player. A halted run gets no `SimWorld.Tick`, so upstream's sim events
  (`IWorldEventListener`) queue nothing new and reach the scenario after the resume.
- The player can walk but not act (`ILocalPlayerInput.ActionsBlocked` in the UseAction detours); auto-attacks
  stop. `UserActions` skips handler timers except those with `RunsWhilePaused` (`CastInterruptHandler`). On
  resume the player's activity is sampled before any event runs; standing outside the arena ring kills on the
  first resumed tick.
- `ActorFreeze` hooks the engine's animation-speed recompute. The hook is created on the first freeze and
  enabled only while its entity-id set is non-empty; its signature is optional, so a miss just leaves actors
  animating.
- A paused run doesn't count toward the streak. Known gaps: knockbacks and carries finish during the pause,
  BGM runs on, short head-marker VFX can expire, and GCD and cooldowns keep running.
- `tests/AnoMech.Tests/Core/Game/GamePauseTests.cs` covers this headlessly.

## Retry and Drill
`Core/Game/RollReplay.cs`, owned by upstream's `PracticeLoop` (`Plugin.Practice.Rolls`), which reports each run's
start to it, and its end while Drill is on. `MainWindow.RunControls.cs` draws both.
- Auto-restart rolls fresh. Upstream's `Game.EnterAndStart` draws no seed before a zone-in since v0.5.2.0 (the party's
  ring is no longer jittered), so `RunStarted` reports the params as asked and a run without a seed draws a fresh one
  as it starts, after a Start from the inn too; NoirMech's own fix for a drawn seed sticking (`StartScenarioNow`'s
  `asked`) went with the merge. A seed the player asked for (the debug build's Seed field) still repeats.
- `RollReplay.Last` is the last local run as it played (`PlayedRun`): `Fresh`, what it started from; `AsPlayed`, the
  same with the seed it played (`World.Rng.Seed` at `RunStarted`) and the player's seat pinned, Solo kept; `Settings`,
  its scenario's overrides as `ScenarioSettingsSync` serialized them as it started. `Replay()` puts those settings
  back on the scenario, where its panel shows them, but Start from, which keeps the part picked now
  (`StartFromSetting.PutBackKeepingThePick`), so a roll can be played again from another part, which the run bar's
  picker is for (a reading of the user's ask for it, 2026-12-18); it returns a copy of `AsPlayed` that `RunStarted` hands back by
  reference, which makes the run a replay (`Replaying`). A fresh roll after a replay starts from its `Fresh`.
- Retry: "Retry this roll" beside Start (or Stop and Pause during a run), `/noirmech retry` and `/noir retry`, in
  `RunController.Retry.cs`. `RetryRefusal` refuses, with a chat line from the command and as the button's tooltip:
  first while AnoMech is loaded, then for an install from elsewhere than NoirMech's repository (Install source), then
  in a multiplayer session or stay, with no local run yet this session, in another zone's stay, and wherever Start
  would, asking `StartRefusal` with the last run's selection.
- Retry puts the run's settings back before it starts, so a conflict in the live settings refuses it only when they
  are the run's own (`StartRefusal`'s `checkSettings`). `Retry` asks `StartRefusal` again once `Replay()` has put them
  back, so a conflict they don't fix (the P6 Gauntlet's module check) still refuses before anything zones in, and
  leaves the run's settings in place. It ends Sprint, Peloton and Smudge (`ZoneControl.EndSpeedBuffs`) before its
  start gate, as upstream's Start does, starts through `EnterAndStart` as Start does, zoning in from the inn and
  waiting out a settle, and the window first selects the retried scenario.
- Drill (beside Auto-restart, in every build; forced off in a session): a run in which anyone died plays its roll
  again 3 s after it freezes (`RollReplay.FreezeHoldSeconds`), so the player sees the frozen scene, or, when godmode
  kept everyone up, as soon as it ends; a run upstream's `SimWorld.Fail` failed without a freeze plays again 3 s
  after it ends (`CompletedFailed`, which raises no `RunFinished`, and `DrillReplays` counts it); a clean run moves on
  to a fresh roll. Deaths switch Auto-restart off but not Drill, and with Drill on Drill makes the restart. A run
  stopped before it froze isn't played again.
- The freeze is polled: `Rolls.Tick` runs after `Game.Tick` in `Plugin.OnFrameworkUpdate` and counts the hold on the
  frame's own seconds, since the sim's clock stands still through the freeze. Drill ticked on during a freeze replays
  3 s after the tick. Whatever ends or replaces the frozen run within the 3 s drops the replay (Stop or Reset, Start,
  Retry, Leave, the zone going away), and so does ticking Drill off; Pause is refused through the freeze. A run that
  ended failed still takes the user's pause (the button or the command), which drops the count too: its roll
  plays again 3 s after the resume, so nothing restarts a paused run (a halted run raises no `RunFinished` either).
- A replayed roll (Retry, or Drill's repeat) doesn't add to the streak; a death still resets it.
- `PracticeLoopTests` and `RollReplayTests` play runs back to back on a `TimelineScenario`
  (`tests/AnoMech.Tests/Support/PracticeRun.cs`), Drill in a host's stay included; `RunControllerRetryTests` covers
  Retry's refusals and their chat lines. `ZoneControl.StartBlockedReason` can't pass headless (it reads "not logged
  in"), so no test reaches Retry's second ask, after the settings are back.

## Interface
Dark glass, white type, colour only for state (the user's ask, 2026-12-24: "ultra premium apple style UI overhaul, while
keeping in mind simplicity of use"). The windows look the same whatever Dalamud style the player runs.
- `Look/` is the kit, and the only place that names a colour, a size or a font: `Theme` (colours, sizes in points at 1x,
  `Px` to scale them, the style pushed before `Begin` and inside), `Fonts` (Inter under the SIL Open Font License, cut
  to Latin, and the icons: one not in `Icon.All` isn't in the font; a text with the game's own names goes through
  `Fonts.For`, since a Japanese client's are drawn in Dalamud's font), `Motion` (values that ease, one for each ImGui
  id), `Paint` (glass, shadow, rim, banner art, text), `Ui` (the controls), `Rows` (cards of rows), `DutyArt` (the Duty
  Finder's banner of a duty) and `GlassWindow` (a window with no title bar, dragged by any part that isn't a control).
- `Rows` draws a row as the next one starts, when all it holds is known, so labels and controls line up with no table.
  A click is therefore handed to the call that made the control in the frame after. A row's choices are segments when
  they fit beside its label and a menu when they don't; a menu of up to four short choices is drawn as segments too.
  Each segment is an item of its own, for a controller to step through.
- `SettingsGrid` is what a scenario's settings window draws with, never ImGui itself: `Reset`, `Begin`/`End`, `Section`,
  `Row`/`PlayerRow`, then `Option`, `Pick`, `Toggle`, `Switch`, `Button`, `Note` and `Tip` (`OptionTip` for one choice
  alone) in the row, or a whole row
  (`Combo`, `Radios`, `PlayerRadios`, `Either`, `Seat`, `Directions`). Solo, a player's own row reads "Your ...".
- The main window (`MainWindow.*.cs`): the duties in a sidebar (`ShortName` for what players call one), the duty's
  banner behind the scenario's name, its phases, the run's switches, Setup (Start from first, with the scenario's own
  `Tip`, which `StartFromSetting.Row` then leaves out of the settings; in a session it is there instead), the fight
  settings folded away with how many are changed, and the run buttons on a bar that stays put. `RunButtons` is the one
  list both bars draw. In a session its cards sit on the page, the party's (`PartyCard`) among them.
- `tools/ui-preview.sh` draws the real windows to PNGs, headless on Linux, over a stand-in backdrop
  (`tests/AnoMech.Tests/Windows/Preview/`, [Explicit], in no gate): Dalamud's own ImGui, fonts and window host, drawn by
  a software rasterizer, failing on any ImGui assert or exception a window raises. Look at its pictures after any change here.
- `Paint.Frost`'s blur ignores clipping, so what it frosts has to lie within its window at every frame of an animation (the
  sidebar closes into its button for that); the previews fail on a blur past its window.
- `DutySidebarTests` holds each duty's short name and that it has a banner.
- In-game checks owed: the glass over the game (its blur, tint and shadow), the fonts at the player's scale, the banners,
  dragging and resizing with no title bar, menus and tooltips, the run bar's place and its way back, the failure
  banner, and the frame cost of the three blurs.

## Run bar
While a run stands the main window makes way for a small bar with its run buttons alone (the user's ask, 2026-12-18, as the
compact run view): Start or Restart, Retry, Stop and Pause, or Leave once the run froze or ended. The whole window comes back
once no run stands (Stop, Leave, or a session's run ending). A frozen or cleared run still stands, so the bar stays through
the freeze and Drill's replay.
- Each run that starts with the setting on brings the bar up, a restart, Retry or Drill's replay of a standing run
  included (`Game.LastRun` changing), even after the whole window was asked for in the run before. A button at either
  bar's end switches by hand during a run, and the setting applies at once to a standing run.
- The setting is "Shrink to the run bar during runs" (`AutoCollapseWhileRunning`), on by default, and
  `Configuration.Upgrade` turned it on once for every config saved before `NoirMechVersion` 1, a saved Off included (the
  user's ask); NoirMech keeps its own version beside upstream's `Version`. Version 2 did the same for the fight's BGM
  (`SuppressBgm` off), each step only for configs older than it.
- During a local run the bar has a "From" picker for a scenario that offers Start from: the same pick as the setup's
  row, which the next Start, Restart or Retry plays from (Retry keeps the pick, Retry and Drill). Not in a session, whose
  Start from is the host's. The user's pick from the QoL ideas offered (2026-12-18), as is the bar's own spot; the
  death reason, a run timer and a countdown on it were offered and turned down.
- The dot at the bar's start is how the run stands, as the pill on the whole window has it, with what went wrong on hover.
- The bar is a window of its own (`RunBarWindow`), so the main window never moves. Its spot is `CompactRunView.RowSpot`,
  read off it as it is drawn (`Seen`) and saved in `Configuration.CompactRunViewSpot` once it is left and as the plugin
  unloads, not every frame of a drag; the first ever comes up where the main window stands.
- `CompactRunViewTests` (the views, the spots and the moves), `ConfigurationTests` (the bar's spot through the
  config's JSON as Dalamud saves it), `StartFromTests` and `RollReplayTests`
  (`RetryPlaysTheRollFromThePartStartFromPicksNow`).

## AnoMech alongside
- `AnoMechPresence` decides from plain data (`InstalledPlugin(InternalName, IsLoaded)`) whether AnoMech is loaded.
  `AnoMechWatch` reads `PluginInterface.InstalledPlugins` at load and on `ActivePluginsChanged` (on the framework
  thread) and prints one chat line each time it finds AnoMech newly loaded; the main window shows the reason in red.
- While AnoMech is loaded, `RunController.StartRefusal` and `ZoneControl.StartBlockedReason` refuse first, with that
  reason (`Refusal`, and `StartBlock` worded as the start gate's other reasons). Every zone-in and start asks the
  latter: Start, Retry, Drill, Auto-restart, the multiplayer start check, `ScenarioSession` and `ZoneControl.Enter`.
  The debug send hold is refused the same way (`ZoneControl.HoldBlockedReason`).
- NoirMech's guard and firewall act only in its own stays. Every trip check, `GuardTerritoryChanged` and
  `GuardLogout` need `guardArmed`, which only `ZoneControl.Enter` sets; the rest of `TickGuard` times NoirMech's own
  start gate; the firewall hooks are on only in a stay and under the debug send hold. Its always-on hooks act only
  for its own sim (the UseAction block in its user pause, `UserActions` while its own map is in an instance, steering
  when its sim steers) or only log. So while AnoMech runs its sim and NoirMech has no stay, NoirMech stays inert. The
  overlap is a NoirMech stay already up when AnoMech loads: a zone load of AnoMech's could trip NoirMech's guard (a
  zone transition or a territory drift under its firewall), which stops the game.
- On detection the watch ends such a stay and releases a debug send hold. A local stay, or a host's, ends through
  `RunController.Leave` (the inn reload and the verified lift); a host's party goes back to the inn with it, since the
  host's sim is theirs. A peer leaves its session and its own stay at once, as Disconnect does: its Leave would only
  ask the host to end the run, and its own stay would stay up until the host answered. The host then ends the run it
  lost a player from, as it does for any peer that leaves mid-run.
- `AnoMechPresenceTests`, `AnoMechWatchTests`, `RunControllerTests`, `RunControllerRetryTests` and
  `ZoneControlStartGateTests` (the start gate's and the debug send hold's).

## Install source
- NoirMech's repository is `NoirYamato/DalamudPlugins`, at the address README.md gives. Its GitHub account was renamed,
  and an install from the repository's old address still updates through GitHub's redirect from the old name, so
  nothing else would tell its player to move: such an install runs nothing until its player installs it again from
  the current address. The check names only the current address, never an old one.
- `InstallSource` decides from plain data, Dalamud's `SourceRepository` for this load: a URL on
  raw.githubusercontent.com or github.com, http or https, whose path starts with `/NoirYamato/DalamudPlugins/` in any
  case (any branch or file) is current, and so is a dev plugin (`SpecialPluginSource.DevPlugin`). Anything else is
  moved: another host or owner, a near miss (`NoirYamatoX`), the main repository's `SpecialPluginSource.MainRepo`,
  null and empty.
- `Plugin` reads it once, as it loads (`InstallSource.ReadAtLoad`), after starting the AnoMech watch. A moved install
  prints one chat line then, or, when it loads with the game before anyone logs in, at the first login
  (`IClientState.Login`), since Dalamud prints a queued line at the title screen too and the chat log may keep nothing
  from before login. The main window shows the reason in red below AnoMech's, and every zone-in and start is refused
  with it after AnoMech's reason, through AnoMech's gates (`RunController.StartRefusal` and `RetryRefusal`,
  `ZoneControl.StartBlockedReason` and the debug send hold's `HoldBlockedReason`). `Refusal` names the current address
  and the steps: remove NoirMech in /xlplugins, remove the old address from Dalamud's custom plugin repositories,
  restart the game, add the current address and install NoirMech again. `StartBlock`, worded as the start gate's other
  reasons, names the address and points at the main window. A dev build and an install from the current address play
  exactly as before.
- Until the read `Plugin` holds `InstallSource.Unread`, a dev build's, and no test loads `Plugin`, so every test plays
  as a dev build does. `InstallSourceTests` therefore reads `Plugin.cs` for the read in its constructor: a merge that
  drops that line would leave the game on `Unread` too, and an install from the old address would play.
- `InstallSourceTests` (every case of the decision, the chat line once, at load or at the first login, the harness, and
  the reasons against README.md's address), and the refusals and their order beside AnoMech's in `RunControllerTests`,
  `RunControllerRetryTests` and `ZoneControlStartGateTests`.
- In-game checks owed: the chat line at the first login when NoirMech loads with the game, and at once when it loads
  while logged in (as the update that brings the check reloads it), and all three on an install from the old address.

## Setup memory and Rotate
- `SetupMemory` keeps the main window's setup in `setup.json` in the plugin's config folder
  (`%APPDATA%\XIVLauncher\pluginConfigs\NoirMech\`), not in upstream's `Configuration`: the Role pick by label, the
  seat Rotate last gave (below), and per scenario (by `FullName`) its region, its strat by name and its settings
  overrides as `ScenarioSettingsSync` serializes them, which leaves out the internal test pins. At load
  `MainWindow.RestoreSetup` puts back the Role pick, Rotate's seat and each scenario's region and settings, before the
  last scenario is selected again; a scenario's strat comes back by name as it is selected, and one it no longer has in
  that region leaves the region's first.
- `MainWindow.RememberSetup` runs every frame from `PreOpenCheck` and saves what changed (the settings are read every
  0.5s), and before `SelectScenario` switches scenario, so a setting changed just before is kept for its own. On
  unload and after a session it also reads every kept scenario's settings again (`SetupMemory.RememberSettings`); a
  scenario never shown has no entry, since only the shown one's settings can be changed.
- A multiplayer session overrides part of the setup, and `SetupMemory` keeps that part out of the file (`Track` tells
  it the window's session every frame): the Role pick, which a session resets, for everyone; and everything of a
  scenario for a guest, who plays the host's scenario, strat and settings. A host's region, strat and settings are
  kept as they change. When the session ends `Track` says so once, and the window puts back the kept Role pick and,
  for a guest, the selected scenario's region and strat; a guest's own settings come back through
  `MultiplayerManager`'s restore, as before.
- Every settings window reads its picks back from the overrides every frame, so a kept setup, a replay or a host's
  settings show there. Upstream's FRU P4 Crystallize Time window alone kept its "Your debuffs" pick in a field and
  showed "Random" over restored debuffs; it reads the pick back now too.
- A row's value must survive `ScenarioSettingsSync`'s plain JSON both ways: one that can't be written (upstream's
  `GlitchType`, which holds a predicate) drops the scenario's kept setup and its sync, and one that can't be read back
  is left as it is while the rest are read. NoirMech's whole phases show such a row as an enum of their
  own (TOP P2's `TopP2Glitch`, Run: Dynamis's `TopP5SigmaGlitch`) and turn it into the part's value.
- A row whose type changes under a kept name (DMU P4's `BlizzardReal`, a list in the drill and one pick in the phase) is
  lost from the setups kept before, that row alone (`ScenarioSettingsSyncTests`, `SetupMemoryTests`).
- Rotate, a Role pick: tanks alternate MT and OT and melee M1 and M2 on each local run, from the seat Auto gives;
  healers and ranged keep their job's seat. Start seats the run through a `RotatingPartyProvider` on
  `RunController.Seats`, asked again for every run started from it, so Auto-restart and Drill's fresh rolls rotate
  too; the rotation moves on as such a run starts (`RollReplay.Started`). A replay keeps the seat it played and leaves
  the rotation alone. Multiplayer seats stay the Party panel's.
- Rotate goes on across game restarts. `SetupMemory` keeps the tank or melee seat the rotation last gave
  (`SeatRotation.Last`, by its label in `RotateSeat`; a healer or ranged run after it leaves it be), and `RestoreSetup`
  hands it back to `RunController.Seats` as a seat played, so that role goes on alternating from it, on any job of the
  role. The other role starts from the seat Auto gives, even if it had a turn before the restart.
- Beside the pick the window shows the player's seat: the one the next Start gives on the current job ("You: M2"),
  or during a run that run's, with Rotate followed by the next fresh roll's ("You: MT (next OT)") unless Drill will
  play the roll again (`RollReplay.DrillReplays`). Retry plays the seat its run gave.
- The P6 Gauntlet builds its limit break plan each run from the seats and the human's client job, so a rotated tank
  or melee gets its duties by job priority against the bot beside it (a PLD: Cosmo Memory and Magic Number 1 in MT
  beside the OT PLD bot, Magic Number 2 in OT beside the MT WAR bot). Every seat Rotate gives fits the job, so the
  human presses its seat's duties itself (`TopP6GauntletLimitBreakPlanTests`).
- TEA P4's rows are kept as every scenario's are, its Final Word, alpha and beta rows among them; its internal pins
  (the parts, each part's dealing, the stack's marked pair, the crosses drawn ahead, beta's north clone and Radiant
  jumper, the Judgments' waves and Grace's targets) are not.
- An entry renamed (`ScenarioRenames.Renamed`; TOP's "P6 Gauntlet" became "P6 Alpha Omega", the fight's own name for
  the phase, at the user's ask, 2026-12-18) keeps its setup: `SetupMemory.Load` moves what was kept under the old
  `FullName` to the new one, unless the new one has its own already, and `Configuration.Upgrade` moves the last pick
  on every load, whatever `NoirMechVersion` says. An entry folded into a whole phase (`FoldedInto`: TOP's Party Synergy
  into Omega-M and Omega-F, its three P3 entries into Omega Reconfigured, its three P5 into Run: Dynamis) hands on only
  the last pick: its settings are the part's, laid out apart, so they stay where they were and the whole phase opens on
  its own. DMU's drills and DSR's four of v0.5.3.0 are folded the same way. Add an entry's old name
  whenever one is renamed or folded: `ScenarioRenamesTests` holds every old name off the menu and every new one on it.
- `SetupMemoryTests` (every catalog scenario's settings, off their defaults, survive a save and a load, a row of a
  type that names its own values, such as `Direction.N`, set to one of them; TEA P4's alpha
  and beta rows come back without its pins; what a session keeps; Rotate's seat across a restart; a setup kept under a
  renamed entry's old name) and `SeatRotationTests`.

## Four-player duties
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
- They are other kinds of instance than every ultimate (InstanceContent type 20 for Criterion, 9 for The Final Verse, 1 for the
  ultimates). `ZoneControl.IsReady` logs what the zone still lacks each time that changes, and a stay's end drops an
  InDeepDungeon condition the reload left up, which would refuse the next start.
- What their fights share beside upstream's pieces, for any fight: `Scenarios/SeatDeal.cs` (one card for each seat, every deal
  as likely as the next, picks kept), `Core/Game/Ai/AiLooks.cs` (a strat that looks at its spots again and again sends only the
  bots that have somewhere to go), `Core/Game/Ai/ClearFloor.cs` (the nearest spot clear of what is about to go off, for safe
  spots that follow from where things stand), `WalkPlan.cs` beside it (a way past areas that go off one after another, AMR
  Shishio), `WayRound.cs` there (the shortest way round the corners of a floor and what lies on it, AMT Lone Swordmaster),
  `Core/Map/JoinedRectanglesArena.cs` (a floor of joined rectangles), `Core/Game/ForcedMarch.cs` (a march the fight makes a
  player walk; TEA P4's too, and with `atItsPace` a human's client gets nowhere sooner than a bot, AAI Lala),
  `Floor.ToTheWall` (how far a rectangle's wall is), `Core/EnemyActions/UpToTheTarget.cs` (a charge that stops at its target,
  DSR's Holy Shield Bash too), `EnemyActionEffects.PushAlong` (a push the way the action runs, the same for everyone: a wind)
  and `SimOnlyStatus.Held` (a player or an enemy held where it stands beside a status whose sheet row the sim reads no hold
  from).
- `BossRoom.EdgeKills` false is a floor whose edge does less than kill; its fight then plays the edge itself.
- `BossRoomTests`, `BossRoomMoveTests`, `PartySeatsTests`, `RoleListTests`, `SeatDealTests`, `AiLooksTests`,
  and `ClearFloorTests`; the fakes load any zone
  at once, so nothing headless shows that the client opens one.
- Both kinds of duty open and load their room round the player (seen in game, 2026-12-24). In-game checks owed: Leave and a start
  after it, the floor's height for casts, markers, bots and event objects, the arena's look, the party list with four, and the menu.

## ASS Silkie
`Scenarios/Ass/Silkie/`, "Silkie", in `AssZone`'s own room (territory 1076, floor height 471, map 804, BGM 936; each UNVERIFIED
until seen in game): the whole fight from the pull to the last Total Wash in five parts (`AssSilkieParts`, Start from), on the
fight's clock from the pull. Savage's ids and timings, the medians of ten public clears. One strat, EU/NA `Party finder`
(`AssSilkiePartyFinderAi`, https://pastebin.com/htyvm36x). Party-only, no solo or multiplayer; the two soaps after the last
Total Wash and the enrage aren't played, since no clear lives to see them.
- Everything goes off by one of three colours (`AssSuds`): green all round but within 5 y, blue in a cross 10 y wide, yellow in
  four cones on the diagonals of what it comes from. `AssSilkieActions.Soaped` and `Spree` hold each colour's action after a
  soap and at Soaping Spree, `Places` where each comes from.
- `AssSilkieState` holds the live fight for the strat: Silkie, her tail and each puff's place and colour. A sweep and a soap
  give the puffs they go over her colour, the ewers' water takes any off, and a duster leaves its puff with none
  (`OnActionResolved`), so what goes off at a Spree follows from where the party stood.
- Her tail goes as its soap's duster goes off, and about 6 s after a Spree's bar starts; at the first Spree she has none, so only
  the puffs go off there.
- A soap goes at the marked player and stops there: all four share the line, the marked one at its far end. She lands where the
  marked one has got to 1.6 s later (UNVERIFIED to a few tenths), so it can still draw her, and her duster goes off from there. A
  blue one freezes a player who stands still as it hits, a green one throws the line 15 y, a yellow one leaves Forked Lightning,
  whose end is a circle round each.
- A puff changes colour with the hit: a sweep's as its hit shows, a soap's and the ewers' water's at once. A player one sweep has
  hit dies to the next.
- A tethered puff jumps 10 y toward its player and turns the way it went, so its cross or cones turn with it; two that land within
  4 y of each other wipe the party (the distance UNVERIFIED).
- A mistake that is lived through once gives a Damage Down for 30 s and fails the run, a second in the same moment kills, as at the
  Gladiator. The purple border kills nobody: it bleeds while stood on and 15 s after, and fails the run too. It shows by a map
  effect (15.5, UNVERIFIED), at once in a later start.
- She follows the tank but for her warps to the middle (30.0, 113.6) and the north (243.0). Her swings (870) come every 3.02 s.
- The strat gives fixed spots where the board does and otherwise reads the floor (`ClearFloor` over the puffs and her tail as they
  are), every half second. In the soap's line the three in front stand between her and wherever a marked human stands, and the bots
  step to and fro as a blue one comes. The others take their spots off a marked human till she lands, and go round her only then.
  Under a blue tail they finish on the board's two marked squares. From 215.5 they go with a human tank wherever it takes her. The
  last Spree's spots by the north wall have only about 1.4 y to spare, less when a player drew its puff a yalm off.
- UNVERIFIED besides: when the puffs and the ewers come and leave, what she shows as she warps, that a soap takes all four, that
  the first two soaps never go at the tank, that the four row layouts seen are all there are, how fast the green soap throws and
  from when, how wide the first two sweeps are, that a second sweep kills, what Carpet Beater asks of a tank, and that she says
  nothing (no line is known).
- Tests: `AssSilkieScenarioTests` (every cast, status and tail at its time, the puffs' colours before each Spree, each later
  start against the whole fight, one mistake at a time), `AssSilkieStateTests`, `AssSilkiePartyFinderAiTests` (the marked
  squares, and the bots beside a player who takes her somewhere odd) and the human suite `AssSilkiePartyFinderHumanTests` on
  `AssSilkieHuman` (every seat, walking or sprinting, up to half a second late, on its spots or a yalm off; every puff it can
  draw, either end of the rows). It reads the floor with geometry of its own. `HumanSeeds` (6) asks for more. Gate buckets
  `ass-silkie-human`, `ass` and `catalog-ass`.
- In-game checks owed: the room and its music, her tail's and the puffs' colours, the puffs coming and leaving, their arrows, tethers
  and jumps, the ewers and their water, the soap's marker, her warps, the purple border, and the statuses' icons.

## ASS Gladiator
`Scenarios/Ass/Gladiator/`, "Gladiator of Sil'dih", in `AssZone`'s own room (territory 1076, floor height 521, map 805, BGM 936;
each UNVERIFIED until seen in game): the whole fight from the pull to his last Flash of Steel in six parts
(`AssGladiatorParts`, Start from), on the fight's clock from the pull. Savage's ids and timings, the medians of ten public
clears. One strat, EU/NA `Party finder` (`AssGladiatorPartyFinderAi`, https://pastebin.com/htyvm36x). Party-only, no solo or
multiplayer; the enrage isn't played.
- He follows the tank but for four warps to the middle, facing north, and goes on to the next living when the tank is down. His
  swings (870) come every 3.02 s.
- A mistake that is lived through once gives a Damage Down for 30 s and fails the run (`Scenarios/Mistakes.cs`, which DSR's
  `DsrMistakes` stands on too); a second hit in the same moment kills (`JustStruck`, a status of the sim's own). Only a tank
  lives through a rush or a ring.
- Specters of Might, four times, two from the north corners and two from the south: a mirage runs past the middle by its glows
  (`RunsPast`), and its halves come from the unseen caster at its end, the back one's cast turned round. The two glow counts are
  never the same.
- Curse of the Fallen: an Echo on all four, the stack on one who is never the tank (UNVERIFIED) and the puddle on another. The
  stack is lived through alone and five puddle hits in a row too, so neither asks for anything.
- Hateful and Accursed Visage bring eight heads in one of four ways (`AssVisages.All`), the two casts never the same way. A gold
  head burns out of its face and a silver one out of its back. Every quarter has one cell no flame crosses and one that two do.
  A Fate goes stack by stack to the other colour's flame, and kills as it runs out.
- Curse of the Monument: the chains always bind tank with healer and melee with ranged and break past 25 y (UNVERIFIED); nine
  circles, the middle first, then pairs turning clockwise; the towers wipe when left empty, and Scream's vulnerability kills
  whoever soaks with it on.
- UNVERIFIED besides: when the mirages, heads and Regrets come and go, that Sculptor's Passion takes all four, what Mighty Smite
  asks of a tank, and that he says nothing (no line is known).
- The strat keeps each seat in its own quarter (tank north-west, melee north-east, healer south-west, ranged south-east). Where
  a choice is anyone's, a bot looks where the human goes and takes the other: the two mixed cells, and the two sides of a pair's
  axis at the towers. The line at Sculptor's Passion turns toward a human healer.
- Tests: `AssGladiatorScenarioTests` (every cast and status at its time, each later start against the whole fight, one mistake
  at a time), `AssGladiatorStateTests`, `AssVisagesTests` and the human suite `AssGladiatorPartyFinderHumanTests` on
  `AssGladiatorHuman` (every seat, walking or sprinting, up to half a second late, on its spots or a yalm off; the step in
  between two circles goes by the beat, a quarter second late at most). `HumanSeeds` (6) asks for more. Gate buckets
  `ass-gladiator-human`, `ass` and `catalog-ass`.
- In-game checks owed: the room and its music, the mirages' glows and their run, the ring's glows, the heads' colours and which
  way each burns, the lines from the walls, the markers, the chains, the towers and the statuses' icons.

## ASS Zeless Gah
`Scenarios/Ass/ZelessGah/`, "Shadowcaster Zeless Gah", in `AssZone.ZelessGahsRoom` (territory 1076, floor height 533, 30 by 40; seen to
open in game, its music and look not): the whole fight from the pull in six parts, the pull and the five Infern Brands
(`AssZelessGahParts`, Start from), on the fight's clock from the pull. Savage's ids and timings, the medians of ten public
clears. One strat, EU/NA `Party finder` (`AssZelessGahPartyFinderAi`, https://pastebin.com/htyvm36x, the wires in its
`.Wires.cs`). Party-only, no solo or multiplayer.
- He falls at 295.6, after two of the fifth Brand's rods, as a party that ignores its wires brings him down. The "Last wires" row plays
  them out instead, to 331.0: all eight cut, four rods, two sets of cones and a buster. The enrage isn't played.
- Portals (`AssPortal`): a pair 10 y long that turns a quarter by its arrows, orange clockwise, and then carries what stands on
  its pivot. They carry the balls of Brand 1 and the fonts of Brand 4 (the party has Forbidden Passage then), and the party itself
  in Brand 3, where only one of a half's two ends on the floor. Each player's own portal then throws it 10 y back.
- Wires (`AssWires`): orange north to south, blue west to east, cut in order, each by its number's holder. A wrong touch stuns and
  wipes 5 s later; a Flame that runs out or a holder's death wipes too. A cut leaves 8 s of Magic Vulnerability Up, which the next
  hit kills on. Which colour goes first follows from the wall the first fonts stand at.
- Rods shoot a 90 degree cone at each of their two nearest, and leave 2 s of the same vulnerability. At Banishment the outer rods'
  cones cross the whole floor, so whoever stands to the side has to stand wide: the bots leave a player a yalm of room there.
- Firesteel Strike goes at two players and throws the rest within 10 y into the fire past the wall; everyone it hits is left
  vulnerable for 12 s. Blessed Beacon goes at the same two in the same order, and somebody else who is not vulnerable has to stand
  in front of each, or a tank under its invulnerability, which lives through both.
- The bots' pairs for it are tank with melee and healer with ranged, unless the two struck are such a pair themselves: then tank
  with healer and melee with ranged. They line up on the human's bearing.
- He does not swing while he stands in the middle in the second and the third Brand (99.4 to 109.6, 152.9 to 191).
- The room's edge burns and doesn't kill (`BossRoom.EdgeKills` false, `TheEdge`). It fails the run, as does every mistake that is
  lived through (`Scenarios/Mistakes.cs`). It lights by a map effect (16.4, UNVERIFIED), at once in a later start.
- UNVERIFIED besides what the code marks: the portals' beats and when they come and go, that a wire does nothing until the
  Flames come, how near a touch is, how long a laser and a wire stun, Trespasser's Pyre, Brandfire, the wire failure and Big
  Burst as a whole (no log shows them), where he waits, that the four wire orders seen are all, that either axis can come first in
  Brand 5, how a rod about to go off lights up, and that he says nothing (no line is known).
- Tests: `AssZelessGahScenarioTests` (every cast and status at its time with both ends, each later start against the whole
  fight, one mistake at a time), `AssZelessGahStateTests`, `AssZelessGahPartyFinderAiTests` (the pairs, and the bots beside a
  player at the wall) and the human suite `AssZelessGahPartyFinderHumanTests` on `AssZelessGahHuman` (every seat, walking or
  sprinting, up to half a second late, on its spots or a yalm off where there is room; every way the balls go, every number at
  both sets of wires, every portal, every place at the strikes). It reads the arrows, the fonts and the cones with geometry of
  its own. `HumanSeeds` (6) asks for more. Gate buckets `ass-zeless-human`, `ass` and `catalog-ass`.
- In-game checks owed: the portals and their arrows, the wires' and the rods' colours and numbers, the numbers and Flames over the
  players, the lasers before and after they light, the carries and the stun, the jumps, the cones' and the fonts' omens, the
  edge's Burns, his warps and the room's music.

## AMR Shishio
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
- Both, and nothing else yet, are walked by `Core/Game/Ai/WalkPlan.cs`: a way over the floor past areas that go off one after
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

## AMR Gorai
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

## AMR Moko
`Scenarios/Amr/Moko/`, "Moko the Restless", in `AmrZone.MokosRoom` (territory 1156, map 853, BGM 974; UNVERIFIED until seen in
game): the whole fight from the pull to the last Kenki Release before the enrage in five parts (`AmrMokoParts`, Start from),
on the fight's clock from the pull. Savage's ids and timings, the medians of eighteen public clears, normal and Savage, which
run on the same times. Two `Party finder` strats on one base (`AmrMokoPartyFinderAi`, a file a mechanic): EU
(https://raidplan.io/plan/JskbCtbstgovJQu6), the default, and NA (https://pastebin.com/wZups8t2). They part at two places
alone, which wall each player takes at the shadows and at Soldiers of Death. Party-only, no solo or multiplayer; the enrage
isn't played.
- A cut covers three quarters of the floor, to the side of his facing its blade is on, its cast goes that way too, and he turns
  to that side for the next (`AmrBlade.Turn`). An orange one goes off 6 y round his feet too, a blue one everywhere but there. A
  Triple Kasumi-giri never has three cuts of one colour. The first two Triples take three different blades; in the last two the
  second is never the first again and the third is any. The first two go on from the facing he has, the last two start facing
  north.
- Fleeting and the shadows land behind their player, facing as it does at the jump, so the player's facing aims the cut.
  Fleeting never has its blade behind and a shadow's first is always ahead. The first cut waits for the turn from the way it
  jumped to that facing (1.11 s and 0.0041 s a degree), a set of shadows together for the one that turns most, and the
  shadows' second comes 3.12 s after it (`AmrMokoState.FirstCutLandsAt`, which the strats and the human read).
- Two shadows of a set that land within 6 y of each other are tied together, stay after their second cut and wipe the party
  with a Kenki Release of their own. The bots land theirs about 7 y apart at Soldiers of Death.
- The two pairs of Explosions leave one corner each, the second straight across north to south. One of the supports and one of
  the DPS has a Pyre beside the Flame all four have, and either debuff goes first.
- Clearout reaches 27 y, wider than its sheet row (22): what is left is a lens at each of the two walls between the claws. An
  edge goes at the two nearest or the two farthest from the middle and binds them for 3 s, so they stand through a shadow's
  first cut where they baited it.
- Upwell's four lines come in any of 24 orders and send five waves 5 y wide out both ways. The bots know the order from the
  start and walk a path worked out once (`BetweenTheWaves`); the human suite's player goes only by the lines that glow. No
  wave starts beyond the wall, so a row has one outward and five inward, 32 in all.
- Soldiers of Death: an archer by the east or the west wall shoots the far corner of its row, one by the north or the south
  wall the corner beside it, and one the middle; the one that is blue is never the middle's. The two walls away from the blue
  circle's corner stay clear. Nobody takes a Damage Down on purpose in either strat. The bots wait on the same sides every time
  until the second blades show.
- A mistake that is lived through once gives a Damage Down for 30 s and fails the run, a second in the same moment kills, as
  at ASS's bosses (`Scenarios/Mistakes.cs`), but not a tank (UNVERIFIED in Savage). A second Flame, Pyre or edge kills it too.
- EU's board gives a rule for the second set of the first Shadow-twin alone (supports west or north, DPS east or south, melees
  adjust); the bots play it at both. The adjusting ones are the tank and the melee, when both supports or both DPS are
  tethered.
- The floor changes by a map effect as the first Kenki Release goes off (16.70, UNVERIFIED), at once in a later start.
- UNVERIFIED besides what the code marks: which slot each blue line has, that nothing is sent as the lines leave, the
  soldiers' marks on the floor (left out), what Lateral Slice asks of a tank, that shadows that touch wipe at the first
  Shadow-twin too (only their tether was seen there), and that he says nothing (no line is known). His Bind is another row of
  the same name (564), since the fight's own holds nobody in the sim.
- Tests: `AmrMokoScenarioTests` (every cast and status at its time for both strats, the cuts that wait for a turn, each later
  start against the whole fight, one mistake at a time), `AmrMokoStateTests`, `AmrMokoPartyFinderAiTests` (each strat's walls,
  how far apart the shadows land, and that no bot gives away a side early) and the human suite
  `AmrMokoPartyFinderHumanTests` on `AmrMokoHuman` (both strats, every seat, walking or sprinting, up to half a second late,
  on its spots or a yalm off where there is room; every corner, blade, pair of shadows, order of lines and archer). It works
  out what is clear with geometry of its own. `HumanSeeds` (6) asks for more. Gate buckets `amr-moko-human`, `amr` and
  `catalog-amr`.
- In-game checks owed: the room and its music, his blades and his swords' colours, the shadows, the claws and the archers
  coming and leaving, the lines on the floor and which one glows, the tethers, the katanas of an edge, the jumps, and the
  statuses' icons.

## AAI Ketuduke
`Scenarios/Aai/Ketuduke/`, "Ketuduke", in `AaiZone.KetudukesRoom` (territory 1180, 40 by 40, map 875, BGM 991; UNVERIFIED until
seen in game): the whole fight from the pull to his last Tidal Roar before the enrage in eight parts (`AaiKetudukeParts`, Start
from), on the fight's clock from the pull. Savage's ids and timings, the medians of sixteen public clears, normal and Savage,
which run on the same times. Two `Party finder` strats on one base (`AaiKetudukePartyFinderAi`): EU
(https://materiaraiding.com/dungeon/aai), the default, and NA (https://pastebin.com/RRSG6YAK). They part at Blowing Bubbles and
the snakes alone. Party-only, no solo or multiplayer; the enrage isn't played.
- Fluke Gale, twice (`AaiGale`): the first wind blows east or west over two quarters across from each other, the second north or
  south over the other two, 20 y each. Four crystals burn the row or column they lie along where the winds leave them, so what
  lies in a wind has to be read a move ahead. Both supports are in bubbles and go with the winds and both DPS are bound, or the
  other way round, and the last round is always the opposite of the first, its Hydro too. Four layouts of crystals for either pair
  of quarters. Every crystal lying across faces west but one, at (-5, 15) in the last layout with the north-west's wind first, which
  faces east in every clear that had it.
- Blowing Bubbles (`AaiBlownBubbles`): sixteen bubbles cross the floor, four from each wall, in one of two patterns that mirror
  each other, while six puddles go down where each stood and a stack and a spread go off among them, in either order. Each strat
  walks steps worked out for the rows as measured. EU's is the "constant flex": the DPS alone change sides, whichever comes first,
  and stack with the other support, tank with melee and healer with ranged. NA's tank and melee go round one way and its ranged
  and healer the other, and tank stacks with ranged and healer with melee.
- A bubble that touches a player holds it for a second and carries it past the wall, which kills. What it does is UNVERIFIED, and
  so is how near a touch is, 3.5 y here: in sixteen clears players stood that far off a blown bubble and further without being
  taken and none nearer, and the free bubble took its rider from 3.47 y. Its hold ends with the carry, so with God mode on whoever
  it took can walk back in.
- Strewn Bubbles and Twintides, twice: four rows go off and then the other four, under a near and a far tide in either order, and
  every row lies there for 10.7 s first, so all eight are down before any goes off. The bots stand north and south on the line down
  the middle, a step to its clear side. The last tides come the other way round from the first unless picked: UNVERIFIED, seen so
  in the four clears that showed both.
- The snakes (`AaiSnakes`): two of the four in bubbles and two players too. A snake turns to the nearest as its bar starts and
  lashes that way, its bar on itself: one in a bubble kills who is in one too, one on the floor who isn't, so each player takes a
  snake of the other kind. The logs name a player as the target of these bars, as they do for others whose packet names the caster.
  EU's take their turns clockwise
  from north in the order tank, healer, melee, ranged; NA's tank and ranged go clockwise from north, healer and melee the other
  way round from the west, tank and melee changing when tank and ranged share a debuff. Before it they spread clockwise of their
  snake, and look at the player from 170 to 175: one who goes counter-clockwise of its own, as a quarter of the parties did, takes
  them all round with it.
- Angry Seas: everyone within 5 y of the line down the middle dies and the rest are thrown 12 y off it. With the stack first the
  pairs stay by the line on their knockback immunity, with the spread first they let it throw them.
- Fluke Typhoon (`AaiOrbs`): two orbs of four cross the room on the wind, and so does whoever steps into the free bubble, to the
  tower nobody walks to. The towers show with the bubbles on the orbs (UNVERIFIED). The ranged rides from the east and the healer
  from the west. A bubble nobody took goes as the nets do
  (UNVERIFIED when: it was ridden in every clear).
- He waits 1.1 s before he runs at the tank, glides to the middle at 21.61 facing the way he goes, and stands there from then on,
  turning with the tank. His swings are one clear's whole chain, on the fight's clock by the casts around each: medians over
  clears that swung different chains leave gaps no fight has. The last four are the shared steps that chain had yet to reach. He
  swings only with the tank in reach, so the bots' tank misses some of them.
- A mistake that is lived through (a crystal, an orb, a puddle, a row, a tide) leaves Magic Vulnerability Up, a Damage Down for 30 s
  and fails the run (`Scenarios/Mistakes.cs`); the next magic hit under it kills, a stack or a spread's own 1.96 s of it too.
- Whoever is bound or in a bubble also carries `SimOnlyStatus.Held`, since the sheet rows of both hold nobody in the sim.
- What a hit does shows as long after it goes off as measured, by action. The far tide's 0.6 s and the first circle's 0.97 s are
  UNVERIFIED, since only the near tide was seen to hit anyone.
- UNVERIFIED besides what the code marks: that nobody else but the two bubbled gets Fluke Gale's stacks, that the layouts and
  patterns seen are all there are, how the crystals, orbs and snakes ride a wind, the animations, where the EU board puts anyone
  at the crystals beyond the halves (its sheet is a picture without an address), and that he says nothing (no line is known).
- Tests: `AaiKetudukeScenarioTests` (every cast, hit and status at its time, his walk, each later start against the whole fight,
  one mistake at a time), `AaiKetudukeStateTests`, `AaiKetudukePartyFinderAiTests` (each strat's snakes and which side of them
  they spread on, the pairs and the spreads among the bubbles) and the human suite `AaiKetudukePartyFinderHumanTests` on
  `AaiKetudukeHuman` (both strats, every seat, walking or sprinting, up to half a second late, on its spots or a yalm off where
  there is room; every gale, pattern, tide, pair of snakes, side of its snake and side of the orbs). It works out what is clear
  with geometry of its own but for the walk among the bubbles, which it takes from its strat, at most half a yalm off when it is
  half a second late. `HumanSeeds` (6) asks for more. Gate buckets `aai-ketuduke-human`, `aai` and `catalog-aai`.
- In-game checks owed: the room and its music, that a bound or bubbled player really can't move and can again after, the winds'
  signs, the crystals and the orbs landing, riding and bursting, the blowers and their bubbles, the rows, the snakes and which are
  in bubbles, the free bubble's ride, the towers' looks, his tides, that Angry Seas' omen covers the whole room from north to
  south, and the statuses' icons.

## AAI Lala
`Scenarios/Aai/Lala/`, "Lala", in `AaiZone.LalasRoom` (territory 1180, floor height -300, 40 by 40 in 25 tiles; seen to open in
game, its music and look not): the whole fight from the pull to her last Inferno Theorem before the enrage in six parts
(`AaiLalaParts`, Start from), on the fight's clock from the pull. Savage's ids and timings, the medians of nine public clears.
Two `Party finder` strats on one base (`AaiLalaPartyFinderAi`, Planar Tactics and Symmetric Surge in its `.Surges.cs`): EU, the
default, off the "Lumpen Cheat Sheet v1.2" (a picture, no public address known), and NA (https://pastebin.com/RRSG6YAK). They
part at Symmetric Surge alone: who stands by the golems, and that NA's tank and melee drop their circles by the tiles they
turned blue where the golems burn the first row. Party-only, no solo or multiplayer; the enrage isn't played.
- A turning sign (`AaiLalaSign`): five quarters end one on with its arrow, three end one against it. Hers turns the quarter
  Arcane Blight leaves, a player's the side that is Unseen (before Targeted Light) or its march. The count comes first, as a
  status, and the arrow later: with Arcane Blight's bar over her, 5 to 6 s after the count over a player.
- The signs besides: a stack marker on both 5.1 s ahead of each pair of stacks, one on all at Arcane Point and at Explosive
  Theorem, one on the tank at Strategic Strike, tethers to her through Targeted Light, and a mark over each player after each
  Radiance and Targeted Light for whether its Unseen side took it.
- An Unseen side has to face the orb, or the middle at Targeted Light, within 45 degrees. The other three take a Damage Down. The
  status's param (663 to 666) draws the side on the player.
- To the middle she stands 0.4 s, runs there in 0.55 s facing the way she runs, and turns north 2.1 s on.
- Runs of pulses go tile by tile, two at a time (`AaiLalaRuns`): an Arcane Array's never touch the middle line, and the orbs
  and cubes on their tiles go off 0.17 s after the pulse that reaches them. A bright arrow lies where a run starts and a dim one
  wherever it turns, each the way of the next tile: two and four at an array, two and one at Arcane Plot (the dim ones at Spatial
  Tactics are UNVERIFIED).
- Planar Tactics: mines on eight of the nine inner tiles, 1, 2, 2 and 3 to set off by the march, 24 y in 6 s. One too many goes
  off as a Massive Explosion on its tile and wipes, and so does a stack left when its holder goes down. Everyone marches at one
  speed, since the order the mines go in hangs on it: the human's client, which walks a forced approach at 6 y/s, follows a
  mark that goes at the march's 4 (`atItsPace`). At 6 it reached a mine of the three's first.
- Spatial Tactics: the orb hits everyone and each cube its cross, 1 to 4 hits to take. One too many is a Damage Down, one left
  wipes (UNVERIFIED).
- Symmetric Surge: the pulses and Powerful Light, under each player, leave their tiles blue, which kill 2 s on until 239.0. The
  stacks are always on both DPS.
- Arcane Blight and the pulses kill. Any other mistake is lived through once with a Damage Down for 30 s and fails the run, a
  second in the same moment kills, as at ASS's bosses (`Scenarios/Mistakes.cs`), and so does one with a stack's or Powerful
  Light's Magic Vulnerability Up still on.
- Strategic Strike's three hits (0.6 to 0.7 s after the bar) are played as one, and it asks 25% of a tank.
- The bots look where a player goes: whether it starts Planar Tactics on the strat's routes or on their mirror image over the
  gap's diagonal, which they then all take; which of the two that set off two mines goes beside the one; which of the four
  tiles it stands on at Symmetric Surge (its partner takes the other of that half); which side of the tile it drops its circle
  on, which its partner copies; and where it stands for the last stack, where its partner comes to it.
- UNVERIFIED besides what the code marks: that the duty's track starts with the pull; the tiles' slots (13 to 37, row by row
  from the north-west), the edge's (38, shown at 11.2, at once in a later start) and all their beats; when the orbs, cubes and
  golems come (the arrows' time is known, and the first two are taken to come with them) and when any of the four goes; when the
  tethers go; how rarely the last orb goes off a beat early (1 in 12) and that either run has it as often; that the layouts seen
  are all there are; that a mine going down, Aero II, Telluric Theorem and a Spatial hit too many are lived through; that Alpha
  running out with a stack left wipes, and which explosion a stack of Beta left brings; that the edge kills; and that she says
  nothing (no line is known).
- Tests: `AaiLalaScenarioTests` (every cast, status and head marker at its time, each later start against the whole fight, one
  mistake at a time), `AaiLalaStateTests`, `AaiLalaPartyFinderAiTests` (each strat's tiles, and the bots beside a player who
  takes another's, its circle's other side or the mirrored routes) and the human suite `AaiLalaPartyFinderHumanTests` on
  `AaiLalaHuman` (both strats, every seat, walking or sprinting, up to half a second late, on its spots or a yalm off where
  there is room, its side up to 35 degrees off; every side, sign, count of mines and hits, corner, row and tile, in the tile's
  middle or to either side of it, its circle on either side, on either set of routes). It works out what is clear with geometry
  of its own. `HumanSeeds` (6) asks for more. Gate buckets `aai-lala-human`, `aai` and `catalog-aai`.
- In-game checks owed: the room and its music, the tiles' looks (the mines, the blue ones, the edge), the turning arrows over
  her and over players, the stack, spread, Arcane Point and buster markers, the marks for a side taken right or wrong, the
  tethers, the Unseen statuses' icons, the arrows, orbs, cubes and golems, the omens, her run to the middle, and the march:
  whether the status makes the client walk by itself, and how the paced walk looks and feels.

## AAI Statice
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
- Shocking Abandon asks a tank for 37% mitigation (`AbandonMitigation`): it is about 210k bare on 132k.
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

## AMT Darya
`Scenarios/Amt/Darya/`, "Darya the Sea-maid", in `AmtZone.DaryasRoom` (territory 1317, floor height -29.5, 40 by 40 in 25
tiles; UNVERIFIED until seen in game): the whole fight from the pull to the last Piercing Plunge before the enrage in seven
parts (`AmtDaryaParts`, Start from), on the fight's clock from the pull. Its ids and timings, the medians of 44 public
pulls, ten of them read whole. One strat, EU/NA `Party finder` (`AmtDaryaPartyFinderAi`, https://pastebin.com/DpQmtAJC, a part
to a file). Party-only, no solo or multiplayer; the enrage isn't played.
- She looks north from the middle through most of it, and to her tank only from the swings that `SheLooks` names. With her tank
  down she turns to her next. A swing kills whoever isn't a tank, as at every other fight here, which is a simplification: in
  the fight they mostly live through one.
- Familiar Call (`AmtDaryaWave`): two rows and two columns of animals for each lane wave, two bombs or chickens facing each
  other on one axis for each cone wave. Echoed Serenade shows the order by one icon over her each, a VFX on her (`ShowVfx`) from
  half a second into the bar and every 2 s, and Echoed Reprise plays the same animals again with no icon, on other lanes. After
  Aqua Spear the lanes go round in one cycle, outer, inner, middle, and the fourth wave is the first again; the Reprise never
  starts where the Serenade did.
- Alluring Order: a march by each player's own arrow, 18 y in 3 s, and a Tidalspout on two of the four, for exactly two each:
  with one, three or four in it, it kills all but a tank. The first ends in the two corners Swimming in the Air left dry, clear
  of its puddles by under a yalm; the second in the rings of Sunken Treasure, whose cracked bubble goes off with them and the
  whole one 6.5 s later. She turns to a random wall before the first, from which the strat counts the corners.
- Ceaseless Current: a row and a column of water from one corner, five times a tile on, with Cross Current on the marked
  player's row and column and Surging Current's two pairs of quarters between them. The second pair, which comes on the heels
  of the cross, kills all but a tank.
- Aqua Spear: nine tiles of hers, both diagonals, and one of each player's stay deadly until the last Surging Current. Whoever
  steps on one dies (UNVERIFIED: from when, and when they go). Eight tiles are left to put the four on, so that each keeps
  three clear in a corner.
- Sea Shackles: Near Shore's two have to stand 10 y apart, Far Shore's two within 5 (UNVERIFIED: 3.8 y was in order and nobody
  was seen farther off). The game's names read the other way round from what they ask. Out of order it hurts both every 1.2 s
  from 286.31 and leaves Damage Down. When one of a pair falls, the other is hurt once and is free.
- A mistake that is lived through once gives a Damage Down for 30 s and fails the run, a second in the same moment kills, as at
  ASS's bosses (`Scenarios/Mistakes.cs`), and so does a hit within the 2 s of vulnerability most hits leave. A ring is such a
  mistake, so two at once kill, and one on top of a Tidalspout.
- The marches go at 6 y/s, the pace a forced approach has by itself (`ForcedMarch`), so a human's client gets there as a bot
  does.
- The bots look where a player goes: which quarter it takes at the first call, which way its arrow points at both marches,
  which of the eight tiles it puts its own on (the other three lay theirs out round it), and which side it sets off to with its
  shackle. A player near or behind the middle is read by its arrow alone, once it stands still, and its partner ends within 3.5
  y of where that leads. The tile is looked at again as it goes: if it isn't the one the player seemed to go for, a bot whose
  cross would share a row or column with the player's crosses a tile farther out. Far Shore's other one stays with a player
  from the shackles to the end, by her too, and the others wait at the rings' axis for it to choose one, until 297.5. A player
  tied by Near Shore is read as east or west only (it has to stand on one of those sides).
- UNVERIFIED besides what the code marks: the icons over her and the cracks of the rings and bubbles (from the notes alone),
  that the animals, rings and bubbles come as the bar ends and not a second later, that the duty's track starts with the pull,
  that the edge shows by no map effect, that the layouts and orders seen are all there are, what Piercing Plunge and her swings
  ask of a tank, and that she says nothing (no line is known).
- Tests: `AmtDaryaScenarioTests` (every cast, hit, status, marker, tether and move at its time, each later start against the
  whole fight, every area from just inside and just outside, one mistake at a time, and what a player God mode keeps up is left
  with), `AmtDaryaStateTests`, `AmtDaryaPartyFinderAiTests` (the bots beside a player who takes another's place) and the human
  suite `AmtDaryaPartyFinderHumanTests` on `AmtDaryaHuman` (every seat, walking or sprinting, up to half a second late, on its
  spots or a yalm off where there is room; every quarter, arrow, mark, corner, ring, tile, lane and shackle; marching from
  behind the middle, stepping over to its tile late, staying by her with Far Shore, in either ring). It works out what is clear
  with geometry of its own. `HumanSeeds` (6) asks for more. Gate buckets `amt-darya-human`, `amt` and `catalog-amt`.
- In-game checks owed: the room and its music, the icons over her, the animals' looks and their coming and going, the arrows'
  statuses and whether the march's status makes the client walk by itself, the puddles, rings and bubbles and which one is
  cracked, the deadly tiles' look, the walls' omens, the tethers and the statuses' icons.

## AMT Lone Swordmaster
`Scenarios/Amt/Swordmaster/`, "Lone Swordmaster", in `AmtZone.SwordmastersRoom` (territory 1317, 40 by 40; UNVERIFIED until
seen in game): the whole fight from the pull to the last Malefic Quartering before the enrage in six parts
(`AmtSwordmasterParts`, Start from), on the fight's clock from the pull. Its ids and timings, the medians of 43 public
pulls. One strat, EU/NA `Party finder` (`AmtSwordmasterPartyFinderAi`, https://pastebin.com/DpQmtAJC, a file for the floor,
the Quarterings and the player beside the bots). Party-only, no solo or multiplayer; the enrage isn't played.
- A Malefic side is a compass side, whichever way its player faces (`AmtSides`, statuses 4773 to 4787, one for each set of
  sides). A hit comes from the side it travels from, not from where its caster stands (`AmtSwordmasterActions.ComesFrom`), and
  one from a shut side kills whoever is under no invulnerability, and leaves a Damage Down on whoever is. An open side takes
  it for nothing.
- Near and Far from Heaven, three times: a jump on the Prey, one sword for it alone or two for two of them, then a circle and
  a ring on the first and the second mark. A hit leaves its player vulnerable, and nobody lives through a second one. Whoever
  shares the Prey's one sword dies with a Damage Down and the Prey is left clean; one alone under two dies too.
- Unyielding Will (`AmtBentLine`) runs along a row or a column to the joint beside its player and from there at the player, so
  the last leg comes from another side than the first, by a sword of its own that comes up at the joint (`Bent.LastSword`).
  Within 1.7 y of the lane there is no last leg, and the tether from the joint to its player is gone while it stands there.
- Quartering 1 leaves each player one side, two players to each of two. Whoever has a line is tethered from its open side too,
  and hands the tether to the other with that side. Quartering 2 leaves two across from each other, 3 two next to each other,
  all four different, of which a tether then shuts one, and 4 leaves one, all four different. The last shuts all.
  With each hit of Malefic Portent comes the Malefic Influence that shuts the side its tether was on.
- The lava leaves the middle and a cubby at each wall from 120.9 to 225.2 (`AmtFloors.InTheLava`) and kills at once. It is an
  event object's beat (`Beat.LavaRises`, `Beat.LavaSinks`). At Quartering 2 a line and a small sword run down each cubby, and
  each player needs one of its own; one whose line comes from one of its open sides has one cubby alone.
- Four waves of small swords cross the middle in Quartering 3, two over every spot, and only one over a cubby, where the last
  is taken with the one side left. Four of large ones cross it in Quartering 4, two over every spot, one of which a rock has
  to stop (`IsInARocksShadow`, 1.8 y to each side of its middle, all the way behind it). Each four stand at the walls 7 s before
  they hit, so the next show before the last have gone off. Of a set's first four the two along his first cones come 1.9 s
  ahead of the others.
- A Lash of Light takes 3% of a rock's health and a large sword 12%, so that the last wave breaks the two that stand
  (`WearTheRocksDown`). An arm of the last stars over a rock breaks it at once. Its fire goes with it.
- His cones, Echoes, wounds and rocks leave a Damage Down for 30 s when lived through once, which fails the run, and kill at
  the second in the same moment, but not a tank, as at ASS's bosses (`Scenarios/Mistakes.cs`). The largest rock kills a tank
  within 15 y and the others within 24, which takes in the middle.
- Maw of the Wolf goes at any one of them, a roll for each of the two (`AmtSwordmasterState.MawsAt`), and he turns to that one
  as the bar begins. His Fangs all go at the healer, whom the sign over him names (What a hit shows before it lands).
- A bond screams as it runs out, and at whoever is left of it as soon as the other falls.
- He stands 1.1 s after the pull before he runs, glides to the middle before each set of cones and onto whom he jumps at, and
  turns to the tank as the next bar starts, but holds his facing through it. For his cones, Waiting Wounds and Malefic
  Alignment, all from the middle, he turns toward the tank but no further than 32 degrees off north, and the last Quartering
  he casts due north (`TurnNorthward`).
- The bots look where a player goes: the whole layout of Near and Far turns round with it, and it can take any tile at Silent
  Eight, either wall and either cubby at Quartering 2 and either corner with its bond. At Quartering 1 they take its tether
  however near him it holds it, and then keep clear of wherever along the row it bends its line. They walk the lava, the heat
  and the rocks by `WayRound` and past the Plummets by `WalkPlan`, planned anew as more rocks show.
- They set off for the next swords about 2 s after the last have gone off, and wait out the heat before they run for the last
  wave's cubby, since a player's can lie at its mouth (`WayRound` walks into a hole that its goal lies in).
- Two walks leave next to no time to spare: back from Silent Eight's tiles, about 0.3 s on foot, and from between a star's
  arms right across to the last Waiting Wounds. The human suite goes by the beat at both.
- UNVERIFIED besides what the code marks: where the smaller Plummets fall (no log shows it; they lie as the notes have them,
  in one of two ways), when the first four small swords come up, that a rock's fire goes with it, what the edge shows, and that
  he says nothing (no line is known).
- Tests: `AmtSwordmasterScenarioTests` (every cast, hit, status, marker and tether at its time, his moves and facings, each
  later start against the whole fight, who each attack hits and spares, one mistake at a time, a player in God mode),
  `AmtSwordmasterStateTests`, `AmtSwordmasterPartyFinderAiTests` (where the strat puts each at every puzzle, and what the bots
  do beside a player who takes the other place), `JoinedRectanglesArenaTests`, `WayRoundTests` and the human suite
  `AmtSwordmasterPartyFinderHumanTests` on `AmtSwordmasterHuman` (every seat, walking or sprinting, up to half a second late,
  on its spots or a yalm off where there is room, either way round, its line bent anywhere along the row and its heat dropped
  14 to 18 y deep; every mark, side, line, cubby, corner and bond). It works out what is clear with geometry of its own.
  `HumanSeeds` (6) asks for more. Gate buckets `amt-swordmaster-human`, `amt` and `catalog-amt`.
- In-game checks owed: the room and its music, the lava and its edges, the swords, the joints and their lines, the statuses'
  icons and the signs a hit shows, the tethers and their sides, his glides, the heat, the rocks and their fires, and the
  bonds.

## AMT Pari
`Scenarios/Amt/Pari/`, "Pari of Plenty", in `AmtZone.ParisRoom` (territory 1317, floor height -54, 40 by 40 in 16 tiles;
UNVERIFIED until seen in game): the whole fight from the pull to the last Spurning Flames before the enrage in seven parts
(`AmtPariParts`, Start from), on the fight's clock from the pull. Its ids and timings, the medians of public clears. Two
EU/NA strats on one base (`AmtPariPartyFinderAi`, https://pastebin.com/DpQmtAJC, a file a group of mechanics): `Party finder,
Braindead`, the default, and `Party finder, corner puddles`, which part at Spurning Flames alone (the walk past the stains and
the ends of the chains), each with a waymark preset of its own. Party-only, no solo or multiplayer; the enrage isn't played.
- She goes from place to place by a warp or on her carpet, a slide of 0.4 or 0.28 s after she turns the way she goes. A strip
  of fire runs from the side of the arm that glows, and a carpet's ride burns everything on that side of its way.
- Fireflight's stack goes at the healer, at any other with the healer down, and takes three to live through. The Wheel's spread
  turns with its clear corner: looking in from it the healer is on the left and the melee on the right.
- A cut of half the floor goes in front of her or behind her while she keeps her facing, north, south, north and south for a
  set of four, by the sign over her for each. The half changes once a set (`AmtChange`).
- Four Long Nights: near and far come twice each and never swap back and forth (`AmtBaits`). Fell Firework leaves the
  resistance that kills on a second one, so it is somebody else every time, and Fire Well needs the other three together. The
  well lands first and leaves a vulnerability, so whoever stands in both dies of the bait, a tank too; the baiter and anybody
  else in the bait alone live. The bots go by tank, melee, ranged, healer for the near ones and the other way round for the
  far ones, and leave a bait to a player who goes for it out of turn.
- Pari's Curse: the ice always hides under the middle carpet, and the carpets fly three times to spots of their own
  (`AmtShuffle.All`, twelve ways, which each fix the clone's arm and the two fires too). Three tiles stay clear of the clone's
  half and of the fires, two of them iced. Either both Solitudes burn or the stack with one Solitude; whoever burns needs the
  ice and whoever doesn't is hurt by it, and a curse of fire that runs out kills.
- Spurning Flames: four waves of four stains on tiles that leave two walls' middles clear one after the other (`AmtStains`),
  and four pairs of pillars, 10 y round where their player stood as the bar began. The chains tie a tank with any of the other
  three (`AmtChained`) and break once the two are 35 y further apart than they stood as they came.
- A bauble lights up by a timeline and gets its status 0.4 s later. A rug's two ends lie there a second before the line
  between them.
- Doubling: she is gone from 237.26 to 255.43, untargetable and out of sight but the same actor (What a hit shows before it
  lands). Each clone takes a player of its own, all four as near to theirs as can be, so the walls the party stands by decide
  who has which. It goes from its wall by where its player stood as the bar began, and its half, on the side of its arm, unlike
  her own rides burns past that player and off the floor (`AmtWall.RidesTo`, 40 y). The board's rule (`Towers`): a player with a
  clone that is about to move takes the tower in the quarter on that clone's arm and stands to that side in it, steps across
  once the spot is locked, and the two others take what is left. A tower's hit and a cut come 0.7 s apart, and both kill all
  but a tank; an empty tower wipes.
- The last Kindled Flame: the bots share it near and far, as parties play it. The document has the supports left and the DPS
  right looking in, the tank and the melee trading for both flames on one side; beside a player who stands so they do that.
- A mistake that is lived through once gives a Damage Down for 30 s and fails the run (`Scenarios/Mistakes.cs`). Any two hits
  within a second kill all but a tank. A strip, ride, cut, cross or Sun Circlet leaves its mark for about 3 s (`StruckHard`)
  against another of them and against a full spread or stack, but not against Fire Well, Fell Firework or a tower. Any hit
  within the 2 s of vulnerability that a player's own fire leaves kills a tank too; a cut and Fireflight's stack leave none.
  A stain kills outright, but not a tank. The edge of the floor kills from 17.5 s on.
- What goes off in order comes in order: the baubles of Charmed Flight set by set and Doubling's two clones that move first
  ahead of the others, 0.2 s apart (UNVERIFIED).
- The bots look where a player goes: which of four spots it takes, which side of her it stands on for the cuts, which iced
  tile, which tower and which end of a chain, as long as the rest can still be played from there. One on its way somewhere
  counts by the spot it has come nearer to since it set off, not by the one it passes (`SpotItGoesTo`). Bots with chains walk
  round the pillars that still burn (`RoundThePillars`), and the tank is back in her reach between them before she swings at
  226 s.
- UNVERIFIED besides what the code marks: that the duty's track starts with the pull, that the edge shows by no map effect,
  that the layouts and shuffles seen are all there are, what Fire of Victory and her swings ask of a tank, and that she says
  nothing (no line is known).
- Tests: `AmtPariScenarioTests` (every cast, hit, status, marker, tether, swing and move at its time for both strats, each
  later start against the whole fight, every area from just inside and just outside, one mistake at a time, and what a player
  God mode keeps up is left with), `AmtPariStateTests`, `AmtPariPartyFinderAiTests` (who baits, who takes which tile, tower
  and end, and the bots beside a player who takes another's) and the human suite `AmtPariPartyFinderHumanTests` on
  `AmtPariHuman` (both strats, every seat, walking or sprinting, up to half a second late, on its spots or a yalm off where
  there is room, and laid out the other way round; every ride, wheel, set of cuts and baits, shuffle and curse, set of stains,
  pair of clones, set of towers and bauble, and the last Kindled Flame left and right too). It works out what is clear with
  geometry of its own. `HumanSeeds` (6) asks for more. Gate buckets `amt-pari-human`, `amt` and `catalog-amt`.
- In-game checks owed: the room and its music, her arms' glows and the signs over her, the carpets, the ice under one and how
  long a flight takes, the rugs between the walls, the baubles' lights and their crosses, the stains and the pillars, the
  letters and the chains, the clones coming and leaving, the towers, and the statuses' icons.

## TFV Quantum 40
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

## The fight so far
Whatever follows a fight by its actors, a plugin the player runs beside NoirMech, starts at the pull, so it saw nothing in a run
that starts on a later phase. `Core/Game/FightSoFar.cs` shows it what the phases before would have left (the user's ask,
2026-12-24, for TEA and TOP first and then for every fight), and it then takes up the phase the run starts in.
- Each phase before is a `PhaseBefore`: its bosses' stand-ins turn targetable, the pull's for half a second and every later one's
  for a tenth, do what the phase waits for (`Acts`: a bar called off, an action performed on nobody, a status, a change of
  targetable), and leave as they did (`Leaving`: gone on the last point of health, dead, or there to the end). Each step sets the
  next going, so no frame holds two. A fight's phases are its `<Family>FightSoFar.cs`, or in the scenario where there is little
  to say (UWU, DMU).
- Which phases wait for what follows from how the fight tells its phases apart: most by a boss gone, some by casts and hits
  (TEA's Limit Cut, TOP's Blue Screen, DSR's dragons, UCoB's rebirth, FRU's Junction). An `Acts` list is as long as that takes,
  about 3.5 s at most (DSR P7).
- The stand-ins have no model, no name and no place on the enemy list, and stand 60 y beneath the floor. The sim reads nothing of
  them. A performed action has a hit clip alone for its animation (`ShowsNothing`), so nothing of it is seen or heard. DSR P7 also
  sends the director's step for the Dragon King, as the fight does.
- `Again` is the scenario's own actor for a boss the fight sees again (Ifrit in UWU P4), out of reach until its turn; `Second`
  spawns a boss's own actor only once the client has its stand-in, and `Beneath` keeps the stand-in under it (Kefka in DMU P3,
  Nael in UCoB P3), since the first of a kind is taken for the boss. He comes 0.1 s or more into the run then, so what is due
  of him before that has to wait for him (`unsaid` in DMU P3). The phase's own bosses that end the phase before (TEA P3's
  robots, TOP P3's two Omegas, TOP P4's Omega, UWU P4's Titan) show their last point of health with it and are healed.
- Played from every whole phase's own start but the pull's, bar three, and at UWU P4's Suppression, where the fight turns a phase
  too. The three: TOP P6 (what TOP P5 asks takes longer than Cosmo Memory's bar and a debuff on the party), and FRU P4 and UCoB
  P4, which open in the middle of a longer phase. DSR P2 needs nothing. A later part of a phase (Start from) shows none of it:
  the follower would count from the phase's start by the casts of the boss the player is looking at.
- `Throughout`, one there from the pull to the end (TOP's eye), keeps beneath the scenario's own of its kind, so a scenario that
  spawns one ticks its `FightSoFar`: the eye's laser in TOP P2 and P5 is otherwise read from the middle of the arena.
- What it asks of the sim: TOP P4's Omega turns targetable about 1 s into the run rather than at once, 2 s before he shuts
  down, and FRU P3 starts 2.5 s
  before Ultimate Relativity's cast rather than 1, with that bar begun and called off once just before it, in place of Hell's
  Judgment.
- `FightSoFarTests` holds the order, the steps, the acts, the health, the leaving and which starts play it.
- In-game checks owed: that nothing of the stand-ins shows and no key or click targets the one that stands for the half second,
  that the client counts it as targetable by then, that `ShowHealth` reaches the client, that a performed action shows, sounds
  and logs nothing (UNVERIFIED: the animation taken from the header's own field), and FRU P3's bar.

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

## Limit breaks' lock
Whoever uses a limit break, bot or human, stands still and does nothing else through its cast bar and the animation lock
after it, in every fight. `LimitBreakLock.Seconds` holds the locks by action; they start as the bar ends:

| Limit break 3 | bar | lock | in all |
|---|---|---|---|
| healer | 2.0 s | 8.1 s | 10.1 s |
| caster | 4.5 s | 8.1 s | 12.6 s |
| melee, physical ranged | 4.5 s | 3.7 s | 8.2 s |
| tank | none | 3.86 s | 3.86 s |

- Limit breaks 1 and 2: tank 1.93 and 3.86 s, melee 3.86 and 3.86, caster 3.1 and 5.1, healer 2.1 and 5.13, physical
  ranged 3.1 and 3.1. The ACT logs, public clears and akhmorning's table agree on every limit break 3; not every 1 and 2
  was seen, and those stand on the table.
- `SimCharacter.HoldForLimitBreak` is the hold. A held bot's walk waits and sets off as the hold ends, and a Sprint it was
  told to press waits with it (`SimPartyNpc`). A forced move still takes it along, and death lets go.
- Who starts it: `PartyLimitBreakCast` for a press the run makes (the bar and the lock; a cancelled bar lets go),
  `SimPartyNpc.UseAction` for a tank's from a strat, and `ScenarioSession` for a human's, from the resolve on, since their
  own client plays the bar (the host's from `IUserActions.Acted`, a peer's from `SimParty.ActedElsewhere`).
- What ends it early: a pause lets the player walk and keeps the rest of the lock for the resume (`SimPlayer.BeginHalt`),
  the freeze after a death lets every human go for good (one heard from a peer in it holds nobody), and a run's end lets
  everyone go, which the host tells its peers before the end goes out. A start and the way back to the inn also clear the
  client's own `ActionManager.AnimationLock`, which a limit break's resolve sets and which would outlast the run
  (`ResetHandler`, `ZoneControl`'s `RestoreClientCounters`).
- The client is told too: the resolve carries the lock, and 0x48's third parameter is the lock in tenths of a second less
  one (UNVERIFIED for limit breaks 1 and 2 but the tanks'). UNVERIFIED whether the client roots its player through a limit
  break's lock by itself, so the hold sets the conditions `SimPlayer` sets for a lock.
- A strat must not need a seat elsewhere before its lock is over. A new press is timed by the table, and a test that walks a
  human or reads a bot's spot asks `HeldByLimitBreak` first.
- `LimitBreakLockTests`: each lock, the walk and the Sprint that wait, the forced move, death, a cancelled bar and a human's
  own press.
- In-game checks owed: a bot's animation playing out where it stands.

## TOP P1
`Scenarios/Top/P1Omega/`, "Omega", in NoirMech's `TopZone.P1` phase (weather 77 UNVERIFIED, BGM 962), first under TOP:
from the pull to Omega's leaving for P2, Program Loop, Pantokrator and both Wave Cannon Kyrios. One strat, EU
`[LPDU] Light PF` (`TopP1OmegaLpduAi`, with `.ProgramLoop.cs` and `.Pantokrator.cs`), from the LPDU raidplan
7gDX3dkkPX1kO9u2 with the guides for what it leaves out. Party-only, no solo or multiplayer. Built and tested in the
cloud only. Reworked in December 2026 against the user's own list of what looked wrong, the user's logs and two clear
videos.
- Script and check: no health or enmity. Omega waits at (0, -10) facing south, walks to the middle at the pull and
  leaves on the fight's clock (117.03: untargetable, a warp-out and the arena's pieces changing, the look in game
  unconfirmed); Atomic Ray, the enrage, isn't played. His swings (31741) come where the logs show them, before Program
  Loop and twice after it, at his target within his reach (3.5 y past both hitboxes, UNVERIFIED). He turns with his
  target only up to his last swing (19.7) and again from Program Loop's end (58.8) to Pantokrator's bar (63.84), and
  keeps his facing otherwise.
- The clock runs from the pull (`TopP1OmegaParts`, Start from: Program Loop 0, Pantokrator 61.8, Wave Cannon 101.0);
  the times are the medians of the user's logs. Program Loop's bar 10.53, the numbers 15.27 (In Line and a Looper,
  16/25/34/43 s); round k's towers show at 18.81, 27.89, 36.84 and 45.87, each round after the first about 0.8 s before
  the round before it goes off, and go off at 28.68, 37.71, 46.70 and 55.70, two on the 12.37 y ring, both from one set
  (14/104/194/284 or 76/166/256/346), a round's pair 90 or 180 apart, and each of the eight spots once. Two rolled seats
  are tethered at 20.58, a tether passes to whoever stands in its line, and each round's Blaster (15 y) goes off on
  whoever holds one at 28.78, 37.74, 46.70 and 55.66. A tower sees only those who still carry their Looper: its soak
  ends the Looper and leaves Twice-come Ruin, whoever has already soaked theirs stands in another unharmed and doesn't
  count for it, and a tower with no Looper in it wipes the party (Obliteration). A Looper that runs out kills, and so
  does a second Ruin.
- Pantokrator: its bar 63.84 with Omega's line, his form 69.30 (model state 5, its look UNVERIFIED), numbers again
  68.84. The #k take the missile and the #(k+2) the beam that go off at 80.94, 86.93, 92.92 and 98.92 (a beam's line,
  50 x 6 from the middle, needs 3, nobody may stand in two, and a missile's target in one dies). Two opposite Flame
  Thrower cones (30 degrees either side, UNVERIFIED) from the middle every 2 s from 70.96, each pair 30 degrees on from
  the last, starting on a multiple of 30 degrees from his facing, and deciding 3.7 s after its bar starts: the first
  pair's omen shows with its bar, each later one's 2 s in (`FlameShowsAfter`), as the pair before goes off, so one pair
  shows at a time. A Ballistic Impact puddle under everyone every 2 s from 78.49, ten sets. A tank lives through one
  flame or puddle with a Damage Down (2911). Wave Cannon Kyrios: markers on three non-tanks at 102.62, lines at 107.64,
  the other three at 111.62 / 116.65; five Diffuse Wave Cannon cones (60 degrees either side, UNVERIFIED) at the two
  farthest from Omega from 107.64, which kill a non-tank and a human tank without its invulnerability (`MinMit(1)`, so
  asked only with "Require tank mitigation" and "Resolve your own actions" on).
- Rolls (`TopP1OmegaState`), each from a fork of its own: both numberings, the tower pairs, the two first tethers, the
  flames' start and turn, the first Wave Cannon's three. Settings: Start from, each seat's Program Loop and Pantokrator
  number (at most two a number) and the flames' turn; internal pins for tests (`TowerPairs`, `ProgramLoopPin`,
  `TethersGoTo`, `PantokratorPin`, `FlameThrowerStart`, `WaveCannonFirst`).
- A later start puts Omega up targetable, facing north, with the arena's piece in place and, at Pantokrator, the last
  round's Twice-come Ruin and Blaster's HP Penalty on their holders for what is left of them.
- The strat walks each bot every frame to its spot (`Want`, which the tests read) and never moves the human's seat:
  - the pull: the main tank at waymark 3, so the melee have their positionals, and everyone else at C, as the logs' parties, until both
    first tethers are on the #3s (about 21 s; at the latest 23.6);
  - Program Loop: towers by LPDU's priority (M1, M2, MT, OT, R1, R2, H1, H2; the higher of a pair clockwise from
    north). The #3s step in to the boss and take the first tethers off whoever got them. A holder stands on his hitbox
    ring (11.6 y), goes out to the edge (18.5 y) 2.4 s before its Blaster on a free cardinal, so the others pass behind
    it, and comes back in to the ring until the next pair takes the tether. The next takers come through the middle, and
    the idle pair stands between two towers or beside the nearer. Nobody walks through a tether's line: a bot goes round
    the ring the way no tether crosses, or behind its holder;
  - after it the main tank stands north at (0, -8), so Omega faces north for Pantokrator;
  - Pantokrator's two groups (MT M1 R1 H1 and OT M2 R2 H2; of two with one number in a group the tank flexes before the
    melee before the ranged) follow the flames round on opposite sides, group one from the side nearer
    north, or the east when the first flames lie north and south, the missiles' targets running ahead of theirs;
  - Wave Cannon: both tanks 15 y out in the north, at 358 and 2 degrees, take all five pairs of Diffuse cones, each
    under its own invulnerability from 106.9, on every tank job alike. A tank seat on a job with none presses as a
    warrior (MT) or paladin (OT). The rest fan out round Omega's south.
  Every spot and time the plan and the logs don't give is an UNVERIFIED pick.
- Tests: `TopP1OmegaScenarioTests` (each rule, one mistake at a time, every flame start and turn, every deal of the
  eight tower spots, both tanks on every tank job through the cones), and the human suite `TopP1OmegaLpduHumanTests`
  on `TopP1OmegaHuman`: a human in every seat with every number through Program Loop (up to a second late, and holding
  its tether at the wall, up to 19.7 y out, where the bots pass level with it), through Pantokrator and the Wave
  Cannons, and through the whole phase (up to half a second late, but its missile's run, which goes by the beat: a
  quarter second at most, since half a second behind it the puddles catch the runner), walking or sprinting, on its
  spots or a yalm off them; nobody may die. `HumanSeeds` (4) asks for more. Change bot movement only with it green.
  Gate buckets `p1-loop-human`, `p1-pantokrator-human`, `p1-whole-human` and `p1` (`-Phase P1`).
- In-game checks owed: the weather and track, Omega drawn without a layout id, his walk in at the pull, his form through
  Pantokrator and his warp-out, the arena's pieces changing at the end, the towers' EObjs and their timers (and how a
  tower looks with only an already-soaked player in it), the tethers and their passes, the missiles' and beams'
  statuses, one pair of flames showing at a time, the puddles, the Wave Cannon markers and lines, the Diffuse cones, his
  lines and swings, and the menu's order.

## TOP P2 Omega-M and Omega-F
`Scenarios/Top/P2OmegaMF/`, "Omega-M and Omega-F" (the fight's name for the phase), in upstream's `TopZone.P2` phase,
first under TOP: the whole phase from 4 s before Firewall's cast (Omega-M's line, both Omegas unseen) to Omega-M's base
leaving after Cosmo Memory, in three parts (`TopP2OmegaMFParts`, Start from) on the phase's clock: Firewall (0), Party
Synergy (24.65, 2 s before its own run) and Limitless Synergy (70.3, 2 s before Synthetic Shield). The user's ask
(2026-12-18): one entry a phase. Upstream's Party Synergy entry is off the menu (`ScenarioRenames.FoldedInto`), its files,
NA strat and tests kept. One strat, EU `[LPDU] Light PF`; party-only, no solo or multiplayer.
- Firewall (the logs and public clears, within 0.2 s): Omega-M's line 0.61, both warp in side by side 3 y either side of
  the middle at 1.73, facing south, and turn targetable at 2.80; Firewall's two bars 4.00, their forms 6.59, the Packet
  Filters 7.75 (only shown: F on the four who stood nearer Omega-M at 6.99 and M on the other four); at 9.13 Omega-M
  turns to the main tank and Omega-F to the off tank; the Solar Rays 10.16, each a 5 y tank buster
  round its Omega's target with Magic Vulnerability Up for 4 s, so a non-tank in one dies, and a tank in both;
  their swings 19.79, 22.82 and 25.85.
- Party Synergy is upstream's scenario's `Play`, from 26.65 (its own clock's zero; its bosses' casts 1.88 s later) to
  63.15, on the run's two Omegas, with the scenario's first strat (NoirMech's `[LPDU] BPOG/GOPB`) and its settings rows,
  rolled from a fork of its own (`"top-p2-party-synergy"`).
- Party Synergy's Optical Laser comes from the eye's own side: upstream stood its unseen caster across from the eye
  (one line in upstream's scenario).
- Limitless Synergy, from the logs and a clear's video. At 63.15 each tank keeps the form it had: Omega-F's base, now in
  Omega-M's form, walks after the main tank and Omega-M's base, in Omega-F's, stands on the off tank. Synthetic Shield
  72.33 and the raised shield 77.42 on the one in Omega-M's form; Omega-F's line 78.29; five clones spawned hidden 22 y
  out (past the rim) at 78.40 and warped in at 86.75: Bladedance's pair on opposite intercardinals, the arrow's, the
  shield's and the meteor's on three of the twelve multiples of 30 degrees; Limitless Synergy's bars 78.60; the Packet
  Filters off 83.58. At 86.75 the one in Omega-M's form takes the middle facing south, his shield with him, for Passage
  of Arms (88.60), and the one in Omega-F's stands behind him at A, 10 y north, facing south, invincible from 88.53, on
  Laser Shower's 60 s bar (88.62, only shown and cut as she leaves: the enrage isn't played).
  - The Bladedance tethers (84, passable) 88.81 on two rolled seats, tanks too, the cones 97.03 from each clone at
    whoever holds its tether then (45 degrees either side; a tank buster with Physical Vulnerability Up, lethal to anyone
    else in it, so a non-tank holder dies and so does a tank holding both), the clones striking with them.
  - Sagittarius Arrow 88.99: it takes its line from its clone through where one rolled player stands as its bar starts
    and keeps it, 100 x 10; its strip shows 5 s into the 8 s bar, and it kills everyone in it. Nothing shields from it,
    the middle and Passage of Arms included.
  - The meteors' markers 102.86 on three (their hits at 111.01 harm nobody); Beyond Defense 103.07, which at 108.16
    jumps on one of the two players closest to the shield clone (rolled) and lands 5.5 y short of them 0.67 s later
    (upstream's `TopActions.BeyondDefense`, as P5 Delta plays it); Pile Pitch 111.31, upstream's stack on one of the two
    closest to the landed clone (which of them UNVERIFIED, rolled).
  - Omega-F's base leaves 113.59 to 116.27; Cosmo Memory's bars 114.95 from two clones 14 y north and its hit 120.02
    from an unseen Optical Unit 45 y north (harmless); Omega-M's base leaves at 139.16 (UNVERIFIED: the party's doing),
    where the run ends.
- Rolls: the State draws from a fork of its own (`"top-p2-limitless-synergy"`), each roll whether or not it is forced:
  Bladedance's quarter, the arrow's, shield's and meteor's twelfths, the tether's two holders (by the
  "Bladedance tether" rows, tanks too), whether Beyond Defense jumps on the nearer or the farther of the two closest, the
  three meteor targets, whom the arrow is aimed at, and which of the two Pile Pitch goes at. A later start rolls as a whole run does. Internal pins: `Parts`, `BladedanceQuarter`, `CloneTwelfths`,
  `BladedanceHolders`, `BeyondDefenseOnTheFarther`, `MeteorTargets`, `ArrowGoesAt`, `PilePitchOnTheFarther`, Party Synergy's `NewNorthA/B` and `AttackDirection`.
- A later start: at Party Synergy both Omegas stand seen in their own forms on their tanks with the Packet Filters on;
  at Limitless Synergy both in the middle, Omega-M's base in Omega-F's form on the off tank and Omega-F's base in
  Omega-M's walking after the main tank, the Packet Filters on; the strat puts the party where its last beat before the
  start sent them.
- The strat (`TopP2OmegaMFLpduAi`, the LPDU strats post and toolbox 502396712985961's steps 14 to 22, its spots the
  logs' medians): Firewall spots by seat, the same on every tank job; 63.5 the tanks on the bosses in the middle and
  the party behind at C; 82.5 all eight stacked at C, (0, 5.5), where the arrow is baited; from 89.0, every 0.25 s to
  96.5, the main tank fetches the northern clone's tether and the off tank the southern's, sprinting to 1.6 y in front
  of its holder, then out to 19 y, about 27 degrees clockwise past its clone; a tank that loses its tether fetches it
  again, the bot tank takes the other clone's when a human tank runs out with its own, and one that holds both waits
  for the other. The two angles are picked together (14 to 54 degrees), so that both tanks stand 6.5 y off the arrow's
  line and the party has a spot clear of it and of both cones; a human tank out with its tether is taken where it
  stands. From 95.0, every 0.25 s, the other six step to the spot nearest the middle 5.7 y off the arrow's line and
  clear of both cones; 98.0 the middle (r 0.8); from 99.0 the tanks bait Beyond Defense 6.9 y toward the shield clone,
  4.2 y either side, a bot taking the side a human tank isn't on; from 108.2 the jumped tank (Twice Come Ruin) sprints
  10 y aside on its own side and 2 y back, and the other to the stack; 112.5 north for Cosmo Memory, 122.0 under
  Omega-M. Party Synergy's strat dodges Staff and Sword at the two sides of the middle, 11 y out, and stacks 16.2 y
  out on Mid Glitch, both as the logs have them.
- Tests: `TopP2OmegaMFTests` (both Omegas through the phase, the opening the same on every tank job, each Solar Ray on
  its tank alone, Omega-M on the middle facing south with Omega-F behind him at A, Limitless Synergy finding only whom
  it must, every Bladedance quarter with every arrow twelfth with bots alone, a player that stays at C and one in the
  middle dying to the arrow, its line and when it shows, a non-tank in a Solar Ray, a bystander in a cone, an off tank
  that never fetches its tether, a player beside the jumped tank, a player by the landed shield clone, a jumped tank
  that stays, each later start's opening cast and rolls, the tether rows and their conflicts), and the human suite
  `TopP2OmegaMFLpduHumanTests` on `TopP2OmegaMFHuman`, from Limitless Synergy's start: a human in every seat, holding
  a tether from the start or not, walking or sprinting, up to half a second late, on its spots or a yalm off them, and
  either tank on either side of the shield clone with the jump and Pile Pitch on either of the two closest, or holding
  its tether 20 or 40 degrees past its clone, or keeping the tether it was dealt from the other tank's clone; nobody
  may die. `HumanSeeds` (6) asks for more. Change bot movement only with it green (gate bucket `p2-human`). Upstream's
  Party Synergy suites hold its part. The soak filter is `FullyQualifiedName~ScenarioCatalogTests&Name~Omega-M`.
- In-game checks owed: both Omegas' warp-in facing south and their line, the Solar Rays' markers, the hand-over into
  Party Synergy and out of it, the eye's laser coming out of the eye, Omega-M's shield drawn facing south with Omega-F
  behind him on her bar, the clones' warp-ins from past the rim and their strikes, the tethers, the arrow's strip 5 s in,
  the shield clone's leap, Cosmo Memory's clones and hit, both Omegas' leaving, the music, and a start at each part.

## TOP P3
`Scenarios/Top/P3Intermission/`, `Scenarios/Top/P3HelloWorld/` and `Scenarios/Top/P3Monitors/` in the
`TopZone.P3` phase. Their ids are in `TopP3Constants.cs`. Values nobody has measured (weather, rot contact
radius, the void zone's radius and spawn args) are marked UNVERIFIED there; tune them in that one place.
- The arena is the dark floor (79) but for Hello World, which plays under purple beams (176): it turns about 3.7 s after
  Hello World hits and back about 1.8 s after Critical Error does, both read off videos to about a second, so a start from
  the Monitors never turns.
- Intermission runs from the end of P2 until Omega turns targetable: Wave Repeater rings, Colossal Blow arms
  (the set that warps in first goes off first; the State rolls three left and three right arms onto random
  spots, so a set can be all one kind, which changes only how an arm looks and warps in), Sniper Cannon spreads
  and stacks (their 19s statuses run out 0.1s before both go off), and the void zone, shown from 5.46s after the
  first Wave Repeater's cast until its model changes 21.4s after it (when it stops killing is UNVERIFIED). Omega
  stays unseen until his show 6.05s after that cast, when the fight's last merge action plays it. P2's two Omegas
  stand where P2 leaves them (Omega-M's base 10y north, Omega-F's in the middle, both Superfluid and at rest) and
  play the merge from that cast: Omega-M's and Omega-F's at it, Omega-M's hide 3.03s after it. Every
  mistake kills on the spot with a reason; the first ring's deaths show 0.6s after its bar (UNVERIFIED), ahead of
  the void zone in the same circle. Its one strat has an Automarkers On/Off setting (default On); it lives in the
  overrides and the State, and only `TopP3IntermissionLpduAi` reads it, to add signs (up from 9.65s, as the debuffs
  land, off at 28.35s, as the cannons go off; Automarks, below): both settings put everyone
  on the same spots. Change bot movement only with `TopP3IntermissionLpduHumanTests` and
  `TopP3IntermissionLpduMarginTests` green.
- Hello World tracks each player's debuffs itself (pairs rotating through defamation, remote tether, stack and
  local tether; rots spreading on contact; Debuggers as immunity) and decides every kill with a death
  explanation. Its stacks and defamations leave Magic Vulnerability Up (0.96s) and Critical Error 1s, as the Intermission's
  Sniper Cannons leave 1.96s; the towers and a tether's break leave none. Fixed events are absolute time literals in
  `Run`, except the tower debuffs, which `ResolveSet`
  schedules `TowerDebuffDelay` after each resolve for that set's soakers; expiries that depend on play run from
  `IScenario.Tick`.
- Each set's four towers stand 14y out, each colour's two side by side, on the cardinals or on the
  intercardinals. The State rolls each set's layout (the bearing between the two defamation-colour towers) from
  all eight directions, each equally often (how often the game picks each is UNVERIFIED). The Towers setting
  (Auto, Cardinals, Intercardinals) picks the ring, and Tower layout's Same every set repeats the first set's. A
  tower's debuff lands 0.62s after it goes off and runs 10s; Latent Defect runs 27s from Hello World's hit, so
  whoever no defamation cleansed dies at 32s.
- Both regression tethers break at 9y, the remote one past it and the local one inside it, from the moment they
  go live. Standing on its stack partners, where the strat's slideshow takes the pass, the remote pair would be
  about 10.5y apart and break its tether. So it takes its rots 1.3y inside its stacks, toward each other, and
  stands 7.9y apart until its pop. No source gives that spot (UNVERIFIED), and it reaches the rot only while
  `RotContactRadius` (1.5y, UNVERIFIED) stays over 1.3y. A bot walks to a pass's spot exactly, without the 0.3y
  jitter, so it stays within the rot's reach. Upstream's `SimTether` ends itself when an end dies (`TetherEnded`), so
  a tether goes with a death, as Hello World's regressions already do.
- Its bots (`TopP3HelloWorldLpduAi` with the `TopP3HelloWorldTraffic` planner) rest only on LPDU strat spots and
  that remote pass. Every spot is placed from the set's layout, so they play both rings alike; only the loose
  spread before the first towers and the Monitors line-up stand fixed in the arena. They plan each walk round
  everyone's live positions and debuffs, give the human more room than each other (`HumanSwapClearance`), step
  aside for it, and hold their spots through each resolve. The bots-only soak can't see human conflicts, so change
  bot movement only with `TopP3HelloWorldLpduHumanTests` green: it scripts the player's seat through every kit,
  seat, walking style and reaction delay, on layouts from all eight directions. Like a player, it walks round a
  soaker holding its tower spot in its way, unless it takes the guides' lanes.
- Monitors: Omega's monitor hits every player on its half of the arena, however many (nobody when the half is
  empty, UNVERIFIED). He faces north for it (six public clears), so east is his right. Each player's monitor
  hits 2 random players on its side (`CharacterFind.OnSideN`, as P5 does), filling up with random others when
  fewer stand there. Bots aim theirs by turning after they arrive. The run starts at Critical Error's cast, as
  the fight's lead-in does: bots stack west of Omega, line up on the west arc once it resolves, and hold the
  line until the monitors appear at 19.4s. With Automarkers On its strat marks from 19.85s: Bind 1-3 on the monitor
  players and Attack 1-5 on the rest, each in line-up order; the signs come off at 29.7s, as the monitors fire.
- Automarks (`Core/Game/Ai/Automarks.cs`) plays a strat's signs as a raid's automarker does (the user's ask, 2026-12-25,
  after Lemegeton's TOP automarkers): they go up one at a time, the first within 0.35s of the debuffs it reads landing and
  each next 0.1 to 0.35s after, in the order the strat hands them, and all come off as those debuffs go. Its delays come
  from a stream of their own, so signs move no roll. The LPDU strats of P3 and P5 use it; `AiManager.Automarker`, which
  puts them all up at once and leaves them, stays for the others. A test reads the signs a run sent with `SignLog`.

## TOP P3 Omega Reconfigured
`Scenarios/Top/P3OmegaReconfigured/`, "Omega Reconfigured" (the fight's name for the phase), in the `TopZone.P3`
phase, after Omega-M and Omega-F: the whole phase, from the end of P2 to the Monitors' end, in three parts
(`TopP3OmegaReconfiguredParts`, Start from), on the phase's clock from the end of P2: the Intermission (0), Hello World
(36.45, its cast) and the Monitors (141.9, as Hello World's own clock reaches its Critical Error). The user's ask
(2026-12-18): one entry a phase, as TEA's, FRU's, UWU's and UCoB's are. The three standalone entries are off the menu,
their files and tests kept (`ScenarioRun` builds a scenario the catalog lacks). One strat, EU `[LPDU] Light PF`;
party-only, no solo or multiplayer.
- Each part is its own scenario's `Play`, on that scenario's own clock, with its only strat and its own settings rows
  (drawn under the part's name), rolled from a fork of the run's stream (`"top-p3-intermission"`,
  `"top-p3-hello-world"`, `"top-p3-monitors"`), so a later start rolls its part as a whole run does.
- In a whole run Hello World takes up the intermission's Omega and the Monitors Hello World's, whose Critical Error
  they open with, facing south until his teleport 1.3 s before the monitors' bar turns him north; the
  intermission's helpers leave as Hello World begins, which spawns its own, and Hello World's swings stop as the
  Monitors begin. A later start spawns its own Omega, as the part's own scenario does.
- The intermission's arm sets warp out a second after their blows (UNVERIFIED), so they don't stand on into Hello
  World.
- Music: P2's track (963) plays on, 137.2 s in as the phase starts, until P3's (950) comes in at 12.25, as Omega-M goes. A
  later start has it as far in as the fight does by then, less the 1.45 s the client takes to bring a track up
  (`PhaseMusic.ClientsDelay`, from one clear's sound). UNVERIFIED: that the client takes that long over our own change
  of track too.
- Each part's bot movement is still held by its own suites (the Intermission's, Hello World's and the Monitors' human
  and margin tests); `TopP3OmegaReconfiguredTests` holds the hand-overs (one Omega casting each part's opening at its
  time, its swings at the main tank across both, a later start's roll and its own Omega, the helpers leaving). The soak
  filter is `FullyQualifiedName~ScenarioCatalogTests&Name~Omega&Name~Reconfigured`.
- In-game checks owed: Omega shown through both hand-overs, the intermission's arms and helpers going, and a start at
  each part.

## TOP P4
`Scenarios/Top/P4BlueScreen/` in the `TopZone.P4` phase: the whole phase, from Omega as P3 leaves him, shutting down, to
the Blue Screen, with no Start from (the user's ask, 2026-12-25). Its ids are in `TopP4Constants.cs` (it reuses P3's Omega
and Wave Repeater ids); unmeasured values and rules are marked UNVERIFIED there and in the scenario.
- Before the Wave Cannons: Omega faces the main tank, targetable, until he shuts down at 3s on his last point of health
  (his line, 31559, model state 4). He is back at 10.1s in full health, targetable and with Infinite Limit (his line,
  31610, model state 0x0B), and takes the middle facing north at 18.3s.
- The arena opens on P3's floor (79) and turns at 7.5s to the phase's own (89: a pale purple floor lit with circuits,
  static outside), seen in game to match a clear. The shell round the arena (map effect slot 0x14) fades in at 5s and out
  at 67.1s. BGM 950 carries on from P3 and stops at 65.1s. In the fight it is anywhere from 157.7
  to 170.1 s in as this phase starts, since P3 ends on Omega's health; the sim starts it at 159.5 s
  (the user's word, 2026-12-25: normal).
- The Wave Cannon cast is at 19.5s. Three rounds: each aims a line from the centre at every player; just after, each
  player's beam fires from the centre toward where that player stands then, so it can leave the aimed line; the repeats
  resolve down the aimed lines 5.3s after the aim, then the two line stacks toward their marked players; Wave
  Repeater rings run through rounds 2 and 3. In the fight the beams fire 0.53-0.54s after the aim in every round;
  the sim aims round 1 at 24.5s, 0.08s early, and fires its beams at 25.1s. Rounds 2 and 3 are timed from one pull:
  aims at 34.78 and 45.03s, each landing with one of Omega's visuals (32534, then 31619 with the second Wave
  Repeater's cast), beams at 35.32 and 45.56s, line stacks at 40.21 and 50.46s, the second Wave Repeater's rings at
  52.15, 54.2 and 56.25s. The repeats cast from the aim, but their orange lines only flash, 4.4-4.8s into the cast
  (`P4Duration.RepeatOmenDelay`, UNVERIFIED; past 4.55s a pause would hide them).
- The stack marker is the animation of an instant action (22393) on its target: a ring there and a beam to it from its
  caster, a pooled helper in the middle, as in the fight. The phase opens on 60 actors, more than the client makes in
  20 frames, so until 2026-12-25 its last helpers were never there and neither the markers nor the line stacks showed
  (Sent before a spawn lands).
- The melee limit break 3: the gauge is full as he shuts down, and one has to land on him from his return (10.1s) until
  the Blue Screen's bar ends (57.1 to 65.1s), or the Blue Screen wipes the party at 66.2s (UNVERIFIED, since no clear shows
  him left with health). The first melee's bot presses it at 10.5s, or the second's by the settings; a human on it
  presses their own, with a reason if they don't. A seat on a job with no melee limit break has the run press it, as does
  a human's with "Resolve your own actions" off.
  `TopP6LimitBreaks` holds the gauge, which fills again over 409s from his return, and hears the presses.
- Every mistake kills on the spot with a reason: two beams or a repeat line, both line stacks, a line stack with
  fewer than 4 unless only tanks are in it (UNVERIFIED), a ring band, or the arena edge. A player dead since the
  aim fires no beam, and a dead marker fires no line stack.
- The markers are rolled per set. The settings force or forbid a marker per seat per set (at most 2 Yes and 6 No
  in a set), and a row per set puts both markers in one light party (forcing the strat's flex) or one in each. A
  row on Auto rolls like the seat rows alone, and no row changes another set's roll.
- One strat, EU `[LPDU] Light PF`; no solo or multiplayer. The bots hit Omega 6y out on the bearings of their first spots
  until 19s. Their spot radii (13.5 / 11 / 13 / 11 / 10.5)
  and the 20° stack-2 bearing in `TopP4BlueScreenLpduAi` are UNVERIFIED. Change bot movement only with
  `TopP4BlueScreenLpduHumanTests` and `TopP4BlueScreenLpduMarginTests` green. `TopP4BlueScreenRebootTests` holds what comes
  before and after the Wave Cannons, and the limit break.
- In-game checks owed: Omega's shutdown and return, the shell's fade, the limit break by hand and the Blue Screen.

## TOP P5 Delta
Upstream's `Scenarios/Top/P5Delta/` with NoirMech's EU strat in front; tests pass upstream's as `NaStrat = 1`.
Upstream's Tuufless strat (`TopP5DeltaTuuflessAi`, a subclass of its Standard) is third and inherits Standard's NA
group, the automarkers and the eye's turn; `TopP5DeltaLpduAiTests` holds the order.
- Inner pairs: in each colour the only tether pair holding a healer lines up inner. A tie (both pairs or
  neither) keeps the roll's inner pair, so the bots' pick is random and a human follows them. A seat that forced
  an inner or outer band in a colour (Close/Far Inner/Outer; Beyond Defence = Yes counts as Close Inner) hands
  that colour to the roll (the State's `CloseInnerOuterForced` / `FarInnerOuterForced`); Any choices and the
  Monitor and Hello World requests (which become Close any) force nothing. `SeatTethers` seats inner and outer
  requests before Any ones, so an Any seat can't take a forced band's slots.
- The monitor and both Hello World tethers only go to the four close seats. When seats refusing them (Monitor or
  Hello World = No, or the other Hello tether's request) would fill the close four, `TopP5DeltaCloseJobs` swaps
  seats that asked for no band between the close and far slots until every job has a taker, drawing from the
  roll only then, and Validate flags settings no seating can honour.
- Beyond Defence = No is not a request: when both members of the pair the rule puts inner refused, one of them
  still takes Beyond Defense, because the scenario honours a refusal only while one of the two closest can take
  it.
- N/S inside a pair is the roll's (even slot north), since the sources disagree. The inner pair swaps N/S when
  its N member's fist matches the outer N member's, compared by role.
- Blue variant B: the inner blues stretch 13y apart, pop as the tethers go live (28.1s) and drop onto the outer
  blues; the outer blues break walking out to the NW/SW arms. Upstream's strat is variant A.
- The eye spawns on any cardinal, each a quarter of the time (how often the game picks each is UNVERIFIED).
  - E and W: the scenario turns the beetle, the Final, the eye unit and the arm units a quarter
    (`NorthSouth.Turn`), and both strats turn their moves with them.
  - S keeps upstream's `Mul`. The scenario negates the beetle's, the Final's and the eye unit's spawns with it (a
    half turn) but mirrors the arm units east to west, which lands them on the same six spots. Upstream's strat
    mirrors x and multiplies its side flips by `Mul`.
  - `TopP5DeltaLpduAi` writes its spots with the eye north and turns them by the eye's bearing
    (`IAiPositions.Rotate`), picking the arms by their bearing in that frame.
  - The E/W eye MapEffect slots (3 and 7, P2's scheme) are UNVERIFIED. `TopP5DeltaEyeTests` checks each eye's
    spawns, hit areas and replay.
- The moves follow the fight's cues rather than upstream's timings. The line-up goes at 11s, about a second after
  the tethers appear, so a human in a healer tie sees the bots' pick long before the fists (18.25s).
- With Automarkers On both strats mark just after the Hello World debuffs land (LPDU's from 10.65s, one after the other, as
  TOP P3's Automarks does): a Triangle on Near World and a Cross (the + marker) on Distant World. They come off at 54.5s,
  once those debuffs have gone off.
- The forced-band flags, Automarkers and the eye's `EffectIndex` travel in `TopP5DeltaAiReplayStateMessage`, so
  a peer's replay decides the same way. Upstream's `4bb8b6c`, on its `mp-host-driven-bots` branch and not on
  `master`, removes that replay layer: if a release brings it, drop those fields with it, and rework the tests that
  read `LastState`.
- UNVERIFIED: the 10y tether break distance (P3 uses 9 both ways; the 13y stretch pops under both), the Swivel
  Cannon's apex on the beetle, and Omega-M's facing relative to the eye. Omega-M keeps its absolute facings for
  every eye (north at spawn, south at 28.2s, north at 54s), and no mechanic reads them.
- No source gives these spots, in the eye frame as `TopP5DeltaLpduAi` writes them: the unsafe inner green's wait
  (-9.6, -3.4), the green staging (0, ±12) / (9, ±10), the outer greens' walk-together (±4, -0.5), the Beyond
  Defense target's spot 13y toward the Final from its stack spot, and the opening and end clumps (upstream's).
- Not wanted: a kill for moving at the fist snapshot, keeping the Hello holders on different blue pairs, and
  renaming the settings' Close/Far.
- Change bot movement only with `TopP5DeltaLpduHumanTests` and `TopP5DeltaLpduMarginTests` green.

## TOP P5 Omega
Upstream's `Scenarios/Top/P5Omega/` with NoirMech's EU strat in front; tests pass upstream's as `NaStrat = 1`.
- `TopP5OmegaLpduAi` is upstream's strat written out again with its two Hello World layouts moved onto the user's
  strategy board (its OMEGA pt 1 and pt 2 panels), and with the tether takers fetching the Blaster tethers (below).
  Everything else is upstream's: the moves and their times, arrival times and jitters, the assignment lists, the marks,
  the opening clump and both Omega dodges.
- Its marks go up as soon as they are known and come off once they are spent (Automarks, TOP P3): the first set at 9.8s,
  as Run: ****mi*'s bar ends and Omega swings at the tank (the user's ask, 2026-12-25), the second at 42.1s, as the first
  Hello World goes off, and none after 59.6s. So the second Hello World's order is dealt at 41.9s from the stacks as they
  will be; when a monitor or a Hello World goes to somebody else, it is dealt again at 46s from the stacks as they are,
  and the marks with it at 47s.
- First Hello World: Distant World stands south, (0.2, 10) for the monitors firing west and mirrored for east,
  where upstream's stands north. That reflects upstream's layout north to south, with monitors 1 and 2, jumps 1
  and 4 and jumps 2 and 3 trading places, so it resolves the same: the far jumps now go to jump 1 and then jump 4
  (upstream's: 4, then 1), and the 0.2 still keeps the holder off the monitors' half.
- Second Hello World: upstream's spots mirrored across the beetle's line. With the beetle north: Near (0, 10),
  Distant (-10, 0), tethers 1 (9.5, -16.5) and 2 (-9.5, -16.5), jumps (19, 0), (4, 19), (-4, 19), (-19, 0). Every
  jump goes to the nearest or farthest member, and the tether takers still pick up the passable Blaster tethers
  in the middle at 48s, so the mirror resolves as upstream's spots do.
- The takers also fetch a Blaster tether a non-taker still holds. A tether passes only to someone within 0.5y of its
  line and ahead of its holder, so a holder more than about 0.6y off the beetle's axis keeps it, and Blaster on a
  non-taker wipes the party.
  - Every 0.25s from 48.25 to 56.75, a tether on a non-taker gets a fetcher unless a free taker stands in its line or
    is walking into it. The fetcher is the free bot taker (never the player's own seat) with the shortest fetch plus
    walk to its rim spot. It heads 1.5y in front of the holder toward the beetle (halfway when the holder is within 3y
    of it), aimed where the holder will be up to 2s on and kept within 19.95y of the middle (the arena kills beyond
    20y), and sprints from more than 5y.
  - The gather lasts until upstream's 53s walk-out, which runs after that time's fetch. Until then a bot holder counts
    only once it stands on its gather spot; a human or remote player counts wherever it is.
  - The walk-out gives a fetcher no spot. As soon as it holds a tether it walks to its rim spot, sprinting if it must
    to arrive by 56.75. It goes round the beetle's side of the middle when its straight walk would cross the beetle's
    line less than 1y in front of the middle (through or behind the stack), and doesn't set out while a free non-taker
    stands within 0.8y of the line from its rim spot to the beetle, unless it must leave; one already on its way keeps
    going. Without a tether it goes back to its gather spot until the walk-out, then to its rim spot.
  - Once either taker has been sent, the walk-out makes both bot takers fetchers: a taker sent from their shared spot
    usually takes its partner's tether as it steps off, and the partner must then be free to fetch. When neither has
    been sent, both keep upstream's walk-out and can be sent only once it has set them off for their rim spots, at
    about 54.2, so a tether a human takes from a taker after the walk-out waits for its fetcher until then.
  - With bots alone no taker is ever sent. A peer's replay mirrors the tethers but seats no bots, so only the host's
    bots fetch and a debug-bot peer keeps upstream's moves.
  - The human suite gives a non-taker human a tether and gathers it 0.5-3y from the middle in any direction. Scripted
    rolls add a human holding its tether beside the beetle or against the wall near it until 55, one standing with
    its tether in the line from a fetcher's rim spot until 53, one holding it behind the middle so its fetcher must go
    round the stack, and one taking a taker's tether as the gather ends or after it. In every human test no fetcher
    may take upstream's walk-out. A human who stays on its first Hello World spot until 53 or walks straight to its
    second isn't covered in general: their own walks still fail about 1 roll in 30 and 1 in 300 (late to the second
    Hello World, through a Blaster or a taker's line, or a curving walk off the rim), and now and then a taker bringing
    a tether back from the far rim after 53 loses it to a stack bot walking out and misses its rim spot at Blaster.
- The board draws pt 1 with the monitors east and pt 2 with the beetle west. The strat keeps upstream's distances
  (the user's pick); the board's own spots lie within a few degrees of them and up to about 1y closer in.
- Upstream's dodges put the two stacks 19.7y apart when one pair is Staff and Sword and the other Staff and Shield,
  with 3.9s between the first set's snapshot and the second's: a human who walks it must leave within about 0.9s
  (from 1.1s it can be caught). The human suite's walkers react up to 0.9s late and its sprinter 1.2s.
- Change bot movement only with `TopP5OmegaLpduHumanTests` and `TopP5OmegaLpduMarginTests` green.

## TOP P5 Sigma
Upstream's `Scenarios/Top/P5Sigma/`, off the menu since Run: Dynamis plays it, with NoirMech's EU strat in front:
`TopP5SigmaLpduAi` is upstream's strat (`TopP5SigmaAi`) under the name `[LPDU] Light PF` and the EU group, since LPDU
plays Sigma as NA does (the user's word, 2026-12-19).
- The LPDU strats post's two Sigma lines are what upstream's tower spots do: on a mid (close) glitch each soaker
  stands in the middle of its tower, 17 y out as the towers are, and on a far glitch on its outer edge as far out as
  it goes, 19 y, the towers' 3 y reaching 20. The macro the post points to for who soaks where was not read, so the
  seats are upstream's.
- Upstream's strat is index 1 and gains `Group => "NA"`, which its Tuufless strat, a subclass at index 2, inherits;
  upstream's tests play the first strat, which plays as upstream's does. `TopP5SigmaLpduAiTests` holds the order.
- LPDU's marks go up within 4s of 39.8s, once the glitch tethers are done, and come off at 68.2s (Automarks, TOP P3);
  upstream's strat puts them all up at 43.5s.

## TOP P5 Run: Dynamis
`Scenarios/Top/P5RunDynamis/`, "Run: Dynamis" (the fight's name for the phase), in the `TopZone.P5` phase: the whole
phase, from Omega-M's arrival through Omega's run of the Hello Worlds, in three parts (`TopP5RunDynamisParts`, Start
from), each from 2 s before the Solar Ray ahead of it on the phase's clock (zero at Omega-M's arrival): Delta (13.38),
Sigma (99.48) and Omega (188.85). The user's ask, as Omega Reconfigured's. Upstream's Delta, Sigma and Omega entries are
off the menu, their files, NA and Tuufless strats and tests kept. One strat, EU `[LPDU] Light PF`; party-only, no solo
or multiplayer.
- Each part is upstream's scenario's `Play` from its own start (Delta 34.18, Sigma 114.28, Omega 206.32, each about 2 s
  before its Run: ****mi* cast), on the run's one Omega, with that scenario's first strat, LPDU's (Sigma's is
  upstream's under LPDU's name, TOP P5 Sigma), and its own settings rows, rolled from a fork of the run's stream
  (`"top-p5-delta"`, `"top-p5-sigma"`, `"top-p5-omega"`).
- Each part carries on the Quickening Dynamis the part before left (`TopDynamis`): Sigma deals its stacks to the six
  seats that carry one when six do (`DynamisPin`), and Omega its doubles to the four that carry two when four do
  (`DoubleDynamisPin`); otherwise, and on a later start, the part rolls its own.
- Between the parts, what upstream's three leave out: Omega-M shows at 15.38 and turns targetable on the main tank at
  16.46; four Solar Rays (19.59, 101.48, 190.85, 274.07), each a tank buster on Omega's target with Magic Vulnerability
  Up for 4 s from its ActionEffect and head marker 343 on that tank as its bar starts, and its second hit 8.14 s on, with no bar, on whoever Omega targets then, which kills a carrier of the
  first's vulnerability short of a tank's invulnerability (`TopP5Actions`; each form has a pair of its own, since on
  Omega-M's body Omega-F's ray plays a warp and not a ray); Omega's warp back to the middle right before each Run:
  ****mi* cast (34.93, 206.27; Sigma's is in its own timeline); and two swings after each pair of rays,
  Omega-M's (7C01) after the first two and Omega-F's (7C02) after the last two, 30.77 and 33.81, 112.66 and 115.70,
  202.02 and 205.06, 285.25 and 288.28.
- The end, Blind Faith, as every logged pull has it: the arena's deadly edge goes at 289.31 (map effect slot 0), so nobody
  dies past it from then on (`SimWorld.LiftArenaBoundary`, which still puts the player back inside for the next run); Omega
  warps to the middle at 289.45, drops its target and takes no Provoke; its line at 290.59; Blind Faith's bar from 290.68, facing south, and at
  its end (300.64) Omega turns untargetable. A helper's 32626 (bar 300.73) hits everyone at 301.89: a hit nobody dies of,
  Down for the Count, and Knockback row 79, 50 y the way the caster faces, which knockback immunity doesn't stop. The wall
  22.48 y out stops the throw: a bot's through `SimWorld.StopBotKnockbacksAt`, the player's own by the map (UNVERIFIED in
  game). The track stops at 303.41. The fight's check on Omega's health isn't played, nor what a party that fails it
  gets (no log shows one). The strat gathers everyone in front of Omega from 288.9. The sim lets the party up 6 s after
  the hit, where the fight holds it down through the cutscene into P6.
- Music: silence until P5's track (964) comes in at 16.46, as Omega-M turns targetable; a later start as P3's.
- The tanks: LPDU's TOP mitigation sheet by the two tanks' jobs (the user's source, 2026-12-19;
  `TopP5RunDynamisTankPlan`). Two rays are taken whole, both hits, by one tank under its invulnerability, and the
  other two are swapped, the second hit going to the other tank by its Provoke: with a paladin, the paladin (the off
  tank, of two) takes the first ray under Hallowed Ground and the other tank the second if a gunbreaker, else the
  third; with none, the lower of the two by warrior, dark knight, gunbreaker (the off tank, of two of one job) takes
  the second and the other the third. The sheet's rows: WAR/DRK, WAR/GNB and DRK/GNB swap, invuln, invuln, swap;
  WAR/PLD and DRK/PLD invuln, swap, invuln, swap; GNB/PLD invuln, invuln, swap, swap. Omega is on the main tank as the
  first ray is cast, so the tank to take a ray's first hit Provokes ahead of it where needed (17.0, 99.9, 189.3,
  272.5), a swap's other tank Provokes after the first hit (25.0, 106.9, 196.3, 279.5) and an invulnerability goes up
  about 3 s before the first hit lands (21.6, 103.5, 192.5, 276.0). A tank seat on a job with no invulnerability (the
  Role setting) plays as its bot's job: the run Provokes for it and puts that job's invulnerability status on it. The
  spots and every time are UNVERIFIED picks: an invulnerable ray's tank 5.7 y north of Omega and the other 3 y north
  and 7 y aside, a swap's two 4 y north and 4.5 y either side, and the rest in two columns 5.7 to 7.3 y south. The
  strat presses only for a seat nobody presses for; a human tank presses its own, its invulnerability heard with
  "Resolve your own actions" off too (`HeardInvulnerabilities`).
- A later start spawns Omega as the part before leaves it (from Sigma Omega-M targetable on the off tank, from Omega
  Omega-F's form on the main tank) and puts the party where the strat's last move before the start sent it.
- UNVERIFIED: every strat spot and time between the parts.
- Each part's bot movement is still held by its own suites (Delta's and Omega's LPDU human and margin tests);
  `TopP5RunDynamisTests` holds the run (one Omega through the phase, each ray on the tanks the sheet gives their jobs,
  with the player in either tank seat on each tank job and on a non-tank job, the Dynamis carried on, a later start's
  roll and tank, each tank's mistake at the rays, a human tank's own invulnerability taking both hits, each first hit's
  marker, and Blind Faith's times, its throw and who is down after it), and
  `TopP5RunDynamisTankPlanTests` the sheet's row for every pair of tank jobs. The soak filter is
  `FullyQualifiedName~ScenarioCatalogTests&Name~Run&Name~Dynamis`.
- In-game checks owed: Omega-M's arrival and Omega-F's form on a later start, the rays' bars and second hits, the
  swings, the Provokes and invulnerabilities, and a start at each part.

## TOP P6
`Scenarios/Top/P6Gauntlet/` in upstream's `TopZone.P6` phase: all of P6 as one scenario, "P6 Alpha Omega" (the
fight's name for the phase; "P6 Gauntlet" until 2026-12-18, the name its code and this file still use), from 1.9s
before Cosmo Memory's cast (Alpha Omega already targetable) through Run: ****mi*, the enrage. One strat, EU
`[LPDU] Light PF` (`TopP6GauntletLpduAi`), following the raidplan mh3bX4KJ9d8rT9nk; party-only, no solo or
multiplayer.
- One clock, G = abs - 1159.9, played in parts (`TopP6GauntletParts`), each on its own clock from its start with its
  first boss cast 1.9s in: Cosmo Memory 0, Exaflares 1 48.5, Cosmo Arrow 2 91.3, Exaflares 2 125.1, Cosmo Meteor
  165.5, Magic Number 201.0. In G:
  - Cosmo Memory 1.9 (decides 7.6), autos 12.0, Cosmo Arrow 16.3, Cosmo Dive 31.4 (hits 39.4), autos 46.2;
  - Unlimited Wave Cannon 50.4 (first explosion 62.4, puddles 60.4 to 70.4), Wave Cannon 73.6 (lasers 76.6 / 78.6,
    Wild Charge 84.9), autos 89.0;
  - Cosmo Arrow 93.2, Wave Cannon 107.4 (lasers 110.4 / 112.4, Wild Charge 118.7), autos 122.8;
  - Unlimited Wave Cannon 127.0 (first explosion 139.0, puddles 137.0 to 147.0), Cosmo Dive 145.2 (its bar ends
    150.5, hits 153.2), autos 160.0;
  - Cosmo Meteor 167.4: baits 172.4, adds shown 175.6, spreads 177.5 / 178.5 / 183.5 / 184.5, flare markers 187.4,
    the comets' enrage 187.7, flares and stack 195.5, the meteors' enrage 197.8;
  - Magic Number 202.9 (decides 207.6, its mark 210.0 to 216.0) and 219.0 (223.7, 226.1 to 232.1); Run: ****mi*
    233.1, its bar ending 248.8 (a hit that harms nobody) and its damage at 263.1.
- Music: P6's track (951) comes in at G -15.04, 16.94s before Cosmo Memory's bar, so every start opens as far into it as
  the fight is by then, less the 1.45 s the client takes to bring a track up (`PhaseMusic.ClientsDelay`): 13.59 s in for a
  whole run.
- `TopP6AlphaOmega` (`TopP6Mechanics.cs`) is the phase's one Alpha Omega and plays every attack; Cosmo Memory's
  statuses and the gauge come once. The Cosmo Arrow 2 part is upstream's Exasquares/WC2 rebuilt from its
  `CosmoArrow` and `WaveCannon` steps.
- Every helper cast goes through `TopP6AlphaOmega.CastFromHelper`, which casts through Alpha Omega's
  `SimEnemy.CastFromHelper` from TOP's zone pool (upstream's `HelperPool(9020, 36)`, spawned at every TOP run's
  start), each cast shown under Alpha Omega's name and linked to him. `TopP6HelperBudgetTests` holds every part and
  the whole Gauntlet to no `HelperPoolExhausted`, which `ScenarioRun` and `TimelineRun` fail a run on.
- Start from (default: the whole phase) picks the first part. A later start spawns Alpha Omega, puts the party, the
  human too, on the autos' spots, leaves Cosmo Memory's statuses as the run so far would (Spark of Dynamis on the
  seats whose limit break the plan pressed before, Brilliant Dynamis on the rest, both from the first frame, with the
  gauge, so a press in the first second gives it back; Code: ****mi* on Alpha Omega a second in), sets the gauge the
  rebuild has made by then, and plays the part on its usual clock. Tests pin a part range with
  the internal `Parts` override. The other settings force both Cosmo Arrows, both Unlimited Wave Cannons, each
  seat's flare and the human's own limit break row; only the row of the local player's role shows. Solo, each row's
  Auto says what it gives the player on their job in their seat beside the bots, e.g. "Auto (you: Magic Number 2)"
  (`TopP6GauntletSettingsWindow.AutoLabel`, from `TopP6GauntletLimitBreakPlan.Solo`'s `HumansTankShare` and the
  rest): the seat is the run's while one plays, else the next Start's, Rotate's next seat included
  (`SettingsGrid.YourSeat`, which the main window supplies). Hosting, or with no character, it reads plain Auto. A
  tank on Rotate swaps MT and OT every run, and a DRK or PLD's share swaps with it.
- `TopP6GauntletLimitBreakPlan` says who presses each of the phase's ten limit breaks 3, from the eight seats' jobs
  (the bots' and the human's client job) and the human's rows:
  - tanks by WAR > DRK > PLD > GNB: the higher takes Cosmo Memory and Magic Number 1, the other Magic Number 2;
  - melee by SAM > DRG > MNK > VPR > RPR > NIN (VPR's place UNVERIFIED): the higher, the enrage holder, goes first
    after Cosmo Dive 2's bar and takes the enrage; the other goes second, from the middle, while the MT steps back;
  - H1 Magic Number 1, H2 Magic Number 2; R1 the physical ranged LB3 through both meteors, R2 the caster LB3 on the
    comets;
  - a tie goes to the human (a DRG player in M2, or a MNK in M1, is the enrage holder), between two bots to the
    earlier seat. A row (tank, melee, healer; Auto by default) forces the human's share, and the pair's other seat
    takes the rest; every split keeps the two dive melees, the two Magic Number tanks and the two Magic Number
    healers on different players, since each player's Brilliant Dynamis gives the gauge back once;
  - a seat whose job can't press its limit break (through the Role setting) counts as its bot's job: the run presses
    its duties at the bot's times and holds the human to none of them.
- The plan is the one piece of strat the scenario reads, for three things: the human's melee windows, on a later start
  which seats already carry Spark of Dynamis (`SparkedBefore`), and Magic Number 2's reason when the human whose seat
  holds it pressed its tank LB3 at Magic Number 1 instead (below). The strat reads it for its presses and the
  second melee's walk to the middle. Nothing else in the scenario or the State branches on the strat. No run names the
  human's duties in chat: a run with nobody dead prints nothing but the session's start line, as
  `TopP6GauntletChatTests` holds with bots alone and with a human from the first frame.
- `TopP6LimitBreaks` holds one run's limit breaks: every press, bot or human, and the gauge, which it owns and sends
  to the HUD (`LimitBreakGauge.Spend` empties it whatever the level).
  - The gauge holds 3 bars at Cosmo Memory's cast, rebuilds evenly from Cosmo Memory's bar end to full by Cosmo Dive
    2's (UNVERIFIED), and nothing else fills it. Cosmo Memory's hit gives everyone Brilliant Dynamis (3446): a
    player's first limit break, any level, resolving with it gives back what it spent and becomes Spark of Dynamis
    (3448); death takes both. Every duty after Cosmo Memory's but the enrage's refills the gauge, so a wasted press
    (twice, at another seat's duty, or at the wrong level) leaves a later duty without one, and its mechanic kills.
  - The human's presses come through `IUserActions.Acted`, outside `Game.Tick` and before the client's module spends
    the gauge, so they settle on the next `Tick`, or sooner when an event asks; every mechanic that decides or stops
    listening at a deadline settles them first (`CatchUp`), so a press heard just before still counts. A press the
    client reports aimed at its "current target" stand-in (0xE0000000; UNVERIFIED that one does) is read as aimed at
    the player's target (`Plugin.TargetManager`). Each run makes its own service, hearing that run's
    `Natives.UserActions`.
  - Bots press only their own duties, at the plan's times: Cosmo Memory 4.9, the first melee 150.9, the second from
    the middle once the first's has landed (157.6 at the earliest, at the latest as the first's window closes at
    161.7, then waiting out one still casting), R2 176.0, as the comets show, so its lock is over in time for the flares, R1
    189.5 after turning south, Magic Number 1's tank 203.6
    and healer 210.7, Magic Number 2's 219.7 and 226.8, the enrage holder 234.1. They cast for real through
    `PartyLimitBreakCast`, whatever "Require tank mitigation" says: the tank instant, the healer 2s, the rest 4.5s,
    0x47 as the cast starts and the resolve as it lands, aimed at Alpha Omega when the limit break takes a target. A
    press waits while another limit break casts or the gauge isn't full and gives up once its mechanic has gone off.
    A bot stands still through its cast and the lock after it (Limit breaks' lock, above).
  - A bot's resolve goes once: with "Resolve your own actions" on, `PartyLimitBreakCast` hands it to upstream's
    `JobActions.ApplyEffects`, which sends the resolve and plays a tank LB3's status; with it off, which every
    headless run the debug driver walks has, it sends the resolve itself and `TopP6LimitBreaks` puts the tank LB3's
    status (upstream's 8 s) on the party, as it does for the run's press for the player's seat. The player's seat is
    sent nothing, since `ApplyEffects` can't play the effects without sending that client the resolve.
- The checks count whoever pressed; only the melee rule is the human's alone. The tank, mark and Cosmo Meteor hit
  checks are dealt through `Verdicts`, the adds' and Run: ****mi*'s enrages through `SimParty.WipeAllPlayers` and the
  melee rule through `SimPlayer.Die`; godmode reports each player once per hit, and when a waiting press found the
  gauge short the reason says so.
  - Cosmo Memory and both Magic Numbers kill everyone without a tank LB3 status (196, 863, 864, 1931) up 1.0s
    (UNVERIFIED) before the hit decides. Not `Severity.MinMit`, which checks only a human, and only with "Require tank
    mitigation" on. When Magic Number 2 finds none up and the human's seat holds it, a tank LB3 of the human's that
    resolved in the Magic Number part before Magic Number 2's cast adds `YoursWentAtTheOtherMagicNumber` ("; yours
    went at Magic Number 1, but your seat holds Magic Number 2's"). A tank LB3 covers only the hit it is up for, so
    pressing once at the other tank's Magic Number (a main tank's habit, or Rotate's swapped seat) wipes the party at
    Magic Number 2's hit, 223.7, not at the mark.
  - A human tank pressing its own duties right clears both Magic Numbers on every tank job in either seat, from the
    whole phase and from Magic Number, pressing early, mid or late in its Magic Number's cast (checked once by hand,
    48 runs, when "the scholar never presses the last LB" was reported; the bot healer pressed in each). No log of
    those wipes was kept; a press at the other Magic Number is the one way found to reproduce them.
  - Magic Number's mark (3532) lands on everyone 2.1s after the hit and runs 6s. `TopP6AlphaOmega`
    holds who carries it, since a status that runs out vanishes silently: a healer LB3 resolving while it is on lifts
    it from all, and as it runs out it kills whoever still carries it.
  - The comets: a caster LB3 resolving while they are shown kills each comet its r 15 circle holds, counting their 1y
    hitbox, so one centred within about 3y of Alpha Omega holds all six. The human's goes down where its client put it,
    read from the cast as it is heard (`CastTargetLocation`; UNVERIFIED that the client fills it while the sim runs);
    with no point, or one more than 26y from the player, it holds all six. The run's own goes down on its target, Alpha
    Omega. One alive at 187.7 enrages and kills everyone.
  - The meteors: a physical ranged LB3 kills each meteor its 30 x 8 line holds, drawn from the presser toward its
    target with the presser's hitbox and counting the meteors' 3y. The run's own press for the player's seat (a human
    whose job can't press it) reaches both, wherever the player stands. One alive at 197.8 casts 31669 and kills
    everyone.
  - Either enrage's reason says how many of its adds the human's own LB3s caught in all, once one went off while they
    showed.
  - The enrage: a melee LB3 on Alpha Omega whose own cast bar ends from Run: ****mi*'s cast start until before its
    damage, 233.1 to 263.1 (`TopP6LimitBreakPress.LandsAMeleeLimitBreak3On`, by `LandsAt`, since the human's resolve is
    heard a frame or two later), finishes Alpha Omega (`SimEnemy.Defeat`): it stands on and falls at 260.1, 3 s before the
    damage (`P6Duration.FallsBeforeRunMiLands`, the user's pick: the phase plays out until just before the enrage), or as
    a later one resolves; otherwise the damage kills everyone at 263.1. The "Carry the Clear" TOP healing plan has top groups killing it from the bar's end (248.8)
    until just before the damage (5:08 to 5:22 on its P6 timer). One started up to a cast before the cast counts, one
    landing before it is wasted, one landing as the damage does or later is too late, and one the cast's own frame
    settled before Run: ****mi* listens is counted as it starts listening. The damage waits up to 0.25s for the resolve
    of a human's that landed before it. Whether the gauge was short is read as the damage lands, when
    the strat's press gives up.
  - Melee (the user's rule, the human only): for each of its duties the human's melee LB3 must start in the window,
    aim at Alpha Omega and land, or the human dies as the window closes, or as the cast is cut off if that is later.
    The first: from Cosmo Dive 2's bar end (150.5) to 161.7; the second: from the first's landing to 166.2. The
    enrage's (`TopP6MeleeWindow.LandsBy`) counts the presses that defeat Alpha Omega, by the same call: started 228.6
    to 258.6 (the damage less the 4.5s cast), landing from the cast's start until before the damage. A press landing
    before the cast is wasted, so the window kills at 258.6 and the damage then kills the rest at 263.1, inside the 5s
    before a death freezes the run. A window remembers its target's id, since Alpha Omega despawns 9.7s after falling,
    which can be before the enrage's window closes. An open window keeps the run going only until it is filled, looking
    every second, so a cleared run ends about 9.7s after Alpha Omega falls, as its other events do. Bots' melee LB3s aren't held to windows.
  - Death reasons state the fight's rule or the Gauntlet's, never a strat spot.
- A human tank's own mitigation is checked under each Cosmo Dive buster (39.4, 153.2) and at the front of each Wild
  Charge (84.9, 118.7) as an EnemyAction's `MinMit` checks it: the human's alone (bots and a debug-driven player always
  pass), only with "Require tank mitigation" and "Resolve your own actions" on, and the shields it counted are spent.
  Only a human on a tank's job (WAR, DRK, PLD or GNB, as its client has it) is held to it: one the Role setting seats
  in a tank seat on another job has none of a tank's cooldowns and passes, as a bot does, just as
  `TopP6GauntletLimitBreakPlan` holds it to none of its seat's limit breaks (`HumanFits`). Its seat's spots still
  count, and a non-tank seat in Wild Charge's front two dies whatever its job. In `Mitigation.Effective`'s terms,
  against the hits' magic damage, a buster needs 0.38 and the front 0.45 (`P6Rules`, UNVERIFIED: the sim has no damage
  data). LPDU's TOP mitigation sheet gives each tank a personal set at each hit, and every one reaches at least 0.388
  and 0.49 (an invuln 1), while Rampart and one short cooldown reaches 0.28 to 0.36, or up to 0.42 inside the 4s of
  Stem the Flow, Clarity of Corundum or Knight's Resolve, which passes a buster only. Cosmo Dive's bar ends 2.4s before
  its busters, inside those 4s, so a warrior, gunbreaker or paladin pressing Rampart and its short cooldown as the bar
  ends lives through its buster; only a dark knight, or a short cooldown pressed over 4s ahead, needs more there. Cosmo
  Dive decides it in `LandCosmoDive` through `DamageCheck.LethalCause`, last of its `Verdicts`, so a tank in the wrong
  spot hears of its spot; Wild Charge through its front hit's `TankBuster.MinMit`, which the engine asks of the human
  whatever its job, so `TopP6Actions`' `MinMitOnTankJobsOnly` drops it for a player on another job. Both read the job
  through `TankPresses.OnATankJob`. Limit breaks count whatever the setting says, as the settings' Limit breaks
  tooltip tells.
- Every other mistake also kills on the spot with a reason. Exaflares, puddles, the bait, exasquares, lasers and Wild
  Charge kill through their actions. The rest is decided in code from where everyone stands as the hits land, those
  actions only showing them: Flash Gale (a non-tank target, or within 5y of one), Cosmo Dive (a non-tank buster
  target, within 8y of one, one in the stack, a stack under 6, then a human tank's mitigation), the meteor spreads (in
  another's, or one's own while still vulnerable), and the flares and stack (within 20y of a flare, a flare in the
  stack, a stack under 5). `Verdicts` keeps each player's first reason.
- The Gauntlet always needs limit breaks. It refuses to start with "Resolve your own actions" off (a
  `SettingsConflicts` entry, which greys out Start with the reason as its tooltip and shows in red atop its
  settings): only that module plays the human's own limit break in the sim. A headless run the debug driver walks is
  exempt, and there the strat presses the player's seat's duties too, unless a test sets the internal
  `PlayerPressesItsOwnLimitBreaks` and scripts them through `FakeUserActions.Act`.
- The strat plays the old blocks' LPDU spots and times on the parts' clocks, changed only at the seams:
  - no opening walk to the autos' spots in Exaflares 1, Exaflares 2 and Cosmo Meteor (a later start puts the party
    there); Cosmo Arrow 2 starts from the autos' spots;
  - both Unlimited Wave Cannon dodges are timed from their wave's `FirstExplosionAt` (62.4, 139.0);
  - at 119.4, after Wild Charge 2, everyone walks back to the autos' spots: the line leaves a non-tank farthest for
    the 123.6 Flash Gale;
  - after Cosmo Dive 2 the plan's second melee, not a fixed M2, waits in the middle, and presses once the first's has
    landed, so a human first melee may use its whole window. The first melee sets off for the party's spot
    as its lock ends (159.1), in time for a human OT on its usual spot to be the farthest at the first Flash Gale; from a
    hold right behind the MT it goes to (-9, -5), since the straight way in passes the MT's Flash Gale. The OT takes
    (18, 0) for them, 4y past the party's hold (r 14), so a human first melee pressing late, still held on the hold or a
    little outward of it, is never the farthest; when the hold is within 5.5y of that (the last exaflare east) it takes
    (-18, 0), so its Flash Gale misses that melee. A second melee still held as Cosmo Meteor's baits drop sprints out;
  - at 196.5, after the flares, everyone takes the autos' spots for both Magic Numbers and the enrage.
- UNVERIFIED in `TopP6Constants`: the arrows' omen delay, the flare's 20y kill radius, the meteor stack's 5, both
  adds' enrages and 31669 from both kinds, the tank LB3's 1.0s, the gauge's rebuild, the human's melee windows and the
  tank mitigation a buster and Wild Charge's front need. In `TopP6LimitBreaks`: the client's current-target stand-in,
  and that the client fills its own cast's ground point, within the sheet's 25y plus a yalm. In the State, the actions
  and the mechanics: the odds of every roll but the flares' and the meteor stack's (the sources call those random),
  upstream's Wild Charge rules, and that the bait, Flash Gale, Cosmo Dive, the spreads, the flares and the stack kill as
  they do.
- Settled by the pull logs (`TopP6GauntletPullLogs`, December 2026, 13 pulls into P6, 2 to Run: ****mi*): the parts'
  starts and Wave Cannon 1's and Cosmo Dive 2's places in theirs (each cast within 0.15 s); the puddles every 2.0 s
  from 10.0, each blasting as its 3 s cast ends; an exaflare's second explosion 1.1 s after its first and the rest
  1.0 s apart, 8 y apart from 24 y out (tests also play a 1.1 s step); the meteors 10 y out north and south and the
  comets 13 y out at 30, 90, 150, 210, 270 and 330, joining targetable at 8.2 s; the spread's Magic Vulnerability Up
  with its hit, lasting 1.96 s (the sim's 2 s); Cosmo Dive's busters on the two closest as they land (18 of 18 dives,
  15 by the bar's end); the flare markers at 20.0 s and the flares 8.1 s on; a tank LB3's status 8 s (136 of them);
  Magic Number's mark 2.1 s after its hit (1.97 to 2.28), lasting 6 s; Run: ****mi*'s own hit at its bar's end
  harming nobody and the party dying 30.1 s after its cast (one wipe; the other pull killed Alpha Omega at 29.0 s).
  Within 0.25 s but late by about 0.1 s: Cosmo Meteor's spreads, flares and last visual, left as they are.
- Retuned to public clears (Dec 2026, FFLogs): each pair of autos' second swing 3.12 s after the first and Flash Gale
  0.8 s after each swing (they were 3.2 and 0.9), and Code: ****mi* on Alpha Omega 2.28 s after Cosmo Memory's action,
  not with it. The rest of the phase's casts, markers and statuses matched them within 0.25 s.
- A laser's Magic Vulnerability Up is upstream's 1.96 s, shown with the laser's damage 0.64 s after it hits
  (`atImpact` in upstream's `TopActions.WaveCannonProtean`, NoirMech's one edit there), so it runs 2.6 s from
  the hit and a laser of the next set, 2.0 s on, kills a player the first set hit. Applied at the hit, as upstream's
  line has it, it ran out 0.04 s before the next set: `ALaserTargetInTheNextSetsLineDies` holds it. Upstream's own
  Wave Cannon 2 fires its second set at 21.00 since v0.5.2.0, 1.93 s after the first, so its two cases
  (`FirstProteanTargetInSecondProteanDies`, `SecondProteanTargetHitByFirstProteanDies`) pass with the edit or without.
- No source fixes these strat values, so they are UNVERIFIED (the user's picks):
  - autos: MT inside north (0, -5), the party inside south (0, 6), OT outside east (14.5, 0), after Cosmo Dive 2
    (18, 0) or (-18, 0);
  - Cosmo Arrow 1 side-steps south; dive tanks at r 6.5, MT toward 4 and OT toward 1 at Cosmo Dive 1, a Y at the
    party's bearing + 135 (MT) and + 225 (OT) at Cosmo Dive 2;
  - Unlimited Wave Cannon: the first puddles in the middle, then straight out 1.0 s before the first explosion to r 15.5
    beside the first exaflare, away from the second. The second puddles drop on the way there, inside where everyone then
    waits until they have gone off, and from there it is a compass point per puddle at r 14 (2.8, 4.6 and 6.4 s after the
    first explosion), as public clears walk it: from the middle to one waymark, then on round. Exaflares 1 then waits at r 4 on each waymark's bearing until puddle 6 has gone off and spreads at
    r 10.5; Exaflares 2's party holds on the fourth exaflare's point, and for the autos its MT steps back to (0, -7);
  - the Wild Charge line in front of C, tanks first: (0, 6.5) and (0, 10.5); Wave Cannon 2's laser spot (3.55, 8.55);
  - Cosmo Meteor: centre at 2.6, the clock at r 13, H2 to the middle after the first 4 + 4 spreads, the flares at
    r 18.5 on the cardinals the stack leaves, in order clockwise from north (R1 stays on A);
  - the bots' press times above, and the autos' spots for both Magic Numbers and the enrage.
- Change bot movement only with that part's `TopP6Gauntlet<Part>LpduHumanTests` and `LpduMarginTests` green, and
  `TopP6GauntletMagicNumberLpduHumanTests` for the Magic Number part. The human suites press the seat's own limit
  breaks at the guides' cues and, with "Resolve your own actions" on, a human tank's own LPDU set before its Cosmo Dive
  or Wild Charge (`TopP6HumanMitigation`). Change the tank mitigation only with `TopP6TankMitigationTests` green: each
  job's sets, Rampart and its short cooldown pressed early and as Cosmo Dive's bar ends, an invuln, the setting or the
  module off, godmode, a bot tank, a human on another job in a tank seat through every hit, and a non-tank seat at Wild
  Charge's front. Change the limit breaks only with the `TopP6GauntletLimitBreak*Tests` green: each seat with each of
  its role's jobs, pressed right, late, never, twice, at another seat's duty, at the wrong level, cut off, with the
  rows and with a job that can't press. Their scripted presses (`TopP6HumanLimitBreak`) go nowhere while another seat's
  limit break casts, as the client greys the human's out. The soak filter is
  `FullyQualifiedName~ScenarioCatalogTests&Name~Alpha&Name~Omega`.

## DSR: what its phases share
`Scenarios/Dsr/`: Dragonsong's Reprise whole, in eight entries in the fight's order, the Intermission's Rewind between
P4 and P5. All but P3 are the fork's; P5, P6 and P7 play upstream's four drills of v0.5.3.0 as parts of themselves,
and the drills left the menu (`ScenarioRenames.FoldedInto`) with their files, strats and tests kept, so only tests
reach them. Every phase has the EU strat `[LPDU] Light PF`, from LPDU's Strats post, then its toolbox plan where the
post is silent, then where the public clears stand; P3 has upstream's NA Westhogg (NAUR) beside it and is the only one
that is multiplayer. The rest are party-only, no solo.
- Times, here and in the code, are the medians of the public clears' pulls, on each phase's own clock (`PhaseClock`,
  whose zero its section names): a bar's start or a hit's ActionEffect. A barred action's `ImpactDelay` counts from
  its bar's end, 0.3 s before its ActionEffect, so it is the lag seen after the ActionEffect plus 0.3. The strats'
  groups are G1 MT, H1, M1, R1 and G2 OT, H2, M2, R2 (`DsrLpdu`).
- `DsrZone`: every floor is in the one layout and the weather picks it. P1, P3, P4, the Rewind and P6 are on the
  square (22 y to a wall), P2, P5 and P7 on the round one (21 y); each phase's start says which with the edge's rule
  and the minimap's row (director update `DsrConstants.DirectorMap`, 758 or 765, a peer's too). P1 and the Rewind open
  on the waymarks "LPDU P1", the others on "LPDU" (`Phase`'s `defaultWaymarks`).
- The fight's people: `DsrActors` and `DsrKnights`, each a `DsrActor` (name, base, name row, layout) that spawns
  itself and says its lines, in what the game's sheets give its row (`BNpcBaseRow.Looks`: NpcEquip gear, BNpcCustomize
  body). `DsrBackgroundBattle` is the fighting south of the floor, out of reach, as data: one battle for P3 and P4,
  with Hraesvelgr lying behind it, and another for P6.
- P1's prison and the Rewind's are one: `DsrPlanarPrison` (the pull, the shackles, a ring that kills past 9 y from
  (-11, 0), the slow, and `TheKnightsComeAndGo`), `DsrBrightwings` (one a run, handed `OnStatusLost`: Charibert's four
  cuts, the Skyblind puddles, a second cut within 17.96 s killing, and `CutAlready` for a later start),
  `DsrBrightwingsLpdu` (the pairs' baits) and `DsrHaurchefant` (Zephirin, the spear, and `heldUp`, asked as it lands).
- P1's and P5's Burning Chains are one (`DsrBurningChains`). A chain has no one length: it breaks once its pair stands
  30 y farther apart than when it bound them. Two pushed 16 y opposite ways gain 32, so the push alone does it; two
  pushed askew, or bound far apart and then stepping in, have to walk on.
- `DsrActions` holds what more than one phase casts: Thordan's swing, his Mights, Heavenly Heel, Ancient Quaga, the
  bash, the Bladedance, Faith Unmoving, `Buster` (the share "Require tank mitigation" asks, only of a tank's seat on a
  tank's job, a peer's too) and `SwingPastTheTanks` (why a boss's swing went at anyone else: both tanks are down).
- A mistake that costs a Damage Down and not a life fails the run and lets it play on (`DsrMistakes`). A throw or push
  marks whoever it moves (`DsrThrows`, sim-only statuses), so a death past the edge names it; who holds against it
  isn't marked. A human's own presses count with "Resolve your own actions" on or off (`HeardInvulnerabilities`,
  `IUserActions.Acted`).
- The sim holds no boss health. Every bar that moves follows a set course through `SimNpc.ShowHealth`, which sends it
  with the actor's statuses, and nothing hangs on it but in P4. What a boss does at a health threshold goes by the
  clock, and so do the falls.
- Settings: an unset roll reads "Auto". Except in P3 and P5, a roll is drawn whether or not it is picked, so a pick
  moves no other. A mechanic that never picks a tank says so on a tank's seat and drops its pick (`DsrSettings`).
  Picks no deal can give are `SettingsConflicts`. `Parts` on a phase's overrides (internal) pins where a headless run
  starts.
- `PhaseMusic` (`Scenarios/`, TOP's phases too) brings a phase's track in on its clock, a later start as far into it.
- Tests: for each phase `Dsr<phase>ScenarioTests` (every cast, hit, status, marker and tether at its time, one mistake
  at a time, each later start against the whole run of its seed), some with a `StateTests` for the rolls, and the
  human suite `Dsr<phase>LpduHumanTests`: a human in every seat, up to half a second late, on its spots or a yalm off,
  with the choices its section names. Change bot movement only with that one green. `HumanSeeds` asks for more seeds
  than the 4 it plays (6 in P4 and P5). The shared pieces have `DsrBrightwingsTests`, `DsrBurningChainsTests`,
  `DsrKnightsTests`, `DsrZoneTests`, `DsrActionsTests` and `DsrSettingsTests`; `SpokenLinesTests` holds every line.
- Soak: `ScenarioCatalogTests` with `Name~Reprise` is the whole fight; one phase by `Name~Adelphel` (P1), `~Nidhogg`
  (P3 and P6), `~Eyes`, `~Rewind`, `~Thordan` (P2, P5 and P7), `~Hraesvelgr` (P6) or `~Dragon-king` (P7). Later
  starts: `StartFromTests` with the same words and `StartFromSeeds`.
- UNVERIFIED in more than one phase, with what settles it:
  - Burning Chains' 30 y (P1, P5), good to about a yalm. The logs fit no fixed length: pairs bound 3 y apart were free
    and at rest 36 y apart, pairs bound 6 y apart still chained at 37. In game: a pair bound close and one bound
    10 y apart, each walked out slowly.
  - P7's minimap row, 765 as P2's and P5's: a log that reaches P7.
  - That the client's bars follow `ShowHealth`, and which lines are voiced (all are sent as chat lines and boxes; the
    voice ids of P5's two shouts, 8201185 and 8201187, are unheard): in game.
  - The tank shares asked: worked out from the hits' size and what LPDU's tank sheet reaches.
  - The layout instances of Adelphel, King Thordan, Janlenoux, Hermenost and Haumeric (left out): how they look in
    game beside a recording.
  - The 22.5 degree half-angle of Holy Shield Bash's second hit (P1, P2): the client's cones.
- Owed in game for every phase: one run from its start and one from each later start, for the actors' looks, warps and
  first frames, the minimap switching between square and round, the lines' speakers and boxes, the music's start and
  the settings rows. Each section adds its own.

## DSR P1 Adelphel, Grinnaux and Charibert
`Scenarios/Dsr/P1TheVault/`, from the pull (the clock's zero) to the end of the first Haurchefant intermission, 148.5
s, in six parts (`DsrP1TheVaultParts`): the pull (0), Hyperdimensional Slash (36.4), Knockback and Shining Blade
(54.4), Heavensflame (77.6), the last raidwide (97.0) and Pure of Heart (106.1). The main tank holds Ser Grinnaux and
the off tank Ser Adelphel, as the Strats post has it (the older toolbox plan has them the other way round).
- The knights (0 to 38). Adelphel's tether starts on one of the stack and stays there until someone stands a yalm out
  in front (`End.Passable`'s `interceptForward`); Holy Shield Bash then charges its holder and catches those in its
  way. He lands 4.5 y short, or strikes from where he is when he is nearer, and 0.72 s later his landing hits a 6 y
  cone beside them. Grinnaux's first Dimension is always Empty. Heavensblaze wants six in a 4 y stack.
- Hyperdimensional Slash (36.4 to 52): twice, four lines through the marked and a cone at a rolled one of the
  unmarked, which wants three. A tear opens where each line meets the wall and stays until 71.5 (`DsrP1Tears`): within
  9 y of one is death, two within 10 y of each other kill everyone, and one within 9 y of a Brightsphere as it appears
  gives all eight a Damage Down.
- Knockback and Shining Blade (54.4 to 71.5): Faith Unmoving 16 y from Grinnaux at 59.65, which Arm's Length and
  Surecast stop. Adelphel dashes from his wall to the next one round, across, to the wall opposite his own and back;
  the diagonal between his first dash's wall and the one opposite his own is safe throughout, 12.6 to 18.4 y out.
  Execution goes at his target and throws bystanders 50 y.
- Heavensflame (77.6 to 97): one of 48 equal deals (circle two DPS, triangle a healer and a DPS, square a tank and a
  DPS, cross a tank and a healer). The chains bind each pair at 84.73 and the second Faith Unmoving moves everyone and
  breaks them; a pair still chained at 87.83 takes Holy Chain, which with its Heavensflame kills both.
- The last raidwide: with no health the knights fall at 104.7 and 105.9 in a rolled order.
- Interrupts (`DsrP1Interrupts`): a human presses its own Interject or Head Graze, aimed at Adelphel; a bot, or a seat
  another player holds, is pressed for by the strat. A heal nobody stops only says so. `CastSpec.Interruptible` marks
  the bar.
- What only a tank's invulnerability lives through (Dimension, dashes, Brightspheres, tears) leaves it a Damage Down.
  A human tank's own mitigation: 70% for the bash, 40% for Execution.
- Rolls (`DsrP1TheVaultState`): a settings row each but for whom a slash cone goes at.
- A later start stands the knights, the eight tears (at the knockback) and what is left of the debuffs where a whole
  run has them, and the party where the strat's last beat sent it.
- The strat (`DsrP1TheVaultLpduAi`): tanks north and party south; the main tank takes the tether from 18.35 at (0,
  -3), under its invulnerability, and the other seven share Heavensblaze. Slash spots go west to east in seat order,
  four far north and then four far south, the unmarked opposite close in; a human past 6.2 y has the spot on its
  bearing and the bots take the other three, a bot standing a little nearer its wall's middle where its line would
  pass within 5 y of that human. The party stands across from Adelphel for the push (Arm's Length or Surecast at
  57.5), then on the safe diagonal; his holder steps alone toward the first dash's wall and keeps him there until the
  first interrupt. Interrupts: the off tank, then the physical ranged. Flames: everyone 2.5 y from Grinnaux on their
  own spoke, tank cross N and square NE, healer cross S and triangle SE, DPS triangle NW and square SW, circles W (the
  lower seat) and E; a bot circle takes the side a human leaves, and with Grinnaux off the middle the bots stand where
  his push lands them right. Brightwings: healers, melee, ranged, tanks, group one east, puddles east, west, east,
  west.
- The human suite adds every slash spot (LPDU's and 7.6 y out), either circle side, either bait side, every wall, and
  a main tank who leaves Grinnaux up to 6 y off the middle for the second push.
- UNVERIFIED, with what settles each:
  - The prison's edge, 9.0 y give or take 0.4: stand 8.9 and 9.3 y from (-11, 0). How long its pull takes (1.3 s).
  - Pure of Heart's check: he is taken to be under 30% of his health, above which it wipes; the settings window says
    so.
  - A tear reaching for nobody in its first 1.1 s; a Brightwing's 15 degree half-angle.
  - The Dimensions' ground markers 4.0 s into their bars (as P5's Empty Dimension) and their impact 0.6 s after.
  - The target id a press on "the current target" arrives with (0xE0000000 is read as the client's target).
  - The duty's own track (920) from the pull and weather 2, both read from the sheets. The ground looks of
    Heavensblaze, the Skyblind puddles and the spear: none has a sheet omen, so none is shown.
- Not played: the enrage and the third Holiest Hallowing, which only come with a knight still alive; the duty's
  progress flags; the clears' other set of swing times; the few tears that outlive 71.5.
- Owed in game: the interrupt on the player's own bar with both actions; Arm's Length and Surecast against the first
  push and not pressed for the second; the ring of chains, the tears and the spheres; Haurchefant's kneel, pose and
  fall.

## DSR P2 King Thordan
`Scenarios/Dsr/P2KingThordan/`, from the pull (the clock's zero) to past the second Broad Swing, 189.5 s, in seven
parts (`DsrP2KingThordanParts`): the pull (0), Strength of the Ward (23.5), Skyward Leap (47.5), Quaga and Heavenly
Heel (63.5), Sanctity of the Ward (89.5), Prey and comets (119.0) and Ultimate End (150.9). Scenario and strat are
split into files by part. From Sanctity on the times stand 0.30 s earlier than the medians, which carry the wait of a
boss still running after his tank.
- The pull: his swing is a cone, one of which a non-tank lives through and not two (`StatusId.BadlyHurt`, sim-only,
  P5's too); Ascalon's Mercy goes where each player stood as its bar ends; three Mights.
- Strength of the Ward: Spiral Thrusts on three of the four lines through the middle, Ser Guerrique's rings from a
  cardinal, Lightning Storm on everyone, a second Mercy.
- Skyward Leap: he jumps to a rolled edge and everything is laid out from there. The paladins' tethers start on two
  unmarked non-tanks, and whoever holds one is passed over by the other. A tether shorter than 24 y at the bash kills
  its holder, a tank too unless invulnerable, so the tanks run them across. Six towers; an empty one's Eternal
  Conviction kills everyone but the tanks. The Dragon's Rage wants four, none of them hit by a leap.
- Quaga and busters: he keeps the facing he landed with until 73.2. Whoever Heavenly Heel hits needs an
  invulnerability for the Mights after it.
- Sanctity of the Ward: Ser Zephirin on an intercardinal, the eye at 90 to 270 degrees from Thordan, two swords whose
  Severs alternate (three to a stack), and the paladins' charges, which leave nine Brightspheres.
- Prey and comets: Prey on two of one role group, eight towers, Heavens' Stake (its fire stays), Hiemal Storm on all
  four DPS or all four supports (its ice stays), seven Holy Comets at each Prey's feet, eight more towers and Faith
  Unmoving. Comets within 5 y of each other link, those of one drop too, and each then casts Holy Impact on everyone:
  two kill a tank too. `DsrP2Puddles` leave Burns or Frostbite and fail the run.
- Ultimate End: twelve knights round the wall, his kneel, then two Broad Swings from the middle, each to one side, the
  other and behind.
- What costs a Damage Down and the run: Heavy Impact's rings (one within 3 s of Lightning Storm kills all but a tank),
  a pool, a gaze, a Broad Swing. A swing of his on a non-tank costs the run alone. A human tank's own mitigation: 25%
  for a Might or a Mercy's cone, 35% for a bash, 30% for Heavenly Heel.
- Rolls (`DsrP2KingThordanState`): all with a row but which knight dives from where, whose feet Hiemal Storm goes to
  and which spots the towers take.
- A later start leaves out, at Skyward Leap, the Mercy and the last rings, and lays fourteen comets at Ultimate End.
- The strat (`DsrP2KingThordanLpduAi`): main tank north under its invulnerability for the first Mights, the party in
  one stack south.
  - Strength: group one at the safe line's number end, group two at its letter end, walking in by where Ser Guerrique
    stands. The marked go 97 degrees either side of Thordan and opposite him, each to the nearest and ahead of a
    human's pick; each tank fetches the tether from the paladin across and runs it 17 degrees past Thordan.
  - Busters: the off tank provokes for the Heel and the main tank takes him back; a tank's seat on a job without
    Provoke is provoked for. The party stands across from a human main tank, wherever it holds him.
  - Sanctity: group one away from Ser Zephirin, group two towards him, a sword on the wrong side changing places with
    its role partner; 12 degrees off the axis at the wall, then 33 once the sphere in front has burst. A bot whose
    human partner took its side takes the other.
  - Prey: pairs on the cardinals, MT R1 north, H2 M2 east, OT R2 south, H1 M1 west; a Prey on the east or west changes
    places with whoever of its group stands north or south, clockwise first. Prey's group takes the outer towers, the
    others the second outer one or an inner one. Both Preys run clockwise along the wall to the cardinal across in
    seven drops, over 5 y a step, and Sprint for the last stretch; the rest ride the push to the last towers,
    cardinals for Prey's group and the next intercardinal clockwise for the others, and whoever is outside holds
    against it.
  - Broad Swings: behind him, then to the side he swung first.
- The human suite adds every leap, tower, tether, sword, side, Prey pair, corner and swing, a main tank holding him on
  all eight sides, and a tank's seat on another job.
- UNVERIFIED, with what settles each:
  - Weather 45, matched by eye to a clear's video; what 13078, who stands at (0, -19) from Prey to Ultimate End, looks
    like: in game. That a knight nobody can target is in the enemy list: a video with the list in view.
  - Whom The Dragon's Rage goes at: the nearest to him; one of the unmarked at random fits as well. More logs.
  - The length a paladin's tether must have for a bare tank to live (24 y; some lived between 22 and 24) and that one
    holder never takes both: more logs, or stepping into the second line in game.
  - When a comet takes its spot (1.17 s before it lands) and the 5 y two link within; the puddles' 7 y, how soon they
    hurt (fire 1.4 s, ice 2.3 s) and how long into their fading: a video.
  - That Hiemal Storm never mixes the two groups: the logs can't tell the two of a pair apart.
- Not played: Aetheric Burst, his enrage; his fall, which clears see from 170 to 197; running about under Hysteria.
  The narrator's box comes on every start from the pull, the fight's on the first pull of a visit only.
- Owed in game: the pools growing; both tethers passing as the tanks cross; the eye opening, glaring and closing; the
  spheres and comets coming and going; both puddles' looks and edges; the push held and not held; his kneel, rise and
  walk at Ultimate End; his bar going down.

## DSR P3 Nidhogg
Upstream's `Scenarios/Dsr/P3Nidhogg/`, corrected and carried on to his fall: from the narrator's line, 3 s before his
Final Chorus, to 115.15, two seconds into his enrage's bar, in three parts (`DsrP3NidhoggParts`): Dive from Grace (0,
the whole phase), Drachenlance (68.08) and Last stand (90.30, once the last clones have left). Multiplayer, as
upstream made it. Both strats are `DsrP3NidhoggAi`: EU `[LPDU] Light PF`, first and the default pick, which is
upstream's Easthogg on LPDU's spots, and NA Westhogg (NAUR).
- Changed from upstream's: every time, the clones' last turn to whoever is closest 0.6 s before a Geirskogul line's
  bar, the two Soul Tethers' first holders (two of the six non-tanks, drawn last so that no seed's other rolls moved),
  what a mistake costs, the battle to the south, and everything after the tethers: five swings, a second Drachenlance
  due south wherever the main tank stands, Revenge of the Horde and his fall.
- What costs a Damage Down and the run: a wheel, which also pushes 10 y unless Arm's Length or Surecast is up; an
  unsoaked tower on anybody not burning; a Geirskogul line on a tank. What kills: a jump or a tower on somebody still
  burning from one; a line on anyone else; Drachenlance's cone; fewer than five in the Eye of the Tyrant; a Soul
  Tether on a non-tank, and both on one tank without its invulnerability (`SoulTetherTaken`, sim-only, since the two
  hits leave no vulnerability between them). Whoever a jump clips besides its jumper is thrown into the wall.
- The invulnerability is a peer's too, on the host: `HeardInvulnerabilities` reads `SimParty.ActedElsewhere`, which
  `MultiplayerManager` feeds with what a peer reports, and the host gives that report 0.3 s to arrive. A human tank's
  own mitigation is 50% for one tether, asked of a peer by the job it plays (`TankPresses.OnATankJob`).
- Rolls (`DsrP3NidhoggState`): a row each. Both tethers on one player, or either on a tank, is a conflict. The two
  holders are the host's alone: a peer's strat reads the tethers off its world.
- A later start puts the burns where a whole run has them: at Drachenlance on those who soaked the last dive's towers
  (the strat's own soakers, since no jump was played), at Last stand on everybody.
- The LPDU strat:
  - Dive from Grace: he is held north at (0, -7.5). The numbers spread to show their sides, #1 6 y and #3 11 y out
    west, south and east, #2 8 y out north-west and north-east. A bot leaves the side a human stands on (within 3.5 y
    of its spot at 24.5) or, on arrows, goes by its jump: circle south, up arrow west or north-west, down arrow east
    or north-east, arrows facing east. #3 soak and bait the first towers, the side #1s the second, the #2s and the
    south #1 the third.
  - Counted towers: main tank and R1 north-east, H2 and M2 south-east, off tank and R2 south-west, H1 and M1
    north-west; a tank or melee whose tower wants one goes clockwise, else counter-clockwise, else across. Nobody
    stands on a tower's middle, where the tethered clone's line would run through them; healers and ranged bait the
    lines past their own towers, whoever stands nearest baiting a melee's.
  - Soul Tethers: the holders walk out on the east or west cardinal; the main tank takes Nidhogg's under him and the
    off tank the clone's under the clone. A bot tank adapts to a human one until 87.0: it takes the tether the human
    left, keeps clear while the human holds both under its invulnerability, takes the nearer one off a human who holds
    both without it, and presses its own when it holds both itself.
  - Last stand: the main tank at (0, 5.4) with him facing south, stepping out east for the second cone, the rest from
    north-east round to west.
- `DsrP3NidhoggStartFromTests` plays the later starts in a host's session with every other seat a bot peer, and
  `DsrP3NidhoggPeerTankTests` a human main tank's invulnerability as host and as peer. The human suite adds every
  number and side, either tether first, arrows faced 5 degrees off, and a human tank taking either tether, up to 4 s
  late or both in the middle.
- UNVERIFIED, with what settles each:
  - Drachenlance killing a tank (worked out, about 145,000): a log of a tank in it.
  - The jumps' and towers' status amplitudes (84 and 3000): the client's own status text beside a log's bytes.
  - How his fall looks (he is out of sight 6.3 s after it), and weather 66 through the phase: a clear's video.
  - Whom the Eye of the Tyrant goes at among the five; rolled evenly, since the logs' hit list doesn't say.
- Not played: his hurried second Drachenlance when he falls under about 5% before the last swings; King Thordan still
  standing where P2 left him for the first half second; the 12 s between his fall and P4.
- Owed in game: Hraesvelgr, the dragons and the soldiers to the south; the wheels' push and a jump's throw; both
  tethers' lines and hand-over; the second cone's ground marker due south; the music stopping with his fall.

## DSR P4 The Eyes
`Scenarios/Dsr/P4Eyes/`, from Nidhogg's fall to the last eye down, in four parts (`DsrP4EyesParts`) on a clock whose
zero is both eyes moving out from Estinien: The Eyes (-12, the whole phase), Hatebound (13.5), Mirage Dive (40.0) and
Steep in Rage (63.5). The red eye is the left one, east at (10, 0), Clawbound; the blue one the right one, west at
(-10, 0), Fangbound, and starts at half its health.
- The opening: both Souls 3.03, 5 y round one rolled player and round Alphinaud; whoever misses one can hurt only one
  eye, which is a failed run. Each eye swings at its own tank at any distance and can be provoked.
- Hatebound: four red and four blue chains, any four of the eight. The trades are the world's (`DsrP4Chains`), not the
  bots': a red and a blue player within 1.2 y of each other trade, whoever they are and wanted or not, unless either
  is still held by the last trade (3.0 s); the closest pair first; nobody in the chains' first 1.9 s. Someone who dies
  takes their chain with them.
- The orbs (`DsrP4Orbs`): two yellow at (±17, 0), four blue at (±10, ±7). The first to touch one pops it, whatever
  their chain, and it reaches as far as its own hitbox, which grows from 1 to 1.5 and 2 y. A yellow one is shared by
  two (alone it is a tank buster), a blue one is for one, and both leave a burn for 12 s that makes a second orb
  lethal. One left up goes off on everybody: a Damage Down, and death to anyone burning. Chat names the orb and who
  should have taken it.
- Mirage Dive: four pairs, each at two of the four red spots north to south (far north, near north, near south, far
  south), 4 y, with Piercing Resistance Down for 13 s, so the first pair's is gone by the fourth. A second dive in
  that time kills, and chat says nobody took their red. Whoever else stands in one is thrown.
- Steep in Rage from each eye still up: one is healed through, two kill everybody.
- Health (`DsrP4EyesHealth`): here it decides. The party wears both eyes down on the clears' medians, and the hits on
  the chains do the rest as they land: on red an orb takes 4% off the red eye, a dive 5%, a raidwide 0.5%; on blue an
  orb heals the blue eye 30%, a dive 10%, a raidwide 0.1%, and an orb or a dive on blue is a failed run. A clean run
  drops the red eye with the last dives (61.46) and the blue one just after its Steep in Rage (71.80), or during the
  bar (68.89, a settings row). An eye left with more falls that much later, and with either up as the gauge fills
  (77.91) Nidhogg rises for Revenge of the Horde.
- Rolls (`DsrP4EyesState`): who is dealt red, the marked player, each dive's pair of spots. The chains have two rows,
  your own first chain and how many of the tanks and melee are dealt blue (as many pairs trade before the orbs); where
  the two can't both hold, the number of trades gives way.
- A later start deals the chains as the strat has passed them on (`DsrP4EyesState.AfterTheDives`), with the Souls and
  burns still running. Chains, tethers and who gave a status wait until the client has the eyes.
- The strat (`DsrP4EyesLpduAi`, Tenstrike Eyes): one goal a frame for each bot out of what everybody holds at that
  moment, so a human's trade, wanted or not, changes what the bots do next. The walks are `ContactTraffic`'s, which
  keeps two players who have nothing to trade apart, and everyone off an orb that isn't theirs.
  - Everyone takes the blessing on Alphinaud's south stack. Then tanks and healers east, DPS west, the main tank on
    the left eye and the off tank on the right.
  - Tanks and melee want red: whoever holds the wrong colour trades in the middle from 20.9; the one bot left over
    walks to a human who hasn't come, and at 25.6 everybody goes with what they hold.
  - Yellow: the red tanks east, the red melee west, stepping in once the partner is by. A human who heads for the
    other side is given it and one of that side's bots crosses over.
  - Passing on: to the healer or ranged of the own corner, or to the nearest blue player without a burn; a blue bot
    walks to a human who still burns with red.
  - Blue: healers NE and SE, ranged NW and SW, from 32.55; a human takes the one it stands at and the bots what is
    left.
  - Dives: a column, far north the physical ranged, near north the regen healer, near south the shield healer, far
    south the caster, the four blue ones on the blue eye. After each of the first three pairs the two hit step toward
    the eye and their reliefs out: the tanks, the melee, then the first two hit, the more northern to the more
    northern. A human relief is given whichever of the two they set off for, and a red human who takes another's spot
    keeps it.
- The human suite adds either chain with every number of trades, every pair of first and third dives, the other side's
  yellow orb, waiting to be traded with, and relieving the other of the two hit; nobody may trade more often than the
  deal asks for. `TradeSeeds` (48) widens the trades counted.
- UNVERIFIED, with what settles each:
  - How near two players must be to trade (1.2 y between their middles), and that an orb reaches just its own hitbox:
    in game, two players closing in on each other and one walking up to an orb.
  - When a yellow orb left up goes off (28.55) and what it does, what a blue player hit by one heals, and several blue
    ones left up hitting everybody once each: a log of each. All are taken as one blue orb's.
  - Which sheet the gauge's row 0x35 is of, and that the orbs' growth takes a ModelScale row
    (`IGameData.ModelScaleRow`, which the tests' sheets don't have): how both look.
  - The weather, 3 as in P6 against 170, and whether a fallen eye leaves the enemy list at once: a look in game.
  - Whether both eyes cast Creeping Shadows at the enrage, the fallen one too, and when the spirits' tethers drop.
- Not played: a red eye's Steep in Rage bringing a fallen blue one back by its 0.1% heals; what a player without a
  Soul no longer deals.
- Owed in game: the opening; the orbs growing and popping; the chains' lines through a trade; both bars, an eye
  sitting at 1 health; the gauge; a dive's clone and its throw; the enrage.

## DSR Rewind
`Scenarios/Dsr/IntermissionRewind/`, the way back through P1's Vault after P4, from the end of the cutscene to
Haurchefant's thanks, 57 s, in four parts (`DsrRewindParts`) on a clock whose zero is the fall of P4's eyes: the
Planar Prison (13), Haurchefant (23.5), Brightwings (29) and the spear (53). It rolls nothing, and nobody swings.
- The prison and the cuts are P1's, but the last pair drops its puddles where it stood, with nobody left to come in
  after it.
- The limit break: a tank's limit break 3 has to be on Haurchefant as the spear hits him at 27.62. It reaches him 1.2
  s after its press and has to find him there, so the press is good from 23.6 to 26.7. The gauge comes full out of P4
  (`TopP6LimitBreaks`) and one limit break of any kind spends it. Held up, he keeps the spear off until Charibert
  leaves and the party breaks it at 67.0. Otherwise he falls, the run has failed, and chat says why: nobody pressed,
  too late, before he had run in, or the gauge spent on another.
- Settings: "Tank limit break" (by LPDU's list, you, the main tank, the off tank) and "Group one baits" (east or
  west). "You" on a seat that is no tank, or with other players in the party, is a conflict and goes by the list.
  `PlayerPressesItsOwnLimitBreak` (internal) is for headless runs whose player seat presses for itself.
- A later start finds both long bars as far along as they would be, the limit break spent with what is left of it on
  everyone, and the last pairs' debuffs and puddles still to come.
- The strat (`DsrRewindLpduAi`): the limit break at 25.25 from the first tank on LPDU's list (WAR, DRK, PLD, GNB) by
  the jobs the two play. A bot tank, or a human's seat on another job, is pressed for; a human tank who is due presses
  its own, and nobody covers for it, but for a dead one the other presses. The pairs bait as in P1, group one east.
- UNVERIFIED, with what settles each:
  - The latest press that still saves him (on him by 27.94), and that one before he has run in doesn't find him: a log
    of either. How long it takes to reach him, read from four pulls.
  - That he falters as Pure of Heart lands: he does with the first hit that leaves him half his health or less, which
    in most clears is that one.
  - The ring of chains' look (event object 2012801 on Grinnaux, gone 3 s after the prison). P1's list for the prison,
    the cuts and the ground looks holds here too.
- Not played: the cutscenes before and after; Pierce landing at 69.3, since the spear always breaks first; the fight's
  return to P2 once Haurchefant is lost; a healer's part in keeping him up.
- Owed in game: a human tank's own limit break 3 on each tank job, with its status on Haurchefant; the gauge; both
  health bars; his kneel, run, pose, falter and stand; the spear's fall.

## DSR P5 King Thordan II
`Scenarios/Dsr/P5KingThordan/`, from 2.5 s before Incarnation's bar (the clock's zero) to his yielding, about 189 s,
in seven parts (`DsrP5KingThordanParts`): his arrival (-2.5), Wrath of the Heavens (19.5), Quaga and busters (54.9),
Death of the Heavens (80), Doom and symbols (113), Meteors (122.5) and Second busters (135.85, his return).
- How it hosts upstream's two drills: each scenario's `Run` is split into an internal `Play(world, rolled, ai, court,
  startsAt)`, which takes its rolls and `DsrP5Court` (the king, eight knights and three dragons, spawned once a run)
  from whoever hosts it and plays on its own clock from `WrathClock` (22.78) and `DeathClock` (83). Without a court it
  spawns its own and plays by the same rules.
- Wrath of the Heavens: two Spiral Pierce tethers and the blue marker, Thunderstruck on two, the charges, the
  Cauterize marker, Twisters under everyone, eight cones at the players, four Altar Flares after one player and five
  Liquid Heavens from another, both dragons' Cauterize, Empty Dimension round Grinnaux, Chain Lightning.
- Busters: a tank Heel has hit dies to a Might after it without an invulnerability. Both, and his swing, are P2's.
- Death of the Heavens: the Eye, Doom on four, Heavy Impact's rings, three dives, Lightning Storm, Wings of Salvation
  whose puddles wash a Doom off, Twisters, the symbols, Faith Unmoving from the middle, both gazes, Holy Chain and
  Heavensflame.
- The Meteor Circles: the limit break takes what it reaches as it lands (a caster's 15 y round where it is put down, a
  physical ranged's a line 30 y long and 8 y wide, a melee's its one target) and the party the rest on the clock,
  clockwise from the east, so the north three come last (`MeteorsFallAt`). Each circle it should have taken costs 1.55
  s more, and one still up at 139.0 wipes the party. The gauge (`TopP6LimitBreaks`) is full for them only when nobody
  is missing.
- His return hangs on the last circle, and everything after counts from the second Quaga (138.05). He breaks off his
  enrage's bar and yields.
- What costs a Damage Down and the run: Altar Flare, a Heavy Impact ring (one within 3 s of Lightning Storm kills all
  but a tank), either gaze, Holy Chain, and Chain Lightning on a neighbour who is a tank. Everything else done wrong
  kills.
- Rolls (`DsrP5Deal`, from forks `"dsr-p5-wrath"` and `"dsr-p5-death"`, drawn again until every pick holds):
  Thunderstruck can fall on any two of the eight and Altar Flare on any of the four marked, which upstream's drill
  never dealt; the circles go to the two Dooms farthest apart in the line. The line's order is the bots', with a row
  for a seat's place; a seat at an end of it that asks for a Doom with a triangle or a square and for no place stands
  one in. "Heavenly Heel" (Invulnerability or Swap) and "Meteor limit break" (Caster or Physical ranged) pick how the
  bots play. Internal pins: `Parts`, `WrathPin`, `DeathPin`.
- A later start gives a cast found under way a bar as long as what is left of it, filling from empty, since a peer is
  sent a bar's start and not how far along it is; each waits for the client to have its caster. Left out: the
  washed-out Doom puddles still fading as Meteors begins.
- The strat (`DsrP5KingThordanLpduAi`):
  - Wrath, Vedrfolnir as north: Ignasse's tether south-west, Vellguine's south-east, blue north-west, the other five
    east (MT, OT, M1, M2, H1, H2, R2, R1 north to south); nobody moves before 41.32. Cones at bearings 45, 74, 103 and
    134 for the four in the east, 232, 269 and 313 for the west three and the rim across from Grinnaux for the
    Cauterize player. The two baiters walk theirs off, Liquid Heaven along the east and Altar Flare round the west, on
    ways a player who never sprints keeps ahead on; then all inside Grinnaux's ring, the two Thunderstruck behind him
    left and right.
  - Busters: the main tank takes Heel 1 and its Mights under an invulnerability and the off tank provokes at 79.6, or,
    on Swap, at 73.0. At 73.6 the other tank provokes on either plan if whoever took Heel has no invulnerability up,
    so a human tank may play either. The off tank takes Heel 2, and on either plan they swap for its Mights.
  - Death, Guerrique as north: the line H1 R1 M1 MT OT M2 R2 H2 west to east, Dooms a step north and the others south;
    Lightning Storm's eight spots in the line's order (Dooms west, north-west, north-east, east; the others west,
    south-west, south-east, east); circles west and east, the inner Dooms south-west and south-east, their partners
    across from them, crosses north and south, the one farther north, or west, going north.
  - Meteors: the caster's limit break 3 on the north circle from 124.2, the party on the rest from the east round. The
    physical ranged presses instead on that pick, along a line through the north three, or when the caster is dead.
  - Around a human: bots give up the place a human stands nearest to in the east group, the cones and the symbols'
    ways out, the lightning place it stands on or walks to, and the storm spot it is on its way to for as long as the
    bots can still walk to theirs. A human tank, caster or ranged is waited for.
- The human suite adds every job, side and place in the line, Wrath without a sprint, either lightning place, any
  storm spot of its kind, either tank on either plan, a tank's seat on another job, and either ranged with its own
  limit break. `DsrP5WrathOfTheHeavensScenarioTests` and `DsrP5DeathOfTheHeavensScenarioTests` hold the drills.
- UNVERIFIED, with what settles each:
  - Altar Flare taking no life and leaving a Damage Down (upstream's note; no clear shows anyone hit): a pull where
    one is.
  - Meteor Impact at 139.0: a log of a wipe to it.
  - That the ring behind Lightning Storm kills whoever is no tank: one healer lived through it, on about a thousand
    health.
  - Liquid Heaven's puddles, 6 y and burning from 2.4 s after the drop: a log of someone burning. How near a Twister
    (1 y) and a Doom puddle (1.5 y) must be: in game.
  - His box at 65.32, played by the clock and not by his health: more pulls.
  - Whether the enemy list has the opening's Darkscale and Vidofnir: in game beside a recording.
  - With a Doom dead before the symbols the fight is said to give no crosses and one symbol twice; the sim deals as if
    all four lived, since a death stops the run anyway.
- Ours, where LPDU sets nothing: the line's order, the east group's order, the crosses' sides, and the gauge's
  numbers, read off a few pulls.
- Not played: the cutscene before he lands and the checkpoints with it; pushing him early or killing him outright.
- Owed in game: the three dragons' tethers and leaving; the knights' and dragons' warps in both Heavens on one set of
  actors; the puddles; the Eye; the circles' look and both limit breaks on them; the gauge filling; his return, kneel
  and leaving; the shouts' voices.

## DSR P6 Nidhogg and Hraesvelgr
`Scenarios/Dsr/P6NidhoggHraesvelgr/`, from the narrator's box, 3.5 s before both dragons turn targetable (the clock's
zero), to both of them down at 170.51, in five parts (`DsrP6NidhoggHraesvelgrParts`): Wyrmsbreath (-3.5, the whole
phase), Akh Afah and Hallowed Wings (27.0), Wroth Flames (60.9), the second Akh Afah (96.2) and the second Wyrmsbreath
(129.8). It plays upstream's Wroth Flames drill as a part of itself (`DsrP6WrothFlamesScenario.Attach`, its state from
a fork of its own): the orbs, the Flame Blasts, Akh Morn's fires, the flames and Hot Wing or Hot Tail are the drill's
pieces, attached to the phase's dragons.
- Nidhogg stands at (-22, 0) and Hraesvelgr at (22, 0). They never turn or walk, only fly to a dive's start and back,
  and each swings at its own tank.
- The battle to the south stands from 1.96 to the end, without Hraesvelgr's body, in a later start from its first
  frame: a dragon each against Haurchefant, Ysayle and three soldiers, and one with nobody to fight. All swing every
  3.03 s but Ysayle, who casts Blizzard every 3.08 s and swings between her bars.
- The health is shown on a set course and never judged: round each Akh Afah it runs as far apart as the roll says, so
  the tether between the dragons comes, says whom to hit and goes.
- What fails:
  - Wyrmsbreath: one breath alone boils or freezes, a mistake the first time and what each wants the second. Two of
    the same breath kill; so does a tether under 21 y, Swirling Blizzard past 20 y, the glowing dragon's cone, or a
    tank within 15 y of Staggering Breath's. Both orbs take both tanks and nobody else.
  - Mortal Vow with nobody within 5 y goes back to Nidhogg and fails; with two, the second gets Suppuration and it
    fails.
  - Akh Afah: three live in a stack, two don't, and nobody lives in both. Hallowed Wings' half and Nidhogg's lane
    kill; a plume kills a non-tank, and two at once a tank.
  - Wroth Flames as the drill has it, but a Flame Blast, and an Entangled Pyre for those its flames had not just
    burnt, is a Damage Down and a failed run. A fire burns 6 y from 2.2 s after it shows, the drill's from 1.8.
  - The last Cauterizes: whoever is in a lane without the other element dies, and the front body has to be a tank.
    Under Pyretic the first action or step fails and the second, a second or more later, kills; auto-attack left on
    counts once, and only with a dragon in its reach. A Touchdown kills within 10 y.
  - Hraesvelgr's oath: one of his own hits killing anyone takes Solemn Vow off him, and every hit of his but his swing
    then kills short of an invulnerability or a tank's limit break 3. A death ends the run 5 s later and with God Mode
    on nobody dies, so it shows only within those.
- A human tank's own mitigation: 30% for Staggering Breath, 25% for a plume, 56% for the front of the last dives.
- Rolls (`DsrP6NidhoggHraesvelgrState`): a row each but for Akh Morn's four targets. A tank's tether, a fourth of one
  breath, a Vow on a non-DPS, a stack on a non-healer and too many of a flame are conflicts.
- A later start has Mortal Vow on whoever LPDU's order has it with, everyone before still atoning; the breaths'
  Physical Vulnerability Up, 2.2 s of it left at 27.0 with nothing to hit it, is left out. `Parts` plays a first to a
  last part and stops (`PhaseClock`'s `endsAt`).
- The strat (`DsrP6NidhoggHraesvelgrLpduAi`):
  - Wyrmsbreath 1, triangle south: H1 and H2 west, R1 and R2 east, M1 and M2 toward the middle; where two pairs drew
    the same breath twice, H2, R2 and M2 trade. Tanks north, or both at (0, -2.2) when both glow.
  - The Vow: its first holder, then the tanks by job (WAR > GNB > PLD > DRK), the melee who hasn't had it, the caster,
    all passed in the middle but the last, at the north wall. The taker goes to a human holder; a bot stays out when a
    human without Atonement comes to take it instead.
  - Akh Afah: G1 at (0, -4.8), G2 at (0, 6.1), both following a human healer who stands within 6 y of their own spot,
    and from 2.7 s before the hits anywhere. Until then a healer who hasn't come moves nobody.
  - Hallowed Wings: the middle plume by job (GNB > DRK > PLD > WAR), the other by the wall, the six 10 y from both.
  - Wroth Flames: along the wall on wave 3's side, from the west, or from the east if Hraesvelgr takes the west lane,
    a step after each of the second to fourth hits. Then one line from the west, the spreads by melee, ranged, healer,
    tank and the two pairs at 7 and 18, in the middle strip or 14 y out on the side away from the fires. A human in
    another's place in it moves the bots between up one.
  - Wyrmsbreath 2, 5-1 north: H1 south, H2 north, or R2 or R1 there when the healers drew the same; the ice two
    north-west, the fire two north-east, melee outer.
  - The last dives: Freezing in Nidhogg's lane, Boiling in Hraesvelgr's, 11 y behind the tanks at (-9, -19.7) and (9,
    -19.7); a bot tank takes the lane a human tank doesn't. A bot under Pyretic is sent nowhere.
- `DsrP6NidhoggHraesvelgrTimelineTests` holds every bar, hit, swing, stand, flight and status against the clears'
  times with nothing cast besides, and `DsrP6WrothFlamesScenarioTests` the drill. The human suite adds passing the Vow
  off its spot or out of turn, a tank taking the other plume or lane, another's place in the line and in the second
  Wyrmsbreath, a melee waiting in the middle under both glowing mouths, and a healer stacking elsewhere or late. Left
  out: half a second late and walking, a player doesn't get out of Akh Morn's first fire.
- UNVERIFIED, with what settles each:
  - The orbs' arrival and when a fire ends (13.87 s after it shows), from upstream's replay. That a fire reaches 6 y
    from 2.2 s: only one bleed speaks against a smaller fire that burns sooner. A log past 70 s with the fires' own
    spawns.
  - Too much health between the dragons at Akh Afah, said to wipe: not judged. A wipe with the tether still up; also
    whether its line is exactly 3 points.
  - Hits nobody took in a clear: a second breath of one element, Swirling Blizzard, the wings' halves, both
    Cauterizes, a plume on a non-tank, one orb on one tank, Entangled Flames with one or three and what its Pyre
    costs. Wipe logs.
  - Touchdown's falloff (77,500 at 2.7 y, flat 14,300 from 15.9 y out; 10 y here). Which of his hits kill once the
    oath is broken: only Touchdown has been seen, about six times as hard. Which of two in a Vow's circle takes it:
    the nearest. Wipe logs.
  - Whether a step alone sets Pyretic off, how soon after it comes and how often; how long the two bodies lie (3 s
    here), and the locks of the orbs, the wings and the plumes: in game.
  - The model state at the second Akh Afah, and the warps' timelines on Nidhogg's flight and both last dives: a log
    past 98 s. Hraesvelgr as the speaker of his two lines, and that the first needs his oath: one past 28 s with it
    whole.
- Not played: what follows both falls until P7; the enrage itself; the last steps, up to 6 y, that the two far pairs and
  Ysayle's dragon to the south walk in as they come, and her first Blizzard; a tank limit break on a broken oath at the
  last dives.
- Owed in game: the six tethers changing look at 23 y; the glowing mouths and the raised wing beside the head; the
  tether between the dragons; the flights and both landings at Touchdown; Akh Morn's fires' look (their EObj reads as
  an electric effect) and reach; what moving under Pyretic does; the oath breaking; both falls; the battle to the south
  coming in, Ysayle's Blizzards, and none of it in the enemy list, the target cycle or a cast bar.

## DSR P7 Dragon-king Thordan
`Scenarios/Dsr/P7DragonKing/`, from Alternative End to his fall under the enrage's bar at 214.6, in eight parts, one
per Edge (`DsrP7DragonKingParts`), on a clock whose zero is 0.27 s after he can be targeted: the arrival and the first
Exaflare (-11), then 23.7, 48.2, 81.4, 102.6, 128.2, 161.4 and 182.6, each about 1.5 s before its bar. One fixed
script: nothing in the clears strays more than about 0.2 s.
- He stands in the middle and only turns: after his first in enmity between casts, not at all from a bar's start or a
  swing until its lock is over. The way he faces as an Edge's bar starts lays out the whole Edge: its three places are
  180, 300 and 60 degrees clockwise from it (`DsrP7Corner`).
- The eight Edges (`DsrP7Timeline.Edges`), each with a sword: red is Flames of Ascalon, deadly within 8 y, blue Ice,
  deadly past 8 y. Exaflare's rolls three exaflares 7 y a wave forward and to both sides, Akh Morn's hits three towers
  5, 6 and 7 times, Gigaflare's sets off three blasts 14 y out. The towers' and Gigaflares' helpers face south
  whichever way he does, which turns their omens; an exaflare's face the way it heads.
- Trinity, his only auto-attack, twice after each Edge: a 3 y circle on the first in enmity (dark), on the second
  (light) and on whoever is nearest him (both, and Physical Vulnerability Up for 60 s), all picked as the hits land.
  `DsrP7Enmity` is two places: a Provoke takes the first and leaves the second to whoever held it, and a dead one's
  place goes to the next seat alive.
- What kills: the sword, an exaflare; a front tower with fewer than three, a rear one with fewer than two tanks (four
  others), and an empty one, which kills everyone; a Gigaflare within 19 y; Trinity's nearest hit a second time within
  a minute; a tank's own element on five stacks (on four, a human tank needs 20% of its own), anyone else's on any. An
  invulnerable tank lives through all of it, but a sword costs it a Damage Down and the run.
- A Trinity taken by anyone but the one whose turn it was is told in chat at once, by name, and the death texts say
  whose mistake it was where another pays for it.
- Rolls (`DsrP7DragonKingState`): a sword per Edge, a layout per Exaflare, a first blast and a turn per Gigaflare. A
  settings row holds for every Edge of its kind; another says which way the tanks have him face. Internal pins:
  `FlamesPin`, `ExaflareLayoutPins`. A later start leaves the debuffs of the Trinities before it
  (`LeftByTheTrinities`).
- The strat (`DsrP7DragonKingLpduAi`, driven by `UmadBots` like DMU P5's):
  - The main tank has him first through the first two Trinities; from then on the other tank Provokes 0.7 s after each
    Edge's bar starts. He faces north, south from the first Akh Morn to the second, then north. First in front, second
    on a front flank, the party behind, and whoever's turn it is 1.1 y from the middle: M1, M2, R1, R2, H1, H2, over
    and over, the next in that round where one is dead or still vulnerable.
  - Exaflare: beside the rear one, out for red, in for blue, onto its start as it goes off, back after the first wave.
    Akh Morn: G1 left, G2 right, tanks rear, in the half the sword leaves. Gigaflare: across him from the first blast,
    then on round him the way the blasts go.
  - A human tank who turns him the other way takes the party with it, read from where that tank stands until 2.5 s
    before the first Trinity hits and never after an Exaflare, which leaves no time for it. Around the hits the bots
    keep 4.2 y from a human tank, and the bot tank takes the flank it leaves. An Edge a Provoke turned before its bar
    is played as it falls. A seat whose job has no Provoke is Provoked for.
- The Edge and the sword are upstream's drill's (`Scenarios/Dsr/P7ExaflaresEdge/`, `DsrP7ExaflaresEdgePlay`),
  corrected: 212 layouts, where exactly one exaflare is reached by neither other's lines and never do all three head
  square to him (upstream's 200 shut out some the clears have), drawn by weight, the lines stopping 32.3 y from the
  middle. LPDU's dodge is its first strat, upstream's single move the other; both live through every layout
  (`DsrP7ExaflaresEdgeScenarioTests`).
- The human suite adds a human tank who turns him the other way, stands on either flank, holds him among the party
  after an Exaflare or Provokes too early.
- UNVERIFIED, with what settles each:
  - The arrival, all of it a log or replay that reaches P7: the whirl round the king, both white flashes and the floor
    breaking open are map effects whose slots are not known, so none is played and he is seen some 1.7 s early; that
    the storm is weather 170 and his own comes in at the first flash's start; how Estinien and Alphinaud hold
    themselves; that he stands there from -0.8 and which way he first faces; that P6's music still plays at -11 and
    stops at -3.51.
  - How long he holds still after a cast (4.1 s after most bars, 1.5 after a swing): the same.
  - What a thin or empty tower does, how a Gigaflare hurts within 19 y, that a tank's fifth stack kills whatever is up
    and that an exaflare leaves an invulnerable tank nothing: a log with each.
  - The weights of the exaflares' layouts, and where between 31.8 and 32.7 a line stops: more pulls.
- Left out: the interlude before Alternative End (Resentment, Shockwave, the eyes, its lines); P6's battle to the south,
  which still fights through the first 2 to 4 s; the enrage's towers going off; his last line (32613) and the golden sky
  after his fall; the six-man Akh Morn other regions play; Shirk and tank stance.
- Owed in game: the storm and the change of arena; his turns after a swap; the sword's glow and colour; each omen and
  helper effect; his swings at the towers; his fall under the enrage's bar.

## TEA P1
`Scenarios/Tea/`: upstream's `TeaZone` (The Epic of Alexander, territory 887) with NoirMech's `P1` phase beside
upstream's `I1` and `P3`, `P1LivingLiquid/`, the phase's fight from the pull to the kill (next section), and
`P1LimitCut/`, the intermission that ends the phase, which the rest of this section is about: `TeaP1LimitCut`, the piece
that plays it, which Living Liquid plays as its last part (Living Liquid's section), and its own scenario, off the menu
since then, whose tests play the piece alone. Ids and tunables are in
`TeaP1Constants.cs`, beside upstream's `TeaConstants.cs`: NoirMech's nested classes are all `P1`-prefixed and its
fields always qualified, so the two don't collide. Both scenarios were retuned to the pull-log report (above): what
it could not settle keeps an UNVERIFIED mark there, in `TeaP1Actions.cs` and in the scenarios, with the bounds the
pulls leave it.
- The arena has no wall, and whoever goes past its rim (r 20, the zone's `TeaConstants.Geometry.ArenaRadius`, which
  `P1Geometry.ArenaRadius` names) dies at once: `TeaZone.Run` asks the world for the boundary, with NoirMech's reason
  (`WentPastTheRim`) in every phase; upstream's own TEA tests read the environment's action alone.
- The zone's duty data is upstream's (`TeaReplayData`): the entrance barrier (EObj 2000182 at (0, 15)) as the zone
  loads; the arena's slots in one snapshot as the zone loads and again as each later run starts; and 17 invisible 9020
  helpers at every run's start (`ScenarioSession.Start`), torn down with the run, beside P1's own. Every run also sets
  the arena's eight objects and its seven slots one by one (`TeaConstants.ArenaStates`) as it starts. Two waymark
  presets: NoirMech's "EU" first, so it is the default and kept setups don't move, then upstream's "PF Trines", the
  same layout within about a yalm but for 3: EU's 3 stands by the north-west rim, (-6.7, -15.4), where Fate Calibration
  beta's light beacon stands, as LPDU's updated marker set has it (Dec 2026), and PF Trines' south of the middle.
- P1 plays Fair Skies (`TeaConstants.Weather.FairSkies`, 2), the fight's weather until J Kick: a phase that sets none
  keeps the stay's last run's, so a stay that played Wormhole (Beyond Time) would have kept that into P1, since a
  start in the same zone starts in place. The phase's BGM is 706; the fight changes to 723 with J Kick, which ends
  the run here, so that isn't played.
- Limit Cut's clock starts 8 s before the first Hawk Blaster, 2.8 s before the Living Liquid falls, and it ends after
  J Kick; a start at Limit Cut, or the standalone scenario, has the party in the middle and no boss up. Brute Justice
  and Cruise Chaser turning targetable isn't played. Party-only: no solo, no multiplayer.
  - The numbers show from 5.95, the first two together and each later one 0.045 s on.
  - Hawk Blasters (r 10, centred 14 y out, no omen, from 3 invisible 9020 helpers in a `SpawnedHelperPool`) go off in
    pairs on opposite spots at 8.0, 10.2, 12.4, 14.6 and 19.0, 21.2, 23.45, 25.6, each pair 45 degrees clockwise of
    the last and the fifth on the first's spots, and in the middle at 16.8 and 27.8.
  - Cruise Chaser, hidden until he first lands and shown by a warp-in at every landing, cleaves the odd numbers (Alpha
    Sword at 15.4, 20.05, 24.7, 29.35) and charges the even ones (Super Blassty Charge at 16.9, 21.55, 26.2, 30.85).
    He lands behind the odd number, by the reverse of that player's facing, 1.17 s before the cleave, and turns to
    that player again 0.1 s before it, so a number can't step out of its own cleave; he charges from the same spot,
    turned to the even number 0.1 s before, and stays there. The turn 0.1 s ahead is for his model, which shows a turn
    a flush late; he is turned once more as each hit goes off, so a number that crosses his centre inside that 0.1 s
    is still hit. A dead number's hit goes to a random living player. Dead means fallen: a blast's death shows 1 s
    after it (`P1Duration.HawkBlasterDamageDelay`), so a number a blast killed inside the second before he lands or
    aims still draws its own hit.
  - He lands 2 y behind (UNVERIFIED: the logs place him against a running player only as the logging client shows
    that player, a yalm or two behind the server's, which leaves 2 to 4 y).
  - J Kick at 34.05 hurts nobody. Brute Justice casts it himself in the fight, landing at (-6, 0); he isn't drawn
    here, so an unseen helper under his name casts it from there.
- Rolls: the numbers (a permutation of the party) and the first pair's axis, one of four. The settings pin the
  axis and the player's number. TEA has no automarkers: the user removed Limit Cut's (the setting, the State's field
  and the strat's signs), and a setup kept with the old setting still loads, its value skipped.
- A number for another seat needs a host's session, which the scenario doesn't support: a local run shows only
  "Your number". The per-seat rows, `HasPerPlayerSettings` and the one-seat-per-number conflict are there for that
  day and are reached only by tests (`PerRole.ForceSeats`).
- A Hawk Blaster kills. A hit from Cruise Chaser leaves Magic Vulnerability Up (1138, 9.96 s) and Physical
  Vulnerability Up (695, 16.96 s), and a second hit on a carrier of the physical one kills, so each cleave and charge
  may catch only its own number. Both go from everyone as Limit Cut ends, at 32.85, 2.0 s after the last charge. Each
  death's reason states the fight's rule.
- Both of his hits knock back straight away from him, the cleave 5 y at 10 y/s and the charge 20 y at 40 y/s (the
  Knockback sheet's rows 2 and 3), the whole distance: a throw that ends past the rim kills there. The charge throws
  only whoever does not face him as it goes off: one with his centre within 45 degrees of its own facing is not
  thrown, whatever it holds (the engine's `On(NotFacingCaster, …)` round the charge's push; UNVERIFIED where the edge lies,
  between about 43 and 45 degrees). The cleave pushes its odd number whichever way it faces. From the strat's spots a
  charge throws an even number that faces away from him out of the arena, so an even number faces him or holds the
  charge off; one that walked straight onto its spot already faces him. Bots are taken to be immune and hold their
  spots, a headless run's debug-driven player among them. A human is thrown unless it faces him (the charge alone),
  its own Arm's Length or Surecast was pressed in the 6 s before, or a warrior's Inner Release, whose Inner Strength
  holds 15 s: `TeaPresses` hears the press through `IUserActions.Acted`, with "Resolve your own actions" on or off, and
  times it on the run's clock, so the rule holds the same either way: upstream's `JobActions` shows Arm's Length's and
  Surecast's statuses (1209, 160) with the module on or off, but Inner Strength (2663) only with it on, and the rule
  never reads them (the push keeps `ignoresKbi`). It doesn't ask the job: only a warrior's client can report Inner
  Release. Since the merge, upstream's `283e864` reports a press as the id its button is adjusted to, so Inner Release
  comes as 7389 alone: the arm for 38, the Berserk a button may have been placed as, does nothing now, and is left to
  drop with the next change to P1's presses.
- In godmode a player past the rim isn't killed, and the engine's boundary reports it again on every tick it stays
  there (upstream's behaviour, left as it is).
- One scenario instance plays every run of a session. `Run` clears what the last run left on it and replaces the
  press listener, which a scenario can't dispose of as its run ends (`TeaP1LimitCutSecondRunTests`).
- One strat, EU `[LPDU] Light PF` (`TeaP1LimitCutLpduAi`). Numbers 1, 2, 5, 6 take the first pair's blaster in the
  west-to-north-east half and 3, 4, 7, 8 the opposite one, and each group follows the blasts round clockwise, its
  spot k 45k degrees on from its first. On a spot at bearing b the pair hit next stands 14 y out, the odd at b - 2
  turned clockwise along the rim and the even at b - 30, and the group's other pair waits 19.3 y out at b - 4 and
  b - 7 (a charge aimed at an even 1.5 y outward of its spot reaches b - 8 now and then). #1 and #2 are hit on their
  group's spot 2, #5 and #6 on its spot 5, #3 and #4 on their group's spot 3 and #7 and #8 on its spot 6. A cleaved
  odd walks on at once, onto the outer lane.
  - He lands 14.23 into the run for #1, 1.8 s after the blast that frees its spot, so #1 and #2 sprint that walk
    (12.5, arriving about 13.8); every other number has a round or more. Nothing tells a human number 1 so: no run
    talks the player through the fight, and a run with nobody dead prints nothing in chat but the session's start
    line, as `TeaP1LimitCutChatTests` holds with bots alone and with a human number 1 from the first frame. #2, not
    charged until 16.9, needs no sprint.
- The strat turns its odd bots along the rim, but nothing turns a human or puts it exactly on a spot, and both of
  Cruise Chaser's hits pass close to the group's other pair, waiting at the rim:
  - Landing 2 y behind, an odd number's cleave reaches its group's waiting odd bot from about 30 degrees outward of
    the rim, and #5's reaches #4, crossing ahead of it, from about 20 degrees inward (the other odds have 35 or
    more). A step sideways after he lands turns the cleave the same way, 0.75 y for 20 degrees. The waiting odd's
    b - 4 sets the outward limit.
  - A human that stops facing the way it walked in, along the chord from its last spot, faces 22.5 degrees
    outward: on its spot exactly, its cleave still clears the waiting odd bot, by about 0.95 y.
  - A #1 still walking in as he lands has him land behind its walk, short of its spot, and its cleave follows the
    chord from further back: sprinting half a second late it still clears the waiting odd bot, by 0.44 y; walking
    a quarter second late or more it doesn't always (below).
  - A bot caught carries the vulnerability and dies at its own cleave, or at once if it had been hit already.
  - An even number's room is a wedge round its spot, and the other group sets its near and inner edges. He lands
    at about b - 10 on the lane and turns to the even for the charge, so an even within about a yalm of where he
    lands, or inside the lane near it, turns the charge across the arena into the other group (group A, leaving
    its spot 4, for #4's). On the lane it is clear from about 11 degrees behind the spot's bearing; on its spot's
    own bearing from 11 y out to about 15.5, where the charge reaches the group's waiting even bot; at b - 20 it is
    clear from about 12.25 y out. Landing further behind closes the wedge from the odd's side (at 4.5 y, b - 22 on
    the lane is caught in most runs). The human suite holds the lane at b - 20, where the guides draw the even, and
    12.5 and 15.5 y out on the spot's bearing, where its charge clears the waiting even bot by 0.3 y; the other
    edges come from replaying the strat's geometry, not from a test.
- UNVERIFIED in `TeaP1Constants`: the 2 y landing, that an anti-knockback holds from the press and that Inner
  Strength holds his throws off, the 1 s after which each hit's damage shows and the 0.6 s a blast keeps its helper
  (the engine's placeholders). In `TeaP1Actions`: where the charge's facing edge lies. In the State and the scenario:
  how often each axis comes up, that he turns to his number again before the cleave, and that a dead number's hit
  goes to anyone living.
- No source fixes these strat values, so they are UNVERIFIED picks: the run-out from the middle 12 degrees behind
  the first spot for the odds and 16 for the waiting even, the 1 y ring everyone waits on in the middle and the
  2.5 y one for J Kick, when each odd turns along the rim (13.95, 18.6, 23.25, 27.9) and every move's time. The
  turns are literals 0.28 s before he lands: `P1Duration.CruiseChaserLandsBeforeAlphaSword` can't pass about 1.4 s
  without moving the turns and #1's walk (`EachOddFacesClockwiseAlongTheRimAsCruiseChaserLandsBehindIt` fails).
- Change bot movement only with `TeaP1LimitCutLpduHumanTests` and `TeaP1LimitCutLpduMarginTests` green.
  - The human suite plays every number as a human from the first frame, walking or sprinting (#1 and #2 sprint the
    walk onto their hit spot at either pace), reacting 0, 0.25 or 0.5 s late, pressing its anti-knockback or not,
    over every seat. On the spot it is hit on, an odd number faces along the rim, 10 degrees inward or outward of
    it, or the way it walked in, and an even number stands on its spot, 1.5 y outward or inward of it, or on the
    lane at b - 20; one that does not press faces the way it walked in, which faces him from its spot, from inside
    it and from the lane but not from outward of it, or turns to face the rim. Nobody may die, but in these cases,
    each its own test:
    - an even number that neither faces him nor presses: thrown out of the arena, it dies past the rim, and nobody
      else may, nor may its charge catch anyone else, whom a later hit of his would kill after the run has ended;
    - a #1 or a #2 that walks the leg onto its hit spot (`ANumberOneOrTwoThatWalksOntoItsHitSpot...`): #2 loses
      nobody at any reaction time, nor does a #1 that sets off the moment the blast goes off; a walking #1 a quarter
      second late is short of its spot as he lands, and its cleave catches its group's waiting odd bot in 12 of the
      40 runs on the usual rolls, half a second late in all 40, and the case loses exactly those, and only bots to a
      second hit of his.
    Both counts hang on where he lands against a number still walking (the 2 y, and that he takes its facing),
    neither of which is measured: the test holds them exactly, so a change to either fails it until they are counted
    again.
  - The margin suite measures the bots' clearance from every blast, cleave and charge on every axis, with him
    landing 1.5, 2, 3 and 4.5 y behind and the odd number turned 5 degrees either way. Its `Usual` rows hold at
    `P1Geometry.CruiseChaserLandsBehind` and were measured at 2 y: retune them with it. A middle blast is held apart
    for #6, which walks out from its spot 5 to the outer lane through the inner lane's inside as the second one goes
    off (3.94 y outside it on its line, against 4.0 for a bot on the lane). At that distance it also
    turns the odd 15 degrees either way, held only to catching nobody. A turned case fails unless he cleaves
    along the turn it gave the odd, so one the strat's own turn overrode can't pass as measured.
  - The rule tests play no strat (`TeaP1LimitCutStage` puts every seat where the fight asks) and pin the landing
    at 3 y, whatever the constant says.
- The gate has no `-Phase` for TEA; its human suite is the `tea-p1-human` bucket. Off the menu, it has no sunny day
  of its own: Living Liquid's plays it after the fall.
- In-game checks owed: he lands 2 y behind each odd number; an even number that faces him stays put under the
  charge, and one turned away is thrown; both vulnerabilities leave the party list about a second before J Kick.

## TEA P1 Living Liquid
`Scenarios/Tea/P1LivingLiquid/`, "Living Liquid", first under TEA: the fight from the pull to the Living Liquid's death
and on through Limit Cut to J Kick, in four parts (`TeaP1LivingLiquidParts`), each on its own clock: the pull (the
fight's clock, from the first hit on the Living Liquid), Protean 1 (60.9), Cascade 2 (84.8, so 23.9 s into a run from
Protean 1) and Limit Cut (121.7, its clock as the TEA P1 section has it, so the Liquid falls 2.8 s into it). A run plays
from Start from (Start from), the pull by default, through the kill, 124.5 s from the pull, to J Kick, 155.75 s from
it, its track from where the fight's clock stands as it starts. A headless run can pin both ends with the internal `Parts`, as the P6 Gauntlet's: never
shown, never serialized and never kept by `SetupMemory`. One strat, EU `[LPDU] Light PF`; party-only, no solo or
multiplayer. The pull has its own section below; this one is about the two later parts and what all three share.
- Script and check: no enmity and no health are played. The raidwides (Cascade, Splash, both Hands) hurt nobody,
  Hand of Pain never fails, and the Living Liquid falls on the timeline, 39.7 s into Cascade 2, where Limit Cut takes
  over (below); the enrage isn't played. Positions are played for real and the human's own presses are heard. A mistake kills by
  the fight's own rule, with the reason, never a strat spot. No run talks the player through the fight: nothing in
  chat names a seat's duties, and a run with nobody dead prints nothing but the session's start line, as
  `TeaP1LivingLiquidChatTests` holds with bots alone and with a human from the first frame, a damage dealer that feeds
  its Jagd Doll by the doll's bar among them (the pull, below).
- `TeaP1LivingLiquid` (`TeaP1Mechanics.cs`) is the one piece that plays both bosses and every attack, as
  `TopP6AlphaOmega` does for P6, each boss a `TeaBoss` and each tornado a `TeaLiquidRage`; it ticks them, as it decides
  everything else, only while its `Played` holds (until the Liquid falls). The scenario's three methods read as the
  timeline (the pull's is below):
  - Protean 1: the telegraphed Protean Wave's cast 4.8 (lands 7.8), Hand of Pain 5.0, the first unseen set and the
    Sluices 9.9 (the Sluices land 12.9), the second set 13.0, the Drainage tethers 17.5, six Splashes from 19.1,
    1.12 s apart, Drainage 24.7, with which the first tornadoes leave;
  - Cascade 2: Hand of Pain 0.25 (24.15 in a run of both parts), Cascade 1.9, landing at 5.9, and the second
    tornadoes 1.4 s after that; Liquid Gaol 10.05 and Throttle 10.5, running out at 20.5; Protean Wave 18.15 (lands
    21.15), Hand of Pain 20.1, the first set and the Sluices 23.25, the tornadoes' telegraphed waves aimed 24.2 (land
    27.2), the second set 26.3, the tornadoes' unseen waves 29.25, the Hand's glow 33.15, Pressurize 33.2, with its
    two Emboli showing 0.7 s later and setting off at 38.75, the slam 38.25, the Liquid falls 39.7 and the Hand
    leaves 1.3 s later. Protean 1's Drainage and its last Splash fall 0.8 s into this part's clock: a run that starts
    here has no first tornadoes and goes without both.
  - A cast with a bar decides whom it hits as the bar ends, 0.3 s before the time it lands. No Fluid Swing or Fluid
    Strike falls in these two parts; the pull has five.
  - Its 17 invisible 9020 helpers, the fight's own count, are a `SpawnedHelperPool`, every helper cast going through
    `CastFromHelper`; the most busy at once is 11, in Cascade 2, and 3 in the pull
    (`TeaP1LivingLiquidHelperBudgetTests`). They stand beside the zone's own 17, which P1 doesn't cast from yet
    (Merging).
  - The bosses, and a Protean 1 start's tornadoes, are spawned in `Run` itself, ahead of the strat's `Run`: the
    strat's first move reads where the Liquid stands, and events of one time fire in the order they were added.
- The tornadoes (`TeaP1Tornadoes`, `TeaP1TornadoLayout`): three Liquid Rages 15 y out on three quarters, each with
  a puddle, and the quarter without one names the frame everything is written in (relative north; the tornadoes are
  then West, Middle and East). A puddle (7.6 y, UNVERIFIED: at least about 7.4 and under 9.0) holds Dropsy (289, which
  shows no time and which no cleanse takes off) on whoever stands in it, and one tick of Dropsy kills, short of a
  tank's invulnerability. Dropsy goes as they step out, so whoever is out before the tick is unhurt. Each seat ticks
  every 3 s on a clock of its own, whenever it stepped in, so the first tick falls at once or up to 3 s later: the
  State rolls the eight clocks from a fork (`"tea-p1-dropsy-ticks"`, `DropsyTicks`, which a headless run pins for all).
  In 352 stays in public pulls (Dec 2026) the first tick came 0.0 to 2.98 s in and a second 3.0 s after it. The first
  killed 93, for about a million each; the 67 it spared were all warriors and dark knights, taken to be under their
  invulnerability; and the 192 stays that ended before a tick hurt nobody. New water gives nobody Dropsy for 2.8 s
  after its tornadoes show, 4.2 s after the Cascade (no gain in 17 pulls came sooner than 4.22 s after it); a start at
  Protean 1 counts the same 2.8 s from the run's start, though its water has long stood by then. Bots walk round each
  puddle as an obstacle, from the moment it shows. The first set leaves with Drainage and the second as the
  Liquid falls, water and all (UNVERIFIED when the fight's second set goes; the first set's water still gave one player
  Dropsy 0.2 s after Drainage, and its tick killed them 0.9 s later, which isn't played).
- Targets: the Living Liquid on the main tank's seat and the Liquid Hand on the off tank's, from 0.5. A boss stands
  still, turned to its target, while that target is within 3 y past their two hitboxes (7.0 y from the Liquid's
  centre, 5.1 y from the Hand's), and beyond that walks after it at 9 y/s until it is within 2 y past them (6.0 y,
  4.1 y): `TeaBoss`, on a `TeaBossWalk` of `P1Rules`' three values, from the scenario's `Tick`, since the engine's
  `Follow` walks up to the hitboxes whatever the distance. The Hand's stop and the walk speed were measured; the
  Liquid's stop was seen twice and both set-off distances are taken for an auto-attack's reach (UNVERIFIED). A
  Provoke on either boss gives it to whoever pressed it (the pull, below); nothing else changes a target.
  - A main tank that steps more than 7 y from the Liquid drags it, and its tether fetch does: the bot's by up to
    2.7 y, most where its own tether is the second to come free (the west one starts on the main tank itself, or its
    own starts on the off tank). Protean 2's spots, round the Liquid and beside the tornadoes, are spaced for a
    Liquid on the middle. The bot leads it back when it stands more than 0.7 y off; no move of the strat's reaches
    a human, which leads it back itself or not at all. The suite's human drags it a yalm and a half taking
    its tether where the line is nearest, and 2.2 y taking it by its tornado; left there it costs nobody. A Liquid
    left farther off than that is not played.
- The facing lock: from a telegraphed Protean Wave's cast until 3 s after its second unseen set, when its next
  auto-attack would go off, the Liquid keeps its facing whatever its target does, and stands still.
- Protean Waves (15 degrees either side, UNVERIFIED, 40 y): the telegraphed cast aims one along the Liquid's facing
  and one at every player but the Liquid's own target as it starts; an unseen set has one straight ahead and one at
  each of the four closest; the tornadoes aim one each at their closest player, telegraphed at 24.2 and unseen at
  29.25. Every wave leaves Water Resistance Down (1025) for 3.96 s, and a wave on someone who carries it kills, bots
  included, short of a tank's invulnerability; a first wave never does, but for an unseen set's wave straight ahead,
  which kills whoever it hits, carrier or not (UNVERIFIED that a tank's cooldowns don't take one through it). Two
  waves that catch one player in one frame are a first and a second. That a telegraphed row leaves the debuff at all
  is UNVERIFIED, since none was seen to hit anyone: the rows seen to leave it are the unseen ones, the Liquid's own
  cone, both cleaves and a Sluice that does not kill. A death in the pull hangs on it (below).
  In the fight the tornadoes' telegraphed waves land 3.88 to 3.98 s after Protean 2's first unseen set, either side
  of the debuff's 3.96 s, and none ever hit anyone: whether one kills a carrier of that set's wave there is a coin's
  toss nobody saw. Here a bar decides as it ends, 3.65 s after the set (24.2 + 2.7 against 23.25), so it always
  kills; retune the 3.96 s or either literal with that pair in mind.
  The telegraphed rows also knock back 10 y straight away from their source (UNVERIFIED: none was seen to hit
  anyone): bots are not pushed, nor is a human whose anti-knockback is up as the bar ends. Whom a wave throws is
  decided then, with the hit; the slide starts as the wave goes out, 0.3 s later, when the client would slide its
  player, the whole 10 y from where the human stands by then (`TeaP1Actions`' own effect,
  `ThrownAsTheWaveGoesOut`), and a throw that ends past the rim kills.
- Sluice: a 5 y circle under each of the four farthest from the Liquid as the first set goes off, lethal 3 s later,
  short of a tank's invulnerability, as a second wave is.
- Drainage: two of the three tornadoes tether a player each at 17.5, 7.2 s before it goes off. The tethers are
  passable and declared player first, as P5 Omega's Blaster tethers are: only a tether's source carries it, and a
  pass skips whoever carries one, so nobody can hold both, a free tank can take a tether from a tank that holds it,
  and two holding tanks can't swap. The fight draws the channel from the tornado to the player; declared this way it
  shows from the player to the tornado. At 24.7 a non-tank seat that holds one dies, so does anyone but the holder
  within 6 y of a holder (a tank seat that holds none too, where the fight's one buster would likely leave a tank
  alive), and a tank seat in two circles, none of which kills a seat under a tank's invulnerability
  (`TeaParty.Invulnerable`); a human tank on a tank's job needs a cooldown under its own
  (`P1Rules.DrainageMitigation`, asked through `DamageCheck.LethalCause` only with "Require tank mitigation" and
  "Resolve your own actions" on, as the Gauntlet asks Cosmo Dive's). In the stack a tether that starts on one of the
  six passes at once to whoever of them stands in its line.
- Throttle: Liquid Gaol, which all three tornadoes cast, puts it on six 0.45 s later for 10 s, and whoever still
  carries it then dies. An Esuna or a Warden's Paean heard on a carrier as it resolves takes it off (`TeaPresses`
  reports the cleanse, with "Resolve your own actions" on or off; one aimed at no party member counts for the
  player). The piece keeps its own list of carriers: a status that runs out is gone before anything scheduled at its
  end can see it, a frame early on a long frame. It drops a carrier whose Throttle the sim took off
  (`StatusLossReason.Removed`, heard through the scenario's `OnStatusLost`): with the module on, upstream's
  `JobActions` gives Esuna and the Warden's Paean their own `DispelEffect`, which lifts the recipient's first
  dispellable status 1.11 s after the press, Throttle being the only one in P1, and reads the recipient off the press
  itself, so a press aimed at the client's current-target stand-in goes to its caster there and to the player's target
  in `TeaPresses`. Either cleanse counts, so a healer's own icon never goes while the run still counts it. The order
  of the cleanses is nobody's rule. A cleanse on a seat that
  carries none takes nothing off, an Esuna pressed before Throttle lands included; the Warden's Paean then leaves its
  30 s barrier on that seat instead, and Throttle doesn't land on a seat one covers (`TeaCleanse.ActionId` tells
  the two apart; UNVERIFIED that the barrier stops Throttle).
- The Hand's last slam: as it glows it takes one of two forms by how far apart the bosses' centres are, the far one
  beyond 15.6 y (it showed the close one up to 15.15 y, never past it, but 14 of 413 far ones showed at 10.80 to
  15.50 y, ten of them on the second Hand). The far form, the sim's palm, slams as Hand of Parting and kills everyone
  unless the bosses are within 6.4 y by then (UNVERIFIED where between 5.58 and 7.15 y the fight's line lies: of 390
  palms, none past 5.58 y killed nobody and none from 7.15 y spared anyone, Dec 2026; the middle taken); the close
  form, its fist, slams as Hand of Prayer and kills everyone within 16 y (UNVERIFIED: all 12 seen killed, the
  farthest 15.75 y apart). Which model state looks a fist and which a palm is UNVERIFIED. The Hand sends animation
  state (0,1) with its form and (0,0) with the slam, and the Living Liquid (0,1) 1.19 s after each Cascade lands; what
  either shows is UNVERIFIED (only the palm's was seen). With the Living Liquid on
  the middle no off tank alone can take the Hand 16 y from it: a fist needs both tanks to part the bosses.
- Emboli: two pairs, one from the pull's Pressurize and one from Cascade 2's. Two orbs show on two tornadoes 0.7 s
  after Pressurize, wait there, and set off 5.55 s after it (the fight's first move line of one comes at 5.67 s, with
  it 0.2 y on its way), at 1.92 y/s, through where a boss stood at the cast and on out of the arena, where each is
  faded out, once, 21.5 y out. One bursts on a player or a boss whose hitbox comes within 1 y of its centre, and
  kills everyone (the Living Liquid was seen to burst them so; UNVERIFIED for the Hand and for a player). In
  Cascade 2 the Liquid falls 0.95 s after they set off, so they can hardly be touched: the rule tests pin faster
  ones. The pull's cross the arena for some 17 s.
- Each death's reason states its rule: a second Protean Wave on a carrier of Water Resistance Down; an unseen set's
  wave straight ahead; a Sluice going off; Dropsy's tick in a Liquid Rage's water; a Drainage tether held by a
  non-tank, a Drainage aimed at someone else, two Drainages, and Drainage without a tank's cooldown; Throttle running out; the palm's slam
  with the bosses apart and the fist's with them together; a touched Embolus; going past the rim. A wave's or a
  Sluice's death shows a second after the hit, as its damage does; what the piece decides itself (Dropsy's tick,
  Drainage, Throttle, the slam, an Embolus) kills at once. Nothing kills once the Liquid has fallen.
- Rolls, each drawn whether or not it is forced: both tornado layouts (8 each; the second may repeat the first), the
  tornado without a tether and the two seats the tethers start on, Throttle's six, the tornado without an Embolus
  and which orb heads for which boss. The pull's own roll, its Emboli, is drawn from a fork of the run's stream
  (`rng.Fork`), never from the stream itself: a draw added there would shift every later roll of a seed, and the
  stream is drawn from again after the State (a tether rolled onto a dead seat). So a later start at Protean 1 or
  Cascade 2 rolls and plays what it did before the pull existed. Settings: each part's Tornadoes (Auto or the open
  quarter); Drainage tethers start on (Auto, The tanks, Others); Your Throttle (Auto, Yes, No). The per-seat Throttle
  rows need a host's session, as Limit Cut's numbers do, and are reached only by tests.
- A later start puts both bosses in the middle, the Liquid turned to relative south-east and the Hand beside it to the
  south-west, in the first tornadoes' frame, which a run from Cascade 2 never shows; the strat's 0 s teleport places
  the party, the player's seat included.
- Limit Cut, the last part, is `TeaP1LimitCut` (the TEA P1 section) on its own clock from 121.7: in a run that played
  the Liquid, its Cruise Chaser and Brute Justice's helper spawn as the Liquid falls (2.8 s in,
  `P1Duration.LiquidFallsIntoLimitCut`) and the bots gather in the middle then; a start at Limit Cut spawns no Liquid
  or Hand, takes no targets and teleports the party onto the middle's 1 y ring at 0, gathering at 0.5, as the
  standalone scenario does. Its rolls (the numbers and the first pair's axis) come from a fork of their own
  (`"tea-p1-limit-cut"`), so a seed rolls the Liquid's parts as before and Limit Cut alike from the pull or from Limit
  Cut. Its rows (First blasters; per seat Limit Cut number, the player's alone shown solo, two seats on one number a
  conflict) sit under "Limit Cut" in the settings. `TeaP1LivingLiquidLimitCutTests` plays both ways in, the forks and
  the rows; the standalone's suites (rules, margins, the human suite) play the piece. The pinned seed rows of
  `TeaP1LivingLiquidHandoverTests` end each run at the Liquid's fall (`Parts` to Cascade 2): the gather would draw
  from the jitter stream.
- The strat (`TeaP1LivingLiquidLpduAi`) writes every spot with the open quarter north and turns it with the
  tornadoes standing then; a bait round the Liquid hangs off where it stands as the move is called.
  - The main tank holds the Liquid by standing 3.9 y from it, well inside its 7 y, whenever it is free to walk. Its
    Drainage spot is an arena point 3.9 y south-east of the middle. At Cascade 2's 6.4, if its fetch has dragged the
    Liquid more than 0.7 y off the middle, it walks across the middle to the far side from the Liquid, 6 y out or as
    far as it takes to stand 7.4 y from the Liquid, which follows onto the middle; at 9.5 it turns the Liquid north.
  - Each tank fetches its own tether (`Intercept`, every 0.25 s from 17.75) and walks it to its spot: the east
    tornado's is the main tank's and the west one's the off tank's, and the middle one's goes to the tank whose side
    has none. A free tank takes its own even off the other tank; only both tanks crossed from the start stay so.
  - Before Cascade 2 lands everyone gathers within 6 y of the middle, inside any new puddle's reach (7.4 y). The
    main tank, leading the Liquid back, then stands up to 6.7 y out until it turns the Liquid at 9.5, with the new
    puddles lethal from 8.3.
  - The healers cleanse at 11.2, 13.7, 16.2 and 18.7, each itself first, then H1 down the party list and H2 up it.
  - Protean 2's two stacks are taken at 12.0 on the Liquid's north-south line, and again, every 0.25 s until 17.75,
    whenever the Liquid stands more than 0.25 y from where they were last taken. The telegraphs are aimed at the
    stacks as the bar shows (18.15) and the 18.7 spots hang off the Liquid, so stacks left where a human main tank's
    Liquid stood at 12.0 put those spots inside the telegraphs. With bots alone the Liquid stands still from before
    12.0 and nothing is taken again.
  - In Protean 2 the healers and ranged bait the tornadoes' aim 8.4 to 8.5 y from a tornado and then sprint in to be
    the second set's four closest, the tightest move of the strat; the main tank backs out to 8.5 y for that set, and
    the off tank leaves for its tornado at 25.4, 1.2 s after the melee, clear of the middle tornado's telegraph.
  - For the last hand the tanks hold the bosses about 22 y apart, and as the palm shows each walks through the
    middle and stops its boss's stopping distance beyond it (6 y, 4.1 y), which leaves each bot tank on the side the
    other tank comes in from. Under a fist the bot tanks stay where they are: only a human tank can bring one about
    (an off tank that waits for the glow in the middle shows one), and where it stands the bosses are 13.6 y apart,
    inside the fist's 16 y: it must step 12 y away from the Living Liquid to save the party.
  - No move brings a bot's boss onto a human tank's. A human off tank that stops on the middle has the Hand within
    the palm's 6.4 y, by two yalms; a human main tank that stops there leaves the Liquid 6.0 to 6.2 y short, inside
    the 6.4 y, and lives; one that stops a yalm beside the other tank is short of the middle and leaves them about
    10 y apart: everyone dies. A bot tank that
    walked its boss onto the other boss's live spot would cover that, and would also carry an off tank that never
    brings the Hand in, which the rule's test expects to lose: not made, the user's to pick.
- `TeaP1LivingLiquidPlan` holds LPDU's choices that the strat and the scripted humans read: the tether each tank takes
  (`TetherOf`), each healer's cleanse order (`CleanseOrder`), the doll each damage dealer takes (`DollOf`), and
  whether the human tanks or cleanses on its job (`HumanTanks`, `HumanCleanses`). The scenario reads none of it. A
  healer's seat on a job without Esuna is held to no cleanse: the run cleanses for it. The strat presses nothing for a
  human in its seat that its job can press. In headless runs the debug driver walks the player's seat and presses
  nothing, so the strat presses for it too (its cleanses, and in the pull its Provokes, invulnerability and doll),
  unless a test sets the internal `PlayerPressesItsOwnActions`. The human suites leave that off: the seat a human from
  the first frame is all that tells the strat, as in the plugin.
- UNVERIFIED in `TeaP1Constants`: the puddle's 7.6 y and that its object takes no spawn arguments, the waves' and
  cleaves' half-angles, the telegraphed wave's knockback (10 y, its speed, straight away from its source), the puddle's
  first harmless second, the Liquid's 6.0 y stop and both set-off distances, where between 15.15 and 16.13 y the
  Hand's form changes and which form looks which, the palm's 6.4 y (between 5.58 and 7.15) and the fist's 16 y,
  Drainage's 0.2 mitigation, the second after which a wave's, a Sluice's and Drainage's damage shows, an Embolus's
  1 y for the Hand and a player, and where a start puts the bosses. In the State, the actions and the mechanics: the
  odds of every roll and whom the tethers pick, that a holder can't take the second tether, that one Drainage circle
  kills a tank that holds no tether, that a telegraphed wave leaves Water Resistance Down and kills no more than a
  second wave does, that a tank's cooldowns don't take it through the wave straight ahead, that the Warden's Paean's
  barrier stops Throttle, and when the second tornadoes leave. In the plan: that the client's party list shows the
  seats in the order the cleanses go by (MT, OT, H1, H2, M1, M2, R1, R2); it may sort each role by job.
- No source fixes these strat values, so they are UNVERIFIED picks. Protean 1's spots, the six's Drainage stack, the
  last hand's and the kill's are the guide's drawing; these depart from it or fill what it leaves open, each for
  the margin named, and the margin suite's floors hold them:
  - the main tank 3.9 y from the Liquid whenever it is free to walk, where the guide draws it 7.4 y out ((5.0, 5.5)
    for Drainage, (-0.8, -7.4) for Protean 2's stack): the Liquid walks after a tank more than 7.0 y away;
  - everyone inside r 6 for Cascade 2's cast, where the guide keeps the six stacked at r 7 to 9.4: a new puddle
    reaches in to r 7.4 (the main tank up to r 6.7 while it leads the Liquid back);
  - Protean 2's two stacks on the Liquid's north-south line (H1 5.7 and R2 7.5 y north of it; H2 3.2, M1 3.8, R1
    4.4, M2 5.0 and the off tank 5.6 y south), where the guide scatters them: two narrow bundles of telegraphs;
  - M1 aside at bearing 215 for the telegraph and onto its south bait at 21.3: that bait is inside the south
    bundle;
  - the first set's baits: M2 at bearing 85 (the guide's 91), so R1 beside the east tornado is outside its cone, and
    the off tank 4.0 y west (5.1), farther from the west tornado than H1, which that tornado has to aim at;
  - the second set's baits: R2 4.0 y out at 275 (4.4 at 269) and R1 at 95 (92), so the off tank by the west tornado
    and M2 by the east one clear their cones; the main tank out to 8.5 y at 43 (8.1), so the four that run in are
    nearer by 3 y;
  - every tornado spot 8.4 to 8.5 y from its tornado (8.2 to 8.8), outside its water after the jitter, on bearings
    from it that keep the arena points they had with the ring at 14.5 y, so the run in is no longer and M1's cone, a
    yalm aside, still misses H2: H1 at 17.3 and R2, 10 y out, at 17.8 from the west one, H2 at 273.4 from the middle
    one, R1 at 175.4 from the east one, and for the tornadoes' unseen waves M2 at 8.7 from the east one and the off
    tank at 187.7 from the west one. M1 stands at 80 from the middle one, 16 degrees outside the east tornado's
    telegraph at R1 and with M2 still 30 degrees outside the wave it draws. The off tank leaves for its own at 25.4,
    1.2 s after the melee;
  - the tanks' spots for the last hand, (10.2, -11.9) and (-13.0, 10.8), inside the rim and with the bosses 6 y past
    the form's 15.6 y line;
  - every move's time; the fetch from 17.75 every 0.25 s, to 1.5 y short of either end of the tether; the lead back
    at 6.4, its 0.7 y threshold and its 7.4 y; the cleanses' 11.2, 13.7, 16.2 and 18.7; the stacks' follow every
    0.25 s from 12.25 to 17.75 and its 0.25 y threshold.
- Change bot movement only with `TeaP1LivingLiquidLpduMarginTests` and both human suites green.
  - The rule tests play no strat (`TeaP1LivingLiquidStage` teleports every seat cue by cue; its header has the
    timeline). `TeaP1LivingLiquidLpduAiTests` reads the strat's spots against the stage's on every layout, and the
    fetch from all 21 starts.
  - The margin suite holds every pick by distance, every cone, Sluice and puddle, Drainage and the last hand to
    floors derived from the spots (`MarginSeeds` asks for more runs). The thinnest is the tornadoes' aim, the next
    closest 0.75 y and more behind the baiter. Through every start of the tethers both are on their tanks by 22.5
    (about 21 in the slowest, where the main tank takes the middle one off the off tank before the off tank can
    fetch the west one), both tanks are on their spots at Drainage, and the Liquid is at most 3.5 y off the middle
    then (2.7 y in these runs).
  - The human suites (`TeaP1LivingLiquidProtean1LpduHumanTests`, `...Cascade2LpduHumanTests`, on
    `TeaP1LivingLiquidHuman`) seat a human from the first frame who reads its north off the tornadoes and sets off
    from what a player sees (each telegraph's bar, each unseen set landing, the tethers, Cascade landing, the
    Throttle icons, the palm), the strat's beat and 0, 0.25 or 0.5 s later, walking or sprinting, round the water,
    on every layout. A tank walks into its own tether wherever both start and presses Rampart; a healer presses
    Esuna every 2.5 s; the main tank also plays the guides' 7.4 y spots, dragging the Liquid 1.4 y, and turns it up
    to 20 degrees off south for Protean 1 and off north for Protean 2. In both parts a walking human also stands a
    yalm farther from the Liquid, or a yalm aside, on every spot it baits from, short of the water. Nobody may die,
    but in these cases, each its own test:
    - a tank that never takes its tether (the six die); a healer that never cleanses (two die) or starts three GCDs
      late (one);
    - a healer or a ranged that stands in its own telegraphed wave in Protean 1 without its anti-knockback: thrown
      out of the arena, it dies past the rim, alone;
    - the last hand: either tank that never brings its boss in, a main tank that stops on the middle, the Liquid
      6 y short of it, and either tank that stops a yalm beside the other (everyone, to the palm). An off tank that
      stops on the middle loses nobody. One that waits for the glow in the middle is shown a fist, with the bosses
      12 to 16 y apart: staying, walking on toward the Liquid, or stepping 8 or 10 y away loses everyone to the fist,
      which needs them more than 16 y apart, and stepping 12 or 14 y away loses nobody;
    - a main tank that never leads the Liquid back onto the middle: nobody, however its tether comes to it (from the
      stack, once the off tank has taken the other one off it, or off the off tank), with the Liquid a yalm and a
      half off, or 2.2 y for one that takes its tether by its tornado. One that leads it back 2 to 7 s late loses
      nobody either; that is played from the stack's starts alone;
    - a main tank that never turns the Liquid and waits for the bar where the start put it. In Protean 1 the Liquid's
      own wave throws it down the Liquid's facing, where the first set's wave straight ahead kills it; the Sluice
      that drops under it and the cone that goes to another in its place cost three more. In Protean 2 the Liquid
      faces any eighth of the second frame, and whoever's spot is in its face as either set goes off dies of that
      set's wave straight ahead, and whoever then draws a wave too many of a second wave: nobody at the open
      quarter; itself and M2 at 45; M2 and R1 at 90; M1 at 135, walking through it to its tornado, and with it the
      four in the middle; M1 and H2 at 180; M1, H2 on its edge and the main tank at 225; the off tank and R2 at 270;
      H1, R2 and both tanks at 315;
    - the run in walked 0.5 s late: R1 from its spot or a yalm farther out and H2 from a yalm farther out are still
      farther from the Liquid than the main tank as the second set goes off (the main tank dies; 0.25 s late they
      are in time); R1 from a yalm aside is in time on some rolls; and R2 from a yalm aside is still on its way in,
      along H1's wave, on a few (both die).
- Change a rule, a roll or a press only with the strat-free tests green: `TeaP1LivingLiquidScenarioTests` (each rule,
  one mistake at a time, and each part on its own), `TeaP1LivingLiquidTankTests` (when a boss stands and when it
  walks, the facing lock, the cleaves, a tank's cooldown under Drainage), `TeaP1LivingLiquidThrottleTests` (a human's
  cleanses), `TeaP1LivingLiquidStateTests` (the rolls and the settings), `TeaP1LivingLiquidActionsTests` (each attack
  alone), `TeaPressesTests`, `TeaP1LivingLiquidSecondRunTests` (one scenario instance plays every run of a session,
  and `Run` replaces the listener and the piece) and `TeaP1LivingLiquidHelperBudgetTests`;
  `TeaP1LivingLiquidPlanTests` for the plan, and `TeaP1LivingLiquidChatTests` for what a run says in chat. A change
  to a shared piece also needs its own tests green (`TeaPressesTests`, `TeaBossTests`, `TeaLiquidRageTests`,
  `TeaPartyTests`), and, P1 being meant to play on as it did, the seed pins of `TeaP1LivingLiquidHandoverTests`.
- The gate's buckets are `tea-p1-pull-human`, `tea-p1-protean-human`, `tea-p1-cascade-human` and `tea-p1-liquid`
  (the rest of the scenario's tests). The soak filter is
  `FullyQualifiedName~ScenarioCatalogTests&Name~Alexander&Name~Living&Name~Liquid`; it plays the whole fight from
  the pull, and `TeaP1LivingLiquidHandoverTests` plays each later start. A hand-run filter that selects more than
  2000 tests makes the NUnit adapter run the whole assembly: add `-- NUnit.AssemblySelectLimit=1000000` to a filter
  as wide as `FullyQualifiedName~Tea`, as `tools\test.ps1` does for every shard.

## TEA P1 Living Liquid: the pull
Part 0 of "Living Liquid", on the fight's own clock from the first hit on the Living Liquid: `ThePullIntoTheCentre`
in the scenario, whose lines take no `start` since nothing comes before it, `TeaP1JagdDolls.cs`, and the strat's
`TeaP1LivingLiquidLpduAi.Pull.cs`. At 60.9 the Protean 1 part begins and the run plays on to the kill.
- The timeline: the Liquid waits on (0, -15) facing south and takes the main tank's seat at 0.5; Fluid Swing 10.1;
  Cascade 14.2 (lands 18.2); at 19.6 the Liquid Hand splits off on the middle, on the off tank's seat, with the first
  tornadoes, whose water kills from 20.6; the Hand glows 29.3; the tornadoes' telegraphed waves are aimed 32.4
  (decide 35.1); four Jagd Dolls appear 32.6 and turn targetable 33.4; the Hand slams 34.4; Fluid Swing 36.4 and
  Fluid Strike 36.5; the tornadoes' unseen waves 37.5; Exhaust 38.5 and every 10.64 s; Hand of Pain 38.6;
  Pressurize 40.4, its Emboli setting off at 45.95; Fluid Swing 55.55 and Fluid Strike 55.8. Not played: the Liquid's
  health halving at the split, Hand of Pain's check, a doll killed.
- Auto-attacks (`P1AutoAttack`, `BossAutoAttacks`, only shown, with no lock so no walk stalls): every 3.03 s on the
  swinger's target within 3.5 y past its hitbox, the beat standing still through its own bars. The Liquid's first at
  2.97, held while it keeps its facing through a Protean sequence (`HoldWhile`) and swung as it turns back; the
  Hand's 4.65 s after it appears; a doll's 6.05 s after it turns targetable, at its tether's holder (UNVERIFIED).
- Rolls and settings: the pull plays the first tornadoes' layout, which Protean 1 goes on with (the Tornadoes row
  under "The pull" in the settings), and rolls its own Emboli from the fork (above): the tornado without one and
  which orb heads for which boss, six rolls. No setting forces them; tests pin them with the internal `FirstEmboli`.
  The dolls' spots are no roll.
- The Hand and the dolls are spawned from an event, and the client has a spawned actor only some frames later and
  drops what is written to it before: a boss turned to its target that early is shown it again once it is there, a
  boss still on its way reads no hitbox and does not walk, and a doll turns targetable on the first frame it is
  there (`FakeBattleCharas.PacketSpawnFrames` delays an actor in tests).
- Provoke: `TeaPresses` hears the human's (7533, with "Resolve your own actions" on or off) and the piece gives
  the boss it was aimed at to whoever pressed it 0.67 s after the press (`P1Duration.ProvokeTakesHold`; measured for
  the Hand, UNVERIFIED for the Liquid), counted from when it was heard. The target changes then; the turn and the
  walk wait out a cast. The main tank Provokes the Hand once it shows its palm and the off tank Provokes it back
  after the first busters. Pressed before about 28.2 the Hand has walked within 15.6 y by the glow and shows a fist,
  which then finds them together; pressed after about 31.9, or never, the palm's slam finds the Hand still on its
  way: everyone dies either way. An off tank that never Provokes back loses nobody in the pull; the Hand then stays
  with the main tank and the last hand shows a fist.
  - The run's own Provoke, for a seat nobody presses for, is held to Provoke's reach as the client holds a human's:
    the sheet's 25 y past the two hitboxes (`P1Rules.ProvokeReach`; `TeaPresses.ProvokeReaches`), 27.1 y between
    a tank's centre and the Hand's. Out of reach it is none. From the main tank's bot at the rim that is a Hand up to
    about 8.5 y from the middle on the off tank's bearing, its tank, 4.1 y farther out, up to about 12.6 y.
  - A human's press heard in the gap before a frame settles ahead of the run's own hit or Provoke of that frame:
    `TeaPresses.Strike` and `Provoke` catch up first, so a doll goes to whoever pressed first.
- The cleaves ask for no cooldown. A tank at full health lived through a bare Fluid Swing in the fight (it took three
  fifths of its health), so each is a plain tank buster: a non-tank seat in one dies, a tank seat lives, whatever its
  job. UNVERIFIED, both halves: no non-tank was hit by either cleave, and no Fluid Strike was taken with nothing up.
  No rule kills for both cleaves at once either. Each leaves Water Resistance Down, and what kills is the wave that
  follows: the main tank holds both bosses and is the middle tornado's closest player, so that tornado's unseen wave
  at 37.5 finds it carrying the cleaves' debuff. That is what its invulnerability is for; pressed from 27.5 to 37.5
  it takes it through, and a main tank that leaves the tornado after the cleaves needs none.
- The invulnerability is read as its four statuses (82, 409, 810, 1836), as every TEA rule reads it. With "Resolve
  your own actions" off, `TeaPresses` adds the status itself as it hears the press (30, 43, 3638, 16152), for
  10 s, in the call the sim's own resolving would add it from, so a press in the gap before a frame counts in that
  frame with the setting on or off. That holds in the two later parts too: a human tank's invulnerability now counts
  under their waves, Sluices and Drainage with that setting off. A listener outlives its run (a scenario has no hook
  for its run's end, and `Acted` is raised for every scenario): one that hears a press after the world's `Rng` has
  been replaced, as each run does, does nothing and lets go.
- A tornado's telegraphed wave throws a human it hits 10 y, past the rim from a bait spot. The bots are not thrown:
  the main tank bot stays in its telegraph under its invulnerability and the ranged step out and back. A human main
  tank steps out and back, or presses Arm's Length.
- The Jagd Dolls (`TeaP1JagdDolls`): four, 7 y out on true bearings 67.5, 157.5, 247.5 and 337.5 whatever the
  layout, so each quarter of the tornadoes' frame holds one. They are the phase's one demihuman, which draws nothing
  without its spawn packet's parts: `P1Appearance.JagdDoll` is its NpcEquip row's, decoded as upstream's FRU
  appearances decode from theirs (UNVERIFIED until one is seen drawn).
  - A doll tethers the first player whose action aimed at it is heard, 0.6 s after the press, and walks after that
    player at 9 y/s to 3.3 y from it (setting off again past 4.3 y, UNVERIFIED). A holder that dies leaves it where
    it stands. What is a hit is read off the Action sheet: an action aimed at one target that is not its user and
    not the ground, pressed at something that is no party member, whatever its kind: a weaponskill, a spell or an
    ability, a tank's Provoke and a single-target oGCD among them, from any seat. Don't narrow the filter to
    weaponskills and spells. A press comes with the client's target whatever the button, so a cooldown, a heal, an
    invulnerability or a ground-targeted button pressed with a doll targeted is none. Thunderclap and its like,
    which can land on a party member or an enemy, count, on the taking that the client refuses a party-only button
    aimed at an enemy before it is heard (UNVERIFIED). Ten buttons that turn into another action have rows aimed at
    their user, and their own ids are let through as hits (`P1PlayerActionId.BecomeAHitOnTheTarget`: Ninjutsu,
    Iaijutsu, Tsubame-gaeshi, Masterful Blitz, Continuation, Serpent's Tail, Twinfang, Twinblood, Astral Flow, Living
    Muse), for presses that came with the button's own id. Since the merge brought upstream's `283e864` a press comes
    as the action its button became, so those ids no longer come: Raiton (2267) and Higanbana (7489) arrive as
    themselves and pass on their own rows, but a Doton or an Elixir Field pressed with a doll targeted no longer
    counts; the ids are left to drop with the next change to P1's presses. The fight's doll also tethers on an
    auto-attack now and then, and so does the run's: with "Resolve your own actions" on, upstream's
    `AutoAttackHandler` reports each of the player's swings through `IUserActions.Acted` (Attack 7, Shot 8, whose rows
    pass the filter), so a swing that lands on a doll first tethers it. With the module off no swing is heard, and a
    doll waits for the first action.
  - No damage is played, so a doll's health is scripted: whole until its tether shows, a quarter 4 s later
    (`DollUnderAQuarterAfter`, UNVERIFIED: the party's doing), then down to a tenth, where it stays; no doll dies.
    The bar is sent in twentieths through the status list, rounded up, so it shows a quarter as the doll passes one
    (UNVERIFIED that the client's bar follows). Nothing is said in chat: the bar is the one cue that a doll is ready.
  - Exhaust from every doll that is up, each reaching the sheet's 8 y past its hitbox (8.8 y). One harms nobody and
    leaves Luminous Aetheroplasm for 4.96 s; a player two reach at once explodes and kills everyone within 8.5 y,
    itself included, short of a tank's invulnerability, as every other kill of the phase that falls on one player
    is: an invulnerable tank that two reach still explodes, and lives, and so does one within 8.5 y of another's
    explosion (UNVERIFIED: nobody was seen to explode under one; the explosion killed everyone it was seen to hit).
    The Exhausts chain on the run's clock and stop with the scenario's last line, so a doll nobody feeds neither
    keeps a finished run going nor Exhausts past the kill.
  - A doll a player has hit is fed to a boss once their centres are within `P1Geometry.DollIsFedWithin`, 4.6 y
    (UNVERIFIED where the line lies: dolls walking in were fed from 3.26 to 4.57 y, most near the far end, so it is
    at least the farthest; 4.14 y, the mean, was taken for it at first). Fed, it turns untargetable and casts
    Reducible Complexity 1.07 s later: harmless under a quarter of its health, and killing everyone from a quarter
    up (24.5 % was harmless and 25.3 % killed six of eight). A doll nobody has hit is never fed, however close a
    boss comes (UNVERIFIED past a doll's first 0.75 s), and one hit beside a boss is fed there and then, whole.
    That last is UNVERIFIED, and the one row behind it speaks against it since the line moved to 4.6 y: the one doll
    seen fed before its tether showed was hit, then had the Living Liquid 3.9 y from it for 1.9 s before its feed
    went out. A rule that waits (a hit doll fed only once a boss has stood inside the line for a while, or only from
    its tether's time) would spare a human who lands a first hit with a boss passing within 4.6 y; it is not made,
    the user's to pick, and the bots keep their own 5.2 y either way.
- Each death's reason states its rule, as in the later parts; the pull's own are the explosion and the doll fed too
  soon.
- The strat (`TeaP1LivingLiquidLpduAi.Pull.cs`), with no `arrivalTime` anywhere. What it does on sight is looked at
  every 0.25 s and sent once per decision: a walk sent again while its bot rounds a puddle would pick its side
  afresh.
  - 0.0 the party in a knot behind the main tank, 2 y south of the middle; 2.0 the main tank through the Liquid to
    turn it north; 14.3 it steps in to 6 y for Cascade; 24.0 the split: the main tank sprints to the rim beside the
    middle tornado (8.4 y from it at bearing 258), the off tank goes 11.5 y out at 39, the Hand to 7.4 y out behind
    it, the ranged bait the side tornadoes 8.4 y from them, 10 degrees outward of north, H1 far north, H2 far
    south-east, the melee south-west of the middle.
  - 30.0 the main tank Provokes the Hand if it shows a palm, and the off tank walks to the Liquid's flank once the
    Hand has left it; 32.5 the ranged step out of their telegraphs and 35.15 back; 33.5 each melee half a yalm off
    its doll, away from the tornado beside it; 34.0 the main tank's invulnerability; from 34.25 each damage dealer
    hits its doll once it is in reach (3.5 y, 25 y) with both bosses 5.2 y or more from it; 38.0 the off tank
    Provokes back.
  - Each Provoke waits for the Hand to stand within its reach, looked at every 0.25 s: the main tank's to 34.25,
    the off tank's to 55.0. With bots alone both go out on the first look (the Hand 25.9 y from the main tank). A
    human off tank that stands more than about 12.6 y from the middle on the bots' bearing, as the guides' 14.1 y
    is, has the Hand more than 8.5 y out and leaves the main tank's bot no Provoke: the palm finds the bosses apart.
    One that then draws the Hand in gets the Provoke on the next look, in time for the slam if that is by about 31.8.
  - From 38.5 to 45.0 a melee leaves a doll of a melee's quarter alone, whatever stands by it: hit then, it would
    still be whole as the tanks lead the bosses in past it from 42.5. It arises only when a boss kept the melee
    from its doll until then (a human main tank's Liquid at rest within 5.2 y of it, led away early).
  - From 36.0 a bot whose doll someone else hit takes that one's own, a melee walking to it first. When the taker
    is not a melee the doll goes out to it, into reach of whoever stands by the taker's own, so the melee waits out
    the first Exhaust and goes from 38.75. A melee takes no doll from 47.0 and goes north without one: hit later it
    would not be fed before the second busters, which cleave over the melee dolls' spots.
  - From 38.75 each melee whose doll is under a quarter draws it through the nearer boss at rest, 2.5 y past it,
    turned round it by up to 100 degrees to a spot 8.3 y from every tornado, then goes north; the ranged do so
    from 49.3, after the second Exhaust, and go back out. 42.5 each tank across the middle, its boss's stopping
    distance past it, and the healers and ranged to their Protean 1 spots; from 46.0, by 49.0, each tank takes its
    hold once it and its boss have come to rest.
  - These depart from the guides' drawing or fill what it leaves open, all UNVERIFIED picks the margin suite's
    floors hold: the off tank's split at r 11.5 (drawn at 14.1, out of Provoke's reach); the main tank in to r 6 for
    Cascade (drawn at r 8, inside a puddle on three layouts) and staying in its telegraph; the ranged 10 degrees
    outward; the melee dolls left where they appear with the melee half a yalm off them (drawn dragged east), so
    the healers stay out until 42.5 where the guides draw them in the middle; the feeds at the rim and on the
    middle; the 5.2 y rule, 0.6 y past the feed line; every time and the looks' 0.25 s.
- Change the pull's bot movement only with `TeaP1LivingLiquidPullLpduHumanTests`, the pull's margin tests
  (`TeaP1LivingLiquidLpduMarginTests.Pull.cs`), `TeaP1LivingLiquidHandoverTests` and `TeaP1LivingLiquidLpduAiTests`'
  pull half green.
  - The margin suite holds, on every layout: the Liquid at rest 6 y behind the main tank and 5.3 y or more from the
    nearest doll's spot (5.50 in the build, where no spot fixes it: it trails a tank that sprints); the bosses apart
    at the glow and together at the slam; each tornado aiming at its baiter both times; nobody but the main tank in
    a telegraph; every cleave on its tank alone; the second-nearest doll 0.3 y past its reach at the first Exhaust;
    a hit doll 0.55 y past the feed line from both bosses while it holds a quarter; the melee's dolls fed by 42.4
    and the ranged's by 52.0; the Emboli clear of every seat and boss; every seat on its Protean 1 spot at 60.9.
  - The handover tests play a run from the pull beside one from Protean 1 on the same seed: the same seats, bosses,
    targets and casts from 0.6 s into Protean 1 to the fall. At most one of the pull's Emboli is still crossing
    then, 16 y out, gone 3 s in. `ALaterStartPlaysASeedAsItDidBeforeThePullWasPlayed` holds a later start to the
    build before the pull, on five seeds each: the run's own stream by its next draw, early in the part and at the
    fall (nothing in a later start draws from it), and for the bots' moves the jitter stream's next draw at the fall
    with where four seats stand then, since each jittered move draws from that stream and from no other. Its rows
    come from a build of that commit: a change meant to alter a later start has to retake them.
    `ARunFromThePullPlaysASeedAsItDidBeforeItsBossesWereShared` holds a run from the pull, on five seeds, to the build
    before its bosses and tornadoes became `TeaBoss` and `TeaLiquidRage`: both bosses and both tanks at 45.0, as the
    tanks lead the bosses across the middle, and the jitter stream with both bosses and four seats 0.2 s after the
    fall. A change meant to alter the pull has to retake its rows (its failure message prints the row as played).
  - The human suite seats a human from the first frame, which is all that tells the strat to press nothing for it
    (no internal override), on every layout, walking or sprinting, 0 to 0.5 s late, pressing its own Provokes,
    invulnerability and doll hit, and feeding once its doll's bar shows a quarter. No scripted tank presses a
    cooldown for a cleave. Nobody may die, every doll goes to its damage dealer and is fed, and each boss ends on
    its tank. The seeds alone would give two of the six Emboli rolls, so the sweep and the whole fight pin them:
    every seat meets all six. Nobody may die but in these cases, each its own test:
    - the main tank's Provoke at 27.8 (the fist), at 32.4 or never (the palm): everyone; its invulnerability at 27,
      at 37.6 or never: it alone, of the unseen wave; staying in the telegraph without Arm's Length: it alone, past
      the rim; 3 y along the rim, no longer the tornado's closest: R2 or M1 on most rolls, the count held; 6.5 y
      from the Liquid on the middle, on the line of the orb that heads for it: everyone; never turning the Liquid at
      the pull: the six behind it, of the first Fluid Swing; leading the Liquid in at 36.6: on the cardinal layouts
      it explodes and lives through it under its invulnerability, both melee dying of it and at a walk the off tank
      too, and on the diagonal ones it feeds M1's doll too soon; leading it in at 37.6: the melee feed in time, but
      the Embolus of 40.4 heads for where the Liquid stands then and bursts on the bosses, at a sprint on every
      layout at 51.6, at a walk on two of eight at about 59, the count held; leading it in 4 s late: everyone at
      about 47.5, on the four rolls of six with an orb from the middle tornado (2 s late, nobody on any roll);
    - an off tank that waits on the middle once the Hand has left: it explodes at the first Exhaust with both
      melee; one that leads the Hand in at 37.5: it explodes on the cardinal layouts and feeds M1's doll too soon
      on the diagonal ones (a quarter second later Hand of Pain holds the Hand back and nobody dies); one that
      keeps the Hand near the Liquid: a fist, and everyone at the slam or of the Hand's Embolus; one that stands
      13.5, 14.1 or 16.1 y out, the Hand past the main tank's Provoke: everyone at the slam (9 or 12 y out loses
      nobody), and one that draws the Hand back in from 14.1 y only at 30.3: the Provoke comes at 32.3, too late;
      one that leads the Hand in 6.5 s late: everyone at about 48.6, on the rolls with an orb from the middle
      tornado (5.5 s late, nobody); one that never Provokes back: everyone at the last hand;
    - a tank or a healer that hits a doll 0.2 s after they turn targetable, ahead of the bots: H2 with M1's, R1's
      or R2's explodes at the first Exhaust and M2 with it; the main tank with M1's, M2's or R2's: everyone, of the
      doll fed to the Liquid on its way; the off tank with M2's: everyone the same way, and with R2's it explodes
      with M1; H1 with any, and H2 with M2's, lose nobody, the bot it was taken from taking no other;
    - a melee 2 y toward the other melee's doll: it explodes; M1 hitting 5 s late: everyone at 44.7 (M2 loses
      nobody); a melee feeding 2 s after its tether: everyone, or M2 exploding on its way; a melee that hits both
      melee dolls: it explodes, and the other melee's bot, left without one, goes north; a damage dealer that never
      hits its doll loses nobody;
    - a ranged staying in its telegraph: it alone, past the rim; a ranged baiting from its tornado's inner side
      (bearing 310 from the east one, mirrored for the west): H1 alone, of both waves; a healer in the middle from
      the dolls' appearing: it and both melee, but H1 on a cardinal layout; a healer that comes in 3 y on the tanks'
      side of the middle: it alone, of the second busters.
    - Losing nobody, each its own test: a tank on another job (the run presses), cooldowns pressed with a doll
      targeted, the sim not resolving the tank's actions, the main tank a yalm along the rim, baiting from where
      some guides draw it (the Liquid then rests 5.24 y from the south-west doll's spot at the nearest, just past
      the bots' 5.2 y), not quite back from its step out, or leading the Liquid in up to 2 s late; the off tank
      leading the Hand in up to 5.5 s late, or drawing a Hand it took too far out back into the main tank's Provoke
      by 30.0 (the bot Provokes on a later look), or on another job waiting out of its own Provoke's reach until it
      comes in (the run Provokes back on a later look); a damage dealer taking the other's doll, a ranged taking a
      melee's, hits 2 and 3 s late, a caster's long cast, a melee on its doll or half a yalm toward its tornado,
      feeds once the bosses rest on the middle; and the whole fight from the pull.
- Change a rule or a press of the pull only with the strat-free tests green: `TeaP1LivingLiquidPullTests` (each
  rule, one mistake at a time, on the stage's pull cues), `TeaP1JagdDollsTests` (the piece alone),
  `TeaPressesTests`, `TeaP1LivingLiquidActionsTests`, `TeaP1LivingLiquidStateTests` (the fork, and that every
  later roll of a seed is unchanged), `TeaP1LivingLiquidSecondRunTests` and `TeaP1LivingLiquidHelperBudgetTests`.
- UNVERIFIED for the pull, in `TeaP1Constants` unless said: the doll's appearance; where the feed line lies; a
  doll's set-off distance, its scripted health (4 s to a quarter, the floor) and that the bar follows; that a Provoke
  takes hold on the Liquid as on the Hand; the cleaves' half-angle. In `TeaP1Actions`: that a cleave kills a non-tank
  seat and that a bare Fluid Strike leaves a tank alive. In the pieces: that the Hand starts on the off
  tank's seat (the fight's goes to whoever holds its enmity); that a doll nobody has hit is never fed and one can be
  fed from its first hit; that a doll fed at a quarter or more kills everyone, where the fight's kills most; the
  explosion's 8.5 y and that a tank's invulnerability takes it through one; that a hit doll is fed the moment a boss
  stands inside the line; that every action aimed at a doll alone tethers it and one that only clips it does not;
  that the client refuses a party-only button aimed at an enemy; the client's current-target stand-in. In
  `TeaP1Actions`, for all three parts: that a telegraphed wave leaves Water Resistance Down. In the pull a ranged,
  or any human, that holds its tornado's telegraph with its anti-knockback and is still that tornado's closest for
  the unseen wave 2.4 s later dies of a second wave by that taking alone; the main tank carries the cleaves' debuff
  either way.
- In-game checks still owed, in this order: the four dolls are drawn; the Hand shows the off tank as its target a
  moment after it appears; a weaponskill and a hard cast on a doll are heard and tether it, and a cooldown pressed
  with one targeted does not; the doll's bar falling, the only cue that a doll is ready, since nothing says so in chat;
  Provoke moving the Hand two thirds of a second after the press, and the invulnerability with the module on and off.

## TEA P2
`Scenarios/Tea/P2Bjcc/`, "P2 BJCC" (its `Name` "BJCC"), listed after Limit Cut and before Alexander Prime, in `TeaZone`'s `P2`
phase: the phase's fight from J Kick to both bosses' fall, in four parts on the fight's clock K, which runs from J Kick
(`TeaP2BjccParts`: Chakrams, Missile Command, Verdict and Super Jump, numbered 10, 20, 30 and 40), each on its own clock
from its start. Every run plays all four, from J Kick to both bosses leaving. Ids and tunables are in
`TeaP2Constants.cs`, which takes an id upstream's `TeaConstants` already names from there, the ray's two under
upstream's names (`P2ActionId.ApocalypticRay` is the ray's start, 18507, and `ApocalypticRayHit` each of its hits,
18508), the attacks in `TeaP2Actions.cs`, and `TeaP2BruteJusticeAndCruiseChaser` (`TeaP2Mechanics.cs`) plays both bosses
and every attack, as `TeaP1LivingLiquid` does in P1, with the Nisi, the compressed debuffs and the tornadoes as pieces
of their own, Missile Command's sludge, mines, ice, Gelid Gaol and Enumerations as theirs, and the Verdict part's Plasma
Shield as its own. What the Action sheet doesn't give and the fight hasn't been seen to settle is UNVERIFIED there, with
the bounds seen, to be tuned in that one place. The Super Jump part was built unseen; 23 to 26 pulls have since
reached it (Nov 29 to Dec 8 2026), and its landing, the ray's aim and its hits' times were retuned from them (Dec
2026): what is still UNVERIFIED there is listed below.
One strat, EU `[LPDU] Light PF`, LPDU's split strat; party-only, no solo or multiplayer.
- What TEA's phases share, in `Scenarios/Tea/`. P1 plays through it as it played before it was shared, which the seed
  pins of `TeaP1LivingLiquidHandoverTests` hold.
  - `TeaPresses`: the human's own presses a TEA run reads (anti-knockback, cleanses, Provokes, invulnerability and hits
    on an enemy), heard through `IUserActions.Acted` with "Resolve your own actions" on or off, and the run's own
    presses for a seat nobody presses for; P1's sections tell what each does there. One per run, made by the
    scenario's `Run`.
  - `TeaBoss`: a boss on the one target it was last given, facing it (no enmity is played). It stands still while the
    target is within its `TeaBossWalk`'s set-off distance past their two hitboxes, and beyond that walks after it at
    the walk's speed until it is within the stop distance; it holds still through its casts and stops for a dead
    target. `KeepItsFacing` holds its spot and facing, whatever its target does, until `TurnBackToItsTarget`; `Stand`
    stops it and puts it on a spot; `Leave` brings it down without a death: untargetable, off the enemy list when
    listed by hand, and faded out 1.3 s later. Listed by hand (`EnemyListMode.Manual`), it is on the enemy list while
    it can be targeted, so one spawned unseen joins the list at `TurnTargetable` and leaves it at `TurnUntargetable`.
    P4's warps: `WarpOut` keeps its facing, turns it untargetable and plays the warp's start, and `WarpIn` stands it on
    a spot, plays the warp's end and, targetable, turns it back to the target it kept, walking only after a hold it is
    given. Turned to its target before the
    client has its actor, it is shown the target again once the actor is there, unless it is held. `Hear` takes a
    Provoke aimed at it, from its owner's listener: it goes to whoever pressed it the owner's `takesHold` after the
    press, counted from the press, unless the presser has died or the fight no longer plays by then; a boss that
    can't be targeted, or has died, hears none. One that takes hold inside a cast changes the target at once and turns
    and walks the boss only once the cast lets it.
  - `TeaLiquidRage`: one tornado and the bots' way round it, from its appearing until it leaves. With its water (P1's,
    `TeaLiquidRageWater`), it says whom the water holds from `HurtsAfter` on (`Wets`; its owner, `TeaP1Tornadoes`, says
    what that does), the bots walk round it 0.2 y wider, and leaving ends it, once. With none (P2's, which stands on no
    water object and gave nobody Dropsy in 837 public pulls, Dec 2026), it spawns no water and holds nobody, and the bots
    walk round the circle its owner gives, 0.2 y wider. P1's tornadoes are three with water; P2's are `TeaP2Tornado`s
    on none (the Chakrams part, below).
  - `TeaParty`: `Apart` (on the floor), `OnATankSeat`, `Invulnerable` (a tank's four invulnerability statuses), the distribution `SparesTheInvulnerable`, `Thrown`,
    a `Push`'s distance, or a throw's a piece deals itself: the whole distance for a human, none for one whose own
    anti-knockback is up (`TeaPresses.AntiKnockbackUp`) and none for a bot, which is taken to have pressed its own,
    and `ShortOfMitigation`, whether a human tank on a tank's job has less of its own mitigation up than a hit asks:
    asked only while `Mitigation.Required` ("Require tank mitigation" and "Resolve your own actions" on), never of a
    bot, a debug-driven player or a human on another job, in `Mitigation.Effective`'s terms against the action's damage
    kind with `DamageCheck.Survives`' tolerance for float error (Rampart's 0.20 reads as 0.19999999), counting no
    invulnerability, and spending the shields it counted. Who may take the hit at all is the caller's to say.
  - `TeaBossCone`: a boss's cone fired at a player, from the boss's own spot. `Closest()` and `ClosestN(count)` take the
    living by centre, nearest first, ties in seat order, fewer when fewer live; `Fire(cone, at)` turns the boss to the
    point and casts the cone on itself along that facing, so the engine lays it from his spot, and returns the shot (its
    half-angle the action's `Area.Size`, its reach the sheet's, the caster's hitbox added where the cast type adds it),
    or none with the boss dead or gone; a boss with no target that can't be targeted and is listed by hand fires the
    same. The shot's `Covers` is the engine's test of a player's centre and `Reaches` its reading of an actor's hitbox
    (within the half-angle and asin of the radius over the distance). Whom it goes at and when are the phase's, the
    caller turning the boss ahead of it for his model; what the cone does is its action's own. Each shot's ActionEffect
    sets the boss's animation lock to the cone's own `Cast.AnimationLock`, whatever he had left, so the hold after a
    shot is the cone's to give: P3's instant cones, fired at two players at once or three times in a row, each set it
    anew to their action's own, and an action left at the engine's default 0.6 s would free him 0.6 s after every shot.
    P2 fires Brute Justice's Flarethrower with it (the Verdict part, below).
  - `TeaTankShare` (a tank buster shared round one point) and `TeaPlaints` (the Plaints, which P3 is to use too), both
    built for P4 and described there (TEA P4); P2's Double Rocket Punch is decided through `TeaTankShare`
    (`TeaTankShareTests`).
  - Their owner ticks them only while its fight plays, through one `Played` (until P1's Liquid falls; until P2's
    bosses fall or, sooner, the run's timeline ends, `Over`), which it also hands each boss's `Hear`, and asks each
    boss's `Position()` every frame, so where one stood is known once it has gone.
- `TeaZone.P2` plays upstream's Fair Skies from J Kick on (`TeaConstants.Weather.FairSkiesP2`, 105) and BGM 723
  (`TeaConstants.Bgm.P2`), which takes over from P1's 706 with J Kick; a run's track starts with the run, 2 s before J
  Kick (`BgmSecondsAtStart`; a later start plays it from where the fight's clock stands as its part starts, 53.5 s for
  Missile Command, 76.4 s for Verdict, 136.5 s for Super Jump). The rim kills as in P1.
- Script and check, as P1: no enmity and no health are played. Photon hurts nobody (each hit leaves its player at
  exactly 1 HP in the fight), both bosses fall on the timeline at K 164.8, and no enrage is played; both bosses'
  auto-attacks only show (`P2AutoAttack`). Positions are played for real and the human's own presses are heard. A mistake kills by the
  fight's own rule as the fight decides it, with the reason, never a strat spot. One whose cost the fight plays later
  costs nothing at the mistake, not even a chat line: a Nisi colour nobody carries any more is paid for at Gavel, and a
  Compressed Lightning carrier left alone in its stack takes the lightning back and dies at its next go-off, both in the
  Verdict part. No run talks the player through the fight: nothing in chat names a seat's duties or spots, and a run
  with nobody dead prints nothing but the session's start line, as `TeaP2BjccChatTests` holds with bots alone and with
  a human from the first frame.
- The parts and a run. A run plays the parts in the fight's order from Start from (Start from), J Kick by default, to the
  fall (`TeaP2BjccParts.Whole`, which the catalog's sunny day and its pause sweep play). An earlier end is the internal
  `Parts` pin's alone, a headless run's, as the P6 Gauntlet's internal `Parts` is: never shown, never serialized and
  never kept by `SetupMemory`; the pin wins over Start from. A pin is taken as it is,
  a last before its first being the first, and `Plays` is a plain range test, so each part's rules and strat are tested
  from its own start. `FightClock` answers each part (Chakrams: K -2.0, 2 s before J Kick; Missile Command: K 53.5, 2 s
  before its bar; Verdict: K 76.4, 2.3 s before its bar; Super Jump: K 136.5, 2 s before Photon 2's bar, UNVERIFIED: 5.3
  s after Gavel goes out at K 131.2), and `Start` where it begins on the run's clock: in a run from J Kick, Missile
  Command at 55.5, Verdict at 78.4 and Super Jump at 138.5.
- A later start's state, both bosses' spots and the party's among it, is put in place by the strat's own `Run` through
  the piece's public methods (`Stand`); the scenario and the State never read the strat or its plan (`TeaP2BjccPlan`,
  below). It keeps one strat instance, which plays every run, and ticks it with itself.
- The piece's bosses are two `TeaBoss`es on `P2Rules`' walk, the fight's 9 y/s and its stop 2 y past the two hitboxes,
  with a set-off 3 y past them, UNVERIFIED past the 2.48 y a boss free to walk lets a still target stand: Brute Justice
  (hitbox 5.4) stands still while his tank is within 8.9 y of his centre and walks at 9 y/s to 7.9 y from it; Cruise
  Chaser (5.0) lets it go 8.5 y and stops at 7.5 y. Neither walks nor turns through its own bar, nor after its release
  while the action's `Cast.AnimationLock` holds it: Cruise Chaser 3.1 s (`P2Duration.CruiseChaserHolds`, Photon), Brute
  Justice 2.1 s (`BruteJusticeHolds`, Double Rocket Punch's UNVERIFIED, as the fight holds him after his other bars) and
  3.1 s after Missile Command (`BruteJusticeHoldsAfterMissileCommand`). The scenario's `Run` spawns them ahead of the
  strat's `Run`, Brute Justice before Cruise Chaser, each with its layout id (upstream's `TeaConstants.BNpcLayoutId`):
  unseen (`Spawn`'s `unseen`) in a run from J Kick, whose arrival shows them, and seen, targetable and listed for a
  later start. Every helper cast goes through the piece's `CastFromHelper`, the acting boss's own onto the zone's 17
  invisible 9020 helpers, which every TEA run spawns at its start: Photon's hits and the Hawk Blasters are Cruise
  Chaser's, the ray, the stacks and the Punishings Brute Justice's, each under its boss's name. A later start finds the
  arena's slot 7 as J Kick leaves it (`P2MapEffect.JKick`, 0x00020004; what it shows is UNVERIFIED), set in the
  scenario's `Run` over the zone's own, and at 0.5 Brute Justice takes the main tank's seat and Cruise Chaser the off
  tank's (`TakeTargets`). A Provoke on either boss gives it to whoever pressed it 0.38 s after the press
  (`P2Duration.ProvokeTakesHold`, UNVERIFIED: between 0.03 and 1.28 s, a median 0.45), through `TeaBoss.Hear` with the
  piece's `Played`; nothing else changes a target, and no bot presses one. Each attack method takes a time on the run's
  clock, and what follows a cast is scheduled from that cast's own event, on the run's clock where a later line or a strat's
  look reads what it leaves (Optical Sight's spots for the blasters, the tornado's spot and rise), so that a long frame
  can't bring that line first.
- One scenario instance plays every run of a session, and `Run` replaces the press listener and the piece, and the strat
  instance it keeps forgets the last run's part as it starts (`TeaP2BjccSecondRunTests`: the strat plays a second run of
  the Chakrams part as a first, a second run of Missile Command starts with no mine, sludge, ice, gaol or sludge status
  left from the first, and a second run of the Verdict part with nothing judged, burnt or standing, its own gaol and
  none of the first's). The Chakrams part keeps eight of the zone's helpers busy at most, for the Hawk Blasters, each
  helper busy 0.6 s after its blaster goes out (`P2Duration.HawkBlasterAnimationLock`, UNVERIFIED: the engine's lock),
  free again before Photon's eight hits; Missile Command four, for its two missiles and two minefield circles; the
  Verdict part two, for its stacks at each go-off, the one cast it plays from helpers; and the Super Jump part two, for
  Photon's hits. A run fails on a cast the pool drops (`TeaP2BjccHelperBudgetTests`).
- Rolls: the State draws nothing from the run's stream (`TeaP2BjccStateTests.TheStateDrawsNothingFromTheRunsStream`):
  each part that rolls draws from a fork of its own, in the fight's order, each roll whether or not it is forced (the
  Chakrams part's, Missile Command's and the Verdict part's, below), drawn whatever part the run starts at, so a later
  start and a run from J Kick of one seed roll the same. No Automarkers, which TEA has none of.
- The Chakrams part, on its own clock (t = K + 2), from J Kick to the first water: its rules, its rolls and its settings
  are tested on the stage, whose header has its timeline, and its strat's spots and margins on every roll. Each time
  below is the fight's but where it is marked:
  - 0.0 both bosses stand unseen, untargetable and off the enemy list on their J Kick spots; 1.95 Cruise Chaser warps
    in; 2.0 Brute Justice's own J Kick, a raidwide that hurts nobody, shows him and sets the arena's slot 7, and holds
    him to 5.1; 5.0 both turn targetable, join the enemy list and take their tanks;
  - 10.2 Whirlwind, harmless (Cruise Chaser held to 17.3); 13.2 Judgment Nisi (Brute Justice held to 19.3), the four
    Final Decree Nisi landing on the rolled group at 18.0 for 36 s; 20.3 Link-up (held to 25.4): at 24.1 Compressed
    Water on a healer and Compressed Lightning on a damage dealer, 29 s each with their head markers, and the two Steam
    Chakrams spawning 21.5 y out on the rolled axis, untargetable, each facing the first living seat of its order, which
    lays its lane there and then; 25.1 they pop in and join the enemy list, which shows their bars;
  - 26.2 Eye of the Chakram, decided at 31.9: 3 y either side of each lane's centre line, 73 y long (the sheet's 70 and
    the chakram's 3 y hitbox), kills but a tank under its invulnerability (UNVERIFIED: nobody under one was seen in a
    lane), which, a human short of its anti-knockback, it throws 30 y away from the chakram; the chakrams fade a second
    after their hit, at 33.2, their lanes and axis gone with the fade;
  - 29.3 Optical Sight (Cruise Chaser held to 41.5, on into Photon's bar): at 31.3 each living seat's spot is read
    (UNVERIFIED: not at the blasters' casts, 0.2 s later), and at 31.5 a Hawk Blaster goes under each, 10 y, decided at
    36.2, which kills whoever it holds but a tank under its invulnerability (UNVERIFIED: nobody under one was seen in a
    blast), its damage shown 0.97 s later; 35.4 Photon on all eight, harmless;
  - 45.6 Spin Crusher on himself along the facing he has as its bar begins, 10 y (the sheet's 5 and his hitbox), 45
    degrees either side, a quarter circle in all (UNVERIFIED): a tank buster, so a non-tank seat in it dies and a tank
    seat on any job lives, asked for no cooldown, a human thrown 3.5 y away from him short of its anti-knockback
    (UNVERIFIED);
  - 53.2 the water and the lightning go off, and a tornado rises 1.0 s after the water where its old carrier stood 0.5 s
    after it (UNVERIFIED: between 0.3 and 1.0 s); 55.5, in a run pinned to end with the part, the timeline ends
    (`EndsHere`): the piece is `Over`, nothing decides or walks from then on, and the run reports a second later.
- `TeaP2Nisi`: who carries which colour until when, kept in the piece since a status that runs out is gone before
  anything sees it go. Each tick a colour copies, with a fresh 36 s and a `TeaP2NisiPass`, to every living player within
  1.0 y of a carrier, centre to centre, that lacks it, a carrier of another colour included, read off the table as the
  tick began, so a colour received passes on at the next tick; a player that would carry two dies at once of Final
  Sentence (`TookASecondNisi`) and keeps what it had, godmode hearing of a touch once until the two part and meet again.
  A touch between two of one colour does nothing, never refreshing one. A colour nobody carries any more kills nobody
  here, nor is it said: Gavel is where it costs. UNVERIFIED: that a player with none touching two carriers of
  different colours dies alone; that a colour can be taken again the moment its own runs out, so a holder still
  touching a carrier of it takes a fresh one in that tick (any immunity after a run-out is under 3.4 s); and that in a
  landing with a seat of the group dead the living keep the colours dealt them (the fight was seen giving them alpha,
  then beta). `MustNotMeet` says whether a touch would copy or kill; `Give` and `Clear` are a later start's and
  Gavel's.
- `TeaP2Compressed`: each element's carrier from its landing until it goes off, its next carrier until it lands again,
  and each Resistance Down until it runs out. As both go off, the water first, each takes in everyone within the sheet's
  8 y of its carrier: a carrier of that element's Resistance Down in it dies, as does everyone in a water of fewer than
  three (UNVERIFIED that two die: six waves of two of eight killed nobody, the other two both in them) or a thunder of
  three or more (UNVERIFIED), short of a tank's invulnerability (UNVERIFIED: nobody under one was seen in a stack). The
  water moves to the first seat of the run's order it took in, other than its carrier, the lightning to the other player
  in it, nearest its carrier first (UNVERIFIED with three or more: it was only seen to take two), or back to a carrier
  alone in it, which dies only at its next go-off; one with nobody alive to take it kills everyone at once, and one seat
  due both kills everyone as both land on it (UNVERIFIED: one source, never seen). Resistance Down (2144, 2145) lands on
  each old carrier 0.625 s after the go-off for 31 s, the debuff on its next carrier 0.67 s after for 29 s. A carrier or
  next carrier that dies sets off its element's Punishing 0.09 s on, which kills everyone: with no health played, the
  sim's stand-in for the chain the fight plays, where one Punishing kills only those already hurt and the party falls
  once it kills the other element's carrier, whose own Punishing kills everyone (UNVERIFIED for a party at full health,
  which one Punishing alone would leave standing).
- `TeaP2Tornado`: a `TeaLiquidRage` on no water, the bots walking round 7.8 y of it, which kills nobody who enters it.
  From its wave + 4.69 (3.69 s after its rise, `FirstChecksAt` on the run's clock; `TornadoRises` takes the time it rose
  on the run's clock, before the run's start for one a later start puts in place, so the frame it rises in moves none of
  its checks), while it stands unfrozen, it tethers the nearest living player within 7 y (UNVERIFIED: between 5.30
  y, the farthest a player standing still was tethered from, and 7.23 y, the nearest one standing still that a free
  tornado passed over, Dec 2026; the bots keep out of 7.6 y, `BotsKeepOutOfATornado`, the reach once taken): one in its reach as a check falls due at that moment, and with nobody there whoever comes in first, at
  once, the tornado looking every frame until one does (`NextCheckAt` is then the moment it reads); after each tether it
  checks again 0.76 s later (UNVERIFIED, the user's pick of 2026-11-29: four first tethers of thirteen fell 0.1 to
  0.34 s off a strict beat from the wave + 4.69, and on two logs four tethers came later than the tornado could tether
  and off that beat, none on a player drawn more than a yalm inside its reach then or half a second before its tether,
  by the client's positions). 0.3 s after a tether (UNVERIFIED) its Drainage kills that player and everyone within
  6.5 y of it, short of a tank's invulnerability (UNVERIFIED for a tank: one was seen to live through it); one that
  died first takes nobody. Whom it spares it throws
  10 y straight away from the tornado at 20 y/s, the Knockback sheet's row its hit names (66), a human short of its own
  anti-knockback and no bot (`TeaParty.Thrown`), so a spared human tank leaves its reach. `Freeze` stops its checks and
  leaves it standing (UNVERIFIED: that a Drainage already tethered is stopped too), `Leave` takes it away; either drops
  a tether already out. One its owner has left standing (`LeftStanding`: neither puddle froze it, or Flarethrower's cone
  did not burn it) checks on and floods the arena 25.73 s after its wave (`P2Duration.TornadoFloodsAfterItsWave`,
  `FloodsAt`) unless it is frozen or gone by then: Severe Contamination from it, which kills everyone, once (`Flooded`),
  the deaths given the reason it was left standing with. The second tornado so flooded the arena 16.7 s after the cone
  missed it; UNVERIFIED for the first, never seen left standing, and the third leaves with the gaol before it
  would. The sim's wipe stands in for the party falling, as the one flood seen took it down with the Punishings it set
  off. It schedules nothing, so neither its checks nor its flood keep a run going. The Chakrams part's tornado checks
  first 2.39 s after the part's end, in Missile Command, which freezes it.
- Each death's reason states its rule: `TeaP2Actions.CaughtInAChakramsLane`, `CaughtInAHawkBlaster` and
  `CaughtInSpinCrusher`; `TeaP2Nisi.TookASecondNisi`; `TeaP2Compressed`'s `WaterSharedByTooFew`, `SecondCrashingWave`,
  `NobodyToTakeTheWater`, `ThunderCaughtTooMany`, `SecondCrashingThunder`, `NobodyToTakeTheLightning`,
  `WaterCarrierDied`, `LightningCarrierDied` and `TookBothCompressed`; `TeaP2Tornado.DrainedByATornado` and
  `InATornadosDrainage`.
- The Chakrams part's rolls, from a fork of their own (`"tea-p2-chakrams"`), in the fight's order: the Nisi's group and
  its four colours, dealt in seat order; the first water's healer (with neither healer alive the water is not played,
  no stack and no tornado: UNVERIFIED); the first lightning's order of the damage dealers,
  then the main tank and the off tank, who take it only with no damage dealer alive (UNVERIFIED as a rule: the main
  tank was seen to take it once so, the off tank never); the chakrams' axis and each chakram's order of seats; whom the
  first water moves to (UNVERIFIED: that the game draws each evenly). Settings:
  Nisi start on, Chakrams, and per seat Your Nisi (a colour puts the Nisi on that seat's group) and Your compressed
  debuff (a healer's the water, a damage dealer's the lightning; a refusal puts it last). A local run shows only the
  player's own row; a row per seat needs a host's session, which the scenario doesn't support (no multiplayer), so
  the per-seat rows, `HasPerPlayerSettings` and the seats' conflicts are there for that day and are reached only by
  tests (`PerRole.ForceSeats`). `Validate` refuses a combination no seating can honour, and in a local run Nisi start
  on beside Your Nisi.
- The Missile Command part, on its own clock (t = K - 53.5), from 2 s before Missile Command's bar to 2.3 s before
  Verdict's; a run from the Chakrams part goes on into it at its own 55.5. Its rules, rolls and settings are tested on
  the stage, whose header has its timeline, and its strat's spots and margins on every roll. Each time below is the
  fight's but where it is marked:
  - 0.0 a later start here puts what the first water left in place (below); 2.0 Missile Command, Brute Justice's 3 s
    bar, cast at nobody, which holds him to 8.1 and starts nothing itself: each attack of the part comes at its own
    time; 2.39 the first check of tornado 1, the Chakrams part's (its wave + 4.69), then by the Chakrams part's
    tornado rule until the ice freezes it;
  - 6.16 Earth Missile: the two living players farthest from Brute Justice's centre are read 0.045 s before, as the
    server places a helper under each, and a helper casts the sheet's 5 y circle on the spot each stood on then
    (`P2Duration.EarthMissilesAreReadBeforeTheirCast`); decided as its bar ends, at 8.86, it kills whoever stands in it
    then but a tank under its invulnerability, its damage shown 0.93 s later (UNVERIFIED: 0.63 s after the hit goes
    out); it lands at 9.16, and 0.9 s later a sludge lies on each spot, until 21.76;
  - 8.08 the head markers, the ice (67) on the State's tank and Enumeration (65) on its two damage dealers, those alive,
    with which the two farthest are read again; 8.17 Hidden Minefield on the spots they stood on then
    (`P2Duration.TheMinefieldIsReadBeforeItsCast`, 0.09 s), decided at 10.87 as the missiles are, which lands at 11.17
    and leaves an unseen mine on each circle's centre;
  - 13.2 the Ice Missile from a helper round the living ice tank where it stands then, the sheet's 6 y: its tank takes a
    plain hit and whoever else it catches dies a second later, but a tank under its invulnerability (UNVERIFIED: that a
    second player dies, and the engine's 1 s); and the Enumerations resolve. 14.0 the small ice settles where the Ice
    Missile landed, to 20.95; 15.5 its freeze; 18.0 the ice grows on the same centre, the two standing together until
    the small one fades; 19.45 the grown ice's freeze; it fades at 23.8 in a run that plays the Verdict part and stands
    to the run's end otherwise;
  - 19.7, no event: group B's first-pass copies run out; 20.2 a mine still live goes off as Hidden Mine Shrapnel from a
    helper and kills everyone, once (UNVERIFIED: no mine was seen left); 22.9 (K 76.4), in a run pinned to end with the
    part, the timeline ends (`EndsHere`): nothing decides or walks from then on, and the run reports a second after the
    last sludge's despawn at 23.06. A tornado neither puddle froze is left standing and checks on; in a run that plays
    the Verdict part it floods the arena with Severe Contamination at 23.43 (K 76.93, the Verdict part's 0.53), 25.73 s
    after its wave, and kills everyone (UNVERIFIED for this tornado, never seen left standing: the second one's flood,
    timed so from its own wave), and a run pinned to end with the part ends before it.
- `TeaP2Sludge`: EObj 2004364 on its missile's spot from 0.9 s after it lands until it fades 11.7 s after it appeared,
  despawned 1.3 s on, the bots walking round it 0.2 y wider than its 5 y (UNVERIFIED: about 4 to 6 y on the one stay
  seen). Whoever living stands within 5 y of one carries Sludge (287) and Heavy (1796, its param 40: 40 % slower) from
  its entry, as the fight gives them, both taken off as it leaves, dies or the sludge fades round it; one that stays
  2.0 s dies of it, once a stay, but a tank under its invulnerability (UNVERIFIED, the grace and the kill: the fight
  hurts over time, and the one stay seen, 1.25 s, took no tick). The engine slows a seat it walks, a bot or the
  debug-driven player, by Heavy's param (`MovementSpeed`), and the bots never enter a sludge; whether the client slows
  the human for the sim's Heavy is an in-game check, and the human's slow stays unplayed if it does not.
- `TeaP2Mines` (each a `TeaP2Mine`): laid at the minefield's landing on each circle's centre, drawn as nothing, with no
  obstacle, since the off tank sets them off. Each tick the first living player in seat order whose centre comes within
  5 y of a live mine's (`P2Geometry.MineStep`, the minefield's own circle; UNVERIFIED: between 4.9 and 5.45 y) sets it
  off, once, the presses heard just before caught up first: Hidden Mine from a helper at the mine shows the hit, and
  into one `Verdicts` the stepper dies on a non-tank seat, or as a human tank on a tank's job short of 0.2 of its own
  mitigation counting no invulnerability (`P2Rules.HiddenMineMitigation`, through `TeaParty.ShortOfMitigation`: Rampart,
  Bulwark or Dark Mind alone is enough, an invulnerability alone is not), and everyone else within the sheet's 8 y of
  the mine's centre, not the stepper's, dies; no invulnerability spares anyone (UNVERIFIED: the fight was only seen to
  hit whoever set a mine off, under its cooldowns; the blast's kill on others, a non-tank's death and the 0.2 are
  picks). A mine walked onto before it lies does nothing, and a seat still within 5 y of its own minefield's centre as
  the mine lies sets it off on the first tick.
- `TeaP2Ice` and the freeze. The Ice Missile's landing (`Lands`) sets where the ice landed; the small puddle (EObj
  2004365, 6 y, the bots' obstacle 0.2 y wider) settles there 0.8 s later and fades 6.95 s after it settled; `Grows`
  lays the grown one (EObj 2004366, 10 y, 0.2 y wider for the bots) on the same centre, which fades 5.8 s later only
  when told it leaves; nothing grows where no ice landed. Whoever living stays 2.0 s within the radius standing (6,
  then 10 once grown) of where it landed dies of it, once a stay, but a tank under its invulnerability (UNVERIFIED: the
  radii for a player, the grace and the kill; nobody was seen in either). Two checks freeze the standing tornado: as
  the small puddle has settled (15.5, the Ice Missile + 2.3), if its centre lies within 10 y of where the ice landed
  (`P2Geometry.SmallIceFreezesWithin`, the puddle's 6 and the tornado's 4 y hitbox; UNVERIFIED: the small puddle froze
  tornadoes up to 9.19 y off and none from 10.37 y), and as the grown one has grown (19.45, + 6.27), within 14 y
  (`GrownIceFreezesWithin`; UNVERIFIED past 11.87 y). A freeze stands the Gelid Gaol on the tornado's centre and has it
  `Freeze`, checking no more, and `Leave` 1.0 s later; one still unfrozen after the grown check is left standing
  (`TheTornadoWasNotFrozen`) and floods the arena 25.73 s after its wave, if it still stands and the fight still plays
  (`TeaP2Tornado`). A dead ice tank leaves no ice, so no freeze. `LayTheGrown(at, secondsLeft)` is a later start's.
- `TeaP2GelidGaol`: BNpc 11393 (name 9219) on the frozen tornado's exact centre, seen, untargetable and never on the
  enemy list, once a run (`StandsOn`, `Enemy`); it decides nothing, and stands until it fades after Propeller Wind in
  the Verdict part.
- `TeaP2Enumerations`: `Mark` puts the markers on the living of the State's two damage dealers; `Resolve`, 5.1 s later,
  casts Enumeration from a helper on each living marked player where it stands then (a row with no effect, so a right
  count shows no hit, on upstream's lock for the same row) and takes in everyone within 5 y of it, the marked one among
  them (`P2Geometry.EnumerationRadius`, the sheet's range; UNVERIFIED: between 4.86 and 6.20 y). Into one `Verdicts`:
  anyone in both kills everyone in either (UNVERIFIED: never seen; upstream's TEA kills that player alone), else a
  circle holding other than three kills everyone in it, a tank under its invulnerability too, as upstream's Wormhole
  plays the same row (UNVERIFIED: nobody under one was seen in a circle; four were seen to die of one; and that fewer
  than three die, since of eight circles seen holding one or two by the client's positions only one, a pair, was hit:
  lone marked players never were). A marked player dead by then has no circle.
- The second pass is the Nisi's own rule (above): group B carries the first-pass copies to 19.7, and each colour copies
  back to group A at the 1.0 y touch. From 19.7 group B holds none, and a touch with a carrier, its own partner
  included, would hand it a fresh copy too early for the third pass, so each pair parts once it carries one colour. A
  colour left with no holder kills nobody here and is said nowhere: Gavel, in the Verdict part, is where it costs, so a
  run pinned to Missile Command alone shows only that its colour has no holder. A dead carrier of a compressed debuff
  still sets off its Punishing; neither goes off in this part (the next go-off is the Verdict part's, at its 4.53, 27.43
  s into this one). Brute Justice and Cruise Chaser walk after their tanks by `TeaBoss`'s rule, Brute Justice held from
  2.0 to 8.1; Cruise Chaser casts nothing here.
- Each death's reason states its rule: `TeaP2Actions.CaughtInAnEarthMissile`, `CaughtInHiddenMinefield` and
  `CaughtInTheIceMissile`; `TeaP2Sludge.StoodInSludge`; `TeaP2Mines`' `NonTankOnAMine`, `MineWithoutMitigation`,
  `InAMinesBlast` and `AMineWasLeft`; `TeaP2Ice.StoodInTheIce`; `TheTornadoWasNotFrozen`, the piece's; and
  `TeaP2Enumerations`' `AnEnumerationHeldTheWrongCount` and `InBothEnumerations`; besides the tornado's and the
  compressed debuffs'. None names the mine's step distance or the touch.
- Missile Command's rolls, from a fork of their own (`"tea-p2-missile-command"`), each drawn whether forced or not, in
  the fight's order: the ice tank, a coin between the two tank seats, and the Enumeration pair, the four damage dealers
  shuffled with the seats asked for moved to the front and those refused to the back, the first two (UNVERIFIED: each
  roll's odds). Settings: Ice on (Auto, Main tank, Off tank) and per damage dealer's seat Your Enumeration (Auto, Yes,
  No), `Validate` refusing three seats or more asking for one or refusing one; the per-seat rows are for a host's
  session, as the Chakrams part's are. Tests pin both through the internal `IceTank` and `EnumerationPair`.
- A later start at Missile Command (the strat's `Run`, through the pieces' public methods) stands both bosses where the
  first water left them for the axis, Brute Justice on (4.4, -9.3), (-2.6, -9.2), (0, -9.6) or (2.6, -9.2) for
  north-south, north-east / south-west, east-west and south-east / north-west chakrams, turned to the main tank's spot,
  and Cruise Chaser on (-7.3, 6.9), (0.8, 10.0), (0, 10.0) or (-2.7, 9.6), turned to the off tank's. At 0 every seat
  stands where the first water left it, exactly and facing the middle: the main tank on (0, -15.9), the off tank 4 y
  from Cruise Chaser on his 100, the first water's healer 9 y from D on 80, the other healer on 0, R1 on 180 and R2 on
  130 (those of them the first lightning missed), the first lightning's damage dealer on the 18 y circle 5 y from the
  main tank's spot (east for M1 or R2 after north-east / south-west or east-west chakrams, west otherwise) and each
  other melee on its spot off Brute Justice's rest; but a human R1 that had the first lightning, a human from the first
  frame, stands 13.8 y along its walk from there to its bait, facing it (a bot R1 starts at the wall). The tornado rises
  on D as one that rose 1.3 s before, first checking at 2.39; each first-pass copy goes on group B with 19.7 s, the
  second water on the first seat of its order that the first water hit but that water's healer and the lightning on the
  main tank, each with the 27.37 s the fight's constants leave after the go-off 2.3 s before the part, and each
  Resistance Down on its last carrier with 29.325 s.
- What stands at K 76.4 (22.9), which a start at Verdict will put in place: with the bots' drops the tornado frozen at
  15.5 and gone at 16.5, its gaol on its centre; the grown ice on the drop, the small one and the sludge gone; both
  mines gone, the later by about 15.2; group A carrying its own colours back, with about 26.75 s for the healers' pairs,
  29.95 for the main tank's (28.2 after the off tank's ice) and 29.3 for the off tank's (29.55), and group B none; the
  compressed debuffs with 4.47 s and the Resistance Downs with 6.425 s; Brute Justice 7.9 y short of the main tank's
  ice drop, on (-2.76, -9.93), (-2.60, -9.20), (-2.65, -9.36) or (-2.67, -9.47) by the axis, or on his rest after the
  off tank's ice, turned to the main tank, and Cruise Chaser about (0.5, 10.5), turned to the off tank; and every seat
  on its spot for the second water and lightning (the strat's moves, below).
- The Verdict part, on its own clock (t = K - 76.4), from 2.3 s before Verdict's bar to 2 s before Photon 2's; a run
  from Missile Command goes on into it at its own 22.9. Its rules, rolls and settings are tested on the stage, whose
  header has its timeline, and its strat's spots and margins on every roll. Each time below is the fight's:
  - 0.0 a later start here puts what Missile Command left in place (below); 0.9 the grown ice fades, as it does in a run
    from Missile Command;
  - 2.3 Verdict, Brute Justice's 4 s bar, cast at nobody, which holds him to 8.4; 0.8 s after it goes out (7.1) each
    living seat takes its Final Judgment and Penalty III, both with no timer (`TeaP2Nisi.Judge`): each colour on one
    support and one damage dealer, the State's roll; the piece keeps each seat's colour, a seat dead by then taking
    neither status. Penalty III only shows (UNVERIFIED what it does);
  - 4.53 the second water (on its carrier on B, three in it) and lightning (on the main tank, with the first water's
    healer) go off by the Chakrams part's rule, the water to the first seat of the State's order in it and the lightning
    to the other of its two; tornado 2 rises at 5.53 where the water's carrier stood at 5.03 and checks from 9.22 by
    the Chakrams part's tornado rule;
  - 9.42 Limit Cut, Cruise Chaser's 2 s bar at nobody: the placement he has as it begins (facing his tank) is kept for
    the shield, and the bar's hold, 10.2 s from its release (UNVERIFIED that the hold is the bar's own), keeps his spot
    and facing on into Whirlwind's bar and its hold, to 28.64, whatever his tank does; Invincibility (775) 0.62 s after
    it goes out, with his animation slot 1 (`P2AnimationState.LimitCutSlot`), the Plasma Shield 3.2 s after it (14.62);
  - 9.44 Flarethrower, Brute Justice's 3.9 s bar at nobody: as it ends (13.04) he picks the closest living player, and
    0.36 s after it goes out (13.70) fires the cone toward where that player stands then (below); he is held to 15.8;
  - 19.66 the shield is judged, at the moment the fight's invincibility ended as it broke (below);
  - 21.54 Whirlwind, Cruise Chaser's raidwide, harmless, unless the shield stood: then everyone dies as its bar ends
    (25.24), no invulnerability sparing them; his slot 1 goes off 0.8 s after it goes out (26.34);
  - 34.26 the third water (on its carrier just west of B, four in it) and lightning (on the first water's healer, with
    the off tank) go off; neither debuff they move on goes off again before Gavel's clearing; tornado 3 rises at 35.26
    and checks from 38.95 until it leaves with the gaol;
  - 46.69 Propeller Wind, Cruise Chaser's 6 s bar from where he stands, cast at nobody (held to 55.79): as it ends
    (52.39) everyone he sees dies (below), and 3.1 s after it goes off (55.79) the gaol and tornado 3 fade;
  - 49.81 Gavel, Brute Justice's 5 s bar, a raidwide that hurts nobody: as it ends (54.51) the Final Judgments are read
    (below), and 2.05 s after it goes out (56.86) the clearing, whatever was read;
  - 60.1 (K 136.5) the Super Jump part begins, or in a run pinned to end with the part the timeline ends (`EndsHere`).
- `TeaP2PlasmaShield`: 3.2 s after Limit Cut goes out the shield (BNpc 11343, named 8658) stands 4.25 y ahead of Cruise
  Chaser's centre along his Limit Cut facing and 0.3 y to its right, turned as he was, targetable, listed and carrying
  Directional Invincibility (1125). It is spawned as a part of Cruise Chaser (`EnemySpawnConfig.PartOf`, his entity id,
  slot 0), as the fight's is, and the client then places it itself every frame from his BNpcParts row (42, times his
  scale, 0.85): 4.25 y ahead of him and 0.3 to the side on the floor, turned as he is, its name plate 5.6 y up, its model
  hung on his and its hitbox 2.55 y. Spawned as an enemy of its own (up to 0.5.3.2) it lay on the floor, name and all,
  with a 5 y hitbox. So never raise its position: the fight's own is on the floor too, and the client writes over it. His
  own model shows the raised shield, lit by model state 4 and animation slot 0 on him (`P2ModelState`,
  `P2AnimationState.ShieldSlot`; UNVERIFIED which of the two lights it) as it stands and put out as his Invincibility
  ends. No damage is played, so it is judged at 19.66: with three or more living players in
  front of it (within 45 degrees of its facing, seen from its own centre, and half a yalm or more from it: one on its
  centre faces no side of it) it breaks (`Defeat`) and he loses his Invincibility; with fewer it stands, he loses his
  Invincibility and gains Damage Up (290), as the fight leaves him once an unbroken shield's time is up, and Whirlwind
  kills everyone. Nothing is said either way. In the fight his Invincibility ends where the party breaks the shield, or
  with Damage Up at Limit Cut's cast + 11.05 s (K 96.8, the part's 20.47) where it never breaks; the sim judges at K
  96.06, where one party broke it (plan D 8.4 item 1 A, a default), 0.8 s before that deadline, and the deadline is the
  user's to take. UNVERIFIED: the count of three, which stands in for the party's damage, what Whirlwind does with the
  shield standing, and the front's 45 degrees (between 34.7 and 52.6).
- Flarethrower, through `TeaBossCone` (`BruteJusticesCone` on the piece): the pick is the closest living player as the
  bar ends, his target or not, or the closest living one if it has died by the cone; he is turned to it 0.1 s ahead for
  his model. The cone (18502) is the sheet's 100 y from his own spot with no hitbox added, 45 degrees either side
  (UNVERIFIED: between 44.5 and 53.4), hurts nobody and leaves Fire Resistance Down II (2098, 5.96 s) on whom it covers;
  its own hold, 2.1 s (UNVERIFIED, his other bars'), replaces what the bar left. Every tornado still checking whose 4 y
  hitbox it reaches is burnt: it checks no more and leaves 1.24 s after the cone (UNVERIFIED that the hitbox is what
  counts, the engine's reading of an NPC). One it does not reach is left standing (`TheTornadoWasNotBurnt`): it checks
  on and floods the arena 25.73 s after its wave (30.26), once, if it still stands unfrozen and the fight still plays
  (`TeaP2Tornado`). With nobody alive no cone goes out.
- Propeller Wind, cast with no effect, so it shows no hit on anyone: as its bar ends every living player Cruise Chaser
  can see from where he stands dies (`TeaP2GelidGaol.SeenByCruiseChaser`, through one `Verdicts`), short of a tank's
  invulnerability, the presses heard just before caught up first. Only the Gelid Gaol hides anyone
  (`TeaP2GelidGaol.HiddenFrom`): everyone while his centre stands within its 2.88 y hitbox of its centre, since every
  sight line from there starts inside it; beyond that, whoever stands farther from him than its centre and within
  asin(2.88 / d) of its bearing, d his distance from it; nobody once it has left. 3.1 s after it goes off the gaol
  fades, and every tornado still standing with it (`GelidGaolFadesAfterTheWind`): the client drops both on one tick 3.3
  to 3.8 s after the wind, once half a second's fade is over. The wind's own schedule, so Gavel's reading can't leave
  the gaol standing. In the fight that is about 1.6 s after Gavel goes out, so which of the two takes them can't be
  told. UNVERIFIED: the model of his sight past the gaol and that the wind kills whom he sees (the guides'; the one pull
  seen had its one living player hidden).
- Gavel: as its bar ends, a living player that does not carry the Final Decree Nisi its Final Judgment names kills
  everyone (`TeaP2Nisi.NotHeldAsJudged`, each death as Final Sentence, 18493, through `WipeAllPlayers`, so no
  invulnerability spares it), unless every seat judged that colour has died too: Gavel reads the living. Nothing is cast
  for it (18493 is a single-target row, and cast at nobody would show nothing). So every colour lost anywhere in the
  fight is paid for here, and nowhere before. Either way, 2.05 s after it goes out, the clearing takes off every Nisi,
  Final Judgment, Penalty III, compressed debuff and Resistance Down (in the fight the first four go in one instant);
  until then the Nisi still pass and clash. From the clearing nothing is carried, so a death sets nothing off. It is scheduled as the bar
  starts, never from the reading: a miss under godmode is reported and the run plays on, and a clearing skipped there
  left the Nisi on to clash in the Super Jump part. UNVERIFIED: that a miss wipes (the guides', never seen).
- The third pass and the line-up are the Nisi's own rule (above), nothing added: each of group A holds its own colour
  from the second pass until that copy runs out (26.75 s into the part with the bots' timing, and later for the tanks'
  pairs); in the third pass each of group B takes its Final Judgment's colour from the seat of A that holds it (the Nisi
  on the supports), or each of A gives the colour it holds to the seat of B judged it (on the damage dealers), so that
  every seat of B then holds its own judgment's colour past Gavel; a giver whose copy runs out while its partner still
  touches it takes the colour back with a fresh 36 s. In the line-up each of A takes its judgment's colour from the
  carrier of B judged it, and one that touches another carrier first takes that colour and dies with its own at their
  touch.
- Each death's reason states its rule: `TeaP2PlasmaShield.ThePlasmaShieldStood`, the piece's `TheTornadoWasNotBurnt`,
  `TeaP2GelidGaol.SeenByCruiseChaser` and `TeaP2Nisi.NotHeldAsJudged`, besides the Nisi's, the compressed debuffs' and
  the tornadoes' (the Chakrams part's).
- The Verdict part's rolls, from a fork of their own (`"tea-p2-verdict"`), each drawn whether forced or not, in the
  fight's order: whom the second water moves to (an order of every seat), the Final Judgments (the four colours shuffled
  onto the supports in seat order and again onto the damage dealers, so each colour falls on one of each), and whom the
  third water moves to (UNVERIFIED: each roll's odds; which support shares a colour with which damage dealer looks
  random). Settings: per seat Your Verdict (Auto or a colour), which gives the seat that colour, traded with whoever of
  its group had it, `Validate` refusing two seats of one group asking for one colour; the per-seat rows are for a host's
  session, as the other parts' are. Tests pin the three through the internal `VerdictColours`, `SecondWaterMovesTo` and
  `ThirdWaterMovesTo`.
- A later start at Verdict (the strat's `Run`, through the pieces' public methods; the spots are in the part's moves,
  below) stands both bosses, the gaol on D and the grown ice on the ice drop to fade 0.9 s in, gives group A its own
  colours back with the seconds the bots' second pass leaves them, lands the second water on its carrier and the
  lightning on the main tank with 4.47 s and each Resistance Down on its last carrier with 6.425 s, as the fight's
  constants leave them, and stands every seat where Missile Command leaves it; at 0.5 each boss takes its tank
  (`TakeTargets`).
- What stands at K 136.5 (60.1), which a start at Super Jump puts in place: nothing carried, no gaol and no tornado, the
  planner idle since its stand-down at 57.05, both bosses free and on their tanks, Brute Justice where the main tank's
  walk beside the line-up left him, Cruise Chaser west of the off tank, and every seat on the line-up, each carrier on
  its colour's place and its partner half a yalm north or south of it. A run that plays Super Jump goes on from there at
  the part's 0.5; one that does not ends at 60.1 and reports a second later.
- The Super Jump part, on its own clock (t = K - 136.5; the logs put Photon and the punch 0.2 s earlier, within the
  report's 0.25 s, and left them):
  - 0.0 in a run from J Kick the Verdict part's 60.1, the party on the Gavel line-up; a later start here opens on that
    line-up, the bosses where it leaves them, and at 0.5 each boss takes its tank;
  - 2.0 Photon: Cruise Chaser's 3 s bar, cast at nobody so that its end turns him nowhere; it goes out at 5.0 and he
    stands still until 8.1; at 5.36 a helper's hit on each living tank seat, harmless;
  - 9.0 Double Rocket Punch at Brute Justice's target: its bar ends and it is decided at 12.7, and it lands at 13.0; he
    stands still until 15.1;
  - 16.0 Super Jump's 3.9 s bar, from which Brute Justice keeps his spot and facing to the end, whatever his tank does;
    19.6 its bar ends and he picks the player farthest from his centre; 20.2 he is turned to the one he lands on; 20.3
    he lands where that player stands then, or on the farthest living one if it has died, and stays there;
  - 22.5 he is turned to the living player farthest from him; 22.6 Apocalyptic Ray starts, its direction set, and hits
    at 23.22, 24.29, 25.36, 26.43 and 27.5, each killing 0.18 s later, so a seat the fifth hit caught dies at 27.68;
  - 28.3 (K 164.8) both fall. No hit goes out and nothing is decided from then on, but a death a hit dealt before still
    comes (`ADeathARayHitDealtBeforeTheFallStillComesAfterIt`, on the piece). Both have faded out by 29.6, and the run
    ends a second later. Whirlwind 3 and the enrages come after the fall and aren't played.
- Double Rocket Punch is decided as its bar ends, round where the target it was cast at stands then, through
  `TeaTankShare` (TEA P4's Capital Punishment is decided by it too): each player within the sheet's 3 y of that dies
  of the first rule it breaks, a non-tank seat, fewer than two in it, or a human
  tank on a tank's job without 0.2 of mitigation up (`P2Rules.DoubleRocketPunchMitigation`, in
  `Mitigation.Effective`'s terms). The mitigation is asked through `TeaParty.ShortOfMitigation`, as Missile Command's
  mines ask theirs, only with "Require tank mitigation" and "Resolve your own actions" on, as the Gauntlet asks Cosmo
  Dive's and P1 Drainage's: a tank seat's
  human on another job, a bot and a debug-driven player pass. Rampart up as the bar ends is enough, Camouflage or
  Oblation alone is not, and Heart of Corundum is while its Clarity is up. A tank under its invulnerability is spared
  all three and still counts as one of the two. With its target dead by then it decides nothing: its hit still shows
  round where that target fell, and kills nobody. The deaths are dealt through `Verdicts`, so godmode hears of each
  once; its damage shows a second after the bar's end (UNVERIFIED).
- Super Jump's landing kills everyone else within the sheet's 10 y of it at once, a tank under its invulnerability
  too: the death stands in for the fight's throw, by a distance nobody gives, which an invulnerability doesn't stop,
  and an anti-knockback saves nobody here either. The player landed on isn't hurt. A cast at a location never turns
  its caster, so he is turned toward the landing 0.1 s ahead, for his model, which shows a turn a flush late, and
  again as it is cast; it is cast from where he stands, so that the client's action carries both ends of the leap,
  and he is then stood on the spot. Its damage shows 0.98 s after it, as upstream's `TeaActions.SuperJumpHit` shows
  the same hit in P3's Wormhole.
- Apocalyptic Ray goes toward where the living player farthest from him stands as it starts, or the way he faces with
  nobody else alive: the logs aim it there, 0.7 degrees off on a median (n=23), and not at his target, up to 46.7
  degrees off it. Its five hits come from a helper on his spot, so each reaches the sheet's 25 y and the helper's
  half yalm, 25.5 y (cast by him from his own spot it would reach 30.4 y), 45 degrees either side of its line. Each
  kills whoever stands in it as it goes out, but for a tank under its invulnerability, the death showing 0.18 s
  later, as upstream's `TeaActions.ApocalypticRayHit` shows the same hit; a seat on his centre is in it, and godmode
  hears of a seat once for each hit.
- Both bosses fall without dying (`TeaBoss.Leave`): each turns untargetable, leaves the enemy list and fades out.
- Each death's reason states its rule: `NonTankInThePunch`, `PunchTakenAlone` and `PunchWithoutMitigation` (the
  punch), `StoodWhereHeLanded` (the landing), `TeaP2Actions.CaughtInTheRay` (which names neither the ray's aim nor its
  angle) and `TeaZone.WentPastTheRim`.
- The human's own presses decide a tank's cooldowns under the punch, and its invulnerability under the punch and the
  ray: read off its status, which `TeaPresses` adds itself as it hears the press, so it counts with "Resolve your
  own actions" off too, as in P1. The strat presses nothing for anyone in this part.
- The Super Jump part rolls nothing: Photon goes to the tank seats, the punch to his target, Super Jump and the ray to
  the farthest player, each read as the fight plays. No setting is the part's own.
- For the Chakrams part, and for both bosses, the fight settles every time of its timeline, both bosses' J Kick spots
  and facings, their walk and stop, their holds (Brute Justice 2.1 s after his bars and 3.1 s after J Kick, Cruise
  Chaser 3.1 s, and 4.2 s after Optical Sight), Cruise Chaser's warp-in 0.05 s before J Kick and the slot J Kick sets,
  the Nisi's 0.8 s and 36 s, its 1.0 y contact and copy rule, the compressed debuffs' 0.8 s and 29 s and the Resistance
  Downs' 31 s with their 0.625 s and 0.67 s, whom each debuff lands on and moves to, the chakrams' ring, aim, lanes,
  pop-in and fade and the lane's 30 y throw, the stacks' 8 y, the tornado's rise 1.0 s after the wave, its first check
  and its second 0.76 s on, Drainage's 6.5 y and its throw, and the Punishing's 0.09 s; a Hawk Blaster killing whoever
  it hits, its damage 0.97 s after its bar ends, and a carrier of a Resistance Down dying in its element's next stack.
  UNVERIFIED, with the bounds the fight leaves: the walk's set-off (past the 2.48 y a boss free to walk lets a still
  target stand) and what J Kick's slot 7 shows; in `TeaP2Constants`, Spin Crusher's 45 degrees (under 71 if it reaches
  5.75 y or more) and its 3.5 y throw, a hit nobody was seen to take; the damage delays of the lane (1.15 s) and Spin
  Crusher (1 s, the engine's placeholder); the blaster helper's 0.6 s lock; the tornado's reach, 7 y (between 5.30 and
  7.23 by players standing still), the moment its spot is read, 0.5 s after the wave (between 0.3 and 1.0 s), what it does between its checks (a
  player coming in tethered at once; four first tethers of thirteen fell off a strict beat), and its Drainage 0.3 s
  after its tether (between 0.09 and 0.67 s; 0.09 to 0.22 s on two logs); Provoke taking hold 0.38 s after the press
  (between 0.03 and 1.28 s, a median 0.45); and that two in the water die (six waves of two of eight killed nobody)
  and three in the lightning (it was never seen crowded). In the actions and the pieces: that a
  non-tank in Spin Crusher dies; that the blasters' spots are read as Optical Sight goes out, not 0.2 s later as their
  casts start; that a lane, a blast, a stack or Drainage spares a tank under its invulnerability, and that Drainage
  kills a tank (one was seen to live through it); the lightning's pick among three or more; both debuffs on one seat
  killing everyone; a lone Punishing's wipe; the lightning on the main tank, then the off tank, with no damage dealer
  alive, and no water with neither healer alive; that a player with no colour touching two dies alone; that a colour can
  be taken again the moment its own runs out (any immunity after a run-out is under 3.4 s); that the living keep the
  colours dealt them when a seat of the group has died (the fight was seen giving them alpha, then beta); that a freeze
  stops a Drainage already tethered; and every roll's odds.
- For Missile Command the fight settles every time of its timeline but the mines' 20.2 and the part's end (the bar at
  2.0, Brute Justice's 3.1 s hold after its release, the missiles at 6.16, the markers at 8.08, the minefield at 8.17,
  Enumeration and the Ice Missile at 13.2, the freezes 2.3 and 6.27 s after it and the growth 4.8 s after it), the two
  farthest from Brute Justice's centre read as the server places a helper under each, 0.045 s before Earth Missile's
  cast and 0.09 s before Hidden Minefield's, with the markers, the sludge's 0.9 and 11.7 s and its two statuses with
  Heavy's 40, the ice's 0.8, 6.95 and 5.8 s and its grown puddle a second object on the same centre, the gaol on the
  tornado's centre and the tornado leaving 1.0 s after it, the markers on a tank and on two damage dealers 5.1 s before
  the Enumerations, three in one hitting nobody and four killing all four, and the Ice Missile on its tank alone.
  UNVERIFIED in `TeaP2Constants`, with the bounds the fight leaves, besides the reaches above (the sludge's, the mine's,
  the two freezes' and Enumeration's): the puddles' 6 and 10 y for a player, the sludge's and the ice's 2 s, a mine's
  0.2, the missiles' and the minefield's 0.93 s and the Ice Missile's 1 s, the 25.73 s after its wave at which an
  unfrozen tornado floods (the second tornado's, timed from its own wave), the part's end 2.3 s before Verdict's bar,
  and that the three puddles draw spawned with an id and a placement only (upstream's TEA spawns its voidzones with the
  content director's `EventId` 0x80037586, an `EntityId`, `TargetableStatus` 5, a per-object `Arg2` and `TimelineState`
  4, the arguments to try). In the actions and the pieces: that the missiles' and the minefield's circles reach the
  sheet's 5 y and kill there, that the Ice Missile kills a second player, that a mine's blast kills those near it and a
  non-tank that sets it off, that the sludge and the ice kill, that one in both Enumerations kills everyone in either,
  that fewer than three in one die and that an invulnerability takes nobody through a wrong count, that a mine left goes
  off at 20.2, an unfrozen tornado's flood, that the client slows a player for the sim's Heavy, and every roll's odds.
- For the Verdict part the fight settles every time of its timeline (the shield's breaking, Whirlwind, the third stacks,
  Propeller Wind and Gavel each seen once), Brute Justice's hold after Verdict and Cruise Chaser's after Propeller Wind,
  the closest player as Flarethrower's pick whether his target or not, a tornado the cone missed flooding the arena
  25.73 s after its wave, an unbroken shield's Invincibility ending at Limit Cut's cast + 11.05 s with Damage Up (290),
  the Final Judgments 0.8 s after Verdict, one colour on one support and one damage dealer, shown with Penalty III and
  no timer, the second and third stacks' carriers, counts and moves, Limit Cut's facing on his tank, the invincibility
  0.62 s after it and the shield 3.2 s after it on his centre + 4.25 y ahead + 0.3 y right, only the shield's front
  taking damage, seen from its centre, the cone 0.36 s after its bar along the pick, Fire Resistance Down II's 5.96 s,
  the tornado's 4 y hitbox and its leaving 1.24 s after the cone, the gaol's 2.88 y hitbox, Propeller Wind hitting
  nobody hidden, the gaol and tornado 3 gone 3.6 s after it, Gavel's clearing 2.05 s after Gavel, that Gavel reads the
  living and that no cone goes out with nobody alive. UNVERIFIED, besides those above: Brute Justice's hold after
  Flarethrower's and Gavel's bars (2.1 s, his other bars').
- For the Super Jump part the fight settles, in `TeaP2Constants` without a mark, Photon's hits 0.36 s after its release;
  the landing 0.4 s after Super Jump goes out (4.31 s after its cast, n=23); the ray's five hits, the first 0.62 s after
  it starts and the rest 1.07 s apart; that Super Jump lands on the farthest player and the ray goes at the farthest as
  it starts; the landing's and the ray's damage delays are upstream's for the same hits. UNVERIFIED there: the ray's 45
  degrees (it hit players up to 41.8 degrees off its line and missed them from 44.2); the second after which the punch's
  damage shows; Brute Justice's 2.1 s hold after the punch; that two in the punch always live and one alone dies, and
  its 0.2. In the actions and the piece: that Photon 2's "tanks" are the tank seats, not whoever holds the bosses (the
  logs' were both); that a non-tank in the punch dies, and that it kills nobody once its target has died; when Super
  Jump's pick is read, and that the others near the landing die (nobody else was ever hit by it); and when both leave
  (at once here).
- The strat (`TeaP2BjccLpduAi`, `partial`: the Super Jump part's moves in `TeaP2BjccLpduAi.cs`, each other part's in a
  file of its own) has no `arrivalTime` anywhere, so AiManager defers no move; the planner defers its own, which a
  seat's next order cancels.
- The Chakrams part's moves (`TeaP2BjccLpduAi.Chakrams.cs`), on t, LPDU's split strat board's spots:
  - 0.0 everyone teleported into the middle as Limit Cut leaves them; 0.5 the main tank to (7.9, 0) and the off tank to
    (-7.5, 0), across the middle from their bosses, which walk onto the centre once they take them (5.0); 6.0 everyone to
    the clock, 3.9 y out (MT 0, M1 45, H2 90, R2 135, OT 180, R1 225, H1 270, M2 315; `TeaP2BjccPlan.ClockBearing`):
    plain AiManager moves, before the Nisi land, jitter 0.15.
  - From the Nisi's landing every move goes through the planner (below), a single seat's too, and the watch looks at the
    human every 0.1 s from 18.0. From then the human's seat is expected on its clock spot, passing with its partner
    (`PassesWith`, which its orders carry until the pass), so that its partner's bot never steps aside from it, nor makes
    way for a pass it makes early; and next at its spot at the edge for the rolled axis, so that one leaving the clock
    before the bars is guessed heading there. 26.2, as the chakrams' bars show: each seat to the edge, 17.5 y out on its
    bearing for the axis (`TeaP2BjccPlan.WallBearing`: 50 degrees or more off the axis and 12 or more from its neighbours
    in clock order, the melee either side of the main tank). North and south is the strat's own rule: MT 50, M1 62, M2
    74, H2 90, R2 130, OT 230, R1 243, H1 270. On the other three axes each seat keeps its clock bearing unless it lies
    within 50 degrees of an end, where it moves round to 50 away from that end (from an end itself, clockwise); of two
    then within 12 degrees, the one whose clock bearing lies further that way moves on 12 more; and the melee stand 12
    degrees either side of the main tank, M2 counter-clockwise and M1 clockwise, the three moved together until all are
    50 off: north-east and south-west MT 343, M1 355, M2 331, H2 95, R2 135, OT 175, R1 275, H1 287; east and west MT 0,
    M1 12, M2 348, H2 140, R2 152, OT 180, R1 220, H1 320; south-east and north-west MT 17, M1 29, M2 5, H2 85, R2 185,
    OT 197, R1 225, H1 265. Jitter 0.3, the north-south M2 by way of (1, 1), never cutting it, with bots alone or beside
    a human main tank, M1 or M2, whose clock spots M2's straight line passes 0.85 and 0.58 y from; beside a human in any
    other seat it goes straight, the main tank's and M1's bots leaving with it, since (1, 1)'s last leg runs over H2's
    clock spot and within 2.3 and 2.8 y of R2's and H1's, and the straight line keeps 3.4 y and more off each. A bot's
    spot within 4.5 y of a lane's centre line moves round the wall 12 degrees at a time, pushing on with it every bot
    within 12 degrees ahead, until every bot's spot is clear, so that no spot passes another; the human's spot, its
    seat's own, never moves, and a push that would reach it turns the move the other way: only a
    player far off its clock spot as the chakrams spawn lays a lane there. Each boss walks out after its tank and rests
    its stop short of it, Cruise Chaser before Optical Sight's bar holds him, and no move leads either back to the
    centre: Brute Justice stays about 9.5 y north of it (after north-south chakrams, which leave him north-east, he
    walks again as the main tank takes the north wall, to about 10 y north-north-east), and Cruise Chaser about 10 y
    out between south and south-west, where the off tank keeps him.
  - 31.6, once Optical Sight has read the blasters' spots: back to the clock, jitter 0.15, but the north-south M2, which
    waits at the edge until the main tank and M1 stand within a yalm of their clock spots, at the latest 34.4, and then
    sprints round the north by way of (-3.5, -7.5). Beside a human main tank or M1 still more than 9 y from its clock
    spot at 34.4 (one that left the edge 1.2 or 1.4 s or more after the chakrams' hit), whose walk in would cross that way
    within about half a second of M2, as both must leave the edge then for their blasts, M2 sprints instead to (7, 1),
    east of the clock and south of their walks, and once the two are back (at the latest 38.9) sprints round the north by
    way of (6.5, -4.5), (2.5, -7.5), (-3.5, -7.5) and (-5.6, -4.6), the last coming at its clock spot from beyond the
    main tank's.
  - From 39.0, every 0.25 s to 48.0: each bot damage dealer walks onto the support counter-clockwise of it (M1 the main
    tank, M2 H1, R1 the off tank, R2 H2; `TeaP2BjccPlan.PassPartner`), the planner's follow order, until a support
    carries its colour; one whose partner can't give or take a colour goes, of the supports no other bot goes to, to the
    one that would otherwise go without, and with none such keeps its colour, or goes without one. Supports stand. A
    pair goes to its spots once it carries one colour, the off tank alone by 43.5 and every pair by 48.0, in one batch
    per look, due by 45.7 when the off tank goes in it and otherwise by 52.7 (a batch past its due time would take the
    fastest walk, through whoever stands in it), and a pair that goes without carrying one colour, one of the two still
    holding it, may still meet (`PassesWith`): the main tank to (0, -15.9), jitter 0.15; the off tank 5.5 y due south of
    Cruise Chaser, 0.15; the water's healer exactly on D (-13.8, 0), unjittered, where a start at Missile Command has
    the water go off; the other healer 4.3 y north of it, R1 4.3 y south and R2 4.3 y south-east of it, those not
    carrying the lightning, 0.3; each melee 5.3 y from where Brute Justice will rest once the main tank stands at the
    north wall (where he stands if within his set-off of it, else his stop short of it), at his 135 and 225, or at his
    150 and 90 where M2's spot would lie within 3.5 y of the main tank's walk north, 0.3; the lightning's carrier on the
    18 y circle 5 y from the main tank's spot (a human main tank's: where it stands once 13 y or more from the centre,
    before that the north wall's), on the side whose nearest other seat is farther, within a yalm its own start's side
    (clockwise of the main tank, east at the north wall, for M1 and R2), 0.15, a ranged one by way of Brute Justice's
    rest + (9, 3.7) on the clockwise side, or (-9, 3.7) on the other. From 42.0 to 53.0, every 0.25 s, a bot carrier
    moves when the main tank stands a yalm from where its spot was taken or the side has changed, the side kept unless
    the other is 2 y roomier (the look reads everyone where it stands, and the bots' jitter, with the debug-driven seat
    a frame's step short, moves the two rooms up to about 0.9 y from the split's, so with bots alone a split within a
    yalm of a tie keeps its side), and from 49.2, when a walk round the main tank to the other side would no longer end
    before the stacks' hold, the one nearer its spot whatever the room; a ranged one still south of its side's lane
    point keeps the lane. Its spot and side are remembered as the look that sends it gives them, and only then.
  - 45.7, as Spin Crusher's bar shows: the off tank to 4 y from Cruise Chaser, 80 degrees counter-clockwise of his
    facing (his east side, the bar's cone pointing south).
  - 53.3: the water's members but its carrier 9 y from where it went off, each along its stack spot's bearing from D (the
    other healer 0, R1 180, R2 130), 0.3; 54.25, once the tornado has risen under it, its carrier along 80, sprinting,
    and a water bot still within 8.5 y of the tornado's centre on along its own bearing from it to 9 y.
  - With bots alone the planner defers no departure by more than 0.4 s (two of its 0.2 s waits), no look of the
    lightning's moves anyone and nobody steps aside.
- The Missile Command part's moves (`TeaP2BjccLpduAi.MissileCommand.cs`, on t), LPDU's split strat board's steps 8 to
  12 but where a measured rule moves a spot (below), every move through the planner under the part's own rules ("P2
  Missile Command"), a run from J Kick keeping the Chakrams part's planner (`GoesOnUnder`), and the watch looking at the
  human every 0.1 s to 22.9:
  - 0.1 the off tank and R1 to their baits at the south wall, (-4.5, 16.9) and (3.2, 17.3), the two farthest from Brute
    Justice as the missiles and the minefield are read, by 5.8 (a lightning R1's bot from the north wall, the farthest
    of its batch and planned first, through the middle); the other five to their waits by the stacks, by 7.8: H1 on
    (-5.00, -0.92), H2 on (9.80, -5.85), R2 on (7.12, -1.76), M1 on (3.52, -5.29) and M2 on (-4.09, -5.22), the melee
    in a batch ahead of the healers' and R2's, so that M1 is not planned round H2's walk from the first water, which
    passes its wait, and sent by way of the south wall. The main tank stays on (0, -15.9). Jitter 0.15.
  - 6.2 each baiter a missile was cast under, read off the missiles' spots, to 6.5 y north of it, exact.
  - 8.2 each stack round its marked player, by 11.6 (`TeaP2BjccPlan.TrioOf`: H1, M2 and M1 left, H2, R2 and R1 right,
    M1 and R1 trading when both markers fall on one stack's damage dealers; the marked on the centre, the healer on its
    spot, the flexer on the inner spot when unmarked, and the healer's partner on the partner's spot when the flexer is
    marked, else on the centre as the marked one), jitter 0.15; the ice tank to its drop 8.8 y from the tornado's live
    centre, the main tank on its 22 and the off tank on its 173, exact; the off tank without the ice 6.5 y west of its
    own mine, 1.5 y out of its minefield circle as it is decided and of its mine's 5 y as it lies. The stacks' centres
    are (-3.3, -4.0) and (6.9, -3.8), the healers' and the partners' spots 3.2 y round and the flexers' 2.89 y (left)
    and 2.8 y (right): the healer's on 218 and 42, the flexer's on 86 and 237, the partner's on 150 and 110.
  - From 8.45 to 12.45, every 0.25 s, beside a human marked player: while it stands within 2.5 y of its stack's centre,
    its stack's bots take their spots round where it stands, each moved straight away from where the other stack's
    marked player will stand to 5.4 y from it when nearer (its circle and 0.4 y: the left flexer's inner spot is 7.3 y
    from the right centre, so a human 2 y toward the other stack would otherwise take it into both), sent again when it
    moves over half a yalm; a bot whose own spot lies within 5.5 y of a human marked player of the other stack, once
    that player has taken its spot (moved since the markers and stood still 0.5 s), steps to 5.5 y from it on the line
    through its own spot, unless that is within 2 y of a seat it must not meet, steps out again from its own spot, not
    from where it stepped to, once that player has moved over half a yalm, and goes back to its own spot once that
    player stands 6 y from it. The looks run on 0.75 s into the stacks' hold, which stops step-asides only, so that a
    human R1 half a second late from its mine, still from about 11.3, is read in time.
  - From 13.3, every 0.25 s (the mines and the passes until 19.55): the iced main tank back to (-0.21, -14.87), a yalm
    south of where it held Brute Justice, jitter 0.15; R1 to wait on (11.0, 4.5), 10 y from its mine, while a mine
    lives, and with the main tank's ice M1 on (3.9, -10.3) until the main tank has settled, in one batch with that
    look's passes. The main tank has settled once it has stood still 0.5 s (0.1 y over a look) outside the small ice's
    6 y after the Ice Missile, or from 16.0 at the latest; without the ice, from 13.3.
  - The off tank's bot through the mines, the nearer first as the looks begin, its own first with its ice: for each live
    mine to its hold point 5.5 y from the mine's centre on its line, and in to a yalm inside its 5 y once a look finds
    nobody else within 8.5 y of the mine; regardless once its walk still ahead over the live mines, at 6.5 y/s, would end
    after its deadline less a look, 17.5 while R1 and it do not yet carry one colour and 19.5 once they do; with its own
    ice straight from its drop into its own mine as the Ice Missile lands, setting it off about 13.8, before the small
    ice settles over its hold point; then to (8.0, 11.1), jitter 0.15. With bots alone its own goes off at 13.6 (13.75 to
    13.85 from its drop) and R1's at 14.85 (15.1).
  - The second pass is the Chakrams part's pass rule again, on the live table: a bot damage dealer goes to a spot half
    the touch from its support on its own side, `PassesWith` it, sent again when the support has moved over half a yalm,
    and within 3 y follows it: onto its pair's support, or, where that one can't give or take a colour, of the supports
    no other bot goes to, onto the one that would otherwise go without, the nearest first, and with none such it keeps
    its colour, or goes without one. Supports stand. R1 goes only once both mines have gone off, M1 only once the main
    tank has settled, and a bot heading for the off tank waits while a mine lives. With bots alone M2 and R2 copy at
    about 13.55 to 13.7, M1 at 14.9 to 15.4 (the off tank's ice) or 16.6 to 17.0 (the main tank's), and R1 at 16.1 to
    16.55.
  - Each pair that carries one colour from a copy of this part goes to its spots for the second water and lightning,
    the tanks staying: the first water's healer 4.3 y east of the main tank where it stands, or west where that lies
    within 9 y of B or past r 18 (kept within r 18), taken from the main tank's spot at the wall ((-0.21, -14.87) with
    its ice, (0, -15.9) without) until an iced main tank has settled and sent again when the spot moves over a yalm,
    jitter 0.15; the second water's carrier on B (12.8, -8.6), the other healer on its west slot B + (-2.9, 3.3), R1 on
    its east slot B + (1.6, 3.9) and R2 on whichever of the two its carrier leaves, so that nobody crosses, or, with
    another seat carrying it (a human melee or off tank that stood in the first water), both slots taken, on the right
    stack's partner spot by H2's, 2.6 y from the west slot; M1 on (-0.56, -3.95) and M2 on (-2.11, -2.04), each moved
    straight away from where the ice landed to 10.85 y when nearer, the bots' 10.55 y round the grown ice and the 0.3 y
    jitter (with the main tank's ice M1 by 0.05 y to (-0.51, -3.93) and M2 by 0.47 y to (-1.74, -1.77); with the off
    tank's both stand as drawn), M2 then straight away from a live mine within 9 y of it to 9 y and back once that mine
    has gone off; jitter 0.3. A bot goes only once no seat it must not meet still waits within 2 y of its spot; every
    pair goes by 19.75 at the latest, R1 not while a mine lives, and from 16.5 whoever of the six stands where the ice
    will grow, a bot on its way to its pass aside. A human of the water's group that has stood still a second within 2 y
    of a bot's slot takes it, the bot sent the human's own (`TheSpotsGoToWhoeverStandsOnThem`, which later parts' sets
    of spots use too), but not while it stands within 2 y of where it shared its colour on its pass: the west slot is
    1.2 y from the right stack's healer spot, where R2 passes.
  - Two who must not meet are the Nisi's rule's and two holders of one colour whose seconds left differ by more than a
    second, so that a pair keeps apart once it has passed. The hazards, each a circle read as each walk is planned: the
    tornado at its obstacle's 7.8 y and 0.35 more from the part's start, and again from its first check less 0.3 s while
    unfrozen, so that a bot the Chakrams part left inside its reach is walked out first; each missile and minefield
    circle, 5.2 y, from its cast to its decision and again, sparing nobody, for its last 0.5 s, so that its baiter is out
    by then; each sludge, 5.55 y, from 10.06 to 21.76; each mine at 5.2 y from the minefield's cast and its blast at
    8.5 y from 11.17, until it goes off, sparing the off tank; the Ice Missile, 6.3 y round the ice tank's drop or
    where a human ice tank stands, and each Enumeration, 5.4 y round its marked bot's stack centre or where a human
    marked player stands, from 12.7 to 13.25, sparing that stack's three; the small ice, 6.55 y, from 14.0 sparing the
    ice tank and from 16.0 sparing only the off tank while a mine lives; the grown ice, 10.55 y, from 18.0, handed to
    the planner from 16.5 and sparing the off tank while a mine lives. The holds: the off tank and R1 at the missiles'
    and the minefield's picks, every seat but the tank without the ice at Enumeration, and every seat at 22.9, so that a
    bot that stepped aside is back on its spot for the Verdict part; the planner stands down at 22.9 when Verdict isn't
    played.
  - The human: from the markers on its orders carry `PassesWith` its pass partner until the two carry one colour, and at
    each cue the planner is told its spot and the next (the bait and, a baiter, its step north; its stack spot, wait or
    drop; its wait or partner after Enumeration; its spot for the second water and lightning). The Chakrams part hands it
    its first spot of this part after its last there, so that a lightning R1 leaving the north wall as its lightning goes
    off is guessed heading for its bait.
  - With bots alone nobody steps aside and no spot moves for a mine or a human; the latest deferred departure is R2's
    1.6 s as the pairs leave for the second water and lightning, waiting for H1, the second water's carrier, to cross
    to B.
- The Verdict part's moves (`TeaP2BjccLpduAi.Verdict.cs`, on its own clock t = K - 76.4), LPDU's split strat board's
  steps 12 to 18, every move through the planner under the part's own rules ("P2 Verdict"), a run from an earlier part
  keeping its planner (`GoesOnUnder`):
  - A later start here (its `Run`) stands Brute Justice 7.9 y short of the main tank's ice drop (by the axis, as Missile
    Command's bots leave him) or on his rest with the off tank's ice, Cruise Chaser on (0.5, 10.5), the gaol on D and
    the grown ice on the drop to fade 0.9 s in, group A's own colours back with the seconds the second pass leaves them
    (26.75 for the healers' pairs, the main tank's 29.95 or 28.2 and the off tank's 29.3 or 29.55 by the ice tank), the
    second water on its carrier and the lightning on the main tank (4.47 s) and each Resistance Down on its last carrier
    (6.425 s), as the fight's constants leave them, and every seat on the second stacks' spots as Missile Command leaves
    them: the main tank on its spot at the wall by the ice, the first water's healer beside it and the melee off where
    the ice landed.
  - 0.1 (0.95 with the off tank's ice, once its puddle has faded) the off tank drags Cruise Chaser 7.5 y past the
    board's (-8.39, 7.26), so that he rests there, and once he rests turns him from 5.8 y on his 54; 4.6 the melee 5.11
    and 8.30 y from Brute Justice on 240.3 and 233.0, in a batch of their own, then the healers to the line (H2 (-0.49,
    -1.90), H1 (-0.56, 1.62)) and R1 and R2 to their waits (4.09, 5.92) and (5.85, 2.40); 5.55 the second water's
    carrier, once its tornado has risen under it, first out of that tornado toward its spot and only then on, since the
    bots' steering pushes a bot inside an obstacle off the planned line; 5.6 the main tank baits Flarethrower 3 y from
    Brute Justice's centre toward the tornado, or, where he stands within 12 y of it, first drags him to 12 y from it
    past its own 0.15 y jitter, so that its bait keeps 9 y from the tornado (the farther of the tornado + 20.05 y and
    him + 9.2 y, inside r 18.5), and baits once he rests, the melee re-sent off where he will rest; 9.5 the off tank on
    the shield's line, 0.6 y in front of its centre (4.85 y ahead of Cruise Chaser along his Limit Cut facing and 0.3 y
    to its right), as the board has it, exact, since the shield counts nobody within 0.5 y of its centre; 9.5 to 12.6,
    beside a human main tank baiting farther out, the melee 1.5 y past it, M2 3.19 y beyond M1; 13.8 the main tank onto
    the line (-0.56, -5.57).
  - From 19.9, once the shield is down, every 0.25 s to 26.0, each damage dealer takes its Final Judgment's colour in
    the line from the support that holds it, or gives its own to the support judged it, by the lane 2.5 y off the
    support at its z, west for a melee and east for a ranged, then onto it; each pair splits to its third stack as it
    shares the colour: the lightning's healer (-11.77, 6.69) and the off tank (-11.77, 11.06), the third water's carrier
    (11.70, -9.16) with M1 (7.33, -13.18), M2 (6.06, -7.89) and the trio's third (12.89, -4.58), the second water's
    carrier alone on marker 4 (7.26, 7.12), the main tank on (-3.10, -11.84); 26.1 whoever is left. A melee that carries
    the second water (a human that took it out of the first) stays on marker 4, its spot in the third water going to the
    trio's other seat; a seat whose pair has shared its colour is not sent to take its judgment again, given a spot or
    not; and a bot whose third-stack spot lies within a tornado's reach that was left standing (one the cone missed,
    which floods the arena before the third stacks) holds where it stands.
  - 34.35 the line-up: each carrier onto its colour's place (blue -9.5, purple -6.4, orange -3.5, green -0.6, on z 0),
    the third water's carrier once its tornado has risen, out of it first; the water's partners 7.5 y north of their
    places; the main tank 0.97 y east and 1.83 y south of its colour's place, so that Brute Justice rests beside the
    line-up, then onto its place or its carrier; the off tank along the west wall (r 18.8 from 215 through 275 to
    (-17.19, -6.91)), so that Cruise Chaser rests inside the gaol's radius, the lane's last point and the park moved by
    the gaol's offset from D (kept within r 18.8 and r 19), since the gaol stands where the first water's carrier stood
    as tornado 1 rose. From 35.6 to 54.0 each partner joins its carrier once that stands still on its place (a human
    carrier still 0.5 s within 2.5 y of it, where it stands), by the lane 2.5 y north or south of it (from the south the
    main tank, the lightning's healer and the second water's carrier), onto half a yalm short. 46.75, as Propeller
    Wind's bar shows, the off tank leaves him: a carrier sprints onto its place by (x, -2.5), its partner coming in at
    once by its lane to half a yalm short of that place, and a partner sprints to (x, -2.5) for its join. 57.05 the
    planner stands down.
  - The hazards: each tornado from its rise and again from its first check less 0.3 s, and from the go-off where the
    next one will rise under the water's last carrier, sparing that carrier, so that nobody stands inside its obstacle
    as it rises; the grown ice until it fades. The holds: the second stacks' five at 4.53, the off tank at Limit Cut's
    facing, the main tank and the melee at Flarethrower's pick, everyone at the shield's count, all but the main tank at
    the third stacks, and everyone from 1.5 s before Propeller Wind's decision to Gavel's clearing. A human that stands
    on a bot's spot of its set (the line's places, the waits, the melee's spots beside Brute Justice, the third water's
    and the third lightning's) hands that bot its own (`TheSpotsGoToWhoeverStandsOnThem`, the Missile Command part's).
    The conga lines stand planted for the human, as in the fight (`ContactTraffic.Plant`): from 15.0 to 29.6 a support
    bot not yet sent to its third stack, and from 38.4 to 57.05 a bot whose spot lies within 1 y of its colour's place
    on the line-up, never steps aside once at rest there, so a human that walks into the line touches whoever stands
    in it. A bot walking onto a planted seat it passes with, the human standing within 3.5 y of that seat, owes the
    human only the touch and half a yalm, so a human beside the line can't hold a pass off for good.
    No spot of those sets lies within 2 y of a support's spot where a colour is shared, in this part or in Missile
    Command's second pass (2.8 y at the nearest: M2's beside Brute Justice and the left stack's healer spot), so the
    Missile Command part's guard for a human standing where it passed is not needed here. A human's third-pass partner
    is handed to the planner as the Final Judgments show (7.25, since a human may pass before the shield breaks; the
    melee's spots sent again at 9.5 keep it), and a human partner's carrier once that stands still on its place, so the
    watch never steps that seat aside from the human; a bot partner's join names its human carrier itself. Not sooner: a
    pair that met on the way would split again, and a carrier whose own copy runs out before Gavel takes its colour back
    only from a partner still beside it. The human is expected where the strat sends a bot of its role: a damage dealer
    onto its support by the point 2.5 y off it and then on its third stack, a support next on its third stack, in case
    it leaves before its partner has come; on the line-up a carrier by its lane 4 y off the line, a partner from the third water 7.5 y north of its
    place, and every partner by its join's lane, half a yalm short of its carrier's place. A pair whose third pass is
    still to come at 26.1 (the colour still there to pass between them) is left on its way and sent to its third stacks
    once it has passed, looked for every 0.25 s to 29.6, when the last colour that could pass has run out. A partner's
    join waits until its own colour, if it holds another, would run out before it walks in at a bot's 6.5 y/s, and the
    partner waiting on the off tank's place goes to a human off tank that stands still off its place, within 2.5 y of
    it, without its colour. A carrier leaving the tornado that rose under it exits on the tornado's ring at the nearest
    bearing, 15 degrees at a time, whose point no seat it must not meet stands within 2 y of.
- The Super Jump part's moves:
  - A later start at Super Jump only: both bosses stood where the line-up leaves them, Brute Justice on (-4.4, -3.9)
    turned to the main tank's spot and Cruise Chaser on (-8.1, 0) turned to the off tank's, and at 0 s every seat, the
    player's included, teleported onto the line-up.
  - 0.5: both tanks to their stack at the west wall, the main tank on (-16.8, -4.5) and the off tank 0.63 y outward of
    it; H1, H2, M1, M2 and R2 south of the bosses, 9.7 y and more from the main tank; R1 alone to the east wall, (18,
    0). Brute Justice comes to rest 7.9 y east of the main tank, and R1 is the farthest from him by 15 y and more.
  - From 9.25 to 12.5, every 0.25 s, the off tank looks for a main tank more than 0.5 y from where the stack was last
    taken and sprints to 0.65 y inside it, toward the middle, so never between it and the rim.
  - 16.5, as Super Jump's bar shows: the five walk west, past the ray's reach from the east wall.
  - From 20.4 to 21.4, every 0.25 s, the landing is looked for, since a long frame can bring it after a single look:
    once he has landed on R1, R1 steps 6.6 y from him, 75 degrees clockwise of the ray's line (to the living player
    farthest from him then, or his facing with nobody else alive), or counter-clockwise when that spot lies past r 19,
    or toward the middle when both do. An
    off tank a look moved walks back to its spot at the west wall once he has landed, unless he landed within 26.5 y of
    that spot, which the ray from there could reach.
  - With bots alone none of the off tank's looks fires, R1 steps on the first look for the landing, and no other look
    moves anyone or draws jitter.
- The planner, `ContactTraffic` (`Core/Game/Ai/`), is handed `ContactRules`: whom a touch would hand something on
  between (two of different Nisi colours, and everyone from the exits at 53.3), the clearances, 2 y between bots and 3 y
  from a guess of the human, the touch, 1 y, the arena, and the hazards, read as each walk is planned (each lane 3.5 y
  either side of its centre line and each blast 10.5 y round, from 0.5 s before it is decided until then, Spin Crusher's
  cone likewise, and each tornado from its rise at the bots' 7.8 y and 0.35 more, as the navigator steers; a hazard spares
  the seats it names, `Spares`, a set). A look's
  orders go as one batch, planned farthest first, each against the routes planned before it and the human's likely
  walks, sampled every 0.05 s to the last arrival among them: the straight walk when it keeps the clearance from
  everyone it must not meet and stays out of every live hazard, else the earliest clear wait (up to 4 s), lane or corner
  (rings of 3 to 16.5 y, every 15 degrees), walking or sprinting, and with none the least short of those that keep out
  of the touch of every bot it must not meet, else the least short, with a warning (a sum of shortfalls would weigh a
  touch, which hands on or kills, like a shortfall from a clearance); a route a
  later seat of the batch could not plan clear of is planned once more against the batch as planned, and a seat still
  short has the bots on their way that it falls short of plan their walks once more round it, where each finds a clear
  one, and is planned once more itself (their walks were planned before its spot was known). Two spots closer
  than the clearance owe each other only their gap (a human's spot is where any of its guesses ends: where it is sent,
  or where it stands if it stays), a pair already closer only not closing in (under rules that keep apart once apart,
  the Verdict part's, only until the two have drawn the clearance apart: what they carry may change on the way, as a
  third-pass giver whose copy runs out takes its colour back from its partner), and a seat in a live hazard only going no
  deeper; a human is owed at least the touch and half a yalm whatever the gap, so no route ends in its touch, and its
  stay is owed apart from its walks, so that where no route clears the stay, one clear of the walks counts for less. A
  deferred departure carries its seat's order version, so a newer order cancels it. A pass's two (`Follows`,
  `PassesWith`) may meet, and each keeps clear of whoever the other must not meet. The follower, re-aimed every frame
  half the touch short of its partner, walks on while its next step comes within the clearance of no seat it must not
  meet and its walk keeps the room it owes every bot's plan; else it waits where it stands while that keeps the room it
  owes them (a bot planned while it waited was planned round it waiting there, so it never sets off into that bot's walk,
  nor stops in one planned round its own walk); else it takes whichever of the two risks the touch least, warning when
  that falls short of the room. A follower whose seat dies stops where it is, planned standing there, and the bots on
  their way that this falls short of plan theirs once more round it, as they do for a step back. The human is guessed,
  never ordered: walking straight to the strat's next spot for it
  from now to a second late, or sprinting, keeping its heading a while once off its guess (and one walking before the
  strat has given it any spot keeps its heading a while, and may stop anywhere along it), and once it has stood a second
  staying where it stands too, a guess of its own rather than a point anywhere along its way, owed the touch and a
  yalm then; one that leaves a spot it reached heads for the next the strat expects of
  it (`ExpectTheHumanToVisit`, to which a later part's strat adds its own first spots, `ThenExpectTheHumanToVisit`, for a
  human that sets off before that part begins). A bot whose route comes within 2 y of a guess goes round, by a way that
  arrives by the next decision that holds it (each way round may come a little later than the walk it replaces, so a
  human that steps into its guess again and again would otherwise push the bot past that decision), or steps aside,
  2.6 y and more from it, owing the human on its way there only the touch and half a yalm (the touch and a yalm once it
  has stood a second) and kept out of only the hazards live before the human has passed, and back once it can (one the
  planner has not sent anywhere yet back to the spot it stood on,
  an order due there at once), or, finding no clear way back, anyway, early enough to sprint the rest of
  its way before a decision that holds it or a hazard goes live where it stands, and short of the human standing on its
  spot by the touch and a yalm, the bots
  on their way that this way back falls short of planning theirs once more round it, as a batch's do; with no
  decision ahead to hold it, it stops trying once its order is overdue (past its due time and the 1.5 s a route may
  arrive late) and stays where it stepped, so no step back keeps a run going; with neither a clear way on nor a clear
  spot aside, a walking bot keeps its walk, takes the best way on or, unless a decision holds it, stops where it is as
  a step aside: first whichever keeps out of the touch and half a yalm of every bot, then of the guess of the human (a
  human sees a walk coming and may wait for it, a bot keeps to its plan), then the least short. A human whose guessed
  walks have all ended is in a bot's way only while it stands, but from the first moment it does, and one that stops
  within 3 y of its spot has taken its own there, where the watch looks at once for whoever is in its way; no step aside
  starts from 1.5 s before a decision that reads where it stands (`Hold`: the lanes, the blasts, the stacks, the cone
  for the off tank, the tornado's rise for the water's carrier). The debug-driven player's seat is planned as a bot.
  `StandDown` drops every pending move and ends the watch; the Chakrams part's strat stands it down as the part ends
  when Missile Command isn't played, the Missile Command part's as it ends when Verdict isn't, and the Verdict part's
  just after Gavel's clearing, whatever follows. A run that plays several parts keeps one planner: as Missile Command
  begins, the Chakrams part's goes on under that part's rules, and as Verdict begins under Verdict's
  (`GoesOnUnder`), every walk, departure, follow, guess of the human and hold carrying over, so that a bot still on its
  way is planned round as it walks and a human that leaves its last spot of the Chakrams part early is guessed heading
  for its first of Missile Command (`ThenExpectTheHumanToVisit`). `TheHumanHasStoodStillFor` tells a strat whether the
  watch has seen the human stand still for so long, and `TheHumanPassesWith` names the seat the human passes something
  with before the strat sends it there, so the watch never steps that seat aside from the human.
- `TeaP2BjccPlan` holds what the split strat asks of each seat where the fight leaves a choice, which the strat and the
  scripted humans read: each seat's bearing on the clock and at the edge for the chakrams (`ClockBearing`,
  `WallBearing`), each damage dealer's partner for the first and second passes (`PassPartner`), each seat's
  Enumeration stack (`TrioOf`), whom each passes with in the third pass (`ThirdPassPartner`, `WhomItWalksOnto`) and
  each seat's part in the Gavel line-up (`LineUpRole`).
- The Chakrams part's clock, wall, split and water spots are the board's, the north-south wall order the strat's own
  rule, and no measured rule moved one (the measured touch only widens their room). No source fixes these, UNVERIFIED
  picks: the tanks' crossing spots, the stops of the walk rule; the wall bearings on the other three axes (one reading
  of the north-south rule: in clock order, 50 degrees off the axis, 12 between neighbours) and the 4.5 y and 12 degrees
  a spot a lane was laid over moves by; the north-south M2's two routes and its wait for the main tank and M1; the split
  by pairs, the off tank by 43.5 and everyone by 48.0, where the board draws one picture; the melee's 150 and 90 and
  their 3.5 y; the lightning's side rule, its yalm of a tie, a look's 2 y and the ranged's lane; R2's water spot
  south-east of D; the off tank's step, 4 y and 80 degrees, to his east side where the board draws it; the exits'
  bearings and 9 y, and the water's carrier exactly on D and holding its spot through the tornado's rise, which keeps
  the tornado on D; the jitters; every move's time; and the planner's clearances (2 and 3 y), waits, corners, sprint and
  corner penalties, hazard margins (0.5 y and 0.5 s ahead) and the watch's 2.6 y.
- Missile Command's baits, the step north, the off tank's wait west of its mine, the five's waits by the stacks, the
  stacks' centres, their spots' radii and their healers' and flexers' bearings, the main tank's spot at the wall after
  its ice, the off tank's spot for the second pass, B and the melee's ends are the board's steps 8 to 12, read at
  2.819 y a square, and the main tank's ice on the board's bearing from the tornado. The board draws M1 and M2 on Brute
  Justice's flanks as he stands in its picture; the bots wait where it draws them, (3.52, -5.29) and (-4.09, -5.22),
  wherever the axis left him. One rule moves a spot of the board's, as the user asked: the grown ice's 10 y (UNVERIFIED
  for a player: nobody was seen in it), which the bots keep 10.55 y from. The melee's ends as drawn lie 10.80 y and
  10.39 y from where the main tank's ice lands, M2's inside that 10.55 y: each is moved straight away from where the
  ice landed to 10.85 y, so that its 0.3 y jitter keeps it outside, M1 by 0.05 y and M2 by 0.47 y, to (-1.74, -1.77),
  0.3 y past the least move that clears the 10.55 y itself, about (-1.98, -1.94). With the off tank's ice both stand as
  drawn. A start at Verdict puts both melee on these ends. These depart from the board with no measured rule behind
  them, the user's to keep or take back: the first water's healer 4.3 y due east of the main tank, where the board draws
  it 4.29 y on 76 from the main tank's spot after its ice (put back, the human suite lost everyone where the side rule
  turned the healer's bot west across a human main tank near the wall); and the water's slots by side, where the board
  draws the other healer east of B and R1 west of it, crossing on their way. No source fixes these, so they are
  UNVERIFIED picks: the ice drops' 8.8 y from the tornado's centre, between its reach and the small puddle's freeze, and
  the off tank's bearing, 173; the partners' spots; R1's wait and M1's wait for an iced main tank; the first water's
  healer's side rule (9 y from B, r 18); M2's 9 y from a live mine; the 5.4 y a stack's bots keep from the other stack's
  marked player as they follow a human; the 2 y from where a human passed within which it takes no bot's slot; the
  off tank's hold points 5.5 y out, its yalm in, its look's 8.5 y and its 17.5 and 19.5; the settled main tank's 0.5 s,
  0.1 y and 16.0; the 2.5 y a human marked player is followed within, and the step out of a circle's 5.5 y, 2 y, 0.5 s
  and 6 y; the 2 y from a seat still waiting by a stack spot; the fallbacks at 19.75 and 16.5; the hazards' margins
  (0.2 y round the circles and a mine, 0.5 round its blast, 0.3 round the Ice Missile, 0.4 round an Enumeration, 0.55
  round the puddles, 0.5 s before a decision and 0.3 s before a tornado's first check); the jitters; and every move's
  time.
- The Verdict part's spots are the board's steps 12 to 18, read at 2.819 y a square, every one within 0.05 y of the
  board but where said here: where the off tank's drag rests Cruise Chaser, (-8.39, 7.26), and its spot on the shield's
  line, 0.6 y in front of the shield's centre, exact since the shield counts nobody within half a yalm of its centre;
  the melee 5.11 and 8.30 y from Brute Justice on 240.3 and 233.0; the line's places, the ranged waits, the third
  stacks' spots and marker 4; the line-up's places, 2.9 to 3.1 y apart on z 0; the main tank's spot beside its place
  (its step 17, which brings Brute Justice beside the line-up); and the park, (-17.19, -6.91). These depart from the
  board, the user's to keep or take back: the main tank's bait 3 y from Brute Justice's centre toward the tornado, where
  step 14 draws it 4.52 y on 85.5 (the closest is the one Flarethrower picks); the line-up's partners half a yalm north
  or south of their carriers' places, where the board draws each pair 1.0 to 1.3 y apart (the measured 1.0 y touch
  passes the colour); the side each partner joins from, its own side of the line as it waits (plan D 8.4 item 6's
  default: from the south the main tank, the lightning's healer and the second water's carrier), where the board's roll
  draws the main tank north of R2 and H1, the third water's carrier, south of R1; and step 13's nudges of the melee
  (0.36 and 0.81 y), which no move plays: the melee hold Missile Command's ends until 4.6. The off tank's run along the
  west wall and the main tank's drag of Brute Justice off tornado 2 are the measured walk rule's and the tornado's
  reach's, which the board does not draw. No source fixes these, so they are UNVERIFIED picks: the drag's 12 y from the
  tornado past the main tank's 0.15 y jitter, the 1.3 y it takes him past where he stood and its r 18.5; the off tank's
  7.5 y past the rest, its turn from 5.8 y on 54 and its looks from 1.6 to 6; the melee 1.5 y past a human main tank
  baiting farther out; the passes' and the joins' 2.5 y lanes, the carriers' 4 y and the water's partners' 7.5 y north;
  the third pass's 3 y follow and its looks every 0.25 s from 19.9 to 26.0, a late one's to 29.6; the joins from 35.6 to
  54.0 and at once from 50.9; the park's r 18.8 by 215 to 275, and the park moved with the gaol off D within r 19; the
  carriers' tornado exits, 0.65 y past the edge and turned 15 degrees at a time; a human carrier joined once still 0.5 s
  within 2.5 y of its place; the tornado hazards' 0.2 y and 0.35 y; the holds' 1.4 s reach back; the jitters; and every
  move's time.
- The stack, the five's spots and R1's bait are the split strat's board, and R1's side spot is the board's, put as a
  rule. A start here opens where a run of the Verdict part on the board's own roll leaves everyone (the Nisi on the
  supports; MT and R2 blue, H1 and R1 purple, H2 and M2 orange, the off tank and M1 green): each damage dealer on its
  colour's place, its support half a yalm north (H1, the off tank) or south (the main tank, H2) of it, Cruise Chaser
  7.5 y west of the off tank, and Brute Justice where the main tank's walk beside the line-up leaves him on most runs
  (the traffic it waits for on its way can leave him up to about 2.6 y off that). No source fixes what follows, all
  UNVERIFIED picks: the off tank's looks, their 0.5 y and its 0.65 y toward the middle, where the board has it outward
  of the main tank, and its way back with its 26.5 y; R1's counter-clockwise step and its step toward the middle; the
  0.15 y jitter, against the default 0.3, of the tanks' stack, R1's bait and step and the off tank's follow and way
  back; every move's time.
- The handovers. `TeaP2BjccHandoverTests` plays a later start at Missile Command, one at Verdict and one at Super Jump
  with bots alone, each on to the fall, on ten seeds and through pauses as the sweep makes them on five, each with a
  short pause in its own part's holds and looks. It also reads a run from J Kick at 55.4, bots alone on eight rolls,
  against a start at Missile Command on the same seed and roll read at 0.05 (`TeaP2BjccSnapshot`): the fight's state
  exactly, held on the part's clock (the Nisi's holders, each copy's seconds within 0.35 s, both carriers and Resistance
  Downs and their seconds, the tornado within 0.5 y and its first check at the part's 2.39, the targets 0.55 s into the
  part), both bosses within 0.6 y and 10 degrees, and every seat within 0.6 y, 0.9 y for one whose spot hangs off a
  boss; the run from J Kick is also held to the fight's constants and to the strat's table of where everyone stands. It
  reads a run from Missile Command at 22.85, bots alone on twelve rolls (every pair of Enumeration markers with each ice
  tank, the axis by turns) with Verdict pinned on, against what a start at Verdict will have to put in place: the gaol
  on the tornado's centre from 15.5 and the tornado gone from 16.5, the ice landed on the ice tank's drop with the grown
  puddle alone standing and leaving at 23.8, group A each carrying its own first colour back with the seconds the second
  pass leaves it (within 0.6 s), group B none, both carriers and Resistance Downs and their seconds, the targets, Brute
  Justice within 0.6 y of where the main tank's ice leaves him or of his rest, Cruise Chaser of (0.5, 10.5), each turned
  to its tank, and every seat within 0.6 y of its spot for the second water and lightning. And it pins five seeds' runs
  from J Kick as the Chakrams part was built (the fork's rolls, the run's and the jitter stream's next draws and five
  seats' spots at 55.4) and five seeds' starts at Missile Command as that part was built (its fork's two rolls, the same
  draws and five seats' spots at 22.85, before the Verdict part's first move), rows a change meant to alter the part has
  to retake. `TeaP2BjccVerdictHandoverTests` holds the Verdict part's two handovers on twelve rolls (both groups, both
  ice tanks, each second water's carrier, the axis by turns), each read 0.05 s from its boundary: a run from Missile
  Command against a start at Verdict (both bosses within 0.6 y and 10 degrees, the gaol and the grown ice within 0.5 y
  and its fading within 0.1 s, the Nisi's holders exact and their seconds within 0.6 s, both carriers and Resistance
  Downs exact and their seconds within 0.1 s, every seat within 0.6 y), and a run from Verdict at the Gavel line-up
  (nothing carried, no gaol or tornado, the planner idle since its stand-down, both bosses at rest, free and on their
  tanks, every seat within 0.6 y of its place), played on through Super Jump with nobody dead; then the board's roll
  against a start at Super Jump on eight seeds (every seat within 0.6 y, Cruise Chaser within 1.0 y, Brute Justice
  within 0.6 y on half the runs and 2.7 y on all, as the main tank's walk beside the line-up leaves him); a human, the
  bots' until 57.5, that leaves the line-up then for its spot for the punch, every bot on its own by the part's 5.0, and
  under godmode one that never joins its carrier (Gavel's wipe only reported, nothing cleared) and leaves the same way,
  the planner moving nobody after its stand-down; the whole fight from J Kick on ten seeds; and five seeds' runs from
  Verdict (the part's rolls, both streams' next draws and five seats at the line-up) and from Super Jump (both streams,
  where he landed and five seats just before the fall), pinned as the parts were built.
- Change the Chakrams part's bot movement, or the planner, only with `TeaP2BjccChakramsLpduAiTests`,
  `TeaP2BjccChakramsLpduMarginTests`, `TeaP2BjccChakramsLpduHumanTests` and `ContactTrafficTests` green.
  - `TeaP2BjccChakramsLpduAiTests` reads every seat's spot on every roll (the four axes, the Nisi on either group, the
    water on either healer, the lightning on any damage dealer: 64, the chakrams aimed at two seats the roll picks) at
    each cue, against the stage's spots and the strat's rules written out: the clock at 22.0 with both bosses on the
    centre, the edge at 30.5, the clock at 37.5, each pair's colour by 39.5 and the four copies of the pairs, the split at
    50.0, the exits at 55.4 round the tornado on where the water went off; no step aside, no look of the lightning's
    moving anyone and no sign. A wall spot a lane was laid over (R2's bot 12 y out on its bearing, the chakram aimed at
    it) moves 4.5 y off the lane; with every seat in turn a human 2 to 6 y out on its way to the edge as the chakrams
    spawn, either chakram aimed at it, every bot's spot is clear of both lanes and 12 degrees from every other, the
    human's own among them; a human main tank 5 y east along the north wall or on A has the lightning's bot beside it,
    9 y from every third seat, and one that steps 3 y along the wall toward the lightning's side at 50.0 has the bot
    keep its side, past 49.2; with a support's bot dead before the pass, its damage dealer keeps its colour and no bot
    takes another pair's partner; and with the Nisi on the supports and M1's and the off tank's bots dead before the
    pass, R1, its partner gone, takes the colour of the main tank, whose own damage dealer is gone too, and the two other
    pairs their own.
  - The margin suite plays every roll with the player's seat by turns, driven as a bot, against floors from the spots
    with every bot anywhere in its jitter and each boss anywhere its tank's jitter rests it, less a frame's walk
    (`MarginSeeds` asks for more runs): two who must not meet 1.5 y apart (the touch and half a yalm, below the
    planner's 2 y), pass partners aside while they pass; any two 2.1 y apart as the first Nisi run out (the off tank on
    Cruise Chaser's side and R2 out of the water, after north-south chakrams, come nearest); everyone 2.5 y past the
    lanes' edges at the edge and 2 y as they are decided; the
    blasts laid 16.9 y out and everyone 2 y past them as they are decided; both bosses within 0.5 y of the centre at
    10.2 and 13.2, never walking as a bar of their own starts nor moving or turning in a hold; the copies between 39.0 and
    39.5; every seat within 10.5 y of Cruise Chaser 25 degrees outside Spin Crusher's edge; the water 3 or 4 in it, each
    of its members by the roll (its carrier, the other healer and each ranged without the lightning) under 5.5 y from its
    carrier and every other seat 8.05 y or more from it, in it or not (M2 on Brute Justice's flank after north-east /
    south-west chakrams, 8.16 y at the jitters' worst); the lightning's main tank under 5.5 y and its nearest third seat
    over 9; the tornado within 0.35 y of where the water went off and everyone 0.4 y past its reach at the part's end
    (that M2 again, a part before the tornado's first check); everyone 1.5 y inside the rim; no deferred departure over
    0.4 s, two of the planner's 0.2 s waits, but the north-south M2's way back; no order given to a seat still due from
    the one before, no order short, no planner warning, no tornado tether, no sign, and eight helpers at most.
  - `ContactTrafficTests` plays the planner on a bare timeline with a rule of its own: two walks that cross, a human
    standing on a straight line, a human let go first, and one a full second late that only the guess covers, the
    follow order onto a partner that walks, a follower waiting for one bot to go by that waits on for a walk planned
    round it waiting, a departure a newer order or `StandDown` cancels, a lane kept, a hazard at
    its decision, a seat in a live hazard, no clear route, a pass's seats kept from whom the other must not meet, the
    watch's step aside and back and a hold, a follow sent again after a step aside, two clock neighbours beside a human,
    a still human owed the touch and a yalm (2.5 y clear, 1.5 y short), a bot with no clear way back from a step aside
    on its spot before the hold, a bot planned round a human again each time the human steps into its guess on its
    spot by the decision that holds it, a bot whose spot a human stands on (back for a hold short of it, else staying
    aside once its order is overdue, the run ending), a bot on its way making way for a seat sent later onto its line,
    and one whose walk passes where a human stops short of its spot, taking it as its own; a bot sent beside the spot a
    still human is sent to, owing it only the two spots' gap, the human staying a point and not its whole way there; a
    bot the human met before its first order stepping back onto the spot it stood on; a seat a hazard spares walking
    through it, and two seats one hazard spares, beside a third that goes round; a strip's and a cone's depth at their
    edges; a human that leaves its last spot guessed heading for the one given after it, so that a bot sent across its
    way waits or goes round, keeping the 3 y owed it (with nothing given after it, the bot sets off straight into it);
    where no route clears a still human's stay, the one clear of its walks taken; a human walking before it has been
    sent anywhere, guessed keeping its heading, the bot standing in its way stepping aside, and back once it has passed;
    a next part's rules going on with a walk already planned, which keeps its route, and keeping apart two the new rule
    names; and the watch telling whether the human has stood still a second.
  - `TeaP2BjccChakramsLpduHumanTests` seats a human from the part's start on the scripted human the Super Jump suite
    plays (below), which sees what a player sees: J Kick, its boss on the centre, the chakrams appearing with the
    debuffs, their bars, Optical Sight's bar, their hit, Photon's hits, the colours in the party list, Spin Crusher's
    bar, the stacks going off and the tornado rising. A tank crosses the middle as J Kick lands and takes the clock
    once its boss stands on the centre, the others 4 s after J Kick; out to its spot at the edge as the bars
    show and back once the chakrams have gone off (the north-south M2 by (1, 1) out, and back round the north
    by (-3.5, -7.5) once the main tank and M1 are back, sprinting); a damage dealer walks onto its partner a
    quarter second after Photon's hits, aimed again every 0.25 s; each goes to its spot for the split once its pair
    carries one colour, a ranged lightning carrier by its lane; the off tank steps out a tenth after the bar; the water's
    members leave along their bearings a tenth after it goes off, its carrier once the tornado has risen, sprinting. It
    waits for a walking seat a touch would hand a Nisi on to or from and goes round a standing one 2.5 y off, but the
    seat it passes with; a knockback has it until the slide lets go. Each run plays the next axis by turns, its other
    rolls the seed's, each case its own seeds (4; `HumanSeeds` asks for more). Nobody may die, every pair must carry one
    colour at 53.9, the lightning must move on from its first carrier, and the Nisi must go only where the split strat
    sends them: before the first Nisi run out, four copies, each between a damage dealer and its partner after Photon's
    hits; after it only a partner's again; and at the part's end every colour on its own pair: in every seat at either
    pace and 0 to 0.5 s late, on its spots or a yalm toward each one's edge (on the clock toward its clockwise neighbour,
    coming back a support toward its other one; at the edge a yalm in and a yalm toward the nearer lane; the main tank
    toward Brute Justice, the lightning's carrier away from the main tank, a melee toward the lightning, the water's
    members away from its carrier, the off tank's step toward his facing, out of the water 0.4 y short); coming back as
    Optical Sight's bar ends; leaving for the edge as the chakrams appear; a damage dealer passing late (M1, M2 and R2 at
    47.0, R1 at 43.0), onto a partner walking off (M1 at 48.2) or where its partner stands or is walking to (49.0, from
    the side away from the lightning, walking straight back off); a support leaving for its split spot as the pass
    begins, or standing 2 y in from its clock spot; a tank staying beside its boss at the start, who then stays off the
    centre; a main tank 3 y either way along the north wall or on A; an off tank stepping out 1.5 s late, never (thrown
    3.5 y, or held by its Arm's Length), to his west side off north-south, or on another job; a melee standing by
    compass point at the edge of his target circle; the first water on each healer and the first
    lightning on each damage dealer, on every axis, at either pace, on its spots or a yalm off, 0 or 0.5 s late; a human
    main tank beside a ranged lightning carrier's bot, which goes up its own side by its lane point, never the other's;
    and the planner's watch: the north-south M2 straight through the main tank's and M1's clock spots out or back, or out
    as the chakrams appear, before any order (their bots step aside); H2 leaving for the edge 1 or 1.5 s after the bars
    on north-south chakrams (M2's bot goes straight, 2 y and more from it); the main tank or M1 coming back 2 or 2.2 s
    after the chakrams' hit (M2's bot waits on (7, 1), 2 y and more from it); a damage dealer walking onto its partner as
    Photon's bar ends on screen or as its hits land (the partner's bot holds its spot); a ranged lightning carrier
    straight to the main tank, a water member leaving toward the middle, or for 1.5 y short of the other healer's
    exit, the water's carrier leaving D as it goes off (the water's bots 8.4 y or more from the tornado at the part's
    end, through a long frame over the go-off too, the tornado rising on the run's clock), and M1 due east of Brute
    Justice after north-south or south-east / north-west chakrams, beside M2's spot (M2's bot keeps clear of it, and
    goes back for the stacks only as near as a human standing there is owed). A mistake whose cost the fight plays
    later costs nobody in the part, and nothing is said of it in chat from the mistake to the part's end, each its own
    test reading what it left: a damage dealer that never passes (its pair's colour held by its first holder alone,
    and by nobody from 54.0), passes onto the wrong support with the Nisi on the supports (R1 onto H1, the water's
    carrier, from its spot in the water: the off tank's colour held by nobody from 54.0) or passes early on the clock
    (its copy about 3 s from running out at the end); R1 that takes the lightning 10 y from the main tank (alone in
    it, it takes it back, with its Resistance Down); R1 staying on its stack spot (the tornado checks only in the next
    part). Each loss is its own test and says who dies of what; a touch a case needs is scripted for when every bot
    holds its spot for the stacks (a walk that reaches it from 51.4), so that no step aside can spare it:
    - M2 never passing onto H1, with the Nisi on the damage dealers, and walking onto the main tank, which carries M1's
      colour: the two, of a second colour, as they touch;
    - the main tank walking into M2 after its pass, with the Nisi on the supports: the two, of a second colour;
    - one going out on its own clock bearing along the axis, both chakrams aimed at it: it alone, of the lane (one that
      stays on its clock spot dies of the lane too, but lays its blast over the clock the others come back to, and whom
      it catches there is the seed's);
    - one never coming back in: it alone, of its blast (a support, with the Nisi on the damage dealers, also leaves its
      damage dealer's bot its colour, no bot taking another pair's partner);
    - H2 with the water 6 y out from the centre before Optical Sight goes out: everyone, of its blast or its Punishing;
    - the off tank sprinting back as Optical Sight's bar ends after north-south chakrams, the north one aimed at H1: it
      alone, of the lane;
    - the off tank turning Cruise Chaser toward the water after north-south chakrams: R1 alone, of Spin Crusher;
    - the other healer leaving the water before it goes off, three in it: the two left, and everyone else of nobody to
      take it;
    - the water's healer taking it 9 y east of D after south-east / north-west chakrams: it, and everyone else;
    - M1 standing with the main tank and the lightning: the three, and everyone else.
- Change the Missile Command part's bot movement only with `TeaP2BjccMissileCommandLpduAiTests`,
  `TeaP2BjccMissileCommandLpduMarginTests`, `TeaP2BjccMissileCommandLpduHumanTests` and `ContactTrafficTests` green, and
  `TeaP2BjccHandoverTests`' rows for the part retaken where a change means to move them.
  - `TeaP2BjccMissileCommandLpduAiTests` reads a start at Missile Command on every axis with every first lightning
    (every seat, both bosses, the tornado, the copies and the debuffs with their seconds) and a human lightning R1 on its
    way, and every seat's spot at each cue on thirty rolls (the six pairs with both ice tanks after north-south chakrams,
    each pair on the other three axes with the ice by turns): the baiters by 5.8 and the others by 7.8, each baiter 6.5 y
    north of its missile at 7.7, the stacks, the ice drop and the off tank's wait at 13.0, M1's wait for the settled main
    tank, the off tank into each mine within a look of its hold point and each going off with it 5 y out, its own
    straight from its drop with its ice, every pair's colour by 17.3 and the four copies of the pairs, the tornado frozen
    at 15.5 and gone at 16.5 with nobody tethered, the end spots and both bosses at 22.8, and no step aside; and the bots
    beside a human: a marked player 2 y and 3 y off its centre, one 2.2 y toward the other stack and then a yalm aside
    (M1 stepping out along the line through its own spot both times), a main tank 4 y east or 3 y west at the wall, an
    iced main tank kept on its drop to 15.0 and then at the wall 4 y west or east of A (M1 on its wait by then, and off
    it only once the main tank has stood still there), R1 6 y north of the off tank's mine, or 8.2 y north of it with
    the off tank's ice, an off tank 2 s late through the mines or staying on its wait (the mines left wipe the party at
    20.2, R1 never leaving its wait), and R1 on the other healer's water slot.
  - The margin suite plays every roll (the four axes, either group, either ice tank, every pair: 96) with the player's
    seat by turns, driven as a bot, against floors from the spots with every bot anywhere in its jitter, less a frame's
    walk (`MarginSeeds` asks for more runs): two who must not meet 1.5 y apart and a pair 2 y apart once its old copy has
    run out; the farthest two 11.4 y farther than the third from Brute Justice as the missiles are read and 4.9 y as the
    minefield is; every seat 1.3 y past a missile and 1.2 y past a minefield circle as they are decided; each Enumeration
    holding three, its farthest member 1.3 y inside and its nearest outsider 1.5 y past; every other seat 2 y past the
    Ice Missile; the drop 1.1 y past the tornado's reach and 1.1 y inside the small puddle's freeze; every seat 0.35 y
    past the tornado's reach from its first check less 0.3 s until frozen; every other seat 0.65 y past a mine's blast as
    it goes off, R1 0.65 y past a live mine's 8 y and every seat but the off tank 3.3 y past a live mine's 5; the off tank
    into a mine within 0.4 s of its hold point; every seat 0.9 y past the sludge, 0.4 y past the ice and 1.8 y inside the
    rim; the latest copy by 17.8 and the later mine by 15.9; every seat within 0.5 y of its end spot, three in the second
    water and its nearest other seat 10.0 y off, and the second lightning's nearest third seat 10.3 y off; no order given
    to a seat still due from the one before, no order short, no tornado tether, and four helpers at most.
  - The human suite (`TeaP2BjccMissileCommandLpduHumanTests`, on `TeaP2BjccHuman`) seats a human from the first frame of
    a start at Missile Command, who sees what a player sees (a missile or the minefield cast under it, the head
    markers, the mines landing, Enumeration and the Ice Missile, each mine going off and both gone, an iced main tank
    standing still at the wall, its colour on both seats after its pass) and sets off at the strat's beats and 0, 0.25 or
    0.5 s later, walking or sprinting, on its spots or a yalm toward a rule's edge. It walks round each missile's and
    minefield circle at 5.5 y while it shows, a live mine at 8.5 y (the off tank aside; 5.5 y for an R1 that comes onto
    the off tank before the mines) and the tornado at 7.85 y from its first check until frozen, aims a walk onto a seat
    outside them, and stops where going round one would bring it beside someone standing it must not meet; the other
    healer goes round the tornado by points 8.4 y out; a human off tank on a tank's job presses Rampart half a second
    before its first mine (still recasting at the punch, in a run on into Super Jump). Each run plays the next axis by
    turns and a tank seat the ice on itself and on the other tank by turns, its other rolls the seed's (4; `HumanSeeds`
    asks for more). Nobody may die and the four colours must end on
    group A, one each: in every seat at either pace and 0 to 0.5 s late, on its spots or a yalm off them; where a seat
    plays the part another way the rules allow (an off tank pressing nothing on another job or with the setting or the
    module off, pressing Rampart before its first mine, up to 2.5 s late through the mines with the main tank's ice or a
    second late with its own, or setting both off as they lie; R1 onto the off tank before the mines; a support
    wandering after Enumeration; an early pass in the stack; a main tank 4 y east along the wall, back with the ice 4 y
    either side of A (M1's bot on its wait, and off it only once the main tank has stood still at the wall, or from
    16.0), or dropping the ice 8 degrees east of the strat's; an ice tank 11 y from the tornado, which the grown ice
    freezes; a baiter baiting short or stepping far north; a lightning R1 on its way; the other healer straight past the
    tornado half a second late; the human in either trade; every marked seat of every pair 2.2 y from its stack's
    centre toward the other's, 0 or 0.5 s late, three in each circle; a damage dealer staying beside where it passed a
    second and a half, within 2 y of a bot's water slot, the bot never sent to its own); where the bots' pass rule
    repairs a mistake (a flexer on its healer; a pair that stays together, the main tank's bot stepping away before its
    copy runs out); and where it walks straight through the bots (the other healer to its water slot, M1 onto an iced
    main tank through the left stack, R1 from the left stack to its wait, the first water's H2 to its stack, a lightning
    R1 to its bait, R1 into the left stack in the ranged trade). A run from J Kick, the human playing the Chakrams part on
    into this one, is held the same way to this part's end: every seat walking a quarter second late; a lightning R1
    leaving the north wall as its lightning goes off, guessed heading for its bait as it leaves and on it before the
    missiles are read; a main tank 2 y outward of its clock spot for the first pass after north-south chakrams, leaving
    for the wall as the pass begins, which crosses the pairs on most rolls, each colour this part begins with ending on
    group A (a colour the crossed first pass leaves to nobody is the Chakrams part's: M1's follow onto H1 can wait for
    good where M2 stands 1.9 y off its way, inside the 2 y the planner keeps, 1 run in 24 at 12 seeds); and a melee that
    stands in the first water and takes the second, R2 then taking the right stack's partner spot and R1 its slot. A
    mistake whose cost the fight plays later costs nobody in the part and nothing is said of it: a damage dealer passing
    too late or onto the wrong support leaves its pair's colour to nobody, for Gavel. Each loss is its own test and says
    who dies of what:
    - an off tank that never sets off the mines, or misses one: everyone, of the mine left;
    - R1 walking onto its own mine: it and the off tank; an off tank on a tank's job without a cooldown: it alone, at its
      first mine; an off tank with its own ice 2 or 2.5 s late through the mines: it, of the small ice at 16.0, and
      everyone else of the mine left;
    - either ice tank 15 y from the tornado: everyone, of the flood; the main tank too near it: drained, and the
      lightning's Punishing kills everyone else; the off tank too near it: drained alone; the main tank staying on the
      ice: it, and the lightning's Punishing everyone else;
    - a marked player far off its stack: it alone, of the count; a flexer or a healer in the wrong stack: both stacks,
      and the water's Punishing the tanks; a marked player taking a seat into both circles: everyone; the main tank
      taking the ice toward A: it, M2, H1 and M1 of the left stack's count, and the lightning's Punishing the rest;
    - a damage dealer staying where the ice grows, or one in the Ice Missile (standing there from the part's start: one
      that walks there from its wait at the markers crosses the left stack as M2's bot takes its centre): it alone;
    - the other healer straight past the tornado late: drained, with whoever stands within 6.5 y of it then.
- Change the Verdict part's bot movement only with `TeaP2BjccVerdictLpduAiTests`, `TeaP2BjccVerdictLpduMarginTests` and
  `TeaP2BjccVerdictLpduHumanTests` green.
  - `TeaP2BjccVerdictLpduAiTests` reads a start at Verdict on every axis and ice tank, every seat's spot at each cue on
    thirty rolls, and the bots beside a human: a main tank baiting farther out, a second water's carrier raising its
    tornado off B, an off tank turning Cruise Chaser north or east, a support off its place in the line, a carrier off
    its place in the line-up and a human on a bot's spot of its set. `TeaP2BjccVerdictLpduMarginTests` plays 96 rolls,
    the player's seat by turns, against floors from the spots and their jitters (`MarginSeeds` asks for more runs).
  - `TeaP2BjccVerdictLpduHumanTests` seats a human from a start at Verdict (`TeaP2BjccHuman.Verdict.cs`) who sets off at
    the strat's beats and 0, 0.25 or 0.5 s later from what a player sees (the stacks going off and the tornadoes rising,
    the large puddle fading, Limit Cut's and Flarethrower's bars and the cone, both bosses walking and stopping, the
    shield breaking, its colour on its pair, its carrier on its place, Propeller Wind's bar), walking or sprinting, on
    its spots or a yalm toward a rule's edge, over the spots Missile Command leaves Brute Justice on and both groups by
    turns. Nobody may die in the strat's play, in the other ways the rules allow, or in the mistakes the bots' watch
    repairs; each loss holds who dies of what, a touch made inside a hold among them. A damage dealer walking down the
    line, or a carrier or a partner along the line-up from the east, finds the line planted: no bot in it steps aside
    (`TheLineStandsPlanted`, whatever that walk costs), nor beside a human that plays the strat. A colour an earlier part lost (a
    damage dealer that never passed, passed early or passed onto the wrong support in the Chakrams part, or passed late,
    onto the wrong support or a second into Missile Command) is paid for at Gavel and nowhere before, a lone lightning
    carrier at the lightning's next go-off; each such case plays the earlier part's mistake and this part's spots after
    it, the scripted human walking back onto the spot Missile Command ends on as the part begins.
- Change the Super Jump part's bot movement only with `TeaP2BjccSuperJumpLpduHumanTests`, `TeaP2BjccLpduMarginTests`
  and `TeaP2BjccLpduAiTests` green.
  - `TeaP2BjccLpduAiTests` reads the strat's spots against the stage's at each cue for every player seat, R1's side
    spot against the run's own landing, the bots-alone moves (those at 0.5, the five's at 16.5 and R1's at 20.2,
    nothing else), the off tank beside a human main tank along the wall, against the rim, at the north wall and on
    (12, -15), each way R1 steps, and R1's step after a long frame.
  - The margin suite measures, with each seat in turn the player's driven as a bot, against floors from the spots with
    every bot anywhere in its jitter, less a frame's walk (`MarginSeeds` asks for more runs): the tanks 1.9 y inside
    the punch and everyone else 6 y outside it; R1 14 y farther from Brute Justice than the next as he picks (the one
    floor a retune of the walk moves: a stop a yalm longer costs about 1.5 y); everyone else 21 y past the landing's
    10 y and 5.5 y past the ray's reach; R1 27 degrees outside the ray's edge and within 0.3 y of its side spot; both
    bosses at rest within 0.1 y past their stops; everyone 1.3 y inside the rim; two helpers at most.
  - The human suite (on `TeaP2BjccHuman`) seats a human from the first frame who sets off from what a player sees (the
    start, the punch's bar, Super Jump's bar, the landing) at the strat's beat and 0, 0.25 or 0.5 s later, walking at
    6 y/s or sprinting walks of 10 y and more at 7.8, on its spots or a yalm off them toward the edge of the rule each
    spot is for. A tank on a tank's job presses Rampart half a second after the punch's bar shows, or, in a run from J
    Kick with Rampart still recasting from the mines (90 s), its job's own long cooldown. It looks before it
    crosses: no step of its own ends within 2.5 y of where the client draws a walking seat it must keep clear of
    (0.2 s of that seat's walk behind its sim spot), and it waits instead; one standing in its way it goes round, 2.5 y
    off, or as far off as its spot lies from that seat when nearer (where its side of one comes within 2.5 y of another,
    as between a planted line's seats, it squeezes through that gap by the touch and half a yalm, and goes round the
    other side only when the gap is closed too), unless a leg walks straight
    through on purpose, and it aims at no point of its way within the touch and half a yalm of one, dropping such a point for the next whether
    the seat stood there as the leg set off or came to stand there later, nor steps within that of one standing where
    its walk ends (the seat it walks onto after its way included), but waits there. It is one record that each part extends
    (`TeaP2BjccHumanPlay`: the seat, its pace, its reaction and its stance; `AHumanFrom` leaves the seat the bots' until
    then, and `LeavesTheGavelLineUpAt` sets its first Super Jump walk off then, ahead of the bots, in a run from an
    earlier part), and it reads its cues off the actors that appear and the casts and hits the client is sent. A leg may
    go by way of points (`Via`) or onto a seat, aimed again at it every 0.25 s (`Onto`); a step into a circle its part
    or its play keeps it out of (`KeepsOutOf`) is not taken;
    a knockback has it until the slide lets go. Nobody may die playing the strat in any seat, nor where a tank or R1
    plays it another way the rules allow: a main tank 4 y along the wall, against the rim at r 19.6 on 285 or 270, at
    the north or south
    wall (r 19.6 on 3 or 177: the off tank's bot comes to it and goes back to the west wall once he has landed), or
    leaving the line-up only as the punch's bar shows; an off tank that sets off only then; a tank that never presses,
    on another job or with "Require tank mitigation" or the module off; one of the five that walks west only once he
    has landed, and H1 never (28.5 y from the landing); R1 that crosses after the punch or as Super Jump's bar shows,
    baits 2 y short of the wall or 3 y along it, or steps the other way or only 5 y. Each loss is its own test and says
    who dies of what:
    - a tank on a tank's job that presses nothing: it alone, of the punch at 12.7;
    - an off tank 4 y from the main tank's spot toward the middle: the main tank's bot, alone in the punch;
    - a tank that leaves the wall for (-4, 0) once the punch has landed: it alone, of the ray's first hit;
    - a main tank that waits on (10, 0) after the punch: it alone, of the landing; R1's bot, both side spots past
      r 19, steps toward the middle and lives;
    - a main tank that takes the punch beside the five on (-11.4, 6.2): H1, the one of them in it;
    - one of the five 1.5 y east of the main tank's spot for the punch: it alone;
    - M1 that never walks west from a yalm east of its spot: it alone, of the ray's first hit;
    - H1 that walks into the middle after the ray's second hit: it alone, of the fourth;
    - R1 that stays where he landed: it alone, of the first hit; R1 that never leaves the line-up: he lands on H1, and
      everyone but R1 dies, six of the landing and H1 of the ray's first hit on his centre (his target dead, the ray
      goes the way he faces); R1 that crosses only half-way, to (4, 1): the seven others, of the first hit;
    - one of the five that baits 3 y from R1's spot, farther from him: R1's bot, of the landing, and the human too, of
      the first hit, unless it steps aside as R1 would.
- The whole fight beside a human: `TeaP2BjccWholeRunLpduHumanTests` seats a human from the first frame of a run from J
  Kick and plays it on through the four parts to both bosses' fall, the scripted human playing each part's script on
  from where the part before left it, as a player meets the later parts, beside bots that went on through every part
  with it: every seat, walking or sprinting, on time or half a second late, on its spots. A case's runs take the
  chakrams on the next axis by turns from a first of its own, the first Nisi on the supports and the damage dealers by
  turns and the ice on the main tank for two runs and the off tank for the next two, so its four runs meet every axis,
  both groups and both ice tanks, each group with each; the rest of each roll is the seed's (`HumanSeeds` asks for
  more). Nobody may die from J Kick to the fall, which the run must reach, and the human sets off on every walk it lives
  to see: a colour lost in any part is paid for at Gavel and a lone lightning carrier at the lightning's next go-off, so
  a run with nobody dead lost neither. A tank on its seat's job presses Rampart for the mines and the punch, but its
  job's own long cooldown for the punch where Rampart went on the mines, 90 s to recast. Beside it, a melee walking on
  time that stands in the first water, as Missile Command's suite plays it, which then moves to it: it carries the
  second water to B in Missile Command, waits there in the Verdict part until its tornado rises under it, and stands
  alone on marker 4 for the third stacks, the bots taking the third water without it; each run is also held to the melee
  carrying the water into the Verdict part. Change any part's bot movement, or the scripted human, only with it green
  too.
- Known gaps, left for later: the planner's rare touches beside a human. Every human suite is green at its usual seeds;
  at `HumanSeeds` 40 the Verdict suite loses a run in 17 of its 158 cases (16 losing runs in 6,320: bots touching in the
  third pass and the line-up, where a bot that finds no clear way takes its least short route through a bot standing
  where it stepped aside from the human; a human on another bot's spot of its set; three colours missing at Gavel); a
  human main tank 2 y outward of its clock spot for the first pass loses a colour in about 1 run in 24 (its crossed
  pairs: a follow has no detour); the planner's fallback when no route is clear can cut through the human; and a human
  main tank holding Brute Justice along the north wall from Missile Command's start is in no suite. The whole-run suite
  at `HumanSeeds` 40 loses 9 runs in 1,280 (6 of its 32 cases): 6 of those kinds (bots touching in the third pass once
  and in the line-up three times, M2's bot taking its least short way through a human M1 that stands on its spot beside
  Brute Justice on a drag roll, and a colour missing at Gavel beside a human R1), and 3 that only a run from J Kick
  meets, all of a human H1 walking half a second late: as Missile Command's stacks form, the planner routes M2's bot
  through the human standing at its wait (the human's orders pass with M2 from the markers, so the two may meet), the
  second pass comes about 8.8 s into the part instead of after Enumeration, and its copy runs out about 21.9 s into the
  Verdict part, inside the third pass, where the colour then comes back to its giver or is lost: everyone dies at Gavel,
  or H1 and M2 of a second colour in the line-up.
- Change a rule, a roll or a press only with the strat-free tests green: `TeaP2BjccScenarioTests` (each rule, one
  mistake at a time, on `TeaP2BjccStage`, which puts every seat where the fight asks and whose header has the timeline),
  `TeaP2BjccTankTests` (each boss's walk and hold, a Provoke on either, and a human tank's cooldowns and invulnerability
  under the punch, the landing and the ray, and Spin Crusher), `TeaP2ActionsTests` (each attack alone, the blasters
  sparing a tank under its invulnerability too), `TeaP2BjccStateTests` (the parts and the pin, a kept Start from
  skipped, the Chakrams part's rolls and settings, and the State drawing nothing from the run's stream),
  `TeaP2BjccPlanTests` (the plan's bearings, partners and stacks), `TeaP2BjccSecondRunTests` and
  `TeaP2BjccHelperBudgetTests`; for the Chakrams part also `TeaP2BjccChakramsScenarioTests` (its arrival, casts, holds
  and end), `TeaP2BjccNisiTests` (a colour taken again in the tick its own runs out among them),
  `TeaP2BjccChakramTests` (the lanes and the blasters, through a long frame over Optical Sight's cast too),
  `TeaP2BjccCompressedTests` (with neither healer alive no water and no tornado, the lightning sparing a tank under its
  invulnerability, each element's Resistance Down death under its own name) and `TeaP2BjccTornadoTests` (its checks
  timed from its wave through a long frame over its rise), the pieces' rules played on the piece alone where the part
  reaches no further; for Missile Command also `TeaP2BjccMissileCommandTests` (its timeline, the gaol untargetable and
  off the enemy list, the missiles and the minefield on where the two farthest stood as they were read, their sludge,
  held to its 5 y and sparing a tank under its invulnerability, and its end with Verdict played or not),
  `TeaP2BjccMineTests` (each way a mine goes off or is left, its blast round its own centre, and a human tank's
  cooldowns, shields and invulnerabilities per job), `TeaP2BjccIceTests` (the marker and the Ice Missile, both puddles
  at their 6 and 10 y and sparing a tank under its invulnerability, both freezes and the flood, a dead ice tank, and the
  tornado's checks from a start here), `TeaP2BjccEnumerationTests` (each count, an invulnerability taking nobody through
  a wrong one, the "both" rule, every pair's stacks), and the part's additions to the classes above (the copies, the
  pass and the split in `TeaP2BjccNisiTests`, Brute Justice's hold and both bosses' drags in `TeaP2BjccTankTests`, and
  the fork, read apart from the State, in `TeaP2BjccStateTests`); for the Verdict part also `TeaP2BjccVerdictTests`
  (its casts, a start here with the gaol and the grown ice, the Final Judgments, the second and third stacks and their
  tornadoes, a lone lightning carrier paid at the next go-off), `TeaP2BjccShieldTests`, `TeaP2BjccFlarethrowerTests`
  (the pick, the cone's hold, the burn by the hitbox and the flood), `TeaP2BjccPropellerWindTests`,
  `TeaP2BjccGavelTests` (the living read, the clearing after a pass and after a miss under godmode, a colour lost
  earlier paid here), `TeaP2BjccThirdPassTests`,
  `TeaP2BjccVerdictTankTests` (both bosses' holds, the drags and the park), `TeaP2BjccVerdictStateTests` (the fork and
  Your Verdict) and `TeaP2BjccVerdictPlanTests`; for the punch also `TeaTankShareTests`. A change to a shared piece also
  needs `TeaPressesTests`, `TeaBossTests`, `TeaBossConeTests`, `TeaLiquidRageTests`, `TeaPartyTests`
  (`ShortOfMitigation`'s contract among them), `TeaTankShareTests` and `TeaPlaintsTests`, and P1's (above) and P4's
  (below); a change to the parts, `SetupMemoryTests` (a setup kept with a Start from) too.
- The gate's buckets are `tea-p2-jump-human`, `tea-p2-chakrams-human`, `tea-p2-missile-human`, `tea-p2-verdict-human`
  and `tea-p2-whole-human` (the five human suites) and `tea-p2-bjcc` (every other `TeaP2` class), each timed as the sum
  of its tests' times in a process of its own; the shared pieces' tests and `ContactTrafficTests` run in `rest`. The
  soak filter, which plays the whole fight from J Kick, is `FullyQualifiedName~ScenarioCatalogTests&Name~BJCC`; no
  `-Phase` for TEA.
- In-game checks still owed, in the fight's order. For the whole run: the arena (the zone's arena slots and objects,
  which every TEA run sets at its start, and slot 7 as J Kick sets it), BGM 723 from the run's start; both bosses with
  their layout ids, named, targetable, on the enemy list and each showing its tank as its target; each walking after its
  tank at 9 y/s, letting it go to 8.9 or 8.5 y and stopping at 7.9 or 7.5, and holding still after its casts; the fight
  played on from part to part with a player, for each seat, nothing said in chat but a death's; the settings rows, and
  a conflict greying Start with its reason. For the Chakrams part: both bosses unseen for 2 s, Cruise Chaser's warp-in
  and Brute Justice shown by J Kick's own cast (whether a `HiddenUntilShown` actor takes targetable then, and its name
  plate); the Nisi's icons and timers, the coloured mark over the head from the status alone, a copy's gain text, and
  the 1.0 y touch against two models, a walking bot's drawn 0.2 s behind its sim spot; the chakrams outside the rim,
  facing their players from their spawn, popping in, listed with Eye of the Chakram's bar showing in the enemy list, and
  what the client plays for their cast and its release; the two head markers and the Resistance Down icons; Spin
  Crusher's cone where he faced as its bar began, a human tank's 3.5 y throw and Arm's Length holding it, and the lane's
  30 y throw on a human tank under its invulnerability; the stacks' hits and the tornado a second later, on no water;
  the bots' walks through the planner, whether a wait, a corner or a step aside reads as natural. For Missile Command:
  its bar on Brute Justice; each Earth Missile's omen under the two farthest; the sludge's look and size against its
  5 y, drawn with an id and a placement only (if it draws nothing, or in the wrong state, upstream's voidzone
  arguments above), Sludge's and Heavy's icons on a player in it, and whether the client slows that player for the
  sim's Heavy; Hidden Minefield's omen, nothing drawn for a mine, Hidden Mine's hit as the off tank comes within
  5 y of one (and where a human off tank sets one off, against the fight's 4.9 to 5.45 y), and Shrapnel's; the
  two head markers; the Ice Missile's hit round its tank, and the small and the grown ice against 6 and 10 y,
  standing together for about three seconds; the Gelid Gaol on the tornado 2.3 s after the Ice Missile and the
  tornado leaving a second later, and with a drop 10 to 14 y off the gaol only after the growth; Severe Contamination's
  look; Enumeration's release round each marked player, with no hit shown; the bots' baits, trades, passes and
  splits through the planner, whether its waits and step-asides read as natural at its 2 y. For the Verdict part:
  Verdict's bar, and the Final Judgment icons (2224, 2225, 2139, 2140) and Penalty III (1035) on the party list
  with no timer; Limit Cut's bar, Invincibility on Cruise Chaser and the Plasma Shield raised in front of him by
  his own model, its name up on it and its hitbox 2.55 y (its enemy list entry, with Directional Invincibility), its
  death and his model's shield going out as it breaks, and Damage Up on him when it stands; Flarethrower's bar, Brute
  Justice's turn and the cone from his own spot toward the main tank, his stillness after it, Fire Resistance Down II on whom it covers and tornado 2 leaving 1.24 s after it;
  tornadoes 2 and 3 tethering and draining a seat too near; Cruise Chaser's walk behind the gaol and how his
  model overlapping it looks; Propeller Wind's bar and its release with nobody hit, and the gaol and tornado 3
  fading about 3 s after it; Gavel's bar and hit, and the clearing (every status gone, in godmode with a colour missing
  too); the Your Verdict row; the bots' break-up after the
  second stacks, the main tank's drag on the rolls that need it, the third pass in the line, the splits, the main tank
  leading Brute Justice beside the line-up and the line-up from both sides, and beside a player: a partner bot joining a
  player carrier only once its own old colour has run out, the bot waiting on the off tank's place going to a player off
  tank a yalm off it, a bot stepped aside in the third water gone from where the next tornado rises before its first
  check, and a third pass a player delayed past 26.1 still made; whether the planner's waits and step-asides read as
  natural. For the Super Jump part: Photon's bar on Cruise Chaser and its two hits, which read his name, and his 3.1 s
  stillness after it; the punch's bar, its ring and its hit on both tanks, Brute Justice's 2.1 s stillness after it, and
  a death's line in chat; the leap, a jump or a blink, and that he leaps facing where he lands (a blink would want
  `Stand` a frame after the cast, an action timeline for the leap or a carry, tried in that order; a snap of a turn
  before it would want the early turn dropped); the ray's start on Brute Justice and its five cones from the unseen
  helper, in his direction and a quarter circle; both bosses leaving together at 28.3 without dying; a tank's cooldown
  taking it through the punch with the module on (where Rampart went on the mines and still recasts, its job's own long
  one), and an invulnerability with it off.

## TEA P4
`Scenarios/Tea/P4PerfectAlexander/`, "Perfect Alexander", listed after Wormhole, in `TeaZone`'s `P4` phase
(`TheArenaAsP4Begins`): weather 108; BGM 726 from the run's start, a later start playing it from where the fight's clock
stands as its part starts, 58.84 s at Alpha and 133.8 s at Beta; the floor as P3's thaw leaves it: slots 1, 3, 4 and 5 at
0x00020001, 2 at 0x00080004 and 7 at 0x00020004, slot 6 as the zone sets it, `P4MapEffect.AfterTheThaw` (the fight sets
them in steps at P -57.7, -49.7 and -5.0, a run at once); and the arena's eight objects, P4's clocks, started 1 s in.
Ids and tunables are in `TeaP4Constants.cs`, which takes from upstream's
`TeaConstants` what it names (Enigma Codex, `Level`, the compass), the rows in `TeaP4Actions.cs`, and
`TeaP4PerfectAlexander` (`TeaP4Mechanics.cs`) plays him and every attack, as `TeaP2BruteJusticeAndCruiseChaser` does in
P2, with the march, the orders, Optical Sight, the projections and clones and the busters as pieces of their own. What
nobody has measured is UNVERIFIED there, with the bounds the pulls leave. One strat, EU `[LPDU] Light PF`
(`TeaP4PerfectAlexanderLpduAi`, `partial`, a file a part); party-only, no solo or multiplayer.
- The weather (Dec 2026, read from the game's files): TEA's level lists six weathers, 2, 105, 108, 132, 71 and 72, and
  shows its four object sets by weather: P1's lights under 2, P2's under 105, P3's sky dome (a model round the whole
  scene) under 71 and 72, and P4's own layer (boss4, its 14 spotlights) only under 108 and 132. A P4 on 71, as it was
  until Dec 2026, kept P3's dome and none of P4's lights, which the user saw as a darker arena. 108 and 132 (both "Fair
  Skies") show the same sets and differ only in fake specular (0.1 against 0.2), global lighting (1.0 against 1.1) and
  wetness; which the fight sends is UNVERIFIED (ACT logs no weather), 108 being first in the level's list. The level
  has one lighting keyframe per weather, yet in the sim the sun's direction and two light values still follow Eorzea
  time (seen at night ET): UNVERIFIED whether the duty fixes the hour (TerritoryType 887 doesn't).
- The clocks (`P4ArenaClock`): upstream's zone spawns the arena's eight objects (bg.lgb's boss4 groups, seven
  sgbg_d2az_p4_cka0 and one ckb0) in timeline state 4, clock1_off; every pull that reached P4 starts them with
  ActorControl 413 (1, 2: clock1_on, then clock1_on_a) 0.13 s after Divine Judgment's last blow, P -57.7, and they run
  so until the prison (below). A run sends it 1 s in, once their shared groups have attached (UcobZone's arena beat).
  Each bit of a beat names one of their timelines (bit b, the sgb's state table entry b + 1), read from the files.
- Not played: the duty's director lines 0x80000008 (P -41.2) and 0x80000009 (P -1.03), sent only in these transitions,
  what they do unknown; the brief BGM 713 before 726.
- The fight's clock P runs from his first targetable line; a run's clock is P + 2. The phase is in parts
  (`TeaP4PerfectAlexanderParts`: Final Word 10, Alpha 20, Beta 30, Judgment 40, Prison 50), each on its own clock from
  its start: Final Word at P -2.0, Alpha at P 56.84, Beta at P 131.8, Judgment at P 206.8 and Prison at P 303.59
  (`FightClock`), so a run from the start reaches alpha at 58.84, beta at 133.8, judgment at 208.8 and the prison at
  305.59. A run plays from Start from (Start from), the Final Word by default, through Temporal Prison, the enrage,
  to its end, and ends 65.5 s into the Prison part, once the last jail has shut (the user's ask). An earlier end
  (`EndsHere`) is the internal `Parts` pin's alone, a headless run's, never shown, serialized or kept, as the P6
  Gauntlet's is.
- Script and check, as TEA's other phases: no enmity and no health are played. His auto-attacks are
  (`TeaP4AutoAttacks`, 19083, measured in the user's pulls and retuned to public clears, Dec 2026): every 3.03 s at his
  target; a bar of his own stops the beat where it stands, and once its action lands the next swing comes when what was
  left of the beat has run, never sooner than 0.98 s after the action; the first after he turns targetable is each
  turn's own: 5.07 s as the phase opens, 2.18 s after beta's warp-in, and after alpha's warp-in none until Ordained
  Punishment has landed (Capital Punishment's bar holds them), 3.07 s after its action. None from his ability ahead of
  each Fate Projection, or from Temporal Interference, until he next turns targetable, none while he is untargetable or
  his target is farther than his hitbox plus 3.5 y (`AutoAttackReachPastHisHitbox`, UNVERIFIED); they deal nothing. The
  clears' other gaps (a tank out of reach after the Judgments, Grace or Optical Sight) are the party's doing and not
  played: the bot tanks stay in reach. He never walks
  (`P4Rules.NoWalk`, UNVERIFIED), turns to his target and takes a Provoke (heard through `TeaPresses`, 0.38 s after the
  press, UNVERIFIED: P2's value; Alexander Prime in P3 takes one at most about 0.15 s after the Provoke's own line,
  which the press precedes by the client's round trip), none while he is away. A mistake kills by the fight's own rule
  as the fight decides it, from where everyone stands at that moment, with the reason. No run talks the player through
  the fight: a run with nobody dead prints nothing but the session's start line (`TeaP4PerfectAlexanderChatTests`, bots
  alone and a human from the first frame in each part).
- The run opens with the party on the uptime layout (MT (-0.2, -10.3), OT (8.2, -1.2), H1 (0.6, 3.9), H2 (2.1, 7.8), M1
  (-3.1, 3.1), M2 (3.8, 3.1), R1 (5.6, 5.6), R2 (-3.4, 7.1)), teleported at 0 by the strat, Enigma Codex on everyone
  with no timer at 0 (what P3 leaves), and him spawned in the middle (UNVERIFIED that he needs no layout id to be
  drawn), untargetable and off the enemy list in a run from the start (the cutscene before the phase is not played),
  targetable and listed for a later start, which also gives him his target at 0.5: the main tank at Alpha, the off
  tank at Beta, as the last Provoke before each left him. A later start at Beta also stands beta's clones hidden on
  alpha's bearings and sets the slots a Calibration leaves (`AfterACalibration`), both in the scenario's `Run`; the
  strat's own `Run` gives the main tank the 695 alpha's Ordained Punishment left, through
  `TeaP4Busters.LeftFromAPunishmentCast` (23.03 s at beta's start), so a run with no strat goes without it. The strat
  counts the bar's start from a literal, 61.83, that mirrors the scenario's `fight.Busters.Punishment(start + 61.83f)`:
  a retune of that line moves both, and the handover rows (23.08 s and 23.03 s) with them. Every helper cast goes from
  the zone's 17 through his `CastFromHelper`, under his name, but the crosses' omens, which each clone casts through
  its own `CastFromHelper` (the clones share his name): eight at once at most, as alpha's first order shows and at
  beta's spread (`TeaP4PerfectAlexanderHelperBudgetTests`). Projections (11350) wear their players' looks, read from
  each player's draw data (`IBattleCharaProxy.Appearance`; `P4Appearance.Projection` only when none can be read), walk
  at 6 y/s (`ProjectionsWalk`, measured) and face the middle as they stop; clones are spawned hidden 2 s before anything is sent to them
  (`SpawnedAheadOfItsShow`, the engine's), since the client drops what reaches an actor it does not yet have.
- Rolls: the State draws nothing from the run's stream; each part draws from a fork of its own, each roll whether or not
  it is forced, so a later start rolls as a run from the start does: `"tea-p4-final-word"` (the dealing, which order
  and which Optical Sight come first, the stack's order), `"tea-p4-alpha"` (the dealing, each order, the safe clone),
  `"tea-p4-beta"` (the dealing, spread or stack, the north clone, the Radiant jumper), `"tea-p4-judgment"` (each
  Almighty Judgment's first wave, Grace's target order); the prison rolls nothing. The rows, per part
  below, are the overrides' (`TeaP4PerfectAlexanderStateOverrides`), which `Validate` checks (no more seats asking for a
  role than it has, and no stack-marker rows that leave fewer than two seats able to take one; a local run checks
  nothing, knowing no seat but the player's), `SetupMemory` keeps and tests pin. The settings window
  (`TeaP4PerfectAlexanderSettingsWindow`) draws them as P2's does: solo, the player's own Final Word, stack marker,
  alpha role and beta role ("Your ...", the `Mine` of each per-seat row) beside the shared rows (each order, each
  Optical Sight, the safe clone, Radiant Sacrament's side), with an Auto button; `DrawPerPlayer` draws the per-seat rows
  for a host's session, which the scenario doesn't support yet. The Judgment and Prison parts offer no row. The
  internal pins: `Parts`, `PlayerPressesItsOwnActions`, `FinalWordDeal`, `StackMarked`, `AlphaOrderPin`, `CrossOmens`,
  `BetaOrderPin`, `BetaNorthClone`, `BetaRadiantJumper`, `FirstWaves`, `GraceTargets`.
- One scenario instance plays every run of a session: `Run` replaces the press listener and the piece, and the strat
  forgets the last run's looks (`TeaP4PerfectAlexanderSecondRunTests`).
- The strat has no `arrivalTime` anywhere and no `ContactTraffic` (no touch hands anything on), and the lint finds
  nothing. It presses for a seat nobody presses for (`NobodyPressesFor`): the tanks' Provokes and invulnerabilities; a
  human presses its own. In headless runs the debug driver walks the player's seat and presses nothing, so the strat presses for it too,
  unless a test sets `PlayerPressesItsOwnActions`.
- Shared pieces, P4's first users of each. `TeaPlaints` (the Plaints, with alpha's and beta's rules below; P3 is to use
  it): it records each future and judges it at its own time from a table of its own, its kills into the caller's
  `Verdicts`, dealt `DeathShowsAfter` (0.7 s, Surety's 0.62 to 0.76; UNVERIFIED for the others) later, so a member
  dies of what it did at the hit. `TeaTankShare`: a tank buster shared round one point, its reach, how many must
  share it, a human tank's own mitigation in `Mitigation.Effective`'s terms (asked through `TeaParty.ShortOfMitigation`
  as P2's are), and the caller's reasons; with no `TooFew` reason a share of fewer kills nobody for being short. P2's
  Double Rocket Punch is decided through it, so a change to it needs `TeaTankShareTests` and P2's punch tests
  (`TeaP2BjccTankTests`, `TeaP2BjccScenarioTests`, the Super Jump suites) green. `TeaBoss`' warps (`TurnUntargetable`,
  `WarpOut`, `WarpIn`), which need `TeaBossTests` and P1's and P2's seed pins (`TeaP1LivingLiquidHandoverTests`,
  `TeaP2BjccHandoverTests`) green. P4 also plays on the TEA pieces P1 and P2 share (`TeaPresses`, `TeaParty`,
  `TeaBoss`) and on Core's `Verdicts`, so a change to any of them needs P4's suites green too (its handover rows, its
  human suites and the strat-free tests below).

## TEA P4: the Final Word
The part `FinalWord`, from 2 s before he turns targetable to 2 s before Fate Projection alpha, on its own clock t = P +
2 (`TheFinalWordIntoOpticalSight`):
- 2.0 he turns targetable, joins the enemy list and takes the main tank; 12.1 The Final Word (4 s bar); 16.9 its four
  statuses land, for 10.0 s (the light beacon's Contact Regulation 2153 and its three followers' Contact Prohibition
  2152, the dark beacon's Escape Detection 2155 and its three's Escape Prohibition 2154; UNVERIFIED that the client
  shows a timer); 19.29 the first order's bar, resolved 23.27; 26.85 the
  march ordained; 30.46 the second order's bar, resolved 34.42; 41.6 Optical Sight 1's markers and bar together, its
  Reprobation 46.7; 47.77 Optical Sight 2's, 52.87; 58.02 his ability on his own spot ahead of a Fate Projection
  (18581; the next Fate Projection comes about 2.58 or 2.82 s later, most often the later, here 2.82, UNVERIFIED what
  picks one); 58.84 the part ends when alpha
  isn't played.
- The march (`TeaP4March`): at the Ordain each member's Final Word status gives way to its shown Ordained one (the
  light beacon's 3056 and its followers' 3055, the dark beacon's 3058 and its followers' 3057), a follower's shown as
  from its beacon; a follower's locks it, stands still 1.0 s (`MarchStandstill`) and is pushed 20 y over 4.0 s at one
  speed (`MarchLength`, UNVERIFIED within a yalm: followers were drawn marching 18.75 to 19.93 y; `MarchPush`), a light
  one toward where its beacon stands as the push starts and a dark one away from it, the statuses running out as it
  ends. A follower on its beacon goes backward along its own facing (UNVERIFIED for the game). A bot walks it
  (`ForcedMove.March`: a move with the walk flag, facing its way at the march's 5 y/s, stopping where it falls; sent
  unflagged the model was seen to slide), as the fight's players are seen to; the real statuses lock control and their
  followers' clients walk them about 5 y/s. The human's client does not walk its own under the shown status alone (the
  user saw it slide on the fallback push), so at the Ordain an unseen mark (`SpawnMark`, a helper) is spawned for the
  human and at the push it is placed the march's length plus both hitboxes ahead and the human sent a forced approach
  to it (`SimPlayer.ForceFollow`), released and the mark taken away as the push ends; one that has not moved a yalm
  0.5 s into the push is pushed the march's length in the time left (UNVERIFIED how the fight walks it). A beacon is never
  pushed or judged. Rules (`TeaP4FinalWord`), none sparing an invulnerable tank (the march is a rule, UNVERIFIED): a
  light follower dies as the push brings its centre within 1.0 y of its beacon's (`TouchedItsLightBeacon`; UNVERIFIED,
  the two hitboxes taken for a touch); a dark follower that stood more than 4.15 y from its beacon as the march was
  ordained is struck 4.72 s after the Ordain, its status off 0.09 s before (`TooFarFromItsDarkBeacon`; UNVERIFIED
  between 4.06 lived and 4.25 died); as a beacon falls, the followers still carrying its colour's statuses die at once,
  the other colour marching on (`ItsBeaconFell`; UNVERIFIED, both beacons were seen to fall together); the rim kills as
  everywhere. Each death is shown with Divine Retribution (18562 light, 18563 dark) at it.
- Ordained Motion and Stillness (`TeaP4Ordained`): only the player's seat is judged, a bot being taken to keep every
  order, as the engine samples it at the end of the frame before the resolve (UNVERIFIED which frame the game reads):
  movement input, an action pressed that frame, a jump (`SimPlayer` reads the client's jump flag; the user's answer 4
  keeps it so, and whether a jump in place shows as moving in game is an in-game check owed, the rule changing only if
  it does not) and a forced move's hold are moving, a cast counts under both
  orders, an auto-attack only against Stillness, and a turn alone is not moving, so it keeps Stillness (the user's
  answer 5 B: one player seen turning 168 degrees in place failed it, two turning 139 and 50 kept it). A broken order
  kills, no invulnerability sparing it (`StoodStillUnderMotion`, `MovedUnderStillness`, cast 18560 / 18561 at the
  player from a helper); a kept one only shows (19039 / 19040).
- Optical Sight (`TeaP4OpticalSight`): a spread marks every living seat (139; the user's answer 3 B, where the pulls
  read otherwise) and each Individual Reprobation (6 y) kills another player in it (`InAnotherSpread`); a stack marks
  the first two living seats of the stack order (62), and each Collective Reprobation (6 y) kills a player in both
  (`InBothStacks`) and everyone in one holding fewer than three (`TooFewInAStack`, UNVERIFIED pick: three lived, and the
  sources call fewer than four lenient), and a stack taken alone sets off Faithlessness, which wipes the party
  (`AStackTakenAlone`). A tank under its invulnerability is spared all but Faithlessness (UNVERIFIED). Whoever a
  Reprobation hits shows Magic Vulnerability Up (1138, 3.96 s). A stack with fewer than two living marks nobody, and a
  dead target's stack does not go (UNVERIFIED).
- Rows: per seat its Final Word (light beacon, light, dark beacon, dark) and its stack marker (Yes, No), which order
  and which Optical Sight come first; tests pin the whole dealing (`FinalWordDeal`) and the marked pair
  (`StackMarked`).
- The strat (`TeaP4PerfectAlexanderLpduAi.FinalWord.cs`), on t: 17.2 the light beacon sprints to the north wall (0,
  -17.9), the dark beacon to (0, 12.9) inside C, all six followers to the knot at C's edge (0, 9.6), unjittered for the
  beacons and the dark followers; under the first Motion everyone steps 4.2 y at 22.97 (west the north group, MT, H2,
  M1 and R2; east the others) and back at 23.67; from 24.25 to 25.5, every 0.25 s, the bot dark followers stand 3.3 y
  from a human dark beacon that has stood still and stands more than 0.3 y and at most 3.5 y off its spot, toward
  where the march ends (0, -10.4), sent again when that moves more than 0.3 y; under the second Motion at 34.12 the
  followers walk 4.2 y south and the beacons to the wait; 34.72 everyone to the wait (0, -7), jitter 1.5; 41.9 and
  48.07 the Optical Sight spots (the spreads jittered 0.15, the stacks 0.3, each group on its stack, M1 north and R1
  south-east the flexers: with both marked in one group a marked flexer trades with the other flexer, else the later
  marked seat does, `TeaP4PerfectAlexanderPlan.StackGroups`, UNVERIFIED as LPDU's rule); 53.07 the uptime layout.
- UNVERIFIED picks, no source fixing them: every spot above (the knot, the beacons', the wait, the spread and stack
  spots), the dark followers' 3.3 y and their looks, the 4.2 y step, every move's time and jitter.
- Tests: `TeaP4FinalWordScenarioTests` (each rule, one mistake at a time, on `TeaP4PerfectAlexanderStage`, whose header
  has the timeline), `TeaP4FinalWordTests`, `TeaP4OrdainedTests` and `TeaP4OpticalSightTests` (the pieces on
  `TimelineRun`, long frames round the orders' resolve and a pause between frames among them),
  `...FinalWordStateTests`, `...StateTests` (the parts and the forks), `...FinalWordLpduAiTests`,
  `...FinalWordLpduMarginTests` (a dark follower 0.7 y inside its reach, Motion's step 2.0 y clear) and
  `...SpawnTests`. The human suite (`TeaP4PerfectAlexanderFinalWordLpduHumanTests`, on
  `TeaP4PerfectAlexanderHuman.FinalWord.cs` and `FakePlayerPresses`, which holds a jump or an auto-attack, or presses
  an action on a sampled frame, for the human, and has `FakePlayerPressesTests` of its own, in `rest`) seats a human
  from the first frame who sees only what a player sees (its party list, his bars, the head markers, the hits, the
  tethers, its own lock) and sets off at the strat's beat and 0 to 0.5 s late, walking at 6 y/s or sprinting walks of
  10 y and more at 7.8, Motion and the spread first by turns. Nobody may die playing the strat
  as any of the four Final Words in any seat, marked beside any partner, nor where it stands where the rules leave room
  (where the march leaves room, half a yalm toward a spread neighbour, a yalm toward the other stack, in no stack or
  the other group's unmarked, a marked R2 3 y toward the other stack, hard-casting through Motion, stepping just as the
  bar ends). Each loss is its own test and says who dies of what and when: each order broken (standing still under
  Motion, walking or hard-casting or auto-attacking under Stillness; a light beacon standing still under the first
  Motion, or a dark beacon walking under the first Stillness, takes its followers with it), a light follower too near
  its beacon, a dark follower too far or south of it (carried past the rim), a light beacon in the middle, a dark
  beacon at the south rim, a spread on a neighbour, a marked main tank on the off tank's spot (five in both stacks) or
  alone (everyone), and a marked human that does not take its trade.

## TEA P4: alpha
The part `Alpha`, on its own clock t = P - 56.84, to 74.96 (`FateCalibrationAlphaIntoTheFirstBusters`):
- 2.0 Fate Projection alpha (5 s bar), cast facing south, which he keeps on his spot until he warps out; 8.08 the
  arena's slots 1, 4 and 5 to 0x00800040 (`P4MapEffect.Calibrating`); 8.12 each living seat's projection stood on its
  player, tethered from it (98) and shown at once (a seat dead by the tethers has its
  projection taken away, UNVERIFIED), his model state 4 (ActorControl 0x3F),
  and the Plaints dealt to the projections' roles (nothing shown on the players); 8.17 the four clones shown, 23.5 y out
  on 292.5, 337.5, 22.5 and 67.5, past the rim, facing the middle, never targetable or listed; 10.14 Fate Calibration
  alpha (22 s bar); the projections walk (measured on the user's pulls): 11.17 to eight huddle spots west and east of
  the middle (`AlphaHuddles`, dealt at random), at a time drawn between 15.24 and 17.0 to the octagon r 10 on 22.5 +
  45k (`AlphaRing`), and 23.34 back to the huddles (UNVERIFIED: short moves seen, read as that); 15.23 the first order's tell from the end clone beside the safe one (292.5 with the safe clone on
  337.5, 67.5 with it on 22.5, as both pulls that showed it had it, taken as recommended and listed for the user to
  keep or take back; UNVERIFIED that it never comes from the other end), shown at every
  projection at 16.31; 22.26, 22.80 and 23.34 the defamation, the Shared Sentence and the Assaults shown, the safe
  clone's tell with them; 25.12 the second order shown from helpers at the nothings' and the defamation's projections
  (UNVERIFIED which show it); 25.35, 25.89 and 26.42 the three other clones' crosses shown, west to east; 30.45 the
  clones warp out and 32.24 in; 33.22 the slots back (`AfterACalibration`) and 33.27 his model state 0; the projections
  leave, each group's tethers first, the Shared Sentence's 33.37, the Assaults' 33.76, the rest 35.43, each leaving by
  dying (its death animation, the body faded 1 s later and taken away as the fade ends, UNVERIFIED how long it stays;
  taken away at once, they were seen to vanish with no death); 35.19 he warps
  out (untargetable and off the list at once, the warp's start 0.09 s on); 39.25 the first order, cast from its clone
  and judged as the Final Word's; 42.28 Obloquy, 42.82 Solidarity, 43.36 the three Severities with the second order
  from the safe clone and the first Sacrament, the others 43.90 and 44.43; 48.46 the clones out for good, hidden, for
  beta; 49.35 he warps in, targetable, listed and on his target, the Plaints cleared; 54.63 Ordained Capital
  Punishment (3 s bar), its hits 3.13, 4.2 and 5.27 s after its ability, at the bar's end (60.76, 61.83 and 62.9);
  61.83 Ordained Punishment at his target (5 s bar); 74.14 18581 (as the Final Word's: the next Fate Projection
  about 2.58 or 2.82 s later, here 2.82); 74.96 the end when beta isn't played.
- Rules, each judging where everyone stands at its moment and sparing a tank under its invulnerability (UNVERIFIED for
  the Plaints and the Sacrament, TEA's rule for a hit nobody was seen to take so):
  - the Plaints (`TeaPlaints`, deaths shown 0.7 s on): Obloquy kills everyone else within 30 y of the defamation
    (`CaughtInADefamation`); Solidarity everyone within 4 y of the Shared Sentence when fewer than three stand there
    (`SharedSentenceTooFew`; the 3 UNVERIFIED: a stack of three lived); an Aggravated Assault holder caught by Obloquy
    or Solidarity dies of that hit (`AggravatedAssaultHitAgain`, UNVERIFIED); Severity on the Assaults and Obloquy and
    Solidarity on whom they took leave Physical Vulnerability Up (695, 10.96 s) and Magic Vulnerability Up (1138,
    3.96 s), only shown;
  - a Sacrament kills whoever its cross holds, 8 y either side of both lines of its clone (`CaughtInASacrament`),
    shown 1 s on; no omen is drawn ahead of it, as in the game; the internal `CrossOmens` pin, off by default,
    draws each firing clone's cross from its show until it fires, from a helper with a borrowed row's omen (`P4ActionId.CrossOmen`, 48366), since 18591 and 18569 draw nothing
    ahead (UNVERIFIED what the client shows of both);
  - Capital Punishment's hits each go round his target as it goes out (`TeaTankShare`): a non-tank seat in one dies
    (`NonTankInCapitalPunishment`), and a human tank on a tank's job short of 0.2 of its own mitigation
    (`CapitalPunishmentWithoutMitigation`; asked only with "Require tank mitigation" and "Resolve your own actions"
    on; UNVERIFIED, P2's punch's line); a hit taken alone kills nobody (the user's answer, P4 only);
  - Ordained Punishment, at the target it was cast at whatever Provoke follows, kills as its bar ends that target if
    it carries 695 (`PunishmentOnAVulnerableTarget`) and everyone else within the sheet's 5 y (`InOrdainedPunishment`;
    UNVERIFIED for a tank beside it), and its 695 lands on the target 1.16 s after its hit, for 30 s; an invulnerable
    member is spared both kills and still takes it.
- Rows: per seat its role in alpha (Defamation, Shared Sentence, Aggravated Assault, Nothing), alpha #1, alpha #2 and
  the safe clone (north-north-west or north-north-east); the dealing's slots are 0-2 nothing, 3-5 Aggravated Assault,
  6 the defamation, 7 Shared Sentence, and tests pin it (`AlphaOrderPin`).
- The strat (`TeaP4PerfectAlexanderLpduAi.Alpha.cs`), on t, with s the safe clone's bearing + 180: 26.92 the alpha
  spots by role, the Assaults r 18 at s - 8.5, the Shared Sentence and the nothings r 18 at s + 8.5, the defamation
  r 17.2 on the safe clone's bearing (jitter 0.3); under #1 Motion every bot 4.2 y in at 38.95 and back at 39.75 (the
  walks unjittered); under #2 Motion, at 43.06, after Solidarity, the clumps trade and the defamation walks 4.2 y in;
  44.93 the uptime layout; the off tank 2 y east of the main tank for the hits at 54.93 and back to its uptime spot at
  63.2, and its Provoke at 64.3 (P 111.77, 120.04 and 121.14 in `TeaP4PerfectAlexanderPlan.BusterDuty(1)`).
- UNVERIFIED picks: the clumps' r 18 and 8.5 degrees, the defamation's r 17.2, the 4.2 y walks, the off tank's 2 y
  and every move's time and jitter.
- Tests: `TeaP4PerfectAlexanderAlphaTests` (each rule on the stage, one mistake at a time), `...AlphaStateTests`,
  `...AlphaLpduAiTests`, `...AlphaLpduMarginTests`, the pieces' (`TeaPlaintsTests`, `TeaTankShareTests`,
  `TeaP4ProjectionsTests`, `TeaP4BustersTests`, `TeaBossTests`), `...HelperBudgetTests`, `...SecondRunTests` and
  `...ChatTests`. The human suite (`TeaP4PerfectAlexanderAlphaLpduHumanTests`, on `TeaP4PerfectAlexanderHuman.Alpha.cs`)
  seats a human from the first frame of a start at Alpha who reads only what a player sees (its tether, the rows cast
  at its projection, the orders' shows, the safe clone's tell, the crosses' shows, his warp out, the busters' bar and
  hits) and sets off at the strat's beats and up to 0.5 s later, the safe clone and the orders by turns; under each
  Motion it walks in and back. Nobody may die: every seat in every role at either pace; a yalm toward each rule's edge;
  a tank playing the busters another way the rules allow (an off tank a yalm farther from the main tank or north of its
  share spot, stepping back a second or 2.5 s late, Provoking 2 s late, after the first hit or never, never sharing; a
  main tank a yalm west or south; either tank on another job, or pressing nothing with "Require tank mitigation" off or
  its actions not resolved); every seat playing the Final Word on into alpha. Each loss is its own test and says who
  dies of what: an Assault in the Shared Sentence's clump or the Shared Sentence in the Assaults', a nothing or the
  defamation left on its uptime spot, the defamation on the party's point or before another clone, an Assault on the
  other side, a walk in under #2 Motion that stays, each order broken, an off tank that never steps back or steps back
  3 s late, a tank that presses nothing, a main tank with one short cooldown (at the second hit), an off tank
  Provoking after the first hit and never stepping back, a non-tank on the main tank.

## TEA P4: beta
The part `Beta`, on its own clock t = P - 131.8, to 75.0 (`FateCalibrationBetaIntoTheReturn`):
- 2.0 Fate Projection beta, facing south; 8.08 the slots to 0x00800040; 8.12 each living seat's projection on its
  player, tethered and shown, with his model state 4; 8.17 the clones shown on alpha's bearings; 10.13 Fate Calibration
  beta (35 s bar); 11.17 the projections walk to a south huddle (`BetaHuddle`), 15.19 to their roles' spots
  (`BetaRoleSpot`, mirrored east to west with the north clone on 337.5), and from 20.20 the light ones to the light
  beacon's spot and the dark ones straight away from the dark beacon's out to r 19, each stopping at its show; 32.25
  the beacons step 5.5 y in (all measured on the user's pulls); 20.16 the futures between projections, each from the dark one (House Arrest, tether 28, between the
  shorts'; Restraining Order, 29, between the longs'), and each projection's colour for 4 s (2195, 0x84 light, 0x85
  dark, a beacon's as its colour's followers': nothing on a projection marks a beacon but its standing still; read by
  hand off the two betas in the user's logs, where the game sends it in the status-list line (38) alone, which the
  report doesn't parse, 10.0 s into Fate Calibration beta's bar with the futures' tethers, from E0000000, 4.00 s, on all
  eight projections of both pulls); the shown resolves, the dark long's 22.40 (UNVERIFIED:
  22.02 to 22.41 on three pulls), the dark short's 23.25, the light pair's 23.30; 24.37 the shown Shared Sentence; 25.27
  the shown J Jumps, each clone but the north one stood 18.99 y across the middle from its bearing (UNVERIFIED wherever
  the projections stand); 30.77 the shown Optical Sight
  from the north clone; 32.87 the shown Reprobations on the beacons' projections (the stack's shown row, 18595,
  UNVERIFIED: the game data's reading, only the spread's was seen); the projections leave in five groups, each group's
  tethers first: the dark long's 32.87 (UNVERIFIED: 32.36 to 32.88; the report's DIFFERS, the literal kept inside the
  pulls' bounds as recommended, the user's to take), the two pairs' others 33.69, the light Shared Sentence's 34.91, the
  dark nothing's 36.14, the beacons' 42.93; 36.32 the shown Radiant Sacrament from its clone's shown landing; 41.33 the
  clones out, back on their bearings at 45.13 and in at 45.26; 46.25 the slots back and 46.29 his model state 0; 48.22
  he warps out; 50.19 the march ordained (the Final Word's, on beta's beacons) with House Arrest (1123) and Restraining
  Order (1124) on the pairs, tethered from the light member, off the living at 57.21 (UNVERIFIED that the tethers go
  with the statuses); 57.30 the Plaints judged; 58.29 the J Jumps; 62.31 Optical Sight's visual from the north clone;
  64.41 the Reprobations; 69.31 Radiant Sacrament; 73.32 the clones out; 74.31 he warps in, on the off tank; 75.0 the
  end.
- Roles (`TeaP4BetaRole`): the two beacons, the two pairs (light long and dark long, light short and dark short), the
  light Shared Sentence and the dark nothing. The light four march on the light beacon, the dark four on the dark one.
- Rules, each judging where everyone stands at its moment and sparing a tank under its invulnerability, the march's
  excepted (UNVERIFIED for the Plaints, the J Jumps and Radiant Sacrament, TEA's rule for a hit nobody was seen to take
  so):
  - the march's are the Final Word's;
  - the Plaints are `TeaPlaints`': House Arrest kills both beyond 5 y (`HouseArrestPulledApart`; UNVERIFIED: pairs lived
    up to 3.79 y and died from 5.45 y), Restraining Order both within 30 y (`RestrainingOrderHeldTooClose`; UNVERIFIED:
    pairs died at 9.37 y and lived from 32.17 y), the Shared Sentence its 4 y with fewer than three in it (UNVERIFIED,
    as alpha's); a pair member fallen before is judged where it fell (UNVERIFIED for P4: one House Arrest survivor
    4.0 y from where its partner fell died, the report's DIFFERS, kept as the family's rule until a second sighting by
    the user's answer, B-D9 C, 2026-12-05); one Surety a pair, from a helper on its first living member, naming both;
  - each jumper reads the farthest living player as its J Jump goes out (the earlier seat of two; UNVERIFIED when: the
    one double landing seen came down where its player stood 0 to 0.33 s before), is turned to it 0.1 s ahead, leaps
    onto it and stands there at once, where the fight's clones slide onto their landings over about 0.9 to 1.1 s (kept
    so by the user's answer 4, the look an in-game check owed): two landings on one kill it (`TwoJJumpsOnOne`), anyone
    else within a landing's 10 y dies (`CaughtInAJJump`, UNVERIFIED), a single landing kills a carrier of 695, which
    Solidarity leaves (`JJumpOnAVulnerable`, UNVERIFIED), the deaths shown 1.18 s after the landing; every landing is
    decided at once, and each leaves 695 for 4.96 s, only shown (nothing reads it before it runs out);
    a tank its invulnerability spares there is thrown 30 y at 30 y/s straight away from the landing, a human short of
    its own anti-knockback (`TeaParty.Thrown`), the rim deciding (UNVERIFIED; the Stun is not played);
  - the Reprobations are the Final Word's, a spread on every living player or a stack on each beacon;
  - Radiant Sacrament kills everyone more than 8 y from its clone's centre (`OutsideRadiantSacrament`, UNVERIFIED: one
    source's 8, nobody seen between 4.42 and 24.80 y).
- Rows: per seat its role in beta, Optical Sight (Auto, Spread, Stack) and Radiant Sacrament (Auto, West, South, East,
  the side the strat lands it on); tests pin the dealing (`BetaOrderPin`), the north clone (`BetaNorthClone`) and the
  jumper (`BetaRadiantJumper`).
- The strat (`TeaP4PerfectAlexanderLpduAi.Beta.cs`, the toolbox's steps 11 to 17 on the sim's waymarks), on t, gives
  no order from 48.19 to a frame after the push ends: 24.8 each seat to its spot before the march (the light beacon on
  the dot (-6.90, -15.80); the dark beacon (13.80, -0.10) with its three 3.4 to 3.8 y round it, unjittered; the light
  three about 22 y from the dot, jitter 0.3); 47.9 the dark followers hung off a human dark beacon off its spot, the
  light ones off a human light beacon within 2 y of the dot; 55.39 the baiters (dark nothing west, dark long south, out
  to 30.6 y from the light long where it stands, at most r 18.8, dark beacon east); 58.59 the spreads (the middle to a
  healer that baits nothing, H2 first, traded with the light short; jitter 0.15) or the stacks (light (-2.9, -14.9),
  dark (0.2, 0.1)); from 58.59 to 63.39, every 0.25 s, sending from 59.34, a stack's bots onto a human beacon that has
  stood still 0.5 s more than 1 y off its stack and 12 y or more from the other, again when it moves more than 1 y, and
  home once it is back within 1 y of its stack spot, sprinting from 20 y; 64.61 the Radiant point, a yalm in from where
  the jumper landed (at most r 16.5, jitter 1.5, sprinting from 20 y); 69.81 the uptime layout. The dark long stands
  3.80 y from the dark beacon, 0.35 y inside the march's 4.15 y reach (the dark short and the dark nothing 0.75 y): the
  spot is LPDU's, kept by the user's answer (B-D10 A, 2026-12-05) rather than moved in, so a human dark long that
  drifts more than 0.35 y outward is struck.
- UNVERIFIED picks: every spot and bait above, the trade for the middle, the follows' and looks' distances and times,
  and every move's time and jitter.
- Tests: `TeaP4PerfectAlexanderBetaTests` (each rule on the stage, one mistake at a time), `...BetaStateTests`,
  `...BetaLpduAiTests`, `...BetaLpduMarginTests`, the pieces' (`TeaP4ProjectionsTests`' beta and clones cases,
  `TeaPlaintsTests`), `...HelperBudgetTests`, `...SecondRunTests` and `...ChatTests`. The human suite
  (`TeaP4PerfectAlexanderBetaLpduHumanTests`, on `TeaP4PerfectAlexanderHuman.Beta.cs`) seats a human from the first
  frame of a start at Beta that reads only what a player sees (the tethers, the shown rows, its own futures, his warp
  out, the landings, the Reprobations and Radiant Sacrament going out) and sets off at the strat's beats and up to
  0.5 s later, walking or sprinting, and sprinting a Radiant walk of 20 y whatever its pace; its roles are the toolbox's
  deal unless a case names another. Nobody may die: every role at either pace; both sides of the middle's trade, and the
  healer the middle names taking it; where the rules leave room (a beacon a yalm off its spot, the dark beacon at the
  east wall before the march or staying on waymark 2 for the jumps, a light follower a yalm off, the dark nothing 0.6 y,
  the dark long 0.3 y (0.5 y on 135), the dark short 0.3 y, a baiter a yalm in or 2 y along its wall, the dark long
  baiting after the Plaints or never, the dark short or the light Shared Sentence in the other colour's stack, a beacon
  standing still for its stack, leaving for it up to 1.5 s late or stepping 4 y off and back, the light beacon up to 2 y
  south of the dot, the dark beacon a quarter second late to Radiant Sacrament); every Radiant walk however far; every
  seat from the start into beta. Each loss is its own test and says who dies of what: a follower or a beacon off its
  spot (pushed past the rim, marched into its beacon, struck, or House Arrest pulled apart, two J Jumps then left on a
  baiter), a dark nothing walking into the middle instead of baiting, a pair member leaving as the march ends, the
  middle's healer on its own spread spot, a light beacon in the dark stack, the light Shared Sentence on the light
  stack's spot in a spread, and the Radiant walk to the wrong side, never or half a second late.

## TEA P4: Judgment and the Prison
Two parts read on the user's one clear (Dec 2026), every value of them UNVERIFIED beyond it. `TeaP4Judgment` and
`TeaP4Prison` (`TeaP4Judgment.cs`) play them; the scenario's `TheBustersAndBothJudgments` and `TemporalPrisonIntoTheEnrage`
read as their timelines.
- Judgment (t = P - 206.8): Ordained Capital Punishment 4.69 and Punishment 11.89, the second busters (`BusterDuty(2)`:
  the off tank steps out to (9.7, -1.2) and takes both under its invulnerability, the main tank Provokes at P 218.5);
  Almighty Judgment 24.06; its Irresistible Grace 14.19 s into it (`GraceAfterAJudgment`); the third busters 50.38 and
  57.58 (`BusterDuty(3)`: the main tank under its invulnerability, the off tank Provoking at P 264.3, so he holds the
  off tank into the prison); slot 6 to 0x00020001 at 69.25 (`P4MapEffect.AheadOfTheSecondJudgment`, the clear alone;
  it holds to the run's end; a later start at the Prison sets it at 0, in the scenario's `Run`); the second Judgment 69.83
  and its Grace; 18581 at 96.20; the part ends at 96.79.
- Almighty Judgment: a 5 x 5 grid of squares 8 y apart round the middle, split into three fixed waves
  (`P4Geometry.AlmightyJudgmentWaves`, as the clear's helpers cast them). Each Judgment telegraphs its waves 6.12, 8.09
  and 10.10 s into its bar from helpers on their squares (the sheet's 1.5 s circles) and sets them off in the same order
  14.13, 16.14 and 18.15 s in: whoever stands within 6 y of a square of the wave going off dies
  (`CaughtInAlmightyJudgment`), short of a tank's invulnerability. The order is a rotation of the three; the State rolls
  each Judgment's first (the clear showed two, P then R). No square of a wave lies within another wave's circle, so a
  square's middle is safe but from its own wave.
- Irresistible Grace: cast at the first living seat of the State's Grace order (a shuffle of the non-tanks; UNVERIFIED
  that it never takes a tank) and shared by everyone within 6 y of the target as it lands; fewer than five
  (`P4Rules.GraceNeedsAtLeast`, UNVERIFIED) and they all die (`TooFewInGrace`). Nobody outside it is hurt.
- The Prison (t = P - 303.59), played to the enrage's end (the user's ask; he falls on the clear, where the party's
  damage brings him down, but no health is played): Temporal Interference 2.0; the arena's eight clocks ready (413:
  0x10, 0x20, clock1_on2) at 7.01; his model state 4 at 8.13; Temporal Prison 10.14, its whole 41.7 s bar, whose release
  harms nobody. From 12.02 one jail lights every 5 s (0x400, 0x840) in the order the zone spawns the arena's clocks
  (`P4Geometry.JailSpots`, 12 y out): north-east first, then clockwise round to north (the user's word and the guides').
  8 s after it lights a jail shuts (0x1000, 0x2000), the eighth 43.26 s after the cast as the enrage lands, on every
  free living player within 3 y of its spot (`JailReach`, UNVERIFIED), who stops and takes Temporal Displacement (2165)
  and the jail's look (2056, param 0x86). A jail that shuts on nobody wipes the party (`AJailWasLeftEmpty`; UNVERIFIED,
  the guides' word that the fight resets there; nobody was seen to leave one empty). He never falls, and the run ends
  at 65.5, after the last jail's beats.
- Measured on the enrage wipes in public clears and the PC's files (Dec 2026): the jails' order is the arena objects'
  spawn order (layouts 0x7C86C6 north-east to 0x7C86CE north); the first lights 1.88 s after the cast and each next
  about 5 s on (UNVERIFIED past the fourth); the players stood on 12 y floor spots, and the eighth took two at north.
- The strat: the box 3-to-1 dodge (`TheJudgmentsSquares`), as the user's clear played it. The box is the middle, east,
  south and south-east squares; each first wave holds one of them beside one of the third wave's, and everyone starts
  on that third-wave square, walking there 1.5 s after the first wave's telegraph shows; steps onto the first-wave
  square 0.05 s after the first wave goes off, where the second and third waves can't reach and Grace is stacked; and
  goes back to the uptime layout 0.3 s after Grace lands. So first wave 0 is south-east to south, 1 south to the middle
  (the clear's two, both from the south square's side), and 2 east to south-east (unseen). On the clear the party left
  the south square between about 7.5 and 12 s into the first bar and stood on the start through the first wave.
  It was a 2-to-1 from the second wave's square nearest (0, 4) until Dec 2026, which started wave 1 from the north. In
  the prison each seat of the plan's `JailOrder` (H2, H1, OT, MT, R1, R2, M2, M1, LPDU's order, the user's word)
  walks into its jail 0.5 s after it lights (`EachIntoItsJailAsItLights`). `TeaP4PerfectAlexanderJudgmentTests`
  holds the grid, every pair of first waves with bots alone, a human left on the uptime layout, a Grace target alone
  and one with the bots, slot 6 ahead of the second Judgment, and the prison: each jail shutting on its seat and the
  last as the enrage lands with nobody dead and him standing, a jail taking whoever stands in it, an empty jail wiping
  the party, and the jails lighting and standing clockwise from north-east round to north.

## TEA P4: handovers, the gate and what is owed
- `TeaP4PerfectAlexanderHandoverTests` holds each part's end against the next part's start: the Final Word's at 58.79
  (him on the main tank, no Final Word or Ordained status, the uptime layout) against a start at Alpha read at 0.05;
  alpha's at 74.91 against what beta's start puts in place (him in the middle, targetable, listed, on the off tank; the
  main tank's 695 with 23.08 s left; the clones hidden on alpha's bearings; the slots back and his model state
  0; no projection, tether or Plaint; 18581 cast; the uptime layout) and a run from Alpha against a start at Beta at
  0.05; beta's at 74.95 against what judgment's start will need (him in the middle on the off tank, no clone drawn,
  Enigma Codex alone, nothing standing, the uptime layout). It pins five seeds' runs from the start, from Alpha and from
  Beta as each part was built (the rolls, both streams' next draws and five seats, beta's at 64.3): a change meant to
  alter a part retakes its rows.
- Change a part's bot movement only with its `LpduAiTests`, `LpduMarginTests` and human suite green, and the handover
  rows retaken where a change means to move them. Change a rule, a roll or a press only with the strat-free tests green:
  the part's scenario tests on the stage, the pieces' (`TeaP4FinalWordTests`, `TeaP4OrdainedTests`,
  `TeaP4OpticalSightTests`, `TeaP4ProjectionsTests`, `TeaP4BustersTests`, `TeaP4ActionsTests`), the State's,
  `...PlanTests`, `...SecondRunTests` and `...HelperBudgetTests`; a change to a shared piece also needs its own tests
  and the users' named above, and `TeaPullLogReportTests` with P4's report tests (`TeaP4*PullLogsTests`,
  `TeaP4FightTests`), which fail when an edit drops a line a finding reads.
- The gate's buckets are `tea-p4-finalword-human`, `tea-p4-alpha-human`, `tea-p4-beta-human` and `tea-p4` (every other
  `TeaP4` class); `-Phase TeaP4` runs them with the catalog-wide cases for the scenario. The soak filter is
  `FullyQualifiedName~ScenarioCatalogTests&Name~Perfect&Name~Alexander`.
- In-game checks owed: the probe session (`tea-p4/build/probe_session.md`, on the `tea-p4-probe` branch, not played
  yet) for the march under the shown Ordained statuses (that the client walks the player 20 y by itself or the push
  takes over, holds its keys and gives control back with no snap back; the bots walking at 5 y/s with the walk
  flag drawn walking, not sliding; the human's forced approach to the unseen mark drawn as a walk, its pace and where
  it stops), the projections' death as they leave, the first Final
  Word order's bar and kept cast (the user saw neither in 0.5.2.2; headless sends it as the second), his model and ring through both targetable paths, his and the
  clones' warps (the leap read as a jump or a blink), the projections drawn with and without the codex and their
  colours, the markers and bars, and the floor and weather (108's look against the fight's, 132 beside it in the debug
  menu's weather lab, and the clocks started); then, in a real run, in the fight's order: the Final Word's
  icons and whether a timer shows, the orders' bars and the kept and failed casts from a helper under his name,
  Motion and Stillness as a player plays them (a walk, a jump, a hard cast, an instant, an auto-attack, a channel), a
  dark follower on its beacon's model, Divine Retribution at a follower that broke its rule, the Reprobations and
  Faithlessness; him turning south for each Fate Projection and keeping it, the projections and clones drawn, the
  crosses' borrowed omens and each Sacrament's release, the Plaints' flytext on everyone they catch; Ordained Capital
  Punishment's bar and its three hits round his target, and a human tank's own cooldown carrying it through them with
  the module on; Ordained Punishment's bar and hit, and its 695 on the main tank 1.16 s later, showing 30 s; the
  futures' tethers between projections, the shown rows (the resolves, the J Jumps moving the clones, the shown Optical
  Sight and Radiant Sacrament, the stack's shown Reprobation), the projections leaving in their groups; House Arrest
  and Restraining Order (1123, 1124) on the players from beta's Ordain with their tethers from the light member, and
  both gone at 57.21; the real J Jumps landing on the farthest living players, their 695, the throw of a human tank its
  invulnerability spares with no Stun played, and each clone standing where it landed (a slide onto it, as the fight's
  clones move, is the user's answer 4's look); Radiant Sacrament's donut, his warp in facing the off tank; Enigma Codex
  on the party list with no timer, him on the enemy list only while targetable, the off tank's Provoke moving him about
  0.4 s after the press; and the bots' knot, the light beacon's sprint, the dark followers stepping to a player's dark
  beacon, the wait, the stacks and spreads. NoirMech 0.5.2.2 ships before any of these, which stay owed after it.
  Judgment and the prison's own: the waves' telegraphs and hits from helpers on their squares, Grace's bar and stack,
  the jails lighting on the arena's objects clockwise from north-east and shutting on whoever stands in one, its look
  (2056, 0x86) and Temporal Displacement holding a player, his model state, and the enrage's whole bar and release with
  the party jailed.

## TEA P3 Wormhole
Upstream's `Scenarios/Tea/P3Wormhole/`, "Wormhole", in upstream's `TeaZone.P3` phase (Beyond Time, BGM 725 from
115.2 s): from 1 s before Alexander Prime's Wormhole Formation through the Enumerations, with upstream's Limit Cut
numbers, Cruise Chaser's warps and knockbacks an Arm's Length or Surecast status stops (`ai.Kbi` for bots).
Multiplayer, no solo. NoirMech keeps it as upstream has it but for the strats, and plays the same Wormhole as a part of
Alexander Prime (below), which is the whole phase and whose Start from offers Wormhole: so this one is off the menu
(the user's ask, 2026-12-10, and again on 2026-12-15 once Start from offered it, after its return on 2026-12-12), its
files and tests kept, run through the catalog-less `ScenarioRun`, as upstream's I1 Limit Cut's are.
- Two strats. `TeaP3WormholeLpduAi`, EU `[LPDU] Light PF`, is first, so it is the default; upstream's NAUR
  (`TeaP3WormholeAi`) is index 1 with `Group => "NA"`, and upstream's `TeaP3WormholeScenarioTests` pass
  `NaStrat = 1`. The index goes to multiplayer peers, so both sides need the same build.
- The LPDU strat is NAUR's moves and spots, which match LPDU's Onyxia everywhere but the Enumerations, with the
  Enumerations taken by LPDU's priority: marked M1 or R1 east beside the tanks, marked M2 or R2 west beside the
  healers, and of two marked on one side the melee goes to the other; the unmarked DPS wait north as NAUR has them.
  At 46.0 the east ring is (4.4, -0.3) with the tanks at (5.2, 0.5) and (5.2, -1.1), the west (-5.2, -0.3) with the
  healers at (-6.0, 0.5) and (-6.0, -1.1), the unmarked at (0, -6) and (-0.8, -7.4). NAUR sends a lone marked melee
  east, so the two part only when M1 and R1, or M2 and R1, are marked: there a human playing LPDU's priority among
  NAUR's bots shares a ring with the other marked, and the Enumerations kill.
- Upstream's I1 Limit Cut (phase I1, strat "1256") stays off the menu: NoirMech's P1 Limit Cut plays the same
  intermission on its own clock, and listing both would only confuse. Its files and tests stay.
- Change bot movement only with `TeaP3WormholeLpduAiTests` (the order, the priority on every marked pair and layout,
  every seat frame by frame against NAUR's, bots alone on every pair, layout and seat) and
  `TeaP3WormholeLpduHumanTests` (a human in every DPS seat, from the Enumeration markers on, taking its spot by LPDU's
  priority on every pair, layout and reaction time loses nobody) green. No human test plays a tank or a healer seat,
  or any seat before the markers: the tanks' and healers' spots and every move before 46.0 are NAUR's, held only by
  the frame-by-frame comparison and the bots-alone sweep. The human suite is the gate's `tea-p3-wormhole-human`
  bucket; the strat's other tests run in the rest.

## TEA P3 Alexander Prime
`Scenarios/Tea/P3AlexanderPrime/`, "Alexander Prime", listed after BJCC and before Perfect Alexander, in upstream's `TeaZone.P3`
phase (Beyond Time; P3's music from the thaw, a later start playing it from where the fight's clock stands then): the
phase from Temporal Stasis, cast as Brute Justice and Cruise Chaser have fallen, to Divine Judgment's last blow after
Alexander Prime's fall. Ids and tunables are in `TeaP3Constants.cs`, which takes from upstream's `TeaConstants` what it
names, the rows in `TeaP3Actions.cs`, and `TeaP3AlexanderPrime` (`TeaP3Mechanics.cs`) plays the three bosses and every
attack, each mechanic a piece of its own. What nobody has measured is UNVERIFIED there, with the bounds known, to be
tuned in that one place. One strat, EU `[LPDU] Light PF` (`TeaP3AlexanderPrimeLpduAi`, `partial`, a file a part);
party-only, no solo or multiplayer. Upstream's "Wormhole" scenario is off the menu: this one plays it as a part.
- The fight's clock S runs from Temporal Stasis's cast. The phase is in parts (`TeaP3AlexanderPrimeParts`: Stasis 10,
  Inception 20, Wormhole 30, Judgment 40), each on its own clock from its start: Stasis at S -2.0, Inception at S 40.03,
  Wormhole at S 132.45 (upstream Wormhole's own clock w, so w = S - 132.45) and Judgment at S 185.17 (j = S - 185.17).
  A run plays from Start from (Start from), Stasis by default, through Judgment, and ends at the last blow, 270.35 s into
  a whole run. An earlier end is the internal `Parts` pin's alone, a headless run's, never shown, serialized or kept, as
  P2's and P4's are. A later start puts what the part finds in place (him on the target the last Provoke before it left him, the main
  tank at Inception and Judgment, the off tank at Wormhole; Enigma Codex from Wormhole on), and the strat's own `Run`
  stands the party on its spots.
- Script and check, as TEA's other phases: no enmity is played, and no health but the True Heart's shatters (below). The
  bosses fall on the timeline, his auto-attacks only show (`TeaP3AutoAttacks`, retuned to public clears, Dec 2026: every
  3.03 s while he reaches his target, none sooner than 2.0 s after an action of his own lands and none between a set's
  Divine Spears; after the Stasis's warp-in none until his first action, 1.16 s after Inception's and 0.67 s after
  Wormhole's; none from Inception Formation, Wormhole Formation or Summon Alexander until he next turns targetable), no
  boss walks (`P3Rules.NoWalk`), and
  a Provoke takes him 0.38 s after the press (UNVERIFIED: P2's). A mistake kills by the fight's own rule as the fight
  decides it, with the reason; Wormhole's are upstream's Wormhole's. Divine Judgment's own enrage is not played: he
  always falls before it. No run talks the player through the fight (`TeaP3AlexanderPrimeChatTests`).
- Stasis (`TemporalStasisIntoTheFirstHeat`, t = S + 2): 1.7 the futures on their pairs (House Arrest, Restraining Order,
  the two Aggravated Assaults); 2.0 Temporal Stasis; 4.0 the robots show 6 y out, Brute Justice west or east, both facing
  south as he does (the user's word; the clears show them so); 10.0 the weather
  and the track turn (UNVERIFIED that the weather turns with the track); 11.09 time stands still for 8.98 s, to 20.07
  (Temporal Displacement on everyone), the weather and P3's music coming back at the thaw; 13.1 the Plaints judged; Cruise Chaser's Alpha Swords at 15.1, 16.1 and 17.2 and Brute Justice's
  Flarethrowers at 15.2 and 17.4; 19.0 the robots leave and he warps out; 21.25 he warps in on the main tank; 26.46
  Chastening Heat; the Divine Spears 34.62, 36.71 and 38.81 (`TeaP3Stasis`, `TeaP3Busters`). Each cone goes at its
  boss's closest living player it has not fired at, turned to it as it goes out, leaving what it leaves on everyone it
  covers and killing only whom it finds still carrying a cone's or Severity's vulnerability (upstream's rule that a second
  hit kills, UNVERIFIED; that a player caught beside the bait carrying nothing lives is the user's pick, most such
  living in the logs, not all); nobody can step once time stands still, and what a cone or a Plaint leaves runs its full
  time from the thaw. Chastening Heat is a tank buster shared round its target (`TeaTankShare`) leaving Magic
  Vulnerability Up on each tank in it, 0.8 s after its action; each spear, a cone at his target, kills a non-tank and a tank still carrying that
  vulnerability, short of an invulnerability: the tank that took the Heat hands him over or takes the spears under its
  invulnerability.
- Inception (`InceptionIntoTheSecondHeat`, t = S - 40.03): 2.0 Inception Formation; 8.98 he warps out; 11.22 the layout
  (him north or south on the rim, Brute Justice west and Cruise Chaser east, Shanoa across from him); 13.41 the four
  Plasmaspheres, tethered to their players 13.67 to 20.11, making for them from 19.27 and shrinking at 21.18, 23.17,
  25.17 and 27.17, the rest bursting at 32.32 (`TeaP3Plasmaspheres`: whoever living comes within reach of one sets it
  off; its 6 y blast is its player's, a tank buster before its first shrink, and kills anyone else in it; two blasts
  within 12 y set off Electromagnetic Burst once a run, killing the two who set them off; a zone only slows; an orb
  never set off bursts and kills its player); 21.18 the crystals' markers on four, dropped at 26.23; 26.88 the True
  Heart shows across from him and walks at him from 31.77, shattering on its steps every crystal within reach
  (`TeaP3TrueHeart`: a dropping crystal's 5 y kills anyone else in it; each shatter hits everyone, harder the closer,
  and a player's shatters add up against its hit points at the fight's item level, `P3Rules.HitPoints`, a non-tank
  dying past them and a tank only short of mitigation, asked through `TeaParty.ShortOfMitigation` as P2's mines are;
  a crystal touching another's zone, his hitbox or his Sacrament spot goes off on its own, harder; four shatters turn
  the heart gold and it flies to his Sacrament spot at 49.77 and gives everyone Enigma Codex 0.8 s after its gift at
  53.17, short of four it
  powers him up and his Plaints kill); Brute Justice's Flarethrowers at 37.59, 39.61 and 41.63; 44.06 the Plaints dealt
  with Inception's bar and judged at 57.15 (`TeaP3Inception`, through `TeaPlaints`); 57.45 Sacrament's cross from where
  he stands; 62.50 Super Jump on the player farthest from Brute Justice as its bar ends, killing everyone else within
  10 y; Cruise Chaser's Alpha Swords from the middle at 63.46, 64.53 and 65.60 (each
  striking whoever it covers and killing whom it finds still burnt or struck, by the user's pick for the Stasis's cones,
  as each Flarethrower burns whoever it covers and kills whom it finds still burnt or magically vulnerable); 68.67 he shows in the middle and the
  robots go; 73.89 Chastening Heat; the spears 84.05, 86.15 and 88.25.
- Wormhole (`WormholeIntoTheEnumerations`, w): upstream's Wormhole scenario's timeline and rules, played by
  `TeaP3Wormhole` on the run's own Alexander Prime and robots through upstream's `TeaActions` and `LimitCut`: Wormhole
  Formation at 1.00, the numbers 17.25, the chakrams 17.54, Super Jump 26.70, the ray 28.79 to 34.01, Repentances 31.30,
  35.54 and 39.77, Incinerating Heat 40.78, the Enumeration markers 45.31 and the Enumerations 50.44. Where upstream picks
  at random as the fight plays (a chakram's aim, Incinerating Heat's target, a dead number's hit), it takes the first
  living seat of an order the State rolled.
- Judgment (`MegaHolyIntoDivineJudgment`, j; `TeaP3DivineJudgment`): the gauge full from the part's start; Mega Holy
  2.00 and 9.14; Time of Judgment 19.56 and Summon Alexander 19.65; 26.64 his warp starts, him still targetable;
  28.84 the add phase's layout and J Storm, he north and untargetable, invincible while Brute Justice stands,
  Brute Justice south-west and Cruise Chaser south-east, each tethered to him; 30.09 Divine Judgment's bar; J Waves every
  3.03 s from 34.09 to 46.21, stacking Brute Justice's Damage Up (only shown); Cruise Chaser falls 42.59, Brute Justice
  48.49 and he 67.59, the countdown 68.47 to 77.40, and the last blow at 83.18. When each falls is the party's doing,
  cut short by the user's ask (2026-12-10) to about half of what the slowest clear upstream measured took: Cruise
  Chaser and he each fall as his enrage's bar is half done (Eternal Darkness, 25 s, and Divine Judgment, 75 s), Brute
  Justice at half the time he took. Divine Judgment's bar is only shown (`SimCast.NativeCast`, not an `EnemyAction`):
  the engine leaves a cancelled cast's release queued, which would hold the run open until the bar's own end, past the
  last blow. The last blow kills everyone no tank's limit break 3 carries through, short of a tank's
  invulnerability, its status up 1.0 s (`P3Duration.TankLimitBreak3TakesHold`, UNVERIFIED: TOP P6's pick) as the blow
  lands, deaths shown 0.18 s later. `TeaPresses.TankLimitBreak3` presses one for a seat (the job's own, from the gauge),
  and a human's heard press covers the party with its status (8 s, upstream's) with "Resolve your own actions" on or off
  and spends the gauge.
- Rolls: the State draws nothing from the run's stream; each part that rolls draws from a fork of its own, each roll
  whether forced or not, so a later start rolls as a run from the start does: `"tea-p3-stasis"` (the futures dealt to
  the supports and the damage dealers, Brute Justice's side), `"tea-p3-inception"` (his side, the orbs' holders, the
  Plaints, the Sacrament spot of eight) and `"tea-p3-wormhole"` (Brute Justice's side and the wormholes' pair, the
  numbers, the Enumerations, the chakrams' and Incinerating Heat's orders, a dead number's hit). The rows are the
  overrides' (`TeaP3AlexanderPrimeStateOverrides`: per seat its Stasis future, Plasmasphere, Inception debuff, Limit Cut
  number and Enumeration; Brute Justice's side in Stasis and Wormhole, his side for Inception, the wormholes), which
  `Validate` checks and `SetupMemory` keeps. The settings window (`TeaP3AlexanderPrimeSettingsWindow`) draws them as
  P4's does, in a section a part: solo, the player's own Stasis debuff, Plasmasphere, Inception debuff, Wormhole number
  and Enumeration beside the shared rows (Brute Justice's side in Stasis and in Wormhole, his side for Inception, the
  wormholes), with an Auto button and the conflicts `Validate` finds; `DrawPerPlayer` draws the per-seat rows for a
  host's session, which the scenario doesn't support. The internal pins: `Parts`,
  `PlayerPressesItsOwnActions`, `StasisDeal`, `OrbHoldersPin`, `RestrainingOrderTankPin`, `InceptionDealPin`,
  `SacramentSpotPin`, `LimitCutNumbersPin`, `EnumerationsPin`.
- One scenario instance plays every run of a session: `Run` replaces the press listener and the piece
  (`TeaP3AlexanderPrimeSecondRunTests`). Every helper cast comes from the zone's 17: four at most at once
  (`TeaP3AlexanderPrimeHelperBudgetTests`).
- The strat (`TeaP3AlexanderPrimePlan` holds what it asks of each seat, which the scripted human reads too):
  - Stasis, from Alninio's guide's board: House Arrest east beside whichever robot stands there, the seats with no future
    west, Restraining Order's support east and its damage dealer west, the Assaults behind Brute Justice; each pair
    north and south of its robot, the support north (4.5, jitter 0.3); the uptime layout at 20.35, once time
    moves again; the main tank holds
    him north and takes the first Heat and its spears under its invulnerability (S 28.5).
  - Inception, written with him north and mirrored when he stands south (jitter 0.15): 13.9 each orb's player beside him
    on the side across from its orb (the two whose orbs spawned west on his right, the two east on his left; the user's
    word) and the four crystal holders in a box across from him by MT, OT, H1, H2, M1, M2, R1, R2 (inner east, outer
    west, outer east, inner west); 20.5, once the orbs make for them, each orb's player onto its red dot on that side,
    18.7 y out (UNVERIFIED: the dots' radius), the one whose orb is nearer the north-east or north-west dot, the other
    the east or west one; 26.4 the crystal holders run north, sprinting; every 0.25 s from 27.5 to 31.5 the two cardinal
    orb holders step north once their orbs went off; 32.1 the off tank to the first flame and the main tank to the
    second (off tank, main tank, then the party: the user's order), and 33.2 the six stack beyond them for the third;
    42.0 the clump; 50.3 each side a
    quarter turn from where the heart flies (the tanks and the Shared Sentence clockwise, the rest counter-clockwise, the
    Restraining Order's pair 33 y apart); 57.6 the healers and the Restraining Order's damage dealer bait the swords from
    the middle, the rest 6 y east of Cruise Chaser, the off tank Super Jump at the east wall; the off tank Provokes for
    the second Heat (S 109.0) and takes the spears under its invulnerability (S 120.0).
  - Wormhole: NAUR's moves and `arrivalTime`s, as upstream's strat has them, with the Enumerations by LPDU's priority
    (`EnumerationSpot`, P3 Wormhole's LPDU rule), and the uptime layout at 51.1 for Judgment.
  - Judgment: the main tank Provokes him back for Mega Holy (S 186.65) from the uptime layout; everyone stacks a yalm round
    a point by Cruise Chaser (26.88), by Brute Justice once Cruise Chaser has fallen (43.09) and under him once Brute
    Justice has (48.99); the main tank presses its limit break 3 at j 78.37, 4.81 s before the last blow.
  - It presses for a seat nobody presses for (`NobodyPressesFor`): the tanks' Provokes, invulnerabilities and limit break
    3; a human on a tank's job presses its own, on another job the run presses for its seat.
  - UNVERIFIED picks, no source fixing them: every spot's distance and every time but Wormhole's (NAUR's), the jitters
    and the press's 4.8 s.
- Tests: the parts' rule tests on `TeaP3AlexanderPrimeStage` (whose header has the timeline), one mistake at a time
  (`TeaP3AlexanderPrimeStasisTests`, `...InceptionTests`, `...WormholeTests`, which play upstream's
  `TeaP3WormholeScenarioTests`' cases on the part at the same times, and `...JudgmentTests`); `...StateTests`;
  the strat's (`...StasisLpduAiTests`, `...InceptionLpduAiTests`, `...InceptionLpduMarginTests`,
  `...JudgmentLpduAiTests`); `...HandoverTests` (each part's end against the next part's start, and seed pins of runs
  from each part: a change meant to alter a part retakes its rows); `...SecondRunTests`, `...HelperBudgetTests` and
  `...ChatTests`. The human suite (`TeaP3AlexanderPrimeLpduHumanTests`, on `TeaP3AlexanderPrimeHuman`) seats a human
  from the first frame of each part (Wormhole's from the Enumeration markers, as P3 Wormhole's suite does) who sets off
  at the strat's beats, on time or up to 0.5 s late, walking or sprinting walks of 10 y and more, presses its own
  Provokes, invulnerabilities and limit break 3, and must set off on every step it meant to take. Nobody may die in
  any seat, nor through the Stasis on into Inception or from the Enumeration markers through Judgment, nor in a whole
  run from them; each loss is its own test and says who dies: a main tank with no invulnerability for the first
  Heat (it, of the first spear), an off tank with none for the second spears (it), an off tank that never Provokes for
  the second Heat (the main tank, of its first spear), a healer on a crystal that never runs (it, of the shatters; a
  tank there loses nobody, no mitigation asked by default), and a Shared Sentence that stays round the middle (it, of
  Solidarity).
- Change a part's bot movement only with its strat tests, the margin suite for Inception and the human suite green, and
  the handover rows retaken where a change means to move them. Change a rule, a roll or a press only with the strat-free
  tests green; a change to a shared piece (`TeaPresses`, `TeaTankShare`, `TeaPlaints`, `TeaBoss`, `TeaBossCone`,
  `TeaParty`) also needs its own tests and P1's, P2's and P4's suites green.
- The gate's buckets are `tea-p3-human` and `tea-p3` (every other `TeaP3AlexanderPrime` class); `-Phase TeaP3` runs
  them with Wormhole's and the catalog-wide cases for Alexander Prime (Wormhole, off the menu, has none: no sunny day,
  pause sweep or lint case). The soak filter is
  `FullyQualifiedName~ScenarioCatalogTests&Name~Alexander&Name~Prime`.
- The values above are upstream's reference timeline (its whole P3 before it was trimmed to Wormhole), Alninio's board
  and the Action sheet. The TEA pull-log report measures them (`TeaP3*PullLogs`), and the retune its first run asked for
  is in the pull-log report's P3 bullets.
- In-game checks owed, in the fight's order: the robots and Alexander Prime drawn with their layout ids, the futures'
  icons, time standing still (Temporal Displacement holding the player, the weather and music) and the cones landing in
  it, his warp in; the busters' bars and the spears' cones; Inception's layout with Shanoa, the orbs, their tethers and
  shrinking, the slowing zones, the crystals' markers and drops, the True Heart's walk, its gold flight and Enigma Codex,
  Sacrament's cross, the swords and Super Jump; Wormhole as upstream's plays; Mega Holy, Summon Alexander's layout, the
  tethers, J Storm and the J Waves, the falls, the countdown's battle talk, a human tank's limit break 3 covering the
  party with the module on and off, and the last blow.

## UCoB
Upstream's `Scenarios/Ucob/` (The Unending Coil of Bahamut: its zone, the `P5` phase and the P5 Exaflares drill) with
NoirMech's phases, built one at a time, one scenario per phase and no whole-fight run (the user's picks): P5 first, then
P1, P2, P4 and P3. Released all at once with UWU's, once both fights are built: the full test run on the user's PC (UCoB's
tests, then UWU's, then the gate) and, if all green, the publish.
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

## UCoB P5 Golden Bahamut
`Scenarios/Ucob/P5GoldenBahamut/` in upstream's `UcobZone.P5`: from 40 s after Teraflare, the party already raised by
Phoenix, to the Morn Afah enrage. One strat, EU `[LPDU] Light PF`; party-only, no solo or multiplayer.
- Not played: Teraflare and the raise (the sim can't raise a member), health (he never falls) and enmity (his target is
  the main tank's seat from 4.95 until a Provoke gives it to another). The enrage casts and hits but kills nobody, so a
  run that reaches it is a clear (the user's pick: play on to the enrage).
- Timeline, on the run's clock: Phoenix's Blessing (1436, on everyone, untimed, UNVERIFIED) and the gauge at 3 bars at
  0; targetable 4.95; Morn Afah 5.04, 60.14, 93.48, 143.39 and 194.00; Akh Morn 13.17 (3 hits, shared), 44.64 (4 hits,
  the main tank alone), 107.64 (5, the off tank alone) and 157.57 (6, shared); Exaflares 25.46, 74.31, 124.08 and
  174.90; the enrage 202.10, its first hit with the 10 s bar, a second 2.2 s after it and the rest 1.15 s apart, 7
  after the first in all (UNVERIFIED how many: the public clears end four in). An Akh Morn's second hit lands 2.1 s
  after its first and the rest 1.07 s apart. His auto-attack starts at 21.35 (after the first Akh Morn) and swings
  every 3.04 s. Timed from one clear and held against public FFLogs clears; the hits' 0.6 s damage delay and his
  auto-attack's reach (3.5 y past the two hitboxes) are UNVERIFIED.
- Music: the run starts 31.45 s into BGM 517 (the fight's track since Teraflare's lead-in) and switches to 499 at 3.61
  (`RunInstanceEvents`), as the game's director does.
- Rules: Morn Afah is a 4 y stack round a rolled seat that needs all eight (fewer kills everyone in it). Akh Morn is a
  4 y circle on his target: a non-tank in one dies; a shared one needs both tanks (one alone dies); an alone one needs
  an invulnerability (`MinMit(1)`, checked as every `MinMit` is: the human's alone, with "Require tank mitigation" and
  "Resolve your own actions" on), and an invulnerability's status spares its holder whatever the hit. With the setting
  on (the default) Morn Afah 3 also needs a tank limit break 3 (`MinMit(0.8)`, checked the same way). The Exaflares
  are upstream's drill's lanes and rules (`UcobP5ExaflaresState`), each set on a fork of its own, from its boss cast's
  time.
- The strat: everyone under him in two columns 1.2 y apart, left and right by seat, rows 0.6 y apart by spot number;
  for each Akh Morn its tanks 7 y north, in their columns. The main tank presses its invulnerability at 46.0 and its
  limit break 3 at 96.9 (with the setting on), under him by then ahead of the others, since it roots it for 3.86 s; the off tank Provokes at 101.0 and presses its invulnerability at 108.5.
  The Exaflare dodge holds 14 y back along the lanes (Wall, the default) or on the middle (Middle, upstream's drill's).
  Every spot and time is an UNVERIFIED pick.
- Settings: Exaflare dodge (Wall or Middle) and Morn Afah 3's tank limit break 3 (On or Off). Internal pins for tests:
  each Morn Afah's target, each Exaflare set's direction and lane order.
- `UcobP5GoldenBahamutScenarioTests`: Morn Afah one short or alone, a tank leaving a shared Akh Morn, a non-tank in one,
  a human main tank without and with its invulnerability, an off tank that never Provokes, the Provoke taking him,
  Morn Afah 3 with and without the limit break and with the setting off, an Exaflare, both dodges to the enrage, the
  seats and the preset. The gate's UCoB buckets are `ucob` (every `Ucob*` class) and `catalog-ucob` (the sunny days).
  The soak filter is `FullyQualifiedName~ScenarioCatalogTests&Name~Golden`.
- Start from (`UcobP5GoldenBahamutParts`): the start, and 2 s before the second, third or fourth Exaflare (72.31,
  122.08, 172.90). A later start gives everyone the blessing, puts him up on the main tank (from the third Exaflare the
  strat hands him to the off tank, as its Provoke at 101.0 does), empties the gauge after Morn Afah 3 when its limit break 3 setting is on,
  and plays his track at once. An Exaflare set whose cast falls before the start is neither played nor dodged.
- Upstream's drill: `UcobP5ExaflaresState` takes `bossCast` (default its 3 s) and `UcobP5ExaflaresAi` a hold along
  the lanes (default 0, the middle) and the run's start on the phase's clock (default 0), by which its lane picks are
  scheduled. A release that changes the drill, `UcobZone.cs`, `UcobConstants.cs` or
  `UcobActions.cs` conflicts there.
- In-game checks owed: Bahamut Prime drawn golden with the blessing on the party, Morn Afah's and Akh Morn's bars and
  markers on their targets, a bot's invulnerability and limit break 3 showing, the off tank's Provoke turning him, the
  Exaflare arrows, and the enrage's hits.

## UCoB P1 Twintania
`Scenarios/Ucob/P1Twintania/` in `UcobZone.P1` (weather 2, Twintania's arena, the duty's BGM 173 from the start, as no music change
comes at the pull): from the pull to her third neurolink, where she turns untargetable and leaves. One strat, EU
`[LPDU] Light PF`; party-only, no solo or multiplayer.
- Not played: health (no push: neurolinks come on the game's clock for a party that pushes no threshold early), enmity
  (her target is the main tank's seat until a Provoke gives it to another), the second Plummet at the first neurolink
  (rare in the logs), Aetheric Profusion (the P1 enrage) and the hatches after her third neurolink.
- Timeline, on the run's clock (medians of the user's 2025 pulls): she takes the main tank 0.5, her own Neurolink
  status (627) 2.92, first auto-attack 3.38 then every 3.04 s she isn't animation-locked, on her target within 5 y
  past the two hitboxes; Plummet 6.50; the Fireball marker 10.56; Twister bar 10.63 (twisters drop 1.93 s after it
  starts); the five-man Fireball 15.81; Death Sentence 19.92; neurolink 1 at 26.93 (N1). N1 +8.57 Liquid Hell x5 1.16
  s apart on whoever stands farthest; +14.14 Generate (1 hatch); +20.79 Liquid Hell x5; +28.64 Death Sentence; +36.55
  Generate (1); +40.94 twisters; neurolink 2 at N1+44.87 (N2; the pulls that played those twisters first, where a party
  that pushes her drops it before them). N2 +8.58 Liquid Hell x5; +14.13 Generate (2); +20.54
  the late Fireball marker; +20.75 Liquid Hell x5 on a rolled player (not the main tank or a held hatch); +27.73 the
  six-man Fireball; +32.86 Death Sentence; +40.01 Plummet; +43.85 Generate (2); +48.24 twisters; +55.41 Plummet;
  +57.71 Liquid Hell x5; +63.41 Generate (2); +67.57 untargetable (the oviforms still out vanish, UNVERIFIED);
  neurolink 3 at N2+68.51; she fades 1 s later.
- Pieces: neurolinks (EObj 0x1E88FF where she stands, 3 y, status 344 while inside); twisters (EObj 0x1E8910 under
  each of four rolled players, armed 0.75 s later, gone after 6.85 s untouched (P4's twisters showed 6.8 to 7.2 s); the
  first player within 1.5 y (UNVERIFIED) sets one off: Twister set-off from a helper at it, lethal to the toucher 2.4
  s later, damage to others in it); Liquid Hell (instant on its target, a puddle EObj 0x1E88FE where they stood 1.0 s
  later, 6 y and 15 s (P4's puddles showed 14.8 to 15.3 s). It burns only from 3.1 s after the drop: whoever is in one
  by then, or walks in later, gets Burns (250, 15 s) and dies of its next tick wherever they go, 1.7 s later (0 to 3 s
  in the logs, the server's tick). From 110 Burns in 602 public pulls: none before 3.07 s after a drop, living players
  anywhere in a fresh puddle until then and next to none within 6 y after, the size on the action's sheet row, the
  farthest burn on someone standing still 5.99 y out; all 96 whose Burns ticked died, out of the puddle or not); Generate (an oviform per marked player spawns at her, the marker 0x76 at +0.19, her
  Generate bar on herself at +0.28, the oviform homing from 1.1 s after the bar at 4.1 y/s and setting off on the
  first player within 2.7 y: in a neurolink the oviform's Hatch (8 y) kills anyone it catches outside a neurolink and
  puts Mana Hypersensitivity (1434, 16 s) on the rest, a second hatch on it killing; outside every neurolink a helper
  named Oviform casts Deep Hatch, which wipes (UNVERIFIED that it kills)). Plummet: a 45 degree cone (UNVERIFIED
  angle) on her target, a tank buster; Death Sentence a tank buster putting Slashing Resistance Down II (1272, 34 s)
  on its target, and either on a holder of it kills. Fireball: Stack(5) then Stack(6) on its marked player (marker
  0x75).
- The strat: tanked at neurolink A facing north, B facing east, C facing south, each drag walked 4.46 y past the
  waymark and the tanks set 4.2 y from her once she has stopped (spots follow her, not the waymark); the off tank 65
  to 90 degrees off her cleave, east at C (west once the chased Liquid Hell has puddled its side). The others ring her
  6.5 y out by seat; at each drop of twisters they step off theirs (in at A for the Fireball south of her, out at B
  and C) and the tanks step under her. The physical ranged walks the rim (19 y) for each farthest Liquid Hell, the
  caster the second set at B when the ranged holds the first hatch. Each walk goes clockwise, as the clears on these
  neurolinks do, and the second starts 24 degrees past the first's last puddle, still there. Marked players wait in a
  neurolink, A for a lone hatch or the first of two, B for the second, stepping 2.2 y toward the middle (still inside)
  if twisters drop while they wait; the rest wait 8 y off her to the west, a step further back once the oviforms are
  past, and the off tank 8 y off her to the east, so the chased Liquid Hell's first puddle falls away from the stack
  and from the main tank. They stack north of her for the late Fireball while the chased player loops round the
  outside, west, clear of neurolink A, and is back in the stack about 0.8 s before it, as the guides teach (in six
  public clears he made it in two, and five together lived through it in four, where here it takes six); a chased off
  tank loops east and goes back to her side. Then they ring her west and east for the third Generate, out of the
  oviforms' ways and their hatches' reach. The first Fireball's out healer is a setting (H1 by default).
- Settings: First Fireball out (H1 or H2). Internal pins for tests: each twister set, each Fireball's target, each
  Generate's marked players, the chased Liquid Hell's player.
- `UcobP1TwintaniaScenarioTests`: staying on a twister, a puddle's reach and first second of burning, whoever is chased
  back for the late Fireball, one short of the first Fireball, an
  oviform met outside a neurolink, a bystander caught by a hatch, Plummet on the Death-Sentenced tank, either healer
  out of the first Fireball, and the whole phase in every seat. 1,200 random seeded runs, all seats, passed.
- UNVERIFIED for the user (no log line shows them): the EObjs' Arg2, the twister's touch reach, that a puddle burns
  to its last second (the oldest seen to burn anyone was 12.6 s from its drop), Plummet's angle, the oviforms' targetability and enemy-list entry,
  the autos' damage delay, the weather.
- Start from (`UcobP1TwintaniaParts`): the pull, First neurolink (24.1) and Second neurolink (77.25). A later start
  gives her her Neurolink and the main tank, the last Death Sentence's Slashing Resistance Down II on the tank it hit,
  and from the second neurolink both neurolinks on the floor and the second Generate's players their Mana
  Hypersensitivity, each for what is left of it.
- In-game checks owed: the neurolink, twister and puddle EObjs drawn, the hatch and Fireball markers, Generate's bar
  on her, the oviforms walking and hatching, Deep Hatch's caster named Oviform, her autos, and her fade at the third
  neurolink.

## UCoB P2 Nael deus Darnus
`Scenarios/Ucob/P2Nael/` in `UcobZone.P2` (Twintania's weather 2 and P1's BGM 173 played on 141.45 s in, then Nael's
weather 21 and BGM 199 from 3.12 s before Heavensfall lands, as the director changes the music, with the Dalamud's sword
sinking from Heavensfall's landing, and a wall at 22.5 y): from 6 s before Heavensfall lands to her fall after
the divebombs' last Bahamut's Claw. One strat, EU `[LPDU] Light PF`; party-only, no solo or multiplayer.
- Not played: health (she falls on cue at D + 26, as PF groups push her there), enmity (Dalamud Dive lands on the off
  tank, who held Twintania last, and her target is then the main tank's seat until a Provoke gives it to another),
  Heavensfall's tower soak, the dragons' own deaths and Paralysis as a freeze (it is a status only).
- Timeline, on the run's clock (medians of the user's 2025 pulls): Heavensfall's bar on her at N - 5.09 (N = 6), the
  tower's hit from Ragnarok at N, throwing the party 10 y from the middle; two sets of eight Thermionic Burst cones
  from the middle (bars N + 3.96 and N + 8.09), each on the cardinals and intercardinals or turned off them
  (20/70/110/...), the second the other layout three times in four; Meteor Streams on four players at N + 5.5 and the
  other four at N + 8.6; Dalamud Dive on the off tank N + 11.57, where she stays, about (0, -8); targetable N + 13.55,
  her auto-attack from then every 3.03 s on her target within 5 y past both hitboxes; Bahamut's Claw x5 at N + 13.7,
  50.3, 86.7 and D + 21.9; Bahamut's Favor's bar N + 19.88, Damage Up on her and Nael Geminus N + 23.66; the five
  dragons on five of the eight rim spots (r 23.8) at N + 19.66, untargetable N + 20.81. Quotes at N + 30.98, 59.33 and
  92.66, each naming two moves played 5.1 and 8.2 s after it (quote 1 Dynamo then Chariot or Beam, quote 2 Beam then
  Chariot or Dynamo, quote 3 Raven Dive then Chariot or Dynamo); Thunder on two players at N + 29.9, 55.07, 74.2 and
  101.3, bursting 6.09 s on; Fires at N + 41.9, 57.1, 83.3 and 104.4, their tether 5.12 s ahead; three Iceball
  sequences; Deathstorm at N + 39.7, 69.0 and 105.2, Doom 1.1 s on (6 and 10 s, then 6, 10 and 16 s); Wings of
  Salvation bars N + 39.9 and 44.0, 68.2, 72.3 and 76.5, 104.7, 108.8 and 112.9, landing 3 s on, each patch of light
  0.64 s later; Ravensbeak's bar N + 122.11. The fourth quote at D = N + 131.25 (Meteor Streams on all at D + 14.7 and
  Dalamud Dive on her target at D + 17.7, or Dalamud Dive at D + 14.7 and the Beam at D + 16.9), dive markers at D,
  D + 4.02 and D + 8.02, Cauterize bars at D + 7.3, 11.3 and 15.4 from the dragons clockwise from north in twos, one and
  twos, Hypernova on the farthest player at D + 5.21, 6.77, 8.42 and 9.98, its puddle 1.0 s on; she falls at D + 26, after
  the last Claw's five hits (0.8 s apart, as P4's logs show them).
- Rules (the user's strictest-rule pick): a Thermionic Burst cone (11.25 degrees either side), Iron Chariot (6 y plus
  her hitbox), Lunar Dynamo (from 5 y off her centre out), another's Meteor Stream (4 y), Dalamud Dive (5 y, but its
  tank), another's Raven Dive (3 y), Wings of Salvation as it lands (4 y) and another player's divebomb line (48 x 20 y)
  kill; Thermionic Beam is an 8-player stack; Bahamut's Claw and Ravensbeak on a carrier of Ravensbeak's Piercing
  Resistance Down II kill. Fire and Ice cancel each other (`UcobElements`): a Fireball takes Icebitten off whoever it
  hits and leaves Firescorched on whoever had neither, and kills whoever already had Firescorched; an Iceball the same
  the other way round. Thunderstruck bursts 5 y round its player as it runs out and paralyses whoever else it catches.
  Doom kills as it runs out unless its player walks into a patch of light (1.5 y) first, each patch taking one Doom.
  A Hypernova puddle (5 y) gives Bleeding to whoever walks in and kills if they are still in one a second later.
  Heavensfall's throw into the wall kills. Each death names the fight's rule.
- The quotes print as chat lines (`UcobQuotes`, NpcYell 0x195C to 0x1961, 0x1964 and 0x1965, in the client's
  language) with no speech bubble, the user's pick.
- The strat (`UcobP2NaelLpduAi`, ticked by the scenario): the party stands under her for Heavensfall, takes the cones'
  gaps by seat, then stacks 3.7 y in front of her with the tank she holds 2.95 y in front. The group turns 90 degrees
  round her whenever a Wings of Salvation aims near it, and keeps 4.9 y off every pending one. Dynamo pulls everyone
  within 4 y of her, Chariot sends them 11.5 y out, Raven Dive spreads them 7 y round her, 45 degrees apart. Thunders
  step 4 y out 100 degrees either side and hold, waiting for the Fire first in rounds 2 and 4; Fire 2's target goes
  6 y out behind her alone; a Firescorched player steps out of an in-Fire. Each Doom walks into a patch in timer order
  (the shortest gets the patch nearest it), and every other Doom keeps 2.3 y off the patches and the Wings spots that
  are not its own. The off tank Provokes 0.5 s after Ravensbeak. Divebombs: the first marked player to D, the second to
  2, the third to 3, each holding until its lock; the first stays on the rim until the second Hypernova so the puddles
  land at the bait spots; everyone keeps 5.9 y off a puddle or a pending Hypernova and off every dive line in its last
  3.2 s (by 11.2 y, stepping 0.5 y past it), holding still where a walk could not clear a line before it lands. For the
  fourth quote the strat plans spots off the second dive's lines and the puddles: Meteor spreads at least 6 y from the
  tank and 5.3 y apart (the last baiter keeps its spot), or for the Dalamud Dive a wait 6.3 y from the tank on its
  side of the lines (the last baiter waits on its way back), then the Beam on the tank. Every spot and time is an
  UNVERIFIED pick.
- Settings: each quote's line (Auto, A or B, with the moves named) and the dragons' pattern (`Dragons`, a flags enum
  of rim spots: five ticked, which dragon takes which stays rolled, or none for a random pattern; any other count is a
  `SettingsConflicts` entry, solo too). Per seat (the player's own rows solo, the per-player dialog hosting): Thunder
  (which pair), Doom (round and timer), Fire (which, or None) and dive marker (which, or None). A forced seat trades
  places with whoever the roll put in its slot, and a slot an earlier seat took stays theirs, which the conflicts flag
  (more than two on a Thunder, two on one Doom, Fire or marker, more than four refusing a Fire). A refused Fire goes to
  the next in the roll's order; a forced marker skips the tank she holds as it is dealt, and the rest go down the rolled
  order past every forced seat. Internal pins for tests: the dragons, each Meteor Stream set, the Thunders, Dooms,
  Fires, Iceballs, Wings, Beams, the Raven Dive, the dive marker order and both cone layouts; the dragons', Thunders',
  Dooms' and Fires' pins beat their settings, while forced markers still skip through a pinned marker order.
- `UcobP2NaelScenarioTests`: Heavensfall near the wall, a cone, two in a Meteor Stream, both Dalamud Dives, Dynamo,
  Chariot, one short of the Beam, Raven Dive, an uncleansed Doom, Fire on Firescorched, Ice on Icebitten, Wings, the
  last Claw on the Ravensbeak tank, a divebomb line and a Hypernova puddle, the pinned rolls and the quotes, and the
  whole phase in every seat. 1,400 seeded runs, all seats, passed, and 400 more with random seats forced and half of
  them a forced dragon pattern. `UcobP2NaelStateTests`: each setting dealt, solo and per seat, its conflicts, and the
  dive markers in a run.
- UNVERIFIED for the user (no log line shows them): that a marked player lives through its own Cauterize and the dive's
  ~11 y throw (not played); the lock 5.2 s after each marker; the autos' damage delay; the cones' half-angle (hits stood 12 degrees median off a cone line, misses 14.7 or more); a patch's reach and
  that it lasts until used (one waited 75 s); a puddle's lifetime and Bleeding's second; Hypernova on the farthest
  player; Heavensfall's push (9 to 11 y measured); that Wings, Chariot, Dynamo, Raven Dive and Meteor Stream kill
  (strictest rule; the log can't tell a death from its hit here); Paralysis only marking; the EObjs' Arg2; the weather.
- Start from (`UcobP2NaelParts`): Heavensfall, the first, second and third quote (N + 27.5, 55.0, 90.0) and the
  divebombs (N + 128.0). A later start stands her on her target with Bahamut's Favor's Damage Up, the dragons up on the
  rim and untargetable, after Ravensbeak the off tank holding her and the main tank carrying its vulnerability, a fire
  tether begun before the start for what is left of it, and the Fire and Ice the phase so far left on the party
  (`CarryTheElements`, replaying each landing before the start with its rules). Not carried: a thunder's Paralysis,
  which only marks, and a member's Neurolink, which standing in one gives (the strat's walk there is not replayed).
  The strat puts her dive spot in the State (`DiveSpot`) for a later start's spawn.
- In-game checks owed: the quote chat lines, the cone, Wings and Cauterize omens, the dragons' spawn and rim spots, the
  dive markers and Fire tether, the light patch and Hypernova puddle EObjs, her autos and Claws on the tank, her
  Dalamud Dive landing, the music change, and her fade at the end.

## UCoB P3 Bahamut Prime
`Scenarios/Ucob/P3BahamutPrime/` in `UcobZone.P3` (weather 30 and BGM 238 from the run's start, which the fight turns to
about 4 s before Seventh Umbral Era lands, UNVERIFIED to the second, and P2's wall at 22.5 y): from 5 s before Seventh Umbral Era lands (T = 5.0 on the run's clock) through the transition and the
six trios, Quickmarch (Q = T + 28.45), Blackfire (B = Q + 41.14), Fellruin (F = B + 51.23), Heavensfall (H = F +
52.33), Tenstrike (TS = H + 61.18) and Grand Octet (GO = TS + 56.99); the run ends as the Octet's twisters go
(`OctetEndsAt`). One strat, EU `[LPDU] Light PF`; party-only, no solo or multiplayer.
- Not played: health, the enrage, enmity (he takes the main tank's seat as he turns targetable for the transition,
  Quickmarch and Fellruin and the off tank's for Blackfire, Heavensfall and Tenstrike, until a Provoke gives him to
  another: the off tank's at Q + 37.5, the main tank's at TS + 35; he stays untargetable through the Octet).
- Timeline: the user's pulls (`/mnt/project-files/ucob-plan/p3-findings.md`, Network_2730 archives); the constants in
  the scenario's partials (`.Quickmarch`, `.Blackfire`, `.Fellruin`, `.Heavensfall`, `.Tenstrike`, `.GrandOctet`) carry
  each part's times from its bar. Flare Breath T + 17.20, Q + 28.88, B + 37.85 / 39.95 / 42.05, F + 33.90 and 48.20,
  H + 48.84 / 50.95 / 53.04, TS + 52.84 on his target; Flatten's bar T + 21.31, Q + 32.98, F + 39.04, TS + 45.69;
  Gigaflare's bar B + 22.71, F + 22.55, H + 33.70, TS + 32.58.
- His auto-attacks (9936): every 3.03 s on his target within 5 y past both hitboxes (headless runs have no hitboxes),
  none from a trio's bar until the next stretch, whose first swing lands at once wherever his target stands (T + 11.04,
  Q + 26.77, B + 22.62 on the off tank in its tower, F + 28.56 as Gigaflare lands, H + 33.62, TS + 32.49), none in the
  Octet; a bar holds the next swing back by as long as it runs and 0.3 s more, an instant Flare Breath not at all; a
  swing his target was out of reach for starts the 3.03 s again. `HeSwingsHisAutoAttacksWhenThePullsShowThem` checks
  28 logged swings within 0.1 s.
- Rules: the transition's knockback into the wall, Calamitous Blaze (a human the mitigation check reads needs a tank's
  limit break 3, which the main tank presses at T + 1.0), Flare Breath's cone (45 degrees each side, 25 y) on anyone
  but his target, Flatten; Quickmarch's three dives, twisters, Megaflare's puddles, bursts and stack, Earth Shaker's
  cones (two on one player kill), Tempest Wing on a tether still on a non-tank and its blast round the holder;
  Blackfire's dive (aimed where its player stood as the marker came), Liquid Hell, Thermionic Beam shared by all
  eight, four towers (one left empty brings Megaflare Strike on everyone), Megaflare's stack, Hypernova puddles;
  Fellruin's quote (Raven Dive and Lunar Dynamo in either order, a chat line), Raven Dive on its player, Lunar Dynamo
  (safe within 5 y of Nael), Aetheric Profusion outside a neurolink, Tempest Wing, Meteor Streams.
  Heavensfall: the three on adjacent rim spots in a rolled order; his and Twintania's dives on two players, each aimed
  at its player as its bar starts and following them 0.43 s; twisters; eight towers on 16 slots 22.5 degrees apart
  (Megaflare Strike for an empty one); Ragnarok's knockback (10 y) from the middle into the wall; Megaflare's puddles
  under four; Thermionic Burst's eight pairs of cones from the middle (11.25 degrees each side), the first square to
  Nael, each next 22.5 degrees the rolled way, so every stretch of floor is struck once between H + 26.66 and 31.89;
  three Hypernovas; Twintania's Fireball on a marked player, shared by at least six. Tenstrike: he stays where his
  tank held him, Twintania unseen in the middle casts Generate twice on the same three players (an oviform homing on
  each: set off by anyone in a neurolink it hatches 8 y round them, killing anyone it catches outside a link and anyone
  under the last hatch's 16 s Mana Hypersensitivity; set off outside every link, Deep Hatch kills everyone); eight single
  Meteor Streams a second apart (DPS, healers, tanks); Earth Shakers on four, then on the other four (one on a player
  still under the first set's Earth Resistance Down II kills). Grand Octet: five dragons and the three on the eight rim
  spots; a dive marker on every player: Nael's line aimed where its player stood as it came, the dragons' every 2 s, each
  dragon in turn round the rim from him (clockwise when he stands on an intercardinal, counter-clockwise on a cardinal)
  diving at its player as its bar starts and sparing it, his and hers following their players 1 s; four towers 11 y
  out; Megaflare's markers on a tank, a healer and two DPS, its stack on one, which a human the mitigation check reads
  takes under the main tank's limit break 3 (the gauge is full at GO; "Grand Octet, tank limit break 3" off: nobody
  presses it and the stack is the plain one); twisters under four.
- The strat (`UcobP3BahamutPrimeLpduAi`, ticked by the scenario, one partial per trio): the party stacks on neurolink A
  for the knockback; the main tank holds him from (3.5, 0.9), the party behind at (-5, 0.7). Quickmarch in the dive
  rows by seat 17 y out of the lines, then 13.5 y off the twisters; the marked stack 7 y behind the middle, the healers'
  shakers 20 y out at 272 and 88 degrees, the unmarked DPS's at (0, -15) in his frame; the tanks wait 12 y out at 205
  and 155 and fetch the tethers 2.5 y ahead of their holders. Blackfire: the party walks from the middle toward Nael at
  3.5 y/s while Liquid Hell drops, takes pre-spots (DPS left, supports right), the marked stack 8 y off the middle away
  from Nael, the towers by role (tank 45, healer 135 off Nael, DPS 225 and 315); after the towers the off tank holds him
  with the party at least 75 degrees away (the guides' tank right, party left, else the most room), everyone walking
  round the Hypernova puddles on a 1 y grid (`UcobP3PuddleMap`, a breadth-first search a walker in a blocked cell joins
  at its nearest open neighbour, its paths there as far off a puddle as the bots' steering keeps (Heavensfall's seconds
  are too few for the longer way round, so its map keeps closer); a bot a hair over an edge walks on, one deeper in
  leaves first; a bot keeps to the side of a puddle it set off round, and to the way out of one until that closes or
  another gets a yalm nearer, as picking afresh every frame left bots turning on the spot where two were as near,
  `BotsAmongBlackfiresPuddlesKeepWalking` and `BotsLeaveAPuddleByAWayNoOtherBars`), and from B + 33 to the last breath
  the party neither stands nor walks within 60 degrees of the tank. Where the nearest way out of a puddle that is still
  to land ends in a pocket the puddles shut, a bot sprints on across it to the open side if it can be there in time
  (`WayOn`, `BotsWalkOnRatherThanIntoAPocket`): a healer let out of one together with the off tank is still beside it at
  the first breath. The off tank holds him from beside him as soon as a spot there is open, not from where it stood.
  Fellruin by the guides' spots round Nael and the neurolinks.
  Heavensfall: the party in the middle until the markers, then 19 y out (16 y if crowded) by seat, clear of both dive
  lines; twisters step 3.5 y in; each seat rides the knockback from 7.5 y out on its tower's line (left seats take the
  towers left of Nael from L1 down, right seats the right ones from R1 up) and stands 20.5 y out in it. The cone dance
  from H + 22.45: each half's four wait ahead of their first lane (the one square to Nael on their side): two in the
  lane the second pair strikes, 20 and 14 y out, who step into the first lane 0.1 s after it is struck, one a lane
  behind it 16 y out and one two lanes behind 18 y out; a Hypernova's player steps 6 y in as it lands; right after the
  last Hypernova everyone comes in to 6 y out in their first lane. Paths there use a cone-aware map (`ConeMap`: the
  lanes struck within 1.5 s shut, puddles kept 0.4 y tighter, as they are when a wait spot is checked for a way in
  from the middle; a gap the bots' steering won't enter is shut too, but only once both its puddles lie there, since a
  bot can still get out ahead of the second; a walker on shut floor may only step off it, within 3 y, never across;
  each bot walks to the end of the step it set out on, `BotsAmongTheConesKeepWalking`). The Fireball stack on its
  player (on the middle if it is there), without a bot the puddles pen in, which the steering would walk round them
  into the wall; then the off tank holds him.
  Tenstrike: the party in the middle; each hatch's player takes a neurolink (a human the link it stands within 5 y of,
  the bots the free ones A, B, C in order), and once hatched goes 19 y out along its link's line; one bot per link
  waits 16 y out 48 degrees off it and steps onto it 7 y out for the second oviform once its player has hatched (by TS +
  15.9 at the latest); the rest wait 16 y out 72 degrees off A and B; back to the middle at TS + 19.4; the shakers' four
  go 12 y out at 270, 210, 150 and 90 degrees in seat order (left seats first), the rest to waymark 4, swapping 0.15 s
  after the cones; then the off tank holds him until the main tank's Provoke. Grand Octet: the party stacked in the
  middle, then the run round the rim (18 y out, from opposite him, 19.5 degrees a second the dragons' way) with every
  marker, then to the towers by seat pair (L1/R1 the first tower clockwise from north, ... L4/R4 the fourth), 0.8 y apart
  and off his line; the main tank presses limit break 3 at GO + 35.5; Twintania's baiter leaves for a spot 14 to 20 y
  out whose line misses every tower at GO + 36 and is back at GO + 39.7. When the main tank is that baiter its lock would
  root it on the way, so it goes from GO + 31.6, straight out of Bahamut's line first, and presses it standing on the bait
  (from GO + 35.5, at the latest at 36.5); its partner sets off toward it at GO + 38.7, and the two meet as far back as it
  gets before the stack (`PressesFromTwintaniasBait`); when the stack's player or its partner baited
  her the pair meets halfway for the stack; 3.5 y out off the twisters at GO + 43.6. Every spot and time is an
  UNVERIFIED pick.
- Settings: Quickmarch, his spot; Blackfire, Nael's spot (Auto or a compass point); Fellruin, Nael's quote;
  Heavensfall, Nael's spot and which way the cones turn; Grand Octet, his spot and the tank limit break 3 (on or off);
  per seat (Auto, Yes, No) the Quickmarch Megaflare marker and tether, the Blackfire dive and Megaflare marker, the
  Fellruin tether, the Heavensfall dive marker, the Tenstrike hatch and first shakers, the Grand Octet Megaflare marker,
  and the Grand Octet dive marker (Auto or one of the eight), with `SettingsConflicts` for counts that cannot be met.
  Internal pins for tests: every roll's players.
- `UcobP3BahamutPrimeScenarioTests` (pinned rolls, see its header): one test per rule above, the transition's and the
  Octet's limit break carrying a human, the Octet's limit break off, his swings against the logs, the pinned rolls and
  the whole phase in every seat (8 x 15 random seeds). The first half passed 1,600 random sunny-day seeds and the whole
  phase 800 (Dec 2026). `UcobP3BahamutPrimeStateTests`: each trio's rolls and their shapes, a pin
  leaving the other parts' rolls alone, the player's and every seat's picks, and the conflicts. The soak filter is
  `FullyQualifiedName~ScenarioCatalogTests&Name~Bahamut&Name~Prime`; a failing seed only replays with the player seat
  its summary.txt names.
- UNVERIFIED for the user: the music and when it changes, that he stands untargetable in the middle before Seventh
  Umbral Era, that Nael, Twintania and the Octet's dragons stay out of the enemy list and when Nael and Twintania leave
  each trio (Heavensfall's at H + 36), whose spots Quickmarch's floor bursts are, who Hypernova picks, which way Nael
  faces after Raven Dive, the marks' Arg2, Flare Breath's half-angle and damage delay, that the dives, bursts and
  Cauterize kill, his reach (his hitbox is the game's in a real run, none headless); Heavensfall's tower layout rule
  (towers under Nael and 22.5 degrees clockwise of her, none the other way, one more pair on her clockwise half and two
  on the other, as both logged pulls show), Thermionic Burst's half-angle, how many the Fireball needs (all eight took
  it in every logged pull); that Twintania is unseen in Tenstrike, that an oviform meeting another player hatches on
  them, that the second set's leftovers go at TS + 24.4 as the first's did; the Octet's dragons diving counter-clockwise
  when he stands on a cardinal (one logged Octet, him on an intercardinal), his dive marker on the caster unless a seat
  is set to it (every logged Octet), how long Twintania's dive follows its player, Megaflare Strike's timing there
  (Blackfire's), and the gauge full for the Octet.
- Start from (`UcobP3BahamutPrimeParts`): Seventh Umbral Era, then 2 s before each trio's bar: Quickmarch, Blackfire,
  Fellruin, Heavensfall, Tenstrike and Grand Octet. A later start stands him in the middle, or for Heavensfall where
  Fellruin left him, on the tank he last turned targetable on (the strat's swaps before the start applied), with his
  swings from the first frame. Only the whole phase starts with the gauge full; Grand Octet fills it as before.
- In-game checks owed: the knockback and Calamitous Flames and Blaze with the limit break 3, his autos in every
  stretch, Flare Breath and Flatten, each trio's entrance and spots, the dives, twisters, Megaflare's markers, puddles,
  bursts and stack, Earth Shaker's markers and cones, the Tempest Wing tethers and wing, Liquid Hell, the Beam, the
  towers and Megaflare Strike, the Hypernova puddles, the quote line, Raven Dive, Lunar Dynamo, Aetheric Profusion,
  Gigaflare and the Meteor Streams; Heavensfall's towers, Nael's bar and the knockback, Thermionic Burst's cones and
  their turn, the Fireball; Tenstrike's oviforms, hatch markers, Hatch and Deep Hatch, Earth Shakers; the Octet's
  dragons and their markers and Cauterize lines, his and her dives, the towers, the stack under the limit break 3.

## UCoB P4 Twintania and Nael
`Scenarios/Ucob/P4TwintaniaNael/` in `UcobZone.P4` (weather 31 with the Teraflare sky, BGM 238 from 347 s in, the music
UNVERIFIED, and P2's wall at 22.5 y): from 5 s before Bahamut Prime's favour lands on both (A = 5.0 on the run's clock) to Twintania's fall. One
strat, EU `[LPDU] Light PF`; party-only, no solo or multiplayer.
- Not played: health (both fall on cue), enmity (Twintania takes the main tank's seat and Nael the off tank's as they
  turn targetable, until a Provoke gives either to another), Bahamut Prime himself (an unseen helper under his name
  casts the favour) and his 0x43 tethers to both before it, and what comes after their fall (Down for the Count and
  Vulnerability Up on the party, the Teraflare). The count to that Teraflare is spoken, so the run ends with it, at 154.1.
- Timeline, on the run's clock (medians of the user's three pulls into P4, which agree within about 0.2 s): Nael's
  battle talk 46B4 at A - 3.60; the favour at A; Damage Up on Twintania A + 0.18 and on Nael again A + 0.31; both
  targetable A + 1.42, Twintania walking from (-5.5, -11) to (-1.4, -13.4), where PF tanks hold her, and Nael staying at
  (5.5, -11); Twintania's auto-attack (9895) from A + 1.42 and Nael's (9908) from A + 2.44, each every 3.03 s it isn't
  casting, on its target within 5 y past both hitboxes; Plummet and five Bahamut's Claws 0.8 s apart A + 9.58 and A +
  66.22 / 66.34; Liquid Hell x5 1.16 s apart on whoever stands farthest from Twintania A + 12.81 and 75.51; Generate A +
  18.40 and 81.12, marking three of the four DPS (the oviforms as in P1); Twister bars A + 23.84, 40.97, 86.55 and
  103.81, the twisters 1.96 s on; quotes A + 28.56 and 91.31, their moves 5.12, 8.20 and 11.35 s on; Megaflare's bar A +
  49.08 and 125.99; Death Sentence A + 58.11 and 113.97 and Ravensbeak A + 58.22 and 114.87. Their fall: Nael's Damage
  Up off A + 131.85, every living player tethered to her (0x13) A + 131.89, Twin Fury's bar A + 131.98, her battle talk
  46B5 A + 132.92, she falls A + 133.90, Twin Fury is cut short A + 134.13 and Twintania falls A + 136.18. The count
  (46B6 to 46BB, `TeraflareCount`, under the blank name 2664) runs from A + 139.08 to 148.05.
- Rules: P1's and P2's pieces and kills (twisters, Liquid Hell puddles, hatches in the neurolinks at waymarks A, B and C,
  Plummet's cone on Twintania's target, the vulnerabilities Death Sentence and Ravensbeak leave, the Claws on Nael's
  target, and her moves). Each quote names three moves (NpcYell 0x1968 to 0x196B, a chat line as in P2): Chariot, Beam,
  Raven Dive; Chariot, Raven Dive, Beam; Dynamo, Raven Dive, Beam; Dynamo, Chariot, Raven Dive. The second always opens
  with the other move. Megaflare hits everyone and kills nobody.
- The strat (`UcobP4TwintaniaNaelLpduAi`, ticked by the scenario): the tanks hold Twintania 4.2 y out at 330 degrees and
  Nael 2.95 y out at 45, stepping under their boss for every set of twisters, and swap by Provoke at A + 63.4 and A +
  120.0. The physical ranged baits Liquid Hell 19 y out from 215 degrees, 12.5 degrees on per drop. For Generate the
  left melee takes neurolink A, the right melee B, the physical ranged C and the caster the one left; C's taker waits
  4.5 y beside it until the twisters drop, A's and B's step 2.4 y toward the middle once they have; the others ring 17 y
  out on their seat's bearing, then 20.5 y. After each quote's last move everyone stacks in the middle for the twisters
  and steps 3.5 y out. Quotes: Dynamo 3.6 y round Nael, Chariot and Raven Dive 10.5 y out round her by seat, a Chariot
  followed by the Beam and that Beam on waymark 1, a Dynamo quote's Beam on waymark 4. Every spot and time is an
  UNVERIFIED pick.
- Settings: Quote 1 and Quote 2 (Auto or a quote; both opening alike is a `SettingsConflicts` entry); per seat, a hatch
  in each Generate (Auto, Hatch or No hatch): a forced DPS is marked first and a refusing one passed over, and hosting,
  a tank or healer asking for one, more than three asking or more than one DPS refusing is a conflict. Internal pins for
  tests: each Generate's marked players, each twister set, the Raven Dive and Beam targets.
- `UcobP4TwintaniaNaelScenarioTests`: Plummet on the Death-Sentenced tank, the Claws on the Ravensbeak tank, the
  baiter in its own puddle, an oviform outside a neurolink, a bystander in a hatch, staying on a twister, Dynamo, Raven
  Dive, one short of the Beam, Chariot, both bosses' autos, the pinned rolls and the whole phase in every seat. 1,200
  random seeds passed. `UcobP4TwintaniaNaelStateTests`: the quotes' rolls and lines, the hatches' rolls, picks and
  conflicts, and the caster's neurolink. The soak filter is
  `FullyQualifiedName~ScenarioCatalogTests&Name~Twintania&Name~and&Name~Nael`.
- UNVERIFIED for the user: the music (P3's track playing on) and where in it the run starts,
  the corpses' 3 s, when the tethers to Nael go, the favour's helper spot (unseen, and it moved between pulls), Nael's
  first auto (A + 2.44 in two pulls, A + 1.42 in one), the last move's time (11.27 to 11.51 s), Megaflare's damage delay.
- Start from (`UcobP4TwintaniaNaelParts`): Bahamut Prime's favour and the second round (A + 62.5, just before the
  tanks swap). A later start stands both on the tanks that took them with the favour's Damage Up, the first Death
  Sentence's Slashing Resistance Down II on the main tank and the first Ravensbeak's Piercing Resistance Down II on the
  off tank, each for what is left of it.
- In-game checks owed: both bosses coming in and turning targetable, the favour's cast and their Damage Up, both bosses'
  autos, the quote lines, the battle talks, the tethers to Nael, Twin Fury's bar cut short, and both falls.

## UWU P1 Garuda
`Scenarios/Uwu/P1Garuda/`, "P1 Garuda", in NoirMech's `UwuZone.Garuda` phase (weather 28, UNVERIFIED; track 544, the
one the duty sets as it resets, Garuda's trial arena), first under UWU. One strat, EU `[LPDU] Light PF`, from the
user's LPDU text and his "LPDU v2.0" waymarks (the zone's first preset, 0.125 y west of the centre as the preset gives
it), with gaps filled from Tessan's 2022 visual guide and an LPDU sprout guide. Party-only, no solo or multiplayer.
Built and tested in the cloud only (Linux container), never on the PC.
- Script and check, as TEA's are: no health, enmity or enrage. The plumes fall on the fight's times, Garuda's woken moves
  play only if she woke, and she falls at 168.0, after them and just before her enrage (the user's rule for every
  primal), leaving her light. A mistake kills by the fight's rule with its reason, never a strat spot.
- The timeline is the user's pulls' (each cast, animation, warp and line within about 0.2 s of their medians; the
  second Friction 0.2 s after, as in his clear, where her swing came just before it): she says her lines
  (`UwuConstants.BattleTalkId`) as the pull opens, as she comes back for Aerial Blast, before the sisters, as she
  wakes and as she falls; she plays her own animations (ActionTimeline 1412 at 15.8 and 108.2, 1411 at 81.8 and 1413
  at 85.0); she warps out as she turns untargetable and lands in the middle at 36.4 and 71.5, targetable again at 38.6
  and 73.5.
- Her auto-attacks (`BossAutoAttacks`, shared with the later primals): `attack` (870) at her target, the main tank,
  every 3.04 s from 3.4 while she is targetable and it is within her hitbox and 3.5 y (UNVERIFIED reach). The swing
  timer stands still from a cast's start to its effect, so a cast pushes the next swing back by its own length (the
  user's pulls, to within 0.05 s), and a swing that falls due waits out the lock of the action before it: Slipstream's
  and Wicked Wheel's 2.1 s; Friction's lock is cut to 0.6 s, as a swing came 0.9 s after one. Instant actions don't
  move the timer. A hold (her 1412 animation, 4.1 s; landing for Mistral Shriek, until 44.1; after Aerial Blast, until
  88.0 while she calls her sisters) ends in a swing. Her swings fall within 0.3 s of the user's clear's (its time -
  0.4), so the strat keeps the main tank in her reach (below).
- Waking her: a Thermal Low taken off at two stacks (the bubble's cleanse, or a Mesohigh) charges her 0.7 s later, as
  its Super Cyclone reaches her (`UwuUtils.ChargeOrAwaken`), and the fourth charge wakes her, with her line. Unwoken at
  137.0, as her woken moves would begin, the run fails ("Garuda wasn't woken"). Super Cyclone follows every Thermal Low
  removed by its stacks (upstream's `SuperCyclone.FollowMesohigh`): at three it wipes, and two cleanses less than 2 s
  apart kill through the vulnerability.
- The Spiny Plume stops at 39.0 and casts Gigastorm (its 3 s bar, a 6 y circle round it that hurts nobody: upstream's
  row had no bar, `UwuActions.Gigastorm`); the bubble (EObj 0x1E8F68, r 6 UNVERIFIED) rises there at 44.0, the Spiny
  falls at 46.1, and the bubble fades at 66.5 and goes at 69.9. Inside, a player takes Thermal High (380) and loses its
  Thermal Lows. Each Satin Plume set comes in on four of twelve spots about 16.5 y out, rolled (the user's pulls show
  twelve).
- Mistral Song (Garuda's at 10.7, the sisters' at 99.6) is a Wild Charge: the first in its cone takes a tank buster and
  a vulnerability, a non-tank first dies, and each leaves Great Whirlwinds (r 8) where its front stood (Garuda's three,
  3.1, 9.3 and 15.4 s on; a sister's one). Slipstream and Downburst are 90-degree cones (UNVERIFIED), the woken
  Downburst a stack of two. Feather Rain drops five 3 y puddles under its baits, landing 1.5 s later.
- The sisters come in beside her, Suparna 6 y west and Chirada 6 y east (87.9, warp-in 88.1), warp out at 90.3 and in
  again 19.5 y out on two of the four cardinals at 92.5 (rolled; the Sisters setting forces a pair), out at 101.9, in
  at 15 y west and east at 118.0 for their Mesohighs, each tethered to its closest player from 120.0 (a Mesohigh on a
  player without a Thermal Low kills, and one it takes a Thermal Low off shows Thermal High (1526) for 3 s from its
  damage), and out at 127.4.
- She falls without dying: her line, untargetable, and a warp-out 0.09 s on. Her light (`UwuLight`, shared with the
  later primals) shows 2.2 s later where she stood, as the game's own effect (EObj 0x1EA989), and goes 2.7 s after
  someone takes it (10 s after it shows if nobody does, UNVERIFIED): the first player within 2 y of it (UNVERIFIED
  reach) takes Beyond Limits; another seat than the strat's (H1 by default, the "Garuda's light" row), or nobody within
  10 s, fails the run. 4 s after she falls, MT,
  H1, H2 and R1 must each still hold one Thermal Low, which Ultima's Mesohighs need, or the run fails.
- Start from (`UwuP1GarudaParts`): the pull, Mistral Shriek (36.3: she lands in the middle, the off tank holds both
  Cyclones' Thermal Lows with the Spiny Plume fixated a yalm behind, and the last Satin Plume stands gathered), Suparna
  and Chirada (81.0: three charges, her hold to 88.0, Thermal Low two on the OT and one on MT, H1, H2, R1 and R2),
  Mesohigh (105.2: the same, the sisters spawned unseen) and Woken Garuda (136.6: woken, one Thermal Low on MT, H1,
  H2 and R1). `UwuP1GarudaScenario.ThermalLowsAt` holds the stacks per part.
- Settings: Mistral Song's healer and the sisters' pair (rolls), each seat's "sisters' song" (at most two Yes, never a
  tank), which melee cleanses first and which healer takes the light. Tests pin the rains, the Frictions and the song
  targets through internal pins, kept out of sync and the kept setup.
- The strat (`UwuP1GarudaLpduAi`) is a list of beats (`Beats()`), each a time and every seat's spot, which the human
  suite reads too (`Bind`). A beat that plans walks each bot to the nearest spot (0.5 y grid, out to 12 y) that every
  puddle still to land leaves clear by 1.3 y, counting its walk at 6 y/s from 0.3 s on; with 16 steps (8 y) two
  sisters' whirlwinds and a Feather Rain on the party left no such spot on 2 seeds of 600. No source fixes the spots,
  so all are the user's picks or read off the guides: the pull (MT (0, -11), OT (0, -3.6), party (0, -1)), Garuda on
  C with the MT east of her and the party behind her west, the OT taking the Spiny toward D and then bringing it
  beside the party (-4.5, 6.5) so the bubble rises near the middle (about (-6, 2.5)), stepping out of Gigastorm and
  cleansing in the bubble as it rises, the bubble's edge (MT, H1, H2, R1 and R2 a yalm inside for the first Friction,
  the rest a yalm out), the melee's cleanses at 58.0 and 61.6, the party south of 4 (0, 2) for Aerial Blast, a yalm
  outside the bubble while it lasts, waymark 3 for the sisters while the MT keeps her in reach at (0, -2.5) (its dodge
  kept within 4.5 y of the middle), the tanks meeting the songs on the line from their
  sister 10.6 y out (MT north, west, east; OT south, east, west), the OT on B and R2 on D for the Mesohighs, everyone
  out of Wicked Wheel at (0, 10.8), then stacked behind her at (0, 4), the light's healer 3 y south of her until it
  shows.
- Tests: `UwuP1GarudaScenarioTests` (each rule, sisters north and south, song targets pinned), `UwuP1GarudaLpduAiTests`
  (she wakes, falls and leaves her light on H1 with the four Thermal Lows; every sisters' pair; the other cleanse order
  and light taker; the opening song's healer) and `UwuP1GarudaLpduHumanTests` (a scripted human, `UwuP1GarudaHuman`,
  in every seat, walking or sprinting, 0 to 0.5 s late, over four pinned rolls; and a melee that never steps into
  the bubble fails the run at 137.0 with nobody dead). The soak filter is
  `FullyQualifiedName~ScenarioCatalogTests&Name~Garuda` (2000 seeds clear). Change bot movement only with the human
  suite green. In `tools/test.ps1` its human suite is in `uwu-human`, its other tests in `uwu`, its sunny day in
  `catalog-uwu`.
- In-game checks owed: the phase's weather and track, the bubble's look, the sisters' spots and warps, her animations,
  lines and swings, her fall and light, and that the menu shows her first under UWU.

## UWU P2 Ifrit
`Scenarios/Uwu/P2Ifrit/`, "P2 Ifrit", in NoirMech's `UwuZone.Ifrit` phase, second under UWU. It opens in Garuda's
arena and track (weather 28, track 544) and turns to Ifrit's (weather 26, track 545) at 17.82 (`UwuZone.TurnTo`),
2.45 s after his first Hellfire hits, as the fight does (the track's time from 66 of the user's pulls, within 0.04 s;
ACT logs no weather, so the arena turning with it is from the fight as played; the weathers are UNVERIFIED). One
strat, EU `[LPDU] Light PF`, from the same sources as P1's. Party-only. Built and tested in the cloud only.
- The clock is the user's pulls' plus 5.12 s (their t0 is the opening Crimson Cyclone's cast, 5.12 here, after Ifrit
  warps in at 2.93). Every cast, animation, warp, line, spawn and turn to targetable is within about 0.2 s of their
  medians: he lands in the middle facing south at 10.15 and 73.22 (and 134.0 after the woken dashes), targetable at
  12.29, 75.30 and 134.83; his lines (`BattleTalkId` 19305 to 19309) at 12.32, 20.42 and 36.62, as he wakes and as he
  falls; the nail summon's bar at 36.72, the nails in at 39.2 and targetable at 40.82; the cardinal dashes' clones in
  at 94.82 from south and east, each casting 2.2 s after its warp, as the clear's do at 97.02.
- Script and check as P1: no health, the nails die on the fight's times (60.2, 63.4, 66.6, 69.8, in the strat's order
  south-east, south-west, north-east, north-west of relative north), his woken moves play only if he woke, and he
  falls at 166.5, after his last Flaming Crush and just before his enrage, without dying (line, untargetable, warp-out
  0.09 s on). His light is P3's: it shows as Titan's phase opens.
- His swings (`BossAutoAttacks`, 11089 at the main tank, the off tank holding him through the Incinerates) start at
  36.6, after the nail summon, and again at 84.5 and 150.3 after his landings: holds the fight plays. They match the
  user's clear (+5.12) within 0.1 s through 106.3, where his clear's fall came; the woken moves and the late fall
  carry them on.
- Waking him: an Eruption that catches a nail stacks it (up to two), shown from its damage as a stack each of Damage Up
  (1544) and Vulnerability Down (1545) on the nail, which do nothing here; a nail that dies on two charges him 0.4 s later,
  as its Infernal Surge reaches him, with his line on the fourth. Unwoken by the second Inferno Howl (84.74), the run
  fails ("Ifrit wasn't woken").
- Infernal Fetters tethers the off tank to the rolled DPS at 45.76 for 21 s, its cast shown on both.
- Inferno Howl marks a healer: 1.17 s after its resolve (0.9 s after its hit shows) the healer takes Searing Wind (18 s,
  30 woken, UNVERIFIED), which pulses 5.05 s on and every 6.03 s, killing anyone else within 14 y (the user: it throws
  you into the wall). Eruption is his
  2.2 s bar and four waves 2 s apart under the two farthest from him without Searing Wind (8 y). Vulcan Burst throws
  nobody (the party counts as shielded, the user's call). Incinerate is a 90-degree cone (UNVERIFIED) with Fire
  Resistance Down II 1.47 s after it. Crimson Cyclone kills in an 18 y wide line; the blue woken dash leaves a cross
  45 degrees either side of its line 2.15 s after it decides (UNVERIFIED). Flaming Crush is a stack that kills short.
- Start from (`UwuP2IfritParts`): the opening dash, Infernal Nails (33.7: in the middle on the off tank, his hold to
  36.6), Second Hellfire (72.3: woken, unseen in his jump) and Woken dashes (119.1: woken, unseen, the third Searing
  Wind carried on its healer for what is left of it, pulsing on its beat). A later start turns the arena and track to
  his at once.
- Rolls (`UwuP2IfritState`): the opening dash's cardinal, the outer plumes (north or south, east or west), the nails'
  layout (the close pair's quadrant; relative north lies between them, the front is their intercardinal, as the user
  confirmed), the Fetters' DPS, both Howls' healers (the third is the other), the Flaming Crush targets (non-healers,
  per-seat Yes/No in the settings) and the blue woken dash. Settings force each, and pick which ranged baits the
  Eruptions from the south-east nail.
- The strat (`UwuP2IfritLpduAi`) is a list of beats the human suite also reads: the middle; beside the opening dash
  (sprinting); OT on C and party on A for the Incinerates; the close nails (party 2.5 y toward relative north, MT 3.6,
  the other healer in the middle); the Howl's healer 17 y relative south; R1 and R2 stepping their Eruptions round the
  nails at 15 y; the middle; the front at 15 y (MT 17.5) for the second set; the Howls' healers on the wall 90 degrees
  off the front; the crushes shared; the woken dashes (`WokenDashes`); the last wall and the last Eruptions.
- Tests: `UwuP2IfritScenarioTests` (each rule) and `UwuP2IfritLpduHumanTests` (`UwuP2IfritHuman` in every seat,
  walking or sprinting, 0 to 0.5 s late, over four pinned rolls). Soak filter
  `FullyQualifiedName~ScenarioCatalogTests&Name~Ifrit` (2000 seeds clear). Gate buckets: `uwu-human`, `uwu`,
  `catalog-uwu`.
- In-game checks owed: weather and tracks, his warps and landings, lines, swings, the nails and their surges, the
  clones' warps, Searing Wind's look and the menu's order.

## UWU P3 Titan
`Scenarios/Uwu/P3Titan/`, "P3 Titan", in the `UwuZone.Titan` phase, third under UWU, in place of upstream's Titan Gaols
(which keeps his own arena from its start, `UwuZone.TitanGaols`). It opens in Ifrit's arena and track (weather 26,
track 545) and turns to Titan's (weather 29, track 546) at 13.22 (`UwuZone.TurnTo`), 2.23 s after Earthen Fury hits,
as the fight does (the track's time from 32 of the user's pulls, within 0.03 s; the weathers UNVERIFIED, as P2's). One
strat, EU `[LPDU] Light PF`, from the same sources as P1's. Party-only. Built and tested in the cloud only.
- The clock is the user's pulls' plus 2.56 s (their t0 is the landing Geocrush's cast, 2.56 here). Casts, lines,
  turns to targetable, jumps, bombs, gaols, Tumults and weights sit within about 0.2 s of the medians of the user's
  172 pulls that reached Titan: the landing at 2.56 (he shows as it ends, by a WarpEnd timeline, UNVERIFIED), the
  busters at 19.19/22.31, 119.96/124.07 (off tank) and 144.92/149.01, the jumps at 32.67 and 87.01 (he turns to the
  cardinal 0.4 s before he turns untargetable, the party's tell; the floor shrinks to 16 y and then 12 y), Upheaval and
  its five bombs plus a sixth, the gaols at 51.26, the Tumults at 57.34 (8), 112.23 (6) and 161.72 (8), and his fall at
  175.0. He falls without dying (line, untargetable, warp-out 0.09 s on); his light (`UwuLight`) shows 2.02 s on, the
  arenas switch at 3.16 and four helpers go to the cardinals 18 y out and play timeline 449 at 3.25, as the logs' do
  (UNVERIFIED that it draws anything).
- Geocrush kills by distance, as the user's logs show (508 hits, 2025-05-31 and 06-01): the landing in the middle
  inside 17 y (`UwuActions.LandingLethalWithin`; the wall is at 19.4 and the strat stands the party on it at 18.4, where
  the logs' party stood), each jump inside 22 y of where he lands (`JumpLethalWithin`). Neither has an omen or a cast
  VFX in game data (Action 11517 and 11110: Omen 0, VFX 0) and the logs show no head marker or helper cast for them;
  a jump's floor cue is the arena's beat at its cast ((1,2), then (10,20)), which the sim sends.
- His swings (`BossAutoAttacks`, at the main tank, the off tank holding him from 66.5 to 126.17) pause for his own
  casts and the sets of Tumults, and wait out Boulder's lock (1.7 s, UNVERIFIED) and Rock Throw's (0.9, UNVERIFIED);
  they match the user's clear within 0.1 s through his fall.
- The gaols are upstream's: a gaol bursts when a Burst or another gaol's Freefire hits it; its prisoner is freed 1.1 s
  on; its sludge comes 0.85 s on and kills from 1.8 s on, out to 5 y past the player's hitbox (UNVERIFIED; retail's
  is a DoT), and charges Titan every 3 s while he touches it. The fourth charge wakes him, with his line; unwoken at
  72.0 the run fails ("Titan wasn't woken"). The healer's gaol is broken by the party on the fight's time (103.86) and
  leaves no sludge. Where each gaol stood is kept (`UwuP3TitanState.Gaols`) so a freed prisoner runs out from it.
- Start from (`UwuP3TitanParts`): his landing, First jump (29.8: in the middle on the MT), Woken Landslide (73.0: woken
  on the first jump's edge on the OT, the floor at 16 y, his hold after the second Weights), Second jump (84.2: the
  same) and Merry-go-round (123.1: woken by the healer's gaol, the floor at 12 y with both ring beats played at once,
  UNVERIFIED in game). A later start turns the arena and track to his and gives Ifrit's light (Beyond Limits) to its
  taker. The Landslide part starts once the gaols' sludge has faded, as charging him from it isn't set up.
- Rolls (`UwuP3TitanState`): Ifrit's fall point (from P2), the two jump cardinals, the safe side, the gaol targets
  (never the main tank; LPDU priority orders them), each Landslide's aim, each wave's weight targets (any seat, the
  main tank too), the healer's gaol and the merry-go-round's first bomb (the rest clockwise on the intercardinals 4.24
  y out). Landslide aims as the logs show: the first at the middle, the second at a player the gaols spare, the third
  random, the fourth at the gaoled healer, the fifth at anyone but the main tank. Settings force the jumps, the
  healer's gaol and each seat's gaol (Yes/No), and pick Ifrit's light (R2 default), Titan's light (M1 default) and
  Automarkers (on by default: Attack1-3 on the gaols in priority at 46.31, cleared at 58.0).
- The strat (`UwuP3TitanLpduAi`) is a list of beats the human suite also reads (`SpotsOf`), from the user's text: the
  north wall, R2 into Ifrit's light, the party on A with the main tank on C, the first jump's spots written east of
  the middle and turned (`FromJumpFrame`), the gaol chain and freed prisoners out of their sludge, the Tumults, the
  second jump, the healer's gaol on waymark 4 and the merry-go-round. Beats with `Plans` pick each seat's nearest spot
  clear of every hazard decided before `Until` (`NearestClear`, a 0.5 y grid over the whole floor, a 1.2 y margin), and
  a beat with `ThenAt` takes only a spot that leaves a way on clear of the next window's hazards (`HasAWayOn`); with
  no spot clear it tries a 0.9 y margin, then the spot with the most room from the nearest hazard, then the next
  (`Roomiest`). Where a seat may be as a hazard lands spans a human leaving 0.6 s late at 6 y/s to a bot leaving at
  once at its 6.5 y/s (`AiManager.RunSpeed`). The
  main tank keeps Titan within 7.5 y (`KeepsTitan`) unless that costs more than 3 y over a spot anywhere
  (`ReachDetour`), since a long detour across the floor drops it off the edge.
- The merry-go-round is the user's text, his call over his logs: tanks and melee on Titan's wall, ranged and healers
  opposite, each group stepping right, left, right as it looks into the arena (40 degrees each way). His logs (85
  pulls) show everyone but the main tank running clockwise round an 11 y ring instead. Bury and Burst reach past the
  bomb's hitbox, 1.30 y from its model's radius in game data.
- Tests: `UwuP3TitanScenarioTests` (each rule, rolls pinned) and `UwuP3TitanLpduHumanTests` (`UwuP3TitanHuman` in
  every seat, walking or sprinting, 0 to 0.5 s late, over four pinned rolls; it walks round sludge as the bots do,
  runs straight out of its own gaol's, and a gaol drops the walk it was on). Soak filter
  `FullyQualifiedName~ScenarioCatalogTests&Name~Titan&Name!~pauses&Name!~moves` (2000 seeds clear). Gate buckets:
  `uwu-human`, `uwu`, `catalog-uwu`.
- In-game checks owed: weather and track, his landing reveal and jumps, lines, swings, the gaols' and sludge's look,
  the merry-go-round's bombs, the light, the fall's arena switch and helpers, and the menu's order.

## UWU P4 Ultima
`Scenarios/Uwu/P4Ultima/`, "Ultima Weapon", in NoirMech's `UwuZone.UltimaWeapon` phase ("P4"), fourth under UWU, in
place of upstream's Ultimate Predation, Annihilation and Suppression, whose files and tests stay, off the menu. One
strat, EU `[LPDU] Light PF`, from the same sources as P1's. Party-only. Built and tested in the cloud only.
- Tracks: 569 until Lahabrea falls, then 547. Retail turns from Titan's 546 to 569 0.09 s before Freefire, 2.9 s into our
  run, and to the ring of fire with it (from a recorded clear, to half a second); the phase opens on both, as the user
  wants none of Titan's track here.
- Looks (`UwuP4UltimaScenario.Arena.cs`): the ring of fire (weather 25, as the user saw it in game) stands until Ultima
  wakes, 25.93 s after the absorb, not until his Ultima hits: two recorded clears show it standing after that hit and
  gone when his second white-out clears. Then weather 95, which alone is a dark blue void, behind the stone floor and
  its gold, which are one SharedGroup (0x708890) that starts hidden. Upstream's `UwuUtils.UpdateArena` (the director's
  data packet) shows it: 1 as he wakes, 2 at 69.07 s after Predation's cast and 4 at 22.2 s after Suppression's, both
  upstream's times; a recorded clear shows the floor change within a few seconds of each. UNVERIFIED in game: that it
  shows the gold here, whether a value 8 follows, and that 0 hides it again.
- The Ultima Aether gauge (DirectorUpdate 0x8000000C, row 0x13) appears at 0 as Ultima turns targetable and fills by 4%
  as a clean pull does, then by 2% a second in his last cast (84% as he falls). A mistake's extra 4% and a full gauge's
  wipe are not played.
- Every UWU run starts by sending `UpdateArena(0)` and the gauge's removal (`UwuZone.Run`), as the zone outlives a run.
  A later Start from opens on weather 95, track 547, the gauge so far and, 1 s in, the gold so far.
- Five parts (`UwuP4Part`), each starting 3 s before its first cast and played First to Last (`UwuP4Parts`): Beyond
  Limits (Freefire, the magitek bits, Lahabrea, Ultima's first Ultima, the absorbs, Tank Purge, the Viscous and Homing
  Lasers), Ultimate Predation with its active phase, Ultimate Annihilation, Ultimate Suppression and Aetheric Boom with
  the Primal Roulette and Ultima's fall. Each part sits on the phase's clock (`FightClock`: -19.3, 89.05, 167.474,
  225.364, 284.409; zero is Lahabrea's Blight as the user's clear played it). A later Start from puts Ultima, the party
  (`StartSpots`) and their statuses where the phase so far leaves them.
- Timings are the medians of the user's pulls (71 reached P4, 48 Annihilation, 22 Suppression, 2 the Boom: the clear
  and a Sabik wipe), within about 0.2 s. Freefire kills nearer than 15 y (no HP: everyone under 12 y died, 3 of 7
  between 12 and 16 y). Lahabrea's lines after his fall run from Ultima's cast, not from his fall (`BeyondLimits`), as every
  pull has them. Lahabrea takes form 5 (an idle of his own,
  `idle_sp_2`) 4.22 s after his fall; Ultima sends mode flags 0x11 21.93 s after the absorb and
  takes form 5 1.56 s after his last action (11148); what each looks like is UNVERIFIED. The three limit breaks the lights earned are pressed by the seats that took them (Garuda's
  healer, Ifrit's ranged, Titan's melee), the tank's by the tank the settings name; a seat the human sits in is theirs
  to press, and each one unpressed or misplaced wipes the party.
- Ultima's swings (`BossAutoAttacks`, 3.04 s) pause for his casts as P1-P3's do; none from Annihilation's cast until he
  is back in the middle, none in Suppression from its cast to the Boom but at most one before it; in the Boom he
  follows his main tank, his first swing 5.89 s after the Boom's cast (a second later now and then in public clears,
  UNVERIFIED why), each primal call (1.7 s bar, lock 0.6 UNVERIFIED) leaves a 5.04 s gap, the Viscous none, and he
  swings no more once he steps north to fall. The clear's swings match within 0.25 s. From his return after Predation
  he walks after his tank, who drags him north as the party goes there, until Annihilation's cast.
- Annihilation: weights on players' spots, Eyes, Crush, four Aetheroplasm orbs at Ultima's east foot popped by the
  tanks and the "Annihilation melee", Searing Wind on a healer (a pulse on anyone else kills: it knocks into the wall; its
  holder keeps south until the pulse 0.5 s into the off tank's walk east for the Homing Lasers, which passes it by 14 y),
  two Mesohighs that take Thermal Low off whom they land on, Ifrit turning back to the centre for his dash (when he
  turns is UNVERIFIED), Titan's Landslides, Tank Purge. Weights never land on the Mesohigh holder; Feather Rain 1
  passes over whom Mesohigh 1 hit (why is UNVERIFIED).
- Suppression: Garuda's Mistral Song on whoever stands nearest her at her cast (snapshot time UNVERIFIED), the sisters'
  half-plane songs on the two marked players (which sister takes which marker UNVERIFIED), Ultima turning to nothing
  for the lasers (each side its own roll, so one can come twice; UNVERIFIED that all three can be alike), the Light Pillar at the centre and six puddles on spots its player stood 0.6 s before (the player it
  chases, H1 by default, UNVERIFIED), eruptions 3/3/2/2 under the same three non-tanks, the gaol on the Rock Throw
  target's spot, four Razor Plumes looping at about 16.5 y from d+20.1 (touch ~1 y fires a lethal Featherlance), Super
  Cyclone pushing them out to fire together, or, with no Super Cyclone, flying at the stack (both played), the Mesohigh
  on the main tank and Ultima's second Ultima against the tank limit break 3. The non-tanks line up on the north-west
  wall by the "Suppression lineup" setting (H1, H2, M1, M2, R1, R2 west to north by default).
- Aetheric Boom: Ultima knocks everyone out 10 y (UNVERIFIED; the logs show 6-10 y as players run back; Surecast stops
  it). Eight Ultimaplasm orbs in four pairs; the south pairs stand still, the north pairs drift together at 0.6 y/s
  from B+3.3 until one of theirs is touched, and a pair whose orbs meet within 2 y fails the run (UNVERIFIED). A
  touched orb bursts 0.84 s on (from the touch or its arming, UNVERIFIED), hides 0.55 s on and its partner goes at
  0.75; what a south pair left alone does is not played. The orbs' pair link (the game's parentId) is not sent. Three
  Viscous holders burst 20 s apart. The roulette's three 20 s slots: Ifrit (three edge dashes, three Eruptions on
  random players, Hellfire), Garuda (Wicked Wheel, Tornado, Aerial Blast, a Feather Rain), Titan (three sets of
  Weights on the same four players, why those four UNVERIFIED; Earthen Fury); each primal warps out at its logged
  leave time. Then Ultima steps north and falls; the arena floor plays its dim (1,2) and clear (4,8) beats. The exit
  portal is not played.
- Rolls (`UwuP4UltimaState`, all from `world.Rng`): Predation's corners and Titan's wall, Annihilation's Titan side
  and Searing Wind healer, Suppression's duties, the roulette order (the three the logs show), the Viscous holders,
  the roulette's Eruption and Weights targets. Settings force each, and pick the lights' holders (H1, R2, M1), the
  Annihilation melee (M1), the tank limit break 3 (MT) and the lineup.
- The strat (`UwuP4UltimaLpduAi`, one partial per part) is beats as P3's, read by the human suite (`SpotsOf`), with the
  same planner (`Plans`, `Until`, `ThenAt`, `NearestClear`, `Roomiest`). The main tank's Suppression Mesohigh walk is
  three beats so it plans round each set of Titan's landslides.
- Tests: `UwuP4UltimaBeyondLimitsTests` (each limit break's rule), `UwuP4UltimaArenaTests` (the looks, the tracks and the
  gauge, whole and from each later start) and `UwuP4UltimaLpduHumanTests` (`UwuP4UltimaHuman`
  in every seat, walking or sprinting, 0 to 0.5 s late: Beyond Limits and Predation, Annihilation, Suppression, the
  roulette in each order). Soaks clear: Suppression alone 500 seeds, the Boom alone 300, the whole phase 200.
  Upstream's `UltimatePredationScenarioTests` reads `ActiveScenario`, as it is off the menu. Gate buckets:
  `uwu-p4-human` (the human suite), `uwu`, `catalog-uwu`.
- In-game checks owed: the gold after Ultima's white-out and at each later start, its going at a restart from Freefire
  and in P1 to P3 after a P4 run, the gauge, the bits, the limit break presses, every primal's spots and
  turns, the plumes' loop and fly-in, the Light Pillar's chase, the orbs' look and pairing, the knockback, the
  roulette's visuals, Ultima's swings and fall, the arena's end beats, and the menu's order.

## DMU P1 Kefka
Dancing Mad (DMU) is "Umad" in the code. `Scenarios/Umad/P1Kefka/`, "Kefka", in `UmadZone.P1` (weather 78, BGM 20291):
from the pull to his leaving for P2. One strat, EU `[LPDU] Light PF` (`UmadP1KefkaLpduAi`), from the LPDU raidplans
_5FyPYATLhNYkq8S and saC2CjTaXmSApm6y and the LPDU mitigation and tank sheets. Party-only. Upstream's Tele-trouncing
drill left the menu and plays as this one's last part (`UmadP1TeleTrouncingScenario.Play` on the run's own Kefka,
colossus and images); its own tests still run it alone. Built and tested in the cloud only.
- The clock runs from the pull (`UmadP1KefkaParts`, Start from: Pull 0, Graven Image 1 25, Graven Image 2 76,
  Tele-trouncing 145.9); the times are the medians of public clears. No health, damage totals or enmity: he stands in the middle on
  whoever last provoked him. The tanks swap at 17 (between the two Revolting Ruins, whose second hit goes to whoever he was on before),
  and at 99; the off tank takes the second pair of Ruins and the main tank the second Hyperdrives under an invulnerability.
- Graven Image 1: Pulse Wave throws four of one role 13 y straight away from the north statue, Mystery Magic's
  Blizzard with fire, Wave Cannon lines on two of each role whose spots become towers the other four take, Double-Trouble Trap on
  one of each role, Mystery Magic's Blizzard with thunder, then the Trap's first stacks. Graven Image 2: a Blizzard, Gravitas on one role (shared by
  all) and a Vitrophyre on each of the other, twice, each pair followed by a half-arena cleave; Gravitas leaves four puddles
  a time which wipe the party if stepped in before 115.9 or left to 124.6, and the Trap's second stacks. A Trap's stack takes three besides its
  holder, whom it doesn't touch, and passes the Trap to one of them; one that hits nobody else loses it, a failed run without a death.
- `MysteryMagicRoll.cs` holds the orbs: a true orb's element goes off where it shows, a fake one's where it doesn't.
- `UmadP1Statues` plays the props' beats. The colossus climbs a tier as Revolting Ruin 1, Light of Judgment 1 and Light of Judgment 2 start
  their casts; the third tier comes with the olive sky.
- Bots walk every frame to `Want`, and around untouchable puddles (`world.Obstacles`). They hold still while thrown and while a stack
  resolves.
- Settings: Start from, Pulse Wave's role, each orb, the first fire, each Vitrophyres' role, each cleave, and
  Tele-trouncing's rows; internal pins for tests.
- Tests: `UmadP1KefkaScenarioTests` (each rule, one mistake at a time, every seat, each later start against a whole run of the same
  roll), `UmadPlayed` (what every DMU phase's tests share), `UmadMenuTests`.
- UNVERIFIED: his auto-attack's reach, when a puddle starts to punish, primes and runs out, its entity id and Arg2, how
  far a Vitrophyre throws anyone else it catches (it throws no one here), whether knockback immunity holds Pulse Wave and its speed, when Wave Cannon's statue winds up.
- In-game checks owed: the colossus climbing at each of its three beats and the sky with the last, each statue's part, the orbs over
  Kefka, the tethers' source, the towers, the puddles' look before and after they can be taken, the Trap's status
  timers, his five lines, and the walk into Tele-trouncing.

## DMU P2 Forsaken Kefka
`Scenarios/Umad/P2ForsakenKefka/`, "Forsaken Kefka", in `UmadZone.P2` (weather 79, 89 through Forsaken, BGM 20292): from the
six-winged Kefka's appearing to the throw that ends him. Two strats, both EU: `[LPDU] Light PF` (`UmadP2ForsakenKefkaLpduAi`), from the
LPDU raidplans 142oXOZpPc_jh3dd, A0xlCay835pm5qxs and 9aBIH3XPTrBlP2H9 and the LPDU tank sheet, and `Buddies, G1/G2`
(`UmadP2ForsakenKefkaBuddiesAi`), party finder's usual variant of it, which differs in Forsaken's first towers alone: LPDU has the supports' stack
in the west one and the dps' in the east, the variant has each stack follow its buddy (MT H1, OT H2, M1 R1, M2 R2). Party-only. Upstream's
Forsaken drill left the menu and plays as this one's middle (`UmadP2ForsakenScenario.Play` on the run's own Kefka, with
its "[LPDU] Buddies" or "[Old] p3Z Buddy Meow" bots); its own tests still run it alone. Built and tested in the cloud only.
- The clock runs from his appearing (`UmadP2ForsakenKefkaParts`, Start from: Pull 0, Forsaken 18, Trines 135); the times are
  the medians of public clears. He stays in the middle on whoever last provoked him (`UmadBoss`, shared with P1), the main tank
  to begin with, and turns to the party only for All Things Ending, when he and each clone face a random player each
  (`UmadP2ForsakenState.EndsFace`). The clones hit just before Kefka's own End.
- Ultimate Embrace (12, 169) is shared by both tanks; one alone needs an invulnerability.
- Trine: seven triangles (`UmadP2TrineLattice`), six on a ring and one under him, each bursting at its three corners: three
  of the ring, then one, then the last two with the middle one. A burst leaves a Damage Down and kills no one. The
  north-west one is laid as if it pointed the other way, as in the game.
- Wings of Destruction: the half under the glowing wing (152), its cast turned that way, then a buster each on the
  nearest and the furthest (162.34).
- Bots: everyone waits in the middle for the first burst; the party takes the first burst Trine clockwise from A, the far tank the
  wall at the first counterclockwise from 1, and the near tank the closest spot to the middle Trine clear of every burst and of the others.
- Settings: Start from, Forsaken's three rows, the first Trines' pattern, the glowing wing, the close tank; internal pins for tests.
- Tests: `UmadP2ForsakenKefkaScenarioTests` (each rule, every seat, each later start against a whole run of the same roll).
- UNVERIFIED: the Trines' layout, entity and Arg2 ids and when they are laid (a wrong layout id could leave them
  undrawn), how likely each pattern is, Aero III Assault's throw speed, how the two Kefkas change places at 174.5, his
  arrival, his auto-attack's reach. Left out: Down for the Count and the cut-scene's arena.
- In-game checks owed: first that the Trines show and burst where the hits are, then the wing's glow and side, the Embrace marker,
  his two lines, the flash as he leaves and the jester's throw.

## DMU P3 Exdeath and Chaos
`Scenarios/Umad/P3ExdeathChaos/`, "Exdeath and Chaos", in `UmadZone.P3` (weather 174, BGM 20293): from the pull to the end of
Stomp-a-Mole. Two strats, both EU: `[LPDU] Light PF` (`UmadP3ExdeathChaosLpduAi`, and `...LpduBlackHoleAi` from 130 on), from the LPDU
raidplans -j_AAEyx6yACuTve and vO5T6KpnHKV4tOXo and the LPDU tank sheet, and `Buddies, G1/G2` (`UmadP3ExdeathChaosBuddiesAi`), party
finder's usual variant of it, from ZhNPOdHVgc48yZsQ. Both open with Middeath (Exdeath held in the middle, healers at the water crystal, ranged at the
fire one); they differ in Stomp-a-Mole alone, where LPDU has tanks and melees in the west and healers and ranged in the east, and the variant
has G1 (MT H1 M1 R1) in the west and G2 in the east. Party-only. Upstream's Limit Cut and Black Hole
drills left the menu and play as this one's later parts (`UmadP3LimitCutScenario.Play`, `UmadP3BlackHoleScenario.Play`, each
handed a `Standing`: the Kefka and bosses already on the floor); their own tests still run them alone.
- The clock runs from the pull (`UmadP3ExdeathChaosParts`, Start from: Pull 0, Crystals 15, Limit Cut 70.9, Black Hole 113.8,
  Stomp-a-Mole 264.7); Black Hole's own clock starts at 125.7. The times are the medians of public clears.
- `UmadBoss` has each boss on whoever last provoked it, with a stance: it walks after its target, stands turned to it, or keeps
  still. Its swings are lists of beats (`ExdeathSwingsAt`, `ChaosSwingsAt`): one out of reach doesn't happen, and a test holds the bots to
  every one.
- Decisive Battle (0.15, 114.5) binds the four nearest Chaos to him and the rest to Exdeath. The tanks trade at the second.
- The three crystals stand 14 y out on corners, the wind one as north and the other two a quarter turn either side. Entropy and Dynamic
  Fluid go off on their holders (a support and a dps each, 41.67 and 68.67), then the element's crystal at the two nearest it, a
  second later. A hit leaves a vulnerability that the next one kills through. The winds are Limit Cut's, given at 23.7.
- Thunder III's circle (41.77) is around Exdeath; each of the five pairs of Thunder III hits goes at whoever is nearest him,
  as `UmadP3ExdeathChaosState.Thunders` plans them. MT has Exdeath first, or the OT if the player is a paladin MT.
- The end: Blizzard III freezes a player who stands still (286.7; reported, no one dies), then Big Bang where each Knock Down was taken.
- Bots walk every frame to `Want`, which reads the bosses and tethers as they are (`UmadP3LpduSpots` has the shared geometry); they stop
  driving while Vacuum Wave throws them. A tether's next holder steps in ahead of the last, who only then leaves; the holder
  keeps room until everyone else is clear of the line.
- Settings: Start from, Exdeath's tank, wind crystal, first element, your element, Implosion, Limit Cut's and Black
  Hole's rows, the three Thunder III plans; internal pins for tests.
- Tests: `UmadP3ExdeathChaosScenarioTests` (each rule, the tanks' plans, every seat, each later start against a whole run of the same roll).
- UNVERIFIED: the crystals' layout ids and Arg2 and when they stand (a wrong layout id could leave them undrawn), what a crystal's
  answer does to a bystander's wind, when the circle's damage lands, where Exdeath's tether to his big casts ends, how long Deep Freeze lasts
  and when it hits, the auto-attacks' reach, the pose Trance leaves Kefka in, how he leaves for Max, how the bosses leave.
  Four of his eleven lines (21, 22, 23 and 26) are timed from one clear's video, where the four others looked at come within 0.1 s of theirs.
  Left out: the enrages.
- In-game checks owed: first that the three crystals show on the corners the hits come from, then the elements' timers, the bosses' looks
  while Kefka rests and rises, Trance and Max, Exdeath's tethers, the walls of Decisive Battle, both Implosions, the floor
  effect at 282, the freeze, Big Bang.

## DMU P4 Kefka Says
`Scenarios/Umad/P4KefkaSaysPhase/`, "Kefka Says", in `UmadZone.P4` (weather 174, BGM 20293): from Kefka's appearing to his
leaving for P5. One strat, EU `[LPDU] Light PF` (`UmadP4KefkaSaysPhaseLpduAi`), from the LPDU raidplans
guufe9q559evt7pj and j33r35wvfp5xg7dd (the phase in a nutshell) and their macro. Party-only. The mechanics are upstream's drill's (`UmadP4KefkaSaysScenario.Play`, handed this one's
Kefka); the drill left the menu and its own tests still run it alone. The entry's name is the drill's, and so are the setup's old
property names, so a kept setup carries over.
- The clock runs from his appearing (`UmadP4KefkaSaysPhaseParts`, Start from: Pull 0, Flood of Naught 52.6); the mechanics' own clock
  starts at 3.75. The times are the medians of public clears. A run from the Flood gives each debuff already out what is left of it.
- A lying third Grand Cross puts on debuffs of its own ids (`BeyondDeath_Lie`, `WhiteWound_Lie`, `BlackWound_Lie`, `DeathSurge_Lie`), and there the
  Antilight of the other colour is the deadly one, held off by Allagan Field; nothing is cleansed before it runs out.
- He keeps the middle, facing the main tank in the north, and swings at them alone (`SwingsAt`); the phase has no buster.
- Bots walk every frame to `Want`: the nearest clear spot to each one's own for every Mystery Magic, the light's side of the Flood by
  wound and field, stacks north and south with the lone lightning (water if it lied) west and east, shrieks looked at or away
  from in line along the Thunder's edge, the plants in the middle and then out or in, the release at one clear spot. A bot under a
  fake bomb walks slowly through it. `PartyMacros` prints the macro's calls as party chat from the first bot of a list; a later start
  repeats those made before it, since they are all that says which cast lied.
- Settings: Start from, whether each cast lies, which element comes first, your own debuffs of the two Grand Crosses and of the third, where
  the Flood comes from and its white side, the stored spells and their release, marks, calls; internal pins for tests.
- Tests: `UmadP4KefkaSaysPhaseScenarioTests` (each rule, every pick in every seat, every Flood, the later start against a whole run
  of the same roll), `UmadP4KefkaSaysScenarioTests` (the mechanics' rules).
- UNVERIFIED: how he leaves at the end, what a Beyond Death left uncleansed or a debuff lost to its holder's death does, whether anything
  is said as the phase ends. A failed shriek kills here, where the game petrifies. Left out: the enrage and its line.
- In-game checks owed: the lies' rings on Exdeath and Chaos, the debuffs' icons and timers under a lying third Grand Cross, Kefka sitting and
  rising around the Flood, Edge of Death's line, both plants, the stored spells' marks, the macro lines in chat.

## DMU P5 Ultima Kefka
`Scenarios/Umad/P5UltimaKefka/`, "Ultima Kefka", in `UmadZone.P5` (weather 175, BGM 20294): from his appearing to Forsaken Null, the cast that ends the
fight. One strat, EU `[LPDU] Light PF` (`UmadP5UltimaKefkaLpduAi`), from the LPDU raidplan oUzw_Lko7EgVVn4a, their notes and
their tank sheet. Party-only. Upstream's Flood, Celestriad and Exaflares drills left the menu and play as this one's parts (each
one's `Play` on the run's own Kefka, shifted by `FloodClock`, `CelestriadClock` and `ExaflaresClock`); their own tests still run them
alone. The Forsaken Null stub left the menu too, its effects played here.
- The clock runs from his appearing (`UmadP5UltimaKefkaParts`, Start from: Pull 0, Orchestra 1 30, Celestriad 53.5, Exaflares 98.6,
  Orchestra 2 122.5, Forsaken 148.7); the times are the medians of public clears. He has no auto-attack: Fell Forces are his swings,
  on whoever last provoked him, a random healer and a random dps, each role's shared by it. A healer lives through theirs
  alone, a dps doesn't, and a tank needs an invulnerability to.
- Maddening Orchestra: three Holies at random on those who aren't tanks, whose vulnerability kills them to a second one, and a Flare on each of the
  first two in enmity: the first is left Surprise Flare (25 y around them), the second Surprise Holy (seven share it, or one under an
  invulnerability). Then three Holies on the nearest to him and Chaotic Flare on his target, which two share.
- An invulnerability outranks the vulnerabilities on every tank hit here (`VulnSpec.Protections`), since the Holy tank
  takes the two Fell Forces after its own Holy.
- `HeardInvulnerabilities` counts a human tank's own invulnerability with "Resolve your own actions" off too, in P2 as here.
- Forsaken: `UmadP5ForsakenGround` rolls the floor by the rule the clears keep: the middle with a southern corner, two
  more corners, the last corner with an edge next to the party, two of the other edges; one edge is left. The third circle of each round is
  baited, landing on the free spot nearest the party. Whoever stands in a hole falls. Bonds needs seven.
- Bots: Orchestra spreads the party south for the first set, then the three it missed go in, the tanks share the ring in the north, and
  the Holy tank provokes and takes its surprise alone at his feet with the Flare tank on the north wall. The free pair in Celestriad takes the
  doubled element's further tower. The exaflares are read from their lanes to one of the spread's spots; the bots take the ones the player leaves.
  Forsaken stacks on a corner and walks round the open middle, SW, NW, NE, SE, turning back where an edge is gone or a
  circle covers the next corner.
- Settings: Start from, Flood's safe side and turn, your Holy in each Orchestra, your Celestriad debuff, its doubled elements, sectors, lit towers and
  both Choices, both exaflare orders, Forsaken's first and third corners and its edge; internal pins for tests.
- Chaotic Flood needs three in its stack, by what it deals against a player's health. Upstream had it need all eight, which wiped the party for one missing player.
- Tests: `UmadP5UltimaKefkaScenarioTests` (each rule, every pick, every Flood and exaflare order, every seat, each later start against a whole
  run of the same roll).
- UNVERIFIED: how he arrives, whom the baited circle is aimed at, that Ground's corners and edges are even rolls, when Ground's and the baited
  circle's damage lands and that it kills, how near a hole's edge the floor holds and the fall itself, the fewest that live through Chaotic Flood,
  when an unsoaked tower goes off, how long Forsaken's casts hold him still, what the stage's effects 0x1D to 0x21 look like, and
  which of his four shouts' voices goes with which line (`P5Shout`: paired in the order of their ids, timed from one clear's video). Left out:
  his last line, which comes after the run's end, and the action 0xC61A, which hits no one.
- In-game checks owed: first that the holes show where the circles were and stay, then his arrival and facing, the Surprise icons and
  their timers, the Orchestra's flashes, the nine towers and their elements, the exaflares' arrows, Bonds' marker, the stage's lights through Forsaken, his six lines and
  four shouts.

## FRU P1 Fatebreaker
`Scenarios/Fru/P1Fatebreaker/`, "Fatebreaker", in NoirMech's `FruZone.P1` phase (weather 2, Fair Skies, the only one
in the zone's weather table, which the client draws the arena in on entering; it ran on the Usurper's 35 until
0.5.2.18, which left the arena looking undrawn; BGM 20134 UNVERIFIED, the unused row before the Usurper's), first under
FRU. One strat, EU `[LPDU] Light PF` (`FruP1FatebreakerLpduAi`), from the LPDU Discord's P1 raidplan
(VDACL8AfJQ485AxD) and cheat sheet, with Tessan's visual guide for what they leave out. Party-only. Built and tested
in the cloud only. Timings are the medians of public FFLogs clears, on a clock whose 7.7 is the first Cyclonic
Break's cast (cactbot's).
- How the client draws a helper's cone: along the helper's own facing, not the packet's or its target's, and the
  clears show each of these helpers turned to its player. So each Cyclonic Break protean's helper stands on the caster
  facing the player it is aimed at, and each Bow Shock's on the prey facing its player (through 0.5.2.21 they kept the
  caster's or the prey's facing, drawing every cone one way). An image that casts as it comes casts once the client
  has it (`OnceThere`): a cast sent before is dropped, bar and blade glow both, which left the middle image's Cyclonic
  Break, Turn of the Heavens' and both Burnt Strikes' images without their fire or lightning through 0.5.2.21.
- `FruLpdu.cs` holds what every FRU phase of NoirMech's reads: the "LPDU" waymark preset (first in `FruZone`'s
  presets), the spread clock (MT N, R2 NE, OT E, M2 SE, H2 S, M1 SW, H1 W, R1 NW), the colour pairs, the light
  parties (group one MT, H1, M1, R1) and the swap priority (tanks, melee, ranged, healers).
- `FruBattleTalk.cs` holds the fight's spoken lines in the box at the top of the screen: InstanceContentTextData 41800
  + line, sent through the duty director (0x80000027), which the game voices itself. A line said by someone not in
  the arena goes with no actor, under the name the game gives that voice (the Usurper 0x3209, Ryne 0x2483, Gaia
  0x246E). Each phase plays every line its clears hear, at their times; the barks heard without the box go as voice
  lines (`VoiceLineId`, sound/voice/vo_line, 8205508 to 8205581 for FRU, 8202400 and 8202401 for the Fatebreaker) on their speaker. `FruLinesTests` holds each
  phase's lines in order with their speaker and time.
- His lines: "I'm the only one fit to protect her..." as he walks in (0.3), "Come! Show me your strength!" with
  Utopian Sky's bar (31.4) and "Only I can protect her!" as he falls (151.1). His two barks, "You're no match for me."
  (14.0, voice 8202400) and "A feeble seal protects nothing." (24.5, voice 8202401), were found by listening to the
  voice files; their times are UNVERIFIED to better than half a second.
- Four parts (`FruP1FatebreakerParts`, Start from): the pull (0), Utopian Sky (30.5, after the first Powder Mark
  Trail), Fall of Faith (88.0, after the first Burnished Glory) and the towers (123.5, after the second). A later
  start spawns him in the middle on the off tank, puts the party where the strat's last beat before it sent them, and
  carries the main tank's Powder Mark Trail and its vulnerability (Utopian Sky) or the party's Burnished Glory bleed
  (the later two), each running from when it showed. The music plays from the part's moment (`BgmSecondsAtStart`).
- The timeline (`Run`, on `PhaseClock`): he spawns on A facing south and walks to the middle; his swings
  (`BossAutoAttacks`, 3.03 s) go at the main tank, at the off tank from the first Powder Mark Trail and at the main tank
  again from the second, held where the logs show none. Cyclonic Break (cast 7.7): proteans at everyone from him at
  14.79, then follow-up cones 2.05, 4.1 and 6.15 s on, on the proteans' bearings, between them, and on them again; fire
  pairs the supports with a partner (Sinsmoke), lightning spreads everyone (Sinsmite). Powder Mark Trail 19.66 on his
  target; Burn Mark 40.77 on its holder and whoever stands nearest it (r 10). Utopian Sky 31.48: his leap takes him out
  of sight (untargetable 35.46) and fog fills the arena; eight images come 20 y out hidden in it (`HiddenUntilShown`),
  and each shows only while the player is within 7 y of it (warp_end), going again past 8 y (warp_start), checked every
  0.1 s once the client has it (a show sent before is dropped, leaving the player's own hidden); from 38.8 to 49.9
  the fog is weather 4 and the images carry Concealed (1621); three raise their swords at 40.7 (model state 4, one on
  each unsafe axis, either end) and their Blasting Zone lines go off at 49.76; Sinbound Fire III stacks the healers (fire) or Thunder III spreads everyone (lightning) at 50.55. The middle
  image's Cyclonic Break (49.26), Turn of the Heavens from (0, -7.5), Burnt Strike lightning from the west (line, then
  Burnout's wider one) and fire from the north (line, then Blastburn's 12 y throw away from it), eight halos 15 y out
  (small r 5 on one side, large r 10 on the other; the small ones are of the element Turn of the Heavens is not), Bound
  of Faith's two tethers from images at SW and SE (fettered at 75.93, stacks of four at 79.32). He comes back into sight
  in the middle as he turns targetable at 80.64 (warp_end; 0.5.2.18 left him unseen through Fall of Faith). Burnished
  Glory 81.89 and 117.33 (bleed 15 s). Fall of Faith: four tethers at 93.3, 96.5, 99.0 and 101.5 (his first, then images
  NW, N, NE), each fire or lightning; 9 s on each prey is fettered (his own first prey takes the fight's unnamed hidden
  hit 40172 just before), then hit 4.1 s on: fire, a cone stack of four out
  from the middle behind the prey (Sinblaze); lightning, a cone at each of the three nearest it (Bow Shock), a cone that
  catches two killing both. The second Powder Mark Trail 125.83 on the off tank; at 135.7 three towers on one side
  (north to south, one to four each, six in all) and his Burnt Strike down the middle (fire throws everyone 12 y out
  from it, lightning widens it to 20 y); the second Burn Mark 146.81; he falls at 150.3, just before his enrage.
- Every mistake kills through its action: a follow-up cone, a pair or stack short (Stack), a spread or cone shared,
  a Burn Mark on a non-tank, Blasting Zone, Burnt Strike, Burnout, a Brightfire, a tower short (it goes off and its
  Unmitigated Explosion wipes the party).
- The bots' spots (the raidplan's, measured against the clears where it draws none): the clock 6.5 y out (7 for a
  lightning bait, 9.5 for its spreads), fire pairs meeting in the gap between partners (supports a half step
  counter-clockwise, DPS clockwise), lightning a half step clockwise; Burn Mark on an 18 y clock with the off tank at
  40° and R2 at 90°; once the swords rise, whoever's image raised one steps 4 y in (41.1) and waits, the one across
  from them steps in on seeing it (41.9), so the player can read the unsafe axes, and all go at 43.4 to Utopian Sky
  on the safe axis, group one on its western end: fire all four 14 y out, lightning
  the healer 13 y out, the tank 19.5 y and melee and ranged 18.5° right and left of it; Bound of Faith group one
  north and group two south, out of both west lines at (0, ∓12), then 6.5 y toward the small halos, 5.5 y off the
  north line, a step into it (1.3 y) to be thrown 12 y between the small halos, and stacked at 12.5 y; a group
  holding both tethers swaps the higher-priority one and the other group's tank. Fall of Faith's conga 6.5 y west, H1
  H2 MT OT M1 M2 R1 R2 north to south; the first and third preys north of him (5.6 and 7.3 y), the second and fourth
  south, the untethered two by two in conga order; lightning 2 y either side of the front prey (the earlier east in
  the north, west in the south) and the back one 1.7 y behind, fire all behind it; once the front prey is hit the back
  one steps up. Towers: H1 north, R2 middle, H2 south, M1, R1 and M2 with them, one whose tower takes one going to the
  tower of three or four; fire waits 6.5 y out and steps in to be thrown into them, lightning walks straight in; the
  tanks opposite, 10.8 y apart for the second Burn Mark.
- UNVERIFIED: the BGM; that the client voices each battle talk line itself (upstream's FRU lines send no voice line);
  how close a player must be to see an image through Utopian Sky's fog (7 y), that the images
  fade rather than warp in and out; when the images after the fog come (the logs show only their casts); the step-in
  for a raised sword (4 y, its timing and wait); warp_end as
  his return after Utopian Sky; the cones' widths (Cyclonic Break 22.5°, Sinblaze and Bow Shock 60°), Blastburn's
  12 y and that an anti-knockback holds it, the Burnt Strike from the middle drawn from a helper at the arena's north
  end, which seats Sinsmoke pairs and Sinbound Fire stacks pick (supports, healers), how often each tower count comes
  up, and every strat spot the raidplan does not draw.
- Tests: `FruP1FatebreakerScenarioTests` (each rule, the halos' element, both Powder Mark Trails' tanks, only the
  image beside the player showing, his return as he turns targetable, each protean and Bow Shock drawn toward its
  player, the images' bars reaching a client that has them only frames after their spawn) and
  `FruP1FatebreakerLpduAiTests` (both Cyclonic Breaks in each element, every safe axis in both elements, the raised
  swords' seats and then their partners stepping in, Bound of
  Faith on both sides whoever it tethers, every element order of Fall of Faith, every tower count in both elements on
  both sides). Soaks clear: 500 seeds from the pull, 100 from each later part. Gate bucket `fru` (phase `Fru`).
- In-game checks owed: each line heard (here and in every FRU phase), the weather and track, Utopian Sky's images
  showing only up close and him coming back before
  Fall of Faith, the first protean drawn toward everyone, the after-fog images' fire or lightning, the bots' step-in,
  Bow Shock's three cones, the images' and halos' looks and facings, the raised swords' model
  state, the tethers' and markers' looks, the throws' landing, his swings, and the menu's order.

## FRU P2 Usurper
`Scenarios/Fru/P2Usurper/`, "Usurper of Frost", in upstream's `FruZone.P2` phase (its weather and BGM), after
Fatebreaker. One strat, EU `[LPDU] Light PF` (`FruP2UsurperLpduAi`), from the LPDU Discord's P2 raidplans (Diamond Dust
and Mirrors mi0w4jnkggWnOTDT, Light Rampant VI5eMECB1_yN4u8G, the intermission 5HlBHfcjcqn2TjpY) and its strats post,
with Tessan's visual guide for what they leave out. Party-only. Built and tested in the cloud only. Diamond Dust and
Light Rampant play upstream's scenarios' timelines and rules shifted onto the phase's clock (Diamond Dust's 0 at 23.95,
Light Rampant's at 124.85), through their States (`FruP2DiamondDustState`, `FruP2LightRampantState`, each rolled from a
fork of its own), upstream's `FruActions` and `FruHolyPuddles`; the rest, and her swings, are the medians of public
FFLogs clears on a clock whose 10.30 is the first Quadruple Slap's cast (cactbot's 0 at the Usurper's arrival).
- Upstream's Diamond Dust and Light Rampant drills leave the menu; their files and tests stay (`ScenarioRun` builds a
  scenario the catalog lacks).
- Five parts (`FruP2UsurperParts`, Start from): the pull (0), Diamond Dust (23.5, both Quadruple Slaps landed), Mirror,
  Mirror (86.0, after Hallowed Ray), Light Rampant (125.0, after the first Banish III) and the intermission (173.0,
  after the House of Light). A later start spawns her in the middle on the main tank, in her light form from Mirror,
  Mirror on (model state 4 and Transfiguration in the spawn itself: the client drops what comes before it has her), puts
  the party where the strat's last beat before it sent them, and carries the first Quadruple Slap's vulnerability on the
  main tank (Diamond Dust) or four Lightsteeped stacks on everyone (the intermission), each running from when it showed;
  her swings resume as they would.
- The timeline (`Run`, on `PhaseClock`): she arrives in the middle facing north, targetable at 4.06; Quadruple Slap at
  10.30 and 16.94 on her target (the first leaves a 15 s vulnerability, under which her swing needs an invulnerability).
  Diamond Dust: Mirror Image 25.95, Diamond Dust 31.05 with her voice line, the oracle's reflection's Axe or Scythe Kick
  38.90 with its voice line and its line in chat (`FruP2Quotes` through `NpcYells`), Frigid Stone 47.27, Heavenly Strike
  51.57, Sinbound Holy x4 from 55.67, Shining Armor 64.02, Twin Stillness or Silence 66.95 with its voice and chat lines
  (cleaves 70.17, 72.60). Hallowed Ray 78.35, its sign (lockon 525, 78.26) over her in every clear and naming the one
  player it goes at, any of the eight (`FruP2UsurperState.HallowedRay`), as the client draws it from her to whom it names:
  naming nobody it lies under her feet. Then her own beam (83.89; every clear
  has her, not a helper, fire it: its sheet row plays her firing animation, which a helper's unseen model would not
  show), a line 65 y long and 6 wide along her facing at that player, which the party
  shares: she turns to them 0.1 s before (the client plays it along her model's facing, a turn reaching the model a
  frame or more later) and back to the main tank at 85.49. Mirror, Mirror 90.05: a blue mirror on a random eighth 20 y out and two red ones a quarter apart (five
  layouts, `FruP2RedMirrors`); she dashes 8 y out opposite the blue one, her Scythe Kick 101.22 (106.93), the blue
  mirror's at 107.28, the reds' cast then (116.98); the House of Light's cones from the blue mirror and from her at
  their four nearest (107.86, 107.94) and from each red at its four nearest (117.84); Banish III 118.38 (123.48), pairs
  on the supports or the DPS, or spreads. Light Rampant 127.85: upstream's chains, hammers (140.71), curses (143.62),
  towers (143.86), Powerful Light (149.86), orbs' Bursts (152.01, 154.97), centre tower (158.66) and second Banish III
  (161.95); the House of Light at everyone 170.80. The intermission: Absolute Zero 179.27; as its bar ends
  the big ice, an animation of hers that no action plays (3238, `mon_sp038` of her model m0640, 189.34, 20 s long): it
  bursts out from her, grows two wings and breaks 1.2, 6.0 and 13.9 s in, as in a recorded clear. Whatever else she
  plays before its end replaces it, so it waits for the bar's own closing animation (some 0.05 s) and a helper, as in every
  clear, deals the hits meanwhile: Absolute Zero (190.14) and Swelling Frost (192.46)
  throwing everyone 10 y out and freezing them (Deep Freeze 15.76 s). The smaller mountain left in the middle
  (slot 24) shows at 205.24, as the last of hers goes, and hides at 256.5; at 211.0 the ice veil over her with four crystals
  of light 15 y out on the cardinals and four of darkness 8 y out on the intercardinals. Each crystal of darkness aims
  Sinbound Blizzard III's 20° fan at its nearest as its bar starts (221.0, then every ~5.4 s) and the fan stays aimed
  there; each crystal of light drops Hiemal Storm where its nearest stands (222.01, 225.32, 228.66, 231.92), then tethers
  its nearest (226.97) and rays it (232.09, 234.26, 236.34). The crystals of light fall one after another (234.1 to
  237.1, in a rolled order), the veil turns vulnerable with the last (its Invincibility gives way to Vulnerability
  Down, off at 254.06) and falls with Gaia's Icecrusher (256.1). She holds the unnamed Encased (2056, no icon) from
  205.24 to 254.10 with the fight's param, 171, which picks the glow it plays on her (`m0640_bousou_lp`).
- Her lines: "Fools... You would stoke the fires of conflict?" as she turns targetable (4.29), "The Light shall usher in
  peace!" in Diamond Dust (58.87), her own "Reap!" bark (voice line and chat) with her Scythe Kick in Mirror,
  Mirror (101.22). The intermission's, as the clears hear them: hers before Absolute Zero (177.61), then Ryne's and Gaia's
  from nowhere (185.25 to 205.37), Gaia's "Hold on, Ryne!" from her vision (212.93) and her "My power surges!" bark
  with Icecrusher's crystals (232.77), and, as the phase ends, Gaia's, Ryne's (under the Usurper's name) and Gaia's
  (258.21, 264.33, 270.49), which the run waits out.
- Her swings (`BossAutoAttacks`, 3.03 s) go at the main tank while she can be targeted, held through her casts and
  dashes, and land within 0.1 s of the clears' 17 (22.50 to 176.00): the logs' animation locks after a dash (0.8),
  Banish III (1.1), the House of Light (2.8), her own Scythe Kick (0.25) and Light Rampant (2.8) set when each comes.
  She stops following the main tank at each `TakesHerTarget(follow: false)`.
- Every mistake kills through its action: a kick on the wrong side, an icicle, Frigid Stones stacked, a Frigid Needle,
  Heavenly Strike into the wall, a Sinbound Holy or Powerful Light short, a live Holy or hammer puddle (bleeding), a
  look at Shining Armor, a Twin cleave, a Scythe Kick of hers or a mirror's, a Banish pair short or spreads shared, two
  hammer baiters together, a tower left (Inescapable Illumination), a fifth Lightsteeped stack, a curse chain under
  25 y (Refulgent Fate), a Burst orb, the centre tower short, House of Light cones shared, Sinbound Blizzard III's fan
  and Hiemal Storm.
- The bots' spots: Diamond Dust on the spread clock, in or out by the kick and the marked role 3 y off, the stones,
  the knockback 3 y out on the safe edge of the needles, then each light party walks the rim 18 y out for its four
  Holys: clockwise unless the reflection stands one eighth clockwise of the party, then counterclockwise, so that it
  ends opposite or behind the reflection (`OctantsAroundTheRimForHoly`, d = (reflection - knockback) mod 8: 1 goes two
  eighths counterclockwise, 2, 5 and 6 two clockwise, the rest three), and waits 17 y out for the Twin cleaves, sliding
  32 y across the ice past the reflection when it stands beside it; Hallowed Ray stacked on the waymark the party ends
  Diamond Dust by (the one nearest the party's middle as it leaves at 76.7; a later start, which plays no Diamond Dust,
  takes the reflection's eighth for Twin Silence and the opposite one for Twin Stillness, where the party would end):
  the main tank 1.2 y in front of it, three on it, four 1.2 y behind.
  Mirror, Mirror: the tanks and melee under her (the tanks 30° and the melee 90° either side of her outward bearing),
  the healers and ranged 2.8 y in from the blue mirror (the healers 40° and the ranged 70° either side); for the reds
  the tanks and melee at the one nearer her and the rest at the other, each light party on its side; the first Banish
  III's pair or spread spots. Light Rampant: the
  line-up just outside her hitbox (LPDU's post: a curve round the hitbox, so nobody chains wrong; 7.6 y out, the median
  of 30 public EU clears, whose seats stand at the same bearings), where each chain links a player to the nearest one not
  yet chained as they go on (as in all 30; `FruP2UsurperChainTests`), the towers by LPDU's table, the baiters stepping
  their puddles clockwise, the chained walking the rim
  (18.5 y) to the stacks, north side NNE and south SSW, the orbs' safe spots, the centre tower for those on two stacks;
  the House of Light on the spread clock. The intermission: the melee on the crystals of light 18.5 y out and the ranged
  on those of darkness 10.5 y out, stepping 15° side to side at each Hiemal Storm and Sinbound Blizzard bar, the melee
  to the veil after the crystals fall.
- UNVERIFIED: the NpcYell rows as the voice lines' text; each intermission line within half a second of the clears;
  her "Reap!" voiced as the reflection's is; when a Holy puddle arms (1.5 s after showing; no clear has
  anyone in a live one); Hallowed Ray's count (two public pulls live with six in it), whom it goes at
  (FFLogs keeps the sign but not whom it names, and in 111 pulls everybody alive stands in one line; a public wiki says a
  random player) and whether she faces it through her bar; Swelling Frost's throw speed; what Hiemal Storm and Sinbound Blizzard III
  do on a hit (nobody stands in one); the curse chain's limit (between 23 and 25.7); when the mirrors light up and go,
  when the crystals show and how the veil is drawn; that the game plays the big ice's animation on her directly, and
  whether it whitens the floor by itself until slot 24 shows; how often each mirror layout comes up; the centre tower's look as
  players leave it; and every strat spot the raidplans do not draw.
- Tests: `FruP2UsurperScenarioTests` (each rule; Hallowed Ray her own beam at the one its sign names, for all eight; the big
  ice after her bar with nothing of hers during it, slot 24 and her glow as it ends) and
  `FruP2UsurperLpduAiTests` (every first icicle and both kicks with either role marked, every reflection eighth with
  both Twin cleaves and the Hallowed Ray stack on the waymark the party ends by, every mirror layout with both Banishes on either
  role, all 28 hammer baiter pairs with either orb order, every weight slot, every crystal fall order). Soaks clear: 500
  seeds from the pull, 100 from each later part. Gate bucket `fru` (phase `Fru`).
- In-game checks owed: the voice lines with their chat lines (and whether a bubble shows), Hallowed Ray's sign from her to a player
  and its beam down the stack, the mirrors' and crystals' looks and the veil, the floor
  white under the big ice, the mountain after it and her glow, her dashes and turns, the light form, the Swelling Frost throw, her swings, and the menu's order.

## FRU P3 Oracle
`Scenarios/Fru/P3Oracle/`, "Oracle of Darkness", in upstream's `FruZone.P3` phase (its weather and BGM), after the
Usurper of Frost. One strat, EU `[LPDU] Light PF` (`FruP3OracleLpduAi`), from the LPDU Discord's P3 strats post, the
macroless Ultimate Relativity slides and the Apocalypse raidplan (OCGsXXXpUHCT5QiH), with Tessan's visual guide for
what they leave out. Party-only. Built and tested in the cloud only. Ultimate Relativity and Apocalypse play upstream's
scenarios' timelines and rules shifted onto the phase's clock (Ultimate Relativity's 0 at 24.0, Apocalypse's at
104.77), through their States (`FruP3UltimateRelativityState`, `FruP3ApocalypseState`, each rolled from a fork of its
own) and upstream's `FruActions`; the rest, and her swings, are the medians of public FFLogs clears on a clock whose
25.0 is Ultimate Relativity's cast (cactbot's time less 497.4).
- Upstream's Ultimate Relativity and Apocalypse drills leave the menu; their files and tests stay.
- A run starts just before Ultimate Relativity's cast (22.5 on the phase's clock, its cast at 25.0), since 0.5.2.20: Junction,
  Hell's Judgment and her dash to the middle before it aren't played. Two parts (`FruP3OracleParts`, Start from,
  numbered 1 and 2 as remembered settings hold them, 0 having been the pull): Ultimate Relativity (22.5) and
  Apocalypse (101.0, after Black Halo). Either start puts her in the middle, targetable on the main tank, and the
  party where the strat's last beat before it sent them (a ring 2 y out on the spread clock for Ultimate
  Relativity); her swings come as they would (Apocalypse's first at 102.33).
- The timeline (`Run`, on `PhaseClock`): Ultimate Relativity: upstream's fires, Unholy Darkness, Dark Blizzard,
  hourglass lasers and sweeps, the stun and rewind (Dark Eruption, Dark Water, Shadoweye); time comes back at 81.5 (the
  weather, the thawed floor, the hourglasses hidden, then gone at 81.7); Shell Crusher's bar 79.79, the 8-share stack
  on a rolled player at 83.17. Shockwave Pulsar 86.29 (with her voice line) and 155.85; Black Halo 94.46, its marker on
  her, a 90° fan at her target that both tanks share (a non-tank in it dies). Apocalypse: upstream's Spirit in Waiting,
  three Dark Waters (127.57, 146.57, 155.57), Spirit Taker (129.57), the lights from 138.07 rolling every 2 s, Dark
  Eruption 140.77, Darkest Dance on the farthest 148.77 and its knockback from her 151.57. Memory's End's bar 164.53,
  its hit 174.61 (every clear lives through it), and she turns untargetable at 178.08.
- Her lines: Ultimate Relativity's two (24.87, 29.9), Apocalypse's "O Chaotic Dark..." (120.07),
  "Succumb to the darkness!" with the first Shockwave Pulsar and "Shadows fall!" with the second (each its own voice
  line; both played the second's until 0.5.2.21), and the Usurper's "Her awakening is incomplete..." from nowhere as
  the phase ends (180.43), which the run waits out.
- Her swings (`BossAutoAttacks`, 3.03 s) go at the main tank while she can be targeted and he is in reach, held through
  her casts and dashes, and land within 0.3 s of the clears' 9 (86.20 to 162.80; none from 125.50 to 154.74, none after
  162.80). Her bars' animation locks are cut to 1.1 s (Shockwave Pulsar, Spirit in Waiting, Dark Water, Apocalypse) so
  that she swings as each bar ends, as in the logs.
- Every mistake kills through its action, as upstream's drills do: Dark Fires stacked, Unholy Darkness or Dark Water
  short, a fire holder baiting a laser, a laser's sweep, Dark Blizzard's ring, Dark Eruptions overlapping, a look at
  Shadoweye, Shell Crusher short, a non-tank in Black Halo, a Dark Water stack doubled, Apocalypse's lights, Darkest
  Dance on a non-tank, a knockback (Spirit Taker's, Darkest Dance's) into the wall.
- The bots' spots: Ultimate Relativity on the hourglass clock the
  debuffs give (10 s fires SW to SE R1 M1 M2 R2, 30 s fires NW to NE H1 MT OT H2), fires 13.8 y out on the hourglass
  clocks, baits 9.75 y out and 1.7 y aside, the middle 1.3 y out, eruptions and rewinds on their rings; Shell Crusher
  together in the middle. Shockwave Pulsar and Black Halo: the tanks side by side 3.5 y north of her, the rest on a fan
  4 y south. Apocalypse: supports NW and DPS SE as boxes, the main tank on the near ring (8.5 y) to stay in her reach;
  the waters' swaps by LPDU's priority (M1 > M2 > R1 > R2, MT > OT > H1 > H2, the swapped take each other's spots),
  made 0.5 s after Dark Water III's timers show (117.57): the stack markers before them (111.97) name no duration;
  each group on its own colour's safe spoke (supports SW to N, DPS NE to S) for the eruption spread, the lanes and the
  two group stacks; the off tank baits Darkest Dance 16 y out off the group's spoke, the rest wait 2 y from her, 25°
  either side of her line in to the middle by group, and stack back together once the knockback lands.
- UNVERIFIED: what Black Halo's marker (lockon 259) draws; its fan's
  width; the time-comes-back weather, floor and hourglass leave (taken from Crystallize Time's); the centre lights'
  facing for upstream's Rotation 1; the off tank as the Darkest Dance bait (the strat's reading); the main tank staying
  in her reach through the Apocalypse boxes (every clear swings at 110.4 and 118.5); which Pulsar says which line (one
  clear heard); and every strat spot the raidplans do not draw.
- Tests: `FruP3OracleScenarioTests` (each rule, her swings against the clears', her targetable window, the hourglasses
  leaving, either start's Oracle) and `FruP3OracleLpduAiTests` (Ultimate Relativity from every north with four sweep
  masks and either ice, every long and medium holder in each group; Apocalypse from every first lights both ways with
  Spirit Taker on each seat, every way the supports can hold the waters either way round, the swap only once the timers
  show). Soaks clear: 500 seeds from
  Ultimate Relativity, 100 from Apocalypse. Gate bucket `fru` (phase `Fru`). Its tests' times are on the phase's
  clock, turned into run times by `Run(...)`.
- In-game checks owed: Black Halo's marker and fan, time coming back
  (weather, floor, hourglasses), the Pulsar voice line, her swings, and the menu's order.

## FRU P4 Usurper and Oracle
`Scenarios/Fru/P4UsurperOracle/`, "Usurper and Oracle", in upstream's `FruZone.P4` phase (its weather and BGM), after
the Oracle of Darkness. One strat, EU `[LPDU] Light PF` (`FruP4UsurperOracleLpduAi`), from the LPDU Discord's P4 strats
post and its two raidplans (Darklit scWeh81_SDmJyOsn, Crystallize Time "fast dragons" PPZ2sl43DYxq2vZ8), with Tessan's
visual guide for what they leave out. Party-only. Built and tested in the cloud only. Darklit Dragonsong and
Crystallize Time play upstream's scenarios' timelines and rules shifted onto the phase's clock (Darklit's 0 at 12.87,
Crystallize Time's at 84.46), through their States (`FruP4DarklitDragonsongState`, `FruP4CrystallizeTimeState`, each
rolled from a fork of its own) and upstream's `FruActions`; the rest, and the swings, are the medians of public FFLogs
clears on a clock whose 0 is the Usurper turning targetable (Materialization's bar at 5.21). Crystallize Time's
scenario half (`FruP4UsurperOracleScenario.CrystallizeTime.cs`) and the strat's (`FruP4UsurperOracleLpduAi.
CrystallizeTime.cs`) are forks of upstream's with every time as an absolute literal on the phase's clock; the strat's
routes and priority (H2 H1 OT MT | M1 M2 R1 R2, west to east) are upstream's NA ones, which LPDU's fast dragons share.
- Upstream's Darklit Dragonsong and Crystallize Time drills leave the menu; their files and tests stay.
- Three parts (`FruP4UsurperOracleParts`, Start from): the pull (0), Darklit Dragonsong (27.6, both repositioning) and
  Crystallize Time (84.0, after the first Morn Afah). A later start finds the Usurper in dragon form (its transform sent
  once the client has her) with her Great Wyrm, both bosses targetable (from Crystallize Time on their Akh Morn spots,
  3.5 y either side of the middle), the Fragment of Fate and the visions up, and the party where the strat's last beat
  before it sent them.
- The timeline (`Run`, on `PhaseClock`): the Usurper comes on the far side of where the Oracle fell in P3 (on C when
  she fell on A, on A when she fell on C; every clear has her 10 y out on one of the two, facing the middle), on the
  main tank, and turns to it as she wakes (11.5). Materialization's bar 5.21, the Fragment of Fate 16 y north with the Visions of
  Gaia and Ryne beside it as it lands (8.20); she takes dragon form at 14.37 and her Great Wyrm comes at 14.67 beside
  her. Once the party has left Akh Rhai's spots she and the wyrm walk in to 3.5 y from the middle (22.9), and both stand
  in the middle facing north as her unnamed cast (27.67) ends (28.27). Akh
  Rhai 19.47 (a circle under each player, ten repeats from 22.02 every 0.59 s), Drachen Armor, Edge of Oblivion
  (hits 24.2, 63.0, 101.2, 160.2, from the Fragment). The Oracle shows and turns targetable at 25.47. Darklit: upstream's
  chains, towers, Path of Light, curses, Spirit Taker (its jump hits 0.30 s after it starts, as the clears show, not
  upstream's 0.88), Hallowed Wings (she faces north for them: cactbot's call is fixed to the arena), Dark Water and
  Somber Dance on one tank (far 56.66, near 59.92). Akh Morn 65.77 and 148.46, four hits from 4.85 s after the bar
  every 1.07 s: one tank alone takes each (by default the tank without Somber Dance the first, the Somber Dance tank
  the second), the other seven share the other boss's. Morn Afah 73.92 and 156.65, its hit on the Usurper's target at
  80.79 and 163.51, shared by all eight. Crystallize Time from 84.21 as upstream's (the wyrm leaves with the Usurper
  as she hides at 98.56 and comes back at 147.76), then both to their Akh Morn spots. Both fall at 165.77.
- The lines: the Usurper's "Such impediments..." as she comes (5.15), upstream's (her dragon form, Darklit's, the
  visions', Crystallize Time's, "Light and Darkness, gather to me!" with each Akh Morn) and her "You endure? Another
  approach, then..." from nowhere as the arena turns to Pandora's (171.47), which the run waits out; the lines after it
  come in the cut scene and aren't played.
- The swings: the Usurper on her target and the Great Wyrm on the other tank, together, at 22.37, 25.40, 28.43 and
  63.21 and no other time (every clear); the Oracle never swings in P4.
- Any hit on the Fragment of Fate but the ones it takes in every clear (Darklit Dragonsong, Hallowed Wings, Crystallize
  Time's, Maelstrom, Tidal Light, Quietus, the wings' knockback) breaks it and fails the run, as it locks the party out
  of P5 in the game. Every other mistake kills through its action, as upstream's drills do: Akh Rhai stood in, a curse
  or chain short or snapped, a tower soaked alone, Path of Light, Spirit Taker or a firework on the Fragment, the wing's
  half, Dark Water short a body, Somber Dance on a non-tank, a non-tank in a solo Akh Morn or anyone in both, Morn Afah
  short of the whole party, and every Crystallize Time rule upstream's drill has. Its two wing knockbacks at the end
  (138.16, 142.76) spare whoever holds a knockback immunity (Arm's Length, Surecast), as retail's do, so a player who
  stands wrong for them may use one.
- Settings (`FruP4UsurperOracleSettingsWindow`): Start from; where the Oracle fell (A or C); Darklit (your chain, your Dark Water, the wings' side,
  Spirit Taker's target, the Somber Dance tank); Akh Morn (which tank takes each alone); Crystallize Time (your
  debuffs, the slowed hourglasses, the last safe corner, Spirit Taker's target).
- The bots' spots: a ring 4 y out on the spread clock for the pull, then all eight stacked on the waymark by her for Akh
  Rhai (3 when she comes on C, 1 on A), stepping in to the middle once its spots are taken (19.6). Darklit's
  lineup (tanks west, healers north, DPS south and east); the chained to their towers (the healer plants north, whoever
  is chained to a healer goes south); the four unchained bait the cones east and west and hold the waters north and
  south (the free water swaps within its pair to take the side away from the chained one's); Spirit Taker's spread
  around the middle clear of the Fragment; the water stacks 4 y in on the safe side, the Somber Dance tank out 17 y on
  it. Akh Morn: the solo tank 6.5 y south, the rest in the middle; Morn Afah all in the middle. Crystallize Time:
  upstream's NA routes, then LPDU's Spirit Taker spread around the rewind corner at least 9 y from the Fragment.
- UNVERIFIED: the Oracle's fall on A or C as what puts her on the other (the clears put her on the far half from
  where the Oracle was last seen); the Fragment and visions appearing as Materialization lands; whether the scripted swings wait for reach;
  the Great Wyrm leaving and coming back with the Usurper through Crystallize Time; when she turns north for the wings;
  Morn Afah needing all eight (every clear has all eight in it); the unsoaked tower's punishment; and every strat spot
  the raidplans do not draw.
- Tests: `FruP4UsurperOracleScenarioTests` (each rule, the swings, bars and hits against the clears', the targetable
  windows, the wyrm's coming and going, her coming on either side and walking in, knockback immunity through the
  wings, a later start's bosses) and
  `FruP4UsurperOracleLpduAiTests` (the Akh Rhai stack on 3 or 1 from every seat, Darklit whoever
  the chains bind, wherever the waters fall and whoever Spirit Taker jumps on, either wing; every Somber Dance and Akh
  Morn tank pick; Crystallize Time from every last corner and every debuff the player can hold). Soaks clear: 500
  seeds from the pull, 100 from each later part. Gate bucket `fru` (phase `Fru`).
- In-game checks owed: her coming on A or C and walking in, Materialization and the Fragment, her dragon form and wyrm, the Oracle showing, the wings'
  facing, both Akh Morns and Morn Afahs, the wyrm through Crystallize Time, both falling, and the menu's order.

## FRU P5 Pandora
`Scenarios/Fru/P5Pandora/`, "Pandora", in upstream's `FruZone.P5` phase (its weather and BGM), after the Usurper and
Oracle. One strat, EU `[LPDU] Light PF` (`FruP5PandoraLpduAi`), from the LPDU Discord's P5 strats post, its Wings+Tower
slides and cheat sheet, with Tessan's visual guide for what they leave out. Party-only. Built and tested in the cloud
only. Each cycle's Fulgent Blade and the first two cycles' Paradise Regained and Polarizing Strikes play upstream's
scenarios' timelines and rules shifted onto the phase's clock (`FruP5PandoraState.FulgentBladeAt`, `ParadiseRegainedAt`,
`PolarizingStrikesAt`), each cycle rolled anew from a fork of its own through their States
(`FruP5FulgentBladeState`, `FruP5ParadiseRegainedState`) and upstream's `FruActions`; the rest, and the swings, are the
medians of public FFLogs clears on a clock whose 0 is Pandora turning targetable (Fulgent Blade's bar at 5.20). Upstream's
NA strats for both are LPDU's (G1 left of her for Akh Morn, healers in the first tower, M1 and R1 the relative
north-west tower, M2 and R2 the north-east, the dark wing's tank west of the first tower; the lines' order T, M, R, H,
G1 on her left), so the strat plays their spots and times, shifted.
- Upstream's Fulgent Blade and Paradise Regained drills leave the menu; their files and tests stay.
- Six parts (`FruP5PandoraParts`, Start from): the pull (0), Paradise Regained (39.5, after Akh Morn), Polarizing
  Strikes (65.0, after the last tower), Pandora's Box (98.0, after the last echo), the second cycle (116.5, after the
  Box lands) and the third (207.0). A later start finds Pandora in the middle, targetable, on the main tank, the party
  where the strat's last beat before it sent them and the gauge as the clears' creep leaves it (full before the Box,
  then what has come back since the tank's limit break 3 at 107.7).
- The timeline (`Run`, on `PhaseClock`): Fulgent Blade 5.20, 118.39 and 209.02 (the exalines, then Akh Morn's bar at
  30.12, 143.30 and 233.93 and its stacks 8.07 s on); Paradise Regained 42.41 and 159.74 (towers 56.81, 60.32, 63.83
  and 117.33 s later; the first wing's cleave with the first tower, the second's 19.22 s after the bar, 0.18 s sooner
  than upstream's, each buster 0.8 s after its cleave); Polarizing Strikes 71.37 and 183.37 (her bar starts facing
  north, where the tanks turned her, and she holds it; the first lines 6.56 s on, rounds every 4.6 s); Pandora's Box
  100.20 (12 s bar, lands 114.51); Paradise Lost 250.41 (12 s bar; a helper's unseen 21.5 s bar,
  `P5ActionId.ParadiseLostEnrage`, lands at 271.91).
  Pandora keeps facing the main tank but from Paradise Regained's bar to Polarizing Strikes' last echo.
- The lines: Pandora's "I'll never stop..." as she comes (1.2); in the first cycle only (the second plays none, as
  the clears show), hers, Ryne's and Gaia's around Paradise Regained (42.28, 48.38, 53.51) and Gaia's at Polarizing
  Strikes (90.47); then Ryne's "Yes, together!" (96.0), Pandora's two as her Box comes (103.8, 108.4), Ryne's, Gaia's
  and Pandora's after it (133.96 to 146.0) and the six around Paradise Lost (234.2 to 261.36). Ryne and Gaia speak
  from nowhere, Pandora from her.
- The swings: hers at 3.06, the five from 14.34 to 26.96 (every 3.15 s), 41.25, 66.07, 69.23, 93.88, 97.04, the five
  from 127.52, 154.45, 157.61, 205.88, the five from 218.16, 245.07 and 248.23, and no other time (every clear). Her own
  hits no one: a helper's lands on each living tank 0.71 s later.
- The limit breaks (`TopP6LimitBreaks`, as TOP P6's and UWU P4's): the gauge is full from the pull to the Box and then
  creeps back by a full gauge's worth in 409 s, as the clears' does; Paradise Lost's bar fills it 0.49 s after it ends
  (262.89, every clear). Pandora's Box kills everyone without a tank's limit break 3 up at least 1.0 s as it lands
  ("press it on the D of \"Pandora's Box\""). A melee limit break 3 on Pandora that resolves after Paradise Lost's bar
  starts fells her 2.27 s on, as it lands; still standing at 271.91, the enrage kills everyone. LPDU's tank is the main
  tank's warrior (WAR > DRK > PLD > GNB), its melee M1; the settings move either to the other seat. Bots press theirs at
  107.70 and 262.99 (the clears' melee started theirs from 263.5); a headless run presses the player seat's unless a test
  sets the internal `PlayerPressesItsOwnLimitBreaks`.
- Every other mistake kills through its action, as upstream's drills do: an exaline strip, an Akh Morn stack short a
  body or both stacks on one player, a tower soaked by fewer than two or two towers by one, a non-tank in a wing cleave
  or under its buster, one tank taking both cleaves, a line short a body, its front bait taking a colour twice, standing
  in both lines or in an echo.
- Settings (`FruP5PandoraSettingsWindow`): Start from; Fulgent Blade (the starting pocket, mirrored), in every cycle;
  Paradise Regained (the first wing, the second tower's side), in both; the limit breaks (the Box's tank, Paradise
  Lost's melee).
- The bots' spots: a ring 6 y out on the spread clock for the pull, Pandora's Box and between cycles (4 y for Paradise
  Lost); then upstream's NA spots: the exalines' pocket and dodges, the light parties' Akh Morn stacks, the stack under
  the first tower, both wings' spots, the tanks' preposition north of her (the first cycle only: the second's last tower
  goes off after it would start) and the line spots.
- UNVERIFIED: each line within half a second of the clears; the gauge at the pull (full; the clears had 2.0 to 2.9
  bars) and its creep; when a melee limit break 3
  lands on Pandora after its effect (UWU's Lahabrea's 2.27 s); that she holds north through Polarizing Strikes; whether
  the scripted swings wait for reach; the 1.0 s a tank limit break 3 needs before the Box; and every strat spot the
  slides do not draw.
- Tests: `FruP5PandoraScenarioTests` (each rule, both limit breaks pressed right, late, never and at the wrong target,
  the swings, bars and hits against the clears', the gauge, her fall, a later start's Pandora and gauge) and
  `FruP5PandoraLpduAiTests` (every exaline pattern and Akh Morn pick, the third cycle's, every tower turn, side and
  wing in both cycles, either tank and melee, the human in every seat). Soaks clear: 500 seeds from the pull, 100 from
  each later part. Gate bucket `fru` (phase `Fru`).
- In-game checks owed: the exalines and Akh Morn in each cycle, the towers and wings, her facing through Polarizing
  Strikes, Pandora's Box with a tank's limit break 3, Paradise Lost's bar filling the gauge, her fall, and the menu's
  order.
