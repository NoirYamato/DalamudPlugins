using System;
using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Top;

namespace AnoMech.Scenarios.Dsr.IntermissionRewind;

// What one run of the rewind settled as it began. The fight rolls nothing here: who baits, and which tank presses, is the
// party's own choice.
public sealed class DsrRewindState
{
    // LPDU's list of whose limit break 3 goes first.
    private static readonly IReadOnlyList<JobId> PressesFirst = [JobId.Warrior, JobId.DarkKnight, JobId.Paladin, JobId.Gunbreaker];

    public DsrRewindPart StartsWith { get; }
    public float StartsAt { get; }
    public PartyRole LimitBreakTank { get; }
    public DsrRewindSide GroupOneBaits { get; }

    internal bool PlayerPressesItsOwnLimitBreak { get; }
    internal TopP6LimitBreaks? LimitBreaks { get; set; }

    // `jobOf` gives the job each tank plays.
    public DsrRewindState(PartyRole playerRole, Func<PartyRole, uint> jobOf, DsrRewindStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = DsrRewindParts.FightClock(StartsWith);
        var first = Place(jobOf(PartyRole.OffTank)) < Place(jobOf(PartyRole.MainTank)) ? PartyRole.OffTank : PartyRole.MainTank;
        LimitBreakTank = overrides.LimitBreak switch
        {
            DsrRewindTank.MainTank => PartyRole.MainTank,
            DsrRewindTank.OffTank => PartyRole.OffTank,
            DsrRewindTank.You when playerRole.IsTank() => playerRole,
            _ => first,
        };
        GroupOneBaits = overrides.GroupOneBaits ?? DsrRewindSide.East;
        PlayerPressesItsOwnLimitBreak = overrides.PlayerPressesItsOwnLimitBreak;
    }

    private static int Place(uint job)
    {
        for (var place = 0; place < PressesFirst.Count; place++)
            if ((uint)PressesFirst[place] == job) return place;
        return PressesFirst.Count;
    }
}
