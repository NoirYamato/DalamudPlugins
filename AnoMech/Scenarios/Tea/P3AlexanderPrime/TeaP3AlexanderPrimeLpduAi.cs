using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

public partial class TeaP3AlexanderPrimeLpduAi : IScenarioAi<TeaP3AlexanderPrimeState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private TeaP3AlexanderPrimeState state = null!;
    private SimWorld world = null!;
    private TeaP3AlexanderPrime fight = null!;
    private AiManager ai = null!;

    public void Run(TeaP3AlexanderPrimeState s, SimWorld w)
    {
        state = s;
        world = w;
        fight = s.Fight!;
        ai = new AiManager(world);
        anOrbHolderSteppedOut.Clear();
        var parts = state.Parts;
        var startSpots = parts.First switch
        {
            Stasis => EveryoneWaitsSouthOfHimForTheStasis(),
            Inception or Judgment => EveryoneOnTheUptimeLayout(),
            _ => EveryoneOnTheSecondUptimeLayout(),
        };
        world.Events.Add(0f, () => PutEveryoneOn(startSpots));
        if (parts.Plays(Stasis)) TemporalStasisIntoTheFirstHeat(parts.Start(Stasis));
        if (parts.Plays(Inception)) InceptionIntoTheSecondHeat(parts.Start(Inception));
        if (parts.Plays(Wormhole)) WormholeIntoTheEnumerations(parts.Start(Wormhole));
        if (parts.Plays(Judgment)) MegaHolyIntoDivineJudgment(parts.Start(Judgment));
    }

    public void Tick(TeaP3AlexanderPrimeState s, SimWorld w, float delta)
    {
    }

    private static IAiMove EveryoneWaitsSouthOfHimForTheStasis() => Spots(PerRole.All.Select(seat => (seat, TeaP3AlexanderPrimePlan.StartSpot(seat))).ToArray());

    private static IAiMove EveryoneOnTheUptimeLayout() => Spots(PerRole.All.Select(seat => (seat, TeaP3AlexanderPrimePlan.UptimeSpot(seat))).ToArray());

    private bool NobodyPressesFor(PartyRole seat)
    {
        if (world.Party.Get(seat) is not { } member || !ReferenceEquals(member, world.Party.Player)) return true;
        if (world.Party.IsBotDriven(member) && !state.PlayerPressesItsOwnActions) return true;
        return seat.IsTank() && !TankPresses.OnATankJob(member);
    }

    private void PutEveryoneOn(IAiMove spots)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private static void EveryLook(float every, float from, float until, Action<float> schedule)
    {
        for (var look = 0; from + look * every <= until + 0.001f; look++)
            schedule(from + look * every);
    }

    private static IAiMove Nobody() => AiMove.Create().NaturalOrder();

    private static float OnThePartsClock(float start, float onTheFightsClock, TeaP3AlexanderPrimePart part)
        => start + onTheFightsClock - TeaP3AlexanderPrimeParts.FightClock(part);

    private static IAiMove Spots(params (PartyRole Seat, Vector2 Spot)[] spots)
        => AiMove.Create(PerRole.All.Select(role => spots.Where(spot => spot.Seat == role).Select(spot => (Vector2?)spot.Spot).FirstOrDefault()).ToArray())
                 .Assignments(PerRole.All);
}
