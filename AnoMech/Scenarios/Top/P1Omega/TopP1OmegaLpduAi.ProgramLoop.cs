using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopP1Constants;

namespace AnoMech.Scenarios.Top.P1Omega;

public sealed partial class TopP1OmegaLpduAi
{
    private enum Duty { Soaks = 0, SoaksNext = 1, HoldsATether = 2, GrabsNext = 3 }

    private const float MainTankAtThreeFrom = 2.5f;
    private const float ThirdsStepInFrom = 16.6f;
    private const float MainTankMayLeaveThreeFrom = 19.7f;
    private const float TethersReadFrom = 20.75f;
    private const float FirstRoundFromAtTheLatest = 23.6f;
    private const float NextRoundAfterBlaster = 0.45f;

    private const float StackOut = 12.4f;
    private const float AtThreeOut = 11f;
    private const float ThirdsOut = 6.1f;
    private const float GrabsAt = 5f;
    private const float OmegasRing = 11.6f;
    private const float ArenasEdge = 18.5f;
    private const float WalksOutToTheEdgeBefore = 2.4f;
    private const float GivesUpWaitingBefore = 3.2f;
    private const float FarthestOut = 19.85f;
    private const float FarthestHolderPassedBehind = 19.9f;
    private const float RunsOutsideTheRingAt = 13.4f;
    private const float InsideTheRing = 9f;

    private void WalkInProgramLoop(PartyRole seat, SimCharacter member, float now)
    {
        var duty = DutyOf(seat, now);
        if (Held(member) is not null)
        {
            Straight(member, WhereAHolderStands(seat, member, duty, now));
            return;
        }
        if (duty == Duty.HoldsATether && MineToTake(seat, now) is { Holder: var holder, Tether: var tether })
        {
            var onItsLine = Polar(MathF.Min(GrabsAt, Flat(holder.Position).Length() / 2f), Bearing(Flat(holder.Position)));
            Round(member, onItsLine, tether, inside: true);
            return;
        }
        Round(member, WhereTheOthersStand(seat, member, duty, now), null, inside: FirstTethersUnsettled(now));
    }

    private Vector2 WhereAHolderStands(PartyRole seat, SimCharacter member, Duty? duty, float now)
    {
        if (FirstTethersUnsettled(now))
            return state.ProgramLoopNumber(seat) == 3 ? Flat(member.Position) : BehindAThirdWithout(seat, member, now);
        var round = RoundAt(now);
        var goesOff = TopP1OmegaScenario.BlastersAt[round];
        if (duty != Duty.HoldsATether && now < goesOff - GivesUpWaitingBefore)
            return Polar(MathF.Min(OmegasRing, Flat(member.Position).Length()), Bearing(Flat(member.Position)));
        var free = FreeCardinals(SortedTowers(round));
        var mine = duty == Duty.HoldsATether ? PairIndex(seat, state.ProgramLoopNumber) : CardinalNobodyHolds(free, member);
        return Polar(now < goesOff - WalksOutToTheEdgeBefore ? OmegasRing : ArenasEdge, free[mine]);
    }

    private Vector2 BehindAThirdWithout(PartyRole seat, SimCharacter member, float now)
    {
        var human = Thirds().Where(third => Held(third) is null && !world.Party.IsBotDriven(third)).ToList();
        return human.Count > 0 && now >= TethersReadFrom + 0.6f
            ? Polar(StackOut, Bearing(Flat(human[0].Position)))
            : Flat(member.Position);
    }

    private Vector2 WhereTheOthersStand(PartyRole seat, SimCharacter member, Duty? duty, float now)
    {
        if (FirstTethersUnsettled(now) || duty is null)
            return state.ProgramLoopNumber(seat) == 3 && now >= ThirdsStepInFrom && (seat != PartyRole.MainTank || now >= MainTankMayLeaveThreeFrom)
                ? Polar(ThirdsOut, PairIndex(seat, state.ProgramLoopNumber) == 0 ? 178f : 182f)
                : BeforeTheLoop(seat, now);
        var towers = SortedTowers(RoundAt(now));
        var i = PairIndex(seat, state.ProgramLoopNumber);
        return duty switch
        {
            Duty.Soaks => Polar(P1Geometry.TowerRing, towers[i]),
            Duty.HoldsATether => Polar(OmegasRing, FreeCardinals(towers)[i]),
            _ => BesideTheTowers(towers, i, Bearing(Flat(member.Position)), soaksNext: duty == Duty.SoaksNext),
        };
    }

    private static Vector2 BeforeTheLoop(PartyRole seat, float now)
        => seat == PartyRole.MainTank && now >= MainTankAtThreeFrom ? Polar(AtThreeOut, 225f) : AtC(seat);

    private static Vector2 AtC(PartyRole seat) => Polar(StackOut, 180f) + Polar(0.4f, 45f * (int)seat);

    private static Vector2 BesideTheTowers(float[] towers, int i, float from, bool soaksNext)
    {
        var apart = Norm(towers[1] - towers[0]);
        if (MathF.Abs(apart - 180f) < 1f)
            return Polar(15.5f, towers.MinBy(tower => MathF.Abs(Delta(from, tower))) + (soaksNext ? 13f : -13f));
        var between = apart < 180f ? towers[0] + 45f : towers[1] + 45f;
        return Polar(13.2f, between + (i == 0 ? -1f : 1f) * (soaksNext ? 24f : 9f));
    }

    private bool FirstTethersUnsettled(float now)
    {
        if (now < TethersReadFrom) return true;
        if (now >= FirstRoundFromAtTheLatest) return false;
        return state.Tethers.Any(tether => tether.A is not { } holder || !Thirds().Contains(holder));
    }

    private IEnumerable<SimCharacter> Thirds()
        => PerRole.All.Where(seat => state.ProgramLoopNumber(seat) == 3).Select(Living).OfType<SimCharacter>();

    private Duty? DutyOf(PartyRole seat, float now)
        => now < TopP1OmegaScenario.TethersAt
            ? null
            : (Duty)(((state.ProgramLoopNumber(seat) - 1 - RoundAt(now)) % TopP1OmegaState.Rounds + TopP1OmegaState.Rounds) % TopP1OmegaState.Rounds);

    public static int RoundAt(float now)
        => TopP1OmegaScenario.BlastersAt.Take(TopP1OmegaState.Rounds - 1).Count(at => now >= at + NextRoundAfterBlaster);

    private SimTether? Held(SimCharacter member) => state.Tethers.FirstOrDefault(tether => tether.IsActive && tether.A == member);

    private (SimCharacter Holder, SimTether Tether)? MineToTake(PartyRole seat, float now)
    {
        var pair = PerRole.All.Where(other => DutyOf(other, now) == Duty.HoldsATether)
            .Where(other => Living(other) is not null).OrderBy(Rank).ToList();
        var without = pair.Where(other => Held(Living(other)!) is null).ToList();
        var loose = state.Tethers
            .Where(tether => tether.IsActive && tether.A is { } holder && pair.All(other => Living(other) != holder))
            .OrderBy(tether => Norm(Bearing(Flat(tether.A!.Position)) + 14f))
            .ToList();
        if (loose.Count == 0) return null;
        var tether = loose[Math.Min(Math.Max(0, without.IndexOf(seat)), loose.Count - 1)];
        return (tether.A!, tether);
    }

    private int CardinalNobodyHolds(float[] free, SimCharacter me)
    {
        for (var i = 0; i < free.Length; i++)
            if (state.Tethers.All(tether => tether.A == me || tether.A is not { } holder
                                            || MathF.Abs(Delta(Bearing(Flat(holder.Position)), free[i])) > 45f)) return i;
        return 0;
    }

    private float[] SortedTowers(int round)
    {
        var (a, b) = state.TowerPairs[round];
        return new[] { a, b }.OrderBy(bearing => (bearing + 14f) % 360f).ToArray();
    }

    public static float Cardinal(float bearing) => Norm(MathF.Round(bearing / 90f) * 90f);

    private static float[] FreeCardinals(float[] towers)
    {
        var used = towers.Select(Cardinal).ToHashSet();
        return new[] { 0f, 90f, 180f, 270f }.Where(c => !used.Contains(c)).ToArray();
    }

    private static int PairIndex(PartyRole seat, Func<PartyRole, int> number)
    {
        var n = number(seat);
        var partner = PerRole.All.First(other => other != seat && number(other) == n);
        return Rank(seat) < Rank(partner) ? 0 : 1;
    }

    private static void Straight(SimCharacter member, Vector2 spot)
        => Go(member, spot, Vector2.Distance(Flat(member.Position), spot) > SprintsFrom ? AiManager.SprintSpeed : AiManager.RunSpeed);

    private void Round(SimCharacter member, Vector2 spot, SimTether? its, bool inside)
    {
        const float step = 26f, stepBehindIt = 9f, outOfItsWayFrom = 13f, clearOfItAfter = 4f, tooCloseToStepOut = 5f, behindIt = 1.2f, justBehindIt = 0.35f;
        var from = Flat(member.Position);
        var bearing = Bearing(from);
        var lines = state.Tethers.Where(tether => tether.IsActive && tether != its && tether.A is not null)
            .Select(tether => Flat(tether.A!.Position)).Select(at => (Bearing: Bearing(at), Out: at.Length())).ToList();

        var clockwise = Norm(Bearing(spot) - bearing);
        var (turn, gap) = new[] { (Turn: 1f, Gap: clockwise), (Turn: -1f, Gap: 360f - clockwise) }
            .OrderBy(way => way.Gap + lines.Where(line => Norm(way.Turn * (line.Bearing - bearing)) < way.Gap)
                .Sum(line => !PassesBehind(line.Out) ? 400f : inside ? 5f : 45f))
            .First();
        var length = gap * MathF.PI / 180f * from.Length() + MathF.Abs(from.Length() - spot.Length());
        var speed = length > SprintsFrom ? AiManager.SprintSpeed : AiManager.RunSpeed;

        var inTheWay = lines.Where(line => !inside || PassesBehind(line.Out))
            .Select(line => (line.Out, Ahead: Delta(0f, turn * (line.Bearing - bearing))))
            .Where(line => line.Ahead > -clearOfItAfter && line.Ahead < MathF.Min(outOfItsWayFrom, gap + 1f)).ToList();
        if (inTheWay.Count > 0)
        {
            var farthest = inTheWay.Max(line => line.Out);
            var behind = MathF.Min(FarthestOut, farthest + behindIt);
            var isBehind = from.Length() >= MathF.Min(farthest + justBehindIt, behind - 0.15f)
                           || (from.Length() >= farthest && inTheWay.Any(line => MathF.Abs(line.Ahead) < clearOfItAfter));
            var onward = isBehind ? MathF.Min(stepBehindIt, gap)
                : inTheWay.Any(line => MathF.Abs(line.Ahead) < tooCloseToStepOut) ? -clearOfItAfter
                : 0f;
            Go(member, Polar(behind, bearing + turn * onward), speed);
            return;
        }
        if (gap <= step)
        {
            Go(member, spot, speed);
            return;
        }
        var radius = from.Length() + (spot.Length() - from.Length()) * step / gap;
        if (!inside && gap > 40f) radius = MathF.Max(radius, MathF.Min(RunsOutsideTheRingAt, from.Length() + 3f));
        Go(member, Polar(radius, bearing + turn * step), speed);

        bool PassesBehind(float holderOut) => inside ? holderOut + justBehindIt <= InsideTheRing : holderOut <= FarthestHolderPassedBehind;
    }
}
