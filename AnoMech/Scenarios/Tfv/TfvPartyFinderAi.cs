using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

public sealed partial class TfvPartyFinderAi : IScenarioAi<TfvState>
{
    public string Name => "Party finder";
    public string? Group => "EU/NA";

    private const PartyRole T = PartyRole.MainTank, H = PartyRole.RegenHealer, M = PartyRole.MeleeDpsA, R = PartyRole.PhysRangedDps;

    private TfvState state = null!;
    private TfvFight fight = null!;
    private TfvWalker walker = null!;

    public void Run(TfvState s, SimWorld world)
    {
        state = s;
        fight = s.Fight;
        walker = new TfvWalker(fight);
        Opener();
        Gaol();
        Crime();
        BoundsWithChains();
        Flames();
        SecondTowers();
        walker.Begin();
        world.Events.Add(0f, walker.PutEveryoneOnTheirSpots);
        fight.Walker = walker;
    }

    private static Func<PartyRole, Vector2?> Spots(Vector2? tank = null, Vector2? healer = null, Vector2? melee = null, Vector2? ranged = null) =>
        role => role switch { T => tank, H => healer, M => melee, R => ranged, _ => null };

    private static Func<PartyRole, Vector2?> Together(Vector2 at) => role => at + Beside(role);

    private static Vector2 Beside(PartyRole role) => role switch
    {
        T => new(0f, -0.4f),
        M => new(-0.35f, 0f),
        H => new(0.35f, 0f),
        _ => new(0f, 0.4f),
    };

    private PartyRole? Human => fight.World.Party.FirstHuman;

    private Vector2 At(PartyRole role) => fight.World.Party.Get(role)?.Position.Flat() ?? Vector2.Zero;

    private Vector2? WhereTheHumanIs => Human is { } role ? At(role) : null;

    private void EveryoneKeeps(float from, Func<PartyRole, TfvColour> colour)
    {
        foreach (var role in PartySeats.Light.Roles) walker.Keeps(role, from, () => colour(role));
    }

    private void EveryoneTakes(Func<PartyRole, TfvPuddle?> puddle, float from, float until)
    {
        foreach (var role in PartySeats.Light.Roles) walker.Takes(role, () => puddle(role), from, until);
    }

    private static TfvPuddle OwnPoolInTheMiddle(PartyRole role) => TfvScenario.OwnColour(role) == TfvColour.Light ? TfvPuddle.LightMiddle : TfvPuddle.DarkMiddle;

    private Vector2 Swapped(PartyRole role, IReadOnlyDictionary<PartyRole, Vector2> spots, float within)
    {
        if (Human is not { } human) return spots[role];
        var taken = spots.MinBy(spot => OffTheHumansWay(spot.Value) - (spot.Key == human ? 1f : 0f)).Key;
        return role == taken && OffTheHumansWay(spots[taken]) <= within ? spots[human] : spots[role];
    }

    private (float Time, Vector2 At, Vector2? Way) humanSeen = (float.NegativeInfinity, default, null);

    private Vector2? HumansHeading()
    {
        if (WhereTheHumanIs is not { } at || fight.Now <= humanSeen.Time) return humanSeen.Way;
        var went = at - humanSeen.At;
        return (humanSeen = (fight.Now, at, went.Length() > (fight.Now - humanSeen.Time) * 2f ? Vector2.Normalize(went) : null)).Way;
    }

    private float OffTheHumansWay(Vector2 spot)
    {
        if (WhereTheHumanIs is not { } at) return float.PositiveInfinity;
        if (HumansHeading() is not { } way) return Vector2.Distance(spot, at);
        var along = MathF.Max(0f, Vector2.Dot(spot - at, way));
        return Vector2.Distance(at + way * along, spot) + 0.05f * along;
    }
}
