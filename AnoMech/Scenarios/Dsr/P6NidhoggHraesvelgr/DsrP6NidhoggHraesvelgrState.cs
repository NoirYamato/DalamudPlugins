using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Dsr.P6WrothFlames;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

public enum DsrP6Breath { Fire, Ice }
public enum DsrP6Glow { Both, Nidhogg, Hraesvelgr }
public enum DsrP6HealthLead { None, Nidhogg, Hraesvelgr }
public enum DsrP6Half { North, South }
public enum DsrP6Side { West, East }
public enum DsrP6Plumes { Near, Far }
public enum DsrP6Band { HotTail, HotWing }
public enum DsrP6Lane { West, Centre, East }

// One run's rolls. What comes twice in the phase rolls anew each time and is read by its turn, 0 or 1. Wroth Flames rolls
// as upstream's drill does, from a fork of its own.
public sealed class DsrP6NidhoggHraesvelgrState
{
    // LPDU's orders by job for the first Mortal Vow a tank takes and for the plume nearer the middle line.
    private static readonly JobId[] FirstVowOrder = [JobId.Warrior, JobId.Gunbreaker, JobId.Paladin, JobId.DarkKnight];
    private static readonly JobId[] MiddlePlumeOrder = [JobId.Gunbreaker, JobId.DarkKnight, JobId.Paladin, JobId.Warrior];

    public DsrP6NidhoggHraesvelgrPart StartsWith { get; }
    public float StartsAt => DsrP6NidhoggHraesvelgrParts.FightClock(StartsWith);
    public float EndsAt { get; }

    public IReadOnlyList<DsrP6Glow> Glow { get; }
    // The six non-tanks', three of each.
    public IReadOnlyList<IReadOnlyDictionary<PartyRole, DsrP6Breath>> Tethers { get; }

    public PartyRole FirstMortalVow { get; }
    // Who takes each pass by LPDU's order: a tank, the other, a melee who hasn't had it, the caster.
    public IReadOnlyList<PartyRole> VowTakers { get; }
    // The tank who takes the plume by the middle line in both Hallowed Wings.
    public PartyRole MiddlePlume { get; }

    public IReadOnlyList<PartyRole> NidhoggStack { get; }
    public IReadOnlyList<DsrP6HealthLead> HealthLead { get; }

    public IReadOnlyList<DsrP6Half> Wing { get; }
    public IReadOnlyList<DsrP6Plumes> Plumes { get; }
    public DsrP6Side NidhoggDives { get; }
    public DsrP6Half NidhoggDivesFrom { get; }

    public DsrP6WrothFlamesState WrothFlames { get; }
    public IReadOnlyList<DsrP6Band> Band { get; }

    public DsrP6Side NidhoggDivesLast { get; }

    // The run's dragons and whoever carries Mortal Vow, or passed it on dying, which the strat reads; the scenario sets
    // them.
    internal SimEnemy? Nidhogg { get; set; }
    internal SimEnemy? Hraesvelgr { get; set; }
    internal SimCharacter? VowHolder { get; set; }

    public DsrP6NidhoggHraesvelgrState(Rng rng, SimParty party, DsrP6NidhoggHraesvelgrStateOverrides overrides)
    {
        StartsWith = overrides.StartsWith;
        EndsAt = overrides.Parts is { } parts ? DsrP6NidhoggHraesvelgrParts.EndsAt(parts.Last) : float.PositiveInfinity;

        Glow = [rng.NextValue(overrides.FirstGlow), rng.NextValue(overrides.SecondGlow)];
        Tethers =
        [
            Deal(rng.Fork("dsr-p6-first-tethers"), overrides.FirstTether.Resolve(party.PlayerRole)),
            Deal(rng.Fork("dsr-p6-second-tethers"), overrides.SecondTether.Resolve(party.PlayerRole)),
        ];

        var vow = rng.NextDpsRole();
        FirstMortalVow = overrides.FirstMortalVow is { } picked && picked.IsDps() ? picked : vow;
        var firstTank = FirstBy(FirstVowOrder, party, PartyRole.MainTank);
        VowTakers =
        [
            firstTank, DsrLpdu.RolePartner(firstTank),
            FirstMortalVow == PartyRole.MeleeDpsA ? PartyRole.MeleeDpsB : PartyRole.MeleeDpsA, PartyRole.CasterDps,
        ];
        MiddlePlume = FirstBy(MiddlePlumeOrder, party, PartyRole.OffTank);

        NidhoggStack = [Healer(rng, overrides.FirstNidhoggStack), Healer(rng, overrides.SecondNidhoggStack)];
        HealthLead = [rng.NextValue(overrides.FirstHealthLead), rng.NextValue(overrides.SecondHealthLead)];

        Wing = [rng.NextValue(overrides.FirstWing), rng.NextValue(overrides.SecondWing)];
        Plumes = [rng.NextValue(overrides.FirstPlumes), rng.NextValue(overrides.SecondPlumes)];
        NidhoggDives = rng.NextValue(overrides.NidhoggDives);
        NidhoggDivesFrom = rng.NextValue(overrides.NidhoggDivesFrom);

        WrothFlames = new DsrP6WrothFlamesState(rng.Fork("dsr-p6-wroth-flames"), party.PlayerRole, overrides.WrothFlames(FirstMortalVow));
        Band = [WrothFlames.HotWing ? DsrP6Band.HotWing : DsrP6Band.HotTail, rng.NextValue(overrides.SecondBand)];

        NidhoggDivesLast = rng.NextValue(overrides.NidhoggDivesLast);
    }

    private static PartyRole Healer(Rng rng, PartyRole? picked)
    {
        var rolled = rng.NextHealerRole();
        return picked?.IsHealer() == true ? picked.Value : rolled;
    }

    private static IReadOnlyDictionary<PartyRole, DsrP6Breath> Deal(Rng rng, IReadOnlyList<(PartyRole Role, DsrP6Breath Breath)> picked)
    {
        var pool = Enumerable.Repeat(DsrP6Breath.Fire, 3).Concat(Enumerable.Repeat(DsrP6Breath.Ice, 3)).ToList();
        var dealt = new Dictionary<PartyRole, DsrP6Breath>();
        foreach (var (role, breath) in picked)
            if (!role.IsTank() && pool.Remove(breath)) dealt[role] = breath;
        var open = PerRole.All.Where(role => !role.IsTank() && !dealt.ContainsKey(role));
        foreach (var (role, breath) in open.Zip(rng.Shuffle(pool))) dealt[role] = breath;
        return dealt;
    }

    private static PartyRole FirstBy(JobId[] order, SimParty party, PartyRole otherwise)
    {
        var other = DsrLpdu.RolePartner(otherwise);
        return Place(other) < Place(otherwise) ? other : otherwise;

        int Place(PartyRole tank)
            => party.Get(tank) is ISimPartyMember member && Array.IndexOf(order, (JobId)member.ClassJob) is >= 0 and var place ? place : order.Length;
    }
}
