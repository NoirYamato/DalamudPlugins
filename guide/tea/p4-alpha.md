# TEA P4: alpha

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
