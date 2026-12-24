using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Aai.Lala;

public sealed class AaiLalaPartyFinderNaAi : AaiLalaPartyFinderAi
{
    public override string? Group => "NA";

    protected override PartyRole[] NearTheGolems => [PartyRole.MainTank, PartyRole.PhysRangedDps];
    protected override bool FirstPairSpreadsByItsBlueTiles => true;
}
