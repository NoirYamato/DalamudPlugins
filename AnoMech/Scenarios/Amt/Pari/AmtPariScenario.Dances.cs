using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Scenarios.Amt.Pari;

public sealed partial class AmtPariScenario
{
    // -- Fireflight --

    private void Fireflight()
    {
        var ride = AmtPariPlaces.Ride(state.FireflightSide);
        var strip = state.FireflightShare == AmtShare.Spread ? AmtPariActions.FireflightSpread : AmtPariActions.FireflightStack;
        clock.Add(24.02f, () =>
        {
            Pari?.TurnTo(AmtPariPlaces.South);
            Pari?.Cast(strip[state.FireflightArm]);
        });
        Rug(24.96f, ride[0], ride[1]);
        Rug(28.02f, ride[1], ride[2]);
        Rug(31.07f, ride[2], ride[3]);
        SheGlows(34.59f, 40.98f, state.FireflightArm);
        RidesOn(0, bar: 34.72f, setsOff: 36.12f, turns: 36.12f);
        RidesOn(1, bar: 36.77f, setsOff: 38.17f, turns: 38.3f);
        RidesOn(2, bar: 38.83f, setsOff: 40.22f, turns: 40.6f);
        clock.Add(42.54f, () =>
        {
            Pari?.TurnTo((-ride[3]).Facing());
            Pari?.Cast(AmtPariActions.SunCirclet);
        });
        clock.Add(45.63f, () =>
        {
            if (state.FireflightShare == AmtShare.Spread) GoOffOn(AmtPariActions.FireflightsCircle, world.Party.Seats.Roles);
            else GoOffOn(AmtPariActions.FireflightsStack, [StillUp(RegenHealer)]);
        });

        void RidesOn(int leg, float bar, float setsOff, float turns)
        {
            var (from, to) = (ride[leg], ride[leg + 1]);
            var way = (to - from).Facing();
            clock.Add(bar, () => Pari?.CastFromHelper(AmtPariActions.CarpetRidesHalf[state.FireflightArm], to.OnTheFloor(), at: new Placement(from.OnTheFloor(), way)));
            Rides(setsOff, () => Pari, state.FireflightArm, () => to);
            Turns(turns, way);
        }
    }

    // With the one an attack was meant for down, it goes at the next.
    private PartyRole StillUp(PartyRole role) => world.Party.Living(role) is not null ? role : world.Party.Seats.Roles.FirstOrDefault(other => world.Party.Living(other) is not null, role);

    // -- The Wheel --

    private static readonly IReadOnlyDictionary<(AmtArm, AmtHalf), uint> Hers = new Dictionary<(AmtArm, AmtHalf), uint>
    {
        [(AmtArm.Left, AmtHalf.Front)] = LockonId.HerFrontLeftArm,
        [(AmtArm.Left, AmtHalf.Rear)] = LockonId.HerRearLeftArm,
        [(AmtArm.Right, AmtHalf.Front)] = LockonId.HerFrontRightArm,
        [(AmtArm.Right, AmtHalf.Rear)] = LockonId.HerRearRightArm,
    };

    private static readonly IReadOnlyDictionary<(AmtArm, AmtHalf), uint> Theirs = new Dictionary<(AmtArm, AmtHalf), uint>
    {
        [(AmtArm.Left, AmtHalf.Front)] = LockonId.ItsFrontLeftArm,
        [(AmtArm.Left, AmtHalf.Rear)] = LockonId.ItsRearLeftArm,
        [(AmtArm.Right, AmtHalf.Front)] = LockonId.ItsFrontRightArm,
        [(AmtArm.Right, AmtHalf.Rear)] = LockonId.ItsRearRightArm,
    };

    private void Wheel()
    {
        var clones = new List<(SimEnemy? Clone, AmtClone Of)>();
        clock.Add(52.9f, () => clones.AddRange(state.Wheel.Select(one => (SpawnClone(new Placement(one.Stands.OnTheFloor(), one.Faces)), one))));
        clock.Add(53.45f, () => clones.ForEach(one => one.Clone?.Cast(AmtPariActions.WheelOfFableflight[state.WheelArm])));
        clock.Add(54.42f, () => clones.ForEach(one => one.Clone?.AttachLockonVfx(Theirs[(state.WheelArm, one.Of.Cuts)])));
        GlowsWhileCutting(65.0f, 67.0f, () => clones.Select(one => (one.Clone, state.WheelArm)));
        clock.Add(66.60f, () => clones.ForEach(one => one.Clone?.Cast(AmtPariActions.HalfCuts[(state.WheelArm, one.Of.Cuts)])));
        clock.Add(68.0f, () => clones.ForEach(one => one.Clone?.FadeOut()));
    }

    private void Kindling(float at)
    {
        clock.Add(at, () =>
        {
            StandStill();
            Pari?.Cast(state.WheelShare == AmtShare.Spread ? ActionId.ScatteredKindling : ActionId.KindledFlame);
        });
        clock.Add(66.43f, () =>
        {
            if (state.WheelShare == AmtShare.Spread) GoOffOn(AmtPariActions.KindlingsCircle, world.Party.Seats.Roles);
            else GoOffOn(AmtPariActions.FlamesStack, state.WheelStacks);
        });
    }

    // -- Her four cuts, at Four Long Nights and Charmed Flight --

    private static readonly float[] NightsShow = [85.43f, 89.45f, 93.46f, 97.47f], NightsCut = [102.58f, 105.66f, 108.73f, 111.81f];
    private static readonly float[] CharmedShow = [276.20f, 280.20f, 284.20f, 288.30f], CharmedCut = [293.87f, 296.93f, 300.02f, 303.09f];
    private const float BaitShowsFor = 3f;
    private const float SheTurnsAfterACut = 0.49f;
    private const float BaitsComeAfterACut = 0.04f;

    private void HerCuts(AmtArm arm, IReadOnlyList<AmtHalf> halves, float[] show, float[] cuts)
    {
        for (var i = 0; i < halves.Count; i++)
        {
            var half = halves[i];
            clock.Add(show[i], () => Pari?.AttachLockonVfx(Hers[(arm, half)]));
            clock.Add(cuts[i], () => Pari?.Cast(AmtPariActions.HalfCuts[(arm, half)]));
            Turns(cuts[i] + SheTurnsAfterACut, AmtPariPlaces.FacesAtCut(i + 1));
        }
    }

    private void FourLongNights()
    {
        clock.Add(83.50f, () =>
        {
            Pari?.TurnTo(AmtPariPlaces.North);
            Pari?.Cast(AmtPariActions.FourLongNights[state.NightsArm]);
        });
        SheGlows(101.06f, 112.25f, state.NightsArm);
        for (var i = 0; i < state.Baits.Count; i++)
        {
            var (bait, well) = (state.Baits[i], state.FireWells[i]);
            clock.Add(NightsShow[i], () => Pari?.AddStatus(StatusId.Bait, BaitShowsFor, bait == AmtBait.Near ? StatusParam.BaitNear : StatusParam.BaitFar));
            clock.Add(NightsCut[i] + BaitsComeAfterACut, () => FellFireworkAndFireWell(bait, well));
        }
        HerCuts(state.NightsArm, state.Nights, NightsShow, NightsCut);
    }

    private void FellFireworkAndFireWell(AmtBait bait, int well)
    {
        if (Pari is not { } she) return;
        var nearestFirst = Living.OrderBy(member => member.Position.FlatDistance(she.Position)).ToList();
        if (nearestFirst.Count == 0) return;
        var baiter = bait == AmtBait.Near ? nearestFirst[0] : nearestFirst[^1];
        var others = Living.Where(member => member != baiter).ToList();
        // The well first: whoever stands in both dies of the second.
        if (others.Count > 0) she.CastFromHelper(AmtPariActions.FireWell, others[well % others.Count]);
        she.CastFromHelper(AmtPariActions.FellFirework, baiter);
    }

    private void CharmedFlight()
    {
        clock.Add(274.28f, () =>
        {
            Pari?.TurnTo(AmtPariPlaces.North);
            Pari?.Cast(AmtPariActions.CharmedFlight[state.CharmedArm]);
        });
        Baubles(come: 275.5f, state.Baubles.Zip(CharmedLit, CharmedBars).Select(set => (set.First, set.Second, set.Third)).ToList());
        SheGlows(292.35f, 303.54f, state.CharmedArm);
        HerCuts(state.CharmedArm, state.CharmedNights, CharmedShow, CharmedCut);
    }

    private static readonly float[] CharmedLit = [276.26f, 280.27f, 284.27f, 288.30f], CharmedBars = [286.91f, 289.94f, 292.96f, 295.94f];
}
