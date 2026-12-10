using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

public partial class TeaP3AlexanderPrimeLpduAi
{
    private const float Exact = 0f;

    private static readonly Vector2 NorthWestDot = new(-13f, -13f);
    private static readonly Vector2 NorthEastDot = new(13f, -13f);
    private static readonly Vector2 SouthWestBait = new(-12.4f, 12.3f);
    private static readonly Vector2 SouthEastBait = new(12.4f, 12.3f);
    private static readonly float FacingNorthWest = MathF.Atan2(-1f, -1f);
    private static readonly float FacingSouthWest = MathF.Atan2(-1f, 1f);
    private static readonly PartyRole[] TheDamageDealers = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private void WormholeIntoTheEnumerations(float start)
    {
        ai.Move(start + 0f, EveryoneUnderHimForWormholeFormation);
        ai.Move(start + 8.3f, EveryoneStacksInTheMiddle);

        ai.Move(start + 19.6f, EachTakesItsNumbersSpot, Exact, start + 25.39f);
        ai.Kbi(start + 22.4f, [Number(1)]);
        ai.Kbi(start + 23.8f, [Number(2)]);
        ai.Move(start + 25.45f, FiveAndSixSoakTheFirstWormholes, Exact);
        ai.Kbi(start + 26.8f, [Number(3)]);
        if (BruteJusticeNorthWest) ai.Move(start + 26.9f, FourToTheChargeSpot, Exact);
        else ai.Move(start + 26.9f, ThreeToTheSlashSpot, Exact, facing: FacingSouthWest);
        ai.Kbi(start + 28.2f, [Number(4)]);
        ai.Move(start + (WormholesMirrored ? 31.4f : 31.05f), ThreeToTheWestWall, Exact);
        ai.Kbi(start + 31.2f, [Number(5)]);
        ai.Move(start + 31.4f, FiveToTheNorthWestDot, Exact, sprint: true, facing: FacingNorthWest);
        ai.Move(start + 31.4f, SevenAndEightSoakTheSecondWormholes, Exact);
        ai.Kbi(start + 32.4f, [Number(6)]);
        ai.Move(start + 32.5f, FourToTheEastWall, Exact);
        ai.Kbi(start + 35.4f, [Number(7)]);
        ai.Move(start + 35.65f, SevenToTheSlashSpot, Exact, sprint: true, facing: FacingSouthWest);
        ai.Move(start + 35.65f, EightToTheChargeSpot, Exact);
        ai.Kbi(start + 36.8f, [Number(8)]);
        ai.Move(start + 36.8f, FiveAndSixBackToTheMiddle);
        ai.Move(start + 37.1f, OneAndTwoSoakTheThirdWormholes, Exact);
        ai.Move(start + 39.9f, OneAndTwoBackToTheMiddle);
        ai.Move(start + 41.05f, ThreeFourSevenAndEightBackToTheMiddle);

        ai.Move(start + 46.0f, EachTakesItsEnumerationSpot, Exact);
        if (state.Parts.Plays(TeaP3AlexanderPrimePart.Judgment)) ai.Move(start + 51.1f, EveryoneOnTheUptimeLayout);
    }

    private static IAiMove EveryoneUnderHimForWormholeFormation() => AiMove.Create(
            new Vector2(-0.4f, -6.2f), new Vector2(-0.7f, -7.0f), new Vector2(-0.7f, 6.0f), new Vector2(-2.3f, 7.6f),
            new Vector2(-3.9f, 7.3f), new Vector2(1.1f, 7.6f), new Vector2(0.5f, 5.9f), new Vector2(2.2f, 8.4f))
        .NaturalOrder();

    private static IAiMove EveryoneStacksInTheMiddle() => AiMove.All(Vector2.Zero);

    private IAiMove EachTakesItsNumbersSpot() => AiMove.Create(
            NorthWestDot,
            NorthEastDot,
            BruteJusticeNorthWest ? SouthWestSlashSpot : SouthWestBait,
            BruteJusticeNorthWest ? SouthEastBait : SouthEastChargeSpot,
            new Vector2(-15.8f, -8.6f),
            new Vector2(14.8f, -7.2f),
            new Vector2(-17.3f, -6.0f),
            new Vector2(16.6f, -5.6f))
        .Assignments(state.LimitCutNumbers);

    private IAiMove FiveAndSixSoakTheFirstWormholes()
        => AiMove.Create(null, null, null, null, FirstSoakWest, FirstSoakEast, SevenWaitsForTheSecondSoak, EightWaitsForTheSecondSoak)
            .Assignments(state.LimitCutNumbers);

    private IAiMove FourToTheChargeSpot() => AiMove.Single(Number(4), SouthEastChargeSpot);

    private IAiMove ThreeToTheSlashSpot() => AiMove.Single(Number(3), SouthWestSlashSpot);

    private IAiMove ThreeToTheWestWall() => AiMove.Single(Number(3), ThreeWaitsOnTheWestWall);

    private IAiMove FiveToTheNorthWestDot() => AiMove.Single(Number(5), NorthWestDot);

    private IAiMove SevenAndEightSoakTheSecondWormholes()
        => AiMove.Create(OneWaitsForTheThirdSoak, TwoWaitsForTheThirdSoak, null, null, null, NorthEastDot, SecondSoakWest, SecondSoakEast)
            .Assignments(state.LimitCutNumbers);

    private IAiMove FourToTheEastWall() => AiMove.Single(Number(4), FourWaitsOnTheEastWall);

    private IAiMove SevenToTheSlashSpot() => AiMove.Single(Number(7), SouthWestSlashSpot);

    private IAiMove EightToTheChargeSpot() => AiMove.Single(Number(8), SouthEastChargeSpot);

    private IAiMove FiveAndSixBackToTheMiddle()
        => AiMove.Create(null, null, null, null, Vector2.Zero, Vector2.Zero).Assignments(state.LimitCutNumbers);

    private IAiMove OneAndTwoSoakTheThirdWormholes() => AiMove.Create(ThirdSoakWest, ThirdSoakEast).Assignments(state.LimitCutNumbers);

    private IAiMove OneAndTwoBackToTheMiddle() => AiMove.Create(Vector2.Zero, Vector2.Zero).Assignments(state.LimitCutNumbers);

    private IAiMove ThreeFourSevenAndEightBackToTheMiddle()
        => AiMove.Create(null, null, Vector2.Zero, Vector2.Zero, null, null, Vector2.Zero, Vector2.Zero).Assignments(state.LimitCutNumbers);

    private PartyRole Number(int number) => state.LimitCutNumbers[number - 1];

    private bool BruteJusticeNorthWest => state.BruteJusticeNorthWest;
    private bool WormholesMirrored => state.WormholesMirrored;
    private Vector2 SouthWestSlashSpot => WormholesMirrored ? new(-14.0f, 12.8f) : new(-13.4f, 12.6f);
    private Vector2 SouthEastChargeSpot => WormholesMirrored ? new(13.4f, 12.6f) : new(14.0f, 12.8f);
    private Vector2 FirstSoakWest => WormholesMirrored ? new(-17.0f, 1.0f) : new(-17.0f, -5.0f);
    private Vector2 FirstSoakEast => WormholesMirrored ? new(17.0f, -4.7f) : new(17.0f, 1.4f);
    private Vector2 SecondSoakWest => WormholesMirrored ? new(-15.5f, 5.0f) : new(-15.0f, -2.6f);
    private Vector2 SecondSoakEast => WormholesMirrored ? new(16.0f, -3.6f) : new(16.0f, 3.6f);
    private Vector2 ThirdSoakWest => WormholesMirrored ? new(-11.3f, 2.8f) : new(-11.3f, -4.2f);
    private Vector2 ThirdSoakEast => WormholesMirrored ? new(11.4f, -4.2f) : new(11.4f, 3.2f);
    private Vector2 OneWaitsForTheThirdSoak => WormholesMirrored ? new(-18.3f, -1.0f) : new(-18.4f, -2.4f);
    private Vector2 TwoWaitsForTheThirdSoak => WormholesMirrored ? new(18.9f, 1.5f) : new(18.9f, -1.0f);
    private Vector2 ThreeWaitsOnTheWestWall => WormholesMirrored ? new(-18.2f, -4.2f) : new(-17.4f, 1.0f);
    private Vector2 FourWaitsOnTheEastWall => WormholesMirrored ? new(18.2f, 4.5f) : new(18.0f, 2.0f);
    private Vector2 SevenWaitsForTheSecondSoak => WormholesMirrored ? new(-17.5f, -3.0f) : new(-18.0f, 1.5f);
    private Vector2 EightWaitsForTheSecondSoak => WormholesMirrored ? new(18.5f, 2.5f) : new(18.3f, -3.0f);

    private IAiMove EachTakesItsEnumerationSpot()
    {
        var marked = state.Enumerations.ToList();
        var east = TheMarkedWhoJoinsTheTanks(marked);
        var west = marked.First(seat => seat != east);
        var free = TheDamageDealers.Except(marked).ToList();
        return AiMove.Create(
                new Vector2(4.4f, -0.3f), new Vector2(5.2f, 0.5f), new Vector2(5.2f, -1.1f),
                new Vector2(-5.2f, -0.3f), new Vector2(-6.0f, 0.5f), new Vector2(-6.0f, -1.1f),
                new Vector2(0f, -6.0f), new Vector2(-0.8f, -7.4f))
            .Assignments([east, MainTank, OffTank, west, RegenHealer, ShieldHealer, free[0], free[1]]);
    }

    private static PartyRole TheMarkedWhoJoinsTheTanks(IReadOnlyList<PartyRole> marked)
    {
        var meleeOneOrRangedOne = marked.Where(IsMeleeOneOrRangedOne).ToList();
        if (meleeOneOrRangedOne.Count == 1) return meleeOneOrRangedOne[0];
        var theMeleeSwitchesSides = marked.Single(IsMelee);
        return meleeOneOrRangedOne.Count == 2 ? marked.Single(seat => seat != theMeleeSwitchesSides) : theMeleeSwitchesSides;
    }

    private static bool IsMeleeOneOrRangedOne(PartyRole seat) => seat is MeleeDpsA or PhysRangedDps;

    private static bool IsMelee(PartyRole seat) => seat is MeleeDpsA or MeleeDpsB;
}
