using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// How it plays an order as it resolves: as the order asks (moving under Motion, standing under Stillness), standing still,
// stepping out and back, hard-casting a spell through it while standing, or stepping only as the bar ends on screen.
internal enum TeaP4OrderPlay { AsItAsks, StandsStill, Steps, HardCasts, StepsAsTheBarEnds }

// Its spot in a stack: the one the strat gives it, its own seat's before any trade, where the other group stacks, and
// whether it carries a marker.
internal sealed record TeaP4StackSpot(Vector2 Spot, Vector2 OwnSeatsSpot, Vector2 OtherStack, bool Marked);

internal sealed partial record TeaP4HumanStance
{
    // Where it stands for the march, in place of its Final Word's spot; it steps out and back from there too.
    public Vector2? AtTheFinalWord { get; init; }

    public TeaP4OrderPlay UnderMotion { get; init; }
    public TeaP4OrderPlay UnderStillness { get; init; }

    // It auto-attacks from the first frame to the last.
    public bool AutoAttacks { get; init; }

    // Where it stands in place of its spread spot, from that spot.
    public Func<Vector2, Vector2>? Spreads { get; init; }

    // Where it stands in place of its stack spot.
    public Func<TeaP4StackSpot, Vector2>? Stacks { get; init; }

    // A marked seat the plan trades takes the spot it trades onto.
    public bool TakesItsTrade { get; init; } = true;
}

// The Final Word part. It sees its own Final Word status (16.9) and goes to its spot 0.3 s later, a light beacon
// sprinting to the north wall (0, -17.9), the dark beacon to (0, 12.9) inside C and every follower to the knot (0, 9.6).
// Each order's bar (19.29 and 30.46) tells it when the order resolves, 4 s on. Under Motion it holds its key from 0.8 s
// before the resolve, a reaction time later, to 0.3 s after it, and steps as it does: under the first order 4.2 y west
// (MT, H2, M1, R2) or east (the others) and back, under the second a follower 4.2 y south and a beacon to the wait
// (0, -7.0). Under Stillness it stands from 1.0 s before the resolve. The march's lock and push carry it. The second
// order's bar + 4.3 s it goes to the wait. Each Optical Sight's bar (41.6, 47.77) sends it, 0.3 s and 0.2 s later, to its
// spread spot, or for a stack, by the markers over the two marked, to its group's stack spot, the plan's trade included.
// 0.2 s after the second Reprobation it goes to the uptime layout.
internal sealed partial class TeaP4PerfectAlexanderHuman
{
    private const float TheFinalWordsBeat = 0.3f;
    private const float AnOrdersStepBeforeItResolves = 0.8f;
    private const float HoldsItsKeyAfterItResolves = 0.3f;
    private const float StandsStillBeforeItResolves = 1.0f;
    private const float StandsStillAfterItResolves = 0.2f;
    private const float StepsAsTheBarEndsOnScreen = 0.3f;
    private const float TheWaitsBeatAfterTheSecondBar = 4.3f;
    private const float AHardCastStartsBeforeItResolves = 1.5f;
    private const float AHardCastsBar = 2.5f;
    private const float TheFirstOpticalSightsBeat = 0.3f;
    private const float TheSecondOpticalSightsBeat = 0.2f;
    private const float TheUptimeLayoutsBeat = 0.2f;
    private const float AMarkerGoesWithItsBarWithin = 0.5f;

    private const string Order = "order", OpticalSight = "optical sight", Reprobation = "reprobation", FinalWordStatus = "final word";

    // What a player sees by the part's end, if nobody died.
    internal static readonly string[] EveryCue = [$"{FinalWordStatus} 1", $"{Order} 1", $"{Order} 2", $"{OpticalSight} 1", $"{OpticalSight} 2", $"{Reprobation} 2"];

    private TeaP4FinalWordKind? kind;
    private readonly List<(TeaP4Order Order, float ResolvesAt)> orders = [];
    private readonly List<(float At, PartyRole Seat)> stackMarkers = [];

    public TeaP4FinalWordKind? Kind => kind;

    private void SawItsOwnStatus(ScenarioProbe p, ushort status)
    {
        if (StatusKind(status) is not { } its || kind is not null) return;
        kind = its;
        Count(FinalWordStatus, p);
        At("its Final Word spot", p.Time + TheFinalWordsBeat + late, (_, from) => WalkTo(from, its == TeaP4FinalWordKind.LightBeacon, FinalWordSpot()));
        if (stance.AutoAttacks) presses!.IsAutoAttacking = true;
    }

    private void SawAHeadMarker(ScenarioProbe p, PartyRole marked, uint lockon)
    {
        if (lockon == TeaP4Constants.P4LockonId.Stack) stackMarkers.Add((p.Time, marked));
    }

    private void SawAnAction(ScenarioProbe p, string rowKind, uint id, Dictionary<string, string> row)
    {
        switch (rowKind, id)
        {
            case ("cast", TeaP4Constants.P4ActionId.OrdainedMotion or TeaP4Constants.P4ActionId.OrdainedStillness):
                SawAnOrder(p, id == TeaP4Constants.P4ActionId.OrdainedMotion ? TeaP4Order.Motion : TeaP4Order.Stillness, p.Time, p.Time + BarOf(row));
                break;
            case ("cast", TeaP4Constants.P4ActionId.OpticalSightSpread or TeaP4Constants.P4ActionId.OpticalSightStack):
                SawAnOpticalSight(p, id == TeaP4Constants.P4ActionId.OpticalSightStack ? TeaP4OpticalSightKind.Stack : TeaP4OpticalSightKind.Spread);
                break;
            case ("ability", TeaP4Constants.P4ActionId.IndividualReprobation or TeaP4Constants.P4ActionId.CollectiveReprobation):
                if (Count(Reprobation, p) == 2) At("the uptime layout", p.Time + TheUptimeLayoutsBeat + late, (_, from) => WalkTo(from, false, Stage.UptimeLayout[seat]));
                break;
        }
    }

    private void SawAnOrder(ScenarioProbe p, TeaP4Order order, float barAt, float resolvesAt)
    {
        var nth = Count(Order, p);
        orders.Add((order, resolvesAt));
        var plays = PlaysUnder(order);
        if (plays is TeaP4OrderPlay.Steps || (plays is TeaP4OrderPlay.AsItAsks && order == TeaP4Order.Motion))
            At($"{order} {nth}'s step", resolvesAt - AnOrdersStepBeforeItResolves + late, (_, from) => StepsFor(nth, from));
        if (plays is TeaP4OrderPlay.StepsAsTheBarEnds)
            At($"{order} {nth}'s step as the bar ends", resolvesAt - StepsAsTheBarEndsOnScreen, (_, from) => StepsFor(nth, from));
        if (plays is TeaP4OrderPlay.HardCasts) At($"a hard cast through {order} {nth}", resolvesAt - AHardCastStartsBeforeItResolves, (_, _) => HardCasts());
        if (nth == 2)
            At("the wait", barAt + TheWaitsBeatAfterTheSecondBar + late, (_, from) => WalkTo(from, false, Stage.TheWait));
    }

    // Out 4.2 y and back under the first order; under the second, a follower 4.2 y south and a beacon to the wait.
    private void StepsFor(int nth, Vector2 from)
    {
        if (nth == 1)
        {
            var aside = new Vector2(Stage.NorthGroup.Contains(seat) ? -Stage.MotionsStep : Stage.MotionsStep, 0f);
            WalkTo(from, false, from + aside, from);
            return;
        }
        if (kind is TeaP4FinalWordKind.LightBeacon or TeaP4FinalWordKind.DarkBeacon) WalkTo(from, false, Stage.TheWait);
        else WalkTo(from, false, from + new Vector2(0f, Stage.MotionsStep));
    }

    private void HardCasts()
    {
        presses!.Press();
        var player = ((FakeBattleCharas)Natives.BattleCharas).Player;
        (player.IsCasting, player.CurrentCastTime, player.TotalCastTime) = (true, 0f, AHardCastsBar);
    }

    private void SawAnOpticalSight(ScenarioProbe p, TeaP4OpticalSightKind sight)
    {
        var nth = Count(OpticalSight, p);
        var barAt = p.Time;
        At($"{OpticalSight} {nth}'s spot", barAt + (nth == 1 ? TheFirstOpticalSightsBeat : TheSecondOpticalSightsBeat) + late,
            (_, from) => WalkTo(from, false, OpticalSightSpot(sight, barAt)));
    }

    private Vector2 OpticalSightSpot(TeaP4OpticalSightKind sight, float barAt)
    {
        var spread = Stage.SpreadSpots[seat];
        var marked = stackMarkers.Where(marker => marker.At >= barAt - AMarkerGoesWithItsBarWithin).Select(marker => marker.Seat).Distinct().ToList();
        if (sight == TeaP4OpticalSightKind.Spread || marked.Count != 2) return stance.Spreads?.Invoke(spread) ?? spread;
        var groups = TeaP4PerfectAlexanderPlan.StackGroups(marked[0], marked[1]);
        var spotOf = TakesTheSpotOf(groups.Trade);
        var ownGroup = groups.North.Contains(seat) ? groups.North : groups.SouthEast;
        var otherGroup = ownGroup == groups.North ? groups.SouthEast : groups.North;
        var otherStack = otherGroup.Select(other => Stage.StackSpots[spotOf(other)]).Aggregate(Vector2.Zero, (sum, spot) => sum + spot) / otherGroup.Count;
        var spot = Stage.StackSpots[stance.TakesItsTrade ? spotOf(seat) : seat];
        return stance.Stacks?.Invoke(new TeaP4StackSpot(spot, Stage.StackSpots[seat], otherStack, marked.Contains(seat))) ?? spot;
    }

    private static Func<PartyRole, PartyRole> TakesTheSpotOf((PartyRole Seat, PartyRole With)? trade)
        => role => trade is not { } traded ? role : role == traded.Seat ? traded.With : role == traded.With ? traded.Seat : role;

    private Vector2 FinalWordSpot() => stance.AtTheFinalWord ?? kind switch
    {
        TeaP4FinalWordKind.LightBeacon => Stage.LightBeaconsSpot,
        TeaP4FinalWordKind.DarkBeacon => Stage.DarkBeaconsSpot,
        _ => Stage.TheKnot,
    };

    private TeaP4OrderPlay PlaysUnder(TeaP4Order order) => order == TeaP4Order.Motion ? stance.UnderMotion : stance.UnderStillness;

    // Standing for an order: from 1.0 s before it resolves to just after, unless it steps through it.
    private bool StandsStillNow(ScenarioProbe p)
        => orders.Any(each => PlaysUnder(each.Order) is not (TeaP4OrderPlay.Steps or TeaP4OrderPlay.StepsAsTheBarEnds)
                              && !(each.Order == TeaP4Order.Motion && PlaysUnder(each.Order) == TeaP4OrderPlay.AsItAsks)
                              && p.Time >= each.ResolvesAt - StandsStillBeforeItResolves && p.Time <= each.ResolvesAt + StandsStillAfterItResolves);

    // Its key through an order it moves for, as a player holds it whether or not its step has ended.
    private bool HoldsItsKey(ScenarioProbe p)
        => orders.Any(each => PlaysUnder(each.Order) switch
        {
            TeaP4OrderPlay.Steps => Within(p, each.ResolvesAt - AnOrdersStepBeforeItResolves + late, each.ResolvesAt + HoldsItsKeyAfterItResolves),
            TeaP4OrderPlay.AsItAsks when each.Order == TeaP4Order.Motion
                => Within(p, each.ResolvesAt - AnOrdersStepBeforeItResolves + late, each.ResolvesAt + HoldsItsKeyAfterItResolves),
            TeaP4OrderPlay.StepsAsTheBarEnds => Within(p, each.ResolvesAt - StepsAsTheBarEndsOnScreen, each.ResolvesAt + HoldsItsKeyAfterItResolves),
            _ => false,
        });

    private static bool Within(ScenarioProbe p, float from, float until) => p.Time >= from && p.Time <= until;

    private static TeaP4FinalWordKind? StatusKind(ushort status) => status switch
    {
        TeaP4Constants.P4StatusId.ContactProhibition => TeaP4FinalWordKind.Light,
        TeaP4Constants.P4StatusId.ContactRegulation => TeaP4FinalWordKind.LightBeacon,
        TeaP4Constants.P4StatusId.EscapeProhibition => TeaP4FinalWordKind.Dark,
        TeaP4Constants.P4StatusId.EscapeDetection => TeaP4FinalWordKind.DarkBeacon,
        _ => null,
    };
}
