using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Ketuduke.AaiKetudukeConstants;

namespace AnoMech.Scenarios.Aai.Ketuduke;

// The bubbles that take hold of a player, and the rows of them that go off: Blowing Bubbles, the free one at Fluke Typhoon and Strewn
// Bubbles.
public sealed partial class AaiKetudukeScenario
{
    // -- Blowing Bubbles --

    // UNVERIFIED: when the blowers show and when they go.
    private const float BlowersShow = 84.9f, BlowersGo = 105f;

    private readonly List<(SimEnemy Bubble, Vector2 Way)> blown = [];
    private readonly HashSet<PartyRole> carriedOff = [];

    private void BlowingBubbles()
    {
        var rows = AaiBlownBubbles.Rows(state.Blowers);
        Bar(80.23f, ActionId.BlowingBubbles);
        var blowers = new List<SimEventObject?>();
        clock.Add(BlowersShow, () => blowers.AddRange(rows.Select(row => world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.BubbleBlower, Placement = Facing(row),
        }))));
        clock.Add(BlowersGo, () => blowers.ForEach(blower => blower?.FadeAway()));
        clock.Add(AaiBlownBubbles.SetOff, () =>
        {
            foreach (var row in rows)
            {
                if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.BlownBubble, NameId: BNpcNameId.BlownBubble, Level: Level,
                        EnemyList: EnemyListMode.Never, Placement: Facing(row))) is not { } bubble) continue;
                bubble.MoveTo(row.At(2f * Geometry.Wall).OnTheFloor(), AaiBlownBubbles.Speed);
                blown.Add((bubble, row.Way));
            }
        });
        clock.Add(AaiBlownBubbles.AreOver, () =>
        {
            foreach (var (bubble, _) in blown) bubble.FadeOut();
            blown.Clear();
        });
        Hydrobombs(bar: 89.38f, 92.68f, 94.69f, 96.70f);
        Hydrobombs(bar: 97.55f, 100.85f, 102.85f, 104.85f);
    }

    private static Placement Facing(AaiBubbleRow row) => new(row.From.OnTheFloor(), Heading(row.Way));

    private static float Heading(Vector2 way) => MathF.Atan2(way.X, way.Y);

    private void Hydrobombs(float bar, params float[] at)
    {
        Bar(bar, ActionId.Hydrobomb);
        foreach (var goesDown in at)
            clock.Add(goesDown, () =>
            {
                foreach (var member in TheLiving) ketuduke?.CastFromHelper(AaiKetudukeActions.HydrobombPuddle, at: Standing(member.Position.Flat()));
            });
    }

    // UNVERIFIED: that whoever one touches goes with it to the wall.
    private void BlownBubblesTake()
    {
        foreach (var (bubble, way) in blown.ToList())
            foreach (var role in world.Party.Seats.Roles)
            {
                if (carriedOff.Contains(role) || world.Party.Living(role) is not { } member) continue;
                if (member.Position.FlatDistance(bubble.Position) > Geometry.ABubbleTakesWithin) continue;
                carriedOff.Add(role);
                TakeHold(bubble, ActionId.BlownBubbleTakesHold, member);
                mistakes.Tell([member], "Blowing Bubbles; a bubble carried them off");
                world.Events.Add(LiftsAfter, () =>
                {
                    if (!member.IsAlive()) return;
                    Lift(bubble, ActionId.BlownBubbleLifts, member);
                    var left = Geometry.Wall + PastTheWall - Vector2.Dot(member.Position.Flat(), way);
                    var carriesFor = left / AaiBlownBubbles.Speed;
                    member.Push(Heading(way), left, carriesFor);
                    world.Events.Add(carriesFor, () =>
                    {
                        if (member.IsAlive()) LetGo(member);
                    });
                });
            }
    }

    private const float PastTheWall = 1f;

    // -- The free bubble --

    // UNVERIFIED: when it comes.
    private const float TheFreeBubbleComes = 223.84f;
    private const float ItTakesHoldFrom = 227.89f, ItTakesHoldUntil = 234.5f;

    private SimEnemy? freeBubble;

    private void TheFreeBubbleTakes()
    {
        if (rider is not null || freeBubble is not { } bubble || clock.Now is < ItTakesHoldFrom or > ItTakesHoldUntil) return;
        rider = TheLiving.Where(member => member.Position.FlatDistance(bubble.Position) <= Geometry.ABubbleTakesWithin)
            .MinBy(member => member.Position.FlatDistance(bubble.Position));
        if (rider is not { } taken) return;
        TakeHold(bubble, ActionId.FreeBubbleTakesHold, taken);
        taken.CarryTo(bubble.Position);
        world.Events.Add(LiftsAfter, () =>
        {
            if (taken.IsAlive()) Lift(bubble, ActionId.FreeBubbleLifts, taken);
            bubble.FadeOut();
        });
    }

    // -- What both do --

    private const float HoldsFor = 2.96f, LiftsAfter = 1.07f, TheLiftFreesAfter = 0.62f;

    private void TakeHold(SimEnemy bubble, uint actionId, SimCharacter member)
    {
        bubble.Cast(actionId, member);
        member.AddStatus(StatusId.HeldInTheBubble, HoldsFor);
        member.AddStatus(SimOnlyStatus.Held);
    }

    private void Lift(SimEnemy bubble, uint actionId, SimCharacter member)
    {
        bubble.Cast(actionId, member);
        PutInABubble(member);
        world.Events.Add(TheLiftFreesAfter, () => member.RemoveStatus(StatusId.HeldInTheBubble));
    }

    // -- Strewn Bubbles and Twintides --

    // Both rounds run on the first one's times, the last `later` than it.
    private void StrewnBubblesAndTwintides(AaiStrewnBubbles rows, AaiTides tides, float later)
    {
        Hydro(AaiHydro.Stacks, bar: 109.75f + later, marks: 114.50f + later, debuffs: 115.13f + later, goesOff: 134.19f + later);
        Bar(116.86f + later, ActionId.StrewnBubbles);
        Row(rows.First, goesOff: 131.06f + later);
        Row(rows.Second, goesOff: 134.10f + later);
        var (first, second) = tides == AaiTides.OutThenIn
            ? (AaiKetudukeActions.RecedingTwintides, AaiKetudukeActions.FarTide)
            : (AaiKetudukeActions.EncroachingTwintides, AaiKetudukeActions.NearTide);
        clock.Add(125.55f + later, () => ketuduke?.Cast(first));
        clock.Add(132.60f + later, () => ketuduke?.Cast(second));
    }

    // Each four before they go off, so that all eight lie there well before the first do.
    private const float ARowShowsBefore = 10.7f;

    private void Row(IReadOnlyList<Placement> rows, float goesOff)
    {
        var bubbles = new List<SimEventObject?>();
        clock.Add(goesOff - ARowShowsBefore, () => bubbles.AddRange(rows.Select(row => world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = EObjId.StrewnBubbles, Placement = row }))));
        clock.Add(goesOff, () =>
        {
            foreach (var row in rows) ketuduke?.CastFromHelper(AaiKetudukeActions.SphereShatter, at: row);
            bubbles.ForEach(bubble => bubble?.FadeAway());
        });
    }
}
