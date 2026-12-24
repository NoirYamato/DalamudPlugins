using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Scenarios.Amt.Pari;

public abstract partial class AmtPariPartyFinderAi
{
    private const float ClearOfTheStrips = 17.3f;
    private const float AsideInTheTower = 2f;
    private const float InsideATower = 3.2f;
    private const float RoomEnough = 2.2f;

    private void Doubling()
    {
        moves.Move(230.9f, OneToAWall);
        Look(232.5f, 239.2f, OneToAWall);
        TowersAndCuts(0, from: 239.75f, locks: 246.06f, cuts: 247.83f);
        TowersAndCuts(1, from: 247.95f, locks: 252.97f, cuts: 254.79f);
    }

    private IAiMove OneToAWall() => AroundTheHuman(role => role switch
    {
        MainTank => new Vector2(0f, -11f),
        RegenHealer => new Vector2(-11f, 0f),
        MeleeDpsA => new Vector2(11f, 0f),
        _ => new Vector2(0f, 11f),
    });

    private void TowersAndCuts(int set, float from, float locks, float cuts)
    {
        moves.Move(from, () => InTheTowers(set), jitter: 0.1f);
        Look(from + 1.2f, locks, () => InTheTowers(set), worthMaking: 0.4f);
        Look(locks + 0.05f, cuts, () => OutOfTheCuts(set), every: 0.1f, worthMaking: 0.25f);
    }

    private Func<PartyRole, Vector2> Towers(int set)
    {
        var towers = state.Towers[set];
        var mine = state.ClonesOn(set).ToDictionary(clone => clone.On, clone => Nearest(clone.Clone.QuarterOnItsArm()));
        var left = towers.Except(mine.Values).ToList();
        foreach (var (clone, on) in state.ClonesOn(1 - set))
        {
            var tower = left.OrderByDescending(one => MathF.Sign(one.X) == MathF.Sign(clone.QuarterOnItsArm().X)).First();
            mine[on] = tower;
            left.Remove(tower);
        }
        return BesideTheHuman(role => mine[role]);

        Vector2 Nearest(Vector2 quarter) => towers.MinBy(tower => Vector2.Distance(tower, quarter * 10f));
    }

    private IAiMove InTheTowers(int set)
    {
        var towers = Towers(set);
        var cutters = state.ClonesOn(set).ToDictionary(clone => clone.On, clone => clone.Clone);
        return Gathered(role =>
        {
            var tower = towers(role);
            if (!cutters.TryGetValue(role, out var clone)) return Inside(tower, ClearOfTheStrips);
            var way = Vector2.Normalize(tower - clone.Wall.Stands());
            return Inside(tower + clone.Arm.Of(way) * AsideInTheTower, ClearOfTheStrips);
        });
    }

    private IAiMove OutOfTheCuts(int set)
    {
        var towers = Towers(set);
        var cuts = state.ClonesOn(set).Where(clone => state.CloneGoesTo.ContainsKey(clone.Clone)).ToList();
        return Gathered(role =>
        {
            var tower = towers(role);
            var cut = cuts.FirstOrDefault(one => one.On == role);
            var wish = cut.On == role && cuts.Contains(cut)
                ? tower - cut.Clone.Arm.Of(Vector2.Normalize(tower - cut.Clone.Wall.Stands())) * AsideInTheTower
                : tower;
            if (Room(wish) >= RoomEnough) return wish;
            return Enumerable.Range(0, 16).SelectMany(turn => new[] { 1.1f, 2.2f, InsideATower }.Select(reach => tower + AmtPariPlaces.Way(turn * MathF.Tau / 16f) * reach))
                .Where(spot => MathF.Max(MathF.Abs(spot.X), MathF.Abs(spot.Y)) < InsideTheWalls)
                .Append(tower)
                .MaxBy(spot => MathF.Min(Room(spot), RoomEnough) - 0.05f * Vector2.Distance(spot, wish));
        });

        float Room(Vector2 spot) => cuts.Select(cut => RoomBeside(cut.Clone.Wall.Stands(), state.CloneGoesTo[cut.Clone], cut.Clone.Arm, spot)).DefaultIfEmpty(float.PositiveInfinity).Min();
    }

    private static float RoomBeside(Vector2 from, Vector2 to, AmtArm arm, Vector2 spot)
    {
        var way = Vector2.Normalize(to - from);
        var along = Vector2.Dot(spot - from, way);
        return MathF.Max(-Vector2.Dot(spot - from, arm.Of(way)), MathF.Max(-along, along - Vector2.Distance(from, to)));
    }
}
