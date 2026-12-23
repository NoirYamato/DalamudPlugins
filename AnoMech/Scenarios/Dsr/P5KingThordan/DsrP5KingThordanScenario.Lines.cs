using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5Constants;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// What he, his knights and his dragons say. His two shouts as he takes to the air are voiced by the Heavens' own
// scenarios, and what he says as he yields comes with it.
public sealed partial class DsrP5KingThordanScenario
{
    private static readonly (float At, uint Yell, DsrActor Speaker)[] YellsAt =
    [
        (3.87f, P5Yell.MyReignBegins, DsrKnights.KingThordanP5),
        (4.68f, P5Yell.WhatIsThyBidding, DsrKnights.Darkscale),
        (4.68f, P5Yell.InTheNameOfKingThordan, DsrKnights.Vidofnir),
        (4.68f, P5Yell.GloryBeToTheFury, DsrKnights.Vedrfolnir),
        (20.45f, P5Yell.ToMe, DsrKnights.KingThordanP5),
        (29.52f, P5Yell.ThePowerIsMine, DsrKnights.KingThordanP5),
        (33.32f, P5Yell.NoneShallEscape, DsrKnights.Ignasse),
        (33.32f, P5Yell.YouAreMine, DsrKnights.Vellguine),
        (46.82f, KnightYell.IntoAsh, DsrKnights.Charibert),
        (48.92f, P5Yell.BloodAndSteel, DsrKnights.Grinnaux),
        (81.81f, P5Yell.ToMe, DsrKnights.KingThordanP5),
        (89.81f, P5Yell.TheGloryIsMine, DsrKnights.KingThordanP5),
        (100.05f, P5Yell.YouDefy, DsrKnights.Zephirin),
        (103.09f, KnightYell.Yah, DsrKnights.Guerrique),
        (109.18f, KnightYell.FilthyRats, DsrKnights.Charibert),
        (115.31f, P5Yell.BegonePests, DsrKnights.Grinnaux),
        (115.35f, KnightYell.HeavensRainDeath, DsrKnights.Noudenet),
        (120.45f, KnightYell.BegoneWithYou, DsrKnights.Charibert),
    ];

    private void Lines()
    {
        foreach (var (at, yell, speaker) in YellsAt)
            if (at < EndOf(state.EndsWith))
                clock.Add(at, () => speaker.Says(yell));
    }
}
