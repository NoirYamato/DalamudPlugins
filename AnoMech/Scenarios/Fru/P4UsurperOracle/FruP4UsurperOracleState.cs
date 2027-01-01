using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using AnoMech.Scenarios.Fru.P4DarklitDragonsong;

namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

// One run's setup. Darklit Dragonsong and Crystallize Time roll as upstream's scenarios do, each from a fork of its own,
// and play on the phase's clock from DarklitAt and CrystallizeAt. Somber Dance goes to one tank, and each Akh Morn is
// soloed by one tank while the other takes the party's. The Usurper comes on the far side of where the Oracle fell in P3:
// on C when she fell on A, on A when she fell on C.
public sealed class FruP4UsurperOracleState
{
    public const float DarklitAt = 12.87f;
    public const float CrystallizeAt = 84.46f;

    private static readonly PartyRole[] LineupDps = [PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];

    public FruP4DarklitDragonsongState Darklit { get; }
    public FruP4CrystallizeTimeState Crystallize { get; }
    public PartyRole SomberDanceTank { get; }
    public PartyRole FirstAkhMornTank { get; }
    public PartyRole SecondAkhMornTank { get; }
    public bool OracleFellOnA { get; }
    public bool UsurperOnC => OracleFellOnA;

    public FruP4UsurperOraclePart StartsWith { get; }
    public float StartsAt => FruP4UsurperOracleParts.FightClock(StartsWith);

    public FruP4UsurperOracleState(Rng rng, PartyRole playerRole, FruP4UsurperOracleStateOverrides overrides,
        PartyRole somberDanceTank = PartyRole.MainTank)
    {
        Darklit = RollDarklit(rng, playerRole, overrides);
        Crystallize = new FruP4CrystallizeTimeState(rng.Fork("fru-p4-crystallize"), playerRole, overrides.Crystallize());
        SomberDanceTank = overrides.SomberDanceTank is { } somber && somber.IsTank() ? somber : somberDanceTank;
        FirstAkhMornTank = overrides.FirstAkhMornTank is { } first && first.IsTank() ? first : OtherTank(SomberDanceTank);
        SecondAkhMornTank = overrides.SecondAkhMornTank is { } second && second.IsTank() ? second : SomberDanceTank;
        StartsWith = StartFromSetting.Of(overrides.StartFrom, FruP4UsurperOracleParts.All);
        OracleFellOnA = overrides.OracleFellOnA ?? rng.Fork("fru-p4-oracle-fell").NextBool();
    }

    public static PartyRole OtherTank(PartyRole tank) => tank == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;

    public PartyRole AkhMornTank(int akhMorn) => akhMorn == 0 ? FirstAkhMornTank : SecondAkhMornTank;

    // The player's chain and Dark Water, when asked for, steer upstream's rolls: the chained tank, healer or DPS pair
    // first, then the water's lineup slot once the lineup is known.
    private static FruP4DarklitDragonsongState RollDarklit(Rng rng, PartyRole player, FruP4UsurperOracleStateOverrides overrides)
    {
        var darklit = overrides.Darklit();
        if (overrides.PlayerChained is { } chained) Chain(darklit, rng.Fork("fru-p4-darklit-chains"), player, chained);
        var state = new FruP4DarklitDragonsongState(rng.Fork("fru-p4-darklit"), darklit);
        if (overrides.PlayerWater is not { } water || state.Waters.Contains(player) == water) return state;
        var slot = state.LineupOrder.ToList().IndexOf(player);
        var chainedSlot = slot < 4;
        var index = water ? slot % 4 : (slot + 1) % 4;
        if (chainedSlot) darklit.TetherWaterIndex = index;
        else darklit.FreeWaterIndex = index;
        return new FruP4DarklitDragonsongState(rng.Fork("fru-p4-darklit"), darklit);
    }

    private static void Chain(FruP4DarklitDragonsongStateOverrides darklit, Rng rng, PartyRole player, bool chained)
    {
        if (player.IsTank())
            darklit.ChainedTank ??= chained ? player : OtherTank(player);
        else if (!player.IsDps())
            darklit.ChainedHealer ??= chained ? player : (PartyRole)(5 - (int)player);
        else if (darklit.DpsOrder is null)
        {
            var others = rng.Shuffle(LineupDps.Where(role => role != player)).ToList();
            others.Insert(chained ? 0 : 3, player);
            darklit.DpsOrder = others;
        }
    }
}
