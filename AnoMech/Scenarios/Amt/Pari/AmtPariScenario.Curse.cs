using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Scenarios.Amt.Pari;

public sealed partial class AmtPariScenario
{
    private const float CursesLast = 32f, ImmolationLasts = 36f;
    private const float UtterImmolationComesAfter = 0.07f;

    // UNVERIFIED: a flight's length, and that the carpets set off as they lift.
    private const float AFlightTakes = 2.0f;
    private static readonly float[] TakeOffs = [143.99f, 146.60f, 149.22f];

    private static readonly Placement CurseClone = AmtPariPlaces.FacingTheMiddle(new Vector2(Geometry.ClonesStandOut, -Geometry.ClonesStandOut));

    private void ParisCurse()
    {
        var shuffle = state.Shuffle;
        clock.Add(126.59f, () =>
        {
            foreach (var (role, curse) in state.Curses)
            {
                if (world.Party.Living(role) is not { } member) continue;
                if (curse is AmtCurse.FirstSolitude or AmtCurse.SecondSolitude) member.AddStatus(StatusId.CurseOfSolitude, CursesLast);
                if (curse == AmtCurse.Stack) member.AddStatus(StatusId.CurseOfCompanionship, CursesLast);
                if (state.Burns(role)) member.AddStatus(StatusId.CurseOfImmolation, ImmolationLasts);
            }
        });

        SimEnemy? clone = null, ice = null;
        List<SimEnemy?> carpets = [];
        clock.Add(130.7f, () => clone = SpawnClone(CurseClone));
        clock.Add(131.18f, () =>
        {
            StandStill();
            Pari?.Cast(ActionId.CharmingBaublesOfIce);
        });
        clock.Add(131.26f, () => clone?.Cast(AmtPariActions.ClonesLongFableflight[shuffle.CloneArm]));
        Rug(132.25f, CurseClone.Position.Flat(), -CurseClone.Position.Flat());
        clock.Add(134.2f, () => ice = SpawnIce(AmtShuffle.MiddleStarts));
        clock.Add(135.25f, () => ice?.AddStatus(StatusId.Shows, statusParam: StatusParam.Lit));
        Bar(136.26f, ActionId.ThievesWeave);
        clock.Add(139.3f, () => carpets.AddRange(new[] { AmtShuffle.WestStarts, AmtShuffle.MiddleStarts, AmtShuffle.EastStarts }
            .Select(at => SpawnProp(BNpcBaseId.FlyingCarpet, BNpcNameId.FlyingCarpet, new Placement(at.OnTheFloor(), AmtPariPlaces.South)))));
        clock.Add(139.89f, () => carpets.ForEach(carpet => carpet?.Cast(ActionId.CarpetsCover, animationLock: 0.1f)));
        clock.Add(140.88f, () =>
        {
            ice?.RemoveStatus(StatusId.Shows);
            ice?.FadeOut();
        });
        for (var flight = 0; flight < TakeOffs.Length; flight++)
        {
            var spots = new[] { shuffle.West[flight], shuffle.Middle[flight], shuffle.East[flight] };
            clock.Add(TakeOffs[flight], () =>
            {
                foreach (var (carpet, spot) in carpets.Zip(spots)) Fly(carpet, spot);
            });
        }

        Bar(148.42f, ActionId.CharmingBaubles);
        Baubles(come: 148.5f, [(shuffle.Fires, 149.50f, 151.17f)]);
        clock.Add(151.78f, () => carpets.ForEach(carpet => carpet?.Cast(ActionId.Unravel)));
        clock.Add(154.77f, () => ice = SpawnIce(shuffle.Ice));
        clock.Add(155.3f, () => carpets.ForEach(carpet => carpet?.FadeOut()));

        GlowsWhileCutting(155.93f, 158.20f, () => [(clone, shuffle.CloneArm)]);
        var across = -CurseClone.Position;
        clock.Add(156.06f, () =>
        {
            ice?.AddStatus(StatusId.Shows, statusParam: StatusParam.Lit);
            clone?.CastFromHelper(AmtPariActions.CarpetRidesHalf[shuffle.CloneArm], across, at: CurseClone);
        });
        clock.Add(156.25f, () => ice?.Cast(AmtPariActions.ChillingGleam));
        Rides(157.57f, () => clone, shuffle.CloneArm, () => across.Flat());
        clock.Add(158.66f, () =>
        {
            GoOffOn(AmtPariActions.HighFirePowder, state.Curses.Where(held => held.Value == AmtCurse.Stack).Select(held => held.Key));
            GoOffOn(AmtPariActions.FirePowder, state.Curses.Where(held => held.Value is AmtCurse.FirstSolitude or AmtCurse.SecondSolitude).Select(held => held.Key).Order());
        });
        clock.Add(158.77f, () =>
        {
            ice?.RemoveStatus(StatusId.Shows);
            ice?.FadeOut();
        });
        clock.Add(159.6f, () => clone?.FadeOut());

        SimEnemy? SpawnIce(Vector2 at) => SpawnProp(BNpcBaseId.IcyBauble, BNpcNameId.IcyBauble, new Placement(at.OnTheFloor(), 0f));
    }

    private static void Fly(SimEnemy? carpet, Vector2 to)
    {
        if (carpet is null) return;
        TurnToward(carpet, to);
        carpet.Cast(ActionId.CarpetTakesOff, to.OnTheFloor(), animationLock: 0f);
        carpet.MoveTo(to.OnTheFloor(), Vector2.Distance(carpet.Position.Flat(), to) / AFlightTakes);
    }

    private void BurnsOut(SimCharacter holder) => world.Events.Add(UtterImmolationComesAfter, () =>
    {
        if (holder.IsAlive()) state.Pari?.CastFromHelper(AmtPariActions.UtterImmolation, holder);
    });
}
