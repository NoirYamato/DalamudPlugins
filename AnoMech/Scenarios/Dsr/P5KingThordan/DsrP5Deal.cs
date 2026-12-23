using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// Who gets what in each of the Heavens. Drawn as the fight draws it and drawn again until every pick holds.
internal static class DsrP5Deal
{
    // Picks that can hold do in one draw of a hundred or more.
    private const int Draws = 1500;

    // LPDU sets no order, so the bots' is fixed: the first group west and the second east, healers outside.
    private static readonly PartyRole[] UsualLine =
        [RegenHealer, PhysRangedDps, MeleeDpsA, MainTank, OffTank, MeleeDpsB, CasterDps, ShieldHealer];

    private static readonly DsrP5WrathJob[] Marks =
        [DsrP5WrathJob.IgnasseTether, DsrP5WrathJob.VellguineTether, DsrP5WrathJob.SkywardLeap, DsrP5WrathJob.Cauterize];

    public static bool CanDealWrath(DsrP5KingThordanStateOverrides overrides) => Wrath(new Rng(1), MainTank, overrides, out var held) is not null && held;

    public static bool CanDealDeath(DsrP5KingThordanStateOverrides overrides)
        => Death(new Rng(1), MainTank, overrides, Line(MainTank, overrides), out var held) is not null && held;

    // Four different players take the two tethers, the blue marker and the Cauterize marker, and Thunderstruck falls on any
    // two of the eight, those four among them. Liquid Heaven is then for one of those without a mark and Altar Flare for
    // one of those with, neither of them Thunderstruck.
    public static DsrP5WrathOfTheHeavensState Wrath(Rng rng, PartyRole player, DsrP5KingThordanStateOverrides overrides, out bool held)
    {
        var jobs = Picks(overrides.WrathJob, player);
        var struckPicks = Picks(overrides.Thunderstruck, player);
        var altarPicks = Picks(overrides.AltarFlare, player);
        var vedrfolnir = overrides.Vedrfolnir is { } side ? Direction.Cardinal[(int)side] : rng.NextCardinal();
        var near = overrides.GrinnauxNearVedrfolnir ?? rng.NextBool();
        held = true;
        for (var draw = 0; ; draw++)
        {
            if (draw == Draws)
            {
                held = false;
                jobs = [];
                struckPicks = [];
                altarPicks = [];
            }
            var holders = new Dictionary<DsrP5WrathJob, PartyRole>();
            foreach (var (seat, job) in jobs)
                if (Marks.Contains(job)) holders.TryAdd(job, seat);
            var open = new Queue<PartyRole>(rng.Shuffle(PerRole.All).Where(seat => !holders.ContainsValue(seat)).OrderBy(jobs.ContainsKey));
            foreach (var job in Marks)
                if (!holders.ContainsKey(job)) holders[job] = open.Dequeue();
            var marked = Marks.Select(job => holders[job]).ToList();
            var struck = FirstPicked(rng, struckPicks).Take(2).ToList();
            var drops = FirstPicked(rng, jobs.ToDictionary(pick => pick.Key, pick => pick.Value == DsrP5WrathJob.LiquidHeaven))
                .First(seat => !marked.Contains(seat) && !struck.Contains(seat));
            var chased = FirstPicked(rng, altarPicks).First(seat => marked.Contains(seat) && !struck.Contains(seat));
            var holds = jobs.All(pick => JobOf(pick.Key) == pick.Value) && struckPicks.All(pick => struck.Contains(pick.Key) == pick.Value)
                && altarPicks.All(pick => (chased == pick.Key) == pick.Value);
            if (holds) return new DsrP5WrathOfTheHeavensState(vedrfolnir, near, marked[0], marked[1], marked[2], struck, marked[3], drops, chased);

            DsrP5WrathJob JobOf(PartyRole seat)
                => marked.IndexOf(seat) is var mark and >= 0 ? Marks[mark] : seat == drops ? DsrP5WrathJob.LiquidHeaven : DsrP5WrathJob.Nothing;
        }
    }

    // Any four take Doom. `line` is the order everyone lines up in, which leaves the Dooms nearest its ends the farthest
    // apart, with the circles.
    public static DsrP5DeathOfTheHeavensState Death(Rng rng, PartyRole player, DsrP5KingThordanStateOverrides overrides, IReadOnlyList<PartyRole> line,
        out bool held)
    {
        var doomPicks = Picks(overrides.Doomed, player);
        var symbols = Picks(overrides.Symbol, player);
        foreach (var (seat, symbol) in symbols)
            if (symbol is PlaystationMarker.Circle or PlaystationMarker.Cross) doomPicks.TryAdd(seat, symbol == PlaystationMarker.Circle);
        var darkscale = overrides.Darkscale is { } side ? Direction.Cardinal[(int)side] : rng.NextCardinal();
        var guerrique = overrides.GuerriqueNearDarkscale ?? rng.NextBool() ? darkscale : darkscale.Flip();
        var thordan = overrides.Thordan is { } point ? Direction.All[(int)point] : rng.NextDirection();
        var eye = thordan.Flip().Rotate((overrides.Eye ?? (DsrP5Eye)rng.NextInt(3)) switch
        {
            DsrP5Eye.Clockwise => 1,
            DsrP5Eye.Counterclockwise => -1,
            _ => 0,
        });
        held = true;
        for (var draw = 0; ; draw++)
        {
            if (draw == Draws)
            {
                held = false;
                doomPicks = [];
                symbols = [];
            }
            var doomed = FirstPicked(rng, doomPicks).Take(4).ToList();
            var rolled = new DsrP5DeathOfTheHeavensState(darkscale, guerrique, thordan, eye, [.. rng.Shuffle(PerRole.All.Except(doomed)), .. rng.Shuffle(doomed)]);
            var inLine = line.Where(doomed.Contains).ToList();
            var marks = rolled.Markers([inLine[0], inLine[^1]]);
            if (doomPicks.All(pick => doomed.Contains(pick.Key) == pick.Value) && symbols.All(pick => marks[pick.Key] == pick.Value)) return rolled;
        }
    }

    // A seat that asks for a Doom with a triangle or a square and for no place stands one in from the end it would have
    // had, where its Doom would bring it a circle.
    public static IReadOnlyList<PartyRole> Line(PartyRole player, DsrP5KingThordanStateOverrides overrides)
    {
        var places = new PartyRole?[8];
        foreach (var (seat, place) in Picks(overrides.LinePlace, player))
            if (place is >= 1 and <= 8 && places[place - 1] is null) places[place - 1] = seat;
        var open = Enumerable.Range(0, places.Length).Where(place => places[place] is null).ToList();
        var rest = new Queue<PartyRole>(UsualLine.Where(seat => !places.Contains(seat)));
        foreach (var place in open) places[place] = rest.Dequeue();
        var line = places.OfType<PartyRole>().ToList();
        var (doomed, symbols) = (Picks(overrides.Doomed, player), Picks(overrides.Symbol, player));
        foreach (var end in open.Where(place => place is 0 or 7 && IsForWithin(line[place])).ToList())
            if (open.Where(place => place is not (0 or 7) && !IsForWithin(line[place])).OrderBy(place => Math.Abs(place - end)).Select(place => (int?)place).FirstOrDefault() is { } within)
                (line[end], line[within]) = (line[within], line[end]);
        return line;

        bool IsForWithin(PartyRole seat)
            => doomed.GetValueOrDefault(seat) && symbols.GetValueOrDefault(seat, PlaystationMarker.Circle) is PlaystationMarker.Triangle or PlaystationMarker.Square;
    }

    private static Dictionary<PartyRole, T> Picks<T>(PerRoleSetting<T> setting, PartyRole player) where T : struct
        => setting.Resolve(player).ToDictionary(pick => pick.Role, pick => pick.Value);

    // Everyone in a random order, those who asked for it first and those who refused it last.
    private static IEnumerable<PartyRole> FirstPicked(Rng rng, IReadOnlyDictionary<PartyRole, bool> picks)
        => rng.Shuffle(PerRole.All).OrderBy(seat => picks.TryGetValue(seat, out var wants) ? wants ? 0 : 2 : 1);
}
