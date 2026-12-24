using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ass.Silkie;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// How a scripted human plays its seat against Silkie: its pace, how late it reacts to what it sees, how far off its spots it
// stands, toward `AsideBearing`, and which end of the rows it takes as the tank or the healer (the strat's by default).
internal sealed record AssSilkieHumanPlay(PartyRole Seat, AssHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f, bool? WestEnd = null);

// It plays the party finder strat from what a player sees, on spots of its own: it reads the puffs' colours and her tail off
// the floor and steps to the nearest place clear of them.
internal sealed class AssSilkieHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;
    private const float Clear = 1.8f;

    private readonly AssSilkieHumanPlay play;
    private AssSilkieState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;

    private AssSilkieHuman(AssSilkieHumanPlay play) => this.play = play;

    public static ScenarioRun Play(AssSilkieHumanPlay play, int seed, Action<AssSilkieStateOverrides>? pin = null)
        => ScenarioRun.Execute(typeof(AssSilkieScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((AssSilkieStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            Probe = new AssSilkieHuman(play).Tick,
        });

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((AssSilkieScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(p, me), delta);
    }

    private Vector2 Her => Flat(state.Silkie!.Position);

    private Vector2 Ahead => new(MathF.Sin(state.Silkie!.Rotation), MathF.Cos(state.Silkie!.Rotation));

    private Vector2 Goal(ScenarioProbe p, SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        var at = Flat(me.Position);
        if (seen < 0.3f && state.StartsAt == 0f) return at;
        return seen switch
        {
            < 14.6f => Aside(Loose),
            < 19.7f => Aside(Her + Ahead * (play.Seat == MainTank ? 6.5f : -7f)),
            < 24.6f => Aside(Loose),
            < 30.8f => ByHer,
            < 43.4f => Aside(Loose),
            < 52.7f => Aside(Bearing(state.FirstSweep == AssSide.East ? 247.5f : 112.5f) * 6.5f),
            < 61.6f => Aside(Loose),
            < 67.0f => Moving(InTheLine(p, 0, SoapGoesTo)),
            < 68.4f when ImMarked(0) => Moving(InTheLine(p, 0, SoapGoesTo)),
            < 70.8f => ImMarked(0) ? Dodge(at, Her, reach: 9f, HerSoap(p, 0), thePuffsToo: false) : Dodge(at, FirstGreen, reach: 6f, HerSoap(p, 0), thePuffsToo: false),
            < 87.3f => Dodge(at, FirstGreen, reach: 6f, hers: null),
            < 106.4f => Aside(Loose),
            < 112.8f => Vector2.Zero,
            < 120.8f => BesideMyPuff,
            < 127.2f => Dodge(at, state.TethersTail == AssSuds.Green ? Vector2.Zero : BesideMyPuff, reach: 20f, hers: HerSpree),
            < 134.4f => Aside(Loose),
            < 139.5f => InTheLine(p, 1, state.SecondSoap == AssSuds.Yellow ? new(0f, 7.5f) : Bearing(135f) * 6f),
            < 141.2f => state.SecondSoap == AssSuds.Green ? at : InTheLine(p, 1, new(0f, 7.5f)),
            < 144.2f => state.SecondSoap == AssSuds.Yellow ? Her + MySide * 7.5f : Her,
            < 170.8f => Aside(Loose),
            < 187.1f => InTheDryColumn(at, seen),
            < 201.9f => AtTheRows,
            < 207.75f => Moving(InTheLine(p, 2, new Vector2(-Side(Her.X) * 17.3f, 0f))),
            < 209.4f => play.Seat == RegenHealer ? at : new(Math.Clamp(at.X, -10.5f, 10.5f), -6.8f),
            < 211.6f => Dodge(at, new(Math.Clamp(at.X, -10.5f, 10.5f), -6.8f), reach: 5f, HerSoap(p, 2), thePuffsToo: false),
            < 226.3f => InTheNorthCorner,
            < 231.7f => Dodge(at, InTheNorthCorner, reach: 7f, hers: HerSpree),
            < 237.4f => InTheNorthCorner,
            < 242.4f => ByHer,
            < 256.4f => new(0f, -8f),
            < 263.6f => Aside(new(AwayFromTheSweep * 5f, -9.5f)),
            < 265.2f => new(AwayFromTheSweep * 6.2f, -15f),
            < 274.4f => Dodge(at, new(AwayFromTheSweep * 0.5f, -17f), reach: 6f, hers: HerSpree),
            _ => new(0f, -8f),
        };
    }

    private Vector2 Loose => play.Seat switch
    {
        MainTank => new(0f, -6f),
        MeleeDpsA => new(0f, 5f),
        RegenHealer => new(-4f, 8f),
        _ => new(4f, 8f),
    };

    private Vector2 Quarter => new(play.Seat is MainTank or RegenHealer ? -1f : 1f, play.Seat is MainTank or MeleeDpsA ? -1f : 1f);

    private float AwayFromTheSweep => state.LastSweep == AssSide.East ? -1f : 1f;

    // Beside her on the side with the most floor behind it, so that it lands inside.
    private Vector2 ByHer
    {
        get
        {
            var toTheMiddle = Her.Length() < 6f ? Quarter : -Her;
            return Her + Vector2.Normalize(toTheMiddle) * 1.3f;
        }
    }

    private AssPuffComes Washed => state.FirstPuffs[state.FirstSweep == AssSide.East ? 2 : 1];

    private AssPuffComes Kept => state.FirstPuffs[state.FirstSweep == AssSide.East ? 1 : 2];

    // With a blue one left the soap takes the puff the sweep washed and the north one stays green, with a yellow one the other
    // way round.
    private Vector2 SoapGoesTo => (Kept.Colour == AssSuds.Blue ? Washed : state.FirstPuffs[0]).Stands * 1.05f;

    private Vector2 FirstGreen => (Kept.Colour == AssSuds.Blue ? state.FirstPuffs[0] : Washed).Stands;

    private Vector2 InTheLine(ScenarioProbe p, int soap, Vector2 end)
    {
        if (state.SoapsOn[soap] == play.Seat) return end;
        var before = PartySeats.Light.Roles.Where(role => role != state.SoapsOn[soap]).ToList();
        return Vector2.Lerp(Her, end, 0.3f + 0.2f * before.IndexOf(play.Seat));
    }

    // Keeps stepping to and fro across the line as a blue soap comes, or it is frozen.
    private Vector2 Moving(Vector2 spot)
    {
        var along = spot - Her;
        if (along.Length() < 0.1f) return spot;
        var across = Vector2.Normalize(new Vector2(-along.Y, along.X));
        return spot + across * (clock.Now % 0.5f < 0.25f ? 0.8f : -0.8f);
    }

    private Vector2 BesideMyPuff
    {
        get
        {
            var puff = state.TetheredPuffs.Single(one => one.TetheredTo == play.Seat);
            var outward = Vector2.Normalize(puff.Stands);
            var clockwise = new Vector2(-outward.Y, outward.X);
            var corner = puff.Stands is { X: not 0f, Y: not 0f };
            var way = (state.TethersTail, puff.Colour, corner) switch
            {
                (AssSuds.Blue, _, true) or (AssSuds.Blue, AssSuds.Blue, _) or (AssSuds.Green, AssSuds.Yellow, _) => outward,
                (AssSuds.Green, AssSuds.Blue, true) => new Vector2(MathF.Sign(puff.Stands.X), 0f),
                _ => clockwise,
            };
            return puff.Stands + way * 4.7f;
        }
    }

    // Tank behind her, healer ahead, melee on her left, ranged on her right, as the bots spread.
    private Vector2 MySide => play.Seat switch
    {
        MainTank => -Ahead,
        RegenHealer => Ahead,
        MeleeDpsA => new Vector2(Ahead.Y, -Ahead.X),
        _ => new Vector2(-Ahead.Y, Ahead.X),
    };

    private float Column => AssSilkieState.ColumnsAt[(int)state.DryColumn];

    private Vector2 InTheDryColumn(Vector2 at, float seen)
    {
        var spot = new Vector2(Column, play.Seat switch { MainTank => -6f, MeleeDpsA => 3.5f, PhysRangedDps => 6f, _ => 8.5f });
        return seen < 181.4f ? spot : Dodge(at, new Vector2(Column, 0f), reach: 9f, hers: HerSpree);
    }

    private Vector2 AtTheRows
    {
        get
        {
            var healersEnd = state.DryColumn == AssColumn.Fourth ? 1f : -1f;
            if (play.WestEnd is { } west) healersEnd = west == (play.Seat == RegenHealer) ? -1f : 1f;
            return play.Seat switch
            {
                MainTank => new(-healersEnd * 17.3f, 0f),
                RegenHealer => new(healersEnd * 17.3f, 0f),
                MeleeDpsA => new(-healersEnd * 4f, 0f),
                _ => new(healersEnd * 4f, 0f),
            };
        }
    }

    private Vector2 InTheNorthCorner => play.Seat == MainTank ? new(Side(Her.X) * 18.3f, -16.7f) : new(Side(Her.X) * 18.2f, -11f);

    // ---- what is about to go off

    private (AssSuds Colour, Vector2 At, float Facing)? HerSpree => state.Tail is { } tail ? (tail, Her, state.Silkie!.Rotation) : null;

    private bool ImMarked(int soap) => state.SoapsOn[soap] == play.Seat;

    // She lands on the marked player, so the others read her there before she is.
    private (AssSuds Colour, Vector2 At, float Facing)? HerSoap(ScenarioProbe p, int soap)
    {
        var landed = clock.Now >= (soap == 0 ? 68.4f : 209.4f);
        return (AssSuds.Blue, landed || p.Member(state.SoapsOn[soap]) is not { } marked ? Her : Flat(marked.Position), state.Silkie!.Rotation);
    }

    private const float LooksEvery = 0.1f;
    private float lookedAt = float.NegativeInfinity;
    private Vector2 goes;

    // Nearest to where it stands, among the places near `there` with room to spare, or with the most room there is.
    private Vector2 Dodge(Vector2 at, Vector2 there, float reach, (AssSuds Colour, Vector2 At, float Facing)? hers, bool thePuffsToo = true)
    {
        if (clock.Now - lookedAt < LooksEvery) return goes;
        lookedAt = clock.Now;
        var what = state.Puffs.Where(puff => thePuffsToo && puff.Colour is not null).Select(puff => (puff.Colour!.Value, Flat(puff.Stands.Position), puff.Stands.Rotation)).ToList();
        if (hers is { } her) what.Add(her);
        var places = new List<(Vector2 Spot, float Room)>();
        var step = reach > 10f ? 1f : 0.5f;
        for (var x = -reach; x <= reach; x += step)
            for (var z = -reach; z <= reach; z += step)
                if (there + new Vector2(x, z) is var spot && MathF.Max(MathF.Abs(spot.X), MathF.Abs(spot.Y)) < 19.3f)
                    places.Add((spot, what.Count == 0 ? 99f : what.Min(one => Room(spot, one.Item1, one.Item2, one.Item3))));
        var enough = MathF.Min(Clear, places.Max(place => place.Room) - 0.1f);
        return goes = places.Where(place => place.Room >= enough).MinBy(place => Vector2.Distance(place.Spot, at) + Vector2.Distance(place.Spot, there)).Spot;
    }

    // How far a spot is from what `colour` does from `from`: outside the cross's arms, inside the donut's hole, between the cones.
    private static float Room(Vector2 spot, AssSuds colour, Vector2 from, float facing)
    {
        var off = spot - from;
        if (colour == AssSuds.Green) return 5f - off.Length();
        var (sin, cos) = MathF.SinCos(facing);
        var turned = new Vector2(MathF.Abs(off.X * cos - off.Y * sin), MathF.Abs(off.X * sin + off.Y * cos));
        if (colour == AssSuds.Blue) return MathF.Min(turned.X, turned.Y) - 5f;
        var bearing = MathF.Atan2(turned.X, turned.Y);
        var fromTheCone = MathF.Min(MathF.Abs(bearing - MathF.PI / 8f), MathF.Abs(bearing - MathF.PI * 3f / 8f));
        var room = off.Length() * MathF.Sin(fromTheCone);
        return bearing is > MathF.PI / 8f and < MathF.PI * 3f / 8f ? -room : room;
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        ((FakeLocalPlayerInput)Natives.PlayerInput).MovementInputActive = far >= 0.01f;
        if (far < 0.01f) return;
        var speed = play.Pace == AssHumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot) => play.Aside == 0f ? spot : spot + Bearing(play.AsideBearing) * play.Aside;

    private static float Side(float x) => x < 0f ? -1f : 1f;

    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
