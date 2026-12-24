using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P4Eyes;
using AnoMech.Scenarios.Dsr.P5KingThordan;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using AnoMech.Scenarios.Dsr.P7DragonKing;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr;

// The phases before a later start, as `FightSoFar` shows them.
internal static class DsrFightSoFar
{
    private const uint Shockwave = 0x71E4;
    // DirectorCheckpoint's step once the dragons have fallen.
    private const uint TheDragonKingsStep = 0x46;

    public static PhaseBefore[] ThroughTheKing { get; } = [new(DsrKnights.KingThordan.BNpcBaseId) { Leaving = Leaving.Dies }];

    public static PhaseBefore[] ThroughTheEyes { get; } =
    [
        .. ThroughTheKing,
        new(DsrActors.Nidhogg.BNpcBaseId),
        new(DsrP4Constants.P4BNpcBaseId.LeftEye, DsrP4Constants.P4BNpcBaseId.RightEye, DsrP4Constants.NidhoggRisen.BNpcBaseId),
    ];

    public static PhaseBefore[] ThroughTheSpear { get; } = [.. ThroughTheEyes, new(DsrHaurchefant.SpearBNpcBaseId)];

    public static PhaseBefore[] ThroughTheKingsSecond { get; } = [.. ThroughTheSpear, new(BNpcBaseId.KingThordanP5) { Acts = [Acts.Performs(DsrP5Constants.P5ActionId.Yields)] }];

    // The dragons as far as Wroth Flames, and then what goes before the Dragon King.
    public static PhaseBefore[] ThroughTheDragons(SimWorld world) =>
    [
        .. ThroughTheKingsSecond,
        new(BNpcBaseId.NidhoggP6, BNpcBaseId.HraesvelgrP6)
        {
            Acts =
            [
                .. Acts.Bar(DsrP6Constants.P6ActionId.DreadWyrmsbreath),
                Acts.Performs(DsrP6Constants.P6ActionId.SwirlingBlizzard, DsrP6Constants.P6ActionId.FlameBreath),
                Acts.Performs(DsrP6Constants.P6ActionId.MortalVow),
                .. Acts.Bar(DsrP6Constants.P6ActionId.NidhoggAkhAfah),
                Acts.Performs(DsrP6Constants.P6ActionId.NidhoggAkhAfahHit),
                Acts.Targetable(false),
                .. Acts.Bar(DsrP6Constants.P6ActionId.LeftWingHeadDown, boss: 1),
                Acts.Performs(DsrP6Constants.P6ActionId.LeftWingHit),
                Acts.Performs(ActionId.MortalVowPass),
                .. Acts.Bar(ActionId.WrothFlames),
                Acts.Targetable(false, boss: 1),
                Acts.Targetable(true, boss: 1),
                _ => world.Map.DirectorUpdate(DirectorCheckpoint, 0x1, TheDragonKingsStep),
                Acts.Performs(DsrP4Constants.P4ActionId.Resentment),
                Acts.Performs(Shockwave),
                Acts.Performs(DsrP7Constants.P7ActionId.AlternativeEnd),
            ],
        },
    ];
}
