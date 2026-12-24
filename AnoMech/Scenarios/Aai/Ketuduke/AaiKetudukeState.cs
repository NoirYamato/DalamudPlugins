using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Aai.Ketuduke;

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AaiKetudukeState
{
    public AaiKetudukePart StartsWith { get; }
    public float StartsAt { get; }

    public AaiGale FirstGale { get; }

    public AaiHydro BlowingBubblesFirst { get; }
    public AaiBlowers Blowers { get; }

    public AaiTides FirstTides { get; }
    public AaiStrewnBubbles FirstRows { get; }

    public AaiSnakes Snakes { get; }
    public IReadOnlyDictionary<PartyRole, AaiNet> SnakeNets { get; }

    public AaiHydro AngrySeasFirst { get; }

    public AaiOrbs Orbs { get; }

    public AaiGale LastGale { get; }

    public AaiTides LastTides { get; }
    public AaiStrewnBubbles LastRows { get; }

    // The run's own, for the strat to look at.
    internal SimEnemy? Ketuduke { get; set; }

    private static readonly AaiNet[] TwoAndTwo = [AaiNet.Bubble, AaiNet.Bubble, AaiNet.Bind, AaiNet.Bind];

    public AaiKetudukeState(Rng rng, SimParty party, AaiKetudukeStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AaiKetudukeParts.FightClock(StartsWith);

        var bubbled = rng.NextValue(overrides.FirstBubbled);
        var hydro = rng.NextValue(overrides.FirstHydro);
        FirstGale = Gale(rng, overrides.FirstWinds, overrides.FirstLayout, bubbled, hydro);

        BlowingBubblesFirst = rng.NextValue(overrides.BlowingBubblesFirst);
        Blowers = rng.NextValue(overrides.Blowers);

        FirstTides = rng.NextValue(overrides.FirstTides);
        FirstRows = new AaiStrewnBubbles(rng.NextValue(overrides.FirstRowWalls), Either(rng, overrides.FirstRowsAreTheOthers));

        var crystals = rng.NextValue(overrides.SnakeCrystals);
        var snakes = rng.Shuffle(AaiSnakes.Clockwise.ToList()).Take(2).Order().ToList();
        Snakes = new AaiSnakes(crystals, overrides.BubbledSnakes ?? snakes);
        SnakeNets = SeatDeal.Of(rng, party.Seats, TwoAndTwo, overrides.SnakeNets.Resolve(party));

        AngrySeasFirst = rng.NextValue(overrides.AngrySeasFirst);

        Orbs = new AaiOrbs(rng.NextValue(overrides.Orbs), Either(rng, overrides.OrbsMirrored));

        // The second round always brings what the first did not.
        LastGale = Gale(rng, overrides.LastWinds, overrides.LastLayout, TheOther(bubbled), TheOther(hydro));

        // UNVERIFIED: that the tides always come the other way round at the last; seen so in the four that showed both.
        LastTides = overrides.LastTides ?? TheOther(FirstTides);
        LastRows = new AaiStrewnBubbles(rng.NextValue<AaiRowWalls>(), Either(rng, null));
    }

    private static AaiGale Gale(Rng rng, AaiWinds? winds, int? layout, AaiPair bubbled, AaiHydro hydro)
    {
        var blow = rng.NextValue(winds);
        var rolled = rng.Next(AaiGale.Layouts);
        return new AaiGale(blow, layout ?? rolled, bubbled, hydro);
    }

    private static bool Either(Rng rng, bool? pinned)
    {
        var rolled = rng.Next(2) == 0;
        return pinned ?? rolled;
    }

    public static AaiPair TheOther(AaiPair pair) => pair == AaiPair.Supports ? AaiPair.Dps : AaiPair.Supports;
    public static AaiTides TheOther(AaiTides tides) => tides == AaiTides.OutThenIn ? AaiTides.InThenOut : AaiTides.OutThenIn;
    public static AaiHydro TheOther(AaiHydro hydro) => hydro == AaiHydro.Stacks ? AaiHydro.Spreads : AaiHydro.Stacks;

    public static readonly PartyRole[] Supports = [PartyRole.MainTank, PartyRole.RegenHealer];
    public static readonly PartyRole[] Dps = [PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    public static PartyRole[] Of(AaiPair pair) => pair == AaiPair.Supports ? Supports : Dps;
}
