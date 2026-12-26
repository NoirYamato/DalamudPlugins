# LPDU strat timing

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
