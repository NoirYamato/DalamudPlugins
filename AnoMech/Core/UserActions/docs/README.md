# UserActions coverage — overview

How completely the `UserActions` module resolves each job's **client-observable, non-damage**
behaviour (job gauges, status grants/procs, combo advancement, button swaps, cast interrupts).
Damage, healing, and mitigation numbers are out of scope by design.

Two layers resolve a player's own actions client-side:
- **Data table** (`JobActions.cs`) — per-action scalar gauge writes, status grants, linear-combo
  gates, proc chances, status clears, gauge spends (`CostGauges`, keyed on `(job, costType)`), and
  passive/decay gauges (`TimedGauges`).
- **Per-job state handlers** (`Jobs/<Job>StateHandler.cs`, one `IUserActionHandler` each) — the
  non-scalar gauge state a scalar can't hold: bitfields, packed bytes, enums, arrays. Present for
  SAM (Sen/Kaeshi), BLM (elemental gauge), SMN (trance/attunement), AST (cards), MNK (beast
  chakra/nadi), PCT (canvas/motifs), DNC (dance steps), VPR (serpent/dread combos), BRD (songs/codas),
  RPR (Enshroud's time, Immortal Sacrifice), WAR (Burgeoning Fury).

What an action gives follows the player's level (`ActionLevel.OfPlayer`), which the zone load syncs down
to the duty's: a follow-up is readied only where it exists (`Unlocks`), an older form is given where it
doesn't (`Before`, `SyncedTankCooldowns`). Each action's animation lock is in `ActionLock`.

One doc per job in this folder lists every action with a ✅/⚠️/❌/➖ mark and a short list of what
doesn't work. Marks: ✅ works · ⚠️ partial · ❌ not simulated · ➖ nothing to simulate.

## Per-job state

| Job | Remaining gaps |
|-----|----------------|
| DRG | none (fully simulated) |
| GNB | Bloodfest temporary cartridge cap→6 not modelled (cosmetic) |
| BLM | none (replayed against a real pull) |
| DNC | Improvisation → Rising Rhythm status |
| PCT | Rainbow Bright never granted |
| SMN | Aethercharge below level 58 |
| VPR | Last Lash press count unconfirmed; a coil window or a Generation doesn't run out by itself |
| RDM | unbalanced-mana coupling |
| PLD | Holy Spirit/Circle double-consume Divine Might + a Requiescat stack; Intervention's extra 10% under Rampart or Guardian |
| SGE | Addersting never generated (Toxikon unusable) |
| WHM | none (fully simulated) |
| SAM | Meditate's channeled Meditation/Kenki build |
| WAR | Defiance icon |
| MCH | Flamethrower channel; Hypercharge over-drains Heat; Full Metal Field clears Reassembled |
| DRK | Blood Weapon never generates Blood; Dark Arts is a status only, not the gauge flag |
| MNK | Chakra from crits (Deep Meditation, Enhanced Brotherhood) |
| BRD | none |
| RPR | Enhanced Harpe's cut of Hell's Ingress and Egress |
| SCH | Emergency Tactics/Protraction/Expedient/Dissipation self-buffs; Faerie Gauge unmodelled |
| AST | card set per draw unverified; Synastry/Collective Unconscious/Horoscope self-buff icons |
| NIN | Ten Chi Jin doesn't grey out a spent mudra |

## Recurring open gaps

- **Spender gauges with no in-sim generation** — SGE Addersting comes from an absorbed barrier, so its
  spender sits at 0.
- **Cast-time enablers** — Swiftcast (all casters/healers), BLM Triplecast, and RDM Acceleration are
  granted and consumed by `CastTimeHandler`; cast time is client-side, so the granted status makes the
  next cast instant. One enabler is consumed per spell in priority order Acceleration → Dualcast →
  Swiftcast. **RDM Dualcast** is granted (on cast completion) and consumed like the others, and
  `CastTimeHandler` answers the client's cast-time query (`GetAdjustedCastTime`) with 0 for the next spell
  itself; under **AST Lightspeed** it answers with the sheet's cast time less 2.5 s, so without the
  player's Spell Speed. UNVERIFIED whether the client would shorten either by itself: it was once seen
  not to for Dualcast, which was then granted under another status' id. The hastes (Ley Lines' Circle of
  Power, Presence of Mind, PCT Inspiration) are granted as statuses, UNVERIFIED that the client applies them.
  (SCH Seraphism, WHM Divine Caress, and AST Neutral Sect / Earthly Star / Macrocosmos are now wired.)
- **NIN mudras are tracked by the plugin** — the native Ten/Chi/Jin → Ninjutsu selector reads an
  internal ordered-sequence value FFXIVClientStructs never exposes, so `NinjaStateHandler` keeps the
  sequence and answers the client's action-id query (`GetAdjustedActionId`) with the jutsu.
- **Handler gauge encodings unverified in-game** — the state handlers write documented CS fields, but
  the exact packed-bit/enum constants the game's `GetAdjustedActionId` reads can't be confirmed without
  running the client (AST card sets, MNK blitz window, PCT creature-cycle, DNC step-array HUD write).
  BLM, SMN, SAM, RPR, WAR, BRD and VPR write what the server sends: `JobReplayTests` plays a real pull's
  presses through the module and compares the gauge and the job's buffs after each.
