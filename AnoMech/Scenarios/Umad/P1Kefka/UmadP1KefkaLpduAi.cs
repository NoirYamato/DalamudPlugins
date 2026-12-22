using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadP1Constants;
using Fight = AnoMech.Scenarios.Umad.P1Kefka.UmadP1KefkaScenario;

namespace AnoMech.Scenarios.Umad.P1Kefka;

public sealed class UmadP1KefkaLpduAi : IScenarioAi<UmadP1KefkaState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float SprintsFrom = 12f;
    private const float ReadsOrbsIn = 0.6f;
    private const float FirstSwapAt = 17f;
    private const float SecondSwapAt = 99f;
    private const float FirstInvulnerabilityAt = 97f;
    private const float SecondInvulnerabilityAt = 135.6f;
    private const float SwappedBy = 19.7f;
    private const float HalvesFrom = 27f;
    private const float TetheredNorthFrom = 31.2f;
    private const float ThrownUntil = 37.05f;
    private const float FirstFireDone = 39.15f;
    private const float LinesDone = 43.3f;
    private const float TowersDone = 46.95f;
    private const float FirstStackHold = 50.3f;
    private const float FirstStackDone = 51.95f;
    private const float SecondMagicDone = 54.9f;
    private const float NorthFrom = 81.9f;
    private const float FirstMeteorsFrom = 88.4f;
    private const float RuinSpotsFrom = 92.45f;
    private const float SouthFrom = 102.4f;
    private const float SecondMeteorsFrom = 106.9f;
    private const float SecondCleaveFrom = 110.95f;
    private const float SecondStackHold = 119f;
    private const float SecondStackDone = 120.65f;
    private const float PuddlesDone = 122.6f;
    private const float ThrowSlack = 18f;
    private const float Clearance = 0.9f;
    private const float FloorEdge = 18.8f;

    private static readonly Vector2 PulseWaveFrom = new(P1Geometry.PulseWaveStatue.X, P1Geometry.PulseWaveStatue.Z);
    private static readonly Vector2 Holds = new(0f, -5.5f);
    private static readonly Vector2 WaitsToSwap = new(-5.5f, 2f);

    private static readonly IReadOnlyList<PartyRole> Conga =
        [ShieldHealer, RegenHealer, OffTank, MainTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static readonly Dictionary<PartyRole, Vector2> Rests = new()
    {
        [MainTank] = new(0f, 3.5f), [OffTank] = new(0f, 3.5f), [MeleeDpsA] = new(-2.6f, 3.4f), [MeleeDpsB] = new(2.6f, 3.4f),
        [RegenHealer] = new(-3.4f, 6.2f), [ShieldHealer] = new(3.4f, 6.2f), [PhysRangedDps] = new(-1.3f, 7.4f),
        [CasterDps] = new(1.3f, 7.4f),
    };

    private static readonly Dictionary<PartyRole, Vector2> FirstSpreads = new()
    {
        [ShieldHealer] = new(-18.6f, 1.3f), [RegenHealer] = new(-10.8f, 8.6f), [OffTank] = new(-7.2f, 0.95f),
        [MainTank] = new(-1.1f, 6.6f), [MeleeDpsA] = new(1.0f, 7f), [MeleeDpsB] = new(6.9f, 0.95f),
        [PhysRangedDps] = new(10.4f, 9.9f), [CasterDps] = new(17f, 2.5f),
    };
    private static readonly Vector2 FirstStack = new(6f, 3.5f);

    private static readonly Dictionary<PartyRole, Vector2> FirstMeteorSpots = new()
    {
        [MainTank] = new(6.6f, -0.2f), [MeleeDpsA] = new(6.6f, -0.2f), [OffTank] = new(-6.6f, -0.2f), [MeleeDpsB] = new(-6.6f, -0.2f),
        [RegenHealer] = new(12.6f, -8.4f), [PhysRangedDps] = new(12.6f, -8.4f), [ShieldHealer] = new(-12.6f, -8.4f),
        [CasterDps] = new(-12.6f, -8.4f),
    };
    private static readonly Dictionary<PartyRole, Vector2> SecondMeteorSpots = new()
    {
        [MainTank] = new(-6.9f, -0.5f), [MeleeDpsA] = new(-6.9f, -0.5f), [OffTank] = new(6.9f, -0.5f), [MeleeDpsB] = new(6.9f, -0.5f),
        [RegenHealer] = new(-13f, 9.4f), [PhysRangedDps] = new(-13f, 9.4f), [ShieldHealer] = new(13f, 9.4f),
        [CasterDps] = new(13f, 9.4f),
    };

    private static readonly Dictionary<PartyRole, Vector2> SecondRuinSpots = new()
    {
        [OffTank] = new(1f, -3.4f), [MainTank] = new(1f, 2.8f), [MeleeDpsB] = new(2.4f, 2.5f), [MeleeDpsA] = new(5f, 1.4f),
        [PhysRangedDps] = new(4f, 3.1f), [RegenHealer] = new(1.6f, 5.2f), [ShieldHealer] = new(4.2f, 6.2f),
        [CasterDps] = new(6.2f, 4.4f),
    };

    private UmadP1KefkaState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private readonly Dictionary<PartyRole, Vector2> dodges = [];
    private List<PartyRole> carried = [];

    public void Run(UmadP1KefkaState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        dodges.Clear();
        carried = [];
        world.Events.Add(0f, PlaceEveryone);
        Provoke(FirstSwapAt, OffTank);
        Provoke(SecondSwapAt, MainTank);
        clock.Add(SecondStackHold, () => carried = [.. state.TrapHolders]);
        clock.Add(FirstInvulnerabilityAt, () => InvulnerabilityFor(OffTank));
        clock.Add(SecondInvulnerabilityAt, () => InvulnerabilityFor(MainTank));
    }

    public void Tick(UmadP1KefkaState s, SimWorld w, float delta)
    {
        var now = clock.Now;
        if (state.TeleTrouncing is not null) return;
        if (now is >= Fight.PulseWaveAt - 0.05f and < ThrownUntil or >= FirstStackHold and < FirstStackDone
            or >= SecondStackHold and < SecondStackDone) return;
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive() || !world.Party.IsBotDriven(member)) continue;
            Go(member, Want(seat, now, Flat(member.Position)));
        }
    }

    public Vector2 Want(PartyRole seat, float now, Vector2 from) => now switch
    {
        < SwappedBy => seat == MainTank ? Holds : seat == OffTank && now >= Fight.RuinsAt[0] ? WaitsToSwap : Rests[seat],
        < HalvesFrom => Rest(seat, OffTank),
        < ThrownUntil => BeforeTheThrow(seat, now),
        < FirstFireDone => FirstMagic(seat),
        < LinesDone => InTheConga(seat),
        < TowersDone => AtTheTowers(seat),
        < FirstStackDone => FirstTrap(seat),
        < SecondMagicDone => Dodge(seat, from),
        < NorthFrom => Rest(seat, OffTank),
        < FirstMeteorsFrom => FirstNorth(seat, now),
        < RuinSpotsFrom => Meteors(seat, 0),
        < SouthFrom => SecondRuin(seat, now),
        < SecondMeteorsFrom => new Vector2(0f, 9f) + Shoulder(seat),
        < SecondCleaveFrom => Meteors(seat, 1),
        < SecondStackDone => SecondTrap(seat, now),
        < PuddlesDone => InThePuddles(seat),
        _ => Rest(seat, MainTank),
    };

    private static Vector2 Rest(PartyRole seat, PartyRole holder) => seat == holder ? Holds : Rests[seat];

    private Vector2 BeforeTheThrow(PartyRole seat, float now)
    {
        var tethered = UmadP1KefkaState.In(state.PulseWave, seat);
        if (now < Fight.FirstMagicAt + ReadsOrbsIn)
        {
            var side = seat.IsDps() ? 6f : -6f;
            return now >= TetheredNorthFrom && tethered ? new Vector2(side, -9f) : new Vector2(side, SpreadOut(seat));
        }
        var spot = FirstMagic(seat);
        if (!tethered) return spot;
        var before = spot - P1Geometry.PulseWaveThrow * Vector2.Normalize(spot - PulseWaveFrom);
        return before.Length() > ThrowSlack ? Vector2.Normalize(before) * ThrowSlack : before;
    }

    private static float SpreadOut(PartyRole seat) => ((int)seat % 4 - 1.5f) * 1.6f;

    private Vector2 FirstMagic(PartyRole seat)
    {
        var south = seat.IsDps() != state.Ice[0].NorthWestAndSouthEast;
        var spot = state.FirstFire == UmadP1Fire.Spread ? FirstSpreads[seat]
            : seat.IsDps() ? FirstStack : FirstStack with { X = -FirstStack.X };
        return south ? spot : spot with { Y = -spot.Y };
    }

    private static Vector2 InTheConga(PartyRole seat) => new((Conga.ToList().IndexOf(seat) - 3.5f) * 5.3f, 0f);

    private Vector2 AtTheTowers(PartyRole seat)
    {
        var place = InTheConga(seat);
        if (state.WaveCannon.Contains(seat)) return new Vector2(place.X * 0.75f, -8f);
        var side = Conga.Where(other => other.IsDps() == seat.IsDps()).ToList();
        var soakers = side.Where(other => !state.WaveCannon.Contains(other)).OrderBy(FromTheMiddle).ToList();
        var towers = state.Towers.Where(tower => tower.X > 0f == seat.IsDps()).OrderBy(tower => MathF.Abs(tower.X)).ToList();
        var mine = soakers.IndexOf(seat);
        return mine < towers.Count ? towers[mine] : place;
    }

    private static float FromTheMiddle(PartyRole seat) => MathF.Abs(InTheConga(seat).X);

    private Vector2 FirstTrap(PartyRole seat)
    {
        var side = seat.IsDps() ? 1f : -1f;
        return (state.TrapHolders.Contains(seat) ? new Vector2(12f * side, -1.5f) : new Vector2(9f * side, -1.5f)) + Shoulder(seat);
    }

    private Vector2 Dodge(PartyRole seat, Vector2 from)
    {
        if (dodges.TryGetValue(seat, out var spot)) return spot;
        return dodges[seat] = Nearest(from, at => state.Ice[1].Clearance(at) >= Clearance && state.SecondThunder.Clearance(at) >= Clearance);
    }

    private static Vector2 Nearest(Vector2 from, Func<Vector2, bool> safe)
    {
        for (var r = 0f; r <= 30f; r += 0.5f)
            for (var deg = 0; deg < 360; deg += 10)
            {
                var spot = from + new Vector2(MathF.Sin(deg * MathF.PI / 180f), MathF.Cos(deg * MathF.PI / 180f)) * r;
                if (spot.Length() <= FloorEdge && safe(spot)) return spot;
            }
        return from;
    }

    private Vector2 FirstNorth(PartyRole seat, float now)
        => new Vector2(now < Fight.ThirdIceAt + ReadsOrbsIn ? 0f : state.Ice[2].NorthWestAndSouthEast ? 1.4f : -1.4f, -9.6f) + Shoulder(seat);

    private static Vector2 Shoulder(PartyRole seat)
        => new Vector2(MathF.Sin((int)seat * MathF.PI / 4f), MathF.Cos((int)seat * MathF.PI / 4f)) * 0.35f;

    private Vector2 Meteors(PartyRole seat, int set)
        => UmadP1KefkaState.In(state.Meteors[set], seat) ? (set == 0 ? FirstMeteorSpots : SecondMeteorSpots)[seat]
            : new Vector2((int)seat % 2 == 0 ? 0.5f : -0.5f, set == 0 ? 0.5f : -0.5f);

    private float SafeSide(int set) => state.Cleaves[set] == UmadP1Half.West ? 1f : -1f;

    private Vector2 SecondRuin(PartyRole seat, float now)
    {
        var spot = SecondRuinSpots[seat];
        if (now >= Fight.CleavesAt[0] - Fight.CleaveWindUp + ReadsOrbsIn) return spot with { X = spot.X * SafeSide(0) };
        return seat == OffTank ? new Vector2(0f, spot.Y) : spot with { X = spot.X - 3.4f };
    }

    private Vector2 SecondTrap(PartyRole seat, float now)
    {
        var (x, z) = (state.TrapHolders.Contains(seat), seat.IsDps()) switch
        {
            (true, false) => (5.6f, -6.2f),
            (false, false) => (3.6f, -3.6f),
            (true, true) => (5.4f, 5.2f),
            (false, true) => (3.4f, 2.9f),
        };
        return now < Fight.CleavesAt[1] - Fight.CleaveWindUp + ReadsOrbsIn ? new Vector2(0f, seat.IsDps() ? 1.5f : -1.5f) + Shoulder(seat)
            : new Vector2(x * SafeSide(1), z) + Shoulder(seat);
    }

    private Vector2 InThePuddles(PartyRole seat)
    {
        var south = seat.IsDps() == carried.Contains(seat);
        return south ? new Vector2(0f, 7.6f) + Shoulder(seat) * 2f
            : new Vector2(state.Ice[2].NorthWestAndSouthEast ? 1.2f : -1.2f, -8.2f) + Shoulder(seat) * 2f;
    }

    private void Provoke(float at, PartyRole seat)
    {
        if (clock.Plays(at)) new AiManager(world).Provoke(clock.RunTime(at), seat, () => state.Kefka);
    }

    private void InvulnerabilityFor(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } tank && tank.IsAlive()) TankPresses.Invulnerability(tank);
    }

    private void PlaceEveryone()
    {
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            var spot = state.StartsWith == UmadP1KefkaPart.TeleTrouncing ? Rest(seat, MainTank) : Want(seat, clock.StartsAt, Vector2.Zero);
            member.StopMoving();
            member.SetPosition(new Placement(Lift(spot), 0f).Face(Vector3.Zero));
        }
    }

    private static void Go(SimCharacter member, Vector2 spot)
    {
        var from = Flat(member.Position);
        var heading = member.MoveDestination is { } dest ? Flat(dest) : from;
        if (Vector2.Distance(heading, spot) < 0.2f || Vector2.Distance(from, spot) < 0.15f) return;
        var sprints = Vector2.Distance(from, spot) > SprintsFrom;
        if (sprints && member is ISimPartyMember partyMember) partyMember.UseAction(Core.UserActions.JobActions.Sprint);
        member.MoveTo(Lift(spot), sprints ? AiManager.SprintSpeed : AiManager.RunSpeed);
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 Lift(Vector2 v) => new(v.X, 0f, v.Y);
}
