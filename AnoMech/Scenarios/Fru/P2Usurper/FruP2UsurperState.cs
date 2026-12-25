using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P2DiamondDust;
using AnoMech.Scenarios.Fru.P2LightRampant;

namespace AnoMech.Scenarios.Fru.P2Usurper;

// One run's setup. Diamond Dust and Light Rampant roll as upstream's scenarios do, each from a fork of its own;
// Mirror, Mirror, both Banish III and the crystals roll here, in the fight's order. Octants are eighths clockwise from
// north.
public sealed class FruP2UsurperState
{
    private const string UsurpersRolls = "fru-p2-usurper";
    public const float MirrorRing = 20f;

    // UNVERIFIED: how often the game picks each layout.
    private static readonly IReadOnlyDictionary<FruP2RedMirrors, int[]> RedOffsets = new Dictionary<FruP2RedMirrors, int[]>
    {
        [FruP2RedMirrors.EitherSideOfBlue] = [1, 7],
        [FruP2RedMirrors.ClockwiseQuarterAndOpposite] = [2, 4],
        [FruP2RedMirrors.OppositeAndCounterclockwiseQuarter] = [4, 6],
        [FruP2RedMirrors.BothClockwiseOfBlue] = [1, 3],
        [FruP2RedMirrors.BothCounterclockwiseOfBlue] = [5, 7],
    };

    public FruP2DiamondDustState DiamondDust { get; }
    // Whom Hallowed Ray goes at. UNVERIFIED: that it can be any of the eight, a tank too.
    public PartyRole HallowedRay { get; }
    public int BlueMirror { get; }
    public FruP2RedMirrors RedMirrors { get; }
    public FruP2Banish FirstBanish { get; }
    public bool FirstBanishOnSupports { get; }
    public FruP2LightRampantState LightRampant { get; }
    public IReadOnlyList<int> LightCrystalsFall { get; }

    public FruP2UsurperPart StartsWith { get; }
    public float StartsAt => FruP2UsurperParts.FightClock(StartsWith);

    public FruP2UsurperState(Rng rng, PartyRole playerRole, FruP2UsurperStateOverrides overrides, IReadOnlyList<PartyRole>? chainRing)
    {
        var rolls = rng.Fork(UsurpersRolls);
        var blue = rolls.Next(8);
        var reds = (FruP2RedMirrors)rolls.Next(RedOffsets.Count);
        var firstBanish = rolls.NextBool() ? FruP2Banish.Pairs : FruP2Banish.Spread;
        var firstOnSupports = rolls.NextBool();
        var crystalsFall = rolls.Shuffle(0, 2, 4, 6).ToList();

        DiamondDust = new FruP2DiamondDustState(rng.Fork("fru-p2-diamond-dust"), new FruP2DiamondDustStateOverrides
        {
            Axe = overrides.Axe,
            Stillness = overrides.Stillness,
            FirstIcicle = overrides.FirstIcicle,
            SupportsMarked = overrides.SupportsMarked,
            MirrorOctant = overrides.ReflectionOctant,
            GazeOctant = overrides.GazeOctant,
        });
        HallowedRay = overrides.HallowedRayPin ?? rng.Fork("fru-p2-hallowed-ray").NextRole();
        BlueMirror = overrides.BlueMirror ?? blue;
        RedMirrors = overrides.RedMirrors ?? reds;
        FirstBanish = overrides.FirstBanish ?? firstBanish;
        FirstBanishOnSupports = overrides.FirstBanishOnSupportsPin ?? firstOnSupports;
        LightRampant = new FruP2LightRampantState(rng.Fork("fru-p2-light-rampant"), playerRole, overrides.LightRampant(), chainRing);
        LightCrystalsFall = overrides.LightCrystalsFallPin ?? crystalsFall;
        StartsWith = StartFromSetting.Of(overrides.StartFrom, FruP2UsurperParts.All);
    }

    public IReadOnlyList<int> RedMirrorOctants => RedOffsets[RedMirrors].Select(offset => (BlueMirror + offset) % 8).ToList();

    public bool FirstBanishTargets(PartyRole role) => FirstBanish == FruP2Banish.Spread || role.IsDps() != FirstBanishOnSupports;
}
