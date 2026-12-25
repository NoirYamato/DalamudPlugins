using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Scenarios.Amt.Pari;

public sealed partial class AmtPariScenario
{
    private const float SheLeaves = 237.26f, SheComesBack = 255.43f;
    // From the moment a tower takes whoever is in it.
    private const float ATowerLeftEmptyBurstsAfter = 1.41f;
    private static readonly float[] TargetsAreClearedAfter = [6f, 13f];

    private void Doubling()
    {
        clock.Add(230.18f, () =>
        {
            StandStill();
            Pari?.Cast(ActionId.Doubling);
        });
        var clones = new Dictionary<AmtDouble, SimEnemy?>();
        for (var set = 0; set < 2; set++)
        {
            var its = Set(set).ToList();
            clock.Add(236.9f + set * SetsComeApart, () =>
            {
                foreach (var clone in its) clones[clone] = SpawnClone(AmtPariPlaces.FacingTheMiddle(clone.Wall.Stands()));
            });
        }
        clock.Add(SheLeaves, () =>
        {
            Pari?.SetTargetable(false);
            Pari?.PlayActionTimeline(ActionTimelineId.WarpStart);
        });
        clock.Add(237.43f, () =>
        {
            foreach (var clone in Set(0)) clones[clone]?.Cast(AmtPariActions.FirstFableflight[clone.Arm]);
            foreach (var clone in Set(1)) clones[clone]?.Cast(AmtPariActions.SecondFableflight[clone.Arm]);
        });
        clock.Add(239.38f, () =>
        {
            PairThemOff();
            for (var set = 0; set < 2; set++)
                foreach (var clone in Set(set)) TakesAim(clones[clone], state.CloneIsOn.GetValueOrDefault(clone), TargetsAreClearedAfter[set]);
            MarkTheTargetsOf(0);
        });
        clock.Add(246.39f, () => MarkTheTargetsOf(1));
        TowersAndCuts(0, towers: 239.46f, glows: 245.99f, cuts: 246.06f, setsOff: 247.50f, leaves: 249.4f);
        TowersAndCuts(1, towers: 246.48f, glows: 252.99f, cuts: 252.97f, setsOff: 254.40f, leaves: 256.3f);
        clock.Add(SheComesBack, () =>
        {
            StandStill();
            Pari?.TeleportTo(InTheMiddle);
            Pari?.SetTargetable(true);
            Pari?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });

        IEnumerable<AmtDouble> Set(int set) => state.Clones.Skip(set * 2).Take(2);

        void TowersAndCuts(int set, float towers, float glows, float cuts, float setsOff, float leaves)
        {
            clock.Add(towers, () =>
            {
                foreach (var tower in state.Towers[set]) Pari?.CastFromHelper(AmtPariActions.Tower, at: new Placement(tower.OnTheFloor(), 0f));
            });
            GlowsWhileCutting(glows, glows + 2.27f, () => Set(set).Select(clone => (clones.GetValueOrDefault(clone), clone.Arm)));
            foreach (var clone in Set(set))
            {
                clock.Add(cuts, () => CutsWhereItsTargetStands(clones[clone], clone));
                Rides(setsOff, () => clones[clone], clone.Arm, () => clone.Wall.LeavesTheFloor(state.CloneGoesTo[clone]));
            }
            clock.Add(leaves, () =>
            {
                foreach (var clone in Set(set)) clones.GetValueOrDefault(clone)?.FadeOut();
            });
        }

        void MarkTheTargetsOf(int set)
        {
            foreach (var clone in Set(set)) world.Party.Living(state.CloneIsOn.GetValueOrDefault(clone))?.AttachLockonVfx(LockonId.ACloneIsOnYou);
        }
    }

    // Each takes a player of its own, so that all of them together are as near to theirs as can be.
    private void PairThemOff()
    {
        var seats = world.Party.Seats.Roles;
        var best = Orders(seats).MinBy(order => order.Zip(state.Clones).Sum(pair => world.Party.Get(pair.First) is { } member
            ? Vector2.Distance(member.Position.Flat(), pair.Second.Wall.Stands())
            : 0f))!;
        foreach (var (role, clone) in best.Zip(state.Clones)) state.CloneIsOn[clone] = role;
    }

    private static IEnumerable<IReadOnlyList<PartyRole>> Orders(IReadOnlyList<PartyRole> seats)
        => seats.Count == 0 ? [[]] : seats.SelectMany(first => Orders(seats.Where(seat => seat != first).ToList()).Select(rest => (IReadOnlyList<PartyRole>)[first, .. rest]));

    private void TakesAim(SimEnemy? clone, PartyRole on, float lasts)
    {
        if (world.Party.Living(on) is not { } member) return;
        world.Tether(clone, member, TetherId.ClonesTarget, lasts);
        member.AddStatus(StatusId.Prey, lasts);
    }

    private void CutsWhereItsTargetStands(SimEnemy? from, AmtDouble clone)
    {
        var stands = AmtPariPlaces.FacingTheMiddle(clone.Wall.Stands());
        var to = clone.Wall.RidesTo(world.Party.Get(state.CloneIsOn.GetValueOrDefault(clone))?.Position.Flat() ?? Vector2.Zero);
        state.CloneGoesTo[clone] = to;
        from?.CastFromHelper(AmtPariActions.DoublingsHalf[clone.Arm], to.OnTheFloor(), at: stands.Face(to.OnTheFloor()));
        if (from is not null) TurnToward(from, to);
    }

    private void KindledFlame()
    {
        Bar(257.17f, ActionId.CharmingBaubles);
        Baubles(come: 257.25f, [(state.Kindled.Fires, 258.26f, 259.94f)]);
        clock.Add(261.22f, () =>
        {
            foreach (var role in state.Flames) world.Party.Living(role)?.AttachLockonVfx(LockonId.FlamesStack);
        });
        clock.Add(261.31f, () =>
        {
            StandStill();
            Pari?.Cast(ActionId.KindledFlameAgain);
        });
        clock.Add(266.39f, () => GoOffOn(AmtPariActions.FlamesStackAgain, state.Flames));
    }
}
