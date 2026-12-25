using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Shackles of Greater Sanctity: for a minute the healer's heals and the two DPS's abilities each go off round whoever uses
// them, on everybody else in reach.
internal sealed class TfvShackles
{
    private const float ShownAfter = 3.79f, HoldAfter = 4.39f, HoldFor = 65f;
    private const float AbilitiesReach = 8f, HealingReaches = 21f;
    // From a press to where the action lands, and one player's from one to the next.
    private const float AnAbilityLandsAfter = 0.6f, AHealLandsAfter = 0.7f, NotAgainFor = 2.1f;
    // How often a bot's goes off, and how far beyond its reach everybody else is by then.
    private const float ABotsAbilities = 5.8f, ABotsHeals = 12f, KeepsItOff = 0.5f;

    private readonly TfvFight fight;
    private readonly Dictionary<SimCharacter, float> readyAt = [], botsNextAt = [];

    public TfvShackles(TfvFight fight)
    {
        this.fight = fight;
        fight.Presses.Pressed += Hear;
    }

    public void Play(float bar)
    {
        fight.Bar(bar, () => fight.Eater, ActionId.ShacklesOfGreaterSanctity);
        fight.Clock.Add(bar + ShownAfter, () =>
        {
            foreach (var (role, member) in fight.Living)
                if (ShackleOf(role) is { } shackle) fight.Eater?.CastFromHelper(shackle.Shows, member, animationLock: 0.1f);
        });
        fight.Clock.Add(bar + HoldAfter, () =>
        {
            foreach (var (role, member) in fight.Living)
                if (ShackleOf(role) is { } shackle)
                {
                    member.AddStatus(shackle.Status, HoldFor);
                    botsNextAt[member] = fight.Now + ABotsAbilities * (role == PartyRole.MeleeDpsA ? 0.5f : 1f);
                }
        });
    }

    private static (uint Shows, ushort Status)? ShackleOf(PartyRole role) => role switch
    {
        PartyRole.MainTank => null,
        PartyRole.RegenHealer => (ActionId.ShackleHealing, StatusId.ShackledHealing),
        _ => (ActionId.ShackleAbilities, StatusId.ShackledAbilities),
    };

    private void Hear(TfvPress press)
    {
        if (press.Heals && press.By.HasStatus(StatusId.ShackledHealing)) Uses(press.By, TfvActions.PenitenceOfHealing, AHealLandsAfter);
        if (press.IsAnAbility && press.By.HasStatus(StatusId.ShackledAbilities)) Uses(press.By, TfvActions.PenitenceOfAbilities, AnAbilityLandsAfter);
    }

    private void Uses(SimCharacter by, EnemyAction action, float landsAfter)
    {
        if (fight.Now < readyAt.GetValueOrDefault(by)) return;
        readyAt[by] = fight.Now + NotAgainFor;
        // UNVERIFIED: that it goes off where they are by then and not where they pressed.
        fight.Clock.Add(fight.Now + landsAfter, () => GoesOff(action, by));
    }

    private void GoesOff(EnemyAction action, SimCharacter by)
    {
        if (by.IsAlive()) fight.Eater?.CastFromHelper(action, by, at: by.Placement(), originator: by);
    }

    // The bots' go off too, whenever nobody else is in reach.
    public void Tick()
    {
        foreach (var (role, member) in fight.Living)
        {
            if (fight.World.Party.IsHuman(role) || fight.Now < botsNextAt.GetValueOrDefault(member)) continue;
            var heals = member.HasStatus(StatusId.ShackledHealing);
            if (!heals && !member.HasStatus(StatusId.ShackledAbilities)) continue;
            var reach = (heals ? HealingReaches : AbilitiesReach) + KeepsItOff;
            if (fight.Living.Any(other => other.Member != member && Vector2.Distance(other.Member.Position.Flat(), member.Position.Flat()) < reach)) continue;
            GoesOff(heals ? TfvActions.PenitenceOfHealing : TfvActions.PenitenceOfAbilities, member);
            botsNextAt[member] = fight.Now + (heals ? ABotsHeals : ABotsAbilities);
        }
    }
}
