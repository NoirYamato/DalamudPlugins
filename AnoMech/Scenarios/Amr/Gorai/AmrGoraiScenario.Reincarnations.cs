using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amr.Gorai.AmrGoraiConstants;

namespace AnoMech.Scenarios.Amr.Gorai;

// Rousing and Malformed Reincarnation: the coloured hands, the towers they are owed to, the cones between and the lines after.
public sealed partial class AmrGoraiScenario
{
    private static readonly float[] FirstHandsLast = [20f, 26f, 32f, 38f];
    internal static readonly float[] FirstBursts = [126.50f, 132.53f, 138.55f, 144.57f];
    private static readonly float[] Purgations = [126.36f, 132.45f, 138.49f, 144.52f];
    // UNVERIFIED: that a tower shows exactly this long.
    internal const float TowersShowFor = 10f;

    private void FirstReincarnation()
    {
        TetherEveryone(103.03f);
        Bar(103.12f, ActionId.RousingReincarnation);
        clock.Add(108.68f, () => CastAtEveryone(AmrGoraiActions.TheHandsTakeHold));
        clock.Add(108.81f, () =>
        {
            foreach (var (role, hands) in state.FirstHands)
                foreach (var hand in AmrGoraiState.Hands(hands))
                    world.Party.Living(role)?.AddStatus(StatusOf(hand), FirstHandsLast[hand.Wave]);
        });
        Bar(110.46f, ActionId.MalformedPrayer);
        clock.Add(117.72f, () =>
        {
            foreach (var holder in state.FirstTethers.Select(world.Party.Living).OfType<SimCharacter>().Concat(TheLiving).Distinct().Take(2).ToList())
                SendPurgationAt(holder);
        });
        Bar(117.81f, ActionId.PointedPurgation);
        foreach (var again in new[] { 131.88f, 137.91f, 143.94f }) clock.Add(again, () => gorai?.Cast(ActionId.PointedPurgationAgain));
        for (var wave = 0; wave < FirstBursts.Length; wave++)
        {
            var towers = state.FirstTowers.Where(tower => tower.Takes.Wave == wave).ToList();
            clock.Add(FirstBursts[wave] - TowersShowFor, () => Show(towers, MapEffect.Appears));
            clock.Add(Purgations[wave], PointedPurgation);
            clock.Add(FirstBursts[wave], () =>
            {
                Show(towers, MapEffect.Goes);
                Burst(towers);
            });
        }
        clock.Add(Purgations[^1] + 0.1f, () => state.Purgations.ForEach(tether => tether.Despawn()));
    }

    private const float ReincarnationTethersLast = 5f;

    private void TetherEveryone(float at) => clock.Add(at, () =>
    {
        foreach (var member in TheLiving) world.Tether(member, gorai, TetherId.Reincarnation, ReincarnationTethersLast);
    });

    private void CastAtEveryone(EnemyAction action)
    {
        foreach (var member in TheLiving) gorai?.CastFromHelper(action, member);
    }

    private static ushort StatusOf(AmrHand hand) =>
        (ushort)((hand.Colour == AmrColour.Orange ? StatusId.FirstOrangeHand : StatusId.FirstBlueHand) + hand.Wave);

    private void PointedPurgation()
    {
        foreach (var holder in state.Purgations.Select(HolderOf).OfType<SimCharacter>().ToList()) gorai?.CastFromHelper(AmrGoraiActions.PurgationCone, holder);
    }

    internal static SimCharacter? HolderOf(SimTether tether) => (tether.A is ISimPartyMember ? tether.A : tether.B) is { } holder && holder.IsAlive() ? holder : null;

    private void SendPurgationAt(SimCharacter holder) => state.Purgations.Add(world.Tether(End.Passable(holder), gorai, TetherId.Purgation));

    // With its holder down a tether goes on to a living player who holds none, and with none left it is gone. UNVERIFIED: which of two.
    private void PassADeadHoldersTether(TetherEnded ended)
    {
        if (ended.Reason != TetherEndReason.EndDied || !state.Purgations.Remove(ended.Tether)) return;
        if (TheLiving.FirstOrDefault(member => state.Purgations.All(tether => HolderOf(tether) != member)) is { } next) SendPurgationAt(next);
    }

    // -- Towers --

    private void Show(IReadOnlyList<AmrTower> towers, uint beat)
    {
        foreach (var tower in towers)
        {
            var place = tower.Takes.Colour == AmrColour.Orange ? Corner(tower.Spot) : 4 + Side(tower.Spot);
            world.Map.AddEffect(beat, (byte)(MapEffect.FirstTowerIcon + place));
            world.Map.AddEffect(beat, (byte)(MapEffect.FirstTowerCircle + place));
        }
    }

    private void ShowSetTowers(int wave, uint beat)
    {
        var (orange, blue) = wave == 0 ? (MapEffect.InnerOrange, MapEffect.InnerBlue) : (MapEffect.CornerOrange, MapEffect.CornerBlue);
        foreach (var tower in SetTowers(wave))
            world.Map.AddEffect(beat, (byte)((tower.Takes.Colour == AmrColour.Orange ? orange : blue) + Corner(tower.Spot)));
    }

    // In the arena's own order: north-west, north-east, south-west, south-east.
    private static int Corner(Vector2 spot) => (spot.X > 0f ? 1 : 0) + (spot.Y > 0f ? 2 : 0);

    // North, west, east, south.
    private static int Side(Vector2 spot) => MathF.Abs(spot.Y) > MathF.Abs(spot.X) ? spot.Y < 0f ? 0 : 3 : spot.X < 0f ? 1 : 2;

    private void Burst(IEnumerable<AmrTower> towers)
    {
        foreach (var tower in towers)
            gorai?.CastFromHelper((tower.Takes.Colour == AmrColour.Orange ? AmrGoraiActions.OrangeBursts : AmrGoraiActions.BlueBursts)[tower.Takes.Wave],
                at: new Placement(tower.Spot.OnTheFloor(), 0f));
    }

    private const float DramaticBurstComesAfter = 0.62f;

    // Only a hand of the tower's own colour and wave takes it.
    private void PunishAnEmptyTower(ActionResolved resolved)
    {
        Punish(AmrGoraiActions.OrangeBursts, StatusId.FirstOrangeHand, AmrGoraiActions.OrangeDramaticBurst);
        Punish(AmrGoraiActions.BlueBursts, StatusId.FirstBlueHand, AmrGoraiActions.BlueDramaticBurst);

        void Punish(IReadOnlyList<EnemyAction> bursts, ushort firstHand, EnemyAction punishment)
        {
            var wave = Enumerable.Range(0, bursts.Count).FirstOrDefault(which => ReferenceEquals(bursts[which], resolved.Action), -1);
            if (wave < 0 || resolved.Hits.Any(hit => hit.HasStatus((ushort)(firstHand + wave)))) return;
            world.Events.Add(DramaticBurstComesAfter, () => gorai?.CastFromHelper(punishment, at: resolved.Origin));
        }
    }

    // -- Malformed Reincarnation --

    private static readonly float[] LastHandsLast = [23f, 25f, 27f];
    private const float PrayersLast = 16f;
    private static readonly float[] LastBursts = [267.72f, 270.22f, 272.14f];

    private IReadOnlyList<AmrTower> SetTowers(int wave) => state.LastTowers.Where(tower => tower.Takes.Wave == wave).ToList();

    private void LastReincarnation()
    {
        TetherEveryone(241.25f);
        Bar(241.34f, ActionId.MalformedReincarnation);
        clock.Add(246.89f, () => CastAtEveryone(AmrGoraiActions.TheLastHandsTakeHold));
        clock.Add(247.03f, () =>
        {
            foreach (var (role, hands) in state.LastHands)
            {
                if (world.Party.Living(role) is not { } member) continue;
                var colours = AmrGoraiState.Hands(hands);
                for (var wave = 0; wave < colours.Count; wave++) member.AddStatus(StatusOf(new AmrHand(colours[wave], wave)), LastHandsLast[wave]);
                member.AddStatus(AmrGoraiState.Prayer(hands) == AmrColour.Orange ? StatusId.OrangePrayer : StatusId.BluePrayer, PrayersLast);
            }
        });
        Bar(248.68f, ActionId.MalformedPrayer);
        // UNVERIFIED: when each four show.
        clock.Add(254.7f, () => ShowSetTowers(0, MapEffect.Appears));
        clock.Add(255.0f, () => ShowSetTowers(1, MapEffect.Appears));
        Bar(262.85f, ActionId.FlickeringFlame);
        var dropped = new List<SimEventObject?>();
        clock.Add(263.00f, () => dropped.AddRange(DropTowers()));
        for (var wave = 0; wave < 2; wave++)
        {
            var set = wave;
            clock.Add(LastBursts[set], () =>
            {
                ShowSetTowers(set, MapEffect.Goes);
                Burst(SetTowers(set));
            });
        }
        clock.Add(269.44f, () => Flicker(state.Flicker.FirstLines));
        clock.Add(271.47f, () => Flicker(state.Flicker.SecondLines));
        clock.Add(LastBursts[2], () =>
        {
            Burst(state.DroppedTowers);
            dropped.ForEach(prop => prop?.FadeAway());
        });
    }

    private void Flicker(IEnumerable<Placement> lines)
    {
        foreach (var line in lines) gorai?.CastFromHelper(AmrGoraiActions.FlickeringLine, at: line);
    }

    // Each prayer leaves a tower where its holder stands, and two that overlap wipe the party.
    private List<SimEventObject?> DropTowers()
    {
        foreach (var (role, hands) in state.LastHands)
            if (world.Party.Living(role) is { } member) state.DroppedTowers.Add(new(member.Position.Flat(), new(AmrGoraiState.Prayer(hands), 2)));
        for (var one = 0; one < state.DroppedTowers.Count; one++)
            for (var other = one + 1; other < state.DroppedTowers.Count; other++)
                if (Vector2.Distance(state.DroppedTowers[one].Spot, state.DroppedTowers[other].Spot) < Geometry.DroppedTowersOverlapWithin)
                    gorai?.CastFromHelper(AmrGoraiActions.OrangeDramaticBurst, at: new Placement(state.DroppedTowers[one].Spot.OnTheFloor(), 0f));
        return state.DroppedTowers.Select(tower =>
            SpawnProp(tower.Takes.Colour == AmrColour.Orange ? EObjId.DroppedOrangeTower : EObjId.DroppedBlueTower, new Placement(tower.Spot.OnTheFloor(), 0f))).ToList();
    }
}
