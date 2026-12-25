using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amt.Swordmaster;

public sealed partial class AmtSwordmasterPartyFinderAi
{
    private const float ClearOfACone = 3.6f, LeansToTheNext = 1.6f;

    private void TwoSetsOfCones(float at, float next, AmtAxis first, Func<PartyRole, Vector2> leans)
    {
        From(at, role => Him + leans(role) * Weights(first));
        From(next, role => Him + leans(role) * Weights(first.Other()));

        static Vector2 Weights(AmtAxis cones) => cones == AmtAxis.NorthAndSouth ? new(ClearOfACone, LeansToTheNext) : new(LeansToTheNext, ClearOfACone);
    }

    private const float APairStandsApart = 1.2f;
    private const float TheTetherIsTakenWithin = 3.6f, TheLineWaitsAt = 8.5f, ItWaitsNoLongerThan = 49.7f;
    private const float FarAlongTheRow = 9f, NearHisAxis = 1.5f, BeyondTheRow = 13.6f, ShortOfTheRow = 3.2f;
    private const float NextToHim = 1.5f, OnHisShoulder = 4f;
    private const float AHumansLineIsNear = 5f, AHumansLineIsOnThatSide = 0.5f;

    private void TheFirstQuartering()
    {
        From(38.4f, role => FromTheOpenSide(role, InHisReach, APairStandsApart));
        From(45.7f, PassesTheTether);
    }

    private Vector2 FromTheOpenSide(PartyRole role, float off, float apart) => Him - state.FirstHole[role].Way() * off + OnItsShoulder(role) * apart;

    private Vector2 OnItsShoulder(PartyRole role) => LineOfTheTwo(role).From.Way() * (state.FirstLineOn(role) is null ? -1f : 1f);

    private AmtBentLine LineOfTheTwo(PartyRole role) => state.FirstLines.Single(line => state.FirstHole[line.On] == state.FirstHole[role]);

    private Vector2? PassesTheTether(PartyRole role)
    {
        var line = LineOfTheTwo(role);
        var tether = state.Portents.FirstOrDefault(portent => portent.Line == line).Tether;
        var isPassed = tether?.A is not ISimPartyMember holder || holder.Role != line.On;
        if (role == line.On) return isPassed || clock.Now >= ItWaitsNoLongerThan ? WhereTheLineBendsRight(line) : FromTheOpenSide(role, TheLineWaitsAt, 2f * APairStandsApart);
        if (isPassed || world.Party.Living(line.On) is null)
            return FromTheOpenSide(role, NextToHim, TheHumansLineIsToward(OnItsShoulder(role)) > AHumansLineIsOnThatSide ? -OnHisShoulder : OnHisShoulder);
        var toItsHolder = Spot(line.On) - Him;
        return Him + Vector2.Normalize(toItsHolder) * MathF.Min(TheTetherIsTakenWithin, toItsHolder.Length() / 2f);
    }

    private float TheHumansLineIsToward(Vector2 shoulder) => Human is { } human && state.FirstLineOn(human) is not null ? Vector2.Dot(goesTo, shoulder) : 0f;

    private Vector2 WhereTheLineBendsRight(AmtBentLine line)
    {
        var half = -state.FirstHole[line.On].Way();
        var isOnItsOwnHalf = Vector2.Dot(half, line.From.IsEastOrWest() ? new Vector2(0f, line.Lane) : new Vector2(line.Lane, 0f)) > 0f;
        var wall = line.From.Way();
        return half * (isOnItsOwnHalf ? BeyondTheRow : ShortOfTheRow) + wall * (TheHumansLineIsToward(wall) > AHumansLineIsNear ? NearHisAxis : FarAlongTheRow);
    }

    private const float ByHim = 5.5f, DeepInACubby = 18.4f;
    private const float RunsForItsCubbyAt = 142.4f, IsOnItsWayToACubby = 4f;

    private void TheSecondQuartering()
    {
        TwoSetsOfCones(131.75f, 135.2f, state.SecondCones, role =>
        {
            var bin = BinOf(role).Way();
            return bin + new Vector2(bin.X == 0f ? Quarter(role).X : 0f, bin.Y == 0f ? Quarter(role).Y : 0f);
        });
        From(137.2f, role => Him + BinOf(role).Way() * ByHim);
        From(RunsForItsCubbyAt, role => CubbyOf(role).InTheCubby(DeepInACubby));
        From(150.6f, AroundTheMiddle);
    }

    private List<PartyRole> TheTwoWithTheSameSides(PartyRole role) => world.Party.Seats.Roles.Where(other => state.SecondHoles[other] == state.SecondHoles[role]).ToList();

    private AmtSide BinOf(PartyRole role)
    {
        var pair = TheTwoWithTheSameSides(role);
        var bins = state.SecondHoles[role].Other().Sides();
        if (Human is not { } human || !pair.Contains(human)) return bins[pair.IndexOf(role)];
        var its = clock.Now < RunsForItsCubbyAt ? lastBin = TheOneItTakes(goesTo, (bins[0], Him + bins[0].Way() * ByHim), (bins[1], Him + bins[1].Way() * ByHim)) : lastBin;
        return role == human ? its : its.Across();
    }

    private AmtSide lastBin;

    private static AmtSide ToTheLeftOf(AmtSide bin) => bin switch
    {
        AmtSide.East => AmtSide.South,
        AmtSide.West => AmtSide.North,
        AmtSide.North => AmtSide.East,
        _ => AmtSide.West,
    };

    private AmtSide? TheOnlyCubbyFor(PartyRole role)
    {
        var from = state.SecondLines.Single(line => line.On == role).From;
        return state.SecondHoles[role].Sides().Contains(from) ? from.Across() : null;
    }

    private AmtSide CubbyOf(PartyRole role)
    {
        var pair = TheTwoWithTheSameSides(role);
        if (Human is { } human && human != role && pair.Contains(human))
            foreach (var side in state.SecondHoles[role].Sides())
                if (Vector2.Dot(goesTo, side.Way()) > IsOnItsWayToACubby) return side.Across();
        var isTheLeftOneBarred = pair.Any(one => TheOnlyCubbyFor(one) is { } only && only != ToTheLeftOf(BinOf(one)));
        var left = ToTheLeftOf(BinOf(role));
        return isTheLeftOneBarred ? left.Across() : left;
    }

    private const float InAQuarter = 3.2f, InTheCubby = 14f;

    private void TheThirdQuartering()
    {
        TwoSetsOfCones(169.1f, 172.55f, state.ThirdCones, Quarter);
        From(174.85f, AroundTheMiddle);
        Behind(176.3f);
        From(180.3f, role => InTheQuarterOf(role, state.SmallWaves[0]));
        From(184.3f, role => InTheQuarterOf(role, state.SmallWaves[1]));
        From(189.9f, role => InTheQuarterOf(role, state.SmallWaves[2]));
        From(195.4f, role => TheCubbyThatIsLeft(role).InTheCubby(InTheCubby));
        From(199.1f, role => Him - state.KeptHole[role].Way() * InHisReach);
    }

    private Vector2 InTheQuarterOf(PartyRole role, AmtWave wave)
    {
        var open = state.ThirdHoles[role].Sides();
        return new Vector2(open.Contains(AmtSide.North) ? wave.North : -wave.North, open.Contains(AmtSide.West) ? wave.West : -wave.West) * InAQuarter;
    }

    private AmtSide TheCubbyThatIsLeft(PartyRole role)
    {
        var last = state.SmallWaves[^1];
        return state.KeptHole[role] switch
        {
            AmtSide.North => last.North < 0 ? AmtSide.North : AmtSide.South,
            AmtSide.South => last.North < 0 ? AmtSide.South : AmtSide.North,
            AmtSide.West => last.West > 0 ? AmtSide.West : AmtSide.East,
            _ => last.West > 0 ? AmtSide.East : AmtSide.West,
        };
    }

    private const float BehindTheRock = 4.1f;

    private void TheLastQuartering()
    {
        TwoSetsOfCones(265.6f, 268.95f, state.LastCones, Quarter);
        From(271.0f, OffTheRocks);
        From(275.3f, role => BehindARock(role, state.LargeWaves[0]));
        From(280.7f, role => BehindARock(role, state.LargeWaves[1]));
        From(286.2f, role => BehindARock(role, state.LargeWaves[2]));
        From(291.8f, role => BehindARock(role, state.LargeWaves[3]));
        From(295.6f, OffTheRocks);
    }

    private Vector2 BehindARock(PartyRole role, AmtWave wave)
    {
        var hole = state.LastHole[role];
        if (hole.IsEastOrWest())
        {
            var row = hole == AmtSide.West ? wave.West : -wave.West;
            var rock = state.Rocks.Single(way => way.Y == row);
            return rock * AmtSwordmasterConstants.Geometry.RocksStandAt + new Vector2(0f, rock.X == wave.North ? BehindTheRock : -BehindTheRock);
        }
        var column = hole == AmtSide.North ? wave.North : -wave.North;
        var inTheColumn = state.Rocks.Single(way => way.X == column);
        return inTheColumn * AmtSwordmasterConstants.Geometry.RocksStandAt + new Vector2(inTheColumn.Y == wave.West ? BehindTheRock : -BehindTheRock, 0f);
    }
}
