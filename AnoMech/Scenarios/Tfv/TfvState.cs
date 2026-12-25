using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tfv;

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class TfvState
{
    public TfvPart StartsWith { get; }
    public float StartsAt { get; }
    public TfvFlamePlan FlamePlan { get; }
    public TfvChainSpots ChainSpots { get; }

    public IReadOnlyList<TfvBlazeRoll> Blazes { get; }
    public IReadOnlyList<TfvBoundsRoll> Bounds { get; }
    public IReadOnlyList<TfvComboRoll> Combos { get; }
    // The tank's ring and the healer's each time; the other two hold the other.
    public IReadOnlyList<TfvColour> SupportRings { get; }
    public IReadOnlyList<PartyRole> ChainedToTheTank { get; }
    public IReadOnlyList<PartyRole> SpinelashOn { get; }
    public IReadOnlyList<TfvSide> Tails { get; }
    public PartyRole FirstSinBearer { get; }
    public IReadOnlyList<bool> GriefDrainsFirst { get; }
    // Of two Flameborn that meet, whether the one first in their order keeps on.
    public IReadOnlyList<bool> FirstFlameKeeps { get; }
    // Whom each Flameborn nobody hits goes for.
    public IReadOnlyList<PartyRole> FlamesLeftAloneGoTo { get; }

    // The run's own, for the strat to look at.
    internal TfvFight Fight { get; set; } = null!;

    private const int TimesOfBounds = 5;
    // It lets nobody stay in the middle.
    private const int BoundsWithChains = 2;

    public TfvState(Rng rng, SimParty party, TfvStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = TfvParts.FightClock(StartsWith);
        FlamePlan = overrides.FlamePlan ?? TfvFlamePlan.OneMerge;
        ChainSpots = overrides.ChainSpots ?? TfvChainSpots.Uptime;

        var (first, second) = TwoBlazes(rng, overrides.FirstSafeWall);
        var (third, fourth) = TwoBlazes(rng, overrides.ThirdSafeWall);
        Blazes = [first, second, third, fourth];

        Bounds = [.. Enumerable.Range(0, TimesOfBounds).Select(time => ABounds(rng, time, overrides.Bounds[time]))];

        var blades = overrides.Blades.Select((pick, time) => OneOf(rng, BladesAt(time), pick)).ToList();
        var firstAdds = rng.NextValue(overrides.FirstAdds);
        var thirdAdds = rng.NextValue(overrides.ThirdAdds);
        Combos = [new(blades[0], firstAdds), new(blades[1], TheOther(firstAdds)), new(blades[2], thirdAdds), new(blades[3], TheOther(thirdAdds))];

        SupportRings = [.. overrides.Rings.Select(rng.NextValue).Select(ring => ring == TfvRing.Light ? TfvColour.Light : TfvColour.Dark)];
        var damage = party.Seats.Roles.Where(role => role is not (PartyRole.MainTank or PartyRole.RegenHealer)).ToArray();
        ChainedToTheTank = [.. overrides.Chains.Select(pick => OneOf(rng, damage, pick))];
        SpinelashOn = [.. overrides.Spinelashes.Select(pick => OneOf(rng, party.Seats.Roles, pick))];
        Tails = [.. overrides.Tails.Select(rng.NextValue)];
        FirstSinBearer = OneOf(rng, party.Seats.Roles, overrides.FirstSinBearer);
        GriefDrainsFirst = [.. overrides.Drains.Select(rng.NextValue).Select(boss => boss == TfvBoss.EminentGrief)];
        FirstFlameKeeps = [.. Enumerable.Range(0, TfvFlames.Homes.Count - 1).Select(_ => rng.NextBool())];
        FlamesLeftAloneGoTo = [.. TfvFlames.Homes.Select(_ => OneOf(rng, party.Seats.Roles, null))];
    }

    private static (TfvBlazeRoll First, TfvBlazeRoll Second) TwoBlazes(Rng rng, TfvWall? safe)
    {
        var alongTheRoom = rng.NextValue(safe) == TfvWall.North;
        return (new(alongTheRoom, Mirrored: rng.NextBool()), new(!alongTheRoom, Mirrored: rng.NextBool()));
    }

    // The third time Grief's part always comes first.
    internal static IReadOnlyList<TfvBlade> BladesAt(int time) => time == 2 ? [TfvBlade.MiddleSecond, TfvBlade.SidesSecond] : Enum.GetValues<TfvBlade>();

    // By twos the last pair is on the north and south or on the west and east; one by one the last is on any of the four.
    private static TfvBoundsRoll ABounds(Rng rng, int time, TfvWallArrows? pick)
    {
        var last = rng.Next(4) * (TfvBoundsRoll.Walls / 4);
        var clockwise = rng.NextBool();
        var arrows = rng.NextValue(pick);
        return new(ByTwos: time is 0 or BoundsWithChains, last, clockwise, time == BoundsWithChains ? TfvWallArrows.Inward : arrows);
    }

    private static TfvGriefsPart TheOther(TfvGriefsPart adds) => adds == TfvGriefsPart.Fire ? TfvGriefsPart.Chains : TfvGriefsPart.Fire;

    private static T OneOf<T>(Rng rng, IReadOnlyList<T> choices, T? pick) where T : struct
    {
        var rolled = choices[rng.Next(choices.Count)];
        return pick is { } picked && choices.Contains(picked) ? picked : rolled;
    }
}
