using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu.P3Titan;

// One run's setup, every roll drawn here in the fight's order from the phase's own fork, each whether or not it is
// forced, so forcing one leaves the others as the seed had them. Below the rolls, what the run learns as it plays (the
// gaoled, and the hazards each cast lays down as it starts), which the strat reads. Bearings are compass degrees: 0 is
// north (-Z), 90 east (+X). The first jump's spots are written with Titan east of the middle and turned by
// FromJumpFrame, as upstream's Titan Gaols writes them.
public sealed class UwuP3TitanState
{
    private const string TitansRolls = "uwu-p3-titan";
    public const float JumpRadius = 14f;
    public const float FirstShrinkRadius = 16f;
    // The floor the second jump leaves: living players reach 11.7 y, and those past 12.4 y fall.
    public const float SecondShrinkRadius = 12f;
    public const float IfritFellRadius = 10f;
    public const float LandslideHalfWidth = 3f;
    public const float LandslideLength = 40f;
    public const float WeightRadius = 6f;
    public const float BuryRadius = 3f;
    public const float BurstRadius = 5f;
    public const float MerryGoRoundBombRadius = 4.24f;
    public const int Landslides = 5;

    // How many each Weight of the Land marks, wave by wave: two of four at the landing, two of two after the first
    // Tumults, three of two in the merry-go-round, three of four before the enrage. Any seat can be marked.
    public static readonly int[] WeightTargetCounts = [4, 4, 2, 2, 2, 2, 2, 4, 4, 4];

    // LPDU's gaol priority: tanks, melee, ranged, healers. The main tank is never gaoled.
    public static readonly PartyRole[] GaolPriority =
    [
        PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
        PartyRole.RegenHealer, PartyRole.ShieldHealer,
    ];

    public float IfritFell { get; }
    public float FirstJumpBearing { get; }
    public float SecondJumpBearing { get; }
    public int SafeSide { get; }
    // In priority order: the first stands on the bomb's side of the line, the last nearest Titan.
    public IReadOnlyList<PartyRole> GaolTargets { get; }
    public IReadOnlyList<int> LandslideRolls { get; }
    public IReadOnlyList<PartyRole>? LandslideBaitsPin { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> WeightTargets { get; }
    public PartyRole JailedHealer { get; }
    public int FirstMerryGoRoundBomb { get; }

    // The strat's picks the settings make.
    public PartyRole TakesIfritsLight { get; }
    public PartyRole TakesTitansLight { get; }
    public Automarkers Automarkers { get; }

    public HashSet<PartyRole> Jailed { get; } = [];
    public Dictionary<PartyRole, Vector2> Gaols { get; } = [];
    public List<Hazard> Hazards { get; } = [];
    public Vector2 TitanAt { get; set; }

    // Where the run starts (Start from), and when that is on the phase's clock, which runs from his landing; the
    // hazards' times are on it too.
    public UwuP3TitanPart StartsWith { get; }
    public float StartsAt => UwuP3TitanParts.FightClock(StartsWith);

    // A circle (Size its radius) or a line from Origin along Direction (Size its half-width), deciding whom it hits At.
    public readonly record struct Hazard(Vector2 Origin, Vector2 Direction, float Size, float At, bool IsLine)
    {
        // How far outside it the spot stands; negative inside.
        public float Clearance(Vector2 spot)
        {
            var offset = spot - Origin;
            if (!IsLine) return offset.Length() - Size;
            var along = Vector2.Dot(offset, Direction);
            if (along < 0f || along > LandslideLength) return MathF.Max(-along, along - LandslideLength);
            return MathF.Abs(offset.X * Direction.Y - offset.Y * Direction.X) - Size;
        }

        public bool Catches(Vector2 spot, float margin)
        {
            var offset = spot - Origin;
            if (!IsLine) return offset.Length() <= Size + margin;
            var along = Vector2.Dot(offset, Direction);
            if (along < -margin || along > LandslideLength + margin) return false;
            var across = MathF.Abs(offset.X * Direction.Y - offset.Y * Direction.X);
            return across <= Size + margin;
        }
    }

    public UwuP3TitanState(Rng rng, SimParty party, UwuP3TitanStateOverrides overrides)
    {
        var rolls = rng.Fork(TitansRolls);
        var ifritFell = rolls.Next(4);
        var firstJump = (UwuP3Cardinal)rolls.Next(4);
        var secondTurn = 1 + rolls.Next(3);
        var safeSide = rolls.NextBool() ? 1 : -1;
        var gaolOrder = rolls.Shuffle(GaolPriority);
        var landslides = Enumerable.Range(0, Landslides).Select(_ => rolls.Next(8)).ToList();
        var weights = WeightTargetCounts.Select(count => (IReadOnlyList<PartyRole>)rolls.Shuffle(PerRole.All.ToArray()).Take(count).ToList()).ToList();
        var healer = rolls.NextBool() ? PartyRole.RegenHealer : PartyRole.ShieldHealer;
        var firstBomb = rolls.Next(4);

        IfritFell = Bearing(-67.5f + 90f * (overrides.IfritFellPin ?? ifritFell));
        var first = overrides.FirstJump ?? firstJump;
        FirstJumpBearing = CardinalBearing(first);
        SecondJumpBearing = CardinalBearing(overrides.SecondJump ?? (UwuP3Cardinal)(((int)first + secondTurn) % 4));
        SafeSide = overrides.SafeSidePin ?? safeSide;
        GaolTargets = overrides.GaolTargetsPin ?? PickGaolTargets(gaolOrder, overrides.Gaol.Resolve(party.PlayerRole));
        LandslideRolls = landslides;
        LandslideBaitsPin = overrides.LandslideBaitsPin;
        WeightTargets = weights.Select((rolled, wave) => overrides.WeightTargetsPin is { } pin && wave < pin.Count ? pin[wave] : rolled).ToList();
        JailedHealer = overrides.HealerGaol switch
        {
            UwuP3Healer.H1 => PartyRole.RegenHealer,
            UwuP3Healer.H2 => PartyRole.ShieldHealer,
            _ => healer,
        };
        FirstMerryGoRoundBomb = overrides.FirstMerryGoRoundBombPin ?? firstBomb;
        TakesIfritsLight = overrides.TakesIfritsLight == UwuP3Ranged.R1 ? PartyRole.PhysRangedDps : PartyRole.CasterDps;
        TakesTitansLight = overrides.TakesTitansLight == UwuP3Melee.M2 ? PartyRole.MeleeDpsB : PartyRole.MeleeDpsA;
        Automarkers = overrides.Automarkers;
        StartsWith = StartFromSetting.Of(overrides.StartFrom, UwuP3TitanParts.All);
    }

    public Vector2 IfritsLight => At(IfritFell, IfritFellRadius);

    public IReadOnlyList<Vector2> UpheavalBombs =>
    [
        FromJumpFrame(new Vector2(-11f, 11f)),
        FromJumpFrame(new Vector2(-11f, -11f)),
        FromJumpFrame(new Vector2(-5f, 5f)),
        FromJumpFrame(new Vector2(-5f, -5f)),
        FromJumpFrame(new Vector2(-12f, -5f * SafeSide)),
    ];

    public Vector2 SixthBomb => FromJumpFrame(new Vector2(-12f, 5f * SafeSide));

    // The gaol line along Titan's axis, in priority order from the bomb's side.
    public Vector2 GaolSpot(int order) => FromJumpFrame(order switch
    {
        0 => new Vector2(-6.7f, 1.2f * SafeSide),
        1 => new Vector2(0f, 1.0f * SafeSide),
        _ => new Vector2(5.4f, 0.5f * SafeSide),
    });

    // The merry-go-round's bombs drop on the intercardinals 3 y each way from the middle, clockwise from the first.
    public Vector2 MerryGoRoundBomb(int order) => At(45f + 90f * ((FirstMerryGoRoundBomb + order) % 4), MerryGoRoundBombRadius);

    public Vector2 FromJumpFrame(Vector2 eastFrame) => Turn(eastFrame, FirstJumpBearing - 90f);

    public Vector2 FromSecondJumpFrame(Vector2 eastFrame) => Turn(eastFrame, SecondJumpBearing - 90f);

    public void AddCircle(Vector2 centre, float radius, float at) => Hazards.Add(new Hazard(centre, Vector2.Zero, radius, at, false));

    public void AddLine(Vector2 origin, float rotation, float at) =>
        Hazards.Add(new Hazard(origin, new Vector2(MathF.Sin(rotation), MathF.Cos(rotation)), LandslideHalfWidth, at, true));

    public static Vector2 At(float bearing, float radius)
    {
        var rad = float.DegreesToRadians(bearing);
        return new Vector2(radius * MathF.Sin(rad), -radius * MathF.Cos(rad));
    }

    public static float Bearing(float degrees) => (degrees % 360f + 360f) % 360f;

    public static float CardinalBearing(UwuP3Cardinal cardinal) => 90f * (int)cardinal;

    private static Vector2 Turn(Vector2 v, float degrees)
    {
        var (sin, cos) = MathF.SinCos(float.DegreesToRadians(degrees));
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    // The asked seats first, in the roll's order, then the roll's others; a seat asked to go without is skipped. Then
    // the three in the strat's priority.
    private static List<PartyRole> PickGaolTargets(IReadOnlyList<PartyRole> order, IReadOnlyList<(PartyRole Role, bool Value)> asked)
    {
        var wants = asked.Where(choice => choice.Value && choice.Role != PartyRole.MainTank).Select(choice => choice.Role).ToHashSet();
        var refuses = asked.Where(choice => !choice.Value).Select(choice => choice.Role).ToHashSet();
        return order.Where(wants.Contains)
            .Concat(order.Where(seat => !wants.Contains(seat) && !refuses.Contains(seat)))
            .Concat(order.Where(refuses.Contains))
            .Take(3)
            .OrderBy(seat => Array.IndexOf(GaolPriority, seat))
            .ToList();
    }
}
