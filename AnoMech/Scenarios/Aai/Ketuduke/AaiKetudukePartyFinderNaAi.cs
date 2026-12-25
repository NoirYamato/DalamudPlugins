using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Aai.Ketuduke;

public sealed class AaiKetudukePartyFinderNaAi : AaiKetudukePartyFinderAi
{
    public override string? Group => "NA";

    private static readonly Step[] TankAsSpreadsComeFirst =
    [
        new(85.5f, -1.5f, -1.5f), new(92.40f, -11.7f, -7.5f), new(95.15f, -13.2f, -13.1f), new(97.45f, -7.1f, -12.1f),
        new(100.85f, -1.3f, -7.8f), new(103.40f, -6.8f, -9.1f), new(105.65f, -1.3f, -7.7f),
    ];

    private static readonly Step[] RangedAsSpreadsComeFirst =
    [
        new(85.5f, 1.5f, -1.5f), new(90.35f, 2.2f, -2.6f), new(92.45f, 7.6f, -11.7f), new(95.30f, 13.2f, -13.1f),
        new(97.55f, 11.9f, -3.7f), new(99.95f, 10.7f, -2.6f), new(100.60f, 2.3f, -5.1f), new(103.15f, -3.6f, -1.1f),
        new(105.85f, 0.3f, -5.3f),
    ];

    private static readonly Step[] TankAsStacksComeFirst =
    [
        new(85.5f, -1.5f, -1.5f), new(93.70f, 2.9f, -9.1f), new(95.25f, 5.6f, -13.2f), new(97.65f, 4.8f, -7.7f),
        new(98.75f, 2.3f, -8.2f), new(99.30f, -4.4f, -12.2f), new(102.25f, -8.9f, -8.6f), new(104.60f, -4.5f, -1.8f),
    ];

    private static readonly Step[] RangedAsStacksComeFirst =
    [
        new(85.5f, 1.5f, -1.5f), new(90.00f, 1.5f, -1.5f), new(93.25f, 2.1f, -5.1f), new(94.40f, 6.7f, -13.2f),
        new(97.85f, 12.3f, -11.9f), new(100.50f, 17.4f, -10.1f), new(102.60f, 13.4f, -3.2f), new(105.55f, 7.9f, -4.6f),
    ];

    internal override IReadOnlyDictionary<PartyRole, Step[]> AmongTheBubbles(AaiHydro first, AaiBlowers blowers)
    {
        var clockwise = blowers == AaiBlowers.Clockwise;
        var (tank, ranged) = first == AaiHydro.Spreads
            ? clockwise ? (TankAsSpreadsComeFirst, RangedAsSpreadsComeFirst) : (Turned(RangedAsSpreadsComeFirst, EastToWest), Turned(TankAsSpreadsComeFirst, EastToWest))
            : clockwise ? (TankAsStacksComeFirst, RangedAsStacksComeFirst) : (Turned(TankAsStacksComeFirst, EastToWest), Turned(RangedAsStacksComeFirst, EastToWest));
        return new Dictionary<PartyRole, Step[]>
        {
            [PartyRole.MainTank] = tank,
            [PartyRole.MeleeDpsA] = Turned(tank, AcrossTheMiddle),
            [PartyRole.PhysRangedDps] = ranged,
            [PartyRole.RegenHealer] = Turned(ranged, AcrossTheMiddle),
        };
    }

    private static Vector2 EastToWest(Vector2 spot) => spot with { X = -spot.X };

    protected override IReadOnlyDictionary<PartyRole, AaiCardinal> AtTheSnakes(AaiSnakes snakes, IReadOnlyDictionary<PartyRole, AaiNet> nets)
    {
        var (north, south) = nets[PartyRole.MainTank] == nets[PartyRole.PhysRangedDps]
            ? (PartyRole.MeleeDpsA, PartyRole.MainTank)
            : (PartyRole.MainTank, PartyRole.MeleeDpsA);
        return TakeTurns(snakes, nets,
        [
            (north, AaiSnakes.Clockwise), (PartyRole.PhysRangedDps, AaiSnakes.Clockwise),
            (PartyRole.RegenHealer, AaiSnakes.Clockwise.Reverse()), (south, AaiSnakes.Clockwise.Reverse()),
        ]);
    }
}
