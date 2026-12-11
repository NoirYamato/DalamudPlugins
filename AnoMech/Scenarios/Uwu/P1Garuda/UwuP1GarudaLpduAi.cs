using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.P1Garuda.UwuP1GarudaScenario;

namespace AnoMech.Scenarios.Uwu.P1Garuda;

public sealed class UwuP1GarudaLpduAi : IScenarioAi<UwuP1GarudaState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float PlanSpeed = 6f;
    private const float ReactionDelay = 0.3f;
    private const float SearchStep = 0.5f;
    private const int SearchSteps = 16;
    private const float PuddleMargin = 1.3f;
    private const float ArenaReach = 17.5f;
    private const float Spread = 0.5f;
    private const float TightSpread = 0.4f;
    private const float SongInterceptRadius = 10.6f;
    private const float SongInterceptOuterRadius = 11.3f;
    private const float SongInterceptLead = 2f;
    private const float WheelReachClear = 10.8f;

    private static readonly Vector2 MainTankPulls = new(0f, -11f);
    private static readonly Vector2 OffTankIntercepts = new(0f, -3.6f);
    private static readonly Vector2 PartyAtThePull = new(0f, -1f);
    private static readonly Vector2 SongHealerRunsTo = new(0f, 6.5f);
    private static readonly Vector2 MainTankEastOfC = new(4.5f, 7f);
    private static readonly Vector2 BehindGarudaOnC = new(-4f, 7.5f);
    private static readonly Vector2 SpinyOnD = new(-9.5f, 1f);
    private static readonly Vector2 PartyWaitsForTheBubble = new(-3.5f, 3.5f);
    private static readonly Vector2 MainTankWaitsForTheBubble = new(-2.5f, -1.5f);
    private static readonly Vector2 SouthOfFour = new(0f, 2f);
    private static readonly Vector2 MainTankNorthOfGaruda = new(0f, -3.5f);
    private static readonly Vector2 WaymarkThree = new(7.817f, 6.197f);
    private static readonly Vector2 MainTankWaitsNorth = new(0f, -10.5f);
    private static readonly Vector2 OffTankWaitsSouth = new(3f, 10f);
    private static readonly Vector2 PartyForTheTethers = new(0f, 3f);
    private static readonly Vector2 WaymarkB = new(6.875f, 0f);
    private static readonly Vector2 WaymarkD = new(-7.125f, 0f);
    private static readonly Vector2 OutOfTheWheel = new(0f, WheelReachClear);
    private static readonly Vector2 StackBehindGaruda = new(0f, 4f);

    private static readonly PartyRole[] InsideForTheFirstFriction =
        [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.PhysRangedDps, PartyRole.CasterDps];
    private static readonly UwuP1Cardinal[] MainTankSides = [UwuP1Cardinal.North, UwuP1Cardinal.West, UwuP1Cardinal.East];
    private static readonly UwuP1Cardinal[] OffTankSides = [UwuP1Cardinal.South, UwuP1Cardinal.East, UwuP1Cardinal.West];

    private UwuP1GarudaState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;

    public void Run(UwuP1GarudaState s, SimWorld w)
    {
        state = s;
        world = w;
        ai = new AiManager(world);

        world.Events.Add(0f, () => PutEveryoneOn(ThePull()));
        ai.Move(0.1f, ThePull, jitter: 0.1f);
        ai.Move(5.6f, () => Only(state.MistralSongHealer, SongHealerRunsTo), jitter: 0.1f);
        ai.Move(10.8f, () => Plan(10.8f, GarudaToCWithTheSpinyOnD()));
        ai.Move(34.6f, () => Plan(34.6f, WaitForTheBubble()));
        ai.Move(40.2f, () => Plan(40.2f, AcrossTheBubblesEdge()), jitter: 0.1f);
        ai.Move(51.9f, () => Plan(51.9f, EveryoneJustOutsideTheBubble()), jitter: 0.1f);
        ai.Move(58.0f, () => Plan(58.0f, IntoTheBubble(state.CleansesFirst)), jitter: 0.1f);
        ai.Move(61.6f, () => Plan(61.6f, IntoTheBubble(state.CleansesSecond)), jitter: 0.1f);
        ai.Move(63.5f, () => Plan(63.5f, SouthOfFourForAerialBlast()));
        ai.Move(69.5f, () => Plan(69.5f, SouthOfFourForAerialBlast()));
        ai.Move(72.6f, () => Plan(72.6f, SouthOfFourForAerialBlast()));
        ai.Move(90.5f, () => Plan(90.5f, OnThreeForTheSisters()));
        ai.Move(94.6f, () => Plan(94.6f, TanksInterceptTheSistersSongs()), jitter: 0.1f);
        ai.Move(99.9f, () => Plan(99.9f, SpotsForTheTethers()));
        ai.Move(101.9f, () => Plan(101.9f, SpotsForTheTethers()));
        ai.Move(105.6f, () => Plan(105.6f, SpotsForTheTethers()), jitter: 0.1f);
        ai.Move(127.3f, () => Plan(127.3f, BackToTheParty()));
        ai.Move(129.5f, () => Plan(129.5f, BackToTheParty()));
        ai.Move(144.0f, () => Plan(144.0f, Everyone(OutOfTheWheel, Spread)));
        ai.Move(150.4f, () => Plan(150.4f, Everyone(StackBehindGaruda, TightSpread)), jitter: 0.1f);
        ai.Move(155.6f, () => Only(PartyRole.MainTank, MainTankNorthOfGaruda));
        ai.Move(168.7f, () => Only(state.TakesTheLight, Vector2.Zero), jitter: 0f);
    }

    private IAiMove ThePull()
    {
        var spots = Ring(PartyAtThePull, Spread);
        spots[(int)PartyRole.MainTank] = MainTankPulls;
        spots[(int)PartyRole.OffTank] = OffTankIntercepts;
        return AiMove.Create(spots).NaturalOrder();
    }

    private void PutEveryoneOn(IAiMove spots)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(new Vector3(0f, 0f, -7f)));
        }
    }

    private Vector2?[] GarudaToCWithTheSpinyOnD()
    {
        var spots = Ring(BehindGarudaOnC, Spread);
        spots[(int)PartyRole.MainTank] = MainTankEastOfC;
        spots[(int)PartyRole.OffTank] = SpinyOnD;
        return spots;
    }

    private Vector2?[] WaitForTheBubble()
    {
        var spots = Ring(PartyWaitsForTheBubble, Spread);
        spots[(int)PartyRole.MainTank] = MainTankWaitsForTheBubble;
        spots[(int)PartyRole.OffTank] = Here(PartyRole.OffTank);
        return spots;
    }

    private Vector2 Here(PartyRole seat) => world.Party.Get(seat) is { } member ? Flat(member.Position) : Vector2.Zero;

    private Vector2 BubbleCentre => state.Bubble ?? state.BubbleWas ?? Vector2.Zero;

    private Vector2 OutOfTheBubbleTowardTheMiddle
    {
        get
        {
            var centre = BubbleCentre;
            return centre.Length() > 1f ? -Vector2.Normalize(centre) : Vector2.UnitX;
        }
    }

    private Vector2 BubbleRing(float fromItsEdge) => BubbleCentre + OutOfTheBubbleTowardTheMiddle * (BubbleRadius + fromItsEdge);

    private Vector2?[] AcrossTheBubblesEdge()
    {
        var spots = new Vector2?[8];
        foreach (var seat in PerRole.All)
            spots[(int)seat] = BubbleRing(InsideForTheFirstFriction.Contains(seat) ? -1f : 1f) + SpreadOffset((int)seat, TightSpread);
        return spots;
    }

    private Vector2?[] EveryoneJustOutsideTheBubble()
    {
        var spots = new Vector2?[8];
        foreach (var seat in PerRole.All) spots[(int)seat] = BubbleRing(1f) + SpreadOffset((int)seat, TightSpread);
        return spots;
    }

    private Vector2?[] IntoTheBubble(PartyRole cleanser)
    {
        var spots = new Vector2?[8];
        spots[(int)cleanser] = BubbleRing(-2.5f);
        return spots;
    }

    private Vector2?[] SouthOfFourForAerialBlast()
    {
        var spots = Ring(SouthOfFour, Spread);
        spots[(int)PartyRole.MainTank] = MainTankNorthOfGaruda;
        return spots;
    }

    private Vector2?[] OnThreeForTheSisters()
    {
        var spots = Ring(WaymarkThree, Spread);
        spots[(int)PartyRole.MainTank] = MainTankWaitsNorth;
        spots[(int)PartyRole.OffTank] = OffTankWaitsSouth;
        return spots;
    }

    private Vector2?[] TanksInterceptTheSistersSongs()
    {
        var spots = OnThreeForTheSisters();
        var cardinals = state.SisterCardinals;
        var mainTanks = MainTankSides.First(cardinals.Contains);
        var offTanks = OffTankSides.First(side => cardinals.Contains(side) && side != mainTanks);
        spots[(int)PartyRole.MainTank] = Intercept(mainTanks);
        spots[(int)PartyRole.OffTank] = Intercept(offTanks);
        return spots;
    }

    private Vector2 Intercept(UwuP1Cardinal side)
    {
        var sister = UwuP1GarudaState.Towards(side) * SisterSongsFrom;
        var singer = state.SisterCardinals.ToList().IndexOf(side);
        var target = Here(state.SistersSongTargets[singer]);
        var length = Vector2.Distance(sister, target);
        var along = MathF.Min(CrossesRadius(sister, target, SongInterceptRadius), 1f - SongInterceptLead / length);
        if ((sister + (target - sister) * along).Length() > SongInterceptOuterRadius) along = CrossesRadius(sister, target, SongInterceptOuterRadius);
        return sister + (target - sister) * along;
    }

    private static float CrossesRadius(Vector2 from, Vector2 to, float radius)
    {
        var d = to - from;
        var a = Vector2.Dot(d, d);
        var b = 2f * Vector2.Dot(from, d);
        var c = Vector2.Dot(from, from) - radius * radius;
        var disc = b * b - 4f * a * c;
        if (disc < 0f) return 1f;
        return Math.Clamp((-b - MathF.Sqrt(disc)) / (2f * a), 0f, 1f);
    }

    private Vector2?[] SpotsForTheTethers()
    {
        var spots = Ring(PartyForTheTethers, Spread);
        spots[(int)PartyRole.MainTank] = MainTankNorthOfGaruda;
        spots[(int)PartyRole.OffTank] = WaymarkB;
        spots[(int)PartyRole.CasterDps] = WaymarkD;
        return spots;
    }

    private Vector2?[] BackToTheParty()
    {
        var spots = Ring(PartyForTheTethers, Spread);
        spots[(int)PartyRole.MainTank] = MainTankNorthOfGaruda;
        return spots;
    }

    private static Vector2?[] Everyone(Vector2 spot, float spread) => Ring(spot, spread);

    private static Vector2?[] Ring(Vector2 anchor, float spread)
    {
        var spots = new Vector2?[8];
        for (var slot = 0; slot < 8; slot++) spots[slot] = anchor + SpreadOffset(slot, spread);
        return spots;
    }

    private static Vector2 SpreadOffset(int slot, float spread)
    {
        var angle = slot * MathF.PI / 4f;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * spread;
    }

    private static IAiMove Only(PartyRole seat, Vector2 spot)
    {
        var spots = new Vector2?[8];
        spots[(int)seat] = spot;
        return AiMove.Create(spots).NaturalOrder();
    }

    private IAiMove Plan(float now, Vector2?[] spots)
    {
        var depart = now + ReactionDelay;
        var planned = (Vector2?[])spots.Clone();
        for (var slot = 0; slot < 8; slot++)
        {
            if (spots[slot] is not { } preferred || world.Party.Get(slot) is not { } member || !member.IsAlive()) continue;
            planned[slot] = NearestClear(preferred, Flat(member.Position), now, depart) ?? preferred;
        }
        return AiMove.Create(planned).NaturalOrder();
    }

    private Vector2? NearestClear(Vector2 preferred, Vector2 from, float now, float depart)
    {
        var hazards = state.Puddles.Where(puddle => puddle.LandsAt > now).ToList();
        if (hazards.Count == 0) return preferred;
        Vector2? best = null;
        var bestShift = float.MaxValue;
        for (var i = -SearchSteps; i <= SearchSteps; i++)
            for (var j = -SearchSteps; j <= SearchSteps; j++)
            {
                var offset = new Vector2(i, j) * SearchStep;
                var shift = offset.Length();
                var spot = preferred + offset;
                if (shift > SearchSteps * SearchStep || shift >= bestShift || spot.Length() > ArenaReach) continue;
                if (!hazards.All(puddle => ClearAsItLands(from, spot, depart, puddle))) continue;
                best = spot;
                bestShift = shift;
            }
        return best;
    }

    private static bool ClearAsItLands(Vector2 from, Vector2 to, float depart, UwuP1GarudaState.Puddle puddle)
    {
        var distance = Vector2.Distance(from, to);
        var direction = distance > 0.01f ? (to - from) / distance : Vector2.Zero;
        var walked = MathF.Min(distance, PlanSpeed * MathF.Max(0f, puddle.LandsAt - depart));
        return Vector2.Distance(from + direction * walked, puddle.Centre) > puddle.Radius + PuddleMargin;
    }

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
}
