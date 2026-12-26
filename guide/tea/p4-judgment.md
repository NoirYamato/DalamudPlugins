# TEA P4: Judgment and the Prison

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
