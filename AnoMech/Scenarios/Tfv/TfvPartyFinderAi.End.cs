using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tfv;

public sealed partial class TfvPartyFinderAi
{
    private static readonly IReadOnlyDictionary<PartyRole, IReadOnlyList<Vector2>> BaitsToItsCorner = new Dictionary<PartyRole, IReadOnlyList<Vector2>>
    {
        [T] = [new(0f, -1.6f), new(-5f, -6.6f), new(-11.4f, -10.4f), new(-13f, -2.8f)],
        [M] = [new(0f, -0.6f), new(6.4f, -4.6f), new(13f, -7.4f), new(13.8f, 0f)],
        [H] = [new(0f, 1.6f), new(6.6f, 5f), new(13f, 9f), new(15.5f, 1.8f)],
        [R] = [new(0f, 0.8f), new(-6.8f, 4.4f), new(-13.4f, 7.4f), new(-13f, 0f)],
    };

    private const float OnTheirColumnsBy = 401.4f;

    private bool IsWestInTheThirdCombo(PartyRole role)
    {
        if (!state.Combos[2].HitsTheMiddle) return false;
        var isWest = TowerOf[role].X < 0f;
        var column = new Vector2(SafeColumn(state.Combos[2]) * (isWest ? -1f : 1f), 0f);
        return fight.Now + Vector2.Distance(At(role), column) / AiManager.RunSpeed < OnTheirColumnsBy ? isWest : At(role).X < 0f;
    }

    private void SecondTowers()
    {
        EveryoneKeeps(395f, _ => TfvColour.Light);
        Combo(2, bar: 397f, from: 398.4f, new(8f, 0.6f), IsWestInTheThirdCombo);
        walker.Go(407.4f, role => Swapped(role, TowerOf, within: 5.5f));
        WaitsInTheMiddle(412.25f);
        Leaves(3, bar: 410.07f);
        SharesTheLashInPairs(2, mark: 421.83f, from: 421.9f);

        EveryoneKeeps(433.15f, TfvScenario.OwnColour);
        EveryoneTakes(OwnPoolInTheMiddle, 433.2f, 437.6f);
        walker.Go(433.2f, Together(state.Blazes[3].Safe));
        walker.Go(447.9f, Together(new(0f, -0.6f)));
        walker.Go(450.35f, role => ChainSpot(role, 2), sprints: true);

        walker.Go(457.9f, Spots(tank: new(0f, -5f), healer: new(-0.2f, 2.9f), melee: new(0.3f, 0.9f), ranged: new(0.2f, 2.2f)));
        Lashes(2, bar: 459.25f);
        ToTheCorners(first: 474.33f);
        walker.Go(479.6f, Together(new(1f, -2f)));
        DrainsTheFirst(bar: 478.32f, 1, from: 481.65f);
        walker.Go(490.6f, Together(new(0f, -0.6f)));
        ToTheCorners(first: 499.45f);

        WaitsInTheMiddle(506.6f);
        Leaves(4, bar: 505.47f);
        Combo(3, bar: 516.43f, from: 517.25f, new(8f, 0.6f));
        walker.Go(526.9f, Together(new(0f, -1f)));
        EveryoneTakes(OwnPoolInTheMiddle, 527f, 533.4f);
    }

    private void Leaves(int time, float bar)
    {
        var roll = state.Bounds[time];
        if (!roll.GetOut) return;
        var gap = roll.LastGaps[0] * PastTheGap;
        walker.Go(bar + LeavesTogetherAfter, role => gap + Beside(role) * 0.5f, sprints: true);
    }

    private const float SetsOffPast = 2.2f, CornersHeldAfter = 2.5f;
    private PartyRole? humansCorner;

    private void ToTheCorners(float first)
    {
        PartyRole CornerOf(PartyRole role)
        {
            if (Human is not { } human || WhereTheHumanIs is not { } at) return role;
            if (fight.Now < first + CornersHeldAfter || humansCorner is null)
                humansCorner = at.Length() > SetsOffPast ? Nearest(at + (HumansHeading() ?? Vector2.Zero) * 6f) : null;
            return humansCorner is { } taken && role == taken ? human : role;
        }
        PartyRole Nearest(Vector2 way) => BaitsToItsCorner.MinBy(corner => Vector2.Distance(Vector2.Normalize(corner.Value[2]), Vector2.Normalize(way))).Key;
        Baits(first, role => BaitsToItsCorner[CornerOf(role)]);
    }

    private void SharesTheLashInPairs(int time, float mark, float from)
    {
        const float tank = -3.3f, apart = 1.1f, healer = 1.2f;
        walker.Go(from, role =>
        {
            var stands = WhereTheHumanIs?.Y ?? 0f;
            var front = Human switch { T => stands, null => tank, M => MathF.Max(-13.5f, stands - apart), _ => MathF.Max(-13.5f, MathF.Min(tank, stands - apart)) };
            var behind = MathF.Max(healer, front + 2f * apart);
            var x = Lane(time, mark, window: 1);
            return role switch
            {
                T => new(x, front),
                M => new(x, front + apart),
                H => new(x + 0.3f, Human == R ? stands - 0.4f : behind),
                _ => new(x - 0.3f, Human == H ? stands + 0.4f : behind + 0.4f),
            };
        });
    }
}
