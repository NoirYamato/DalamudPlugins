using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

public class TopP4BlueScreenLpduAi : IScenarioAi<TopP4BlueScreenState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float QuickmarchRadius = 13.5f;
    private const float WestNorthernmostBearing = 292.5f;
    private const float RowStepDegrees = 22.5f;
    private const float StepInRadius = 11f;
    private const float OuterStackRadius = 13f;
    private const float OuterStackDegreesFromSouth = 22.5f;
    private const float InnerStackRadius = 11f;
    private const float InnerStackDegreesFromSouth = 20f;
    private const float FinalStepInRadius = 10.5f;
    private const float UptimeRadius = 6f;

    private static readonly PartyRole[] WestNorthToSouth = [MainTank, PhysRangedDps, RegenHealer, MeleeDpsA];
    private static readonly PartyRole[] EastNorthToSouth = [OffTank, CasterDps, ShieldHealer, MeleeDpsB];

    private const float LimitBreakPressAt = 10.5f;
    private const float LimitBreakGivesUpAt = 60.4f;

    private TopP4BlueScreenState state = null!;
    private SimWorld world = null!;

    public void Run(TopP4BlueScreenState s, SimWorld w)
    {
        state = s;
        world = w;
        var ai = new AiManager(world);
        ai.Move(0.1f, () => EveryoneOnTheirRow(UptimeRadius));
        world.Events.Add(LimitBreakPressAt, TheMeleePressesLimitBreak3OnOmega);
        ai.Move(19f, () => EveryoneOnTheirRow(QuickmarchRadius));
        ai.Move(25.2f, () => LightPartiesOnTheirStackSpot(0, OuterStackRadius, OuterStackDegreesFromSouth));
        ai.Move(30.2f, () => EveryoneOnTheirRow(QuickmarchRadius));
        ai.Move(35.42f, () => EveryoneOnTheirRow(StepInRadius));
        ai.Move(36.02f, () => LightPartiesOnTheirStackSpot(1, InnerStackRadius, InnerStackDegreesFromSouth));
        ai.Move(40.31f, () => EveryoneOnTheirRow(QuickmarchRadius));
        ai.Move(45.66f, () => LightPartiesOnTheirStackSpot(2, OuterStackRadius, OuterStackDegreesFromSouth));
        ai.Move(52.25f, () => LightPartiesOnTheirStackSpot(2, FinalStepInRadius, OuterStackDegreesFromSouth));
        ai.Move(56.35f, () => EveryoneOnTheirRow(UptimeRadius));
    }

    private static IAiMove EveryoneOnTheirRow(float radius)
        => AiMove.Create(PerRole.All.Select(role => (Vector2?)OnRing(RowBearing(role), radius)).ToArray())
                 .Assignments(PerRole.All);

    private IAiMove LightPartiesOnTheirStackSpot(int set, float radius, float degreesFromSouth)
        => AiMove.Create(PerRole.All.Select(role => (Vector2?)OnRing(180f + degreesFromSouth * (StandsWest(role, set) ? 1f : -1f), radius)).ToArray())
                 .Assignments(PerRole.All);

    private bool StandsWest(PartyRole role, int set)
    {
        var west = WestNorthToSouth.Contains(role);
        return SouthernmostMarkerAndTheOtherSidesMelee(set) is { } flex && (role == flex.Marker || role == flex.Melee) ? !west : west;
    }

    private (PartyRole Marker, PartyRole Melee)? SouthernmostMarkerAndTheOtherSidesMelee(int set)
    {
        var markers = state.StackTargets(set).List;
        var markedWest = markers.Count(WestNorthToSouth.Contains);
        if (markedWest == 1) return null;
        var markedSide = markedWest == 2 ? WestNorthToSouth : EastNorthToSouth;
        var otherSide = markedWest == 2 ? EastNorthToSouth : WestNorthToSouth;
        return (markers.MaxBy(r => Array.IndexOf(markedSide, r)), otherSide[^1]);
    }

    private void TheMeleePressesLimitBreak3OnOmega()
    {
        var seat = state.LimitBreakSeat;
        if (state.LimitBreaks is not { } limitBreaks || world.Party.Get(seat) is not { } member || !member.IsAlive()) return;
        var job = JobOf(member, seat);
        var fits = PressesAMeleeLimitBreak3(job);
        if (fits && member is SimPlayer && (state.PlayerPressesItsOwnLimitBreaks || APlayersOwnPressIsHeard(member))) return;
        limitBreaks.Press(seat, fits ? job : BotJob(seat), state.Omega, LimitBreakGivesUpAt);
    }

    private bool APlayersOwnPressIsHeard(SimCharacter member) => Natives.UserActions.Enabled && !world.Party.IsBotDriven(member);

    private static uint JobOf(SimCharacter member, PartyRole seat) => member switch
    {
        SimPartyNpc bot => bot.ClassJob,
        SimPlayer => Natives.BattleCharas.LocalPlayer.ClassJob,
        _ => BotJob(seat),
    };

    private static uint BotJob(PartyRole seat) => PartyPresets.Standard[(int)seat].ClassJob;

    private static bool PressesAMeleeLimitBreak3(uint job)
        => TopP6LimitBreaks.KindOf(job) == TopP6LimitBreakKind.Melee && LimitBreakHandler.ActionId(job, TopP6LimitBreaks.Bars) != 0;

    private static float RowBearing(PartyRole role)
    {
        var westRow = Array.IndexOf(WestNorthToSouth, role);
        return westRow >= 0
            ? WestNorthernmostBearing - RowStepDegrees * westRow
            : 360f - WestNorthernmostBearing + RowStepDegrees * Array.IndexOf(EastNorthToSouth, role);
    }

    private static Vector2 OnRing(float bearingDegrees, float radius)
    {
        var radians = bearingDegrees * MathF.PI / 180f;
        return new Vector2(radius * MathF.Sin(radians), -radius * MathF.Cos(radians));
    }
}
