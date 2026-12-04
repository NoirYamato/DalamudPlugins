using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Tests;

// The fight as the rule tests play it, with no strat: each seat put where the fight asks, cue by cue. Each part's plan
// fills in its own cues as it is built.
//
// The timeline, on the run's clock r = P + 2.0, P the fight's clock from Perfect Alexander turning targetable:
//   r 0.0   he stands in the middle facing north, untargetable and off the enemy list; Enigma Codex on every living seat
//   (each part adds its own lines here)
internal static class TeaP4PerfectAlexanderStage
{
    // A strat index no scenario has, so a run plays no strat.
    public const int NoStrat = int.MaxValue;

    public static void Seat(SimWorld world, PartyRole role, Vector2 spot) => TimelineRun.Place(world, role, spot.X, spot.Y);

    public static void EveryoneOn(SimWorld world, IReadOnlyDictionary<PartyRole, Vector2> spots) => TimelineRun.Place(world, spots);
}
