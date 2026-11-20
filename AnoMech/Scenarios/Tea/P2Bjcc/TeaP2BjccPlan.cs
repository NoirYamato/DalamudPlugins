using System;
using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

// What LPDU's split strat asks of each seat where the fight leaves a choice. After Gavel both tanks take the bosses to
// the west wall and stack there for Double Rocket Punch; the physical ranged crosses to the east wall alone to bait Super
// Jump and steps along it once Brute Justice has landed; the other five walk west out of Apocalyptic Ray's reach as
// Super Jump's bar shows.
//
// The one piece of strat the scenario reads, for the start-of-run chat lines naming the human's duties. A human tank's
// include where it takes its boss, since each boss walks after a tank out of its reach and no move of the strat's
// reaches a human, and the cooldown the punch asks of a tank's job.
public sealed class TeaP2BjccPlan
{
    public PartyRole HumanSeat { get; }
    public uint HumanJob { get; }

    public TeaP2BjccPlan(PartyRole humanSeat, uint humanJob)
    {
        HumanSeat = humanSeat;
        HumanJob = humanJob;
    }

    // The human's job as their client has it.
    public static TeaP2BjccPlan For(SimParty party)
        => new(party.PlayerRole, party.Player is null ? 0u : Natives.BattleCharas.LocalPlayer.ClassJob);

    // The human sits in a tank's seat on a tank's job.
    public bool HumanTanks => HumanSeat.IsTank() && PartyPresets.SkipRoleForJob(HumanJob).IsTank();

    public PartyRole BaitsSuperJump => PhysRangedDps;

    // The start-of-run chat lines naming the human's duties in the parts the run plays.
    public IReadOnlyList<string> ChatLines(Func<TeaP2BjccPart, bool> plays)
    {
        var lines = new List<string>();
        if (plays(TeaP2BjccPart.SuperJump)) lines.Add(SuperJumpsLine());
        return lines;
    }

    private string SuperJumpsLine()
    {
        if (HumanSeat == MainTank)
            return "Your Brute Justice: he stays put while you are within 9 y of him, and beyond that walks after you until he is 8 y from you. "
                   + "After Gavel take him to the west wall; the off tank stacks on you there, on your inward side. "
                   + "Double Rocket Punch is a tank buster on you, shared with whoever stands within 3 y: the off tank and nobody else"
                   + (HumanTanks ? ", and it needs a cooldown up as its bar ends" : "")
                   + ". Stay at the wall after it: Apocalyptic Ray reaches 25.5 y from where he lands";
        if (HumanSeat == OffTank)
            return "Your Double Rocket Punch: stand on the main tank at the west wall, within 3 y of it as the bar ends: it is shared between the two of you"
                   + (HumanTanks ? ", and it needs a cooldown up" : "")
                   + ". Cruise Chaser stays put while you are within 8.5 y of him and walks after you beyond that. Stay at the wall for Apocalyptic Ray";
        if (HumanSeat == BaitsSuperJump)
            return "Your Super Jump: cross to the east wall, alone, and be the player farthest from Brute Justice as its bar ends: "
                   + "he lands on that player and hits everyone else within 10 y of it. Once he has landed, step 6 to 7 y along the wall, to his side: "
                   + "he then fires Apocalyptic Ray back across the arena, a wide cone 25.5 y deep, five times";
        return "Your Super Jump and Apocalyptic Ray: stay more than 3 y from the tanks for Double Rocket Punch, and leave the east wall to the physical ranged: "
               + "Brute Justice lands on whoever is farthest from him. When Super Jump's bar shows, walk west past the D marker: the ray reaches 25.5 y from where he lands";
    }
}
