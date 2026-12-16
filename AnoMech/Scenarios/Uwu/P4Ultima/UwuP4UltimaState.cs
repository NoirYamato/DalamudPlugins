using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

// One run's setup, every roll drawn here in the fight's order from the phase's own fork, each whether or not it is
// forced or its part is played, so forcing one leaves the others as the seed had them. Below the rolls, what the run
// learns as it plays (the hazards each cast lays down as it starts, and where the bosses stand), which the strat reads.
// Bearings are compass degrees: 0 is north (-Z), 90 east (+X). Corners are the intercardinals from north-east
// clockwise, cardinals from north clockwise.
public sealed class UwuP4UltimaState
{
    private const string UltimasRolls = "uwu-p4-ultima";
    public const float GarudaOut = 3f * 1.41421356f;
    public const float UltimaOut = 12f * 1.41421356f;
    public const float IfritOut = 13.7f * 1.41421356f;
    public const float TitanOut = 17f;
    public const float TitanShift = 3f;
    public const float TitanActive2Out = 13.7f * 1.41421356f;
    public const float CrossOut = 19.374725f;
    public const int FeatherRainTargets = 5;
    public const int WeightSets = 3;
    public const int RouletteEruptionCount = 3;
    public const int WeightTargets = 4;

    public UwuP4Parts Parts { get; }

    // Predation: where each stands, and which way Titan's 3 y shift goes, clockwise (1) or back (-1).
    public int GarudaCorner { get; }
    public int UltimaCorner { get; }
    public int IfritCorner { get; }
    public int TitanCardinal { get; }
    public int TitanShiftSide { get; }
    public IReadOnlyList<PartyRole> PredationFeatherRain { get; }

    // Predation's second half: the Infernal Fetters' DPS, the first bomb of the six clockwise round the middle, the
    // landslides' targets as rolls into whoever is alive, and the two Feather Rains' targets. Titan always comes back
    // south-west, 135 degrees round from Ifrit in the north.
    public PartyRole FettersDps { get; }
    public const int Active2TitanCorner = 2;
    public int FirstBomb { get; }
    public int TitanLandslideRoll { get; }
    public int UltimaLandslideRoll { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Active2FeatherRains { get; }

    // Annihilation: Ifrit's south corner (Titan takes the other), the Flaming Crush DPS, the Searing Wind healer, the
    // order each Weight of the Land set and each Feather Rain takes its targets in (the first alive and not spared), and
    // whom each orb left unpopped goes after, as a roll into whoever is alive.
    public bool AnnihilationIfritSouthWest { get; }
    public PartyRole FlamingCrushDps { get; }
    public PartyRole SearingWindHealer { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Weights { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> AnnihilationFeatherRains { get; }
    public IReadOnlyList<int> OrbChaseRolls { get; }

    // Suppression: the non-tanks' duties (Light Pillar, two Mistral Songs, two Eruptions, then the gaol, whom the first
    // two Eruptions also follow), the lasers in order (each its own roll, so a side can come twice; UNVERIFIED that all
    // three can be alike), three Feather Rains (the first two never on the gaoled), whom Titan's Landslide turns to, and
    // the Flaming Crush DPS.
    public IReadOnlyList<PartyRole> SuppressionDuties { get; }
    public PartyRole LightPillar => SuppressionDuties[0];
    public IReadOnlyList<PartyRole> MistralSongs => [SuppressionDuties[1], SuppressionDuties[2]];
    public IReadOnlyList<PartyRole> Eruptions => [SuppressionDuties[3], SuppressionDuties[4]];
    public PartyRole Gaoled => SuppressionDuties[5];
    public IReadOnlyList<uint> Lasers { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> SuppressionFeatherRains { get; }
    public PartyRole SuppressionLandslideAt { get; }
    public PartyRole SuppressionCrushDps { get; }

    // The roulette: the primals' order after Aetheric Boom, the three Viscous holders in the order theirs run out, the
    // Feather Rain Garuda leaves, the three Ifrit's Eruptions follow and the order Titan's Weights take their four from,
    // the same four for all three sets.
    public IReadOnlyList<UwuP4Primal> Roulette { get; }
    public IReadOnlyList<PartyRole> RouletteViscous { get; }
    public IReadOnlyList<PartyRole> RouletteFeatherRain { get; }
    public IReadOnlyList<PartyRole> RouletteEruptions { get; }
    public IReadOnlyList<PartyRole> RouletteWeights { get; }

    // The strat's picks the settings make.
    public PartyRole TakesGarudasLight { get; }
    public PartyRole TakesIfritsLight { get; }
    public PartyRole TakesTitansLight { get; }
    public PartyRole AnnihilationMelee { get; }
    public PartyRole TankLimitBreak { get; }
    public IReadOnlyList<PartyRole> SuppressionLineup { get; }

    public List<Hazard> Hazards { get; } = [];
    public Vector2 UltimaAt { get; set; }
    public Vector2? TitanAt { get; set; }

    public enum Shape { Circle, Donut, Rect }

    // A circle (Size its radius), a donut (Inner to Size) or a rect from Origin along Direction for Length (Size its
    // half-width), deciding whom it hits At.
    public readonly record struct Hazard(Shape Kind, Vector2 Origin, Vector2 Direction, float Size, float Length, float Inner, float At)
    {
        // How far outside it the spot stands; negative inside.
        public float Clearance(Vector2 spot)
        {
            var offset = spot - Origin;
            switch (Kind)
            {
                case Shape.Circle:
                    return offset.Length() - Size;
                case Shape.Donut:
                    var r = offset.Length();
                    return MathF.Max(Inner - r, r - Size);
                default:
                    var along = Vector2.Dot(offset, Direction);
                    var across = MathF.Abs(offset.X * Direction.Y - offset.Y * Direction.X);
                    return MathF.Max(MathF.Max(-along, along - Length), across - Size);
            }
        }

        public bool Catches(Vector2 spot, float margin) => Clearance(spot) <= margin;
    }

    public UwuP4UltimaState(Rng rng, SimParty party, UwuP4UltimaStateOverrides overrides)
    {
        var first = overrides.Parts?.First ?? StartFromSetting.Of(overrides.StartFrom, UwuP4Parts.All);
        var last = overrides.Parts?.Last ?? UwuP4Parts.Whole.Last;
        Parts = new UwuP4Parts(first, last < first ? first : last);

        var rolls = rng.Fork(UltimasRolls);
        var garuda = rolls.Next(4);
        var ultima = rolls.Next(4);
        var ifritStep = 1 + rolls.Next(3);
        var titan = rolls.Next(4);
        var titanSide = rolls.NextBool() ? 1 : -1;
        var predationRain = Rain(rolls);
        var fetters = rolls.Shuffle(Dps).First();
        var firstBomb = rolls.Next(6);
        var titanLandslide = rolls.Next(8);
        var ultimaLandslide = rolls.Next(8);
        var active2Rains = new[] { Rain(rolls), Rain(rolls) };
        var ifritSouthWest = rolls.NextBool();
        var crush = rolls.Shuffle(Dps).First();
        var searingWind = rolls.NextBool() ? PartyRole.RegenHealer : PartyRole.ShieldHealer;
        var weights = Enumerable.Range(0, WeightSets).Select(_ => (IReadOnlyList<PartyRole>)rolls.Shuffle(PerRole.All.ToArray()).ToList()).ToList();
        var annihilationRains = new[] { (IReadOnlyList<PartyRole>)rolls.Shuffle(PerRole.All.ToArray()).ToList(), rolls.Shuffle(PerRole.All.ToArray()).ToList() };
        var orbChases = Enumerable.Range(0, 4).Select(_ => rolls.Next(8)).ToList();
        var duties = rolls.Shuffle(NonTanks.ToArray()).ToList();
        var lasers = Enumerable.Range(0, 3).Select(_ => LaserIds[rolls.Next(LaserIds.Length)]).ToList();
        var suppressionRains = Enumerable.Range(0, 3).Select(_ => rolls.Shuffle(PerRole.All.ToArray()).ToList()).ToList();
        var suppressionLandslide = rolls.Shuffle(PerRole.All.ToArray()).First();
        var suppressionCrush = rolls.Shuffle(Dps).First();
        var roulette = rolls.Next(RouletteOrders.Length);
        var rouletteViscous = rolls.Shuffle(NonTanks.ToArray()).Take(3).ToList();
        var rouletteRain = Rain(rolls);
        var rouletteEruptions = rolls.Shuffle(PerRole.All.ToArray()).Take(RouletteEruptionCount).ToList();
        var rouletteWeights = rolls.Shuffle(PerRole.All.ToArray()).ToList();

        GarudaCorner = overrides.GarudaCorner is { } g ? (int)g : garuda;
        UltimaCorner = overrides.UltimaCorner is { } u ? (int)u : ultima;
        IfritCorner = overrides.IfritCorner is { } i && (int)i != UltimaCorner ? (int)i : (UltimaCorner + ifritStep) % 4;
        TitanCardinal = overrides.TitanCardinal is { } t ? (int)t : titan;
        TitanShiftSide = overrides.TitanShiftSidePin ?? titanSide;
        PredationFeatherRain = overrides.FeatherRainsPin is { Count: > 0 } pin ? pin[0] : predationRain;
        FettersDps = overrides.FettersDpsPin ?? fetters;
        FirstBomb = overrides.FirstBombPin ?? firstBomb;
        TitanLandslideRoll = titanLandslide;
        UltimaLandslideRoll = ultimaLandslide;
        Active2FeatherRains = active2Rains.Select((rolled, i) => overrides.FeatherRainsPin is { } p && i + 1 < p.Count ? p[i + 1] : rolled).ToList();
        AnnihilationIfritSouthWest = overrides.AnnihilationTitan is { } side ? side == UwuP4Side.East : ifritSouthWest;
        FlamingCrushDps = overrides.FlamingCrushPin ?? crush;
        SearingWindHealer = overrides.SearingWind is { } healer ? (healer == UwuP4Healer.H2 ? PartyRole.ShieldHealer : PartyRole.RegenHealer) : searingWind;
        Weights = overrides.WeightsPin ?? weights;
        AnnihilationFeatherRains = annihilationRains.Select((rolled, i) => overrides.AnnihilationFeatherRainsPin is { } p && i < p.Count ? p[i] : rolled).ToList();
        OrbChaseRolls = orbChases;
        SuppressionDuties = overrides.SuppressionDutiesPin is { Count: 6 } dutiesPin ? dutiesPin : WithThePlayersDuty(duties, party.PlayerRole, overrides.YourSuppressionDuty);
        Lasers = overrides.LasersPin is { Count: 3 } lasersPin ? lasersPin : lasers;
        SuppressionFeatherRains = suppressionRains
            .Select((order, i) => (IReadOnlyList<PartyRole>)order.Where(role => i == 2 || role != Gaoled).Take(FeatherRainTargets).ToList()).ToList();
        SuppressionLandslideAt = overrides.SuppressionLandslidePin ?? suppressionLandslide;
        SuppressionCrushDps = overrides.SuppressionCrushPin ?? suppressionCrush;
        Roulette = RouletteOrders[overrides.Roulette is { } order ? (int)order : roulette];
        RouletteViscous = overrides.RouletteViscousPin is { Count: 3 } viscousPin ? viscousPin : rouletteViscous;
        RouletteFeatherRain = overrides.RouletteFeatherRainPin ?? rouletteRain;
        RouletteEruptions = rouletteEruptions;
        RouletteWeights = rouletteWeights;
        LandslideTargetsPin = overrides.LandslideTargetsPin;
        PlayerPressesItsOwnLimitBreaks = overrides.PlayerPressesItsOwnLimitBreaks;

        TakesGarudasLight = overrides.TakesGarudasLight == UwuP4Healer.H2 ? PartyRole.ShieldHealer : PartyRole.RegenHealer;
        TakesIfritsLight = overrides.TakesIfritsLight == UwuP4Ranged.R1 ? PartyRole.PhysRangedDps : PartyRole.CasterDps;
        TakesTitansLight = overrides.TakesTitansLight == UwuP4Melee.M2 ? PartyRole.MeleeDpsB : PartyRole.MeleeDpsA;
        AnnihilationMelee = overrides.AnnihilationMelee == UwuP4Melee.M2 ? PartyRole.MeleeDpsB : PartyRole.MeleeDpsA;
        TankLimitBreak = overrides.TankLimitBreak == UwuP4Tank.OT ? PartyRole.OffTank : PartyRole.MainTank;
        SuppressionLineup = Lineup(overrides.SuppressionLineup);
    }

    private static readonly UwuP4Primal[][] RouletteOrders =
    [
        [UwuP4Primal.Garuda, UwuP4Primal.Ifrit, UwuP4Primal.Titan],
        [UwuP4Primal.Ifrit, UwuP4Primal.Garuda, UwuP4Primal.Titan],
        [UwuP4Primal.Titan, UwuP4Primal.Ifrit, UwuP4Primal.Garuda],
    ];

    internal bool PlayerPressesItsOwnLimitBreaks { get; }

    // The run's limit breaks and Lahabrea, which the strat presses through and aims at; the scenario sets them.
    internal TopP6LimitBreaks? LimitBreaks { get; set; }
    internal SimEnemy? Lahabrea { get; set; }

    // Titan's then Ultima's Landslide target, when a test pins them.
    public IReadOnlyList<PartyRole>? LandslideTargetsPin { get; }

    public static readonly PartyRole[] NonTanks =
        [PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    private static readonly uint[] LaserIds =
        [UwuConstants.ActionId.AetherochemicalLaserCenter, UwuConstants.ActionId.AetherochemicalLaserRight, UwuConstants.ActionId.AetherochemicalLaserLeft];

    // The player's seat swaps into the first slot of its forced duty.
    private static IReadOnlyList<PartyRole> WithThePlayersDuty(List<PartyRole> duties, PartyRole player, UwuP4SuppressionDuty? forced)
    {
        var at = duties.IndexOf(player);
        if (forced is not { } duty || at < 0) return duties;
        var slot = duty switch
        {
            UwuP4SuppressionDuty.LightPillar => 0,
            UwuP4SuppressionDuty.MistralSong => 1,
            UwuP4SuppressionDuty.Eruption => 3,
            _ => 5,
        };
        if (DutyOf(at) == DutyOf(slot)) return duties;
        (duties[at], duties[slot]) = (duties[slot], duties[at]);
        return duties;
    }

    private static readonly PartyRole[] Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly PartyRole[] Melee = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];
    private static readonly PartyRole[] Ranged = [PartyRole.PhysRangedDps, PartyRole.CasterDps];

    private static IReadOnlyList<PartyRole> Lineup(UwuP4Lineup lineup) => lineup switch
    {
        UwuP4Lineup.HealersRangedMelee => [.. Healers, .. Ranged, .. Melee],
        UwuP4Lineup.MeleeRangedHealers => [.. Melee, .. Ranged, .. Healers],
        UwuP4Lineup.RangedMeleeHealers => [.. Ranged, .. Melee, .. Healers],
        _ => [.. Healers, .. Melee, .. Ranged],
    };

    private static int DutyOf(int slot) => slot switch { 0 => 0, 1 or 2 => 1, 3 or 4 => 3, _ => 5 };

    public static readonly PartyRole[] Dps = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    private static IReadOnlyList<PartyRole> Rain(Rng rolls) => rolls.Shuffle(PerRole.All.ToArray()).Take(FeatherRainTargets).ToList();

    public static float CornerBearing(int corner) => 45f + 90f * corner;

    public static float CardinalBearing(int cardinal) => 90f * cardinal;

    public Vector2 Garuda => At(CornerBearing(GarudaCorner), GarudaOut);
    public Vector2 Ultima => At(CornerBearing(UltimaCorner), UltimaOut);
    public Vector2 Ifrit => At(CornerBearing(IfritCorner), IfritOut);

    // He faces across the arena from his cardinal, shifted 3 y toward a neighbour.
    public Vector2 Titan => At(CardinalBearing(TitanCardinal), TitanOut) + At(CardinalBearing(TitanCardinal) + 90f * TitanShiftSide, TitanShift);
    public float TitanFaces => CardinalBearing(TitanCardinal) + 180f;

    // The afterburn's two lines run in from the cardinals beside Ifrit.
    public IReadOnlyList<float> CrossBearings => [CornerBearing(IfritCorner) - 45f, CornerBearing(IfritCorner) + 45f];

    public Vector2 Active2Titan => At(CornerBearing(Active2TitanCorner), TitanActive2Out);

    private static readonly Vector2[] BombSpots = [new(6f, 0f), new(3f, 5f), new(-3f, 5f), new(-6f, 0f), new(-3f, -5f), new(3f, -5f)];

    // The six bombs round the middle, clockwise from the first, east being 0.
    public Vector2 Bomb(int order) => BombSpots[(FirstBomb + order) % 6];

    public void AddCircle(Vector2 centre, float radius, float at) => Hazards.Add(new Hazard(Shape.Circle, centre, Vector2.Zero, radius, 0f, 0f, at));

    public void AddDonut(Vector2 centre, float inner, float outer, float at) => Hazards.Add(new Hazard(Shape.Donut, centre, Vector2.Zero, outer, 0f, inner, at));

    public void AddRect(Vector2 origin, float bearing, float length, float halfWidth, float at) =>
        Hazards.Add(new Hazard(Shape.Rect, origin, Towards(bearing), halfWidth, length, 0f, at));

    public static Vector2 Towards(float bearing) => At(bearing, 1f);

    public static Vector2 At(float bearing, float radius)
    {
        var rad = float.DegreesToRadians(bearing);
        return new Vector2(radius * MathF.Sin(rad), -radius * MathF.Cos(rad));
    }

    public static float BearingOf(Vector2 v) => Bearing(float.RadiansToDegrees(MathF.Atan2(v.X, -v.Y)));

    public static float Bearing(float degrees) => (degrees % 360f + 360f) % 360f;

    // A sim rotation for a bearing: 0 faces south (+Z), pi/2 east.
    public static float Rotation(float bearing) => float.DegreesToRadians(180f - bearing);
}
