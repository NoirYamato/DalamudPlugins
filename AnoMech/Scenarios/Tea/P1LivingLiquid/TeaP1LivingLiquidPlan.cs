using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Tea.P1LivingLiquid;

// What LPDU asks of each seat where the fight leaves a choice: which tank holds which boss through the pull, which
// damage dealer takes which Jagd Doll, which tank takes which Drainage tether, and the order the two healers cleanse
// Throttle in.
//
// At the pull the main tank holds both bosses but for the first hand: the off tank takes the Liquid Hand away as it
// splits off, the main tank Provokes it once it shows its palm and the off tank Provokes it back after the busters.
// Each damage dealer takes the doll of its own quarter, with the open quarter north: R1 north-east, M2 south-east, M1
// south-west, R2 north-west. A human in a tank's seat on a job without Provoke is held to none of a tank's presses: the
// run presses them for the seat.
//
// Each tank takes the tether from the tornado on its own side, the main tank the east one's and the off tank the west
// one's; when the middle tornado tethers, its tether goes to the tank whose side tornado has none. Each healer cleanses
// itself first, then H1 works down the party list from the top and H2 up from the bottom.
//
// A human in a healer's seat on a job without Esuna is held to no cleanse: the run cleanses for the seat.
public sealed class TeaP1LivingLiquidPlan
{
    // UNVERIFIED: that the client's party list shows the seats in this order; it may sort each role by job.
    private static readonly PartyRole[] PartyListFromTheTop =
        [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    public PartyRole HumanSeat { get; }
    public uint HumanJob { get; }

    public TeaP1LivingLiquidPlan(PartyRole humanSeat, uint humanJob)
    {
        HumanSeat = humanSeat;
        HumanJob = humanJob;
    }

    // The human's job as their client has it.
    public static TeaP1LivingLiquidPlan For(SimParty party)
        => new(party.PlayerRole, party.Player is null ? 0u : Natives.BattleCharas.LocalPlayer.ClassJob);

    // The human sits in a tank's seat on a tank's job.
    public bool HumanTanks => HumanSeat.IsTank() && PartyPresets.SkipRoleForJob(HumanJob).IsTank();

    // The human sits in a healer's seat on a healer's job.
    public bool HumanCleanses => IsHealer(HumanSeat) && IsHealer(PartyPresets.SkipRoleForJob(HumanJob));

    public IReadOnlyList<PartyRole> CleanseOrder(PartyRole healer)
    {
        var others = healer == ShieldHealer ? Enumerable.Reverse(PartyListFromTheTop) : PartyListFromTheTop;
        return [healer, .. others.Where(seat => seat != healer)];
    }

    // The quarter, in the frame the tornadoes name, whose Jagd Doll `seat` takes.
    public TeaP1Quarter? DollOf(PartyRole seat) => seat switch
    {
        PhysRangedDps => TeaP1Quarter.Northeast,
        MeleeDpsB => TeaP1Quarter.Southeast,
        MeleeDpsA => TeaP1Quarter.Southwest,
        CasterDps => TeaP1Quarter.Northwest,
        _ => null,
    };

    // The tornado whose tether `tank` takes, of the two that tether.
    public TeaP1Tornado? TetherOf(PartyRole tank, IReadOnlyCollection<TeaP1Tornado> tethering)
    {
        if (!tank.IsTank()) return null;
        var itsSide = tank == MainTank ? TeaP1Tornado.East : TeaP1Tornado.West;
        if (tethering.Contains(itsSide)) return itsSide;
        return tethering.Contains(TeaP1Tornado.Middle) ? TeaP1Tornado.Middle : null;
    }

    private static bool IsHealer(PartyRole role) => role is RegenHealer or ShieldHealer;
}
