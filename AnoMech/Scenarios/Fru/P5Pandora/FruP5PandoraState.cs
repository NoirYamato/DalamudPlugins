using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P5FulgentBlade;
using AnoMech.Scenarios.Fru.P5ParadiseRegained;
using AnoMech.Scenarios.Top;

namespace AnoMech.Scenarios.Fru.P5Pandora;

// One run's setup. Each cycle's Fulgent Blade and Paradise Regained roll as upstream's scenarios do, each from a fork
// of its own, and play on the phase's clock from FulgentBladeAt, ParadiseRegainedAt and PolarizingStrikesAt. One tank
// presses limit break 3 for Pandora's Box, one melee as Paradise Lost comes.
public sealed class FruP5PandoraState
{
    public const int Cycles = 3;

    // Where upstream's scenarios' 0 falls on the phase's clock, per cycle: the third has no Paradise Regained.
    public static readonly float[] FulgentBladeAt = [3.70f, 116.89f, 207.52f];
    public static readonly float[] ParadiseRegainedAt = [41.11f, 158.44f];
    public static readonly float[] PolarizingStrikesAt = [41.02f, 153.02f];

    public FruP5FulgentBladeState[] FulgentBlade { get; } = new FruP5FulgentBladeState[Cycles];
    public FruP5ParadiseRegainedState[] ParadiseRegained { get; } = new FruP5ParadiseRegainedState[Cycles - 1];
    public PartyRole BoxTank { get; }
    public PartyRole LastLimitBreak { get; }

    public FruP5PandoraPart StartsWith { get; }
    public float StartsAt => FruP5PandoraParts.FightClock(StartsWith);

    internal SimEnemy? Pandora { get; set; }
    internal TopP6LimitBreaks? LimitBreaks { get; set; }
    internal bool PlayerPressesItsOwnLimitBreaks { get; }

    public FruP5PandoraState(Rng rng, FruP5PandoraStateOverrides overrides, PartyRole limitBreakTank = PartyRole.MainTank)
    {
        for (var cycle = 0; cycle < Cycles; cycle++)
            FulgentBlade[cycle] = new FruP5FulgentBladeState(rng.Fork($"fru-p5-fulgent-blade-{cycle}"), overrides.FulgentBlade());
        for (var cycle = 0; cycle < Cycles - 1; cycle++)
            ParadiseRegained[cycle] = new FruP5ParadiseRegainedState(rng.Fork($"fru-p5-paradise-regained-{cycle}"), overrides.ParadiseRegained());
        BoxTank = overrides.BoxTank is { } tank && tank.IsTank() ? tank : limitBreakTank;
        LastLimitBreak = overrides.LastLimitBreak is PartyRole.MeleeDpsA or PartyRole.MeleeDpsB ? overrides.LastLimitBreak.Value : PartyRole.MeleeDpsA;
        StartsWith = StartFromSetting.Of(overrides.StartFrom, FruP5PandoraParts.All);
        PlayerPressesItsOwnLimitBreaks = overrides.PlayerPressesItsOwnLimitBreaks;
    }
}
