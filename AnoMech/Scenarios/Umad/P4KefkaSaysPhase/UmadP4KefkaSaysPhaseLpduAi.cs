using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadBots;
using Fight = AnoMech.Scenarios.Umad.P4KefkaSaysPhase.UmadP4KefkaSaysPhaseScenario;

namespace AnoMech.Scenarios.Umad.P4KefkaSaysPhase;

public sealed class UmadP4KefkaSaysPhaseLpduAi : IScenarioAi<UmadP4KefkaSaysPhaseState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float ReadsIn = 0.8f;
    private const float CallsIn = 2f;
    private const float MarksIn = 1.5f;
    private const float Done = 0.35f;
    private const float Planted = 0.1f;
    private const float FacesFrom = 0.6f;
    private const float MovesFrom = 0.7f;
    private const float MovesUntil = 0.25f;
    private const float MovingSpeed = 0.5f;
    private const float Clearance = 1f;
    private const float RoomyClearance = 1.4f;

    private const float Away = 10f;
    private const float FloodLane = 4.5f;
    private const float WedgeStep = 1.2f;
    private const float LaneInset = 1.25f;
    private const float ShriekerAt = 2.2f;
    private const float StaysWithin = 5f;
    private const float RunsOutTo = 7.4f;
    private const float RunsOutWithin = 11f;

    private static readonly PartyRole[] Callers = [ShieldHealer, RegenHealer, CasterDps, PhysRangedDps];
    private static readonly float[] BehindTheShrieker = [5.6f, 6.9f, 8.2f];

    private static readonly Dictionary<PartyRole, Vector2> Rests = new()
    {
        [MainTank] = new(0f, -5f), [OffTank] = new(-4.4f, 1.8f), [MeleeDpsA] = new(-2.4f, 4.4f), [MeleeDpsB] = new(2.4f, 4.4f),
        [RegenHealer] = new(-3.6f, 6.6f), [ShieldHealer] = new(3.6f, 6.6f), [PhysRangedDps] = new(-1.3f, 7.6f),
        [CasterDps] = new(1.3f, 7.6f),
    };

    private UmadP4KefkaSaysPhaseState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private readonly Dictionary<(PartyRole Seat, int Cast), Vector2> dodges = [];
    private readonly HashSet<PartyRole> moving = [];
    private Vector2? release;

    public void Run(UmadP4KefkaSaysPhaseState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        dodges.Clear();
        moving.Clear();
        release = null;
        world.Events.Add(0f, () => Place(world, seat => Want(seat, clock.StartsAt)));
        if (state.Automarkers == Automarkers.On) MarkTheSpreads();
        PressTheMacros();
    }

    public void Tick(UmadP4KefkaSaysPhaseState s, SimWorld w, float delta)
    {
        var now = clock.Now;
        Drive(world, (seat, member) => KeepsMoving(seat, member, now) ? Flat(member.MoveDestination ?? member.Position) : Want(seat, now));
        for (var set = 0; set < 2; set++)
            if (now >= Fight.ShrieksAt[set] - FacesFrom && now < Fight.ShrieksAt[set] + Planted) FaceTheShrieks(set);
    }

    public Vector2 Want(PartyRole seat, float now)
    {
        for (var cast = 0; cast < Fight.MysteryMagicAt.Length; cast++)
            if (now >= Fight.MysteryMagicAt[cast] + ReadsIn && now < Fight.MysteryMagicAt[cast] + Fight.MagicLandsAfter + Done)
                return Dodge(seat, cast);
        return now switch
        {
            < Fight.FloodAt + ReadsIn => Rests[seat],
            < Fight.FloodLands + Done => InTheFlood(seat),
            _ when now < Fight.ElementsAt[0] + Done => Elements(seat, 0, 0f),
            < Fight.ThunderAt + ReadsIn => InLine(seat, 0, new Vector2(0f, -1f), Vector2.Zero),
            _ when now < Fight.ShrieksAt[0] + Done => AlongTheThunder(seat),
            < Fight.FlamesPlanted + Planted => Shoulder(seat),
            < Fight.FlamesLand + Planted when !state.Rolls.InfernoMystery.SolutionIsChariot => InsideTheFlames(seat),
            < Fight.BlizzardAt + ReadsIn => Elements(seat, 1, 0f),
            < Fight.BlizzardAt + Fight.MagicLandsAfter + Done => Elements(seat, 1, state.Ice(3).NorthWestAndSouthEast ? WedgeStep : -WedgeStep),
            _ when now < Fight.ShrieksAt[1] + Done => InLine(seat, 1, new Vector2(0f, -1f), Vector2.Zero),
            < Fight.SprayPlanted + Planted => Shoulder(seat),
            < Fight.ReleaseLands + Done => (release ??= Release()) + Shoulder(seat),
            _ => Rests[seat],
        };
    }

    private Vector2 Dodge(PartyRole seat, int cast)
    {
        if (dodges.TryGetValue((seat, cast), out var spot)) return spot;
        return dodges[(seat, cast)] = Nearest(Rests[seat], 0f, StaysWithin * 2f, at => Room(at, cast) >= Clearance) ?? Rests[seat];
    }

    private float Room(Vector2 at, int cast) => MathF.Min(state.Ice(cast).Clearance(at), state.Thunder(cast).Clearance(at));

    private Vector2 Release()
    {
        var (from, to) = state.Rolls.TsunamiMystery.SolutionIsChariot ? (RunsOutTo, RunsOutWithin) : (0f, StaysWithin);
        return Nearest(Vector2.Zero, from, to, at => Room(at, 4) >= RoomyClearance)
            ?? Nearest(Vector2.Zero, from, to, at => Room(at, 4) >= Clearance) ?? Vector2.Zero;
    }

    private static Vector2? Nearest(Vector2 from, float least, float most, Func<Vector2, bool> safe)
    {
        for (var r = 0f; r <= most + from.Length(); r += 0.4f)
            for (var deg = 0; deg < 360; deg += 6)
            {
                var spot = from + new Vector2(MathF.Sin(deg * MathF.PI / 180f), MathF.Cos(deg * MathF.PI / 180f)) * r;
                if (spot.Length() >= least && spot.Length() <= most && safe(spot)) return spot;
            }
        return null;
    }

    private Vector2 InTheFlood(PartyRole seat)
    {
        var spot = state.Rolls.NeoExdeathDirection.Apply(new Vector3(state.TakesTheLeft(seat) ? -FloodLane : FloodLane, 0f, ((int)seat % 4 - 1.5f) * 1.7f));
        return Flat(spot);
    }

    private Vector2 Elements(PartyRole seat, int set, float step)
    {
        var (x, z) = (state.IsAlone(seat, set), seat.IsDps()) switch
        {
            (true, false) => (-Away, step),
            (true, true) => (Away, -step),
            (false, false) => (step, -Away),
            (false, true) => (-step, Away),
        };
        return state.IsAlone(seat, set) ? new Vector2(x, z) : new Vector2(x, z) + Shoulder(seat);
    }

    private Vector2 InsideTheFlames(PartyRole seat) => state.IsAlone(seat, 1) ? new Vector2(seat.IsDps() ? 3.2f : -3.2f, 0f)
        : new Vector2(0f, seat.IsDps() ? 2.6f : -2.6f) + Shoulder(seat);

    private Vector2 InLine(PartyRole seat, int set, Vector2 north, Vector2 aside)
    {
        var (support, dps) = state.Shriekers(set);
        var side = seat.IsDps() ? -1f : 1f;
        if (seat == support || seat == dps) return aside + north * side * ShriekerAt;
        var place = 0;
        foreach (var other in PerRole.All)
        {
            if (other == seat) break;
            if (other.IsDps() == seat.IsDps() && other != support && other != dps) place++;
        }
        return aside + north * side * BehindTheShrieker[place];
    }

    private Vector2 AlongTheThunder(PartyRole seat)
    {
        var north = ThunderNorth();
        var across = new Vector2(-north.Y, north.X);
        if (state.Thunder(3).Clearance(across * LaneInset) < state.Thunder(3).Clearance(-across * LaneInset)) across = -across;
        return InLine(seat, 0, north, across * LaneInset);
    }

    private Vector2 ThunderNorth()
    {
        var strip = state.Thunder(3).Strip(0).Rotation;
        var along = new Vector2(MathF.Sin(strip), MathF.Cos(strip));
        return along.Y > 0f ? -along : along;
    }

    private void FaceTheShrieks(int set)
    {
        var north = set == 0 ? ThunderNorth() : new Vector2(0f, -1f);
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive() || !world.Party.IsBotDriven(member)) continue;
            var outward = seat.IsDps() ? -north : north;
            member.Face(member.Position + Lift(state.ShriekReal(set) ? outward : -outward));
        }
    }

    private bool KeepsMoving(PartyRole seat, SimCharacter member, float now)
    {
        var (set, real) = state.Bomb(seat);
        var at = Fight.BombsAt[set];
        if (real || now < at - MovesFrom || now >= at + MovesUntil) return false;
        if (moving.Add(seat)) member.MoveTo(member.Position + Lift(Vector2.Normalize(-Flat(member.Position))) * MovingSpeed, MovingSpeed);
        return true;
    }

    private void MarkTheSpreads()
    {
        var ai = new AiManager(world);
        for (var cross = 0; cross < 2; cross++)
        {
            var at = MathF.Max(Fight.DebuffsAt[cross] + MarksIn, clock.StartsAt + ReadsIn);
            var known = cross;
            ai.Automarker(clock.RunTime(at), () => Marks(known));
        }
        ai.Automarker(clock.RunTime(Fight.ElementsAt[1] + MarksIn), () => []);
    }

    private Dictionary<PartyRole, Sign> Marks(int lastCross)
    {
        var marks = new Dictionary<PartyRole, Sign>();
        for (var cross = 0; cross <= lastCross; cross++)
        {
            var set = cross == 0 == state.Rolls.Wave1First ? 0 : 1;
            var (support, dps) = state.Alone(set);
            marks[support] = set == 0 ? Sign.Bind1 : Sign.Ignore1;
            marks[dps] = set == 0 ? Sign.Bind2 : Sign.Ignore2;
        }
        return marks;
    }

    private void PressTheMacros()
    {
        var ownBomb = state.Bomb(world.Party.PlayerRole);
        var bombCross = Array.IndexOf(state.Rolls.Wave1.List, world.Party.PlayerRole) % 4 < 2 ? 0 : 1;
        for (var set = 0; set < 2; set++)
        {
            var gaze = set;
            Press(Fight.GrandCrossesAt[set] + CallsIn, () => Call($"Gaze{gaze + 1}: Look {(state.ShriekReal(gaze) ? "OUT" : "INSIDE")}."));
            var chaos = state.Rolls.ChaosMysteries[set];
            var fire = chaos == state.Rolls.InfernoMystery;
            Press(Fight.ChaosCastsAt[set] + CallsIn, () => Call($"{(fire ? "Fire" : "Water")} is {(chaos.SolutionIsChariot ? "AOE (dodge)" : "DONUT (stay)")}"));
        }
        Press(Fight.DebuffsAt[bombCross] + MarksIn, () => PartyMacros.Echo($"Bomb: {(ownBomb.Real ? "STILLNESS" : "MOTION")}"));
        Press(Fight.ThunderAt + CallsIn, () => Call($"{(state.Thunder(3).Orb == UmadOrb.True ? "TRUE" : "FAKE")} lightning (Lines)"));
        Press(Fight.BlizzardAt + CallsIn, () => Call($"{(state.Ice(3).Orb == UmadOrb.True ? "TRUE" : "FAKE")} ice (Cones)"));
    }

    private void Press(float at, Action macro)
    {
        if (clock.Plays(at) && state.PartyCalls) clock.Add(at, macro);
        else if (!clock.Plays(at)) clock.Add(clock.StartsAt + ReadsIn, macro);
    }

    private void Call(string text) => PartyMacros.Call(world, Callers, text);
}
