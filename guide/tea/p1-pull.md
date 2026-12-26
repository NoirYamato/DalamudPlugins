# TEA P1 Living Liquid: the pull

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
  under "The pull" in the settings), and rolls its own Emboli from the fork (`guide/tea/p1-living-liquid.md`):
  the tornado without one and which orb heads for which boss, six rolls. No setting forces them; tests pin them with the internal `FirstEmboli`.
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
