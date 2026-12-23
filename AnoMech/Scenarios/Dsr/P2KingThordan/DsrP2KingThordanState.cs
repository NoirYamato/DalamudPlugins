using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// One of Sanctity's first eight towers. `Quadrant` is the cardinal an outer one belongs to (0 north, clockwise), null for
// an inner one.
public readonly record struct DsrP2Tower(float Degrees, float Radius, int? Quadrant)
{
    public Vector3 Position => At(Degrees, Radius);
}

// Every roll of P2, drawn whether or not a pick replaces it, so that one pick never moves another roll. Bearings are in
// degrees from north, clockwise.
public sealed class DsrP2KingThordanState
{
    public DsrP2KingThordanPart StartsWith { get; }
    public float StartsAt { get; }

    public DsrP2Line SafeLine { get; }
    public DsrP2Cardinal HeavyImpact { get; }
    // Where Ser Ignasse, Ser Paulecrain and Ser Vellguine dive from.
    public IReadOnlyList<float> Divers { get; }

    public DsrP2Direction LeapSide { get; }
    public IReadOnlySet<PartyRole> Leapt { get; }
    public PartyRole AdelphelTether { get; }
    public PartyRole JanlenouxTether { get; }
    public DsrP2Bladedance Bladedance { get; }

    public DsrP2Direction GazeSide { get; }
    public DsrP2Eye Eye { get; }
    public DsrP2Corner Zephirin { get; }
    public DsrP2Turn Blades { get; }
    public PartyRole FirstSword { get; }
    public PartyRole SecondSword { get; }

    public DsrP2PreyOn PreyOn { get; }
    public IReadOnlySet<PartyRole> Prey { get; }
    // Whose feet Hiemal Storm goes to: all four DPS or all four supports. UNVERIFIED: that it never mixes them.
    public DsrP2PreyOn HiemalOn { get; }
    public IReadOnlyList<DsrP2Tower> Towers { get; }

    public DsrP2Swing FirstSwing { get; }
    public DsrP2Swing SecondSwing { get; }

    // The run's own actors and what of them the strat reads.
    internal SimEnemy? Thordan { get; set; }
    internal SimTether? AdelphelsTether { get; set; }
    internal SimTether? JanlenouxsTether { get; set; }
    internal List<float> LockedCones { get; } = [];
    internal List<(Vector3 Position, int Wave)> Comets { get; } = [];
    internal DsrP2Swing? Swinging { get; set; }

    private static readonly PartyRole[] Supports = PerRole.All.Where(IsASupport).ToArray();
    private static readonly PartyRole[] Dps = PerRole.All.Where(role => !IsASupport(role)).ToArray();
    private static readonly PartyRole[] NotTanks = PerRole.All.Where(role => !role.IsTank()).ToArray();

    // Six and two over five and three.
    private const float SixAndTwoOf = 0.57f;

    public DsrP2KingThordanState(Rng rng, PartyRole playerRole, DsrP2KingThordanStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = DsrP2KingThordanParts.FightClock(StartsWith);

        SafeLine = Roll(rng, overrides.SafeLine);
        HeavyImpact = Roll(rng, overrides.HeavyImpact);
        Divers = DiversFrom(rng, SafeLine);

        LeapSide = Roll(rng, overrides.LeapSide);
        PartyRole?[] tethered = [overrides.AdelphelTether, overrides.JanlenouxTether];
        Leapt = ThreeOf(rng.Shuffle(NotTanks), overrides.Leap.Resolve(playerRole), tethered);
        var unmarked = rng.Shuffle(NotTanks).Where(role => !Leapt.Contains(role)).ToList();
        AdelphelTether = overrides.AdelphelTether is { } his && unmarked.Contains(his) ? his : unmarked.First(role => role != overrides.JanlenouxTether);
        JanlenouxTether = overrides.JanlenouxTether is { } other && other != AdelphelTether && unmarked.Contains(other)
            ? other : unmarked.First(role => role != AdelphelTether);
        Bladedance = Roll(rng, overrides.Bladedance);

        GazeSide = Roll(rng, overrides.GazeSide);
        Eye = Roll(rng, overrides.Eye);
        Zephirin = Roll(rng, overrides.Zephirin);
        Blades = Roll(rng, overrides.Blades);
        (FirstSword, SecondSword) = SwordsFor(rng.Shuffle(PerRole.All), overrides.Sword.Resolve(playerRole));

        var preyPicks = overrides.Prey.Resolve(playerRole);
        var quadrantPicks = overrides.Quadrant.Resolve(playerRole);
        bool Deals(IReadOnlySet<PartyRole> pair) => CanDealQuadrants(pair, quadrantPicks.ToDictionary(pick => pick.Role, pick => pick.Value), overrides.Towers);
        PreyOn = PreyGoesTo(Roll<DsrP2PreyOn>(rng, null), overrides.PreyOn, preyPicks, Deals);
        Prey = TwoOf(rng.Shuffle(PerRole.All).Where(role => IsASupport(role) == (PreyOn == DsrP2PreyOn.Supports)).ToList(), preyPicks, Deals);
        HiemalOn = Roll<DsrP2PreyOn>(rng, null);
        Towers = TowersFor(rng, overrides.Towers, quadrantPicks);

        FirstSwing = Roll(rng, overrides.FirstSwing);
        SecondSwing = Roll(rng, overrides.SecondSwing);
    }

    public static bool IsASupport(PartyRole role) => !role.IsDps();
    public static IReadOnlyList<PartyRole> PreyGroup(DsrP2PreyOn on) => on == DsrP2PreyOn.Supports ? Supports : Dps;

    // The safe line's end at one of the letter waymarks, north round to south-east; the other end is across.
    public float SafeEnd => (int)SafeLine * 45f;
    public float GuerriqueAt => (int)HeavyImpact * 90f;

    // Where he lands, and what is laid out from it: the paladins either side, Grinnaux, and Hermenost across.
    public float LandsAt => (int)LeapSide * 45f;
    private float AdelphelsSide => LeapSide is DsrP2Direction.East or DsrP2Direction.South ? -120f : 120f;
    public float AdelphelAt => LandsAt + AdelphelsSide;
    public float JanlenouxAt => LandsAt - AdelphelsSide;
    public float GrinnauxAt => (int)LeapSide % 2 == 0 ? 0f : 45f;
    public float HermenostAt => LandsAt + 180f;

    public IEnumerable<Vector3> Pools()
    {
        for (var quarter = 0; quarter < 4; quarter++)
        {
            var inner = (LandsAt + quarter * 90f) % 360f;
            yield return At(inner, inner == 180f ? P2Geometry.SouthPoolOut : P2Geometry.InnerPoolsOut);
            yield return At(LandsAt + 45f + quarter * 90f, P2Geometry.OuterPoolsOut);
        }
    }

    // From his own side: under him, then either side of it, then the marked players' three.
    public static readonly IReadOnlyList<float> StrengthTowers = [0f, 45f, -45f, 90f, -90f, 180f];

    public float GazeAt => (int)GazeSide * 45f;
    public float EyeAt => GazeAt + 90f + (int)Eye * 45f;
    public int EyeSlot => ((int)GazeSide + 2 + (int)Eye) % 8;
    public float ZephirinAt => 45f + (int)Zephirin * 90f;
    public float BladesTurn => Blades == DsrP2Turn.Clockwise ? 1f : -1f;

    // Ser Janlenoux always faces north and Ser Adelphel south; which side of the middle each is on turns them.
    public Vector3 JanlenouxCharges => new(-BladesTurn * P2Geometry.BladesStartOut, 0f, 0f);
    public Vector3 AdelphelCharges => new(BladesTurn * P2Geometry.BladesStartOut, 0f, 0f);
    public const float JanlenouxFaces = 0f;
    public const float AdelphelFaces = 180f;

    // Where one of them is at the start and at the end of each charge.
    public IReadOnlyList<Vector3> ChargesBy(Vector3 starts, float faces)
        => [starts, .. Enumerable.Range(0, 3).Select(charge => At(faces + BladesTurn * P2Geometry.BladeTurns * charge, P2Geometry.Wall))];

    // The spheres he leaves: at the start, the middle and the end of his first charge, then at the thirds of the next two.
    public static IReadOnlyList<Vector3> SpheresOf(IReadOnlyList<Vector3> path) =>
    [
        path[0], Vector3.Lerp(path[0], path[1], 0.5f), path[1],
        Vector3.Lerp(path[1], path[2], 1f / 3f), Vector3.Lerp(path[1], path[2], 2f / 3f), path[2],
        Vector3.Lerp(path[2], path[3], 1f / 3f), Vector3.Lerp(path[2], path[3], 2f / 3f), path[3],
    ];

    // Which cardinal each seat takes its ice and its tower on, 0 north and on clockwise: LPDU's pairs, once a Prey on the
    // east or west has swapped with whoever of its role group stands north or south without one, clockwise first.
    public static IReadOnlyDictionary<PartyRole, int> CardinalsFor(IReadOnlySet<PartyRole> prey)
    {
        var at = PerRole.All.ToDictionary(role => role, Home);
        foreach (var marked in prey.Where(role => Home(role) % 2 == 1).OrderBy(Home))
        {
            var clockwise = (at[marked] + 1) % 4;
            var group = PerRole.All.Where(role => IsASupport(role) == IsASupport(marked)).ToList();
            var with = new[] { clockwise, (clockwise + 2) % 4 }.Select(cardinal => group.First(role => at[role] == cardinal)).First(role => !prey.Contains(role));
            (at[marked], at[with]) = (at[with], at[marked]);
        }
        return at;
    }

    public static int Home(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.PhysRangedDps => 0,
        PartyRole.ShieldHealer or PartyRole.MeleeDpsB => 1,
        PartyRole.OffTank or PartyRole.CasterDps => 2,
        _ => 3,
    };

    // Every pair Prey can fall on with the group and the seats picked so.
    public static IEnumerable<IReadOnlySet<PartyRole>> PreyPairs(DsrP2PreyOn? goesTo, IReadOnlyList<(PartyRole Role, bool Wanted)> picks)
        => from side in new[] { DsrP2PreyOn.Supports, DsrP2PreyOn.Dps }
           where goesTo is null || goesTo == side
           from one in PreyGroup(side)
           from other in PreyGroup(side)
           where one < other
           let pair = new HashSet<PartyRole> { one, other }
           where picks.All(pick => pair.Contains(pick.Role) == pick.Wanted)
           select pair;

    // Whether one deal of outer towers gives every seat of `picks` the number it asks for in its quadrant.
    public static bool CanDealQuadrants(IReadOnlySet<PartyRole> prey, IReadOnlyDictionary<PartyRole, DsrP2QuadrantTowers> picks, DsrP2Towers? towers)
    {
        var cardinals = CardinalsFor(prey);
        var wants = picks.GroupBy(pick => cardinals[pick.Key]).ToList();
        if (wants.Any(quadrant => quadrant.Select(pick => pick.Value).Distinct().Count() > 1)) return false;
        var twos = wants.Count(quadrant => quadrant.First().Value == DsrP2QuadrantTowers.Two);
        var ones = wants.Count - twos;
        return new[] { DsrP2Towers.SixAndTwo, DsrP2Towers.FiveAndThree }.Where(kind => towers is null || towers == kind)
            .Any(kind => twos <= QuadrantsWithTwo(kind) && ones <= 4 - QuadrantsWithTwo(kind));
    }

    private static int QuadrantsWithTwo(DsrP2Towers kind) => kind == DsrP2Towers.SixAndTwo ? 2 : 1;

    private IReadOnlyList<DsrP2Tower> TowersFor(Rng rng, DsrP2Towers? picked, IReadOnlyList<(PartyRole Role, DsrP2QuadrantTowers Wants)> picks)
    {
        var rolled = rng.NextSingle() < SixAndTwoOf ? DsrP2Towers.SixAndTwo : DsrP2Towers.FiveAndThree;
        var quadrants = rng.Shuffle(new[] { 0, 1, 2, 3 });
        var spots = Enumerable.Range(0, 4).Select(_ => rng.Shuffle(new[] { -30f, 0f, 30f })).ToList();
        var inner = rng.Shuffle(new[] { 45f, 135f, 225f, 315f });

        var cardinals = CardinalsFor(Prey);
        var wants = new Dictionary<int, DsrP2QuadrantTowers>();
        foreach (var (role, count) in picks) wants.TryAdd(cardinals[role], count);
        var kind = picked ?? rolled;
        if (picked is null && !CanDealQuadrants(Prey, picks.ToDictionary(pick => pick.Role, pick => pick.Wants), kind))
            kind = kind == DsrP2Towers.SixAndTwo ? DsrP2Towers.FiveAndThree : DsrP2Towers.SixAndTwo;
        var withTwo = quadrants.OrderBy(quadrant => !wants.TryGetValue(quadrant, out var count) ? 1 : count == DsrP2QuadrantTowers.Two ? 0 : 2)
            .Take(QuadrantsWithTwo(kind)).ToHashSet();

        var towers = new List<DsrP2Tower>();
        for (var quadrant = 0; quadrant < 4; quadrant++)
            foreach (var turn in spots[quadrant].Take(withTwo.Contains(quadrant) ? 2 : 1).Order())
                towers.Add(new DsrP2Tower((quadrant * 90f + turn + 360f) % 360f, P2Geometry.OuterTowersOut, quadrant));
        towers.AddRange(inner.Take(8 - towers.Count).Order().Select(degrees => new DsrP2Tower(degrees, P2Geometry.InnerTowersOut, null)));
        return towers;
    }

    private static IReadOnlyList<float> DiversFrom(Rng rng, DsrP2Line safe)
    {
        var axes = rng.Shuffle(new[] { 1, 2, 3 });
        return axes.Select(axis => ((int)safe + axis) % 4 * 45f).Select(end => end + (rng.NextBool() ? 180f : 0f)).ToList();
    }

    private static IReadOnlySet<PartyRole> ThreeOf(IReadOnlyList<PartyRole> order, IReadOnlyList<(PartyRole Role, bool Wanted)> picks, PartyRole?[] tethered)
        => Ranked(order, picks.Concat(tethered.OfType<PartyRole>().Select(role => (role, false))).ToList()).Take(3).ToHashSet();

    // Whoever is wanted first, whoever isn't last, the rest in between as rolled.
    private static IEnumerable<PartyRole> Ranked(IEnumerable<PartyRole> order, IReadOnlyList<(PartyRole Role, bool Wanted)> picks)
        => order.OrderBy(role => picks.Any(pick => pick.Role == role && !pick.Wanted) ? 2 : picks.Any(pick => pick.Role == role) ? 0 : 1);

    private static (PartyRole First, PartyRole Second) SwordsFor(IReadOnlyList<PartyRole> order, IReadOnlyList<(PartyRole Role, DsrP2Sword Sword)> picks)
    {
        DsrP2Sword? Pick(PartyRole role) => picks.Where(pick => pick.Role == role).Select(pick => (DsrP2Sword?)pick.Sword).FirstOrDefault();
        int Rank(PartyRole role, DsrP2Sword sword) => Pick(role) is not { } picked ? 1 : picked == sword ? 0 : picked == DsrP2Sword.None ? 2 : 3;
        var first = order.OrderBy(role => Rank(role, DsrP2Sword.First)).First();
        var second = order.Where(role => role != first).OrderBy(role => Rank(role, DsrP2Sword.Second)).First();
        return (first, second);
    }

    // The other group than the one rolled only where the picks rule that one out: those of Prey first, then the quadrants'.
    private static DsrP2PreyOn PreyGoesTo(DsrP2PreyOn rolled, DsrP2PreyOn? picked, IReadOnlyList<(PartyRole Role, bool Wanted)> picks,
        Func<IReadOnlySet<PartyRole>, bool> deals)
    {
        if (picked is { } on) return on;
        var other = rolled == DsrP2PreyOn.Supports ? DsrP2PreyOn.Dps : DsrP2PreyOn.Supports;
        if (PreyPairs(null, picks).Any(deals)) return PreyPairs(rolled, picks).Any(deals) ? rolled : other;
        return PreyPairs(rolled, picks).Any() || !PreyPairs(null, picks).Any() ? rolled : other;
    }

    // The first two as rolled and picked, or the first pair after them that lets every quadrant have the towers it is picked.
    private static IReadOnlySet<PartyRole> TwoOf(IReadOnlyList<PartyRole> order, IReadOnlyList<(PartyRole Role, bool Wanted)> picks,
        Func<IReadOnlySet<PartyRole>, bool> deals)
    {
        var ranked = Ranked(order, picks).ToList();
        var pairs = from one in ranked
                    from other in ranked.SkipWhile(role => role != one).Skip(1)
                    let pair = new HashSet<PartyRole> { one, other }
                    where picks.All(pick => pair.Contains(pick.Role) == pick.Wanted)
                    where deals(pair)
                    select pair;
        return pairs.FirstOrDefault() ?? ranked.Take(2).ToHashSet();
    }

    private static T Roll<T>(Rng rng, T? picked) where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        var rolled = values[rng.Next(values.Length)];
        return picked ?? rolled;
    }
}
