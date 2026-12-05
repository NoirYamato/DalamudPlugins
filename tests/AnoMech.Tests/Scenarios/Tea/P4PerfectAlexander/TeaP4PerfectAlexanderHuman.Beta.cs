using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Plan = AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPlan;

namespace AnoMech.Tests;

// Its beta spots as the strat gives them: its role, its spot before the march, its J Jump bait if it baits one, its
// spread spot (the middle's trade included), its colour's stack, and the Optical Sight shown.
internal sealed record TeaP4BetaSpots(TeaP4BetaRole Role, Vector2 BeforeTheMarch, Vector2? Bait, Vector2 Spread, Vector2 Stack, TeaP4OpticalSightKind Sight)
{
    public Vector2 ForTheSight => Sight == TeaP4OpticalSightKind.Spread ? Spread : Stack;
}

internal sealed partial record TeaP4HumanStance
{
    // Where it stands for beta's march, from its spot before the march.
    public Func<Vector2, Vector2>? BeforeTheBetaMarch { get; init; }

    // Where it goes as beta's march ends, in place of its bait or of staying where the march left it; null: it stays.
    public Func<TeaP4BetaSpots, Vector2?>? AsTheBetaMarchEnds { get; init; }

    // It goes there only once its own House Arrest or Restraining Order has gone, as the Plaints are judged.
    public bool AfterThePlaints { get; init; }

    // Where it goes as the J Jumps land, in place of its spread or stack spot; null: it stays.
    public Func<TeaP4BetaSpots, Vector2?>? AsTheJJumpsLand { get; init; }

    // How much later than its reaction time it sets off as the J Jumps land.
    public float SightLate { get; init; }

    // This long after it set off as the J Jumps land, it walks on to its spread or stack spot.
    public float? BackToItsSightSpotAfter { get; init; }

    // Where it goes for Radiant Sacrament, from the Radiant point; null: it stays.
    public Func<Vector2, Vector2?>? ForRadiantSacrament { get; init; }

    // How much later than its reaction time it sets off for Radiant Sacrament.
    public float RadiantLate { get; init; }

    // It walks to Radiant Sacrament however far, where it would sprint a walk of 20 y and more, as the bots do.
    public bool WalksToRadiantSacrament { get; init; }
}

// The beta part. After Fate Projection beta's bar it reads every player's projection off the tethers from the players
// (98), the pairs off the tethers between projections (28 House Arrest between the shorts', 29 Restraining Order between
// the longs'), each pair member's colour off the shown resolves (18588 dark, 18587 light), the light Shared Sentence off
// its show (18598) and the beacons off the shown Reprobations (18594, 18595); the colour on a projection (2195's param)
// tells only the untethered apart. 0.43 s after the Shared Sentence's show it goes to its spot before the march, a
// reaction time later, but an untethered dark, which can't tell beacon from nothing until then, 0.3 s after the shown
// Reprobations. His warp out tells it the march's end, 6.88 s on, and 0.2 s after it a baiter goes to its wall. 0.3 s
// after the J Jumps land it goes to its spread spot, the middle's trade included, or its colour's stack, by the Optical
// Sight shown; 0.2 s after Reprobation to a yalm in from where the clone that showed Radiant Sacrament stands, 16.5 y out
// at most, sprinting there from 20 y whatever its pace, as a player who sees the clone land across the arena does; 0.5 s
// after Radiant Sacrament to its uptime spot.
internal sealed partial class TeaP4PerfectAlexanderHuman
{
    private const float TheBetaSpotsAfterTheSharedSentence = 0.43f;
    private const float AnUntetheredDarkGoesAfterTheShownReprobation = 0.3f;
    private const float TheBetaMarchEndsAfterHisWarp = 6.88f;
    private const float TheBaitsAfterTheMarch = 0.2f;
    private const float AfterThePlaintsBeat = 0.2f;
    private const float TheSightsSpotAfterTheJJumps = 0.3f;
    private const float TheRadiantPointAfterReprobation = 0.2f;
    private const float TheUptimeLayoutAfterRadiantSacrament = 0.5f;
    private const float TheRadiantPointIn = 1f, TheRadiantPointAtMost = 16.5f;
    private const float ARadiantWalkIsSprintedFrom = 20f;

    private const string ItsBetaProjection = "its beta projection", TheSharedSentenceShown = "the shared sentence shown",
        TheJJumpsShown = "the j jumps shown", TheBetaSightShown = "the beta optical sight shown", TheReprobationShown = "the reprobation shown",
        TheRadiantSacramentShown = "the radiant sacrament shown", HisBetaWarpOut = "his beta warp out", TheJJumps = "the j jumps",
        BetasReprobation = "beta's reprobation", RadiantSacramentFires = "radiant sacrament";

    // What a player sees by the part's end, if nobody died.
    internal static readonly string[] EveryBetaCue =
    [
        $"{ItsBetaProjection} 1", $"{TheSharedSentenceShown} 1", $"{TheJJumpsShown} 1", $"{TheBetaSightShown} 1", $"{TheReprobationShown} 1",
        $"{TheRadiantSacramentShown} 1", $"{HisBetaWarpOut} 1", $"{TheJJumps} 1", $"{BetasReprobation} 1", $"{RadiantSacramentFires} 1",
    ];

    // What it has read off a projection.
    private sealed class BetaProjection
    {
        public PartyRole? Seat;
        public bool? Colour, Resolve;
        public ushort? Future;
        public bool SharedSentence, Beacon;
    }

    private bool betaPlays, betasMarchTimed;
    private uint? betaProjection;
    private readonly Dictionary<uint, BetaProjection> betaProjections = [];
    private TeaP4OpticalSightKind? betaSight;
    private uint? radiantJumper;
    private bool waitsForTheShownReprobation, wentAfterThePlaints;

    public TeaP4BetaRole? BetaRole => betaProjection is { } its ? RoleOf(Projection(its), final: true) : null;

    private BetaProjection Projection(uint id) => betaProjections.TryGetValue(id, out var known) ? known : betaProjections[id] = new BetaProjection();

    private static uint Id(string hex) => uint.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    private void SawATether(ScenarioProbe p, string actor, uint[] args)
    {
        if (!betaPlays || args.Length < 3 || actor.Length == 0) return;
        var tether = args[1];
        if (tether == P4TetherId.Projection && seats.TryGetValue(actor, out var tethered))
        {
            Projection(args[2]).Seat = tethered;
            if (tethered != seat || betaProjection is not null) return;
            betaProjection = args[2];
            Count(ItsBetaProjection, p);
        }
        else if (tether is TeaPlaintIds.HouseArrestTether or TeaPlaintIds.RestrainingOrderTether && !seats.ContainsKey(actor))
            Projection(Id(actor)).Future = Projection(args[2]).Future = (ushort)tether;
    }

    private void SawAStatusOnAnother(string actor, ushort status, Dictionary<string, string> row)
    {
        if (!betaPlays || status != P4StatusId.ProjectionColour || seats.ContainsKey(actor)) return;
        var param = row["detail"].Split(' ').FirstOrDefault(part => part.StartsWith("param=", StringComparison.Ordinal))?["param=".Length..];
        if (!ushort.TryParse(param, out var colour)) return;
        Projection(Id(actor)).Colour = colour switch
        {
            P4StatusId.ProjectionLight => true,
            P4StatusId.ProjectionDark => false,
            _ => null,
        };
    }

    private void SawItsOwnStatusLost(ScenarioProbe p, ushort status)
    {
        if (!betaPlays || wentAfterThePlaints || !stance.AfterThePlaints || status is not (TeaPlaintIds.HouseArrest or TeaPlaintIds.RestrainingOrder)) return;
        wentAfterThePlaints = true;
        At("after the Plaints", p.Time + AfterThePlaintsBeat + late, (_, from) =>
        {
            if (AsTheMarchEnds() is { } to) WalkTo(from, false, to);
        });
    }

    private void SawABetaWarp(ScenarioProbe p, string actor, uint[] args)
    {
        if (!betaPlays || betasMarchTimed || actor != his || args.Length == 0 || args[0] != ActionTimelineId.WarpStart) return;
        betasMarchTimed = true;
        Count(HisBetaWarpOut, p);
        if (stance.AfterThePlaints) return;
        At("as beta's march ends", p.Time + TheBetaMarchEndsAfterHisWarp + TheBaitsAfterTheMarch + late, (_, from) =>
        {
            if (AsTheMarchEnds() is { } to) WalkTo(from, false, to);
        });
    }

    private void SawABetaAction(ScenarioProbe p, string rowKind, uint id, Dictionary<string, string> row)
    {
        if (id is P4ActionId.FateProjectionBeta or P4ActionId.FateCalibrationBeta && rowKind == "cast")
        {
            betaPlays = true;
            his ??= row["actor"];
            return;
        }
        if (!betaPlays) return;
        switch (id)
        {
            case P4ActionId.ShownDarkResolve or P4ActionId.ShownLightResolve when Target(row) is { } target:
                Projection(target).Resolve = id == P4ActionId.ShownLightResolve;
                break;
            case P4ActionId.ShownSharedSentence when Target(row) is { } target:
                Projection(target).SharedSentence = true;
                if (Count(TheSharedSentenceShown, p) == 1)
                    At("its spot before beta's march", p.Time + TheBetaSpotsAfterTheSharedSentence + late, (_, from) =>
                    {
                        if (ItsSpotBeforeTheMarch() is { } spot) WalkTo(from, false, spot);
                        else waitsForTheShownReprobation = true;
                    });
                break;
            case P4ActionId.ShownJJump:
                Count(TheJJumpsShown, p);
                break;
            case P4ActionId.ShownOpticalSightSpread or P4ActionId.ShownOpticalSightStack:
                betaSight = id == P4ActionId.ShownOpticalSightSpread ? TeaP4OpticalSightKind.Spread : TeaP4OpticalSightKind.Stack;
                Count(TheBetaSightShown, p);
                break;
            case P4ActionId.ShownIndividualReprobation or P4ActionId.ShownCollectiveReprobation when Target(row) is { } target:
                Projection(target).Beacon = true;
                if (Count(TheReprobationShown, p) == 1)
                    At("its spot before beta's march, as an untethered dark", p.Time + AnUntetheredDarkGoesAfterTheShownReprobation + late, (_, from) =>
                    {
                        if (waitsForTheShownReprobation && ItsSpotBeforeTheMarch() is { } spot) WalkTo(from, false, spot);
                    });
                break;
            case P4ActionId.ShownRadiantSacrament:
                radiantJumper = Id(row["actor"]);
                Count(TheRadiantSacramentShown, p);
                break;
            case P4ActionId.JJump when rowKind == "ability":
                if (Count(TheJJumps, p) == 1)
                {
                    var setsOff = p.Time + TheSightsSpotAfterTheJJumps + late + stance.SightLate;
                    At("its spot for beta's Optical Sight", setsOff, (_, from) =>
                    {
                        if (Spots() is { } spots && (stance.AsTheJJumpsLand is { } instead ? instead(spots) : spots.ForTheSight) is { } to) WalkTo(from, false, to);
                    });
                    if (stance.BackToItsSightSpotAfter is { } back)
                        At("back to its spot for beta's Optical Sight", setsOff + back, (_, from) =>
                        {
                            if (Spots() is { } spots) WalkTo(from, false, spots.ForTheSight);
                        });
                }
                break;
            case P4ActionId.IndividualReprobation or P4ActionId.CollectiveReprobation when rowKind == "ability":
                if (Count(BetasReprobation, p) == 1)
                    At("the Radiant point", p.Time + TheRadiantPointAfterReprobation + late + stance.RadiantLate, (_, from) =>
                    {
                        if (TheRadiantPoint() is not { } point) return;
                        if ((stance.ForRadiantSacrament is { } instead ? instead(point) : point) is { } to)
                            WalkTo(from, !stance.WalksToRadiantSacrament && Vector2.Distance(from, to) >= ARadiantWalkIsSprintedFrom, to);
                    });
                break;
            case P4ActionId.RadiantSacrament when rowKind == "ability":
                if (Count(RadiantSacramentFires, p) == 1)
                    At("the uptime layout after Radiant Sacrament", p.Time + TheUptimeLayoutAfterRadiantSacrament + late, (_, from) => WalkTo(from, false, ItsUptimeSpot()));
                break;
        }
    }

    private static uint? Target(Dictionary<string, string> row)
        => uint.TryParse(row["target"], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var target) ? target : null;

    // A projection's role as shown so far: an untethered light is the beacon once the Shared Sentence has shown, and an
    // untethered dark the beacon or the nothing only once the Reprobations have shown, or finally.
    private TeaP4BetaRole? RoleOf(BetaProjection projection, bool final)
    {
        var light = projection.Resolve ?? projection.Colour;
        if (projection.Future is { } future && light is { } pairs)
            return future == TeaPlaintIds.HouseArrestTether
                ? pairs ? TeaP4BetaRole.LightShort : TeaP4BetaRole.DarkShort
                : pairs ? TeaP4BetaRole.LightLong : TeaP4BetaRole.DarkLong;
        if (projection.SharedSentence) return TeaP4BetaRole.LightSharedSentence;
        if (light is not { } colour) return null;
        if (colour) return TeaP4BetaRole.LightBeacon;
        if (projection.Beacon) return TeaP4BetaRole.DarkBeacon;
        return final || counted.ContainsKey(TheReprobationShown) ? TeaP4BetaRole.DarkNothing : null;
    }

    private Vector2? ItsSpotBeforeTheMarch()
    {
        if (betaProjection is not { } its || RoleOf(Projection(its), final: false) is not { } role) return null;
        var spot = Plan.BetaSpotOf(role);
        return stance.BeforeTheBetaMarch?.Invoke(spot) ?? spot;
    }

    // Every seat's role as shown, once each has one.
    private IReadOnlyDictionary<PartyRole, TeaP4BetaRole>? EverySeatsRole()
    {
        var roles = new Dictionary<PartyRole, TeaP4BetaRole>();
        foreach (var projection in betaProjections.Values)
            if (projection.Seat is { } its && RoleOf(projection, final: true) is { } role) roles[its] = role;
        return roles.Count == PerRole.All.Length && roles.Values.Distinct().Count() == roles.Count ? roles : null;
    }

    private TeaP4BetaSpots? Spots()
    {
        if (BetaRole is not { } role) return null;
        var sight = betaSight ?? TeaP4OpticalSightKind.Spread;
        var spread = EverySeatsRole() is { } roles ? Plan.BetaSpotOf(seat, roles, TeaP4OpticalSightKind.Spread) : Plan.BetaSpotOf(role, TeaP4OpticalSightKind.Spread);
        return new TeaP4BetaSpots(role, Plan.BetaSpotOf(role), Plan.BetaBaits.TryGetValue(role, out var bait) ? bait : null, spread,
            Plan.BetaSpotOf(role, TeaP4OpticalSightKind.Stack), sight);
    }

    private Vector2? AsTheMarchEnds()
        => Spots() is { } spots ? stance.AsTheBetaMarchEnds is { } instead ? instead(spots) : spots.Bait : null;

    private Vector2? TheRadiantPoint()
    {
        if (radiantJumper is not { } clone || ((FakeBattleCharas)Natives.BattleCharas).Find(clone) is not { } drawn) return null;
        var origin = TeaZone.Instance.Origin;
        var landed = new Vector2(drawn.Position.X - origin.X, drawn.Position.Z - origin.Z);
        return landed.Length() <= TheRadiantPointIn ? Vector2.Zero : MathF.Min(landed.Length() - TheRadiantPointIn, TheRadiantPointAtMost) * Vector2.Normalize(landed);
    }
}
