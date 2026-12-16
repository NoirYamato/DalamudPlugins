using AnoMech.Core.Game;
using AnoMech.Scenarios.Fru.P3Apocalypse;
using AnoMech.Scenarios.Fru.P3UltimateRelativity;

namespace AnoMech.Scenarios.Fru.P3Oracle;

// One run's setup. Ultimate Relativity and Apocalypse roll as upstream's scenarios do, each from a fork of its own, and
// play on the phase's clock from RelativityAt and ApocalypseAt.
public sealed class FruP3OracleState
{
    public const float RelativityAt = 24.0f;
    public const float ApocalypseAt = 104.77f;

    public FruP3UltimateRelativityState Relativity { get; }
    public FruP3ApocalypseState Apocalypse { get; }

    public FruP3OraclePart StartsWith { get; }
    public float StartsAt => FruP3OracleParts.FightClock(StartsWith);

    public FruP3OracleState(Rng rng, FruP3OracleStateOverrides overrides)
    {
        Relativity = new FruP3UltimateRelativityState(rng.Fork("fru-p3-relativity"), overrides.Relativity());
        Apocalypse = new FruP3ApocalypseState(rng.Fork("fru-p3-apocalypse"), overrides.Apocalypse());
        StartsWith = StartFromSetting.Of(overrides.StartFrom, FruP3OracleParts.All);
    }
}
