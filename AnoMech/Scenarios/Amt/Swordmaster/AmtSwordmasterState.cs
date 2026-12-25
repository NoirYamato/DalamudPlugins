using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amt.Swordmaster;

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AmtSwordmasterState
{
    private const float FirstLinesLieAt = 10f, SecondLinesLieAt = 5f;
    private const int FangsATime = 3, TimesHeBaresHisFangs = 3;

    public AmtSwordmasterPart StartsWith { get; }
    public float StartsAt { get; }

    public IReadOnlyList<AmtHeaven> Heavens { get; }

    // The one side left open to each: two across from each other, two players to each.
    public IReadOnlyDictionary<PartyRole, AmtSide> FirstHole { get; }
    // One for each of the two sides, from the walls the open sides don't face. Who of the two with that side open it is on is
    // a roll of its own.
    public IReadOnlyList<AmtBentLine> FirstLines { get; }
    public AmtEcho FirstEcho { get; }
    // The side the last three of the nine Waiting Wounds lie on; the first three run across the middle and the next lie opposite.
    public AmtSide LastWounds { get; }

    // The two sides left open to each, and the wall each one's line comes from.
    public IReadOnlyDictionary<PartyRole, AmtAxis> SecondHoles { get; }
    public IReadOnlyList<AmtBentLine> SecondLines { get; }
    public AmtAxis SecondCones { get; }

    // The two neighbouring sides left open to each, no two the same, and the one of them that still is after the Portent.
    public IReadOnlyDictionary<PartyRole, AmtCorner> ThirdHoles { get; }
    public IReadOnlyDictionary<PartyRole, AmtSide> KeptHole { get; }
    public AmtAxis ThirdCones { get; }
    public IReadOnlyList<AmtWave> SmallWaves { get; }

    public AmtCorner PlummetAt { get; }
    // The two corners' ways the two rocks stand.
    public IReadOnlyList<Vector2> Rocks { get; }
    // UNVERIFIED: that they fall in one pattern, the smaller ones on either side of the way to the safe corner.
    public IReadOnlyList<AmtPlummet> Plummets { get; }
    public IReadOnlyList<(PartyRole One, PartyRole Other)> Bonds { get; }

    public IReadOnlyDictionary<PartyRole, AmtSide> LastHole { get; }
    public AmtAxis LastCones { get; }
    public IReadOnlyList<AmtWave> LargeWaves { get; }

    // UNVERIFIED: that he picks them at random each time.
    public IReadOnlyList<IReadOnlyList<PartyRole>> FangsAt { get; }

    // The run's own, for the strat to look at.
    internal SimEnemy? Boss { get; set; }
    // The two Portents of the first Quartering while they can be passed on.
    internal List<SimTether> Portents { get; } = [];
    // Where the last Echoing Hush, Silent Eight or Silent Heat went down, and where the heat still burns.
    internal List<Vector2> Echoes { get; } = [];
    internal List<Vector2> Heat { get; } = [];
    internal List<SimEnemy> StandingRocks { get; } = [];
    // The way he bites as Maw of the Wolf shows it.
    internal float? BitesToward { get; set; }

    public AmtSwordmasterState(Rng rng, SimParty party, AmtSwordmasterStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AmtSwordmasterParts.FightClock(StartsWith);
        var seats = party.Seats;

        Heavens = overrides.Heavens.Select(picks =>
        {
            var (isNear, isShared) = (rng.Next(2) == 0, rng.Next(2) == 0);
            return new AmtHeaven(picks.IsNear ?? isNear, picks.IsShared ?? isShared, SeatDeal.Of(rng, seats, Enum.GetValues<AmtMark>(), picks.Marks.Resolve(party)));
        }).ToList();

        (FirstHole, FirstLines) = TheFirstQuartering(rng, party, overrides);
        FirstEcho = rng.NextValue(overrides.FirstEcho);
        LastWounds = rng.NextValue(overrides.LastWounds);

        SecondHoles = SeatDeal.Of(rng, seats, [AmtAxis.NorthAndSouth, AmtAxis.NorthAndSouth, AmtAxis.EastAndWest, AmtAxis.EastAndWest], overrides.SecondHoles.Resolve(party));
        SecondLines = SeatDeal.Of(rng, seats, Enum.GetValues<AmtSide>(), overrides.SecondLine.Resolve(party))
            .Select(held => new AmtBentLine(held.Value, held.Value is AmtSide.East or AmtSide.North ? SecondLinesLieAt : -SecondLinesLieAt, held.Key)).ToList();
        SecondCones = rng.NextValue(overrides.SecondCones);

        var kept = overrides.KeptHole.Resolve(party);
        var turns = seats.Roles.ToDictionary(role => role, _ => rng.Next(2));
        ThirdHoles = SeatDeal.Of(rng, seats, Enum.GetValues<AmtCorner>(),
            [.. overrides.ThirdHoles.Resolve(party), .. kept.Select(pick => (pick.Role, OnThatSide(pick.Value)[turns[pick.Role]]))]);
        KeptHole = seats.Roles.ToDictionary(role => role, role =>
        {
            var rolled = OneOf(ThirdHoles[role].Sides(), rng);
            return kept.Where(pick => pick.Role == role && ThirdHoles[role].Sides().Contains(pick.Value)).Select(pick => (AmtSide?)pick.Value).FirstOrDefault() ?? rolled;
        });
        ThirdCones = rng.NextValue(overrides.ThirdCones);
        var smallWaves = Shuffled(AmtWave.All, rng);
        SmallWaves = overrides.SmallWaves ?? smallWaves;

        PlummetAt = rng.NextValue(overrides.PlummetAt);
        var falls = rng.Next(2) == 0;
        Rocks = overrides.RocksRunNorthWestToSouthEast ?? falls ? [AmtCorner.NorthWest.Way(), AmtCorner.SouthEast.Way()] : [AmtCorner.NorthEast.Way(), AmtCorner.SouthWest.Way()];
        Plummets = AmtPlummet.From(PlummetAt, mirrored: rng.Next(2) == 0);
        Bonds = TheBonds(rng.NextValue(overrides.Bonds));

        LastHole = SeatDeal.Of(rng, seats, Enum.GetValues<AmtSide>(), overrides.LastHole.Resolve(party));
        LastCones = rng.NextValue(overrides.LastCones);
        var largeWaves = Shuffled(AmtWave.All, rng);
        LargeWaves = overrides.LargeWaves ?? largeWaves;

        FangsAt = Enumerable.Range(0, TimesHeBaresHisFangs)
            .Select(_ => (IReadOnlyList<PartyRole>)Enumerable.Range(0, FangsATime).Select(_ => OneOf(seats.Roles, rng)).ToList()).ToList();
    }

    // Where he stands with the party off the rocks' diagonal, ahead of the last Quartering.
    public Vector2 OffTheRocks
    {
        get
        {
            const float offTheMiddle = 7.7f;
            var safe = PlummetAt.Across().Way();
            return (Rocks.Contains(safe) ? new Vector2(-safe.Y, safe.X) : -safe) * offTheMiddle;
        }
    }

    public AmtBentLine? FirstLineOn(PartyRole role) => FirstLines.FirstOrDefault(line => line.On == role);

    private enum FirstCard
    {
        LineWithTheOneSide,
        PortentWithTheOneSide,
        LineWithTheOther,
        PortentWithTheOther,
    }

    private static (IReadOnlyDictionary<PartyRole, AmtSide>, IReadOnlyList<AmtBentLine>) TheFirstQuartering(Rng rng, SimParty party, AmtSwordmasterStateOverrides overrides)
    {
        var holes = overrides.FirstHole.Resolve(party);
        var tasks = overrides.FirstTask.Resolve(party);
        var axis = rng.Next(2) == 0 ? AmtAxis.EastAndWest : AmtAxis.NorthAndSouth;
        if (holes.Count > 0) axis = holes[0].Value.IsEastOrWest() ? AmtAxis.EastAndWest : AmtAxis.NorthAndSouth;
        var (one, other) = (axis.Sides()[0], axis.Sides()[1]);

        var picks = party.Seats.Roles.Select(role =>
        {
            var hole = holes.Where(pick => pick.Role == role).Select(pick => (AmtSide?)pick.Value).FirstOrDefault();
            var task = tasks.Where(pick => pick.Role == role).Select(pick => (AmtFirstTask?)pick.Value).FirstOrDefault();
            var card = OneOf(Enum.GetValues<FirstCard>()
                .Where(card => hole is not { } asked || !axis.Sides().Contains(asked) || HoleOf(card) == asked)
                .Where(card => task is not { } asked || IsALine(card) == (asked == AmtFirstTask.Line)).ToList(), rng);
            return (Role: role, Card: card, IsPicked: hole is not null || task is not null);
        }).ToList();
        var dealt = SeatDeal.Of(rng, party.Seats, Enum.GetValues<FirstCard>(), picks.Where(pick => pick.IsPicked).Select(pick => (pick.Role, pick.Card)).ToList());

        var (firstWall, secondWall) = (axis.Other().Sides()[0], axis.Other().Sides()[1]);
        if (rng.Next(2) == 0) (firstWall, secondWall) = (secondWall, firstWall);
        var lane = rng.Next(2) == 0 ? FirstLinesLieAt : -FirstLinesLieAt;
        return (dealt.ToDictionary(held => held.Key, held => HoleOf(held.Value)),
        [
            new(firstWall, lane, dealt.Single(held => held.Value == FirstCard.LineWithTheOneSide).Key),
            new(secondWall, -lane, dealt.Single(held => held.Value == FirstCard.LineWithTheOther).Key),
        ]);

        AmtSide HoleOf(FirstCard card) => card is FirstCard.LineWithTheOneSide or FirstCard.PortentWithTheOneSide ? one : other;
        static bool IsALine(FirstCard card) => card is FirstCard.LineWithTheOneSide or FirstCard.LineWithTheOther;
    }

    private static IReadOnlyList<(PartyRole, PartyRole)> TheBonds(AmtBonds bonds)
    {
        const PartyRole tank = PartyRole.MainTank, healer = PartyRole.RegenHealer, melee = PartyRole.MeleeDpsA, ranged = PartyRole.PhysRangedDps;
        return bonds switch
        {
            AmtBonds.TankWithHealer => [(tank, healer), (melee, ranged)],
            AmtBonds.TankWithMelee => [(tank, melee), (healer, ranged)],
            _ => [(tank, ranged), (healer, melee)],
        };
    }

    private static List<AmtCorner> OnThatSide(AmtSide side) => Enum.GetValues<AmtCorner>().Where(corner => corner.Sides().Contains(side)).ToList();

    private static T OneOf<T>(IReadOnlyList<T> some, Rng rng) => some[rng.Next(some.Count)];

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
}
