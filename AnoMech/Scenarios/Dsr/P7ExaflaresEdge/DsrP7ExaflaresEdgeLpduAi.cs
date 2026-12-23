using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Umad.UmadBots;

namespace AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

public sealed class DsrP7ExaflaresEdgeLpduAi : IScenarioAi<DsrP7ExaflaresEdgeState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    public const float BarRead = 0.4f;
    public const float SwordRead = 1.5f;
    public const float Over = 12.65f;

    private const float FirstBlastsGone = 6.72f;
    private const float FirstWaveGone = 8.9f;
    private const float ArrivesAt = 0.1f;

    private static readonly Vector2 AtTheRear = new(0f, 9f);
    private static readonly Vector2 BesideTheRearOne = new(6.6f, 5.2f);
    private static readonly Vector2 OutOfTheFlames = new(7.2f, 6.7f);
    private static readonly Vector2 InsideTheIce = new(6.0f, 3.5f);
    private static readonly Vector2 OnTheRearOnesStart = new(0f, 7.9f);
    private static readonly Vector2 FarBehind = new(0f, 13.4f);

    public static Vector2 Spot(float afterTheBar, bool flames) => afterTheBar switch
    {
        < SwordRead => BesideTheRearOne,
        < FirstBlastsGone => flames ? OutOfTheFlames : InsideTheIce,
        < FirstWaveGone => OnTheRearOnesStart,
        _ => FarBehind,
    };

    private float now;

    public void Run(DsrP7ExaflaresEdgeState state, SimWorld world)
    {
        now = 0f;
        world.Events.Add(ArrivesAt, () => Place(world, seat => AtTheRear + Shoulder(seat)));
    }

    public void Tick(DsrP7ExaflaresEdgeState state, SimWorld world, float delta)
    {
        now = world.Events.Elapsed - DsrP7ExaflaresEdgeScenario.BarAt;
        if (now >= BarRead) Drive(world, (seat, _) => Spot(now, state.FlamesOfAscalon) + Shoulder(seat) * 0.6f);
    }
}
