using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Amt.Pari;

public sealed class AmtPariBraindeadAi : AmtPariPartyFinderAi
{
    public override string Name => "Party finder, Braindead";

    protected override IReadOnlyList<Walk> WalksPastTheStains =>
    [
        AllTo(188.0f, 0f, -18.3f), AllTo(192.63f, 8.5f, -9f), AllTo(194.2f, 18.6f, 0f), AllTo(197.65f, 8.5f, 8.5f),
        AllTo(199.8f, 0f, 18.3f), AllTo(202.65f, -8.5f, 8.5f), AllTo(204.7f, -18.6f, 0f), AllTo(207.66f, 0f, 0f),
    ];

    private Walk AllTo(float at, float x, float z) => new(at, _ => new Vector2(x, z) * State.Stains.Way());

    protected override IAiMove ApartWithTheChains() => AroundTheHuman(role => 19.2f * role switch
    {
        MainTank => new Vector2(-1f, -1f),
        PhysRangedDps => new Vector2(1f, -1f),
        RegenHealer => new Vector2(-1f, 1f),
        _ => new Vector2(1f, 1f),
    }, TheChainsBreak);
}
