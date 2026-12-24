using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Aai.Lala;

public sealed class AaiLalaPartyFinderEuAi : AaiLalaPartyFinderAi
{
    public override string? Group => "EU";

    protected override PartyRole[] NearTheGolems => [PartyRole.MeleeDpsA, PartyRole.RegenHealer];
    protected override bool FirstPairSpreadsByItsBlueTiles => false;
}
