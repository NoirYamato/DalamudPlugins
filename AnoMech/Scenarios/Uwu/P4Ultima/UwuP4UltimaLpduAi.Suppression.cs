using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaScenario;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaState;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

public sealed partial class UwuP4UltimaLpduAi
{
    private const float LineupRadius = 18f;
    private const float LineupFirstBearing = 270f;
    private const float LineupStep = 18f;
    private const float SecondEruptionsRadius = 9f;
    private const float SecondEruptionsFirstBearing = 295f;
    private const float SecondEruptionsStep = 8f;
    private const float AroundTheGaolRadius = 4.5f;

    private static readonly Vector2 WaymarkB = new(6.875f, 0f);
    private static readonly Vector2 OffTankForSuparna = new(-7f, 7f);
    private static readonly Vector2 MainTankForChirada = new(-4.5f, 10f);
    private static readonly Vector2 BehindTheOffTank = new(-7.2f, 9.3f);
    private static readonly Vector2 BehindTheMainTank = new(-6.65f, 10.8f);
    private static readonly Vector2 LightPillarWaits = new(-8f, 10.5f);
    private static readonly Vector2 ThirdEruptions = new(2f, 2f);
    private static readonly Vector2 WhereTheGaolFalls = new(10f, 7f);
    private static readonly Vector2 BehindTheClone = new(10.5f, 7.5f);
    private static readonly Vector2 OutOfTheLastEruptions = new(12.5f, -4f);
    private static readonly Vector2 MainTankBeforeTheLandslides = new(1f, -6.4f);
    private static readonly Vector2 MainTankTakesTheMesohigh = new(-7.7f, -8.2f);
    private static readonly Vector2 SpreadForTheFeatherRain = new(4.4f, 3.6f);
    private static readonly Vector2 MainTankForTheUltima = new(-4.2f, 3.4f);
    private static readonly Vector2 OffTankForTheUltima = new(-3.4f, 2.8f);

    private static readonly Vector2[] LightPillarRun = [new(-11f, 7f), new(-11f, 3f), new(-10f, -1.4f), new(-8f, -5.4f), new(-4f, -7.4f), new(0.5f, -7.4f), new(4.6f, -5.6f), new(8.4f, -3.2f)];
    private static readonly float[] LightPillarLegs = [20.6f, 21.5f, 22.4f, 23.3f, 24.2f, 25.1f, 26.0f, 26.9f];

    private const float FeatherRainSpread = 4.5f;

    private LimitBreakPress PressForTheSecondUltima(float s) =>
        new(s + SuppressionUltimaCast + TankPress - UltimaCast, state.TankLimitBreak, () => null, s + SuppressionUltimaCast + UltimaDecides);

    private PartyRole[] EruptionBaiters => [.. state.Eruptions];

    private PartyRole[] Songs => [.. state.MistralSongs];

    private PartyRole[] AtTheGaolSeats => [PartyRole.MainTank, PartyRole.OffTank, .. state.MistralSongs, .. state.Eruptions];

    private IEnumerable<Beat> SuppressionBeats(float s)
    {
        var d = s + 3f;
        var beats = new List<Beat>
        {
            new(d + 3.5f, LineUp),
            new(d + 11.95f, () => Only(EruptionBaiters.Append(state.Gaoled), HalfwayIn), Until: d + 13.8f),
            new(d + 11.95f, BehindTheTanks, Plans: true, Until: d + 14.6f),
            new(d + 13.9f, () => Only(EruptionBaiters, seat => ThirdEruptions + SpreadOffset((int)seat, Spread))),
            new(d + 13.9f, () => Only(state.Gaoled, WhereTheGaolFalls)),
            new(d + 14.7f, BehindTheTanks, Plans: true, Until: d + 18.6f),
            new(d + 15.95f, () => Only(EruptionBaiters, seat => BehindTheClone + SpreadOffset((int)seat, Spread))),
            new(d + 17.95f, () => Only(EruptionBaiters, seat => OutOfTheLastEruptions + SpreadOffset((int)seat, Spread)), Plans: true, Until: d + 20.6f),
            new(d + 20.6f, AroundTheGaol, Plans: true, Until: d + 24f),
            new(d + 22.05f, AroundTheGaol, Plans: true, Until: d + 24.8f),
            new(d + 24.85f, () => Only(AtTheGaolSeats, seat => WhereTheGaolFalls + SpreadOffset((int)seat, 2f)), Plans: true, Until: d + 26f),
            new(d + 26.2f, () => Only(AtTheGaolSeats, seat => WhereTheGaolFalls + SpreadOffset((int)seat, 2f)), Plans: true, Until: d + 28.9f),
            new(d + 27.6f, () => Only(state.Gaoled, WaymarkB + SpreadOffset((int)state.Gaoled, Spread)), Plans: true, Until: d + 30.1f),
            new(d + 28.0f, () => Ring(WaymarkB, Spread), Plans: true, Until: d + 30.1f),
            new(d + 30.4f, () => Only(PartyRole.MainTank, MainTankBeforeTheLandslides), Plans: true, Until: d + 32.3f),
            new(d + 32.35f, () => Only(PartyRole.MainTank, MainTankTakesTheMesohigh), Plans: true, Until: d + 36.4f),
            new(d + 34.35f, () => Only(PartyRole.MainTank, MainTankTakesTheMesohigh), Plans: true, Until: d + 36.4f),
            new(d + 30.4f, () => WithoutTheMainTank(Ring(WaymarkB, Spread)), Plans: true, Until: d + 34.4f),
            new(d + 34.45f, () => WithoutTheMainTank(Ring(WaymarkB, TightSpread)), Plans: true, Until: d + 36.2f),
            new(d + 36.5f, () => Only(PartyRole.MainTank, MainTankForTheUltima), Plans: true, Until: d + 40.6f),
            new(d + 38.45f, SpreadOutOfTheFeatherRain, Plans: true, Until: d + 40.6f),
            new(d + 40.7f, ForTheSecondUltima, Plans: true, Until: d + 56f),
        };
        for (var leg = 0; leg < LightPillarRun.Length; leg++)
        {
            var spot = LightPillarRun[leg];
            var until = leg + 1 < LightPillarLegs.Length ? d + LightPillarLegs[leg + 1] + 0.6f : d + 28f;
            beats.Add(new(d + LightPillarLegs[leg], () => Only(state.LightPillar, spot), Plans: true, Until: until, Jitter: 0.1f));
        }
        beats.Add(new(d + 28.0f, () => Only(state.LightPillar, WaymarkB + SpreadOffset((int)state.LightPillar, Spread)), Plans: true, Until: d + 30.1f));
        return beats;
    }

    private Vector2?[] LineUp()
    {
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = MainTankForChirada;
        spots[(int)PartyRole.OffTank] = OffTankForSuparna;
        var lineup = state.SuppressionLineup;
        for (var slot = 0; slot < lineup.Count; slot++) spots[(int)lineup[slot]] = At(LineupBearing(slot), LineupRadius);
        return spots;
    }

    private static float LineupBearing(int slot) => LineupFirstBearing + LineupStep * slot;

    private Vector2 HalfwayIn(PartyRole seat) => At(SecondEruptionsFirstBearing + SecondEruptionsStep * state.SuppressionLineup.ToList().IndexOf(seat), SecondEruptionsRadius);

    private Vector2?[] BehindTheTanks()
    {
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = MainTankForChirada;
        spots[(int)PartyRole.OffTank] = OffTankForSuparna;
        spots[(int)state.MistralSongs[0]] = BehindTheMainTank;
        spots[(int)state.MistralSongs[1]] = BehindTheOffTank;
        spots[(int)state.LightPillar] = LightPillarWaits;
        return spots;
    }

    private Vector2?[] AroundTheGaol()
    {
        var spots = new Vector2?[8];
        var seats = AtTheGaolSeats;
        for (var slot = 0; slot < seats.Length; slot++) spots[(int)seats[slot]] = WhereTheGaolFalls + At(180f + 360f / seats.Length * slot, AroundTheGaolRadius);
        return spots;
    }

    private static Vector2?[] WithoutTheMainTank(Vector2?[] spots)
    {
        spots[(int)PartyRole.MainTank] = null;
        return spots;
    }

    private Vector2?[] SpreadOutOfTheFeatherRain()
    {
        var spots = Ring(SpreadForTheFeatherRain, FeatherRainSpread);
        spots[(int)PartyRole.MainTank] = MainTankForTheUltima;
        spots[(int)PartyRole.OffTank] = OffTankForTheUltima;
        return spots;
    }

    private Vector2?[] ForTheSecondUltima()
    {
        var spots = Ring(SpreadForTheFeatherRain, Spread);
        spots[(int)PartyRole.MainTank] = MainTankForTheUltima;
        spots[(int)PartyRole.OffTank] = OffTankForTheUltima;
        return spots;
    }
}
