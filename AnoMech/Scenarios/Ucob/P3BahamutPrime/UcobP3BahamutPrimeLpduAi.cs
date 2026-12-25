using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

public sealed partial class UcobP3BahamutPrimeLpduAi : IScenarioAi<UcobP3BahamutPrimeState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private static readonly Vector2 Middle = Vector2.Zero;
    private static readonly Vector2 HoldsHimFrom = new(3.5f, 0.9f);
    private static readonly Vector2 PartyBehindHim = new(-5f, 0.7f);
    private const float StackedAround = 0.3f;
    private const float SprintsFrom = 12f;
    private const float WaitsOutTheKnockback = 1.5f;
    private const float PressesLimitBreak3 = 1.0f;
    private const float SwapsAt = Q + 37.5f;
    private const float WallKeepsOff = 20.5f;

    private UcobP3BahamutPrimeState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;
    private PhaseClock clock = null!;

    // The strat's tank swaps, each holding until he next turns targetable on a tank of the scenario's choosing.
    private static readonly (float At, float Until, PartyRole Seat)[] Swaps =
        [(SwapsAt, BlackfireTargetable, PartyRole.OffTank), (TS + ProvokesAfterTenstrike, float.PositiveInfinity, PartyRole.MainTank)];

    public void Run(UcobP3BahamutPrimeState s, SimWorld w)
    {
        state = s;
        world = w;
        hazardsAt = float.NaN;
        hazards = null;
        map = null;
        walkMap = null;
        goals.Clear();
        settledGoals.Clear();
        waysOut.Clear();
        waysOn.Clear();
        steps.Clear();
        heldFrom = null;
        stretch = null;
        diveSpread = null;
        coneMap = null;
        coneMapPuddles = null;
        grazedMap = null;
        grazedMapPuddles = null;
        ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        var moves = new PhaseMoves(ai, clock);

        world.Events.Add(0f, state.StartsWith == UcobP3BahamutPrimePart.SeventhUmbralEra ? StackOnTheFirstNeurolink : PlaceForALaterStart);
        clock.Add(T + PressesLimitBreak3, MainTankLimitBreak3);
        foreach (var (at, _, seat) in Swaps) moves.Provoke(at, seat, () => state.Bahamut);
        clock.Add(GO + PressesOctetLimitBreak3, OctetLimitBreak3);
    }

    public void Tick(UcobP3BahamutPrimeState s, SimWorld w, float delta)
    {
        var now = clock.Now;
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive()) continue;
            if (Want(seat, now) is not { } spot) continue;
            var sprints = waysOn.ContainsKey(seat)
                || Vector2.Distance(Flat(member.Position), spot) > (HurriesBackFromTheBait(seat, now) ? HurriesFrom : SprintsFrom);
            Go(member, spot, sprints ? AiManager.SprintSpeed : AiManager.RunSpeed);
        }
    }

    private Vector2? Want(PartyRole seat, float now)
    {
        if (now < T + WaitsOutTheKnockback) return null;
        if (now < Q + QuickmarchReacts) return BesideHim(seat);
        if (now < B + BlackfireGathers) return Quickmarch(seat, now);
        if (now < F + FellruinGathers) return Blackfire(seat, now);
        if (now < H + HeavensfallGathers) return Fellruin(seat, now);
        if (now < TS + TenstrikeGathers) return Heavensfall(seat, now);
        if (now < GO + OctetGathers) return Tenstrike(seat, now);
        return Octet(seat, now);
    }

    private void StackOnTheFirstNeurolink()
    {
        var link = Flat(LinkSpot(WaymarkSlot.A));
        foreach (var (seat, index) in PerRole.All.Select((seat, index) => (seat, index)))
        {
            if (world.Party.Get(seat) is not { } member) continue;
            var at = link + StackedAround * Dir(index * 45f);
            member.StopMoving();
            member.SetPosition(new Placement(Lift(at), 0f).Face(Vector3.Zero));
        }
    }

    private void PlaceForALaterStart()
    {
        var now = clock.Now;
        if (Swaps.Where(swap => swap.At < now && now < swap.Until).Select(swap => (PartyRole?)swap.Seat).LastOrDefault() is { } swapped
            && state.Bahamut is { } him && Member(swapped) is { } tank && tank.IsAlive())
            him.SetTarget(tank, follow: false);
        for (var pass = 0; pass < 3; pass++)
            foreach (var seat in PerRole.All)
            {
                if (Member(seat) is not { } member || Want(seat, now) is not { } spot) continue;
                member.StopMoving();
                member.SetPosition(new Placement(Lift(spot), 0f).Face(Lift(Bahamut)));
            }
    }

    private void MainTankLimitBreak3()
    {
        if (world.Party.Get(PartyRole.MainTank) is { } tank) TankPresses.LimitBreak3(world.Party, tank);
    }

    private PartyRole Holder(PartyRole before)
    {
        if (state.Bahamut?.Target is not { } target) return before;
        return PerRole.All.Where(seat => world.Party.Get(seat) == target).Cast<PartyRole?>().FirstOrDefault() ?? before;
    }

    private Vector2 BesideHim(PartyRole seat)
        => seat == Holder(PartyRole.MainTank) ? HoldsHimFrom : PartyBehindHim;

    private Vector2 Bahamut => state.Bahamut is { } him ? Flat(him.Position) : Middle;

    private Vector2 Nael => state.Nael is { } her ? Flat(her.Position) : Middle;

    private SimCharacter? Member(PartyRole seat) => world.Party.Get(seat);

    private static bool IsTankSeat(SimCharacter member, SimWorld world)
        => UcobP3BahamutPrimeState.Tanks.Any(seat => world.Party.Get(seat) == member);

    private Vector2? Fetch(PartyRole seat, float ahead, Frame frame)
    {
        if (Member(seat) is not { } me || state.Bahamut is null) return null;
        var tethers = state.TempestWings.Where(tether => tether.IsActive && tether.A is { } holder && holder.IsAlive()).ToList();
        if (tethers.Any(tether => tether.A == me)) return null;
        var loose = tethers.Where(tether => !IsTankSeat(tether.A!, world)).OrderBy(tether => frame.X(Flat(tether.A!.Position))).ToList();
        if (loose.Count == 0) return null;
        var free = UcobP3BahamutPrimeState.Tanks.Where(tank => Member(tank) is { } t && t.IsAlive() && tethers.All(tether => tether.A != t)).ToList();
        SimTether mine;
        if (free.Count < 2 || loose.Count == 2) mine = loose[free.Count < 2 ? 0 : free.IndexOf(seat) % loose.Count];
        else if ((frame.X(Flat(loose[0].A!.Position)) < 0f) == (seat == PartyRole.MainTank)) mine = loose[0];
        else return null;
        var holderAt = Flat(mine.A!.Position);
        var toHim = Bahamut - holderAt;
        var length = toHim.Length();
        if (length < 0.01f) return null;
        return holderAt + MathF.Min(ahead, length * 0.5f) * (toHim / length);
    }

    private readonly record struct Frame(Vector2 Origin, float North)
    {
        public Vector2 At(Vector2 relative) => Origin + relative.X * Dir(North + 90f) - relative.Y * Dir(North);

        public Vector2 At(float bearing, float distance) => Origin + distance * Dir(North + bearing);

        public float X(Vector2 world) => Vector2.Dot(world - Origin, Dir(North + 90f));
    }

    private static Vector2 InsideTheWall(Vector2 spot)
        => spot.Length() > WallKeepsOff ? Vector2.Normalize(spot) * WallKeepsOff : spot;

    private static float BearingFrom(Vector2 from, Vector2 to)
    {
        var bearing = MathF.Atan2(to.X - from.X, -(to.Y - from.Y)) * 180f / MathF.PI;
        return bearing < 0f ? bearing + 360f : bearing;
    }

    private static void Go(SimCharacter member, Vector2 spot, float speed)
    {
        var heading = member.MoveDestination is { } dest ? Flat(dest) : Flat(member.Position);
        if (Vector2.Distance(heading, spot) < 0.2f) return;
        if (Vector2.Distance(Flat(member.Position), spot) < 0.15f) return;
        if (speed > AiManager.RunSpeed && member is ISimPartyMember partyMember) partyMember.UseAction(Core.UserActions.JobActions.Sprint);
        member.MoveTo(Lift(spot), speed);
    }

    private static Vector2 Dir(float bearing)
    {
        var radians = bearing * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 Lift(Vector2 v) => new(v.X, 0f, v.Y);
}
