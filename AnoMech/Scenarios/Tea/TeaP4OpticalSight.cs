using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP4Actions;

namespace AnoMech.Scenarios.Tea;

public enum TeaP4OpticalSightKind { Spread, Stack }

// Optical Sight's markers and the Reprobations they call: a spread on every living player, or two stacks on the two
// marked. The rows carry no effect; who dies is decided here from where everyone stands as each goes off, and whoever a
// Reprobation hits carries its Magic Vulnerability Up, which only shows. A spread on another player and a player in both
// stacks die (UNVERIFIED: each was seen only once). A tank under its invulnerability is spared a spread, a stack too thin
// and both stacks (UNVERIFIED: no source says), but not the Faithlessness a stack taken alone sets off.
public sealed class TeaP4OpticalSight(TeaP4PerfectAlexander fight)
{
    internal const string InAnotherSpread =
        "Stood in another player's Individual Reprobation: everyone must stand more than 6 y from everyone else";
    internal const string InBothStacks = "Stood in both Collective Reprobations: each player must take one of the two stacks";
    internal const string TooFewInAStack = "Shared a Collective Reprobation with only one other: each stack needs three or more";
    internal const string AStackTakenAlone = "A Collective Reprobation was taken alone, which sets off Faithlessness on everyone";

    // From a stack's markers on: the two marked, the strat's read and the stacks'; a stack marking nobody leaves none.
    public (PartyRole First, PartyRole Second)? StackMarked { get; private set; }

    // A spread marks every living seat; a stack the first two living seats of the order. With fewer than two living, the
    // stack marks nobody, and its Reprobation does nothing.
    public void Mark(float at, TeaP4OpticalSightKind kind, IReadOnlyList<PartyRole> stackOrder,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            if (kind == TeaP4OpticalSightKind.Spread)
            {
                foreach (var member in fight.World.Party.ActiveMembers()) member.AttachLockonVfx(P4LockonId.Spread);
                return;
            }
            StackMarked = null;
            var marked = stackOrder.Where(seat => Living(seat) is not null).Take(P4Rules.StackMarkers).ToList();
            if (marked.Count < P4Rules.StackMarkers) return;
            StackMarked = (marked[0], marked[1]);
            foreach (var seat in marked) Living(seat)!.AttachLockonVfx(P4LockonId.Stack);
        }, file, line);

    // A stack goes off on the two its markers named.
    public void Reprobation(float at, TeaP4OpticalSightKind kind, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (kind == TeaP4OpticalSightKind.Spread)
        {
            Spread(at, file, line);
            return;
        }
        fight.At(at, () =>
        {
            if (StackMarked is { } marked) Stacks([Living(marked.First), Living(marked.Second)]);
        }, file, line);
    }

    public void Spread(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played) return;
            var living = fight.World.Party.ActiveMembers().ToList();
            foreach (var member in living) fight.CastFromHelper(Actions.IndividualReprobation, member);
            foreach (var member in living) Vulnerable(member);
            var verdicts = new Verdicts();
            foreach (var member in living.Where(member => !TeaParty.Invulnerable(member)))
                if (living.Any(other => other != member && Within(member, other)))
                    verdicts.Kill(member, P4ActionId.IndividualReprobation, InAnotherSpread);
            verdicts.Deal();
        }, file, line);

    public void Stack(float at, SimCharacter first, SimCharacter second, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () => Stacks([first.IsAlive() ? first : null, second.IsAlive() ? second : null]), file, line);

    // A dead target's stack doesn't go (UNVERIFIED).
    private void Stacks(IReadOnlyList<SimCharacter?> targets)
    {
        fight.Presses.CatchUp();
        if (!fight.Played) return;
        var living = fight.World.Party.ActiveMembers().ToList();
        var stacks = targets.OfType<SimCharacter>().Select(target => (Target: target, In: living.Where(member => Within(member, target)).ToList())).ToList();
        foreach (var (target, _) in stacks) fight.CastFromHelper(Actions.CollectiveReprobation, target);
        foreach (var member in stacks.SelectMany(stack => stack.In).Distinct()) Vulnerable(member);
        if (stacks.Any(stack => stack.In.Count == 1))
        {
            fight.World.Party.WipeAllPlayers(P4ActionId.Faithlessness, AStackTakenAlone);
            return;
        }
        var verdicts = new Verdicts();
        foreach (var member in living.Where(member => !TeaParty.Invulnerable(member)))
        {
            if (stacks.Count(stack => stack.In.Contains(member)) > 1)
                verdicts.Kill(member, P4ActionId.CollectiveReprobation, InBothStacks);
            else if (stacks.Any(stack => stack.In.Contains(member) && stack.In.Count < P4Rules.AStackNeedsAtLeast))
                verdicts.Kill(member, P4ActionId.CollectiveReprobation, TooFewInAStack);
        }
        verdicts.Deal();
    }

    private static void Vulnerable(SimCharacter member)
        => member.AddStatus(P4StatusId.MagicVulnerabilityUp, P4Duration.ReprobationVulnerability);

    private SimCharacter? Living(PartyRole seat) => fight.World.Party.Get(seat) is { } member && member.IsAlive() ? member : null;

    private static bool Within(SimCharacter member, SimCharacter centre)
        => Vector2.Distance(new Vector2(member.Position.X, member.Position.Z), new Vector2(centre.Position.X, centre.Position.Z)) <= P4Geometry.ReprobationRadius;
}
