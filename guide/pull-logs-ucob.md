# Pull-log report: UCoB

- UCoB's report is `Reports/UcobPullLogs/UcobPullLogReport.cs` (`UcobUnverifiedValues`, run the same way (`guide/pull-logs.md`) with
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
