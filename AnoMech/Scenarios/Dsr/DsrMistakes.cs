using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr;

public sealed class DsrMistakes(SimWorld world) : Mistakes(world, StatusId.DamageDown, DamageDownLasts)
{
    public const float DamageDownLasts = 180f;

    public static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -50);

    // King Thordan's swing takes most of what a non-tank has and costs no Damage Down.
    public void HearThordansSwing(ActionResolved swing)
    {
        if (swing.Action.ActionId != ActionId.ThordanAttack) return;
        var struck = swing.Hits.Except(swing.Killed).Where(hit => hit is ISimPartyMember member && !member.Role.IsTank()).ToList();
        if (struck.Count > 0) World.Events.Add(swing.Action.Timing.ImpactDelay, () => Tell(struck, swing.Action.DeathExplanation!));
    }

    public static string Names(IEnumerable<SimCharacter> members) => Names(members.OfType<ISimPartyMember>().Select(member => member.Role));

    public static string Names(IEnumerable<PartyRole> seats) => Names(seats, PartySeats.Full);
}
