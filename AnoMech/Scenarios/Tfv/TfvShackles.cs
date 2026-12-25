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

    private readonly TfvFight fight;

    public TfvShackles(TfvFight fight)
    {
        this.fight = fight;
        fight.Presses.Pressed += Hear;
    }

    public void Play(float bar)
    {
        fight.Bar(bar, fight.Eater, ActionId.ShacklesOfGreaterSanctity);
        fight.Clock.Add(bar + ShownAfter, () =>
        {
            foreach (var (role, member) in fight.Living)
                if (ShackleOf(role) is { } shackle) fight.Eater?.CastFromHelper(shackle.Shows, member, animationLock: 0.1f);
        });
        fight.Clock.Add(bar + HoldAfter, () =>
        {
            foreach (var (role, member) in fight.Living)
                if (ShackleOf(role) is { } shackle) member.AddStatus(shackle.Status, HoldFor);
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
        if (press.Heals && press.By.HasStatus(StatusId.ShackledHealing)) GoesOff(TfvActions.PenitenceOfHealing, press.By);
        if (press.IsAnAbility && press.By.HasStatus(StatusId.ShackledAbilities)) GoesOff(TfvActions.PenitenceOfAbilities, press.By);
    }

    private void GoesOff(EnemyAction action, SimCharacter by) => fight.Eater?.CastFromHelper(action, by, at: by.Placement(), originator: by);
}
