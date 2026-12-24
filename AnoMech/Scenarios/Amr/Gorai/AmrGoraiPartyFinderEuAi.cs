using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Scenarios.Amr.Gorai;

public sealed class AmrGoraiPartyFinderEuAi : AmrGoraiPartyFinderAi
{
    public override string? Group => "EU";

    protected override IReadOnlyList<AmrNumber> KeepTheirFooting => [AmrNumber.First];

    protected override Vector2 BeforeTheThrow(AmrNumber number) => number switch
    {
        AmrNumber.First => new(5f, 0f),
        AmrNumber.Second => new(6.8f, -6.8f),
        AmrNumber.Third => new(-6.8f, -6.8f),
        _ => new(6.8f, 6.8f),
    };

    protected override IReadOnlyList<NextSpot> OnceTheirNumbersAreUp =>
    [
        new(205.75f, AmrNumber.First, new(18.5f, 1f)),
        new(208.9f, AmrNumber.Second, new(18f, -1f)),
        new(212.0f, AmrNumber.Third, new(-18f, 0f)),
        new(215.1f, AmrNumber.Fourth, new(18f, 2f)),
    ];
}
