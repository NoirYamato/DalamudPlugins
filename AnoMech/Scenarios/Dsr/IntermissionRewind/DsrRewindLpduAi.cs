using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top;
using static AnoMech.Scenarios.Dsr.IntermissionRewind.DsrRewindConstants;

namespace AnoMech.Scenarios.Dsr.IntermissionRewind;

public sealed class DsrRewindLpduAi : IScenarioAi<DsrRewindState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    public const float PressesAt = 25.25f;

    private const float TheTanksPuddlesAreDown = 54.2f;

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> AfterTheCutscene = new Dictionary<PartyRole, Vector2>
    {
        [PartyRole.MainTank] = new(-18.5f, 18.5f),
        [PartyRole.OffTank] = new(-19.5f, 17f),
        [PartyRole.RegenHealer] = new(-20.5f, 20.5f),
        [PartyRole.ShieldHealer] = new(-21f, 18.5f),
        [PartyRole.MeleeDpsA] = new(-17f, 19.5f),
        [PartyRole.MeleeDpsB] = new(-18f, 20.5f),
        [PartyRole.PhysRangedDps] = new(-19.5f, 19.5f),
        [PartyRole.CasterDps] = new(-20.5f, 16.5f),
    };

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> OnTheSpear = new Dictionary<PartyRole, Vector2>
    {
        [PartyRole.MainTank] = new(-1.4f, 2.2f),
        [PartyRole.OffTank] = new(0.4f, 3.2f),
        [PartyRole.RegenHealer] = new(-8.2f, -4.6f),
        [PartyRole.ShieldHealer] = new(-8.2f, -2.6f),
        [PartyRole.MeleeDpsA] = new(-2f, -0.6f),
        [PartyRole.MeleeDpsB] = new(-0.8f, -2.4f),
        [PartyRole.PhysRangedDps] = new(-6.6f, -3.4f),
        [PartyRole.CasterDps] = new(-6.6f, -5.4f),
    };

    private DsrRewindState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;

    public void Run(DsrRewindState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(world), clock);

        moves.Before(-1f, () => AiMove.BySeat(role => AfterTheCutscene[role]));
        world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));
        moves.Move(13.6f, () => AiMove.BySeat(_ => DsrBrightwingsLpdu.Waits), jitter: 0.5f);
        clock.Add(PressesAt, PressTheLimitBreak);
        new DsrBrightwingsLpdu(world, moves) { GroupOneGoesWest = state.GroupOneBaits == DsrRewindSide.West, TheLastPairStays = true }.Play(At.PlanarPrison);
        moves.Move(TheTanksPuddlesAreDown, () => AiMove.BySeat(role => role.IsTank() ? OnTheSpear[role] : null), jitter: 0.2f);
        moves.Move(At.CharibertLeaves, () => AiMove.BySeat(role => role.IsTank() ? null : OnTheSpear[role]), jitter: 0.4f);
    }

    private void PressTheLimitBreak()
    {
        var seat = IsUp(state.LimitBreakTank) ? state.LimitBreakTank : DsrLpdu.RolePartner(state.LimitBreakTank);
        if (!IsUp(seat) || world.Party.Get(seat) is not { } member) return;
        var job = (uint)((ISimPartyMember)member).ClassJob;
        var itsOwn = DsrRewindScenario.PlaysATank(job);
        if (itsOwn && member is SimPlayer && (state.PlayerPressesItsOwnLimitBreak || !world.Party.IsBotDriven(member))) return;
        state.LimitBreaks?.Press(seat, itsOwn ? job : PartyPresets.Standard[(int)seat].ClassJob, until: clock.RunTime(At.PlanarPrison + DsrHaurchefant.StruckAt));
    }

    private bool IsUp(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive();
}
