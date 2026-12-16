# MitCue

MitCue is a Dalamud plugin for FINAL FANTASY XIV. It takes your raid's mitigation plan and, during the
fight, shows a small window that tells **you** which of **your** actions to press next. The reminders follow
the boss in real time, using the fight's cactbot timeline and the boss casts the game shows you.

**MitCue reminds you; it presses nothing unless you ask it to.** It reads what your client already shows you
(enemy cast bars, resolved actions, your cooldowns, the countdown) and draws a window, and it never changes your
hotbars. With **Automatically execute actions** on (General tab, off by default), it also uses your calls' actions
for you when they turn NOW (see [Settings](#settings)).

It is built for one raid static: a White Mage (H1) on *NoirMit - WHM* (made from the *Carry the Clear* TOP
sheet) and a Scholar (H2) on the *LPDU* TOP plan. Both plans come with the plugin.

| Fight | Zone id | Sync level | Plans that come with MitCue |
|-------|---------|------------|-----------------------------|
| The Omega Protocol (Ultimate), TOP | 1122 | 90 | *NoirMit - WHM*, *Carry the Clear - SCH*, *LPDU TOP Mitigation* |
| The Epic of Alexander (Ultimate), TEA | 887 | 80 | *LPDU TEA Heal/Mit* (choose it under **Active plan**) |
| Dancing Mad (Ultimate), DMU | 1363 | 100 | none: [import](#importing-a-plan) your own |

The TEA and DMU fight data is a first draft. TEA's has been mapped onto LPDU's TEA sheet; no mitigation sheet
has been mapped onto DMU's yet. In TEA the fight clock follows phase pushes like in TOP, and MitCue adds the
16 J Waves of the P3 DPS check, which cactbot lists as one entry, so that a call can name a wave, and the
first crystal explosion of Inception, which cactbot does not list; their times come from BossMod and TEA
guides and have not been checked against real pulls yet. In DMU, cactbot marks the starts of P2 and P4 with an
event MitCue cannot see, so MitCue uses boss casts there instead; those have not been checked against real
pulls yet. In TOP, MitCue adds one boss event that cactbot leaves out, the P2 Cosmo Memory raidwide, and
times LPDU's *Limitless* mitigation to last through it; its time comes from BossMod and has not been checked
against real pulls yet, and it moves the fight clock by 1 s at most.

More documentation: [docs/INSTALL.md](docs/INSTALL.md) (installing, updating, files),
[docs/PLUGIN.md](docs/PLUGIN.md) (how the plugin works, in-game test checklist),
[docs/DESIGN.md](docs/DESIGN.md) (the design).

## Contents

- [Install](#install)
- [Quick start](#quick-start)
- [Commands](#commands)
- [What the overlay shows](#what-the-overlay-shows)
- [Settings](#settings)
- [Plans and importing](#plans-and-importing)
- [Troubleshooting](#troubleshooting)
- [Privacy](#privacy)
- [For developers](#for-developers)
- [Credits and licenses](#credits-and-licenses)

## Install

MitCue comes from the same custom plugin repository as NoirMech. **If you already added it for NoirMech,
skip to step 2.**

1. Type `/xlsettings`, open **Experimental**, and under **Custom Plugin Repositories** paste this URL into the
   empty row, click **+**, then click **Save**:

   ```
   https://raw.githubusercontent.com/NoirYamato/DalamudPlugins/main/repo.json
   ```

2. Type `/xlplugins`, search **All Plugins** for `MitCue` and click **Install**.

Keep that repository row as it is and enabled: Dalamud stops loading MitCue (and NoirMech) when it is
removed, disabled or changed. Updates, uninstalling, test builds and where MitCue keeps its files:
[docs/INSTALL.md](docs/INSTALL.md).

## Quick start

1. Type `/mitcue` to open the settings window. The **Status** line at the top tells you what MitCue is doing
   right now.
2. **General** tab: set **My usual party slot**, H1 for the White Mage and H2 for the Scholar.
3. **Plans** tab: in **Active plan per fight and job**, find the row *The Omega Protocol (Ultimate)* with your
   job. Without a choice of yours, MitCue uses:
   - White Mage: *(automatic) NoirMit - WHM*, column *(suggested) White Mage (WHM)*;
   - Scholar: *(automatic) LPDU TOP Mitigation*, column *(suggested) H2 SCH (H2, SCH)*. LPDU writes the
     Scholar's P1/P2 calls in its "H2" column and the later ones in "H2 SCH"; this column shows both.

   To follow Carry the Clear's Scholar tab instead, the Scholar chooses *Carry the Clear - SCH* under
   **Active plan** (its column is *Scholar*).
4. Type `/mitcue preview top` to watch a simulated pull: a 10-second countdown, then the fight at real speed.
   Drag the overlay to where you want it. `/mitcue preview top p3` starts at phase 3, and `/mitcue preview`
   stops the preview.
5. **Overlay** tab: tick **Lock position**, and **Click-through** if you like. Adjust **Scale**, **Background
   opacity** and **Maximum rows**.
6. In TOP, the Status line says *Ready: NoirMit - WHM (57 of 57 entries are yours).* (or the Scholar's
   plan) and the overlay shows *TOP - waiting for pull (NoirMit - WHM)*. Start a `/countdown`: the header
   counts down to the pull. The bundled plans have no pre-pull calls, so no reminder is listed during the
   countdown; on their automatic plans, the White Mage's and the Scholar's first ones appear about 25 seconds
   after the pull (15 seconds before their press time). From the pull on, the reminders follow the boss.
   After a wipe you get a one-line summary in chat.

## Commands

| Command | What it does |
|---------|--------------|
| `/mitcue` | Opens or closes the settings window (so do MitCue's buttons in the plugin installer) |
| `/mitcue import` | Opens the import window (see [Importing a plan](#importing-a-plan)) |
| `/mitcue overlay` | Shows or hides the reminder overlay |
| `/mitcue preview [fight] [phase]` | Starts a simulated pull, e.g. `/mitcue preview`, `/mitcue preview top`, `/mitcue preview top p5`. Fights are `top`, `tea` and `dmu`. If you leave out `fight`, MitCue uses the fight of the zone you are in, else TOP. Phases are `p1`–`p6` for TOP, `p1`–`p4` for TEA and `p1`–`p5` for DMU. `/mitcue preview` on its own stops a running preview |
| `/mitcue reset` | Resets the live session: ends the current pull without a summary and starts again from a clean state. Use it if reminders get stuck or after an error |
| `/mitcue debug` | Opens the settings window on the **Debug** tab |

### The preview

`/mitcue preview` plays a simulated pull through its own copy of the reminder engine, so it never affects the
real fight. Use it to place the overlay and to read through a plan before raid night.

- **Which plan:** the plan MitCue would use in the fight on your current job, with the column and co-healer
  rows it would use in your current party. If no plan applies to your job (for example in town on a crafter,
  or in TOP on a melee job you have chosen no plan for), MitCue takes the first plan for the fight: your own
  plans first, then the bundled ones, each by name. It previews that plan as your current job when the plan
  has calls for it, else as the job of the column you chose for it, or else as the plan's first job. In TOP,
  while you have no TOP plan of your own, that is *Carry the Clear - SCH*; in TEA, before you choose a plan,
  *LPDU TEA Heal/Mit*, so you can try it out before you choose it. DMU has no plan until you import one.
- **Timing:** a whole-fight preview begins with a simulated 10-second countdown. A phase preview starts
  2 seconds before a simulated pull and jumps to that phase about 2 seconds after the pull. Tick **Run
  /mitcue preview at 4x speed** in **General** to run it 4 times as fast.
- **Like a real pull:** the preview plays only the kinds of event the game gives MitCue (combat start and end,
  boss casts, resolved actions, wipes), so the fight clock follows it the way it follows a real pull.
- **Your own presses count:** use your actions when they turn **NOW**, for example on a striking dummy. They
  are marked done. Cooldown and resource warnings are not shown in the preview.
- **The end:** the preview stops by itself after the last event and says *Preview finished.* in chat, after
  a `[Preview]` summary when **Print a done/missed summary after each pull** is on.

## What the overlay shows

```
TOP - P1: Omega - 1:15
 [icon]  NOW   Temperance           Pantokrator
 [icon]  4.3s  Divine Benison       Pantokrator     on MT
 [icon]  12s   Plenary Indulgence   Pantokrator                 ready in 6s
```

- **Header:** the fight, then *pull in 12.3s* during a countdown, or the phase and fight clock during a pull,
  or *waiting for pull (plan name)* while you wait in the zone. A preview adds `PREVIEW 1x` or `PREVIEW 4x`
  at the front.
- **Rows:** up to **Maximum rows** of your next reminders, earliest first; calls for the same moment are in the
  plan's order, done or not (Passage of Arms after the other actions of its call). Each row has the action icon,
  the time left, the action name (in your client's language), the mechanic, and the target or note from the plan.
  If more of your calls are coming than fit, the last line says `+N more`.
- **Time and state:**
  - a countdown (`12s`, `3.1s`): coming up;
  - **NOW** on a pulsing orange row: press it now. A sound plays once when a row turns NOW;
  - a green check mark: done. If you pressed it before its useful window, the name shows *(early)*;
  - a red cross: missed;
  - `skip`: a phase push skipped it (only shown if you ask for it).

  Finished rows stay for 3 seconds, then disappear. With **Track done/missed** off, a call disappears as soon
  as you use it or its time has passed.
- **Warnings (orange):** *ready in 6s* when the action will still be on cooldown at its planned time, and
  *no Lily*, *no Aetherflow* and so on when a job resource is missing (Lily, Blood Lily, Aetherflow,
  Addersgall, Addersting).
- **Your co-healer's calls:** with **Also show my co-healer's calls** ticked, they are listed dimmed with
  their column as a tag, e.g. `[H1 WHM] Temperance`. Your own rows are never pushed out by theirs, and come
  before theirs for the same moment. This needs a plan with your co-healer's column: on LPDU the Scholar sees
  the White Mage's H1 calls. *NoirMit - WHM* and *Carry the Clear - SCH* have only their own job's column, so
  they show none. A White Mage who chooses LPDU under **Active plan** to see the Scholar's calls also gets
  LPDU's calls instead of their own (see [Which plan and column MitCue
  uses](#which-plan-and-column-mitcue-uses)).

When reminders appear and turn NOW: a reminder appears **Show reminders this early** (15 s) before its planned
press time. It turns NOW **Turn "NOW" this early** (1.5 s) before. When its effect, used 1.5 s before the
planned time, would end less than 1 s after the hit, it turns NOW instead once a use lasts that long, or at its
planned time if that comes first, so that a press on NOW is not *(early)*. *The Blackest Night* (7 s) planned
with *Rampart* 6 s before a tank buster turns NOW 6 s before it, not 7.5 s, and an 8 s *Heart of Corundum*
beside it 7 s before; the White Mage's *Temperance* for Sigma, 18 s before it in NoirMit's sheet, turns NOW 19 s
before Sigma. A time in the sheet that is earlier than that keeps the full lead. A longer **Turn "NOW" this
early** of yours still turns the other calls NOW that much earlier, even when a use then would be *(early)*. A
step of a sequence (`→`) never turns NOW before the step before it. A reminder stays NOW until just before the
hit for mitigation, shields and heals placed ahead of the damage (Liturgy of the Bell, Excogitation, Earthly
Star, Horoscope, Macrocosmos), or until 5 s after the planned time for heals and anything else planned after
the damage, and then counts as missed. An entry marked *on cooldown* in the plan stays NOW until the action is
ready. A call for the end of a phase (*as P1 dies*) turns NOW when a push ends that phase early.

Plan entries without a time get an automatic press time (details in [docs/DESIGN.md](docs/DESIGN.md) §5.1):

- **From the action:** mitigation, regens and shields before the hit, by their duration and cast time; heals
  1 s after it. Neutral Sect 4.5 s before, so that its Aspected Helios lands in time, also in a call that lists
  it after another action (*CU + Neutral Sect*). Passage of Arms comes last, since any other action ends it:
  2 s before the hit, or with the last of the other actions of its call, and it turns NOW no earlier than they
  do and is listed after them.
- **From the call:** a call with several actions that starts with a heal or a buff is pressed early enough for
  the others: *Bless/Whisper/Succor* with Whispering Dawn's lead, so that the Succor lands before the hit.
- **From the mechanic:** mitigation for a mechanic with several hits is pressed late enough to last through the
  later hits it can reach (TEA's Optical Sight: a 10 s Reprisal 1.9 s before the first hit). An action that
  reaches a later hit only when pressed at the last moment is pressed on its own, 0.5 s before the first hit,
  and turns NOW only 1 to 2 s before it (TOP's P6 Wave Cannon: a 10 s Reprisal, Feint or invuln then lasts
  through the Wild Charge), while the other actions of its call keep their time, except the later steps of a
  sequence (`→`), which wait for it. Hits that the fight's timeline shows as one count too: a tank's invuln for
  TOP's Diffuse Wave Cannon Kyrios, five cleaves over 8.3 s, is pressed 0.5 s before the first and turns NOW
  1.2 s before it, so that it lasts through the fifth, and a 10 s Reprisal, Feint or Addle on TEA's first
  Splash, six hits over 5.5 s, 2.5 s before the first. In TEA:
  - the calls on Photon, which drops HP to 1, are its heal-up, 1 s after it. They still turn NOW 1.5 s before
    that, just before Photon lands: wait for the HP drop before an instant heal;
  - heals on Double Rocket Punch (the White Mage's Benediction) go out 4 s before it, once the second Photon
    has dropped the tanks to 1 HP; a heal placed ahead of the damage keeps its own lead (the Scholar's
    Excogitation, 8 s);
  - a call for a later J Wave waits for the wave before it, so it turns NOW with less of a lead, or none. A
    call timed by its Succor (a 2 s cast), one that starts with the Succor or with a buff, a note or a heal
    used after the damage before it, turns NOW 1.7 s before that wave, so that the Succor lands just after
    it. Its buffs and notes come with the Succor (*Reci → Succor*), and so does such a heal as a step before
    it (*Indom → Succor*), while its other instant actions still wait for the wave (the Scholar's Sacred Soil
    and Consolation). So does Summon Seraph, so that Seraph (22 s) is still out for a Consolation seven waves
    later: after *Seraph + Succor* on J Wave 5, a *Seraph* call on J Wave 12 is read as that Consolation. A call
    that starts with mitigation or a regen waits for the wave, its Succor too (*Soil → Succor*, *Whisper →
    Succor*), and so does one with *Swiftcast* or *Lightspeed*, which make the next spell instant (*Lightspeed +
    Neutral Sect*). In a sequence (`→`), the steps after one that waits for the wave wait too (*Seraph →
    Consolation → Succor*, *Intersection → Neutral Sect*); in a sheet that numbers its Seraph calls, such as
    LPDU's, a plain *Seraph* is *Summon Seraph → Consolation*, so *Seraph/Succor/Soil* on J Wave 5 waits for the
    wave with all its actions. Neutral Sect turns NOW 1.2 s before the wave, so that
    its Helios lands just after it; *Play II*, *Play III* or *Minor Arcana* beside it waits for the wave, and so
    does *the Arrow* with the *Play II* it comes from.
- **From your earlier calls:** when a sheet is imported (from a link or pasted cells; not a plan pasted on the
  AI route, a plan file or a share code), a call without a time in the sheet that would come before its action
  is ready again waits until it is (see [Importing a plan](#importing-a-plan)), and the plan then holds that
  time. A plan you imported with 0.1.0.6 or older gets these waits only when you import it again. On the TEA
  plan: the White Mage's Asylum on Gavel (1.5 s before it instead of 7.2 s) and Plenary Indulgence on J Wave 7,
  the Scholar's Sacred Soil on Water 2, the Sage's Eukrasian Prognosis and Kerachole on Protean 2 (2 s before
  it instead of 4 s), and the Astrologian's *CU (if up)* on Irresistible Grace 1. On the LPDU TOP plan: the M2
  Feint at Omega (1 s before it instead of 3 s).

A pull ends on a wipe, a duty restart, a clear, when you leave the zone, or after 10 seconds out of combat
with no enemy activity. The chat summary then reads, for example:
`TOP pull ended (wipe): 12 done, 2 missed. Missed: Temperance (Cosmo Memory), Divine Benison (Solar Ray).`

## Settings

Changes apply immediately and are saved automatically. The exception is changes that need a new reminder
session, such as switching plan or column: those wait until the current pull is over. During a countdown
they apply at once until the first reminder (yours or your co-healer's) appears; after that, and after "0",
they wait through the pull that follows (they apply at once if you cancel the countdown, or 20 s after "0"
if no pull starts).

**General**

| Setting | Default | Meaning |
|---------|---------|---------|
| *Timing* | | |
| Show reminders this early | 15 s | How long before the planned press time a reminder appears (3–60 s) |
| Turn "NOW" this early | 1.5 s | How long before the planned press time a reminder turns NOW (0–10 s, and never more than the setting above) |
| *Sound* | | |
| Play a sound when a reminder turns NOW | on | Plays one of the game's chat sound effects |
| Sound effect &lt;se.N&gt; | 6 | Which effect, 1–16, the same sounds as `<se.1>`–`<se.16>` in chat. **Test** plays it |
| *Reminders* | | |
| Track done/missed (keep used and missed calls listed with a check or a cross) | on | Off: a call disappears once used or once its time has passed, and no summary is printed |
| Print a done/missed summary after each pull | on | One chat line per pull, listing up to five missed calls. Greyed out while **Track done/missed** is off |
| Also show my co-healer's calls (the plan's other columns for my role), dimmed | off | Your co-healer's calls (a tank's co-tank, a DPS's other DPS), never your own seat's other columns, nor LPDU's *CM LB Tank* and *CM Rep Tank* (unless you follow one of them in **My column**: then the other one is your co-tank's). A role column's calls for a job without a column of its own are that job's: on the TEA plan a DPS sees the other ranged jobs' *Phys Range* and *Caster* calls. In a party, not the columns of jobs nobody in the party plays, nor a job's calls in a slot that the party gives another job (on LPDU next to a Bard, whose calls are all in R1, the Red Mage's R2 calls but not its R1 ones). Shows nothing on a plan without your co-healer's column, such as *NoirMit - WHM* or *Carry the Clear - SCH* (see [What the overlay shows](#what-the-overlay-shows)) |
| Show reminders skipped by a phase push | off | Keeps skipped calls listed for 3 seconds, marked `skip` |
| My usual party slot | (not set) | MT, OT, H1, H2, M1, M2, R1 or R2. Used to suggest your plan column and to show the calls a plan gives your slot (without it, a tank on LPDU's TOP plan misses the calls of its MT or OT slot and on the TEA plan gets the MT's, and a melee job misses those of its M1 or M2 seat on both; the Status line then says so). Only on a job of the slot's role (MT/OT tanks, H1/H2 healers, M1/M2 melee, R1/R2 ranged): on your other jobs your column and calls are chosen as if it were not set |
| Run /mitcue preview at 4x speed | off | Preview speed |
| *Actions* | | |
| Automatically execute actions | off | When one of your calls turns NOW in a real pull (never in `/mitcue preview`), MitCue uses its action for you, once, as soon as you are free to act (no cast, animation lock, queued action or Passage of Arms channel) and the game would take it. An off-GCD action waits while your GCD is about to come back, unless its call is about to end. Placed areas (Asylum, Sacred Soil, Liturgy of the Bell, Earthly Star) go at your feet; Feint and Addle on your enemy target (else the boss), Reprisal around you. A single-target call on *Tank*, *MT* or another text naming one tank goes to the tank the enemies are attacking; one on *OT* or *Co-Tank* to the other tank (your co-tank, on a tank). One that names no one goes where the button would (your party target, else you) for a tank and for an Adloquium that Deployment Tactics spreads; any other, such as a White Mage's untargeted Divine Benison, only on your target, and only when that is a party member. MitCue leaves to you a call on both tanks (*the tanks*), on anyone else (*R1*, *H2*, *your 3rd/4th-in-line player*), or on a tank while enemies attack both tanks (TOP's Omega-M and Omega-F, TEA's Brute Justice and Cruise Chaser), an optional call, a note, a limit break, movement (Aetherial Shift, Icarus), Rescue, Provoke, Shirk, Cover and Esuna, and a button that now does the call's own second press (Liturgy of the Bell's detonation, Divine Caress after Temperance). The overlay, the sound and done/missed tracking work as before: an action MitCue uses counts as yours. The Debug tab lists the last automatic uses |
| *Recording* | | |
| Record pulls (event log for tuning the sync; no player names) | off | Writes a log of each duty or fight-zone visit (see [Recording pulls](#recording-pulls)). The folder is shown under the checkbox |

**Overlay**

| Setting | Default | Meaning |
|---------|---------|---------|
| Show the overlay (/mitcue overlay) | on | Same as `/mitcue overlay` |
| Lock position | off | The overlay can't be dragged |
| Click-through (mouse clicks pass through; implies locked) | off | Mouse clicks go through the overlay to the game |
| Always show (sample rows when idle, to position it) | off | Keeps the overlay visible with sample rows when nothing is happening, so you can place it. While it is on, the overlay also shows the sample rows instead of *waiting for pull* in the fight's zone, until a countdown or pull starts, so untick it once the overlay is placed |
| Scale | 1.00x | Text and icon size (0.5–3) |
| Background opacity | 0.85 | 0 = transparent |
| Maximum rows | 5 | 1–15 |
| Columns | all on | Action icons, Mechanic name, Target and notes, Cooldown / resource warnings, Header line. With **Header line** off, the overlay is hidden in the fight whenever it has no reminder to list: while you wait for the pull, during a countdown without pre-pull calls, and between calls |
| Reset position | | Moves the overlay back to the default position |

**Plans:** the active plan and your column for each fight and job, the list of plans, and the import controls
(see [Plans and importing](#plans-and-importing)).

**Debug:** a live report of what MitCue sees, with buttons: **Copy to clipboard**, **Reset live session**,
**Reload data** and **Clear problems**. See [Troubleshooting](#troubleshooting).

**About:** a short description, the commands, credits and the version number.

Above the tabs, every tab shows the **Status** line, the running preview, and a **Problems** list when
something has gone wrong.

## Plans and importing

A plan is MitCue's own format for a mitigation sheet: who presses what, for which mechanic, when. Each entry
is tied to a mechanic of the fight, such as *Cosmo Memory*, rather than to a clock time, so it stays in sync
when the boss is pushed early. A plan can hold every player's column; each player picks theirs in **My
column**, so the whole static can share one plan. The format is described in [docs/DESIGN.md](docs/DESIGN.md)
§3.2.

### Plans that come with MitCue

Four plans, converted from the original sheets, are listed as *bundled* in the Plans tab: three for TOP and
one for TEA. They can't be changed or deleted.

| Plan | From |
|------|------|
| *NoirMit - WHM* | *Carry the Clear: TOP Healing Plan*, White Mage tab. The White Mage's automatic plan; called *Carry the Clear – WHM* in 0.1.0.1 |
| *Carry the Clear - SCH* | the same sheet's Scholar tab. Never automatic: the Scholar's automatic plan is LPDU, so a Scholar chooses it under **Active plan** to follow it. Until you import a TOP plan, the preview also plays it, as SCH, on a job without a TOP plan (see [The preview](#the-preview)) |
| *LPDU TOP Mitigation* | the *LPDU TOP Mitigation Sheet*: its plan tabs, with all eight seats and the tank pairs |
| *LPDU TEA Heal/Mit* | the *[LPDU] TEA Heal/Mit* sheet, both tabs: a column per healer job, the tank and melee seats (*Tank 1* = MT, *Tank 2* = OT, *Melee 1*, *Melee 2*), the ranged roles (*Phys Range*, *Caster*) and *Extras*, calls for the jobs they name. Never automatic: choose it under **Active plan** for each job you play in TEA (since 0.1.0.8; in 0.1.0.7 it was the automatic TEA plan) |

*Carry the Clear – WHM + SCH*, the sheet's combined tab, came with 0.1.0.1 only: a choice of it now falls back
to the automatic plan. Plans you import are listed as *user* plans.

### Which plan and column MitCue uses

The table **Active plan per fight and job** has a row for every job the fight's plans name, plus your current
job (in green).

- **Active plan:** the plan you choose. On *(automatic: the bundled plan for this job, else my own plan for
  it)*, MitCue takes the bundled plan meant for the job (TOP: White Mage → *NoirMit - WHM*, Scholar →
  *LPDU TOP Mitigation*, never *Carry the Clear - SCH*), else the first bundled plan by name that names the
  job in a column or entry, else the first of your own plans by name that names it. *Carry the Clear - SCH*
  and *LPDU TEA Heal/Mit* are never automatic: choose them here.
  A plan whose calls for your seat are only in slot columns without a job (LPDU's M1 and M2 for melee jobs,
  and the TEA plan's *Melee 1* and *Melee 2* for melee jobs other than the Monk) is not chosen automatically:
  choose it here. *(no plan: no reminders for this job)* switches MitCue off for that job.

  A plan you import or receive as a share code replaces the bundled one only when you choose it: here, with
  **Make it my active plan for … as …** in the import window, or with **Make an imported share code my active
  plan as …** when you import a code (see [Share codes and plan files](#share-codes-and-plan-files)). So a
  White Mage who imports the Scholar's LPDU code with that box unticked (the default), to look at it, keeps
  *NoirMit - WHM*. In DMU and TEA no bundled plan is automatic, so there your own plan is the automatic one.
  The share code of a bundled TOP plan takes that plan's place until it is deleted, also as the automatic
  plan. A copy of *LPDU TEA Heal/Mit* (its share code, or the sheet imported in game) counts as one of your
  own TEA plans.

  An update keeps your choices. In 0.1.0.7 *LPDU TEA Heal/Mit* was the automatic TEA plan; since 0.1.0.8 a
  job you didn't choose a TEA plan for gets your own TEA plan, or none: choose *LPDU TEA Heal/Mit* here to
  keep following it. An update from 0.1.0.6 or older keeps the plan each job had: where the new rules would
  give a job another plan without a choice of yours, MitCue chooses the old plan for that job, once: this
  table then shows it without *(automatic)*. Your choices, *(no plan)* included, stay. If a plan file of yours cannot be read when MitCue
  starts (another program holds it, or its cloud folder is offline), MitCue waits with this: **Problems** lists
  the file, and MitCue tries again at every start and on **Reload plans**. Until then each job keeps the plan
  it had, of the plans MitCue can read.
- **My column:** the column you choose, or *(any column for my job)*. A column also shows other columns'
  calls for your slot: those for your job, and those for no job when the slot suits your role (a call in a
  column for a job, such as LPDU's *H1 AST*, is that job's even when it names no job). So on LPDU,
  *H2 SCH* includes the Scholar's P1/P2 calls of the job-less "H2" column. A column for a role (the TEA
  plan's *Phys Range* and *Caster*) has calls for each job of the role, and calls in no column (its
  *Extras*, such as *PLD Wings* or *Dismantle*) are for the jobs they name, whatever your column. Without a
  choice (*suggested*), MitCue takes your job's column (the one in your slot if there are several, else the
  first), else your slot's column. When your job's calls are in several of its columns (one per phase or
  tab), it takes the narrowest choice that has them all and no other column's calls, such as *any column
  for my job in slot H2*. When the plan has no column for your job and **My usual party slot** is not one
  of your role's, you get the first slot whose calls name your job, passing over a slot that your party
  gives another job (one whose calls are all in it): on LPDU, whose ranged jobs have their calls in the R1
  and R2 columns, a Red Mage gets *any column for my job in slot R1*, or R2 next to a Bard. For the other
  seat, set **My usual party slot** or choose its column here; *(any column for my job)* shows both. On the
  TEA plan, whose tank calls are per seat (*Tank 1* = MT, *Tank 2* = OT), a tank without that setting gets
  the MT's: the off-tank sets it to OT. Calls for no job in a slot's column (LPDU's M1 and M2 for melee
  jobs) give no seat: they are yours when **My usual party slot** is that slot, or when you choose that
  column here. MitCue says when it has to guess your seat, or leaves a slot's calls out because it knows none:
  the Status line ends with *Your slot is a guess: MT (the plan has WAR calls in MT and OT). If you play OT,
  …* or *Your slot (M1 or M2) is not known, so its calls are not shown: …*, and the setting that fixes it;
  chat says it once per plan and job each time MitCue loads, and this column reads *(suggested, a guess)* or
  *(suggested, no slot)*, with the same text when you hover it. Columns for team compositions (LPDU's tank
  pairs) are alternatives, and one composition's columns in several phase tabs count as one: a tank gets the
  pair with the party's co-tank (a Warrior next to a Paladin: *WAR/PLD WAR*; without a party, the first:
  *WAR/DRK WAR*), plus the calls of their MT or OT slot, also those for any tank (Reprisal, Rampart), when
  **My usual party slot** is MT or OT. A party that plays none of your job's compositions gets your job's
  column that is not for one, if the plan has it. The *CM LB Tank* and *CM Rep Tank* columns are left out:
  pick one here to follow it instead.

### Importing a plan

Open the import window with `/mitcue import`, or with **Import from sheet...** in the Plans tab. It has four
steps.

1. **Source.** Choose one:
   - **Google Sheets / Docs link:** paste the link of a sheet or doc shared as "Anyone with the link"
     (Viewer) and click **Fetch**. A sheet keeps its colours, so grey *optional* calls stay optional, and its
     tab names as Google shows them when Google's tab list arrives within 3 seconds of the sheet (otherwise
     the export's names, such as `P1P2` for `P1/P2`). A doc's tables become tabs.
   - **Paste cells:** select the plan's cells in Google Sheets, including the header row, copy them and click
     **Paste from clipboard**, then **Read the cells**. A plan over several tabs is pasted one tab at a time:
     **Add as another tab** for each further tab. A tab that repeats its header row above each phase (LPDU's
     TEA tabs) is one tab. Pasted cells carry no colours.
   - **Paste plan YAML (AI route):** for layouts MitCue can't read. Check the fight and the jobs (yours is
     ticked), click **Copy AI prompt** and paste the prompt into any AI chat. If you loaded the sheet first,
     the prompt already holds the plan, and says how MitCue reads `X/Y` between one job's actions in it (your
     **Slashes** choice, else the sheet's own reading) and, for a sheet that numbers its Seraph calls and a
     prompt with the Scholar's calls, that a plain `Seraph` is `Seraph1` (or `Seraph2` while Seraph is still
     out); otherwise paste the plan after it. Paste the AI's answer back and click **Check the YAML and
     review**. A MitCue plan file (YAML or JSON) can be pasted here too.
2. **Options:** the fight, the tabs and columns to import (MitCue ticks yours after looking at the tabs), the
   plan name, the calibration preset and **Slashes**. A column of calls for anyone (*Extras*, *Other*, *Misc*
   or *Utility*) is no choice: it is always imported, and the window says so (*Always imported: Extras - N
   calls for the jobs they name*). Its cells are read call by call: a call of a job's own action is that job's
   (*PLD Wings* is the Paladin's), and the rest of the cell, a note or an action several jobs share (*Feint*),
   is one note for everyone; a remark in brackets after the cell, or below it after a caret, goes with each of
   them (*Dismantle + Feint (on BJ)*: the Dismantle is on BJ too), but a call with a remark of its own keeps it
   and takes from the last call's brackets only a timing or a condition (*Dismantle (on BJ) + Feint (on CC)*:
   the Dismantle is on BJ only); a remark below the cell after a caret still goes with every call. A sequence
   (`→`) with a step several jobs share stays one note for everyone (*PLD Wings → Addle*: no call for the
   Paladin). **Slashes** says what
   `X/Y` between two actions of one job means: *either one (TBN/Oblation)* or *all of them (Soil/Succor)*. On
   *(automatic)*, MitCue reads all of them when no cell of the sheet joins actions another way (`+`, `,`, `&`,
   `;`, `|`, an arrow, a spaced ` / `, a line break or a gap of three or more spaces) and at least two cells
   list several actions of one job with `/`, one of them three or more, as LPDU's TEA sheet does
   (`Soil/Reci/Deploy/Whisper`), else either one. In both readings, slots, jobs, target or mechanic words
   joined by `/` after an action are its note (*Kera Stack/Spread*, *Rampart MT/TB*), or its target when they
   are all slots or tank words (*Benison MT/Co-tank*: either of them). Other words are not: *Kera Left/Right*
   gives Kerachole, noted *Kera Left*, and a note *Right* of its own when `/` means all of them, and Kerachole
   noted *Left*, without *Right*, when it means either one, with a warning. *N/A* is one word, also spaced
   (*N / A*), and joins nothing. The cells of every
   tab count, whichever tabs and columns you import, and the review's notes about the whole import say which
   reading was used. Click **Import and review**. If the result looks wrong, **Not reading it right? Use the AI
   route**.
3. **Review:** every entry with its mechanic, timing (with *Pressed later* for the actions of a call that the
   overlay presses after the call's own time, such as one that waits for the J Wave before it), actions, who it
   is for, flags (*optional*, *when ready*, *at phase end*), problems and source cell. You can pick another
   mechanic, drag the offset (right-click for automatic timing), set the flags, change what to press, and
   delete entries. When you replace a note with the action it stands for, **Remember ...** saves that
   shorthand as a personal alias, so later imports read it.
4. **Save:** the plan name; **Save as** a new plan or in place of an earlier import of the same sheet (which
   keeps that plan's active-plan and column settings; an import that kept the export's tab names, such as
   `P1P2`, counts as the same sheet); and **Make it my active plan for … as …**, ticked when the plan has
   calls for your job (this step counts them as the overlay will show them, in your current party). Notes for
   everyone, such as LPDU TEA's *Use Personals*, are shown to you too but are no call of your job: when only
   they apply, this step says *Only 1 note for everyone applies to you as NIN: check the columns you imported.*
   and the box starts unticked. Unticked, the plan is only saved: your job keeps the plan it has where a
   bundled plan or your choice covers it (see [Which plan and column MitCue
   uses](#which-plan-and-column-mitcue-uses)), and the chat line after saving says which plan is active for
   your job. When your calls are in several columns of your job (one per phase or tab), the plan is saved with
   the column choice that has them all. When no choice has all of your calls without another column's (a
   general tank column next to several tank-pair columns), this step names the columns of the calls left out:
   check **My column** after saving.

MitCue reads a sheet with a row per mechanic (with or without times) and a column per player: a slot (`MT`,
`H2`, `Tank 1`), a job (`White Mage`), both (`H2 SCH`), or a role (`Phys Range`, `Caster`: calls for each job
of the role). A call that is grey, or a cell that is wholly in brackets (`(Shake)`), is optional; a cell that
points up (`(^on BJ)`) adds its remark to every call of the cell above it; and `(Late)` presses a call meant
for before the hit just before it, so that its cast, or the GCD it needs first, ends 1 s before the hit
(`Reprisal (Late)` 1 s before it, `Succor (Late)` 3 s, `Eukrasian Prognosis (Late)` 2 s, after Eukrasia's 1 s),
unless that would press one of its actions earlier than without it. A second call for one of your actions on
the party, an area or yourself (one with a single charge: Temperance, Sacred Soil, a tank's Rampart) that
comes less than the action's own duration after your earlier call (press to press: 20 s for Temperance,
Neutral Sect and Rampart, 22 s for Summon Seraph) becomes a note if your earlier press keeps the effect up
through its hit (pressed on its NOW cue, the effect lasts at least 1 s past that hit; for Neutral Sect its
30 s Helios barrier counts): *Temperance (still active)*. For an action with a follow-up it becomes that
follow-up, if the earlier press comes before it and still allows it when the follow-up is used (Summon
Seraph's Consolation; at level 100, Temperance's Divine Caress and Neutral Sect's Sun Sign): a *Seraph* 2 s
after a *Seraph (Late)* stays a second summon, since its Consolation would come first. A second call that
comes later than that stays a call, even within Neutral Sect's 30 s barrier or the 30 s in which Divine Caress
and Sun Sign can be used. When the earlier call has no time in the sheet and would wear off too soon, MitCue
presses it later if that keeps the effect up, and writes that time into the plan (the review shows it as set,
not automatic, and the later call's note says why): LPDU TEA's Hidden Mines Temperance is pressed 3.5 s before
its hit instead of 6 s, and lasts through Water 2. It never presses Neutral Sect later than 4.5 s or Passage of
Arms later than 2 s before the hit, nor another action of that call earlier, nor so that it would come after a
Passage of Arms of another call that a player with this call also has (in another row or column, or the same
cell), before that one's hit, or put a follow-up (Consolation, Divine Caress) out of its trigger's time; the
call's time is every player's who has it. Otherwise both stay calls, with a note in the review that says why.
When a call's wait (see below) moves your earlier call, a later call that it now keeps up becomes a note too,
or the action's follow-up as above (*Asylum (Late)* on Double Rocket Punch, 18.8 s after a Gavel Asylum that
waits until 1.5 s before Gavel), unless a call after that one is kept up by its own press: then both stay
calls. An optional call (grey, in brackets, with a condition, or one choice of an either/or) keeps nothing up.

A call without a time in the sheet that would come before its action is ready again, after your earlier
presses of it (counted with the action's charges, as `mitcue check` counts them), waits for it: MitCue presses
it when the action is ready plus 1.5 s, so that with the default **Turn "NOW" this early** (1.5 s) it turns NOW
as the action comes back (LPDU TEA's Gavel Asylum: 1.5 s before Gavel instead of 7.2 s), but never later than
`(Late)` would press it, nor than the lead of any action of the call allows (Neutral Sect 4.5 s, Earthly Star
10 s, Passage of Arms 2 s: *Reprisal + Wings* waits only until 2 s before the hit). Nor does it wait past a
Passage of Arms of another call that a player with this call also has (in another row or column, or the same
cell), before that one's hit, since that would end its channel: it is then pressed 0.1 s before the Passage of
Arms, if the action is ready by then, else it keeps its time, for every player who has the call (a tank
column's *Reprisal* next to *PLD Wings* in *Extras* waits only until just before the Paladin's Passage of Arms
for a Warrior in that slot too). The time a call waits until is written into the plan: the review shows it as
set, not automatic, with a note that says why (*… so that its NOW cue comes when Asylum is ready again.*),
which goes once you change the call's offset, mechanic or hit there, and `mitcue plan` shows it without `*`.
An optional call does not hold its action back from later calls, though it waits for it itself; a
call with a time in the sheet, or marked *on cooldown*, keeps its time; and a sequence (`→`) waits only when
its later steps are instant actions woven in after the first (*Kerachole → Holos*). When the action would be
ready too late, the call keeps its time, and so does a call whose wait would press another of its actions
earlier than without it (*Rampart + Reprisal* on TOP's Wave Cannon 2, whose Reprisal waits for the Wild Charge)
or put a follow-up, of this call or another of yours, out of its trigger's time (a Consolation more than 22 s
after Summon Seraph, or before it); in game the reminder then shows *ready in N s*. `mitcue check` reports a
call that waited as tight (*only 1.5 s to spare*, or less when `(Late)`, a lead or a Passage of Arms stopped
it: 0.9 s for the J Wave 7 Plenary, none for the Sage's Protean 2 call), and one that could not wait as a
recast conflict. The full rules: [src/MitCue.Core/Import/README.md](src/MitCue.Core/Import/README.md).

Downloads, reading and importing run in the background: the window shows what it is doing, **Cancel** stops
it, and closing the window cancels it too.

### Share codes and plan files

- **Share codes.** **Copy share code** in the plan list copies a plan as one line of text that starts with
  `MITCUE1:`. It is several thousand characters long (about 3,600 for *NoirMit - WHM*, 11,000 for LPDU): too
  long for the game's chat or a normal Discord message, and it only works whole. Send it as a text file or
  attachment (Discord turns a long paste into `message.txt`) or as a paste link. The static member copies all
  of it, clicks **Paste from clipboard** (under the **Share code** box, next to **Import share code**) or
  pastes it into the box, and clicks **Import share code**. The plan is saved as a *user* plan; a share code
  of a bundled plan replaces the bundled one until it is deleted. Tick **Make an imported share code my
  active plan as …** (above **Import share code**, shown while you are on a combat job; unticked each time
  MitCue loads) to also make the plan your active plan for its fight as your current job, if it has calls
  for that job: calls the overlay would show you, with your column and **My usual party slot**, not counting
  notes for everyone. Unticked, the plan is only saved, for example to look at your co-healer's
  (see [Which plan and column MitCue uses](#which-plan-and-column-mitcue-uses)).
  The message under the box then says which plan your job has: *It is your active plan for TOP as WHM.*,
  *Your active plan for TOP as WHM stays "NoirMit - WHM": choose this one in the table above to use it.*, or
  *It has no calls for WHM: choose it in the table above for the job it is for.* When a sheet with a column
  per slot (and none per job) has no calls for your job in your slot, the last one reads *It has calls for
  WHM only in slot H1 or H2: choose it in the table above for WHM, then its column "H1" or "H2" under "My
  column".* when **My usual party slot** is set, even to a slot of another role (MT on your White Mage:
  changing it would take your tank's slot calls away), or, while it is *(not set)*, *It has calls for WHM
  only in slot H1 or H2: set "My usual party slot" in the General tab, then choose it in the table above to
  use it.*
- **Plan files.** MitCue keeps each user plan as a `<plan id>.json` file in
  `%AppData%\XIVLauncher\pluginConfigs\MitCue\plans\`. **Reload plans** re-reads that folder and the bundled
  plans, for example after you copy a plan `.json` file into it. Only `.json` files are read there.
- **Checks.** Share codes and plan files skip the review, so MitCue checks them with the review's rules when
  they load and reports only calls that can never work as planned: a mechanic the fight doesn't have, an
  offset that is not a number or a call for no job whose slot is not a party slot (each never shown; an
  offset of minus infinity instead makes the call come at the start of the countdown or pull), an unknown
  action (never tracked), and an action the entry's job or slot can't use, or not at the fight's level. Up
  to five problems per plan are listed under **Problems** (then *and N more*), each with what it does to the
  call, for example *Entry 'e1': Expedient is learned at level 90, above this fight's level 80, so the call
  can never be done.* The share-code message names the first one and ends *See Problems in /mitcue.*
- **Delete.** User plans have a **Delete** button: click it, then **Click again to delete**.

## Troubleshooting

**The overlay doesn't appear**

Read the **Status** line at the top of `/mitcue`:

- *No supported fight in this zone (…)*: MitCue runs only in TOP, TEA and DMU. Use `/mitcue preview` to see
  the overlay anywhere.
- *… no plan for SCH. Choose one in /mitcue > Plans.*: no plan applies to your job, or you chose *(no
  plan)*. In DMU, import a plan first. In TEA, choose *LPDU TEA Heal/Mit* (or your own plan) under **Active
  plan**; a melee job other than the Monk also sets **My usual party slot** to M1 or M2: its calls are in the
  *Melee 1* and *Melee 2* columns, which name no job.
- *… none of its N entries match …*: the plan is active, but the column chosen in **My column** is not
  yours, or your calls are in a slot's column without a job (LPDU's M1 and M2 for melee jobs) and
  **My usual party slot** is not that slot: set it, or choose that column under **My column**.
- *… N of them could not be scheduled (unknown mechanic, see the Debug tab).*: some entries name a mechanic
  the fight doesn't have; the Debug tab lists them.
- *Fight data did not load (see Problems in /mitcue).*: the data built into MitCue failed to load. Look at
  the **Problems** list, then try **Reload data** in the Debug tab.
- Also check that the overlay is switched on (`/mitcue overlay`, or **Show the overlay** in the Overlay tab).
- With **Header line** off (Overlay tab, **Columns**), the overlay is hidden until it has a reminder to list,
  so it doesn't appear while you wait for the pull. With **Always show** on, it shows sample rows (`SAMPLE -
  drag to position`) instead of *waiting for pull* until a countdown or pull starts.

**Reminders come from the wrong plan**

The Status line names the plan in use: `Ready: <plan> (N of M entries are yours).` Without a choice under
**Active plan** (Plans tab), MitCue uses the bundled plan for your job. A plan you imported or received
as a share code is used when you made it your active plan (in the import window, with the share-code
checkbox, or under **Active plan**), when no bundled plan names your job, or when it is the share code of
a bundled plan: it takes that plan's place until you delete it (see [Which plan and column MitCue
uses](#which-plan-and-column-mitcue-uses)). In TEA no bundled plan is automatic: choose *LPDU TEA Heal/Mit*
under **Active plan** to follow it; until then the Status line says there is no plan for your job. Choose your plan under
**Active plan**; *(automatic: …)* goes back to the bundled plan for your job. If you imported a share code
of a bundled TOP plan, delete the copy to get the bundled one back.

The Status line also says when your seat in the plan is a guess, or when a slot's calls are left out because
MitCue does not know your slot (*Your slot is a guess: …*, *Your slot (M1 or M2) is not known …*): set **My
usual party slot**, or choose your column under **My column**.

**Reminders come too early or too late, or the clock jumps**

Note the mechanic and roughly how many seconds off it was, then record a pull and send it in (see below).
The Debug tab's *last syncs* list shows each time MitCue moved its fight clock, and why.

**No sound**

Click **Test** next to **Sound effect** in General. If you hear nothing, check the game's sound settings for
system sounds (the `<se.N>` sounds); muting system sounds mutes MitCue too.

**My presses are not marked done**

Look at *Recent own uses* in the Debug tab. It should list your actions as you use them. If it stays empty,
send the debug report.

**An error appeared, or reminders stopped**

The **Problems** list (top of the settings window, and at the end of the debug report) names what failed.
`/mitcue reset` restarts the live session. **Reload data** in the Debug tab stops a running preview and
loads the fight data again on the next frame; the live session and a running pull carry on with the data
they started with. Plans are re-read with **Reload plans** in the Plans tab. Dalamud's own log (`/xllog`)
has the full error.

### Sending a bug report

1. Right after it happens, type `/mitcue debug` and click **Copy to clipboard**.
2. Paste the report into the static's channel or a text file, and add a short note: what you expected, what
   happened, which phase and roughly when.

The report covers the game state (zone, job, synced level, client language), which data loaded, the live
session (plan, column, fight clock, recent syncs, every reminder with its times and state), the preview,
the recorder, the last 50 game events, your recent action uses and the problem list. Other players' actions
are left out.

### Recording pulls

A recording is a log of what MitCue saw in one zone visit: enemy casts, resolved actions, combat start and
end, countdowns, duty wipes and your own action uses, each with a timestamp. Recordings are the best way to
tune the sync to real pulls.

1. Before you zone in: `/mitcue` > **General** > tick **Record pulls**. The folder is shown under the checkbox.
2. Play as usual. Each zone visit gets its own file, `<zone id>-<date>-<time>.jsonl` (TOP is `1122-…`), and
   every pull of that visit goes into it. While a file is open, the General tab shows *Recording to … (N
   lines)*.
3. When you're done, untick **Record pulls**, or simply leave the zone. Either one closes the file.
4. Open the folder: `%AppData%\XIVLauncher\pluginConfigs\MitCue\recordings\` (the exact path is also in the
   Debug tab, under *Recorder*). Zip the file and send it with a note of which pulls went wrong.

MitCue records only inside duties and in the zones of its fights, never in towns or the open world (so a
striking dummy outside a duty is not recorded).

## Privacy

- **No network traffic of its own.** MitCue doesn't phone home, check for updates or send telemetry. It
  downloads only when you click **Fetch** in the import window: the sheet or doc you linked, from Google
  (`docs.google.com`, which hands exports over from `googleusercontent.com`). Installing and updating the
  plugin is done by Dalamud, from the repository you added.
- **The AI route sends nothing.** **Copy AI prompt** only copies text to your clipboard. What you paste into
  an AI chat is up to you.
- **Everything stays on your PC.** Settings (with your personal aliases), imported plans and recordings are
  files in Dalamud's `pluginConfigs` folder (see
  [docs/INSTALL.md](docs/INSTALL.md#where-mitcue-keeps-its-files)).
- **Recordings are off by default and never contain player names.** They hold timestamps, action IDs,
  numeric entity IDs, enemy names, countdowns and your own action uses. They don't include chat, player names
  or your character name.
- **The debug report** is only built when you open the Debug tab and only leaves your PC if you paste it
  somewhere. It leaves out other players' actions, but it does contain file paths, which include your Windows
  user name (`C:\Users\<name>\…`). Remove that part before you post the report in public.
- **Chat output is local.** The pull summary and MitCue's messages are printed to your own chat log only.

## For developers

MitCue's source is the `mitcue` branch of
[NoirYamato/DalamudPlugins](https://github.com/NoirYamato/DalamudPlugins/tree/mitcue). `publish-mitcue.ps1`
publishes builds to that repository's `main` branch, which serves the shared `repo.json`: see
[docs/PUBLISHING.md](docs/PUBLISHING.md).

### Building from source

You need the .NET 10 SDK and Dalamud's developer files:

- Windows: XIVLauncher installs them at `%AppData%\XIVLauncher\addon\Hooks\dev\`.
- Linux: `~/.xlcore/dalamud/Hooks/dev/`.
- Anywhere else: unzip <https://goatcorp.github.io/dalamud-distrib/latest.zip> and set `DALAMUD_HOME` to that
  folder.

```sh
dotnet build MitCue.slnx -c Release
dotnet test MitCue.slnx                               # core, plugin and CLI tests
python3 -m unittest discover -s tools/tests           # make-repo-json.py and the CI workflow's Dalamud step
dotnet run --project tools/MitCue.Cli -- --help       # developer CLI, see tools/MitCue.Cli/README.md
```

The plugin package (the zip Dalamud installs, plus its manifest) is written to
`src/MitCue/bin/Release/MitCue/latest.zip` and `MitCue.json`. To test without packaging, add
`src/MitCue/bin/Release/MitCue.dll` (or the Debug build) as a dev plugin; `MitCue.json` sits next to it.

Repository layout:

```
src/MitCue.Core/           core library (no Dalamud): fights, timelines, sync engine, plans, reminders, importer
src/MitCue/                the Dalamud plugin
tests/MitCue.Core.Tests/   core tests (+ tests/fixtures/sheets: snapshots of the example sheets)
tests/MitCue.Plugin.Tests/ plugin tests (sessions, plan store, import window logic; built against Dalamud;
                           references tools/MitCue.Cli for the invariant sweep that compares it with the plugin)
tests/MitCue.Cli.Tests/    CLI tests
tools/MitCue.Cli/          developer CLI: import sheets, print checklists, simulate pulls, check plans and data
tools/RepoJsonCheck/       checks a repo.json and the plugin zip with Dalamud's own manifest types
tools/make-repo-json.py    writes a repo.json from the plugin manifest (CI uses it for a sample)
tools/tests/               tests of make-repo-json.py and of the CI workflow's Dalamud step
data/                      fight catalogs, cactbot timelines, action data, aliases (built into MitCue.Core.dll)
plans/                     the bundled TOP and TEA plans (built into MitCue.Core.dll)
assets/                    the icon
docs/                      design, install guide, plugin internals and test checklist, publishing, research notes
.github/workflows/ci.yml   CI
```

**CI** (`.github/workflows/ci.yml`) runs on every push to `mitcue` and every pull request into it. It builds
against the current Dalamud release, runs all three test projects and the tools' tests, checks the plugin zip
and a sample `repo.json` with `tools/RepoJsonCheck --strict` (a manifest field that a new Dalamud adds fails CI
until `tools/make-repo-json.py` writes it), and uploads `latest.zip` and `MitCue.json` as the
**MitCue-plugin** artifact. CI publishes nothing. For a few minutes after a Dalamud release, Dalamud's version
file and its `latest.zip` can disagree; CI then fails at the Dalamud download step: re-run it a little later.

## Credits and licenses

- **Fight timelines** (`data/timelines/*.txt`, built into `MitCue.Core.dll`) are copied unmodified from
  [cactbot](https://github.com/OverlayPlugin/cactbot) (`ui/raidboss/data/`). They are licensed under the
  Apache License 2.0, copyright cactbot contributors. See [data/timelines/NOTICE](data/timelines/NOTICE) and
  [data/timelines/LICENSE.cactbot](data/timelines/LICENSE.cactbot).
- Libraries shipped in the plugin zip, all under the MIT License:
  - **YamlDotNet** (`YamlDotNet.dll`), copyright Antoine Aubry and contributors;
  - **Open XML SDK** (`DocumentFormat.OpenXml.dll`, `DocumentFormat.OpenXml.Framework.dll`), copyright
    Microsoft Corporation;
  - **System.IO.Packaging** (`System.IO.Packaging.dll`, part of .NET), copyright Microsoft Corporation;
  - **ExcelNumberFormat** (`ExcelNumberFormat.dll`), by the ExcelNumberFormat developers.
- **Dalamud**, **FFXIVClientStructs** and **Lumina** are provided by Dalamud at run time and are not shipped
  with MitCue.
- **Plans:** *Carry the Clear: TOP Healing Plan*, the *LPDU TOP Mitigation Sheet* and *[LPDU] TEA Heal/Mit*,
  by their authors. They are converted for the static's own use (the bundled plans) and used as test
  fixtures.
- **MitCue's own code** doesn't have a license file yet. Ask the author, Noir Yamato, before you reuse it.

FINAL FANTASY XIV © SQUARE ENIX CO., LTD. MitCue is a third-party tool and is not affiliated with or endorsed
by Square Enix.
