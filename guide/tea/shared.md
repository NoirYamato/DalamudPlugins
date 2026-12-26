# TEA: what its phases share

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
    on none (`guide/tea/p2.md`).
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
    P2 fires Brute Justice's Flarethrower with it (the Verdict part, `guide/tea/p2-verdict.md`).
  - `TeaTankShare` (a tank buster shared round one point) and `TeaPlaints` (the Plaints, which P3 is to use too), both
    built for P4 and described there (TEA P4); P2's Double Rocket Punch is decided through `TeaTankShare`
    (`TeaTankShareTests`).
  - Their owner ticks them only while its fight plays, through one `Played` (until P1's Liquid falls; until P2's
    bosses fall or, sooner, the run's timeline ends, `Over`), which it also hands each boss's `Hear`, and asks each
    boss's `Position()` every frame, so where one stood is known once it has gone.
