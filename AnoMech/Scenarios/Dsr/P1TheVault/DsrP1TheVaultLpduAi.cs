using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P1TheVault.DsrP1Constants;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

public sealed class DsrP1TheVaultLpduAi : IScenarioAi<DsrP1TheVaultState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float ABeamIsPickedPast = 6.2f;
    private const float ClearOfALine = 5f;
    private const float TearsStandOffTheCardinalsBy = 10f;
    private const float AcrossFromAdelphel = 5.2f;
    private const float SafeDiagonalBearing = 135f;
    private const float SafeDiagonalOut = 14.5f;
    private const float ExecutionBearing = 90f;
    private const float ExecutionOut = 11f;
    private const float PullsAKnightFrom = 4.4f;
    private const float InTheMiddle = 1f;
    private const float ASpokeChangesBy = 0.3f;
    private const float InsideTheWall = 20.8f;
    private const float ASideTaken = 1f;
    private const float OutOfFullDimension = 8f;
    private const float AdelphelIsInterruptedBy = 73.2f;

    private const float SpokesOut = 2.5f;
    private const float NearestSpoke = 1f;
    private const float SpokesStep = 0.5f;
    private static readonly float[] SpokesTurn = [0f, -5f, 5f, -10f, 10f, -15f, 15f, -20f, 20f, -25f, 25f, -30f, 30f, -35f, 35f, -40f, 40f, -45f, 45f, -50f, 50f, -55f, 55f, -60f, 60f];

    private static readonly Vector2 MainTankNorth = new(0.5f, -3.5f);
    private static readonly Vector2 OffTankNorth = new(-0.5f, -3.5f);
    private static readonly Vector2 PartySouth = new(0f, 3.8f);
    private static readonly Vector2 BashedNorth = new(0f, -3f);
    private static readonly Vector2 UnmarkedSouth = new(0f, 4.3f);
    private static readonly Vector2 UnmarkedNorth = new(0f, -4.8f);

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> BeforeThePull = new Dictionary<PartyRole, Vector2>
    {
        [PartyRole.MainTank] = new(1.5f, 8f),
        [PartyRole.OffTank] = new(-1.5f, 8f),
        [PartyRole.RegenHealer] = new(-1.5f, 13f),
        [PartyRole.ShieldHealer] = new(1.5f, 13f),
        [PartyRole.MeleeDpsA] = new(-3f, 10.5f),
        [PartyRole.MeleeDpsB] = new(3f, 10.5f),
        [PartyRole.PhysRangedDps] = new(-4.5f, 13f),
        [PartyRole.CasterDps] = new(4.5f, 13f),
    };

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> LooseSpread = new Dictionary<PartyRole, Vector2>
    {
        [PartyRole.MainTank] = MainTankNorth,
        [PartyRole.OffTank] = OffTankNorth,
        [PartyRole.RegenHealer] = new(-6.3f, 0.5f),
        [PartyRole.ShieldHealer] = new(6.3f, 0.5f),
        [PartyRole.MeleeDpsA] = new(-2.5f, 4.4f),
        [PartyRole.MeleeDpsB] = new(2.5f, 4.4f),
        [PartyRole.PhysRangedDps] = new(-6.9f, -5.5f),
        [PartyRole.CasterDps] = new(6.9f, -5.5f),
    };

    private DsrP1TheVaultState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AiManager ai = null!;
    private PhaseMoves moves = null!;
    private readonly Dictionary<PartyRole, Vector2> sentTo = [];

    public void Run(DsrP1TheVaultState s, SimWorld w)
    {
        state = s;
        world = w;
        sentTo.Clear();
        ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(ai, clock);

        moves.Before(-1f, () => AiMove.BySeat(role => BeforeThePull[role]));
        world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));
        PullAndShieldBash();
        HyperdimensionalSlash();
        KnockbackAndShiningBlade();
        ChainsAndHeavensflame();
        TheLastDimension();
        moves.Move(107.6f, () => AiMove.BySeat(_ => DsrBrightwingsLpdu.Waits), jitter: 0.25f);
        new DsrBrightwingsLpdu(world, moves).Play(DsrP1TheVaultParts.PlanarPrison);
    }

    private void PullAndShieldBash()
    {
        moves.Move(0.3f, () => AiMove.BySeat(OnTheHitbox), jitter: 0.25f);
        moves.Move(16.3f, () => AiMove.BySeat(role => role == PartyRole.MainTank ? null : PartySouth), jitter: 0.25f);
        for (var look = 0; look <= 24; look++) clock.Add(18.35f + 0.2f * look, TakeTheTether);
        clock.Add(22.0f, () =>
        {
            if (state.BashTether?.B is ISimPartyMember { Role: PartyRole.MainTank or PartyRole.OffTank } and SimCharacter holder) TankPresses.Invulnerability(holder);
        });
        moves.Move(29.2f, () => AiMove.BySeat(role => LooseSpread[role]));
    }

    private void TakeTheTether()
    {
        if (state.BashTether is not { IsActive: true } tether || Living(PartyRole.MainTank) is not { } tank) return;
        if (tether.B != tank) tank.Intercept(tether);
        else if (!sentTo.TryGetValue(PartyRole.MainTank, out var spot) || spot != BashedNorth) Send(PartyRole.MainTank, BashedNorth, 0.1f);
    }

    private void HyperdimensionalSlash()
    {
        moves.Before(38.9f, () => AiMove.BySeat(_ => UnmarkedSouth));
        moves.Move(38.9f, () => AiMove.BySeat(role => state.MarkedIn(0, role) ? null : UnmarkedSouth), jitter: 0.25f);
        for (var look = 0; look <= 18; look++) clock.Add(38.9f + 0.3f * look, () => TakeTheBeams(0));
        moves.Move(44.75f, () => AiMove.BySeat(role => state.MarkedIn(0, role) ? UnmarkedNorth : null), jitter: 0.25f);
        for (var look = 0; look <= 18; look++) clock.Add(45.95f + 0.3f * look, () => TakeTheBeams(1));
        moves.Move(51.85f, () => AiMove.BySeat(OnTheHitbox), jitter: 0.25f);
    }

    private void TakeTheBeams(int set)
    {
        foreach (var (role, spot) in BeamSpots(set))
            if (IsABot(role) && (!sentTo.TryGetValue(role, out var last) || last != spot)) Send(role, spot, 0.2f);
    }

    private Dictionary<PartyRole, Vector2> BeamSpots(int set)
    {
        var free = (set == 0 ? NorthBeams : SouthBeams).ToList();
        var taken = new Dictionary<PartyRole, Vector2>();
        var marked = state.Marked(set).Where(role => Living(role) is not null).ToList();
        var humans = new List<Vector2>();
        foreach (var role in marked.Where(role => !IsABot(role)))
        {
            var stands = At(Living(role)!);
            if (stands.Length() < ABeamIsPickedPast) continue;
            var spot = free.MaxBy(one => Vector2.Dot(Vector2.Normalize(one), stands));
            free.Remove(spot);
            taken[role] = spot;
            humans.Add(stands);
        }
        var openers = marked.Where(role => !taken.ContainsKey(role)).ToList();
        for (var i = 0; i < openers.Count; i++)
            taken[openers[i]] = humans.Any(stands => RunsOver(free[i], stands)) ? TurnedToItsWallsMiddle(free[i]) : free[i];
        return taken;
    }

    private static bool RunsOver(Vector2 spot, Vector2 stands)
    {
        var along = Vector2.Normalize(spot);
        return Vector2.Dot(along, stands) > 0f && MathF.Abs(along.X * stands.Y - along.Y * stands.X) < ClearOfALine;
    }

    private static Vector2 TurnedToItsWallsMiddle(Vector2 spot)
    {
        var (x, y) = MathF.Abs(spot.X) > MathF.Abs(spot.Y)
            ? (P1Geometry.Wall, TearsStandOffTheCardinalsBy)
            : (TearsStandOffTheCardinalsBy, P1Geometry.Wall);
        return Vector2.Normalize(new Vector2(MathF.CopySign(x, spot.X), MathF.CopySign(y, spot.Y))) * spot.Length();
    }

    private void KnockbackAndShiningBlade()
    {
        moves.Move(55.0f, () => AiMove.BySeat(_ => state.SpotAt(180f, AcrossFromAdelphel)), jitter: 0.4f);
        moves.Kbi(57.5f);
        moves.Move(63.25f, () => AiMove.BySeat(_ => state.SpotAt(SafeDiagonalBearing, SafeDiagonalOut)), jitter: 0.4f);
        moves.Move(66.5f, () => AiMove.BySeat(role => role == HoldsAdelphel() ? state.SpotAt(ExecutionBearing, ExecutionOut) : null));
        clock.Add(67.5f, () =>
        {
            if (Living(HoldsAdelphel()) is { } tank) TankPresses.Invulnerability(tank);
        });
        moves.Move(69.9f, () => AiMove.BySeat(role => role.IsTank() ? null : PartySouth));
        DragTheKnightsToTheMiddle(70f, 76.5f, adelphelFrom: AdelphelIsInterruptedBy);
        clock.Add(73.1f, () => Interrupt(PartyRole.OffTank, PartyRole.PhysRangedDps, PartyRole.MainTank));
    }

    private PartyRole HoldsAdelphel() => state.Adelphel?.Target is ISimPartyMember holder && Living(holder.Role) is not null ? holder.Role : PartyRole.OffTank;

    private void DragTheKnightsToTheMiddle(float from, float until, float adelphelFrom = 0f)
    {
        for (var at = from; at <= until; at += 0.5f)
        {
            moves.Before(at, () => AiMove.BySeat(role => role.IsTank() ? OnTheHitbox(role) : null));
            clock.Add(at, () =>
            {
                Drag(PartyRole.MainTank, state.Grinnaux);
                if (clock.Now >= adelphelFrom) Drag(PartyRole.OffTank, state.Adelphel);
            });
        }
    }

    private void Drag(PartyRole role, SimEnemy? theirs)
    {
        if (!IsABot(role) || Living(role) is not { } tank) return;
        var knight = new[] { theirs, state.Grinnaux, state.Adelphel }.FirstOrDefault(one => one?.Target == tank);
        var spot = OnTheHitbox(role)!.Value;
        if (knight is not null && At(knight).Length() > InTheMiddle) spot = -Vector2.Normalize(At(knight)) * PullsAKnightFrom;
        if (Vector2.Distance(At(tank), spot) > 0.5f) Send(role, spot, 0.1f);
    }

    private void Interrupt(params PartyRole[] order)
    {
        var owes = order.Select(Living).FirstOrDefault(member => DsrP1Interrupts.InterruptOf(member) is not null);
        if (owes is not null && state.Interrupts is { } interrupts && interrupts.PressesFor(owes)) interrupts.Press(owes);
    }

    private void ChainsAndHeavensflame()
    {
        moves.Move(77.0f, () => AiMove.BySeat(role => role.IsTank() ? OnTheHitbox(role) : role.IsHealer() ? PartySouth : new Vector2(-3.8f, 0f)));
        clock.Add(81.3f, sentTo.Clear);
        for (var look = 0; look <= 10; look++) clock.Add(81.3f + 0.4f * look, TakeTheirSpokes);
        moves.Move(87.4f, () => AiMove.BySeat(FlameSpot), jitter: 0.2f);
        moves.Move(88.75f, () => AiMove.BySeat(role => role.IsTank() ? null : PartySouth));
        DragTheKnightsToTheMiddle(88.75f, 96.0f);
        clock.Add(91.3f, () => Interrupt(PartyRole.PhysRangedDps, PartyRole.OffTank, PartyRole.MainTank));
    }

    private void TakeTheirSpokes()
    {
        foreach (var role in PerRole.All.Where(IsABot))
        {
            var spot = Spoke(role);
            if (!sentTo.TryGetValue(role, out var last) || Vector2.Distance(last, spot) > ASpokeChangesBy) Send(role, spot, 0.1f);
        }
    }

    private Vector2 Spoke(PartyRole role)
    {
        var grinnaux = At(state.Grinnaux);
        var flame = FlameSpot(role)!.Value;
        var toward = Vector2.Normalize(flame - grinnaux);
        var farthest = SpokesOut + grinnaux.Length();
        var steps = Enumerable.Range(0, (int)((farthest - NearestSpoke) / SpokesStep) + 1);
        var spokes =
            from turn in SpokesTurn
            from far in steps.Select(step => farthest - step * SpokesStep)
            let along = Vector2.Transform(toward, Matrix3x2.CreateRotation(turn * MathF.PI / 180f))
            select (Stands: grinnaux + along * far, Lands: grinnaux + along * (far + Geometry.FaithUnmovingPush));
        return spokes.OrderBy(spoke => MathF.Max(MathF.Abs(spoke.Lands.X), MathF.Abs(spoke.Lands.Y)) > InsideTheWall)
            .ThenBy(spoke => Vector2.Distance(spoke.Lands, flame)).First().Stands;
    }

    private Vector2? FlameSpot(PartyRole role) => state.Markers[role] switch
    {
        PlaystationMarker.Cross => role.IsTank() ? new(0f, -19.8f) : new(0f, 19.8f),
        PlaystationMarker.Square => role.IsTank() ? new(16f, -16f) : new(-16f, 16f),
        PlaystationMarker.Triangle => role.IsHealer() ? new(16f, 16f) : new(-16f, -16f),
        _ => new(CircleGoesWest(role) ? -19.8f : 19.8f, 0f),
    };

    private bool CircleGoesWest(PartyRole role)
    {
        var partner = state.PartnerOf(role);
        if (SideTaken(role) is { } own) return own < 0f;
        if (SideTaken(partner) is { } theirs) return theirs > 0f;
        return role < partner;
    }

    private float? SideTaken(PartyRole role)
    {
        if (IsABot(role) || Living(role) is not { } member) return null;
        var side = member.Position.X - At(state.Grinnaux).X;
        return MathF.Abs(side) >= ASideTaken ? side : null;
    }

    private void TheLastDimension()
    {
        moves.Move(96.3f, () => AiMove.BySeat(UnderGrinnaux));
        moves.Move(99.7f, () => AiMove.BySeat(role => state.LastDimension == DsrP1Dimension.Empty ? null : ClearOfGrinnaux(role)));
        moves.Move(104.2f, () => AiMove.BySeat(UnderGrinnaux));
    }

    private Vector2? UnderGrinnaux(PartyRole role) => At(state.Grinnaux) + (role.IsTank() ? OnTheHitbox(role)!.Value : new Vector2(0.5f, 3f));

    private Vector2? ClearOfGrinnaux(PartyRole role)
        => At(state.Grinnaux) + Vector2.Normalize(role.IsTank() ? OnTheHitbox(role)!.Value : new Vector2(0.5f, 3f)) * OutOfFullDimension;

    private static Vector2? OnTheHitbox(PartyRole role) => role switch
    {
        PartyRole.MainTank => MainTankNorth,
        PartyRole.OffTank => OffTankNorth,
        _ => PartySouth,
    };

    private void Send(PartyRole role, Vector2 spot, float jitter)
    {
        sentTo[role] = spot;
        ai.Move(0f, () => AiMove.Single(role, spot), jitter);
    }

    private static Vector2 At(IPositioned? who) => who is null ? Vector2.Zero : new Vector2(who.Position.X, who.Position.Z);

    private SimCharacter? Living(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() ? member : null;

    private bool IsABot(PartyRole role) => world.Party.Get(role) is { } member && world.Party.IsBotDriven(member);
}
