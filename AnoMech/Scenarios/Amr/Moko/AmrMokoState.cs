using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amr.Moko.AmrMokoConstants;

namespace AnoMech.Scenarios.Amr.Moko;

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AmrMokoState
{
    public static readonly IReadOnlyList<IReadOnlyList<PartyRole>> Halves = [[MainTank, RegenHealer], [MeleeDpsA, PhysRangedDps]];

    // UNVERIFIED: that Fleeting Iai-giri never has its blade behind.
    public static readonly IReadOnlyList<AmrBlade> FleetingsBlades = [AmrBlade.Front, AmrBlade.Right, AmrBlade.Left];
    public static readonly IReadOnlyList<AmrBlade> TwinsSecondBlades = [AmrBlade.Right, AmrBlade.Back, AmrBlade.Left];
    public static readonly IReadOnlyList<AmrBlade> SoldiersBlades = [AmrBlade.Right, AmrBlade.Left];

    private const int CutsATriple = 3, TriplesInTheFight = 4, TriplesBeforeTheTwins = 2;

    public AmrMokoPart StartsWith { get; }
    public float StartsAt { get; }

    public IReadOnlyList<IReadOnlyList<AmrCut>> Triples { get; }

    public PartyRole FleetingAt { get; }
    public AmrBlade FleetingBlade { get; }
    // The corner the first pair of Explosions leaves; the second pair leaves the one across north to south.
    public AmrCorner FirstCorner { get; }
    // The two pairs of lines, a row and a diagonal each.
    public IReadOnlyList<IReadOnlyList<AmrLine>> Explosions { get; }
    public AmrDebuff FirstDebuff { get; }
    // One of the supports and one of the DPS.
    public IReadOnlyList<PartyRole> Pyres { get; }

    public IReadOnlyList<AmrTwins> Twins { get; }

    public IReadOnlyList<AmrLine> Upwells { get; }

    public IReadOnlyList<AmrArcher> Archers { get; }
    public IReadOnlyList<AmrTwin> Soldiers { get; }

    // The run's own, for the strat to look at: him, and each tethered player's shadow while it is up.
    internal SimEnemy? Moko { get; set; }
    internal Dictionary<PartyRole, SimEnemy> Shadows { get; } = [];
    // On the fight's clock, and known only as he or a set of shadows jumps: when the bar of their first cut runs out.
    internal float FirstCutLandsAt { get; set; }

    public AmrMokoState(Rng rng, SimParty party, AmrMokoStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AmrMokoParts.FightClock(StartsWith);

        Triples = Enumerable.Range(0, TriplesInTheFight).Select(triple => ATriple(everyBladeOnce: triple < TriplesBeforeTheTwins, rng))
            .Select(rolled => overrides.EveryTriple ?? rolled).ToList();

        var fleetingAt = party.Seats.Roles[rng.Next(party.Seats.Roles.Count)];
        FleetingAt = overrides.FleetingAt is { } asked && party.Seats.Contains(asked) ? asked : fleetingAt;
        FleetingBlade = OneOf(FleetingsBlades, overrides.FleetingBlade, rng);
        FirstCorner = Picked(overrides.FirstCorner, rng);
        Explosions = [Leaving(FirstCorner), Leaving(FirstCorner.Across())];
        FirstDebuff = Picked(overrides.FirstDebuff, rng);
        var debuffs = OneOfEachHalf([AmrDebuff.Pyre, AmrDebuff.Flame], overrides.Debuffs, party, rng);
        Pyres = debuffs.Where(held => held.Value == AmrDebuff.Pyre).Select(held => held.Key).Order().ToList();

        var places = SeatDeal.Of(rng, party.Seats, Enum.GetValues<AmrTwinPlace>(), overrides.Twins.Resolve(party));
        var blades = party.Seats.Roles.ToDictionary(role => role, role => OneOf(TwinsSecondBlades, Pick(overrides.TwinBlades, party, role), rng));
        AmrTwin At(AmrTwinPlace place)
        {
            var on = places.Single(held => held.Value == place).Key;
            return new AmrTwin(new(place is AmrTwinPlace.FirstWest or AmrTwinPlace.SecondWest ? -Geometry.ShadowsStandOut : Geometry.ShadowsStandOut, 0f), on, blades[on]);
        }
        Twins =
        [
            new([At(AmrTwinPlace.FirstWest), At(AmrTwinPlace.FirstEast)], Picked(overrides.FirstClaws, rng), Picked(overrides.FirstEdge, rng)),
            new([At(AmrTwinPlace.SecondWest), At(AmrTwinPlace.SecondEast)], Picked(overrides.SecondClaws, rng), Picked(overrides.SecondEdge, rng)),
        ];

        var upwells = Shuffled(Enum.GetValues<AmrLine>(), rng);
        Upwells = overrides.Upwells ?? upwells;

        var mirrored = rng.Next(2) == 0;
        Archers = AtTheWalls(overrides.ArchersMirrored ?? mirrored, Picked(overrides.BlueCorner, rng));
        var stand = Shuffled<Vector2>([new(-Geometry.ShadowsStandOut, 0f), new(Geometry.ShadowsStandOut, 0f), new(0f, -Geometry.ShadowsStandOut), new(0f, Geometry.ShadowsStandOut)], rng);
        var second = OneOfEachHalf(SoldiersBlades, overrides.SoldierBlades, party, rng);
        Soldiers = second.OrderBy(held => held.Key).Select((held, at) => new AmrTwin(stand[at], held.Key, held.Value)).ToList();
    }

    // Never three of one form, nor the first cut's blade again in the second; the third repeats neither in the early ones alone.
    private static List<AmrCut> ATriple(bool everyBladeOnce, Rng rng)
    {
        var blades = Shuffled(Enum.GetValues<AmrBlade>(), rng);
        var anyBlade = (AmrBlade)rng.Next(4);
        if (!everyBladeOnce) blades[CutsATriple - 1] = anyBlade;
        var mixed = 1 + rng.Next((1 << CutsATriple) - 2);
        return Enumerable.Range(0, CutsATriple).Select(cut => new AmrCut((AmrForm)(mixed >> cut & 1), blades[cut])).ToList();
    }

    private static T? Pick<T>(PerRoleSetting<T> setting, SimParty party, PartyRole role) where T : struct, Enum
        => setting.Resolve(party).Where(pick => pick.Role == role).Select(pick => (T?)pick.Value).FirstOrDefault();

    private static T Picked<T>(T? picked, Rng rng) where T : struct, Enum
    {
        var all = Enum.GetValues<T>();
        var rolled = all[rng.Next(all.Length)];
        return picked ?? rolled;
    }

    private static T OneOf<T>(IReadOnlyList<T> some, T? picked, Rng rng) where T : struct, Enum
    {
        var rolled = some[rng.Next(some.Count)];
        return picked is { } pick && some.Contains(pick) ? pick : rolled;
    }

    // Two cards for the supports and the same two for the DPS.
    private static Dictionary<PartyRole, T> OneOfEachHalf<T>(IReadOnlyList<T> cards, PerRoleSetting<T> setting, SimParty party, Rng rng) where T : struct, Enum
    {
        var dealt = new Dictionary<PartyRole, T>();
        foreach (var half in Halves)
        {
            var first = rng.Next(2);
            for (var one = 1; one >= 0; one--)
                if (Pick(setting, party, half[one]) is { } pick && cards.Contains(pick)) first = pick.Equals(cards[one]) ? 0 : 1;
            (dealt[half[0]], dealt[half[1]]) = (cards[first], cards[1 - first]);
        }
        return dealt;
    }

    private static List<T> Shuffled<T>(IReadOnlyList<T> cards, Rng rng)
    {
        var left = cards.ToList();
        var order = new List<T>();
        while (left.Count > 0)
        {
            var at = rng.Next(left.Count);
            order.Add(left[at]);
            left.RemoveAt(at);
        }
        return order;
    }

    private static List<AmrLine> Leaving(AmrCorner corner) =>
    [
        corner.IsNorth() ? AmrLine.SouthRow : AmrLine.NorthRow,
        corner is AmrCorner.NorthWest or AmrCorner.SouthEast ? AmrLine.Rising : AmrLine.Falling,
    ];

    // Each shoots as far across as it stands along its wall: the far corner from the east or west wall, the near one from the
    // north or south wall.
    private static List<AmrArcher> AtTheWalls(bool mirrored, AmrCorner blue)
    {
        const float outside = 22.5f, along = Geometry.ArchersAimAt;
        return new[]
        {
            (Stands: new Vector2(-outside, along), Shoots: new Vector2(along, along)),
            (Stands: new Vector2(-along, outside), Shoots: new Vector2(-along, along)),
            (Stands: new Vector2(0f, -outside), Shoots: Vector2.Zero),
            (Stands: new Vector2(outside, -along), Shoots: new Vector2(-along, -along)),
            (Stands: new Vector2(along, -outside), Shoots: new Vector2(along, -along)),
        }.Select(archer =>
        {
            var flip = new Vector2(1f, mirrored ? -1f : 1f);
            var shoots = archer.Shoots * flip;
            return new AmrArcher(archer.Stands * flip, shoots, shoots == blue.Way() * along ? AmrForm.Blue : AmrForm.Orange);
        }).ToList();
    }
}
