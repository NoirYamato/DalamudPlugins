using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaScenario;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

public sealed partial class UwuP4UltimaLpduAi
{
    private static readonly Vector2 SouthEastPair = new(8.3f, 8.3f);
    private static readonly Vector2 SouthWestPair = new(-8.3f, 8.3f);
    private static readonly Vector2 NorthWestOrb = new(-10.5f, -5.5f);
    private static readonly Vector2 NorthEastOrb = new(10.5f, -5.5f);
    private static readonly Vector2 RouletteStack = new(-0.2f, -17.6f);
    private static readonly Vector2 OutOfTheDashes = new(-11.4f, -12.1f);
    private static readonly Vector2 OutsideTheWheel = new(-7.6f, -6.8f);
    private static readonly Vector2 InsideTheTornado = new(-3.6f, -4f);
    private static readonly Vector2 UnderGarudasRain = new(0.1f, -6.4f);
    private static readonly Vector2 WestOfTheWeights = new(-8f, -14.5f);
    private static readonly Vector2 PartyForUltimasFall = new(-6f, -11f);
    private static readonly Vector2 MainTankForUltimasFall = new(0f, -5f);
    private static readonly Vector2 OffTankForUltimasFall = new(-3.5f, -6f);

    private IEnumerable<Beat> AethericBoomBeats(float s)
    {
        var b = s + BoomCast;
        var beats = new List<Beat>
        {
            new(b + UltimaplasmAt - BoomCast + 0.1f, () => Split(SouthWestPair, SouthEastPair)),
            new(b + 8.3f, () => Split(NorthWestOrb, NorthEastOrb)),
            new(b + 13f, () => Ring(RouletteStack, Spread)),
        };
        for (var slot = 0; slot < RouletteSlots.Length; slot++)
        {
            var t = s + RouletteSlots[slot];
            var next = slot + 1 < RouletteSlots.Length ? state.Roulette[slot + 1] : (UwuP4Primal?)null;
            beats.AddRange(state.Roulette[slot] switch
            {
                UwuP4Primal.Ifrit => IfritsSlotBeats(t),
                UwuP4Primal.Garuda => GarudasSlotBeats(t, next),
                _ => TitansSlotBeats(t, ViscousBurstIn(s, t)),
            });
            if (next is { } primal && primal != UwuP4Primal.Garuda && state.Roulette[slot] != UwuP4Primal.Garuda)
                beats.Add(new(t + SlotLength - 1.5f, () => Ring(RouletteStack, Spread), Plans: true, Until: t + SlotLength + 4f));
        }
        beats.Add(new(s + UltimaLeavesForHisFall + 4f, ForUltimasFall, Plans: true, Until: s + UltimaLeavesForHisFall + 8f));
        return beats;
    }

    private static Vector2?[] Split(Vector2 tanks, Vector2 others)
    {
        var spots = Ring(others, Spread);
        spots[(int)PartyRole.MainTank] = tanks + SpreadOffset((int)PartyRole.MainTank, Spread);
        spots[(int)PartyRole.OffTank] = tanks + SpreadOffset((int)PartyRole.OffTank, Spread);
        return spots;
    }

    private IEnumerable<Beat> IfritsSlotBeats(float t) =>
    [
        new(t + RouletteEruptionsAt + 0.15f, () => Ring(OutOfTheDashes, Spread), Plans: true, Until: t + 10f),
    ];

    private IEnumerable<Beat> GarudasSlotBeats(float t, UwuP4Primal? next) =>
    [
        new(t + 1f, () => Ring(OutsideTheWheel, Spread), Plans: true, Until: t + WickedWheelAt + CrimsonCycloneDecides),
        new(t + WickedWheelAt + CrimsonCycloneDecides + 0.2f, () => Ring(InsideTheTornado, Spread), Plans: true, Until: t + WickedTornadoAt + 0.5f),
        new(t + AerialBlastAt + 3.5f, () => Ring(UnderGarudasRain, Spread)),
        new(t + RouletteFeatherRainAt - RouletteFeatherRainTargets + 0.15f, () => Ring(next is null ? PartyForUltimasFall : RouletteStack, Spread),
            Plans: true, Until: t + RouletteFeatherRainAt + FeatherRainDecides + 0.5f),
    ];

    private static float ViscousBurstIn(float s, float t) =>
        RouletteViscousLasts.Select(lasts => s + RouletteViscousAt + RouletteViscousLands + lasts).First(burst => burst > t && burst < t + SlotLength);

    private IEnumerable<Beat> TitansSlotBeats(float t, float burst) =>
    [
        new(t + RouletteWeights[0] + 0.15f, () => Ring(WestOfTheWeights, Spread), Plans: true, Until: t + RouletteWeights[1]),
        new(t + RouletteWeights[1] + 0.15f, () => Ring(RouletteStack, Spread), Plans: true, Until: t + RouletteWeights[2]),
        new(MathF.Max(t + RouletteWeights[2], burst) + 0.15f, () => Ring(WestOfTheWeights, Spread), Plans: true, Until: t + RouletteWeights[2] + 4f),
    ];

    private Vector2?[] ForUltimasFall()
    {
        var spots = Ring(PartyForUltimasFall, Spread);
        spots[(int)PartyRole.MainTank] = MainTankForUltimasFall;
        spots[(int)PartyRole.OffTank] = OffTankForUltimasFall;
        return spots;
    }
}
