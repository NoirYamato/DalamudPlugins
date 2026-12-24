using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Amr.Moko;

public sealed class AmrMokoNaPartyFinderAi : AmrMokoPartyFinderAi
{
    public override string? Group => "NA";

    protected override Vector2 SafeWall(AmrTwins twins, PartyRole role)
    {
        var tethered = twins.Shadows.Single(twin => twin.On == role || !IsTethered(twins, role) && GoesWith(twins, twin.On) == role);
        var byTheirShadow = new Vector2(MathF.Sign(tethered.Stands.X), 0f);
        return twins.Claws == AmrClaws.NorthAndSouth ? byTheirShadow : new Vector2(0f, byTheirShadow.X);
    }

    private static PartyRole GoesWith(AmrTwins twins, PartyRole tethered)
    {
        var half = Supports.Contains(tethered) ? Supports : Dps;
        var theirOwn = half.Single(role => role != tethered);
        if (!IsTethered(twins, theirOwn)) return theirOwn;
        return tethered switch
        {
            PartyRole.MainTank => PartyRole.PhysRangedDps,
            PartyRole.RegenHealer => PartyRole.MeleeDpsA,
            PartyRole.MeleeDpsA => PartyRole.RegenHealer,
            _ => PartyRole.MainTank,
        };
    }

    protected override Vector2 SupportsWall(AmrArcher blue) => MathF.Abs(blue.Stands.X) > MathF.Abs(blue.Stands.Y)
        ? new Vector2(0f, -MathF.Sign(blue.Stands.Y))
        : new Vector2(-MathF.Sign(blue.Stands.X), 0f);
}
