using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

public sealed class AaiStaticePartyFinderNaAi : AaiStaticePartyFinderAi
{
    public override string? Group => "NA";

    protected override Vector2 StartsTheStacksMarchAt(PartyRole role) => Geometry.At(Cardinals[role], Geometry.MarchIsLong);
    protected override Vector2 EndsTheStacksMarchAt => Vector2.Zero;
    protected override IReadOnlyList<PartyRole> GoClockwiseOfTheArm => AaiStaticeState.Supports;
}
