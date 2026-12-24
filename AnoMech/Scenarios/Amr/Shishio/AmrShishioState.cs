using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amr.Shishio;

// One dash of Noble Pursuit, with the rings he runs through on the way.
public sealed record AmrDash(Vector2 From, Vector2 To, IReadOnlyList<Vector2> Rings);

public sealed record AmrThrall(Placement Stands, bool RightArm);

// The four thralls of one cast and the way from the middle to the only square they leave.
public sealed record AmrThrallSet(float Safe, IReadOnlyList<AmrThrall> Thralls);

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AmrShishioState
{
    public AmrShishioPart StartsWith { get; }
    public float StartsAt { get; }

    public AmrRevel FirstClouds { get; }
    public IReadOnlyList<AmrDash> NoblePursuit { get; }

    public AmrWailing FirstWail { get; }
    public IReadOnlyList<AmrThrallSet> Thralls { get; }
    public AmrCrossfire FirstLines { get; }

    public AmrWailing SecondWail { get; }
    public AmrVortex SecondVortex { get; }

    // Each seat's ghost comes here.
    public IReadOnlyDictionary<PartyRole, Vector2> GhostsAt { get; }
    public IReadOnlyList<Vector2> Towers { get; }
    public IReadOnlyDictionary<PartyRole, AmrSouls> Souls { get; }

    public AmrRevel LastClouds { get; }
    public AmrCrossfire LastLines { get; }
    public AmrWailing LastWail { get; }
    public AmrVortex LastVortex { get; }

    // The run's own, for the strat to look at: Shishio, the ghosts on the floor and every line of Cloud to Cloud whose bar
    // has started.
    internal SimEnemy? Shishio { get; set; }
    internal Dictionary<PartyRole, SimEnemy?> Ghosts { get; } = [];
    internal List<AmrAim> Aims { get; } = [];

    public AmrShishioState(Rng rng, SimParty party, AmrShishioStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AmrShishioParts.FightClock(StartsWith);

        var breaths = rng.Fork("breaths");
        var (firstClouds, lastClouds) = Breaths(breaths, overrides);
        var lastLines = breaths.Next(2) == 0 ? AmrBreaths.Two : AmrBreaths.Three;
        if (overrides.LastLines is AmrBreaths.Two or AmrBreaths.Three) lastLines = overrides.LastLines.Value;

        FirstClouds = new AmrRevel(firstClouds, rng.Fork("first-clouds"));
        FirstLines = new AmrCrossfire(AmrBreaths.One, rng.Fork("first-lines"), party.Seats);
        LastClouds = new AmrRevel(lastClouds, rng.Fork("last-clouds"));
        LastLines = new AmrCrossfire(lastLines, rng.Fork("last-lines"), party.Seats);

        NoblePursuit = Dashes(rng.NextValue(overrides.NoblePursuit));
        FirstWail = new AmrWailing(rng.NextValue(overrides.FirstWail), WithTheHealer(rng, overrides));
        Thralls = ThrallSets(rng, overrides);
        SecondWail = new AmrWailing(rng.NextValue(overrides.SecondWail), WithTheHealer(rng, overrides));
        SecondVortex = rng.NextValue(overrides.SecondVortex);

        GhostsAt = Ghostly(rng, party.Seats);
        Towers = TowersAt(rng);
        Souls = SeatDeal.Of(rng, party.Seats, [AmrSouls.Tower, AmrSouls.Tower, AmrSouls.Aura, AmrSouls.Aura], overrides.Souls.Resolve(party));

        LastWail = new AmrWailing(rng.NextValue(overrides.LastWail), WithTheHealer(rng, overrides));
        LastVortex = rng.NextValue(overrides.LastVortex);
    }

    private static (AmrBreaths First, AmrBreaths Last) Breaths(Rng rng, AmrShishioStateOverrides overrides)
    {
        var all = Enum.GetValues<AmrBreaths>();
        var deals = all.SelectMany(first => all.Where(last => last != first).Select(last => (First: first, Last: last))).ToList();
        if (deals.Where(deal => deal.First == overrides.FirstClouds).ToList() is { Count: > 0 } picked) deals = picked;
        if (deals.Where(deal => deal.Last == overrides.LastClouds).ToList() is { Count: > 0 } left) deals = left;
        return deals[(int)(rng.NextSingle() * deals.Count)];
    }

    // The only two it has been seen on beside the healer.
    public static readonly PartyRole[] StackGoesOn = [PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    private static PartyRole WithTheHealer(Rng rng, AmrShishioStateOverrides overrides)
    {
        var rolled = StackGoesOn[rng.Next(StackGoesOn.Length)];
        return overrides.StackOn is { } pick && StackGoesOn.Contains(pick) ? pick : rolled;
    }

    // From the north to the south, along the south wall to a corner, then up that side and across, or across and up the
    // other side.
    private static List<AmrDash> Dashes(AmrPursuit way)
    {
        const float wall = AmrShishioConstants.Geometry.Wall;
        var side = way is AmrPursuit.EastThenUp or AmrPursuit.EastThenAcross ? 1f : -1f;
        Vector2 north = new(0f, -wall), south = new(0f, wall), corner = new(side * wall, wall);
        var dashes = new List<AmrDash>
        {
            new(north, south, [new(0f, -15f), new(0f, 15f)]),
            new(south, corner, [new(side * 15f, 20f)]),
        };
        if (way is AmrPursuit.EastThenUp or AmrPursuit.WestThenUp)
        {
            Vector2 above = new(side * wall, -wall);
            dashes.Add(new(corner, above, [new(side * wall, 5f), new(side * wall, -15f)]));
            dashes.Add(new(above, new(-side * wall, wall), [new(side * 6.5f, -6.5f), new(-side * 8.5f, 8.5f)]));
        }
        else
        {
            Vector2 across = new(-side * wall, -wall);
            dashes.Add(new(corner, across, side > 0f ? [new(7.5f, 7.5f), new(-10.5f, -10.5f)] : [new(-6f, 6f), new(10.5f, -10.5f)]));
            dashes.Add(new(across, new(-side * wall, wall), [new(-side * wall, -5f), new(-side * wall, 15f)]));
        }
        return dashes;
    }

    private const float ThrallsStandOut = 12f, ThrallsInTheCornersStandOut = 14.14f;

    // Which leaves the south-west square: the north one, then the east, the south and the west one.
    private static readonly AmrThrall[] LeaveTheSouthWest =
    [
        new(new(new(0f, 0f, -1f), 0f), RightArm: false),
        new(new(new(1f, 0f, 0f), -MathF.PI / 2f), RightArm: true),
        new(new(new(0f, 0f, 1f), MathF.PI / 2f), RightArm: true),
        new(new(new(-1f, 0f, 0f), MathF.PI), RightArm: false),
    ];

    private const float SouthWest = 225f;

    private static List<AmrThrallSet> ThrallSets(Rng rng, AmrShishioStateOverrides overrides)
    {
        // UNVERIFIED: that the ones in the corners can leave the south.
        var first = rng.NextValue(overrides.Thralls);
        var quarter = rng.Next(4);
        var turns = rng.Next(2) == 0 ? 135f : -135f;
        var safe = quarter * 90f + (first == AmrThralls.CardinalsFirst ? 45f : 0f);
        return
        [
            new(safe, ThrallsThatLeave(safe, first == AmrThralls.CardinalsFirst)),
            new((safe + turns + 360f) % 360f, ThrallsThatLeave(safe + turns, first == AmrThralls.CornersFirst)),
        ];
    }

    private static List<AmrThrall> ThrallsThatLeave(float safe, bool cardinals) => LeaveTheSouthWest
        .Select(thrall => thrall with
        {
            Stands = (thrall.Stands with { Position = thrall.Stands.Position * (cardinals ? ThrallsStandOut : ThrallsInTheCornersStandOut) })
                .RotateAroundOrigin((safe - SouthWest) * MathF.PI / 180f),
        }).ToList();

    private static readonly Vector2[] GhostsCome =
    [
        new(17.5f, 0f), new(-17.5f, 0f), new(0f, 17.5f), new(0f, -17.5f), new(17.5f, 17.5f), new(17.5f, -17.5f), new(-17.5f, 17.5f), new(-17.5f, -17.5f),
        new(10f, 10f), new(10f, -10f), new(-10f, 10f), new(-10f, -10f), new(6f, 0f), new(-6f, 0f), new(0f, 6f), new(0f, -6f),
    ];

    private static Dictionary<PartyRole, Vector2> Ghostly(Rng rng, PartySeats seats)
    {
        var left = GhostsCome.ToList();
        return seats.Roles.ToDictionary(role => role, _ =>
        {
            var spot = left[rng.Next(left.Count)];
            left.Remove(spot);
            return spot;
        });
    }

    // One in a corner, and the other in the next corner or on a cardinal beyond it.
    private static Vector2[] TowersAt(Rng rng)
    {
        Vector2[] round = [new(0f, -8f), new(8f, -8f), new(8f, 0f), new(8f, 8f), new(0f, 8f), new(-8f, 8f), new(-8f, 0f), new(-8f, -8f)];
        var roll = rng.Next(12);
        var (one, on) = roll < round.Length ? (roll, 3) : ((roll - round.Length) * 2 + 1, 2);
        return [round[one], round[(one + on) % round.Length]];
    }
}

// Unnatural Wail: the four spread and two pairs stack, one after the other. The healer and `WithTheHealer` hold the stacks.
public sealed record AmrWailing(AmrWail Order, PartyRole WithTheHealer)
{
    public IReadOnlyList<PartyRole> StacksOn => [PartyRole.RegenHealer, WithTheHealer];
}

// A line of Cloud to Cloud as it is aimed: fired on the fight's clock at `At`, `Wide` across, from a cloud its way.
public readonly record struct AmrAim(float At, Placement From, float Wide);
