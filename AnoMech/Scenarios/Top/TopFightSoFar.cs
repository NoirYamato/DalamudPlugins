using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP3Constants;
using static AnoMech.Scenarios.Top.TopP4Constants;

namespace AnoMech.Scenarios.Top;

// The phases before a later start, as `FightSoFar` shows them.
internal static class TopFightSoFar
{
    public static PhaseBefore Omega { get; } = new(TopP1Constants.OmegaBase);

    public static PhaseBefore OmegaMAndF { get; } = new(BNpcBaseId.OmegaM, BNpcBaseId.OmegaF);

    // Omega Reconfigured's phase and then Blue Screen's: three rounds of Wave Cannon, with the rings of two Wave Repeaters
    // twice, and the Blue Screen.
    public static PhaseBefore[] ThroughTheBlueScreen { get; } =
    [
        Omega,
        OmegaMAndF,
        new(OmegaP3) { Leaving = Leaving.Stays },
        new(OmegaP3)
        {
            Acts =
            [
                .. Acts.Bar(P4ActionId.WaveCannonCast), Beams, BeamsAgain,
                .. Rings, Beams, BeamsAgain,
                Beams, .. Rings, BeamsAgain,
                .. Acts.Bar(P4ActionId.BlueScreen), Acts.Performs(P4ActionId.BlueScreenHit),
            ],
        },
    ];

    private static Act Beams => Acts.Performs(P4ActionId.WaveCannonBeam);
    private static Act BeamsAgain => Acts.Performs(P4ActionId.WaveCannonRepeat);

    private static Act[] Rings =>
    [
        .. Acts.Bar(P3ActionId.WaveRepeater),
        Acts.Performs(P3ActionId.WaveRepeater, P3ActionId.WaveRepeaterRing2, P3ActionId.WaveRepeaterRing3, P3ActionId.WaveRepeaterRing4),
    ];

    // The eye is there from the pull to the end.
    public static FightSoFar After(SimWorld world, params PhaseBefore[] phases) => new(world, phases) { Throughout = BNpcBaseId.OpticalUnit };
}
