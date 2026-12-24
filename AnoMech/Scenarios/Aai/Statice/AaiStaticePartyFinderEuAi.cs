using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Aai.Statice;

public sealed class AaiStaticePartyFinderEuAi : AaiStaticePartyFinderAi
{
    public override string? Group => "EU";

    protected override Vector2 StartsTheStacksMarchAt(PartyRole role) => new(0f, 5f);
    protected override Vector2 EndsTheStacksMarchAt => new(0f, -7f);
    protected override IReadOnlyList<PartyRole> GoClockwiseOfTheArm => AaiStaticeState.Dps;
}
