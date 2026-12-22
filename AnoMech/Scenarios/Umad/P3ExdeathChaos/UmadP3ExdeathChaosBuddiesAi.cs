using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Umad.P3ExdeathChaos;

public sealed class UmadP3ExdeathChaosBuddiesAi() : UmadP3ExdeathChaosLpduAi(new GroupStomps())
{
    public override string Name => "Buddies, G1/G2";

    private sealed class GroupStomps : UmadP3ExdeathChaosLpduBlackHoleAi
    {
        protected override bool StompsWest(PartyRole seat) => seat is MainTank or RegenHealer or MeleeDpsA or PhysRangedDps;
        protected override bool SecondOfPair(PartyRole seat) => seat is RegenHealer or ShieldHealer or MeleeDpsA or MeleeDpsB;
    }
}
