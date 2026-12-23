using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// The pull, Ascalon's Mercy Concealed with the three Mights after it, and what of those comes back later.
public sealed partial class DsrP2KingThordanScenario
{
    private const float MercyLocksAfter = 3.0f;
    private const float MercyConesAfter = 3.08f;

    private void Opening()
    {
        clock.Add(0f, () => Follow(MainTank));
        clock.Add(0.61f, () => world.Map.BattleTalk(BNpcNameId.WanderingMinstrel, P2BattleTalk.InPursuitOfTheArchbishop, 5000, 0, BattleTalkStyle.Dark));
        clock.Add(5.97f, () => thordan?.BattleTalk(P2BattleTalk.YourFeebleLight, 5000));
        Swing(4.03f);
        Swing(7.15f);
        Mercy(9.20f);
        Might(15.31f);
        Might(16.97f);
        Might(18.62f);
    }

    private void Swing(float at) => clock.Add(at, () =>
    {
        if (thordan is { Targetable: true, IsCasting: false, Target: { } target } && target.IsAlive()) thordan.Cast(DsrP2Actions.Attack, target);
    });

    // It takes most of what a non-tank has and costs no Damage Down.
    private void TellWhoStoodInHisSwing(ActionResolved swing)
    {
        var struck = swing.Hits.Except(swing.Killed).Where(hit => hit is ISimPartyMember member && !member.Role.IsTank()).ToList();
        if (struck.Count > 0) world.Events.Add(swing.Action.Timing.ImpactDelay, () => mistakes.Tell(struck, swing.Action.DeathExplanation!));
    }

    // Each cone goes where its player stood as the bar ended, not where they stand as it lands.
    private void Mercy(float at)
    {
        clock.Add(at, () => thordan?.Cast(P2ActionId.AscalonsMercyConcealed, animationLock: 1.6f));
        clock.Add(at + MercyLocksAfter, () =>
        {
            state.LockedCones.Clear();
            if (thordan is not null) state.LockedCones.AddRange(Living().Select(member => DegreesOf(member.Position - thordan.Position)));
        });
        clock.Add(at + MercyConesAfter, () =>
        {
            foreach (var degrees in state.LockedCones)
                thordan?.CastFromHelper(DsrP2Actions.AscalonsMercyConcealed, at: new Placement(thordan.Position, RotationOf(degrees)));
        });
    }

    private void Might(float at) => clock.Add(at, () =>
    {
        if (thordan is not { Targetable: true, Target: { } target } || !target.IsAlive()) return;
        var slashed = Carries(target, P2StatusId.SlashingResistanceDown) && !TankPresses.InvulnerabilityUp(target);
        thordan.Cast(slashed ? DsrP2Actions.AscalonsMightOnASlashedTank : DsrP2Actions.AscalonsMight, target);
    });

    // Whoever put it there.
    private static bool Carries(SimCharacter member, ushort statusId) => member.ActiveStatuses.Any(status => status.StatusId == statusId);
}
