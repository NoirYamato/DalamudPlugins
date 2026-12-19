using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Top.P5RunDynamis;

// Who takes each of the phase's four Solar Rays, by the tanks' jobs, as LPDU's TOP mitigation sheet hands them out: two
// rays are taken whole, both hits, by one tank under its invulnerability, and the other two are swapped, the second hit
// going to the other tank by its Provoke. With a paladin, the paladin (the off tank's, of two) takes the first ray under
// Hallowed Ground, and the other tank the second if it is a gunbreaker, the third otherwise; with none, the lower of the
// two by warrior, dark knight, gunbreaker takes the second (the off tank, of two of one job) and the other the third. A
// seat whose job has no invulnerability (a human on another job, through the Role setting) counts as its bot's job, and
// the run presses for it.
public sealed class TopP5RunDynamisTankPlan
{
    public const int Rays = 4;

    private readonly PartyRole?[] invulnerable = new PartyRole?[Rays];
    private readonly PartyRole[] firstHit = new PartyRole[Rays];
    private readonly PartyRole[] secondHit = new PartyRole[Rays];
    private readonly Dictionary<PartyRole, JobId> jobs = new();
    private readonly HashSet<PartyRole> stoodIn = [];

    public TopP5RunDynamisTankPlan(JobId mainTank, JobId offTank)
    {
        jobs[MainTank] = Seated(MainTank, mainTank);
        jobs[OffTank] = Seated(OffTank, offTank);

        if (jobs[OffTank] == JobId.Paladin || jobs[MainTank] == JobId.Paladin)
        {
            var paladin = jobs[OffTank] == JobId.Paladin ? OffTank : MainTank;
            invulnerable[0] = paladin;
            invulnerable[jobs[Other(paladin)] == JobId.Gunbreaker ? 1 : 2] = Other(paladin);
        }
        else
        {
            var (lower, higher) = Rank(jobs[MainTank]) <= Rank(jobs[OffTank]) ? (OffTank, MainTank) : (MainTank, OffTank);
            invulnerable[1] = lower;
            invulnerable[2] = higher;
        }

        var holder = MainTank;
        for (var ray = 0; ray < Rays; ray++)
        {
            firstHit[ray] = invulnerable[ray] ?? holder;
            secondHit[ray] = invulnerable[ray] ?? Other(holder);
            holder = secondHit[ray];
        }
    }

    public static TopP5RunDynamisTankPlan For(SimParty party) => new(JobAt(party, MainTank), JobAt(party, OffTank));

    // The job the plan seats there: the seat's own, or its bot's when its own has no invulnerability.
    public JobId JobOf(PartyRole seat) => jobs[seat];

    // Whether the seat's player has no invulnerability of its own, so the run presses its Provokes and invulnerability.
    public bool StandsIn(PartyRole seat) => stoodIn.Contains(seat);

    // The tank that takes the ray's both hits under its invulnerability, or null for a ray the tanks swap.
    public PartyRole? InvulnerableAt(int ray) => invulnerable[ray];

    public PartyRole FirstHitAt(int ray) => firstHit[ray];

    public PartyRole SecondHitAt(int ray) => secondHit[ray];

    private JobId Seated(PartyRole seat, JobId job)
    {
        if (TankPresses.HasAnInvulnerability((uint)job)) return job;
        stoodIn.Add(seat);
        return BotJob(seat);
    }

    private static PartyRole Other(PartyRole tank) => tank == MainTank ? OffTank : MainTank;

    private static int Rank(JobId job) => job switch
    {
        JobId.Warrior => 0,
        JobId.DarkKnight => 1,
        _ => 2,
    };

    private static JobId JobAt(SimParty party, PartyRole seat) => party.Get(seat) switch
    {
        SimPartyNpc bot => (JobId)bot.ClassJob,
        SimPlayer => (JobId)Natives.BattleCharas.LocalPlayer.ClassJob,
        _ => BotJob(seat),
    };

    private static JobId BotJob(PartyRole seat) => (JobId)PartyPresets.Standard[(int)seat].ClassJob;
}
