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

    private static readonly DsrP5WrathJob[] Jobs =
    [
        DsrP5WrathJob.IgnasseTether, DsrP5WrathJob.VellguineTether, DsrP5WrathJob.SkywardLeap, DsrP5WrathJob.Cauterize, DsrP5WrathJob.LiquidHeaven,
        DsrP5WrathJob.Nothing, DsrP5WrathJob.Nothing, DsrP5WrathJob.Nothing,
    ];

    public static bool CanDealWrath(DsrP5KingThordanStateOverrides overrides) => Wrath(new Rng(1), MainTank, overrides, out var held) is not null && held;

    public static bool CanDealDeath(DsrP5KingThordanStateOverrides overrides)
        => Death(new Rng(1), MainTank, overrides, Line(MainTank, overrides), out var held) is not null && held;

    // Three different players take the two tethers and the blue marker, and one of the other five the Cauterize marker.
    // Thunderstruck falls on any two of the eight, those four among them; Liquid Heaven on one without a marker or
    // Thunderstruck, and Altar Flare on one of the four without it.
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
            var open = rng.Shuffle(Jobs).ToList();
            var dealt = new Dictionary<PartyRole, DsrP5WrathJob>();
            foreach (var (seat, job) in jobs)
                if (open.Remove(job)) dealt[seat] = job;
            foreach (var seat in rng.Shuffle(PerRole.All).Where(seat => !dealt.ContainsKey(seat)))
            {
                dealt[seat] = open[0];
                open.RemoveAt(0);
            }
            var struck = FirstPicked(rng, struckPicks).Take(2).ToList();
            var holders = dealt.ToLookup(entry => entry.Value, entry => entry.Key);
            var markers = Jobs.Take(4).Select(job => holders[job].Single()).ToList();
            var chased = FirstPicked(rng, altarPicks).Where(seat => markers.Contains(seat) && !struck.Contains(seat)).ToList();
            var drops = holders[DsrP5WrathJob.LiquidHeaven].Single();
            if (chased.Count == 0 || struck.Contains(drops)) continue;
            var holds = jobs.All(pick => dealt[pick.Key] == pick.Value) && struckPicks.All(pick => struck.Contains(pick.Key) == pick.Value)
                && altarPicks.All(pick => (chased[0] == pick.Key) == pick.Value);
            if (holds) return new DsrP5WrathOfTheHeavensState(vedrfolnir, near, markers[0], markers[1], markers[2], struck, markers[3], drops, chased[0]);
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

    public static IReadOnlyList<PartyRole> Line(PartyRole player, DsrP5KingThordanStateOverrides overrides)
    {
        var places = new PartyRole?[8];
        foreach (var (seat, place) in Picks(overrides.LinePlace, player))
            if (place is >= 1 and <= 8 && places[place - 1] is null) places[place - 1] = seat;
        var rest = new Queue<PartyRole>(UsualLine.Where(seat => !places.Contains(seat)));
        return places.Select(seat => seat ?? rest.Dequeue()).ToList();
    }

    private static Dictionary<PartyRole, T> Picks<T>(PerRoleSetting<T> setting, PartyRole player) where T : struct
        => setting.Resolve(player).ToDictionary(pick => pick.Role, pick => pick.Value);

    // Everyone in a random order, those who asked for it first and those who refused it last.
    private static IEnumerable<PartyRole> FirstPicked(Rng rng, IReadOnlyDictionary<PartyRole, bool> picks)
        => rng.Shuffle(PerRole.All).OrderBy(seat => picks.TryGetValue(seat, out var wants) ? wants ? 0 : 2 : 1);
}
