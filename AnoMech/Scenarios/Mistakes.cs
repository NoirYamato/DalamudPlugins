using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios;

// What costs a Damage Down in a fight and not a death: the action carries the fight's Damage Down among its effects, and a
// run it lands in fails with the action's DeathExplanation as its reason and plays on. One per run; its scenario hands it
// every status gained and ticks it, so all an action caught at once are named together.
public class Mistakes(SimWorld world, ushort damageDown, float lasts)
{
    private readonly List<(SimCharacter Member, EnemyAction Action)> caught = [];

    protected SimWorld World => world;

    public void Hear(StatusAdded added)
    {
        if (added.StatusId == damageDown && added is { Action: { } action, Holder: ISimPartyMember }) caught.Add((added.Holder, action));
    }

    // A mistake no action's effect decides: the Damage Down, and the run failed with `why`.
    public void Give(IReadOnlyList<SimCharacter> members, string why)
    {
        var living = members.Where(member => member.IsAlive()).ToList();
        if (living.Count == 0) return;
        foreach (var member in living) member.AddStatus(damageDown, lasts);
        Tell(living, why);
    }

    // A mistake that costs no Damage Down: only the run.
    public void Tell(IEnumerable<SimCharacter> members, string why) => world.Fail($"{NamesHere(members)}: {why}");

    public void Tick()
    {
        if (caught.Count == 0) return;
        foreach (var hit in caught.GroupBy(one => one.Action.ActionId))
            Tell(hit.Select(one => one.Member), hit.First().Action.DeathExplanation ?? "Damage Down");
        caught.Clear();
    }

    private string NamesHere(IEnumerable<SimCharacter> members) =>
        Names(members.OfType<ISimPartyMember>().Select(member => member.Role), world.Party.Seats);

    // As a failed run names them.
    protected static string Names(IEnumerable<PartyRole> seats, PartySeats party) =>
        string.Join(", ", seats.Distinct().Order().Select(seat => SettingsGrid.RoleLabel(seat, party)));
}
