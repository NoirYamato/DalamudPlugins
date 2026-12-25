using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Blade of First Light by the Eater with Ball of Fire or Chains of Condemnation by Grief, one on a short bar and one on a long.
internal sealed class TfvCombos(TfvFight fight)
{
    private const float PuddlesAfterShort = 5.06f, PuddlesAfterLong = 8.07f;
    private const float SideAt = 12.5f;
    // How long one may still be coming to a stop, and how far is a step.
    private const float ComesToAStop = 0.1f, AStep = 0.3f;

    private readonly Dictionary<SimCharacter, (Vector2 At, float From)> condemned = [];
    private readonly List<Vector2> puddles = [];

    // Where Balls of Fire are about to go off.
    public IReadOnlyList<Vector2> Puddles => puddles;

    public static float PuddlesAfter(TfvComboRoll roll) => roll.BladeFirst ? PuddlesAfterLong : PuddlesAfterShort;

    public bool Condemns(SimCharacter member) => condemned.ContainsKey(member);

    public void Play(int time, float bar)
    {
        var roll = fight.State.Combos[time];
        fight.Bar(bar, () => fight.Eater, (roll.BladeFirst, roll.HitsTheMiddle) switch
        {
            (true, true) => ActionId.BladeMiddleShort,
            (true, false) => ActionId.BladeSidesShort,
            (false, true) => ActionId.BladeMiddleLong,
            _ => ActionId.BladeSidesLong,
        });
        fight.Clock.Add(bar, () =>
        {
            var blade = roll.BladeFirst ? TfvActions.BladeShort : TfvActions.BladeLong;
            // From the north wall, since the client draws its omen forward from there.
            foreach (var x in roll.HitsTheMiddle ? (float[])[0f] : [-SideAt, SideAt])
                fight.Eater?.CastFromHelper(blade, at: TfvFight.FacingSouth(new(x, -Geometry.SouthWall)));
        });
        if (roll.Adds == TfvGriefsPart.Fire)
        {
            fight.Bar(bar, () => fight.Grief, roll.BladeFirst ? ActionId.FireLong : ActionId.FireShort);
            fight.Clock.Add(bar + PuddlesAfter(roll), () =>
            {
                foreach (var (_, member) in fight.Living)
                {
                    puddles.Add(member.Position.Flat());
                    fight.Grief?.CastFromHelper(TfvActions.FirePuddle, at: TfvFight.FacingSouth(puddles[^1]));
                }
            });
            fight.Clock.Add(bar + PuddlesAfter(roll) + TfvActions.FirePuddle.ReleasesAfter(), puddles.Clear);
        }
        else
        {
            fight.Bar(bar, () => fight.Grief, roll.BladeFirst ? ActionId.ChainsLong : ActionId.ChainsShort);
            fight.Clock.Add(bar, () => fight.HitEveryone(roll.BladeFirst ? TfvActions.CondemnationLong : TfvActions.CondemnationShort, Vector2.Zero));
        }
    }

    public void Hear(StatusAdded added)
    {
        if (added.StatusId == StatusId.ChainsOfCondemnation) condemned[added.Holder] = (added.Holder.Position.Flat(), fight.Now + ComesToAStop);
    }

    public void Tick()
    {
        foreach (var (member, (at, from)) in condemned.ToList())
        {
            var now = member.Position.Flat();
            if (!member.IsAlive() || !member.HasStatus(StatusId.ChainsOfCondemnation)) condemned.Remove(member);
            else if (fight.Now < from) condemned[member] = (now, from);
            else if (Vector2.Distance(now, at) > AStep)
            {
                condemned.Remove(member);
                fight.Mistakes.Tell([member], "moved under Chains of Condemnation; stand still for the two seconds after its bar");
            }
        }
    }
}
