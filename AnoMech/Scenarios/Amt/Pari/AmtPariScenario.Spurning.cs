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
    private static readonly float[] SparksFall = [184.67f, 187.75f, 190.82f, 193.88f], StainsSpread = [187.12f, 190.20f, 193.28f, 196.35f];
    private static readonly float[] PillarsAreDrawn = [192.61f, 197.63f, 202.63f, 207.64f];
    private const float APillarRisesAfter = 0.6f, ThePillarsAreGone = 223.9f;
    private const float LettersLast = 38.03f, ChainsLast = 14f, UnbrokenChainsBurst = 218.43f;
    private const float BurnsOffAPillarFor = 30f;

    private void SpurningFlames()
    {
        clock.Add(173.17f, () => Pari?.AddStatus(StatusId.Fury, statusParam: StatusParam.Fury));
        clock.Add(173.35f, () =>
        {
            foreach (var (one, other, letter) in state.Chains)
            foreach (var role in new[] { one, other })
                world.Party.Living(role)?.AddStatus(letter == AmtLetter.Alpha ? StatusId.ChainsOfPassionAlpha : StatusId.ChainsOfPassionBeta, LettersLast);
        });
        Bar(177.59f, ActionId.ImpassionedSparks);
        for (var wave = 0; wave < state.StainsAt.Count; wave++)
        {
            var spots = state.StainsAt[wave].Select(at => new Placement(at.OnTheFloor(), 0f)).ToList();
            clock.Add(SparksFall[wave], () => spots.ForEach(at => Pari?.CastFromHelper(ActionId.ASparkFalls, at: at)));
            clock.Add(StainsSpread[wave], () => spots.ForEach(at => Pari?.CastFromHelper(AmtPariActions.Stain, at: at)));
        }
        Bar(185.68f, ActionId.SheThrowsSparks);
        Bar(188.75f, ActionId.SheThrowsSparks);
        Bar(191.81f, ActionId.SheThrowsSparks);

        state.PillarsBurn.Clear();
        var pillars = new List<SimEventObject?>();
        for (var pair = 0; pair < PillarsAreDrawn.Length; pair++)
        {
            var under = state.Pillars.Skip(pair * 2).Take(2).ToList();
            clock.Add(PillarsAreDrawn[pair], () => under.ForEach(role => PillarUnder(role, pillars)));
        }
        clock.Add(ThePillarsAreGone, () =>
        {
            pillars.ForEach(pillar => pillar?.FadeAway());
            state.PillarsBurn.Clear();
            Pari?.RemoveStatus(StatusId.Fury);
        });

        clock.Add(208.37f, () => Mark(LockonId.LettersLightUp));
        clock.Add(210.51f, () => Mark(LockonId.ChainsToCome));
        clock.Add(211.38f, () => state.Chains.ToList().ForEach(pair => Chain(pair.One, pair.Other)));
        clock.Add(215.63f, () => GoOffOn(AmtPariActions.HotFoot, world.Party.Seats.Roles));
    }

    private void Mark(uint sign)
    {
        foreach (var member in Living) member.AttachLockonVfx(sign);
    }

    private void PillarUnder(PartyRole role, List<SimEventObject?> pillars)
    {
        if (world.Party.Living(role) is not { } member) return;
        var at = member.Position.Flat();
        Pari?.CastFromHelper(AmtPariActions.BurningPillar, at: new Placement(at.OnTheFloor(), 0f));
        world.Events.Add(AmtPariActions.BurningPillar.ReleasesAfter() + APillarRisesAfter, () =>
        {
            pillars.Add(world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = EObjId.BurningPillar, Placement = new Placement(at.OnTheFloor(), 0f) }));
            state.PillarsBurn.Add(at);
        });
    }

    private void OnThePillars()
    {
        foreach (var member in world.Party.ActiveMembers().ToList())
        {
            var inside = member.IsAlive() && state.PillarsBurn.Any(pillar => Vector2.Distance(pillar, member.Position.Flat()) < Geometry.PillarReaches);
            if (inside == member.HasStatus(StatusId.BurnsOnThePillar)) continue;
            member.RemoveStatus(inside ? StatusId.Burns : StatusId.BurnsOnThePillar);
            if (inside)
            {
                member.AddStatus(StatusId.BurnsOnThePillar);
                mistakes.Tell([member], "walked into a burning pillar's fire, 10y round it");
            }
            else if (member.IsAlive()) member.AddStatus(StatusId.Burns, BurnsOffAPillarFor);
        }
    }

    // The two break it by running that much further apart than they stood as it came.
    private void Chain(PartyRole one, PartyRole other)
    {
        if (world.Party.Living(one) is not { } first || world.Party.Living(other) is not { } second) return;
        var breaksPast = first.Position.FlatDistance(second.Position) + Geometry.ChainsStretch;
        var chain = world.Tether(first, second, TetherId.Chains, ChainsLast, StatusId.BurningChains).BreaksWhen(tether => tether.StretchGt(breaksPast));
        clock.Add(UnbrokenChainsBurst, () =>
        {
            if (!chain.IsActive) return;
            chain.Despawn();
            GoOffOn(AmtPariActions.BurningChains, [one, other]);
        });
    }
}
