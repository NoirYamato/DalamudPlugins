using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Fru.P5FulgentBlade;
using AnoMech.Scenarios.Fru.P5ParadiseRegained;
using AnoMech.Scenarios.Top;
using static AnoMech.Scenarios.Fru.P5Pandora.FruP5PandoraScenario;
using static AnoMech.Scenarios.Fru.P5Pandora.FruP5PandoraState;

namespace AnoMech.Scenarios.Fru.P5Pandora;

public sealed class FruP5PandoraLpduAi : IScenarioAi<FruP5PandoraState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float FruSimUnitsToYalms = 5f / 11.855f;
    private const float AroundHerRing = 6f;
    private const float CloseAroundHerRing = 4f;
    private const float TankLimitBreakTakesHold = 1.1f;
    private const float MeleeLimitBreakCast = 4.5f;

    private FruP5PandoraState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;

    internal sealed record Beat(float At, Func<Vector2?[]> Spots, float Jitter = 0.3f, float? ArriveBy = null);

    internal sealed record LimitBreakPress(float At, PartyRole Seat, Func<SimCharacter?> Aim, float GivingUpAfter);

    public void Run(FruP5PandoraState s, SimWorld w)
    {
        state = s;
        world = w;
        var ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        var startsAt = state.StartsAt;
        var beats = Beats();
        world.Events.Add(0f, () => PutEveryoneOn(startsAt > 0f
            ? LastSpots.Before(startsAt, beats.Select(beat => (beat.At, beat.Spots)))
            : AroundHer()));
        foreach (var beat in beats.Where(beat => clock.Plays(beat.At)))
            ai.Move(clock.RunTime(beat.At), () => AiMove.Create(beat.Spots()).NaturalOrder(), beat.Jitter,
                beat.ArriveBy is { } by ? clock.RunTime(by) : null);
        foreach (var press in Presses().Where(press => clock.Plays(press.At)))
            world.Events.Add(clock.RunTime(press.At), () => Press(press.Seat, press.Aim(), clock.RunTime(press.GivingUpAfter)));
    }

    public void Tick(FruP5PandoraState s, SimWorld w, float delta)
    {
    }

    internal IReadOnlyList<Beat> Beats()
    {
        var beats = new List<Beat> { new(0f, AroundHer) };
        for (var cycle = 0; cycle < Cycles; cycle++)
        {
            beats.AddRange(FulgentBladeBeats(cycle));
            if (cycle < Cycles - 1)
            {
                beats.AddRange(ParadiseRegainedBeats(cycle));
                beats.AddRange(PolarizingStrikesBeats(cycle));
            }
        }
        beats.Add(new(FulgentBladeAt[Cycles - 1] + 36f, CloseAroundHer));
        return beats;
    }

    internal IReadOnlyList<LimitBreakPress> Presses() =>
    [
        new(TankPressAt, state.BoxTank, () => null, PandorasBoxLands - TankLimitBreakTakesHold),
        new(GaugeFills + 0.1f, state.LastLimitBreak, () => state.Pandora,
            ParadiseLostLands - MeleeLimitBreakLandsAfter - MeleeLimitBreakCast - 0.1f),
    ];

    private IEnumerable<Beat> FulgentBladeBeats(int cycle)
    {
        var f = FulgentBladeAt[cycle];
        yield return new(f + 13.2f, () => Everyone(_ => Flat(Exalines(cycle).Origin)), Jitter: 0f, ArriveBy: f + 17.2f);
        yield return new(f + 17.2f, () => Everyone(_ => Flat(Dodge(cycle, 0))), Jitter: 0f, ArriveBy: f + BeforeStripsRoll(0));
        for (var step = 1; step < 6; step++)
        {
            var dodge = step;
            yield return new(f + 19.6f + step * 2.05f, () => Everyone(_ => Flat(Dodge(cycle, dodge))), Jitter: 0f,
                ArriveBy: f + BeforeStripsRoll(dodge));
        }
        yield return new(f + 31.9f, () => Everyone(role => AkhMornLightPartyStack(cycle, role)), ArriveBy: f + 34f);
    }

    private IEnumerable<Beat> ParadiseRegainedBeats(int cycle)
    {
        var p = ParadiseRegainedAt[cycle];
        yield return new(p + 2f, () => Everyone(role => UnderTheFirstTower(cycle, role)), Jitter: 0f, ArriveBy: p + 8.3f);
        yield return new(p + 10f, () => Everyone(role => Flat(Wings(cycle).Rotate(FirstWingSpot(cycle, role)))), Jitter: 0f,
            ArriveBy: p + FruP5ParadiseRegainedState.TowerHitAt(0));
        yield return new(p + 16.5f, () => Everyone(role => Flat(Wings(cycle).Rotate(SecondWingSpot(cycle, role)))), Jitter: 0f,
            ArriveBy: p + FruP5ParadiseRegainedState.TowerHitAt(1));
    }

    private IEnumerable<Beat> PolarizingStrikesBeats(int cycle)
    {
        var q = PolarizingStrikesAt[cycle];
        if (q + 25.5f > ParadiseRegainedAt[cycle] + 23f)
            yield return new(q + 25.5f, () => Everyone(PolarizingPreposition), Jitter: 0f, ArriveBy: q + 30f);
        yield return new(q + 30f, () => Everyone(role => LineSpot(role, 0, dodged: false)), Jitter: 0f, ArriveBy: q + LinesAimedAt(0));
        for (var round = 0; round < 4; round++)
        {
            var r = round;
            if (r > 0)
                yield return new(q + FruP5ParadiseRegainedState.LinesAt(r) - 1.4f, () => Everyone(role => LineSpot(role, r, dodged: false)),
                    Jitter: 0f, ArriveBy: q + LinesAimedAt(r));
            yield return new(q + FruP5ParadiseRegainedState.LinesAt(r) + 1.2f, () => Everyone(role => LineSpot(role, r, dodged: true)),
                Jitter: 0f, ArriveBy: q + FruP5ParadiseRegainedState.EchoAt(r));
        }
        yield return new(q + FruP5ParadiseRegainedState.EchoAt(3) + 1.3f, AroundHer);
    }

    private FruP5FulgentBladeState Exalines(int cycle) => state.FulgentBlade[cycle];

    private FruP5ParadiseRegainedState Wings(int cycle) => state.ParadiseRegained[cycle];

    private static float BeforeStripsRoll(int dodge) => FruP5FulgentBladeState.HitAt(0, dodge + 1) - 0.2f;

    private static float LinesAimedAt(int round) => FruP5ParadiseRegainedState.LinesAt(round) - 0.1f;

    private static Vector2?[] AroundHer() => Everyone(role => OnTheClock(role, AroundHerRing));

    private static Vector2?[] CloseAroundHer() => Everyone(role => OnTheClock(role, CloseAroundHerRing));

    private static Vector2 OnTheClock(PartyRole role, float ring) => FruLpdu.Direction(FruLpdu.Clock(role)) * ring;

    private Vector3 Dodge(int cycle, int step)
    {
        var exalines = Exalines(cycle);
        var offset = step switch
        {
            0 or 5 => new Vector3(-1.15f, 0f, -2.77f),
            1 or 4 => new Vector3(1.15f, 0f, 2.77f),
            2 => new Vector3(-2.77f, 0f, 1.15f),
            _ => new Vector3(2.77f, 0f, -1.15f),
        };
        return exalines.Place(exalines.Pocket + Vector3.Transform(offset * FruSimUnitsToYalms,
            Quaternion.CreateFromAxisAngle(Vector3.UnitY, exalines.Rotation)));
    }

    private Vector2 AkhMornLightPartyStack(int cycle, PartyRole role)
    {
        var outward = Vector3.Normalize(Exalines(cycle).Origin);
        var rightLookingAtHer = new Vector3(outward.Z, 0f, -outward.X);
        var side = FruLpdu.InGroupOne(role) ? -1f : 1f;
        return Flat(outward * (14.6f * FruSimUnitsToYalms) + rightLookingAtHer * (side * 9.6f * FruSimUnitsToYalms));
    }

    private Vector2 UnderTheFirstTower(int cycle, PartyRole role)
        => Flat(Wings(cycle).Rotate(new Vector3(((int)role - 3.5f) * 0.35f, 0f, 7f)));

    private Vector3 FirstWingSpot(int cycle, PartyRole role)
    {
        var darkFirst = Wings(cycle).DarkFirst;
        return role switch
        {
            PartyRole.MainTank => new(darkFirst ? -6.0622f : 6.0622f, 0f, -3.5f),
            PartyRole.OffTank => darkFirst ? new(0f, 0f, 1f) : new(10f, 0f, 10f),
            PartyRole.RegenHealer => new(-0.65f, 0f, 7f),
            PartyRole.ShieldHealer => new(0.65f, 0f, 7f),
            PartyRole.MeleeDpsA => new(-3.5f, 0f, 9.5f),
            PartyRole.PhysRangedDps => new(-3.8f, 0f, 9.7f),
            PartyRole.MeleeDpsB => new(3.5f, 0f, 9.5f),
            _ => new(3.8f, 0f, 9.7f),
        };
    }

    private Vector3 SecondWingSpot(int cycle, PartyRole role)
    {
        var darkFirst = Wings(cycle).DarkFirst;
        return role switch
        {
            PartyRole.MainTank => new(0f, 0f, darkFirst ? -14f : -1f),
            PartyRole.OffTank => new(darkFirst ? -6.0622f : 6.0622f, 0f, 3.5f),
            PartyRole.RegenHealer => new(-0.65f, 0f, -7.5f),
            PartyRole.ShieldHealer => new(0.65f, 0f, -7.5f),
            PartyRole.MeleeDpsA => new(-5f, 0f, -4.5f),
            PartyRole.PhysRangedDps => new(-5.2f, 0f, -4.7f),
            PartyRole.MeleeDpsB => new(5f, 0f, -4.5f),
            _ => new(5.2f, 0f, -4.7f),
        };
    }

    private static int LineOrder(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => 0,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => 1,
        PartyRole.PhysRangedDps or PartyRole.CasterDps => 2,
        _ => 3,
    };

    private static bool StartsOnHerLeft(PartyRole role) => FruLpdu.InGroupOne(role);

    private static Vector2 PolarizingPreposition(PartyRole role)
        => LineOrder(role) == 0 ? new Vector2(0f, -3.5f) : LineSpot(role, 0, dodged: false);

    private static Vector2 LineSpot(PartyRole role, int round, bool dodged)
    {
        var order = LineOrder(role);
        var crossed = dodged ? order <= round : order < round;
        var sign = StartsOnHerLeft(role) != crossed ? -1f : 1f;
        if (!dodged)
        {
            var depth = order == round ? 4f : 6f;
            return new Vector2(sign * depth, depth);
        }
        var next = order == Math.Min(round + 1, 3);
        return new Vector2(sign * (next ? 0.6f : 1.8f), next ? 6.2f : 8.5f);
    }

    private void Press(PartyRole seat, SimCharacter? aim, float givingUpAfter)
    {
        if (state.LimitBreaks is not { } limitBreaks || world.Party.Get(seat) is not { } member || !member.IsAlive()) return;
        var job = JobOf(member, seat);
        var fits = Fits(seat, job);
        if (fits && member is SimPlayer && (state.PlayerPressesItsOwnLimitBreaks || !world.Party.IsBotDriven(member))) return;
        limitBreaks.Press(seat, fits ? job : BotJob(seat), aim, givingUpAfter);
    }

    private static uint JobOf(SimCharacter member, PartyRole seat) => member switch
    {
        SimPartyNpc bot => bot.ClassJob,
        SimPlayer => Natives.BattleCharas.LocalPlayer.ClassJob,
        _ => BotJob(seat),
    };

    private static uint BotJob(PartyRole seat) => PartyPresets.Standard[(int)seat].ClassJob;

    private static bool Fits(PartyRole seat, uint job) =>
        TopP6LimitBreaks.KindOf(job) == TopP6LimitBreaks.KindOf(seat) && LimitBreakHandler.ActionId(job, TopP6LimitBreaks.Bars) != 0;

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static Vector2?[] Everyone(Func<PartyRole, Vector2> spot)
    {
        var spots = new Vector2?[8];
        foreach (var seat in PerRole.All) spots[(int)seat] = spot(seat);
        return spots;
    }

    private void PutEveryoneOn(Vector2?[] spots)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }
}
