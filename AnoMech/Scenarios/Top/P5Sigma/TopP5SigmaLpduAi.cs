using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P5Sigma;

public sealed class TopP5SigmaLpduAi : TopP5SigmaAi
{
    public override string Name => "[LPDU] Light PF";
    public override string? Group => "EU";

    private static readonly Sign[] HelloWorldHoldersThenBindsThenAttacks =
        [Sign.Cross, Sign.Triangle, Sign.Bind1, Sign.Bind2, Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4];

    protected override void PlaceSigns(AiManager ai, SimWorld world)
    {
        var signs = new Automarks(world);
        signs.GoUp(39.8f, SignsOnceTheGlitchTethersAreDone, firstWithin: 4f);
        signs.ComeOff(68.2f);
    }

    private IReadOnlyList<(PartyRole, Sign)> SignsOnceTheGlitchTethersAreDone()
        => MarkerMapping().Select(m => (m.Key, m.Value)).OrderBy(m => System.Array.IndexOf(HelloWorldHoldersThenBindsThenAttacks, m.Value)).ToList();
}
