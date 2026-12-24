using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr;

// The throws that can carry a player over the edge. Each marks whoever it moves until they have landed, and the run says of
// a marked one what threw them.
internal static class DsrThrows
{
    private const float MarkLasts = 3f;

    private static readonly IReadOnlyDictionary<ushort, string> Whys = new Dictionary<ushort, string>
    {
        [StatusId.ThrownByAJump] = "clipped by someone else's jump and thrown into the wall; keep 5 y away from anyone jumping",
        [StatusId.ThrownByATwister] = "thrown into the wall by a twister someone else walked into; keep 8 y from everyone's until they fade",
        [StatusId.ThrownByExecution] = "thrown into the wall by Execution; it lands on Ser Adelphel's target, who takes it alone",
        [StatusId.ThrownByAMirageDive] = "thrown into the wall by a Mirage Dive on someone else; keep clear of whoever it goes at",
        [StatusId.PushedByFaithUnmoving] =
            "Faith Unmoving pushes 16y from Ser Grinnaux; stand close to him with that much floor behind you, or press Arm's Length or Surecast",
        [StatusId.ThrownByASpiralThrust] = "thrown into the wall by a Spiral Thrust; one line through the middle stays clear of all three",
        [StatusId.ThrownByABroadSwing] = "thrown into the wall by a Broad Swing; wait behind him, then step to the side he swung first",
        [StatusId.PushedByLashingWheel] = "pushed into the wall by Lashing Wheel; stand close to Nidhogg for it",
    };

    // `ignoresKbi` as Knockback's.
    public static IEnemyActionEffect Throw(uint knockbackId, ushort mark, bool ignoresKbi = true)
        => new MarkedThrow(Knockback(knockbackId, ignoresKbi: ignoresKbi), ApplyStatus(mark, MarkLasts), ignoresKbi);

    public static string OverTheEdge(SimCharacter who)
        => Whys.Where(why => who.HasStatus(why.Key)).Select(why => why.Value).FirstOrDefault() ?? DsrZone.PastTheEdge;

    private sealed class MarkedThrow(IEnemyActionEffect knockback, IEnemyActionEffect mark, bool ignoresKbi) : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            var moved = ignoresKbi ? hits : hits.Where(who => !EnemyActionContext.KnockbackImmunityStatuses.Any(who.HasStatus)).ToList();
            knockback.Apply(ctx, moved);
            mark.Apply(ctx, moved);
        }
    }
}
