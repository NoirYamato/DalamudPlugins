using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Aai.Ketuduke;

public sealed class AaiKetudukePartyFinderEuAi : AaiKetudukePartyFinderAi
{
    public override string? Group => "EU";

    private static readonly Step[] TankAsSpreadsComeFirst =
    [
        new(85.5f, -1.5f, -1.5f), new(90.60f, -12.6f, -5.3f), new(94.20f, -15.5f, -13.1f), new(96.50f, -7.0f, -12.6f),
        new(99.75f, -5.3f, -12.3f), new(100.95f, -2.7f, 8.5f), new(105.65f, -1.3f, 1.9f), new(107.05f, -1.1f, 0.9f),
    ];

    private static readonly Step[] MeleeAsSpreadsComeFirst =
    [
        new(85.5f, -1.5f, 1.5f), new(89.90f, -2.4f, 3.9f), new(90.90f, -6.7f, 14.3f), new(94.25f, -13.0f, 15.4f),
        new(96.50f, -12.7f, 7.0f), new(100.60f, -5.4f, -0.5f), new(103.15f, -11.1f, 0.3f), new(106.05f, -5.8f, 2.6f),
    ];

    private static readonly Step[] TankAsStacksComeFirst =
    [
        new(85.5f, -1.5f, -1.5f), new(92.50f, -8.3f, -3.5f), new(94.75f, -12.2f, -7.1f), new(96.65f, -8.1f, -12.2f),
        new(101.55f, -7.6f, -11.5f), new(101.90f, -7.3f, -6.5f), new(104.30f, 2.8f, -3.9f),
    ];

    private static readonly Step[] MeleeAsStacksComeFirst =
    [
        new(85.5f, -1.5f, -1.5f), new(92.50f, -6.9f, -2.8f), new(94.50f, -13.0f, -7.4f), new(97.75f, -4.2f, -14.5f),
        new(100.50f, 2.2f, -18.2f), new(101.75f, 8.9f, -19.0f), new(103.00f, 11.0f, -19.0f), new(103.55f, 11.9f, -18.1f),
        new(104.40f, 7.0f, -8.5f),
    ];

    internal override IReadOnlyDictionary<PartyRole, Step[]> AmongTheBubbles(AaiHydro first, AaiBlowers blowers)
    {
        var clockwise = blowers == AaiBlowers.Clockwise;
        var (tank, melee) = first == AaiHydro.Spreads
            ? clockwise ? (TankAsSpreadsComeFirst, MeleeAsSpreadsComeFirst) : (Turned(MeleeAsSpreadsComeFirst, NorthToSouth), Turned(TankAsSpreadsComeFirst, NorthToSouth))
            : clockwise ? (TankAsStacksComeFirst, MeleeAsStacksComeFirst) : (Turned(TankAsStacksComeFirst, OverTheDiagonal), Turned(MeleeAsStacksComeFirst, OverTheDiagonal));
        return new Dictionary<PartyRole, Step[]>
        {
            [PartyRole.MainTank] = tank,
            [PartyRole.RegenHealer] = Turned(tank, AcrossTheMiddle),
            [PartyRole.MeleeDpsA] = melee,
            [PartyRole.PhysRangedDps] = Turned(melee, AcrossTheMiddle),
        };
    }

    private static Vector2 NorthToSouth(Vector2 spot) => spot with { Y = -spot.Y };
    private static Vector2 OverTheDiagonal(Vector2 spot) => new(spot.Y, spot.X);

    protected override IReadOnlyDictionary<PartyRole, AaiCardinal> AtTheSnakes(AaiSnakes snakes, IReadOnlyDictionary<PartyRole, AaiNet> nets) =>
        TakeTurns(snakes, nets, new[] { PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps }.Select(role => (role, AaiSnakes.Clockwise.AsEnumerable())));
}
