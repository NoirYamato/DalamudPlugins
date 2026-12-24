using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Shishio;

public sealed class AmrShishioPartyFinderEuAi : AmrShishioPartyFinderAi
{
    public override string? Group => "EU";

    protected override (float Turned, float Out) WailSpread(PartyRole role) => role switch
    {
        PartyRole.MainTank => (0f, 3.5f),
        PartyRole.MeleeDpsA => (37f, 10.7f),
        PartyRole.PhysRangedDps => (-37f, 10.7f),
        _ => (0f, 15f),
    };

    protected override float WailStack(PartyRole role) => role is PartyRole.MeleeDpsA or PartyRole.PhysRangedDps ? 35f : -35f;

    protected override float FixedSpread(PartyRole role) => role switch
    {
        PartyRole.MainTank => 45f,
        PartyRole.MeleeDpsA => 225f,
        PartyRole.PhysRangedDps => 135f,
        _ => 315f,
    };

    protected override float FixedStack(PartyRole role) => role is PartyRole.MeleeDpsA or PartyRole.PhysRangedDps ? 180f : 0f;
}
