using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using AnoMech.Scenarios.Top;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5Constants;
using Part = AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5KingThordanPart;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// The eight Meteor Circles, the limit break that takes three of them, the party taking the rest one by one, and the gauge
// that is only full because all eight took Heavensflame.
public sealed partial class DsrP5KingThordanScenario
{
    public const float MeteorsAt = 123.89f;
    // The party's damage on what the limit break leaves, one circle after another. A circle it should have taken costs
    // one more.
    public static readonly float[] MeteorsFallAt = [129.6f, 131.1f, 132.6f, 134.2f, 135.82f];
    private const float AnotherTakes = 1.55f;
    private const float ReturnsAfterTheLast = 0.05f;
    private const float ReturnsAt = 135.87f;

    // UNVERIFIED: when it comes, as far after Holy Meteor's bar as other public sources have it.
    public const float MeteorImpactAt = 139.0f;

    // Clockwise from the east, which leaves the north three for last: they are the limit break's.
    public static readonly int[] MeteorOrder = [Compass.E, Compass.SE, Compass.S, Compass.SW, Compass.W, Compass.NW, Compass.N, Compass.NE];

    private static readonly Vector3 MeteorSpot = new(0f, 0f, -P5Geometry.MeteorCircles);
    private const float CasterLimitBreakRadius = 15f;
    private const float RangedLimitBreakLength = 30f;
    private const float RangedLimitBreakHalfWidth = 4f;

    private void MeteorCircles()
    {
        clock.Add(MeteorsAt, () =>
        {
            foreach (var point in Direction.All) state.Meteors[point.Index()] = DsrP5DeathOfTheHeavensScenario.SpawnMeteorCircle(world, point);
        });
        clock.Add(MeteorsAt + 2f, () =>
        {
            foreach (var meteor in state.Meteors) meteor?.SetVisibleInEnemyList(true);
        });
        foreach (var at in MeteorsFallAt) clock.Add(at, NextMeteorFalls);
        clock.Add(MeteorImpactAt, MeteorImpact);
        if (state.StartsWith == Part.SecondBusters) clock.Add(ReturnsAt, Returns);
    }

    private void NextMeteorFalls()
    {
        foreach (var point in MeteorOrder)
        {
            if (state.Meteors[point] is null) continue;
            Destroy(point);
            break;
        }
        if (clock.Now >= MeteorsFallAt[^1] - 0.01f && state.Meteors.Any(meteor => meteor is not null))
            world.Events.Add(AnotherTakes, NextMeteorFalls);
    }

    private void StrikeTheMeteors(TopP6LimitBreakPress press)
    {
        if (press.Level != TopP6LimitBreaks.Bars) return;
        for (var point = 0; point < state.Meteors.Length; point++)
            if (state.Meteors[point] is { } meteor && Reaches(press, meteor))
                Destroy(point);
    }

    // A human's client that reports no point for it is taken to have put it on the north one.
    private static bool Reaches(TopP6LimitBreakPress press, SimEnemy meteor) => press.Kind switch
    {
        TopP6LimitBreakKind.Caster => Flat(press.GroundPoint ?? Direction.N.Apply(MeteorSpot), meteor.Position) <= CasterLimitBreakRadius + meteor.HitboxRadius,
        TopP6LimitBreakKind.PhysicalRanged => press.ResolvedFrom is { } from && InLine(from, meteor),
        TopP6LimitBreakKind.Melee => press.TargetId == (ulong)meteor.GameObjectId,
        _ => false,
    };

    private static bool InLine(Placement from, SimEnemy meteor)
    {
        var to = meteor.Position - from.Position;
        var ahead = new Vector3(MathF.Sin(from.Rotation), 0f, MathF.Cos(from.Rotation));
        var along = Vector3.Dot(to, ahead);
        var aside = MathF.Abs(to.X * ahead.Z - to.Z * ahead.X);
        return along >= -meteor.HitboxRadius && along <= RangedLimitBreakLength + meteor.HitboxRadius && aside <= RangedLimitBreakHalfWidth + meteor.HitboxRadius;
    }

    private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    private void Destroy(int point)
    {
        state.Meteors[point]?.Defeat();
        state.Meteors[point] = null;
        if (state.Meteors.All(meteor => meteor is null)) world.Events.Add(ReturnsAfterTheLast, Returns);
    }

    private void MeteorImpact()
    {
        for (var point = 0; point < state.Meteors.Length; point++)
        {
            if (state.Meteors[point] is not { } meteor) continue;
            meteor.Cast(DsrP5Actions.MeteorImpact);
            world.Events.Add(1.5f, meteor.FadeOut);
            state.Meteors[point] = null;
        }
        if (state.ReturnedAt is null) world.Events.Add(ReturnsAfterTheLast, Returns);
    }

    // Limit break units at `time`, everyone alive.
    private static float UnitsAt(float time)
    {
        if (time > LimitBreakLandsAt) return P5Gauge.EveryTick * (TicksBy(time) - TicksBy(LimitBreakLandsAt));
        if (time > HeavensflameAt) return TopP6LimitBreaks.Bars * P5Gauge.UnitsPerBar;
        return P5Gauge.AsHeArrives + P5Gauge.EveryTick * TicksBy(time)
            + (time > WrathSurvivedAt ? P5Gauge.WrathSurvived : 0f) + P5Gauge.HeavyHit * HeavyHitsAt.Count(at => at <= time);
    }

    private static float TicksBy(float time) => MathF.Floor(MathF.Max(time, 0f) / P5Gauge.TickSeconds);

    private const float HeavensflameAt = 121.9f;
    private const float LimitBreakLandsAt = 128.7f;
    private const float WrathSurvivedAt = 53.8f;
    private static readonly float[] HeavyHitsAt = [61.08f, 71.5f, 74.7f, 76.4f, 78f];

    private void GaugeRises()
    {
        limitBreaks?.SetGauge(UnitsAt(state.StartsAt) / P5Gauge.UnitsPerBar);
        for (var at = P5Gauge.TickSeconds; at < EndOf(state.EndsWith); at += P5Gauge.TickSeconds) clock.Add(at, () => Gain(P5Gauge.EveryTick));
        if (state.EndsWith >= Part.Wrath) clock.Add(WrathSurvivedAt, () => Gain(P5Gauge.WrathSurvived));
        if (state.EndsWith >= Part.Quaga)
            foreach (var at in HeavyHitsAt)
                clock.Add(at, () => Gain(P5Gauge.HeavyHit));
    }

    private void FillFromHeavensflame(StatusAdded added)
    {
        if (added is { StatusId: StatusId.FireResistanceDownII, Action.ActionId: ActionId.HeavensflameHit }) Gain(P5Gauge.Heavensflame);
    }

    private void Gain(float units)
    {
        if (limitBreaks is { } gauge) gauge.SetGauge(gauge.Gauge + units / P5Gauge.UnitsPerBar);
    }

    private static float EndOf(Part part) => part == Part.SecondBusters ? MeteorImpactAt : DsrP5KingThordanParts.FightClock(part + 1);
}
