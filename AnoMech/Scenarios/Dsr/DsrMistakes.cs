using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr;

// What costs a Damage Down in the fight and not a death: the action carries DamageDown among its effects, and a run it
// lands in fails with the action's DeathExplanation as its reason and plays on. One per run; its scenario hands it every
// status gained and ticks it, so all an action caught at once are named together.
public sealed class DsrMistakes(SimWorld world)
{
    public const float DamageDownLasts = 180f;

    public static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -50);

    private readonly List<(SimCharacter Member, EnemyAction Action)> caught = [];

    public void Hear(StatusAdded added)
    {
        if (added is { StatusId: StatusId.DamageDown, Action: { } action, Holder: ISimPartyMember }) caught.Add((added.Holder, action));
    }

    // King Thordan's swing takes most of what a non-tank has and costs no Damage Down.
    public void HearThordansSwing(ActionResolved swing)
    {
        if (swing.Action.ActionId != ActionId.ThordanAttack) return;
        var struck = swing.Hits.Except(swing.Killed).Where(hit => hit is ISimPartyMember member && !member.Role.IsTank()).ToList();
        if (struck.Count > 0) world.Events.Add(swing.Action.Timing.ImpactDelay, () => Tell(struck, swing.Action.DeathExplanation!));
    }

    // A mistake no action's effect decides: the Damage Down, and the run failed with `why`.
    public void Give(IReadOnlyList<SimCharacter> members, string why)
    {
        var living = members.Where(member => member.IsAlive()).ToList();
        if (living.Count == 0) return;
        foreach (var member in living) member.AddStatus(StatusId.DamageDown, DamageDownLasts);
        Tell(living, why);
    }

    // A mistake that costs no Damage Down: only the run.
    public void Tell(IEnumerable<SimCharacter> members, string why) => world.Fail($"{Names(members)}: {why}");

    public void Tick()
    {
        if (caught.Count == 0) return;
        foreach (var hit in caught.GroupBy(one => one.Action.ActionId))
            Tell(hit.Select(one => one.Member), hit.First().Action.DeathExplanation ?? "Damage Down");
        caught.Clear();
    }

    // As a failed run names them.
    public static string Names(IEnumerable<SimCharacter> members) => Names(members.OfType<ISimPartyMember>().Select(member => member.Role));

    public static string Names(IEnumerable<PartyRole> seats) => string.Join(", ", seats.Distinct().Order().Select(SettingsGrid.RoleLabel));
}
