# Pull-log reports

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
  the target died within 3 s (`LethalHits`). A hit on a player under an invulnerability (Hallowed Ground, Holmgang, Living Dead,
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
- ACT's folder may hold only recent logs: older ones have been moved out of it into an archive folder and renamed,
  and the reports read the network logs in the folders they are given. Name both (`<FFXIVLogs>;<FFXIVLogs>\fflogsarchive`)
  to read every pull; the archive held 104 logs, 7.7 GB, in December 2026.
