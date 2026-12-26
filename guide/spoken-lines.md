# Spoken lines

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
