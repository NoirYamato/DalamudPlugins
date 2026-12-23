using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5Constants;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// What he, his knights and his dragons say. His two shouts as he takes to the air are voiced by the Heavens' own
// scenarios, and what he says as he yields comes with it.
public sealed partial class DsrP5KingThordanScenario
{
    private static readonly (float At, uint Yell, uint Speaker)[] YellsAt =
    [
        (3.87f, P5Yell.MyReignBegins, BNpcNameId.KingThordan),
        (4.68f, P5Yell.WhatIsThyBidding, BNpcNameId.Darkscale),
        (4.68f, P5Yell.InTheNameOfKingThordan, BNpcNameId.Vidofnir),
        (4.68f, P5Yell.GloryBeToTheFury, BNpcNameId.Vedrfolnir),
        (20.45f, P5Yell.ToMe, BNpcNameId.KingThordan),
        (29.52f, P5Yell.ThePowerIsMine, BNpcNameId.KingThordan),
        (33.32f, P5Yell.NoneShallEscape, BNpcNameId.SerIgnasse),
        (33.32f, P5Yell.YouAreMine, BNpcNameId.SerVellguine),
        (46.82f, P5Yell.IntoAsh, BNpcNameId.SerCharibert),
        (48.92f, P5Yell.BloodAndSteel, BNpcNameId.SerGrinnaux),
        (81.81f, P5Yell.ToMe, BNpcNameId.KingThordan),
        (89.81f, P5Yell.TheGloryIsMine, BNpcNameId.KingThordan),
        (100.05f, P5Yell.YouDefy, BNpcNameId.SerZephirin),
        (103.09f, P5Yell.Yah, BNpcNameId.SerGuerrique),
        (109.18f, P5Yell.FilthyRats, BNpcNameId.SerCharibert),
        (115.31f, P5Yell.BegonePests, BNpcNameId.SerGrinnaux),
        (115.35f, P5Yell.HeavensRainDeath, BNpcNameId.SerNoudenet),
        (120.45f, P5Yell.BegoneWithYou, BNpcNameId.SerCharibert),
    ];

    private void Lines()
    {
        foreach (var (at, yell, speaker) in YellsAt)
            if (at < EndOf(state.EndsWith))
                clock.Add(at, () => Yell(yell, speaker));
    }

    private static void Yell(uint yell, uint speaker) => NpcYells.Say(yell, speaker, NameOf(speaker));

    private static string NameOf(uint speaker) => speaker switch
    {
        BNpcNameId.Darkscale => "Darkscale",
        BNpcNameId.Vidofnir => "Vidofnir",
        BNpcNameId.Vedrfolnir => "Vedrfolnir",
        BNpcNameId.SerIgnasse => "Ser Ignasse",
        BNpcNameId.SerVellguine => "Ser Vellguine",
        BNpcNameId.SerCharibert => "Ser Charibert",
        BNpcNameId.SerGrinnaux => "Ser Grinnaux",
        BNpcNameId.SerZephirin => "Ser Zephirin",
        BNpcNameId.SerGuerrique => "Ser Guerrique",
        BNpcNameId.SerNoudenet => "Ser Noudenet",
        _ => "King Thordan",
    };
}
