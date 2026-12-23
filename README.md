
# ![NoirMech](images/icon.png) NoirMech

*A fork of [AnoMech](https://github.com/anomek/AnoMech), another FFXIV mechanics simulator*

---
 
Simulate FFXIV raid mechanics client-side for solo practice. Go to any Inn, open the plugin with `/noirmech` and start practicing!

Thanks to improvemnts by [WorstAquaPlayer](https://github.com/WorstAquaPlayer) plugin is quite stable now! No more 
crashes after training session.

**WARNING!!!**

**You are cut off from server traffic while in the sim zone.** To keep the
fake zone stable, the plugin firewalls incoming packets from the server.  
While simulating:
  * Players joining or leaving your party will not appear in the party list
  until you leave the sim zone.
  * Ready checks will not pop.
 


## Installation

Add `https://raw.githubusercontent.com/NoirYamato/DalamudPlugins/main/repo.json` as a custom plugin repository.
Full steps: https://github.com/NoirYamato/DalamudPlugins

## Beta: Advanced Simulation Resolution

The simulator now includes a beta feature that properly resolves most skills, triggers, and gauges during simulation.
As this feature is still in beta, some edge cases and less common interactions may not yet resolve correctly.


## Currently implemented 
All using default NA pf strats unless noted otherwise:
- Dancing Mad (Ultimate)
    - P1 Kefka _EU_ \[LPDU\] Light PF: the [Graven Images](https://raidplan.io/plan/_5FyPYATLhNYkq8S) and [Tele-trouncing](https://raidplan.io/plan/saC2CjTaXmSApm6y), from the pull to his leaving, starting at any of its four parts (no health or enrage); Tele-trouncing _by [Evernow](https://github.com/Evernow)_
    - P2 Forsaken Kefka _EU_ \[LPDU\] Light PF: [Forsaken](https://raidplan.io/plan/142oXOZpPc_jh3dd), [Trines](https://raidplan.io/plan/A0xlCay835pm5qxs) and [Wings of Destruction](https://raidplan.io/plan/9aBIH3XPTrBlP2H9), from his appearing to the throw, starting at any of its three parts (no health or enrage); also as _EU_ Buddies, G1/G2, whose stacks follow their buddy into Forsaken's first towers; Forsaken's bots _by [Wydox](https://github.com/Wydox)_
    - P3 Exdeath and Chaos _EU_ \[LPDU\] Light PF: [Bowels of Agony and Limit Cut](https://raidplan.io/plan/-j_AAEyx6yACuTve) and [Black Hole](https://raidplan.io/plan/vO5T6KpnHKV4tOXo), from the pull to the end of Stomp-a-Mole, starting at any of its five parts (no health or enrage); also as _EU_ [Buddies, G1/G2](https://raidplan.io/plan/ZhNPOdHVgc48yZsQ), with Stomp-a-Mole by light party; the Limit Cut and Black Hole drills it is built on _by [Evernow](https://github.com/Evernow)_
    - P4 Kefka Says _EU_ [\[LPDU\] Light PF](https://raidplan.io/plan/guufe9q559evt7pj), from his appearing to his leaving, starting at either of its two parts (no health or enrage); the mechanics it is built on _by [Evernow](https://github.com/Evernow)_
    - P5 Ultima Kefka _EU_ [\[LPDU\] Light PF](https://raidplan.io/plan/oUzw_Lko7EgVVn4a), from his appearing to Forsaken Null, starting at any of its six parts (no health or enrage); Flood _by [Evernow](https://github.com/Evernow)_, Celestriad _by [RoarkGit](https://github.com/RoarkGit)_ and the exaflares _by [Wydox](https://github.com/Wydox)_
- Futures Rewritten (Ultimate) _by [grayparser](https://github.com/grayparser)_
    - P1 Fatebreaker _EU_ [\[LPDU\] Light PF](https://raidplan.io/plan/VDACL8AfJQ485AxD), from the pull to his fall, starting at any of its four parts (no health or enrage)
    - P2 Usurper of Frost _EU_ [\[LPDU\] Light PF](https://raidplan.io/plan/mi0w4jnkggWnOTDT), from her arrival to the ice veil's fall, starting at any of its five parts (no health or enrage)
    - P3 Oracle of Darkness _EU_ [\[LPDU\] Light PF](https://raidplan.io/plan/OCGsXXXpUHCT5QiH), from Ultimate Relativity to Memory's End, starting at either of its two parts (no health or enrage)
    - P4 Usurper and Oracle _EU_ [\[LPDU\] Light PF](https://raidplan.io/plan/scWeh81_SDmJyOsn), from Materialization to their fall, with [fast dragons](https://raidplan.io/plan/PPZ2sl43DYxq2vZ8) for Crystallize Time, starting at any of its three parts (no health or enrage)
    - P5 Pandora _EU_ \[LPDU\] Light PF, from Fulgent Blade to her fall, all three cycles, with the tank limit break 3 for Pandora's Box and the melee limit break 3 for Paradise Lost, starting at any of its six parts (no health)
- The Omega Protocol (Ultimate)
    - P1 Omega _EU_ [\[LPDU\] Light PF](https://raidplan.io/plan/7gDX3dkkPX1kO9u2), from the pull to Omega's leaving before Atomic Ray, starting at any of its three parts (no health or enrage)
    - P2 Omega-M and Omega-F _EU_ \[LPDU\] Light PF: Firewall and the Solar Rays, Party Synergy ([\[LPDU\] BPOG/GOPB](https://ff14.toolboxgaming.space/?id=502396712985961&preview=1)) and Limitless Synergy into Cosmo Memory, starting at any of its three parts (no health or enrage)
    - P3 Omega Reconfigured _EU_ \[LPDU\] Light PF: the [Intermission](https://raidplan.io/plan/46r495ZATq3kCqz1), [Hello World](https://ff14.toolboxgaming.space/?id=702399575985961&preview=1) and [Monitors](https://ff14.toolboxgaming.space/?id=736282987145761&preview=1), from the end of P2 to the phase's end, starting at any of its three parts; automarkers on or off
    - P4 Blue Screen _EU_ [\[LPDU\] Light PF](https://ff14.toolboxgaming.space/?id=595188367474761&preview=1)
    - P5 Run: Dynamis _EU_: Delta ([\[LPDU\] Light PF](https://ff14.toolboxgaming.space/?id=955389449416761&preview=1)), Sigma ([\[LPDU\] Light PF](https://ff14.toolboxgaming.space/?id=955389449416761&preview=1)) and Omega ([\[LPDU\] Light PF](https://ff14.toolboxgaming.space/?id=955389449416761&preview=1), with the Hello World layout of [Tessan's visual guide](https://youtu.be/qNdjZOgCU1I?t=2310)), with Omega's Solar Rays between them and Quickening Dynamis carried on, starting at any of its three parts; automarkers on or off
    - P6 Alpha Omega _EU_ [\[LPDU\] Light PF](https://raidplan.io/plan/mh3bX4KJ9d8rT9nk), all of P6 through the enrage with every seat's limit breaks, yours as LPDU assigns them (tanks and melee by job priority, healers and ranged by seat); start from any part; needs Resolve your own actions on, and limit breaks count whatever Require tank mitigation says
- Dragonsong's Reprise (Ultimate)
    - P3 Nidhogg
      - EU (default)
        - Easthogg (LPDU)
      - NA
        - Westhogg (NAUR)
    - P5 Wrath of the Heavens: stack on Vidofnir's side, blue NW, Altar Flare kited south
    - P5 Death of the Heavens: NAUR, HRMTTMRH lineup, Dooms north
    - P6 Wroth Flames: automarkers, Attack spreads, Bind and Ignore pairs
    - P7 Exaflare's Edge: in or out beside the safe exaflare, then into it
- The Epic of Alexander (Ultimate)
    - P1 Living Liquid _EU_ [\[LPDU\] Light PF](https://ff14.toolboxgaming.space/?id=898892004518371&preview=1), from the pull through Limit Cut ([\[LPDU\] Light PF](https://ff14.toolboxgaming.space/?id=729899133478371&preview=1)) to J Kick
    - P2 BJCC _EU_ [\[LPDU\] Light PF](https://ff14.toolboxgaming.space/?id=329896150768371&preview=1), the split strat, from J Kick to both bosses' fall
    - P3 Alexander Prime _EU_ [\[LPDU\] Light PF](https://ff14.toolboxgaming.space/?id=829897075478371&preview=1), from Temporal Stasis to Divine Judgment's last blow, Wormhole with NAUR's moves and LPDU's priority for the Enumerations
    - P4 Perfect Alexander _EU_ [\[LPDU\] Light PF](https://ff14.toolboxgaming.space/?id=629893840968371&preview=1), from just before he turns targetable to his fall in Temporal Prison (no health or enrage)
- The Weapon's Refrain (Ultimate)
    - P1 Garuda _EU_ \[LPDU\] Light PF, from the pull to her fall (no health or enrage)
    - P2 Ifrit _EU_ \[LPDU\] Light PF, from his first dash to his fall (no health or enrage)
    - P3 Titan _EU_ \[LPDU\] Light PF, from his landing to his fall (no health or enrage); its gaols are Titan Gaols' _by [Asunnya](https://github.com/Asunnya)_
    - P4 Ultima Weapon _EU_ \[LPDU\] Light PF, from Titan's fall to Ultima's, starting at any of its five parts (no health or enrage); it builds on Ultimate Predation and Suppression _by [WorstAquaPlayer](https://github.com/WorstAquaPlayer)_ and Ultimate Annihilation _by [Asunnya](https://github.com/Asunnya)_
- The Unending Coil of Bahamut (Ultimate) _by [RoarkGit](https://github.com/RoarkGit)_
    - P1 Twintania _EU_ \[LPDU\] Light PF, from the pull to her third neurolink (no health)
    - P2 Nael deus Darnus _EU_ \[LPDU\] Light PF, from Heavensfall to her fall after the divebombs (no health)
    - P3 Bahamut Prime _EU_ \[LPDU\] Light PF, from Seventh Umbral Era to Grand Octet (no health)
    - P4 Twintania and Nael _EU_ \[LPDU\] Light PF, from Bahamut Prime's favour to both falling (no health)
    - P5 Golden Bahamut _EU_ \[LPDU\] Light PF, from Phoenix's raise to the Morn Afah enrage (no health), the Exaflares among it

## Details

* Spawns fake party members and boss NPCs into the live game client
* Drives their positions, cast bars, tethers, and VFX so mechanics play out visually
* Your fake party members are full fledged bots that will do mechanics.  
  Some scanarios also have solo mode where you can practice without disctractions.


## How to help
1. Please provide feedback and report any issues in scenarios: bad timing, damage, config not working at it supposed
2. Bot AI currently only covers strategies from my region. Adding strategies for other regions requires little coding.
   Feel free to create pull request or contact me.
3. Adding new scenario is more involved. `tools/parser.py` generates a baseline scenario from a log, which still
   needs randomization, mechanic-failure logic and bot AI added by hand.
4. Plugin-development or reverse-engineering help, and improvement ideas, are also welcome.


## Known issues
* Visuals should closely match retail, but damage snapshot timings are best guesses
* In scenarios for Top Omega Protocol (Ultimate):
  * Tether distance threshold are very rough estimations
* Not all skills will resolve properly

#  Acknowledgments

Thanks for contributors:
* [WorstAquaPlayer](https://github.com/WorstAquaPlayer) - rewriting core & fixing crashes, extra scenarios
* [Wydox](https://github.com/Wydox) - core improvements, extra scenarios and strategies
* [Evernow](https://github.com/Evernow) - multiplayer (WIP), core improvements, extra scenarions and strategies
* [RoarkGit](https://github.com/RoarkGit) - win streaks, extra scenarios
* [grayparser](https://github.com/grayparser) - core improvements, extra scenarios
* [altair9x](https://github.com/altair9x) - extra strategies
* [Quantumlyy](https://github.com/Quantumlyy) - extra strategies
* [Linqx](https://github.com/Linqx) - success/failure checkmarks
* [AppleCronch](https://github.com/AppleCronch) - extra strategies

AnoMech leans heavily on the work of other Dalamud plugins. Huge thanks to their authors!  
Without them, the following would not be possible:

AnoMech's zone changes are built on **Hyperborea**, which served as the baseline for loading a solo duty arena.                                                                                                                                                                                   
[Evernow](https://github.com/Evernow) has since improved that code and made it safer to use.                                                                                                                                                                                                      

**FFXIV-RaidsRewritten** was the initial inspiration for the project, though it is no longer part of the                                                                                                                                                                              
codebase anymore.
