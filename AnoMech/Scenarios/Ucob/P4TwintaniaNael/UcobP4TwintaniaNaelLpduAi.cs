using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Scenarios.Ucob.P4TwintaniaNael.UcobP4TwintaniaNaelScenario;

namespace AnoMech.Scenarios.Ucob.P4TwintaniaNael;

public sealed class UcobP4TwintaniaNaelLpduAi : IScenarioAi<UcobP4TwintaniaNaelState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private static readonly Vector2 LinkA = Waymark(WaymarkSlot.A);
    private static readonly Vector2 LinkB = Waymark(WaymarkSlot.B);
    private static readonly Vector2 LinkC = Waymark(WaymarkSlot.C);
    private static readonly Vector2 One = Waymark(WaymarkSlot.One);
    private static readonly Vector2 Four = Waymark(WaymarkSlot.Four);
    private static readonly Vector2 Middle = Vector2.Zero;

    private const float TwintaniaTankOut = 4.2f;
    private const float TwintaniaTankBearing = 330f;
    private const float UnderTwintania = 1.0f;
    private const float NaelTankOut = 2.95f;
    private const float NaelTankBearing = 45f;
    private const float UnderNael = 0.3f;
    private const float DynamoIn = 3.6f;
    private const float TwintaniaTankAtTheDynamo = 280f;
    private const float ChariotOut = 10.5f;
    private const float NaelTankOutOfTheChariot = 96f;
    private const float Ring = 17f;
    private const float RingOut = 20.5f;
    private const float StepsInsideTheLink = 2.4f;
    private const float BesideTheThirdLink = 4.5f;
    private const float Rim = 19f;
    private const float LiquidHellFrom = 215f;
    private const float LiquidHellStep = 12.5f;
    private const float WalksOutBeforeTheDrops = 3.2f;
    private const float TwisterStep = 3.5f;
    private const float SeesTheMarkers = 0.69f;
    private const float ReadsTheQuote = 0.6f;
    private const float StepsAfterTheDrop = 0.05f;
    private const float AfterTheMove = 0.1f;
    private const float SprintsFrom = 12f;

    private static readonly IReadOnlyList<float> SwapsAt = [A + 63.4f, A + 120.0f];

    private static readonly IReadOnlyDictionary<UcobSpot, (float Quickmarch, float Dynamo, float Chariot)> Bearings =
        new Dictionary<UcobSpot, (float, float, float)>
        {
            [UcobSpot.L2] = (283f, 190f, 192f), [UcobSpot.L3] = (260f, 210f, 216f), [UcobSpot.L4] = (238f, 230f, 240f),
            [UcobSpot.R2] = (77f, 170f, 168f), [UcobSpot.R3] = (100f, 150f, 144f), [UcobSpot.R4] = (122f, 130f, 120f),
        };

    private UcobP4TwintaniaNaelState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;
    private PhaseClock clock = null!;

    public void Run(UcobP4TwintaniaNaelState s, SimWorld w)
    {
        state = s;
        world = w;
        ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        var moves = new PhaseMoves(ai, clock);

        world.Events.Add(0f, state.StartsWith == UcobP4TwintaniaNaelPart.Favour ? PlaceForTheFavour : PlaceForALaterStart);
        moves.Provoke(SwapsAt[0], PartyRole.OffTank, () => state.Twintania);
        moves.Provoke(SwapsAt[0], PartyRole.MainTank, () => state.Nael);
        moves.Provoke(SwapsAt[1], PartyRole.MainTank, () => state.Twintania);
        moves.Provoke(SwapsAt[1], PartyRole.OffTank, () => state.Nael);
    }

    public void Tick(UcobP4TwintaniaNaelState s, SimWorld w, float delta)
    {
        var now = clock.Now;
        if (now >= TwinFuryAt) return;
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive()) continue;
            var spot = Want(seat, now);
            Go(member, spot, Vector2.Distance(Flat(member.Position), spot) > SprintsFrom ? AiManager.SprintSpeed : AiManager.RunSpeed);
        }
    }

    private void PlaceForTheFavour()
    {
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            var at = seat switch
            {
                PartyRole.MainTank => Flat(TwintaniaComesIn) + TwintaniaTankOut * Dir(TwintaniaTankBearing),
                PartyRole.OffTank => Flat(NaelStands) + NaelTankOut * Dir(NaelTankBearing),
                _ => Middle + Dir(Bearings[UcobSeats.SpotOf(seat)].Quickmarch),
            };
            member.StopMoving();
            member.SetPosition(new Placement(Lift(at), 0f).Face(seat == PartyRole.OffTank ? NaelStands : TwintaniaComesIn));
        }
    }

    private void PlaceForALaterStart()
    {
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            member.StopMoving();
            member.SetPosition(new Placement(Lift(Want(seat, clock.Now)), 0f).Face(Lift(seat == NaelHolder ? Nael : Twintania)));
        }
    }

    private Vector2 Want(PartyRole seat, float now)
    {
        if (QuoteFormation(seat, now) is { } formation) return formation;
        if (seat.IsTank()) return TwisterUnderItsBoss(seat, now) ?? TankSpot(seat);
        if (seat == PartyRole.PhysRangedDps && LiquidHellBait(now) is { } rim) return rim;
        if (Generate(seat, now) is { } generate) return generate;
        if (TwisterAfterTheQuote(seat, now) is { } twister) return twister;
        return Middle;
    }

    private Vector2 Twintania => state.Twintania is { } twintania ? Flat(twintania.Position) : Flat(TwintaniaStands);

    private Vector2 Nael => state.Nael is { } nael ? Flat(nael.Position) : Flat(NaelStands);

    private PartyRole Holder(SimEnemy? boss, PartyRole before)
    {
        if (boss?.Target is not { } target) return before;
        return PerRole.All.Where(seat => world.Party.Get(seat) == target).Cast<PartyRole?>().FirstOrDefault() ?? before;
    }

    private PartyRole TwintaniaHolder => Holder(state.Twintania, PartyRole.MainTank);

    private PartyRole NaelHolder => Holder(state.Nael, PartyRole.OffTank);

    private Vector2 TwintaniaTankSpot => Twintania + TwintaniaTankOut * Dir(TwintaniaTankBearing);

    private Vector2 NaelTankSpot => Nael + NaelTankOut * Dir(NaelTankBearing);

    private Vector2 TankSpot(PartyRole seat)
    {
        if (seat == TwintaniaHolder) return TwintaniaTankSpot;
        if (seat == NaelHolder) return NaelTankSpot;
        return seat == PartyRole.MainTank ? TwintaniaTankSpot : NaelTankSpot;
    }

    private static float TwisterDrop(int set) => TwisterBarsAt[set] + TwistersDropAfter;

    private Vector2? TwisterUnderItsBoss(PartyRole seat, float now)
    {
        for (var set = 0; set < UcobP4TwintaniaNaelState.TwisterSets; set++)
        {
            var drop = TwisterDrop(set);
            if (now < drop + StepsAfterTheDrop || now > drop + UcobTwisters.LastsFor + AfterTheMove) continue;
            if (seat == TwintaniaHolder) return Twintania + UnderTwintania * Dir(TwintaniaTankBearing);
            if (seat == NaelHolder) return Nael + UnderNael * Dir(NaelTankBearing);
        }
        return null;
    }

    private static Vector2? LiquidHellBait(float now)
    {
        foreach (var first in LiquidHellsAt)
        {
            if (now < first - WalksOutBeforeTheDrops) continue;
            var landed = Enumerable.Range(0, LiquidHellDrops).Count(drop => now >= first + drop * LiquidHellApart + StepsAfterTheDrop);
            if (landed >= LiquidHellDrops) continue;
            return Rim * Dir(LiquidHellFrom - LiquidHellStep * landed);
        }
        return null;
    }

    private Vector2? Generate(PartyRole seat, float now)
    {
        for (var set = 0; set < UcobP4TwintaniaNaelState.Generates; set++)
        {
            if (now < GeneratesAt[set] + SeesTheMarkers || now >= QuotesAt[set] + ReadsTheQuote) continue;
            var stepped = now >= TwisterDrop(set == 0 ? 0 : 2) + StepsAfterTheDrop;
            switch (UcobP4TwintaniaNaelState.LinkFor(state.Hatches[set], seat))
            {
                case WaymarkSlot.C:
                    return stepped ? LinkC : LinkC + new Vector2(seat == PartyRole.PhysRangedDps ? -BesideTheThirdLink : BesideTheThirdLink, 0f);
                case WaymarkSlot.A:
                    return stepped ? TowardTheMiddle(LinkA, StepsInsideTheLink) : LinkA;
                case WaymarkSlot.B:
                    return stepped ? TowardTheMiddle(LinkB, StepsInsideTheLink) : LinkB;
            }
            return (stepped ? RingOut : Ring) * Dir(Bearings[UcobSeats.SpotOf(seat)].Quickmarch);
        }
        return null;
    }

    private Vector2? TwisterAfterTheQuote(PartyRole seat, float now)
    {
        for (var quote = 0; quote < UcobP4TwintaniaNaelState.QuoteCount; quote++)
        {
            var drop = TwisterDrop(quote == 0 ? 1 : 3);
            if (now < QuotesAt[quote] + QuoteMovesAfter[^1] || now > drop + UcobTwisters.LastsFor + AfterTheMove) continue;
            return now < drop + StepsAfterTheDrop ? Middle : Middle + TwisterStep * Dir(Bearings[UcobSeats.SpotOf(seat)].Quickmarch);
        }
        return null;
    }

    private Vector2? QuoteFormation(PartyRole seat, float now)
    {
        for (var quote = 0; quote < UcobP4TwintaniaNaelState.QuoteCount; quote++)
        {
            var said = QuotesAt[quote];
            if (now < said + ReadsTheQuote || now > said + QuoteMovesAfter[^1] + AfterTheMove) continue;
            var picked = state.Quotes[quote];
            var moves = UcobP4TwintaniaNaelState.Moves(picked);
            var next = Enumerable.Range(0, moves.Count).First(move => now <= said + QuoteMovesAfter[move] + AfterTheMove);
            return Formation(seat, moves, next, UcobP4TwintaniaNaelStateOverrides.OpensWithDynamo(picked));
        }
        return null;
    }

    private Vector2 Formation(PartyRole seat, IReadOnlyList<UcobQuoteMove> moves, int index, bool opensWithDynamo)
    {
        var before = index > 0 ? moves[index - 1] : (UcobQuoteMove?)null;
        var after = index < moves.Count - 1 ? moves[index + 1] : (UcobQuoteMove?)null;
        var spread = Bearings.TryGetValue(UcobSeats.SpotOf(seat), out var bearings);
        switch (moves[index])
        {
            case UcobQuoteMove.Dynamo:
                if (seat == TwintaniaHolder) return Nael + DynamoIn * Dir(TwintaniaTankAtTheDynamo);
                return spread ? Nael + DynamoIn * Dir(bearings.Dynamo) : NaelTankSpot;
            case UcobQuoteMove.Chariot when after == UcobQuoteMove.Beam:
                return One;
            case UcobQuoteMove.Chariot:
            case UcobQuoteMove.RavenDive:
                if (spread) return Nael + ChariotOut * Dir(bearings.Chariot);
                if (seat == TwintaniaHolder) return TwintaniaTankSpot;
                if (seat == NaelHolder)
                    return moves[index] == UcobQuoteMove.Chariot || before == UcobQuoteMove.Chariot
                        ? Nael + ChariotOut * Dir(NaelTankOutOfTheChariot)
                        : NaelTankSpot;
                return TankSpot(seat);
            default:
                return opensWithDynamo ? Four : One;
        }
    }

    private static Vector2 TowardTheMiddle(Vector2 from, float by) => from - Vector2.Normalize(from) * by;

    private static void Go(SimCharacter member, Vector2 spot, float speed)
    {
        var heading = member.MoveDestination is { } dest ? Flat(dest) : Flat(member.Position);
        if (Vector2.Distance(heading, spot) < 0.2f) return;
        if (Vector2.Distance(Flat(member.Position), spot) < 0.15f) return;
        if (speed > AiManager.RunSpeed && member is ISimPartyMember partyMember) partyMember.UseAction(Core.UserActions.JobActions.Sprint);
        member.MoveTo(Lift(spot), speed);
    }

    private static Vector2 Waymark(WaymarkSlot slot) => Flat(NeurolinksAndDivesWaymarks.First(mark => mark.Slot == slot).Offset);

    private static Vector2 Dir(float bearing)
    {
        var radians = bearing * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 Lift(Vector2 v) => new(v.X, 0f, v.Y);
}
