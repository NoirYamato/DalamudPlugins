using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaScenario;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

public sealed partial class UwuP4UltimaLpduAi
{
    private LimitBreakPress PressForTheSecondUltima(float s) =>
        new(s + SuppressionUltimaCast + TankPress - UltimaCast, state.TankLimitBreak, () => null, s + SuppressionUltimaCast + UltimaDecides);
}
