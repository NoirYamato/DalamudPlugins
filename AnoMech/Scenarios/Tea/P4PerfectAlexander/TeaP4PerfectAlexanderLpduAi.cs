using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

public partial class TeaP4PerfectAlexanderLpduAi : IScenarioAi<TeaP4PerfectAlexanderState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private TeaP4PerfectAlexanderState state = null!;
    private SimWorld world = null!;
    private TeaP4PerfectAlexander fight = null!;
    private AiManager ai = null!;

    public void Run(TeaP4PerfectAlexanderState s, SimWorld w)
    {
        state = s;
        world = w;
        fight = s.Fight!;
        ai = new AiManager(world);
        ForgetTheFinalWordPart();
        ForgetTheBetaPart();
        var parts = state.Parts;
        StartOnTheUptimeLayout();
        if (parts.First is Beta) TheMainTankStillCarriesPunishmentsVulnerability();
        if (parts.Plays(FinalWord)) TheFinalWordIntoOpticalSight(parts.Start(FinalWord));
        if (parts.Plays(Alpha)) FateCalibrationAlphaIntoTheFirstBusters(parts.Start(Alpha));
        if (parts.Plays(Beta)) FateCalibrationBetaIntoTheReturn(parts.Start(Beta));
        if (parts.Plays(Judgment)) TheBustersAndBothJudgments(parts.Start(Judgment));
        if (parts.Plays(Prison)) EachIntoItsJailAsItLights(parts.Start(Prison));
    }

    public void Tick(TeaP4PerfectAlexanderState s, SimWorld w, float delta)
    {
    }

    private void StartOnTheUptimeLayout() => world.Events.Add(0f, () => PutEveryoneOn(EveryoneOnTheUptimeLayout()));

    private void TheMainTankStillCarriesPunishmentsVulnerability()
        => world.Events.Add(0f, () =>
        {
            if (world.Party.Get(MainTank) is { } mainTank) fight.Busters.LeftFromAPunishmentCast(mainTank, AlphasPunishmentBarBeganBeforeBeta());
        });

    private static float AlphasPunishmentBarBeganBeforeBeta()
        => TeaP4PerfectAlexanderParts.FightClock(Beta) - TeaP4PerfectAlexanderParts.FightClock(Alpha) - 61.83f;

    internal static IAiMove EveryoneOnTheUptimeLayout()
        => Spots(
            (MainTank, new(-0.2f, -10.3f)), (OffTank, new(8.2f, -1.2f)), (RegenHealer, new(0.6f, 3.9f)), (ShieldHealer, new(2.1f, 7.8f)),
            (MeleeDpsA, new(-3.1f, 3.1f)), (MeleeDpsB, new(3.8f, 3.1f)), (PhysRangedDps, new(5.6f, 5.6f)), (CasterDps, new(-3.4f, 7.1f)));

    private bool NobodyPressesFor(PartyRole seat)
    {
        if (world.Party.Get(seat) is not { } member || !ReferenceEquals(member, world.Party.Player)) return true;
        if (world.Party.IsBotDriven(member) && !state.PlayerPressesItsOwnActions) return true;
        return seat.IsTank() && !TankPresses.OnATankJob(member);
    }

    private bool IsABot(PartyRole seat) => world.Party.Get(seat) is { } member && world.Party.IsBotDriven(member);

    private void PutEveryoneOn(IAiMove spots)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(OnTheFloor(spot), 0f).Face(Vector3.Zero));
        }
    }

    private static void EveryLook(float every, float from, float until, Action<float> schedule)
    {
        for (var look = 0; from + look * every <= until + 0.001f; look++)
            schedule(from + look * every);
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static Vector3 OnTheFloor(Vector2 spot) => new(spot.X, 0f, spot.Y);

    private static IAiMove Nobody() => AiMove.Create().NaturalOrder();

    private static IAiMove Spots(params (PartyRole Seat, Vector2 Spot)[] spots)
        => AiMove.Create(PerRole.All.Select(role => spots.Where(spot => spot.Seat == role).Select(spot => (Vector2?)spot.Spot).FirstOrDefault()).ToArray())
                 .Assignments(PerRole.All);
}
