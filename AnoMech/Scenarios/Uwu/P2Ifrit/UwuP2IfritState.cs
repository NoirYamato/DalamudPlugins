using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu.P2Ifrit;

// One run's setup, every roll drawn here in the fight's order from the phase's own fork, each whether or not it is
// forced, so forcing one leaves the others as the seed had them. Below the rolls, what the run learns as it plays (the
// nails' stacks), which the strat reads. Bearings are compass degrees: 0 is north (-Z), 90 east (+X).
public sealed class UwuP2IfritState
{
    private const string IfritsRolls = "uwu-p2-ifrit";
    public const float EdgeRadius = 19.5f;
    public const float OpeningSafeRadius = 17f;
    public const int NailStacksToCharge = 2;

    private static readonly PartyRole[] Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly PartyRole[] Dps = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];
    private static readonly PartyRole[] NonHealers = PerRole.All.Where(seat => !UwuP2IfritStateOverrides.IsHealer(seat)).ToArray();

    // Where the Radiant Plumes go off: the intercardinals 15.56 y out and the cardinals 7 y out, then one 18 y out on
    // north or south and one on east or west.
    private const float PlumeIntercardinalRadius = 15.56f;
    private const float PlumeCardinalRadius = 7f;
    private const float PlumeOuterRadius = 18f;

    public UwuP2Cardinal OpeningDash { get; }
    public IReadOnlyList<Vector2> RadiantPlumes { get; }
    public Vector2 OpeningSafeSpot { get; }

    // The nails' frame: relative north lies between the close pair, and the front is the close pair's intercardinal.
    public UwuP2Nails Nails { get; }
    public float RelativeNorth { get; }
    public float Front => Bearing(RelativeNorth + 22.5f);
    // In the order the party kills them: south-east, south-west, north-east, north-west.
    public IReadOnlyList<float> NailBearings { get; }

    public PartyRole FettersDps { get; }
    public PartyRole HowlFirst { get; }
    public PartyRole HowlSecond { get; }
    public PartyRole HowlThird => Other(HowlSecond);
    public IReadOnlyList<PartyRole> FlamingCrushTargets { get; }
    public int BlueDash { get; }

    // The strat's picks the settings make.
    public PartyRole EruptsSouthEast { get; }
    public PartyRole EruptsSouthWest => EruptsSouthEast == PartyRole.PhysRangedDps ? PartyRole.CasterDps : PartyRole.PhysRangedDps;

    public int[] NailStacks { get; } = new int[4];

    // Where the run starts (Start from), and when that is on the phase's clock, which runs from the pull.
    public UwuP2IfritPart StartsWith { get; }
    public float StartsAt => UwuP2IfritParts.FightClock(StartsWith);

    public UwuP2IfritState(Rng rng, SimParty party, UwuP2IfritStateOverrides overrides)
    {
        var rolls = rng.Fork(IfritsRolls);
        var opening = (UwuP2Cardinal)rolls.Next(4);
        var plumeNorth = rolls.NextBool();
        var plumeEast = rolls.NextBool();
        var nails = (UwuP2Nails)rolls.Next(4);
        var howlFirst = Healers[rolls.Next(Healers.Length)];
        var howlSecond = Healers[rolls.Next(Healers.Length)];
        var fetters = Dps[rolls.Next(Dps.Length)];
        var crushOrder = rolls.Shuffle(NonHealers);
        var blue = rolls.Next(4);

        OpeningDash = overrides.OpeningDash ?? opening;
        RadiantPlumes = Plumes(plumeNorth, plumeEast);
        var flank = (int)OpeningDash % 2 == 0 ? (plumeEast ? 270f : 90f) : (plumeNorth ? 180f : 0f);
        OpeningSafeSpot = At(flank, OpeningSafeRadius);

        Nails = overrides.Nails ?? nails;
        RelativeNorth = 22.5f + 90f * (int)Nails;
        NailBearings = [Bearing(RelativeNorth + 112.5f), Bearing(RelativeNorth + 247.5f), Bearing(RelativeNorth + 22.5f), Bearing(RelativeNorth - 22.5f)];

        FettersDps = fetters;
        HowlFirst = overrides.FirstSearingWind is { } first ? Healer(first) : howlFirst;
        HowlSecond = overrides.SecondSearingWindPin is { } second ? Healer(second) : howlSecond;
        FlamingCrushTargets = overrides.FlamingCrushTargetsPin ?? PickCrushTargets(crushOrder, overrides.FlamingCrush.Resolve(party.PlayerRole));
        BlueDash = overrides.BlueDash is { } forced ? Math.Clamp(forced, 0, 3) : blue;
        EruptsSouthEast = overrides.EruptionSides == UwuP2RangedSide.R1SouthWest ? PartyRole.CasterDps : PartyRole.PhysRangedDps;
        StartsWith = StartFromSetting.Of(overrides.StartFrom, UwuP2IfritParts.All);
    }

    public float Relative(float degrees) => Bearing(RelativeNorth + degrees);

    public float FromFront(float degrees) => Bearing(Front + degrees);

    public static Vector2 At(float bearing, float radius)
    {
        var rad = float.DegreesToRadians(bearing);
        return new Vector2(radius * MathF.Sin(rad), -radius * MathF.Cos(rad));
    }

    public static float Bearing(float degrees) => (degrees % 360f + 360f) % 360f;

    public static float CardinalBearing(UwuP2Cardinal cardinal) => 90f * (int)cardinal;

    // The nails stand 10 y out on the cardinals, 7 y each way on the intercardinals.
    public static Vector2 NailSpot(float bearing) => At(bearing, bearing % 90f == 0f ? 10f : 7f * MathF.Sqrt(2f));

    private static PartyRole Healer(UwuP2Healer healer) => healer == UwuP2Healer.H1 ? PartyRole.RegenHealer : PartyRole.ShieldHealer;

    private static PartyRole Other(PartyRole healer) => healer == PartyRole.RegenHealer ? PartyRole.ShieldHealer : PartyRole.RegenHealer;

    private static List<Vector2> Plumes(bool north, bool east)
    {
        var plumes = new List<Vector2>();
        for (var bearing = 45f; bearing < 360f; bearing += 90f) plumes.Add(At(bearing, PlumeIntercardinalRadius));
        for (var bearing = 0f; bearing < 360f; bearing += 90f) plumes.Add(At(bearing, PlumeCardinalRadius));
        plumes.Add(At(north ? 0f : 180f, PlumeOuterRadius));
        plumes.Add(At(east ? 90f : 270f, PlumeOuterRadius));
        return plumes;
    }

    // The asked seats first, in the roll's order, then the roll's others; a seat asked to go without is skipped.
    private static List<PartyRole> PickCrushTargets(IReadOnlyList<PartyRole> order, IReadOnlyList<(PartyRole Role, bool Value)> asked)
    {
        var wants = asked.Where(choice => choice.Value && !UwuP2IfritStateOverrides.IsHealer(choice.Role)).Select(choice => choice.Role).ToHashSet();
        var refuses = asked.Where(choice => !choice.Value).Select(choice => choice.Role).ToHashSet();
        return order.Where(wants.Contains)
            .Concat(order.Where(seat => !wants.Contains(seat) && !refuses.Contains(seat)))
            .Concat(order.Where(refuses.Contains))
            .Take(2)
            .ToList();
    }
}
