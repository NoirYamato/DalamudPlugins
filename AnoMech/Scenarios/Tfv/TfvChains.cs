using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Searing Chains: the tank and the healer each chained to one of the other two. Broken by running apart, they bind both ends a
// little later and send a cross out from each.
internal sealed class TfvChains(TfvFight fight)
{
    private const float TethersAfterIcons = 4.02f, StatusLasts = 12f;
    public const float BreaksPast = 20f;
    // The status says twelve seconds, but this is all the time there is. UNVERIFIED: that it kills.
    private const float KillsAfter = 3.6f;
    private const float BindsAfterBreaking = 2.23f, BoundFor = 2f, CrossesAfterBreaking = 3.35f;

    private readonly List<SimTether> chains = [];

    public PartyRole ChainedTo(int time, PartyRole role)
    {
        var withTheTank = fight.State.ChainedToTheTank[time];
        var withTheHealer = withTheTank == PartyRole.MeleeDpsA ? PartyRole.PhysRangedDps : PartyRole.MeleeDpsA;
        return role switch
        {
            PartyRole.MainTank => withTheTank,
            PartyRole.RegenHealer => withTheHealer,
            _ => role == withTheTank ? PartyRole.MainTank : PartyRole.RegenHealer,
        };
    }

    public bool AreUp => chains.Any(chain => chain.IsActive);

    public bool Hold(SimCharacter? member) => chains.Any(chain => chain.IsActive && (chain.A == member || chain.B == member));

    // When the ends of the first chain to break are bound where they stand.
    public float BindsAt { get; private set; } = float.PositiveInfinity;

    public void Play(int time, float icons)
    {
        fight.Clock.Add(icons, () =>
        {
            BindsAt = float.PositiveInfinity;
            foreach (var (_, member) in fight.Living) member.AttachLockonVfx(LockonId.SearingChains);
        });
        foreach (var support in (PartyRole[])[PartyRole.MainTank, PartyRole.RegenHealer])
            fight.Clock.Add(icons + TethersAfterIcons, () => Chain(support, ChainedTo(time, support)));
    }

    private void Chain(PartyRole support, PartyRole partner)
    {
        if (fight.World.Party.Living(support) is not { } one || fight.World.Party.Living(partner) is not { } other) return;
        var chain = fight.World.Tether(one, other, TetherId.SearingChains, StatusLasts, StatusId.SearingChains).BreaksWhen(it => it.StretchGt(BreaksPast));
        chains.Add(chain);
        fight.Clock.Add(fight.Now + KillsAfter, () =>
        {
            if (!chain.IsActive) return;
            foreach (var end in (SimCharacter[])[one, other]) fight.Grief?.CastFromHelper(TfvActions.BurningChains, end, at: end.Placement());
            chain.Despawn();
        });
    }

    public void Hear(TetherEnded ended)
    {
        if (!chains.Remove(ended.Tether) || ended.Reason != TetherEndReason.Stretched) return;
        BindsAt = MathF.Min(BindsAt, fight.Now + BindsAfterBreaking);
        foreach (var end in (SimCharacter?[])[ended.Tether.A, ended.Tether.B])
        {
            if (end is not { } member) continue;
            fight.Clock.Add(fight.Now + BindsAfterBreaking, () =>
            {
                if (member.IsAlive()) fight.Binds.Hold(member, BoundFor);
            });
            fight.Clock.Add(fight.Now + CrossesAfterBreaking, () =>
            {
                if (member.IsAlive()) fight.Grief?.CastFromHelper(TfvActions.SearingCross, at: TfvFight.FacingSouth(member.Position.Flat()));
            });
        }
    }
}
