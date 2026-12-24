using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Scenarios.Amr.Gorai;

public sealed class AmrGoraiPartyFinderNaAi : AmrGoraiPartyFinderAi
{
    public override string? Group => "NA";

    protected override IReadOnlyList<AmrNumber> KeepTheirFooting => [];

    protected override Vector2 BeforeTheThrow(AmrNumber number) => number switch
    {
        AmrNumber.First => new(6.8f, -6.8f),
        AmrNumber.Second => new(6.8f, 6.8f),
        AmrNumber.Third => new(-7.2f, -7.1f),
        _ => new(-2.4f, 0f),
    };

    protected override IReadOnlyList<NextSpot> OnceTheirNumbersAreUp =>
    [
        new(205.75f, AmrNumber.First, new(0.3f, -17f)),
        new(208.9f, AmrNumber.Second, new(18.4f, 0.3f)),
        new(208.95f, AmrNumber.Fourth, new(-18f, 18f)),
        new(212.0f, AmrNumber.Third, new(-1.2f, -18f)),
        new(215.1f, AmrNumber.Fourth, new(-18.3f, 1.1f)),
    ];
}
