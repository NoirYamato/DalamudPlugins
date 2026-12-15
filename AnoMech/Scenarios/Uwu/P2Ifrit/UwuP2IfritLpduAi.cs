using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.P2Ifrit.UwuP2IfritState;

namespace AnoMech.Scenarios.Uwu.P2Ifrit;

public sealed class UwuP2IfritLpduAi : IScenarioAi<UwuP2IfritState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float Spread = 0.6f;
    private const float TightSpread = 0.4f;
    private const float WallRadius = 16f;
    private const float NailsPartyRadius = 2.5f;
    private const float NailsMainTankRadius = 3.6f;
    private const float NailsWindRadius = 17f;
    private const float NailsEruptionRadius = 15f;
    private const float FrontPartyRadius = 15f;
    private const float FrontMainTankRadius = 17.5f;
    private const float LastPartyRadius = 5f;
    private const float LastMainTankRadius = 15f;

    private static readonly Vector2 WaymarkA = new(-0.125f, -7f);
    private static readonly Vector2 WaymarkC = new(-0.125f, 7f);
    private static readonly float[] NailsEruptionSteps = [132.5f, 89.2f, 45.8f, 2.5f];
    private static readonly float[] FrontEruptionSteps = [180f, 140f, 100f, 60f];
    private static readonly float[] LastEruptionSteps = [90f, 130f, 170f, 210f];

    private UwuP2IfritState state = null!;
    private SimWorld world = null!;

    internal sealed record Beat(float At, Func<Vector2?[]> Spots, float Jitter = 0.3f, bool Sprint = false);

    public void Run(UwuP2IfritState s, SimWorld w)
    {
        Bind(s, w);
        var ai = new AiManager(world);
        var startsAt = state.StartsAt;
        var beats = Beats();
        // A later start finds each seat where its last beat sent it.
        world.Events.Add(0f, () => PutEveryoneOn(startsAt > 0f ? LastSpots.Before(startsAt, beats.Select(beat => (beat.At, beat.Spots))) : InTheMiddle()));
        foreach (var beat in beats.Where(beat => beat.At >= startsAt))
            ai.Move(beat.At - startsAt, () => AiMove.Create(beat.Spots()).NaturalOrder(), beat.Jitter, sprint: beat.Sprint);
    }

    internal void Bind(UwuP2IfritState s, SimWorld w)
    {
        state = s;
        world = w;
    }

    internal IReadOnlyList<Beat> Beats() =>
    [
        new(0.1f, InTheMiddle, Jitter: 0.1f),
        new(5.4f, BesideTheOpeningDash, Jitter: 0.1f, Sprint: true),
        new(10.4f, OffTankOnCPartyOnA),
        new(34.5f, TheCloseNails),
        new(46.3f, () => Only(state.HowlFirst, Rel(180f, NailsWindRadius))),
        new(47.0f, () => NailsEruption(0)),
        new(51.2f, () => NailsEruption(1), Jitter: 0.1f),
        new(53.2f, () => NailsEruption(2), Jitter: 0.1f),
        new(55.2f, () => NailsEruption(3), Jitter: 0.1f),
        new(57.3f, () => BackToThe(TheCloseNails(), state.EruptsSouthEast, state.EruptsSouthWest)),
        new(67.0f, () => BackToThe(TheCloseNails(), state.HowlFirst)),
        new(72.0f, InTheMiddle),
        new(79.6f, TheFront),
        new(82.0f, () => FrontEruption(0)),
        new(85.0f, () => Only(state.HowlSecond, Front(-90f, WallRadius))),
        new(89.9f, () => FrontEruption(1), Jitter: 0.1f),
        new(91.9f, () => FrontEruption(2), Jitter: 0.1f),
        new(93.9f, () => FrontEruption(3), Jitter: 0.1f),
        new(96.0f, () => BackToThe(TheFront(), state.EruptsSouthEast, state.EruptsSouthWest)),
        new(103.1f, () => Only(state.HowlThird, Front(90f, WallRadius))),
        new(110.2f, ShareTheFirstCrush),
        new(119.3f, () => WokenDashes(-22.5f)),
        new(126.3f, () => WokenDashes(-67.5f), Jitter: 0.1f),
        new(127.7f, IntoTheSecondDashUnlessClear, Jitter: 0.1f),
        new(132.8f, TheLastWallButTheWind),
        new(134.9f, () => BackToThe(TheLastWall(), state.HowlThird)),
        new(148.0f, () => LastEruption(0)),
        new(152.3f, () => LastEruption(1), Jitter: 0.1f),
        new(154.3f, () => LastEruption(2), Jitter: 0.1f),
        new(156.3f, () => LastEruption(3), Jitter: 0.1f),
        new(158.5f, () => BackToThe(TheLastWall(), state.EruptsSouthEast, state.EruptsSouthWest)),
        new(159.4f, ShareTheLastCrush),
    ];

    private Vector2 Rel(float degrees, float radius) => At(state.Relative(degrees), radius);

    private Vector2 Front(float degrees, float radius) => At(state.FromFront(degrees), radius);

    private void PutEveryoneOn(Vector2?[] spots)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private static Vector2?[] InTheMiddle() => Ring(Vector2.Zero, 1.2f);

    private Vector2?[] BesideTheOpeningDash()
    {
        var safe = state.OpeningSafeSpot;
        var along = new Vector2(-safe.Y, safe.X) / safe.Length();
        var spots = new Vector2?[8];
        for (var slot = 0; slot < 8; slot++) spots[slot] = safe + along * (slot - 3.5f) * 0.7f;
        return spots;
    }

    private static Vector2?[] OffTankOnCPartyOnA()
    {
        var spots = Ring(WaymarkA, Spread);
        spots[(int)PartyRole.OffTank] = WaymarkC;
        return spots;
    }

    private Vector2?[] TheCloseNails()
    {
        var spots = Ring(Rel(0f, NailsPartyRadius), Spread);
        spots[(int)PartyRole.MainTank] = Rel(0f, NailsMainTankRadius);
        spots[(int)OtherHealer(state.HowlFirst)] = Vector2.Zero;
        return spots;
    }

    private Vector2?[] NailsEruption(int step)
    {
        var spots = new Vector2?[8];
        spots[(int)state.EruptsSouthEast] = Rel(NailsEruptionSteps[step], NailsEruptionRadius);
        spots[(int)state.EruptsSouthWest] = Rel(-NailsEruptionSteps[step], NailsEruptionRadius);
        return spots;
    }

    private Vector2?[] TheFront()
    {
        var spots = Ring(Front(0f, FrontPartyRadius), Spread);
        spots[(int)PartyRole.MainTank] = Front(0f, FrontMainTankRadius);
        return spots;
    }

    private Vector2?[] FrontEruption(int step)
    {
        var spots = new Vector2?[8];
        spots[(int)state.EruptsSouthEast] = Front(FrontEruptionSteps[step], WallRadius);
        spots[(int)state.EruptsSouthWest] = Front(FrontEruptionSteps[step], WallRadius) + Inward(state.FromFront(FrontEruptionSteps[step]));
        return spots;
    }

    private Vector2?[] ShareTheFirstCrush()
    {
        var spots = Ring(Front(0f, FrontPartyRadius), TightSpread);
        spots[(int)state.HowlSecond] = null;
        spots[(int)state.HowlThird] = null;
        return spots;
    }

    private Vector2?[] WokenDashes(float partyAt)
    {
        var spots = Ring(Rel(partyAt, WallRadius), Spread);
        spots[(int)state.HowlThird] = Rel(partyAt + 180f, WallRadius);
        return spots;
    }

    private Vector2?[] IntoTheSecondDashUnlessClear() =>
        state.BlueDash is 1 or 3 ? WokenDashes(-112.5f) : new Vector2?[8];

    private Vector2?[] TheLastWall()
    {
        var spots = Ring(Rel(-90f, LastPartyRadius), Spread);
        spots[(int)PartyRole.MainTank] = Rel(-90f, LastMainTankRadius);
        return spots;
    }

    private Vector2?[] TheLastWallButTheWind()
    {
        var spots = TheLastWall();
        spots[(int)state.HowlThird] = null;
        return spots;
    }

    private Vector2?[] LastEruption(int step)
    {
        var spots = new Vector2?[8];
        spots[(int)state.EruptsSouthEast] = Rel(LastEruptionSteps[step], WallRadius);
        spots[(int)state.EruptsSouthWest] = Rel(LastEruptionSteps[step], WallRadius) + Inward(state.Relative(LastEruptionSteps[step]));
        return spots;
    }

    private Vector2?[] ShareTheLastCrush() => Ring(Rel(-90f, LastPartyRadius), TightSpread);

    private static Vector2 Inward(float bearing) => -At(bearing, 1f);

    private static Vector2?[] BackToThe(Vector2?[] party, params PartyRole[] seats)
    {
        var spots = new Vector2?[8];
        foreach (var seat in seats) spots[(int)seat] = party[(int)seat];
        return spots;
    }

    private static PartyRole OtherHealer(PartyRole healer) => healer == PartyRole.RegenHealer ? PartyRole.ShieldHealer : PartyRole.RegenHealer;

    private static Vector2?[] Ring(Vector2 anchor, float spread)
    {
        var spots = new Vector2?[8];
        for (var slot = 0; slot < 8; slot++) spots[slot] = anchor + SpreadOffset(slot, spread);
        return spots;
    }

    private static Vector2 SpreadOffset(int slot, float spread)
    {
        var angle = slot * MathF.PI / 4f;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * spread;
    }

    private static Vector2?[] Only(PartyRole seat, Vector2 spot)
    {
        var spots = new Vector2?[8];
        spots[(int)seat] = spot;
        return spots;
    }
}
