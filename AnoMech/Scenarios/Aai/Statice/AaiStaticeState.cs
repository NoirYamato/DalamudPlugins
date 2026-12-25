using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

// A missile or a claw, the player it goes after and the bearing it is unwrapped on.
public readonly record struct AaiChase(PartyRole Player, AaiChaser With, float Bearing);

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AaiStaticeState
{
    public static readonly IReadOnlyList<PartyRole> Supports = [PartyRole.MainTank, PartyRole.RegenHealer];
    public static readonly IReadOnlyList<PartyRole> Dps = [PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    public const int Traps = 6;

    public AaiStaticePart StartsWith { get; }
    public float StartsAt { get; }

    // One for each Trick Reload, and two Trapshootings for each of those.
    public IReadOnlyList<AaiGun> Guns { get; }
    private readonly IReadOnlyList<IReadOnlyList<PartyRole>> stacksGoAt;

    public AaiBombs FirstBombs { get; }

    public AaiBombs TurningBombs { get; }
    public int RingSteps { get; }
    public IReadOnlyList<PartyRole> FirstDarts { get; }

    public bool WestPopsFirst { get; }
    public IReadOnlyDictionary<PartyRole, AaiMarch> FirstMarches { get; }

    public AaiBombs PresentsBombs { get; }
    public IReadOnlyList<AaiChase> Chases { get; }
    public PartyRole FirstPairOn { get; }

    public AaiColour Forbidden { get; }
    public AaiArms Arms { get; }
    public IReadOnlyList<PartyRole> LastDarts { get; }
    public IReadOnlyList<PartyRole> LastChained { get; }
    public PartyRole LastPairOn { get; }

    public AaiBombs LastBombs { get; }
    public IReadOnlyDictionary<PartyRole, AaiTimer> LastTimers { get; }
    public IReadOnlyDictionary<AaiTimer, AaiMarch> LastMarches { get; }

    // The run's own, for the strat to look at: her, and the missile or the claw after each player.
    internal SimEnemy? Statice { get; set; }
    internal Dictionary<PartyRole, SimEnemy> Chasers { get; } = [];

    public IReadOnlyList<PartyRole> FirstChained => Chases.Where(chase => chase.With == AaiChaser.Missile).Select(chase => chase.Player).ToList();

    public AaiTrap Trap(int which) => which % 2 == 0 ? Guns[which / 2].FirstTrap : Guns[which / 2].LastTrap;

    // Whom a Trapshooting goes at should it stack: the first of these still up.
    public IReadOnlyList<PartyRole> StackGoesAt(int which) => stacksGoAt[which];

    public AaiMarch LastMarch(PartyRole role) => LastMarches[LastTimers[role]];

    public AaiStaticeState(Rng rng, SimParty party, AaiStaticeStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AaiStaticeParts.FightClock(StartsWith);

        Guns =
        [
            new(rng.NextValue(overrides.FirstGunFirst), rng.NextValue(overrides.FirstGunBlank)),
            new(rng.NextValue(overrides.SecondGunFirst), rng.NextValue(overrides.SecondGunBlank)),
            new(rng.NextValue(overrides.LastGunFirst), rng.NextValue(overrides.LastGunBlank)),
        ];
        stacksGoAt = Enumerable.Range(0, Traps).Select(_ => rng.Shuffle(party.Seats.Roles)).ToList();

        FirstBombs = OneOf(rng, AaiBombs.Every, overrides.FirstLit);

        TurningBombs = OneOf(rng, AaiBombs.Every, overrides.TurningLit);
        var steps = 3 + rng.Next(2);
        RingSteps = overrides.RingSteps ?? steps;
        FirstDarts = Holders(rng, party, ThreeHoldADart, overrides.FirstDarts);

        WestPopsFirst = rng.NextValue(overrides.FirstPop) == AaiPop.West;
        FirstMarches = FreeMarches(rng, party, overrides.FirstMarch.Resolve(party));

        PresentsBombs = RollPresentsBombs(rng, overrides);
        Chases = RollChases(rng, OneOfEach(rng, Picks(overrides.Chasers, AaiChaser.Missile, party)));
        FirstPairOn = Unchained(FirstChained)[rng.Next(2)];

        Forbidden = rng.NextValue(overrides.Forbidden);
        var startsOn = rng.Next(4);
        Arms = new AaiArms(overrides.ArmsStartOn ?? startsOn, rng.NextValue(overrides.ArmsTurn));
        LastDarts = Holders(rng, party, TwoHoldADart, overrides.LastDarts);
        LastChained = OneOfEach(rng, Picks(overrides.LastFireworks, AaiFirework.Chain, party));
        LastPairOn = Unchained(LastChained)[rng.Next(2)];

        // UNVERIFIED: that the north bomb always goes off.
        LastBombs = OneOf(rng, AaiBombs.Every.Where(bombs => bombs.Holds(AaiBombs.North)).ToList(), overrides.LastLit);
        LastTimers = SeatDeal.Of(rng, party.Seats, [AaiTimer.Short, AaiTimer.Short, AaiTimer.Long, AaiTimer.Long], overrides.LastTimers.Resolve(party));
        LastMarches = new Dictionary<AaiTimer, AaiMarch>
        {
            [AaiTimer.Short] = rng.NextValue(overrides.ShortMarch),
            [AaiTimer.Long] = rng.NextValue(overrides.LongMarch),
        };

        // UNVERIFIED: that any of the three may be the one that glows.
        FirstBombs = Glowing(FirstBombs);
        TurningBombs = Glowing(TurningBombs);
        PresentsBombs = Glowing(PresentsBombs);
        LastBombs = Glowing(LastBombs);

        AaiBombs Glowing(AaiBombs bombs) => bombs with { Glows = bombs.Lit[rng.Next(bombs.Lit.Count)] };
    }

    private static AaiBombs OneOf(Rng rng, IReadOnlyList<AaiBombs> all, IReadOnlyList<int>? pinned)
    {
        var rolled = all[rng.Next(all.Count)];
        return pinned is null ? rolled : new AaiBombs(pinned);
    }

    // The middle one always goes off there with two of the ring, and two of its ten pairs never come: 72 and 288, 144 and 216.
    internal static IReadOnlyList<AaiBombs> ForThePresents { get; } =
        AaiBombs.Every.Where(bombs => bombs.Holds(AaiBombs.Middle) && !(bombs.Holds(2) && bombs.Holds(5)) && !(bombs.Holds(3) && bombs.Holds(4))).ToList();

    private static AaiBombs RollPresentsBombs(Rng rng, AaiStaticeStateOverrides overrides)
    {
        var pattern = rng.NextValue(overrides.Presents);
        return OneOf(rng, ForThePresents.Where(bombs => bombs.OuterTwoAreNeighbours == (pattern == AaiPattern.Neighbours)).ToList(), overrides.PresentsLit);
    }

    private static readonly AaiDart[] ThreeHoldADart = [AaiDart.Yes, AaiDart.Yes, AaiDart.Yes, AaiDart.No];
    private static readonly AaiDart[] TwoHoldADart = [AaiDart.Yes, AaiDart.Yes, AaiDart.No, AaiDart.No];

    private static List<PartyRole> Holders(Rng rng, SimParty party, AaiDart[] darts, PerRoleSetting<AaiDart> picks) =>
        SeatDeal.Of(rng, party.Seats, darts, picks.Resolve(party)).Where(held => held.Value == AaiDart.Yes).Select(held => held.Key).Order().ToList();

    private static Dictionary<PartyRole, AaiMarch> FreeMarches(Rng rng, SimParty party, IReadOnlyList<(PartyRole Role, AaiMarch March)> picks)
    {
        var marches = party.Seats.Roles.ToDictionary(role => role, _ => rng.NextValue<AaiMarch>());
        foreach (var (role, march) in picks) marches[role] = march;
        return marches;
    }

    private static List<(PartyRole Role, bool Holds)> Picks<T>(PerRoleSetting<T> setting, T card, SimParty party) where T : struct, Enum =>
        setting.Resolve(party).Select(pick => (pick.Role, pick.Value.Equals(card))).ToList();

    // One support and one DPS.
    private static List<PartyRole> OneOfEach(Rng rng, List<(PartyRole Role, bool Holds)> picks) => new[] { Supports, Dps }.Select(pair =>
    {
        var rolled = pair[rng.Next(2)];
        return picks.Where(pick => pair.Contains(pick.Role)).Select(pick => (PartyRole?)(pick.Holds ? pick.Role : pair.First(other => other != pick.Role))).FirstOrDefault() ?? rolled;
    }).ToList();

    private static List<PartyRole> Unchained(IReadOnlyList<PartyRole> chained) => Supports.Concat(Dps).Except(chained).ToList();

    // The missiles come from two walls across from each other, the claws from nearer the middle on the same two sides.
    private static List<AaiChase> RollChases(Rng rng, IReadOnlyList<PartyRole> missiles)
    {
        var axis = 90f * rng.Next(2);
        var claws = Unchained(missiles);
        var missilesTurned = rng.Next(2);
        var clawsTurned = rng.Next(2);
        return
        [
            .. missiles.Select((role, which) => new AaiChase(role, AaiChaser.Missile, axis + 180f * ((which + missilesTurned) % 2))),
            .. claws.Select((role, which) => new AaiChase(role, AaiChaser.Claw, axis + 180f * ((which + clawsTurned) % 2))),
        ];
    }

    // How far from the middle a missile and a claw are unwrapped.
    public static Vector2 Unwrapped(AaiChase chase) => Geometry.At(chase.Bearing, chase.With == AaiChaser.Missile ? Geometry.MissilesStandOut : Geometry.ClawsStandOut);
}
