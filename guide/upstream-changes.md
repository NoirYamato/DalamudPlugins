# What NoirMech changes in upstream

NoirMech is a fork of [AnoMech](https://github.com/anomek/AnoMech). `AGENTS.md` is upstream's guide and stays
byte-identical to upstream but for one bullet of NoirMech's, on cloud sessions; `CLAUDE.md` and `guide/` add only what NoirMech
changes. NoirMech stands on upstream's release v0.5.3.0 (`75bbf5e`), so `git diff v0.5.3.0` shows every NoirMech
change. The fights' are here; the engine's and the features' are in `guide/upstream-changes-engine.md`:
- TOP P1 (`guide/top/p1.md`): the Omega scenario (`Scenarios/Top/P1Omega/`) with an `[LPDU] Light PF` strat and Start from, the
  `TopZone.P1` phase, `TopP1Constants.cs` and `TopP1Actions.cs` (P1 ids and actions, kept out of upstream's
  `TopConstants.cs` and `TopActions.cs`); in upstream's `ScenarioCatalog.cs`, a `using` and its entry ahead of P2;
- TOP P2 (`guide/top/p2.md`): "Omega-M and Omega-F" (`Scenarios/Top/P2OmegaMF/`), the whole phase as one scenario in upstream's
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
- TOP P3 (`guide/top/p3.md`): the Intermission, Hello World and Monitors scenarios with `[LPDU] Light PF` strats, played as one,
  "Omega Reconfigured" (`Scenarios/Top/P3OmegaReconfigured/`), the three off the menu, the `TopZone.P3` phase,
  `TopP3Constants.cs` and `TopP3Actions.cs` (P3 ids and actions, kept out of upstream's `TopConstants.cs` and
  `TopActions.cs`);
- TOP P4 (`guide/top/p4.md`): the whole phase as one scenario, Blue Screen, with an `[LPDU] Light PF` strat, the `TopZone.P4` phase,
  `TopP4Constants.cs` and `TopP4Actions.cs` (P4 ids and actions, kept out of upstream's `TopConstants.cs` and
  `TopActions.cs`);
- TOP P5 Delta (`guide/top/p5.md`):
  - the EU `[LPDU] Light PF` strat (`TopP5DeltaLpduAi`), listed first in `AiStrats` so EU and it are the default
    pick; upstream's strat is index 1 and gains `Group => "NA"`, the automarkers and a turn by the eye's `Turn` in
    `AdjustEyePosition`, all of which upstream's Tuufless strat, its subclass at index 2, inherits;
  - `TopP5DeltaCloseJobs.cs` (`guide/top/p5.md`), called once each from upstream's `SeatTethers` and `Validate`;
  - small edits to upstream's Delta State, overrides, settings window and scenario and to
    `Multiplayer/Protocol.cs`: the Automarkers setting, the State's forced-band flags and their replay fields, the
    tether seating order, and the eye on all four cardinals. For the eye, `NorthSouth` gains `Turn`, `East`,
    `West`, `Cardinals` and `WithEffectIndex`; the State rolls one of the four; the scenario turns the beetle, the
    Final, the eye unit and the arm units by `Turn` and, for eye S, mirrors the arms' facing with their spots; and
    the replay's `EyeSpawnIsNorth` became `EyeSpawnEffectIndex`;
- TOP P5 Omega (`guide/top/p5.md`): the EU `[LPDU] Light PF` strat (`TopP5OmegaLpduAi`), listed first in `AiStrats` so EU and
  it are the default pick; upstream's strat is index 1 and gains `Group => "NA"`, and its scenario tests pass
  `NaStrat = 1`;
- TOP P5 Sigma (`guide/top/p5.md`, played only in Run: Dynamis): the EU `[LPDU] Light PF` strat (`TopP5SigmaLpduAi`), upstream's
  strat under LPDU's name and group, listed first in `AiStrats`; upstream's strat is index 1 and gains
  `Group => "NA"`, which its Tuufless strat, a subclass at index 2, inherits;
- TOP P5 Run: Dynamis (`guide/top/p5.md`): upstream's Delta, Sigma and Omega played as one, "Run: Dynamis"
  (`Scenarios/Top/P5RunDynamis/`), with Omega's Solar Rays and swings between them and Blind Faith after them (`TopP5Actions.cs` and
  `TopP5Constants.cs`, kept out of upstream's `TopActions.cs` and `TopConstants.cs`); in upstream's three scenarios a `Play` that takes up the Omega the part before left and
  rolls from a fork of the run's stream, in Omega's the second Hello World's order dealt as the first goes off, a hook in
  Sigma's strat for its signs (`PlaceSigns`), and in Sigma's and Omega's overrides and States a pin of the seats the part
  before left Quickening Dynamis on (`TopDynamis.cs`); upstream's three entries off the menu, their files and tests
  kept; in Core, `Core/Game/Party/HeardInvulnerabilities.cs` (a human tank's own invulnerability heard with "Resolve
  your own actions" off) and, in `TankPresses`, a debug-driven player's invulnerability status put on as a bot's is,
  `HasAnInvulnerability`, and a stand-in tank job whose status is put on a seat whose own job has none;
- TOP P6 (`guide/top/p6.md`), in upstream's `TopZone.P6` phase:
  - the P6 Gauntlet (`Scenarios/Top/P6Gauntlet/`, shown as "Alpha Omega"), all of P6 as one scenario with an
    `[LPDU] Light PF` strat. It
    takes the place of every P6 entry in `ScenarioCatalog`, upstream's Exasquares/WC2 included: upstream's
    `P6WaveCannon2/` files are as v0.5.3.0 has them, off the menu, and their tests still run because
    `tests/AnoMech.Tests/Support/ScenarioRun.cs` constructs a scenario the catalog lacks;
  - in upstream's `TopActions.WaveCannonProtean`, `atImpact` on the lasers' Magic Vulnerability Up, so a laser of the
    next set still finds it (`guide/top/p6.md`);
  - `TopP6Constants.cs` and `TopP6Actions.cs` (P6 ids and actions, kept out of upstream's `TopConstants.cs` and
    `TopActions.cs`), `TopP6Mechanics.cs` (Alpha Omega and the attacks it plays), `TopP6LimitBreaks.cs` (a run's
    limit breaks and their gauge), `TopP6LpduAi.cs` (strat pieces) and `TopP6UnlimitedWaveCannonRows.cs` (settings
    rows);
  - a human tank's own mitigation at Cosmo Dive and Wild Charge, asked only of a tank's job (`guide/top/p6.md`): Cosmo Dive calls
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
- TEA P1 (`guide/tea/p1-pull.md`, `guide/tea/p1-living-liquid.md`,
  `guide/tea/p1-limit-cut.md`): in upstream's `TeaZone.cs`, NoirMech's `P1` phase (Fair Skies, BGM 706) beside upstream's `I1`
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
- TEA P2 (`guide/tea/p2.md`), in a `P2` phase of NoirMech's in upstream's `TeaZone.cs`, between `P1` and `I1`, on upstream's
  `TeaConstants.Weather.FairSkiesP2` and `TeaConstants.Bgm.P2`: `TeaP2Constants.cs`, `TeaP2Actions.cs`,
  `TeaP2Mechanics.cs` (Brute Justice, Cruise Chaser and the attacks they play), `TeaP2Nisi.cs`, `TeaP2Compressed.cs` and
  `TeaP2Tornado.cs` (the Final Decree Nisi, the compressed debuffs and the phase's tornadoes), `TeaP2Sludge.cs`,
  `TeaP2Mines.cs`, `TeaP2Ice.cs`, `TeaP2GelidGaol.cs` and `TeaP2Enumerations.cs` (Missile Command's sludge, unseen
  mines, ice, Gelid Gaol and Enumerations), `TeaP2PlasmaShield.cs` (the Verdict part's Plasma Shield), `TeaBossCone.cs`
  (a boss's cone fired at a player, the Verdict part's Flarethrower, a piece TEA's later phases are to share) and one
  scenario, `P2Bjcc/`, "P2 BJCC", with an `[LPDU] Light PF` strat, which plays the phase from J Kick to both bosses'
  fall in four parts; in upstream's `ScenarioCatalog.cs`, a `using` and one entry, after Living Liquid;
- `Core/EnemyActions/OnlyThose.cs`, an `ITargetAdjustment` for an area that hits only whom the scenario knows (UCoB's
  Tempest Wing on its tethers' holders, TEA P4's Surety on one pair of several);
- TEA P3 Wormhole (`guide/tea/p3.md`), off the menu since Alexander Prime plays it: the EU `[LPDU] Light PF` strat
  (`TeaP3WormholeLpduAi`), listed first in upstream's `AiStrats`; upstream's NAUR strat is index 1 and gains
  `Group => "NA"`, and upstream's `TeaP3WormholeScenarioTests` pass `NaStrat = 1` and read the run's scenario off
  `Game.ActiveScenario` rather than the catalog;
- TEA P3 Alexander Prime (`guide/tea/p3.md`), in upstream's `TeaZone.P3` phase: `TeaP3Constants.cs`, `TeaP3Actions.cs`,
  `TeaP3Mechanics.cs` (Alexander Prime, Brute Justice, Cruise Chaser and their comings and goings), `TeaP3Stasis.cs`,
  `TeaP3Busters.cs`, `TeaP3AutoAttacks.cs`, `TeaP3Plasmaspheres.cs`, `TeaP3TrueHeart.cs`, `TeaP3Inception.cs`,
  `TeaP3Wormhole.cs` (upstream's Wormhole on the run's own bosses, through upstream's `TeaActions` and `LimitCut`) and
  `TeaP3DivineJudgment.cs`; in `TeaPresses.cs`, a tank's limit break 3 (`TankLimitBreak3`, and a human's heard press
  covering the party); and one scenario, `P3AlexanderPrime/`, "Alexander Prime", with an `[LPDU] Light PF` strat, which
  plays the phase from Temporal Stasis to Divine Judgment's last blow in four parts; in upstream's `ScenarioCatalog.cs`,
  a `using` and one entry, after BJCC, in place of upstream's Wormhole; in upstream's `README.md`, its line under TEA;
  and in `tools/test.ps1`, `-Phase TeaP3` and its buckets;
- TEA P4 (`guide/tea/p4.md`), in a `P4` phase of NoirMech's in upstream's `TeaZone.cs`, after `P3`, on weather 108 (UNVERIFIED
  against 132), BGM 726, the floor P3's thaw leaves and the arena's clocks started: `TeaP4Constants.cs`,
  `TeaP4Actions.cs`,
  `TeaP4Mechanics.cs` (Perfect Alexander and the attacks he plays), `TeaP4AutoAttacks.cs`, `TeaP4FinalWord.cs`, `TeaP4Ordained.cs` and
  `TeaP4OpticalSight.cs` (the Final Word's march, Ordained Motion and Stillness and the Reprobations),
  `TeaP4Projections.cs` (Fate Calibration's projections and clones: the crosses, the J Jumps, Radiant Sacrament),
  `TeaP4Busters.cs` (Ordained Capital Punishment and Ordained Punishment), two pieces TEA's phases share,
  `TeaPlaints.cs` (the Plaints) and `TeaTankShare.cs` (a tank buster shared round one point, through which P2's Double
  Rocket Punch in `TeaP2Mechanics.cs` is now decided), three members of `TeaBoss.cs` (`TurnUntargetable`, `WarpOut`,
  `WarpIn`), `TeaP4Judgment.cs` (Almighty Judgment, Irresistible Grace and Temporal Prison), and one scenario,
  `P4PerfectAlexander/`, "Perfect Alexander", with an `[LPDU] Light PF` strat, which plays the phase from his turning
  targetable to the end of his enrage in five parts; in upstream's
  `ScenarioCatalog.cs`, a `using` and one entry, after Alexander Prime; in upstream's `README.md`, its line under TEA, as
  P1's to P3's have theirs; in `tools/test.ps1`, `-Phase TeaP4`, P4's buckets and a
  TEA phase on every TEA bucket; and in the test support, `TimelineRun`'s `LongFrames` and `EachFrame` and
  `tests/AnoMech.Tests/Core/Native/Fakes/FakePlayerPresses.cs`;
- UWU P1 Garuda (`guide/uwu/p1.md`), in a `Garuda` phase of NoirMech's in upstream's `UwuZone.cs` ("P1", ahead of `Titan`), with its
  "LPDU v2.0" waymark preset first: `UwuLight.cs` (a fallen primal's light), a primal's swings (now
  `Core/Game/BossAutoAttacks.cs`, which FRU's bosses share) and one scenario, `P1Garuda/`, "Garuda", with an `[LPDU] Light PF` strat, from the pull to her fall; in upstream's
  `UwuConstants.cs` the LPDU waymarks, two status ids, the bubble's and the light's EObj ids, Garuda's auto-attack and
  her lines; in `UwuActions.cs` Garuda's P1 attacks and Gigastorm's bar; in `UwuUtils.cs` `IsWoken`,
  `ChargeOrAwaken` and `ChargesToAwaken`; in `ScenarioCatalog.cs`, a `using` and one entry, the first of
  UWU's; in upstream's `README.md`, its line under UWU;
- UWU P2 Ifrit (`guide/uwu/p2.md`), in NoirMech's `Ifrit` phase of upstream's `UwuZone.cs` ("P2", after Garuda's): one scenario,
  `P2Ifrit/`, "Ifrit", with an `[LPDU] Light PF` strat, from his first dash to his fall; in upstream's
  `UwuConstants.cs` his lines, auto-attack and nail summon; in `UwuActions.cs` his P2 attacks, his swing and nail
  summon, Incinerate's impact delay, Inferno Howl's lock and its form before he is woken; in `ScenarioCatalog.cs`, a `using` and one entry after
  Garuda's; in upstream's `README.md`, its line under UWU;
- UWU P3 Titan (`guide/uwu/p3.md`), in upstream's `Titan` phase of `UwuZone.cs` ("P3"), with `ArenasSwitchedAfterTitan` there (the
  arenas his fall switches): one scenario, `P3Titan/`, "Titan", with an `[LPDU] Light PF` strat, from his landing to
  his fall; in upstream's `UwuConstants.cs` a helper's BNpcBase and his four lines; in `UwuActions.cs` his P3 attacks
  (the landing Geocrush, Earthen Fury, the busters, his Weight of the Land and Landslide bars, P3's Tumult) and Rock
  Throw's lock (2.1 to 0.9 s, as his swings show); in `ScenarioCatalog.cs` its entry in place of upstream's Titan
  Gaols, whose files and tests stay, off the menu; in upstream's `README.md`, its line under UWU in place of Titan
  Gaols';
- UWU P4 Ultima (`guide/uwu/p4.md`), in NoirMech's `UltimaWeapon` phase of upstream's `UwuZone.cs` ("P4", after Titan's): one
  scenario, `P4Ultima/`, "Ultima Weapon", with an `[LPDU] Light PF` strat, from Titan's fall to Ultima's in five parts
  and a "Start from" row; in upstream's `UwuConstants.cs` Lahabrea's and the bits' rows, his lines, P4's action and
  status ids and the Ultima Aether gauge's; in `UwuZone.cs`'s `Run`, what takes P4's gold and gauge off before every UWU
  run (0x40 and the gauge's removal); in `UwuActions.cs` P4's attacks and limit breaks; in `ScenarioCatalog.cs` its entry in place of
  upstream's Ultimate Predation, Annihilation and Suppression, whose files and tests stay, off the menu (upstream's
  `UltimatePredationScenarioTests` reads `ActiveScenario` for it); in upstream's `README.md`, its line under UWU in
  place of those three;
- FRU P1 Fatebreaker (`guide/fru/p1.md`), in a `P1` phase of NoirMech's in upstream's `FruZone.cs` (ahead of upstream's `P2`), with
  NoirMech's "LPDU" waymark preset first: `FruLpdu.cs` (the LPDU strat's preset, spread clock, colour pairs and light
  parties, which every FRU phase of NoirMech's reads), and one scenario, `P1Fatebreaker/`, "Fatebreaker", with an
  `[LPDU] Light PF` strat, from the pull to his fall in four parts and a "Start from" row, its ids and actions in
  `FruP1Constants.cs` and `FruP1Actions.cs` (kept out of upstream's `FruConstants.cs`); in `ScenarioCatalog.cs`, a
  `using` and one entry, the first of FRU's; in upstream's Core, a knockback away from a line
  (`EnemyActionEffects.PushAwayFromLine`, through a `source` on `KnockbackEffect` and `EnemyActionContext.Knockback`);
  in upstream's `README.md`, its line under FRU;
- FRU P2 Usurper (`guide/fru/p2.md`), in upstream's `FruZone.P2` phase: one scenario, `P2Usurper/`, "Usurper of Frost", with an
  `[LPDU] Light PF` strat, from her arrival to the ice veil's fall in five parts and a "Start from" row, playing
  upstream's Diamond Dust and Light Rampant on its own clock through their States, actions and puddles, its own ids
  and actions in `FruP2Constants.cs` and `FruP2Actions.cs`; in `ScenarioCatalog.cs` its entry in place of upstream's
  Diamond Dust and Light Rampant, whose files and tests stay, off the menu; `Scenarios/NpcYells.cs` (a boss's line
  printed in chat from the NpcYell sheet), which UCoB's `UcobQuotes.cs` now calls too; in upstream's
  `README.md`, its line under FRU in place of those two;
- FRU P3 Oracle (`guide/fru/p3.md`), in upstream's `FruZone.P3` phase: one scenario, `P3Oracle/`, "Oracle of Darkness", with an
  `[LPDU] Light PF` strat, from Ultimate Relativity to Memory's End in two parts and a "Start from" row, playing upstream's
  Ultimate Relativity and Apocalypse on its own clock through their States, its own ids and actions in
  `FruP3Constants.cs` and `FruP3Actions.cs`; in `ScenarioCatalog.cs` its entry in place of upstream's Ultimate
  Relativity and Apocalypse, whose files and tests stay, off the menu; in upstream's `README.md`, its line under FRU in
  place of those two;
- FRU P4 Usurper and Oracle (`guide/fru/p4.md`), in upstream's `FruZone.P4` phase: one scenario, `P4UsurperOracle/`, "Usurper
  and Oracle", with an `[LPDU] Light PF` strat, from Materialization to their fall in three parts and a "Start from"
  row, playing upstream's Darklit Dragonsong and Crystallize Time on its own clock through their States, its own ids
  and actions in `FruP4Constants.cs` and `FruP4Actions.cs`; in `ScenarioCatalog.cs` its entry in place of upstream's
  Darklit Dragonsong and Crystallize Time, whose files and tests stay, off the menu; in upstream's `README.md`, its
  line under FRU in place of those two;
- FRU P5 Pandora (`guide/fru/p5.md`), in upstream's `FruZone.P5` phase: one scenario, `P5Pandora/`, "Pandora", with an
  `[LPDU] Light PF` strat, from her turning targetable to her fall, all three cycles, in six parts and a "Start from"
  row, playing upstream's Fulgent Blade and Paradise Regained on its own clock through their States, with TOP P6's
  `TopP6LimitBreaks` for the gauge and the limit breaks, its own ids and actions in `FruP5Constants.cs` and
  `FruP5Actions.cs`; in `ScenarioCatalog.cs` its entry in place of upstream's Fulgent Blade and Paradise Regained,
  whose files and tests stay, off the menu; in upstream's `README.md`, its line under FRU in place of those two;
- DSR (`guide/dsr/`), `Scenarios/Dsr/`: seven whole-phase scenarios of NoirMech's, each with an `[LPDU] Light PF` strat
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
- the four-player duties (`guide/four-player.md`): a zone's kind, room and seats on upstream's `IZone`, the party's seats
  (`Core/Game/Party/PartySeats.cs`) through upstream's roster, party, rolls and strat moves, `RectangleArena`,
  `Scenarios/BossRoom.cs`, the menu by kind and duty and the light Role pick in `MainWindow`, and the move between a
  dungeon's rooms in `RunController`; and their fights, so far Another Sil'dihn Subterrane's Silkie, Gladiator and
  Zeless Gah (`guide/ass/`), in `Scenarios/Ass/`, Another Mount Rokkon's Shishio, Gorai and Moko (`guide/amr/`),
  in `Scenarios/Amr/`, Another Aloalo Island's Ketuduke, Lala and Statice (`guide/aai/`), in `Scenarios/Aai/`, Another
  Merchant's Tale's Darya, Lone Swordmaster and Pari (`guide/amt/`), in `Scenarios/Amt/`, and The Final Verse at forty offerings
  (`guide/tfv/quantum-40.md`), in `Scenarios/Tfv/`;
- UCoB (`guide/ucob/`), in upstream's `UcobZone` and its `P5` phase: NoirMech's "Neurolinks + Dives" waymark preset ahead of
  upstream's Aether Markers, the seats every UCoB strat places by (`UcobSeats.cs`), P5's ids and actions added to
  upstream's `UcobConstants.cs` and `UcobActions.cs`, `Core/Game/Party/TankPresses.cs` (a tank's invulnerability and
  limit break 3, pressed for a seat as a player presses them), P1's fight-wide pieces (`UcobNeurolinks.cs`,
  `UcobTwisters.cs`, `UcobLiquidHell.cs`, `UcobHatches.cs`), P2's (`UcobElements.cs`, `UcobPuddles.cs`,
  `UcobQuotes.cs`) and five scenarios, `P1Twintania/` "Twintania", `P2Nael/` "Nael deus Darnus",
  `P3BahamutPrime/` "Bahamut Prime", `P4TwintaniaNael/` "Twintania and Nael" and `P5GoldenBahamut/` "Golden Bahamut",
  each with an `[LPDU] Light PF` strat, and `UcobZone.P1`, `UcobZone.P2`, `UcobZone.P3` and `UcobZone.P4`, each on its
  own weather (`UcobZone.TwintaniasWeather` and the rest, with `UcobZone.TurnTo` and the arena objects' beats each phase
  plays, `guide/ucob/shared.md`), and in upstream's `UcobConstants.cs` the helper's model the unseen casters take
  (`ModelCharaId.Unseen`) and the bosses' own timelines (`TimelineId`: Twintania's armour breaking, the dragons
  leaving, Bahamut Prime's arrival, rise and Golden Bahamut's show), played with the warps through
  `Core/Game/Warps.cs`, which waits for a spawn to land before it plays one. In upstream's `ScenarioCatalog.cs` they take the place of
  upstream's P5 Exaflares drill (their `using`s and entries, P1 first); the drill's State takes its boss cast's time and its strat a spot along the lanes to hold and the run's start on Golden Bahamut's clock (`runStartsAt`), all defaulting to upstream's,
  so its files and tests stay, off the menu; and in upstream's `README.md`, their lines under UCoB in place of the
  drill's.

Keep upstream files as close to upstream as possible so release merges stay easy.
