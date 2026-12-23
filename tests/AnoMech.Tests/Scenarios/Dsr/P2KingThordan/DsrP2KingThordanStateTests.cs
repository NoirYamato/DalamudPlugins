using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P2KingThordan;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Tests;

public class DsrP2KingThordanStateTests
{
    private static readonly PartyRole[] Tanks = [MainTank, OffTank];
    private static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];

    // A multiplayer test can leave a hosting session installed, which would make every pick a seat's.
    [SetUp]
    public void PlaySolo()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = false;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    private static DsrP2KingThordanState Roll(int seed, DsrP2KingThordanStateOverrides? overrides = null, PartyRole player = MainTank)
        => new(new Rng(seed), player, overrides ?? new DsrP2KingThordanStateOverrides());

    private static string Deal(IEnumerable<DsrP2Tower> towers) => string.Join(" ", towers.Select(tower => $"{tower.Degrees:F0}/{tower.Radius:F0}"));

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Enumerable.Range(0, 600).Select(seed => Roll(seed)).ToList();

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.Divers.Select(degrees => degrees % 180f).Append(state.SafeEnd % 180f), Is.EquivalentTo(new[] { 0f, 45f, 90f, 135f }),
                    "three dives on three of the four lines");
                Assert.That(state.Leapt, Has.Count.EqualTo(3).And.No.AnyOf(MainTank, OffTank));
                Assert.That(state.Leapt.Append(state.AdelphelTether).Append(state.JanlenouxTether).Distinct().Count(), Is.EqualTo(5),
                    "the tethers start on two of the three no leap marks");
                Assert.That(Tanks, Does.Not.Contain(state.AdelphelTether).And.Not.Contain(state.JanlenouxTether));
                Assert.That(MathF.Abs(Turn(state.GazeAt, state.EyeAt)), Is.GreaterThanOrEqualTo(90f));
                Assert.That(state.EyeSlot * 45f, Is.EqualTo(state.EyeAt % 360f));
                Assert.That(state.FirstSword, Is.Not.EqualTo(state.SecondSword));
                Assert.That(state.Prey, Has.Count.EqualTo(2));
                Assert.That(state.Prey.Select(role => Supports.Contains(role)), Has.All.EqualTo(state.PreyOn == DsrP2PreyOn.Supports));
                Assert.That(state.Towers, Has.Count.EqualTo(8).And.Unique);
                Assert.That(state.Towers.Count(tower => tower.Quadrant is not null), Is.EqualTo(5).Or.EqualTo(6));
                Assert.That(state.Towers.Where(tower => tower.Quadrant is not null).CountBy(tower => tower.Quadrant).Select(quadrant => quadrant.Value).ToList(),
                    Has.Count.EqualTo(4).And.All.InRange(1, 2));
            }
            Assert.That(rolled.Select(s => (s.SafeLine, s.HeavyImpact)).Distinct().Count(), Is.EqualTo(16));
            Assert.That(rolled.Select(s => s.LeapSide).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => (s.GazeSide, s.Eye)).Distinct().Count(), Is.EqualTo(40));
            Assert.That(rolled.Select(s => (s.Zephirin, s.Blades)).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => string.Join(" ", s.Prey.Order())).Distinct().Count(), Is.EqualTo(12));
            Assert.That(rolled.Select(s => string.Join(" ", s.Leapt.Order())).Distinct().Count(), Is.EqualTo(20));
            Assert.That(rolled.Select(s => (s.FirstSwing, s.SecondSwing, s.Bladedance, s.HiemalOn)).Distinct().Count(), Is.EqualTo(16));
            Assert.That(rolled.Count(s => s.Towers.Count(tower => tower.Quadrant is not null) == 6), Is.InRange(290, 395));
        });
    }

    // Everything of Strength's second half lies as it should from each of the eight sides he can land on.
    [Test]
    public void TheSecondHalfTurnsWithTheSideHeLandsOn([Values] DsrP2Direction side)
    {
        var state = Roll(3, new DsrP2KingThordanStateOverrides { LeapSide = side });
        float[] adelphel = [120f, 165f, 330f, 255f, 60f, 345f, 30f, 75f];
        var pools = state.Pools().Select(pool => new Vector2(pool.X, pool.Z)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That((state.AdelphelAt + 360f) % 360f, Is.EqualTo(adelphel[(int)side]));
            Assert.That(MathF.Abs(Turn(state.AdelphelAt, state.JanlenouxAt)), Is.EqualTo(120f));
            Assert.That(state.GrinnauxAt, Is.EqualTo((int)side % 2 == 0 ? 0f : 45f));
            Assert.That(pools, Has.Count.EqualTo(8).And.Unique);
            Assert.That(pools.Count(pool => MathF.Abs(pool.Length() - 18f) < 0.01f), Is.EqualTo(4));
            Assert.That(pools.Count(pool => MathF.Abs(pool.Length() - 8f) < 0.01f), Is.EqualTo((int)side % 2 == 0 ? 1 : 0));
        });
    }

    // Both charge out to north and south, then twice round the way they face, the spheres on their thirds.
    [Test]
    public void TheChargesAndTheSpheresAreMirrored([Values] DsrP2Turn turn)
    {
        var state = Roll(3, new DsrP2KingThordanStateOverrides { Blades = turn });
        var way = turn == DsrP2Turn.Clockwise ? 1f : -1f;
        var janlenoux = state.ChargesBy(state.JanlenouxCharges, DsrP2KingThordanState.JanlenouxFaces);
        var adelphel = state.ChargesBy(state.AdelphelCharges, DsrP2KingThordanState.AdelphelFaces);
        var spheres = DsrP2KingThordanState.SpheresOf(janlenoux);

        Assert.Multiple(() =>
        {
            Assert.That(janlenoux[0].X, Is.EqualTo(-5f * way));
            Assert.That(Vector3.Distance(janlenoux[1], new(0f, 0f, -21f)), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(janlenoux[2], At(112.5f * way, 21f)), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(janlenoux[3], At(225f * way, 21f)), Is.LessThan(0.01f));
            for (var i = 0; i < 4; i++) Assert.That(Vector3.Distance(adelphel[i], -janlenoux[i]), Is.LessThan(0.01f));
            Assert.That(spheres, Has.Count.EqualTo(9));
            Assert.That(spheres[1].Length(), Is.EqualTo(10.8f).Within(0.05f));
            foreach (var third in new[] { 3, 4, 6, 7 }) Assert.That(spheres[third].Length(), Is.EqualTo(13.0f).Within(0.1f));
        });
    }

    // Prey ends on north and south whoever has it, and each cardinal keeps one support and one DPS.
    [Test]
    public void PreyAlwaysEndsNorthAndSouth()
    {
        var pairs = DsrP2KingThordanState.PreyPairs(null, []).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(pairs, Has.Count.EqualTo(12));
            foreach (var pair in pairs)
            {
                var at = DsrP2KingThordanState.CardinalsFor(pair);
                Assert.That(pair.Select(role => at[role]), Is.EquivalentTo(new[] { 0, 2 }), string.Join(" ", pair));
                Assert.That(at.Where(one => Supports.Contains(one.Key)).Select(one => one.Value), Is.EquivalentTo(new[] { 0, 1, 2, 3 }));
                Assert.That(at.Where(one => !Supports.Contains(one.Key)).Select(one => one.Value), Is.EquivalentTo(new[] { 0, 1, 2, 3 }));
            }
            var melee = DsrP2KingThordanState.CardinalsFor(new HashSet<PartyRole> { MeleeDpsA, PhysRangedDps });
            Assert.That((melee[MeleeDpsA], melee[CasterDps]), Is.EqualTo((2, 3)), "west with Prey, north with Prey too: counter-clockwise, to the south");
            var healer = DsrP2KingThordanState.CardinalsFor(new HashSet<PartyRole> { RegenHealer, OffTank });
            Assert.That((healer[RegenHealer], healer[MainTank]), Is.EqualTo((0, 3)), "west with Prey: clockwise first, to the north");
        });
    }

    // One pick leaves every other roll of the seed as it was.
    [Test]
    public void APickMovesNoOtherRoll()
    {
        foreach (var seed in Enumerable.Range(0, 60))
        {
            var free = Roll(seed);
            var picked = Roll(seed, new DsrP2KingThordanStateOverrides
            {
                HeavyImpact = DsrP2Cardinal.West, LeapSide = DsrP2Direction.Southwest, Bladedance = DsrP2Bladedance.Long, GazeSide = DsrP2Direction.East,
                Eye = DsrP2Eye.Opposite, Zephirin = DsrP2Corner.Southeast, Blades = DsrP2Turn.Clockwise, FirstSwing = DsrP2Swing.LeftFirst,
            });
            Assert.That((picked.HeavyImpact, picked.LeapSide, picked.Eye, picked.Zephirin),
                Is.EqualTo((DsrP2Cardinal.West, DsrP2Direction.Southwest, DsrP2Eye.Opposite, DsrP2Corner.Southeast)));
            Assert.That(picked.Divers, Is.EqualTo(free.Divers));
            Assert.That(picked.Leapt, Is.EquivalentTo(free.Leapt));
            Assert.That((picked.AdelphelTether, picked.JanlenouxTether), Is.EqualTo((free.AdelphelTether, free.JanlenouxTether)));
            Assert.That((picked.FirstSword, picked.SecondSword), Is.EqualTo((free.FirstSword, free.SecondSword)));
            Assert.That(picked.Prey, Is.EquivalentTo(free.Prey));
            Assert.That(Deal(picked.Towers), Is.EqualTo(Deal(free.Towers)));
            Assert.That((picked.HiemalOn, picked.SecondSwing), Is.EqualTo((free.HiemalOn, free.SecondSwing)));
        }
    }

    [Test]
    public void ASoloPlayersPicksReachItsOwnSeat([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] bool marked,
        [Values] DsrP2Sword sword, [Values] DsrP2QuadrantTowers towers)
    {
        foreach (var seed in Enumerable.Range(0, 20))
        {
            var overrides = new DsrP2KingThordanStateOverrides();
            if (!seat.IsTank()) overrides.Leap.Mine = marked;
            overrides.Sword.Mine = sword;
            overrides.Prey.Mine = marked;
            overrides.Quadrant.Mine = towers;
            Assert.That(overrides.Validate().Problems, Is.Empty);
            var state = Roll(seed, overrides, seat);
            var quadrant = DsrP2KingThordanState.CardinalsFor(state.Prey)[seat];
            Assert.That(state.Leapt.Contains(seat), Is.EqualTo(marked && !seat.IsTank()));
            Assert.That(state.Prey.Contains(seat), Is.EqualTo(marked));
            Assert.That((state.FirstSword == seat, state.SecondSword == seat), Is.EqualTo((sword == DsrP2Sword.First, sword == DsrP2Sword.Second)));
            Assert.That(state.Towers.Count(tower => tower.Quadrant == quadrant), Is.EqualTo(towers == DsrP2QuadrantTowers.Two ? 2 : 1));
        }
    }

    [Test]
    public void AHostsPicksReachEverySeat()
    {
        PerRole.ForceSeats = true;
        foreach (var seed in Enumerable.Range(0, 80))
        {
            var wanted = Roll(1000 + seed);
            var at = DsrP2KingThordanState.CardinalsFor(wanted.Prey);
            var overrides = new DsrP2KingThordanStateOverrides { AdelphelTether = wanted.AdelphelTether, JanlenouxTether = wanted.JanlenouxTether };
            foreach (var role in PerRole.All)
            {
                if (!role.IsTank()) overrides.Leap[role] = wanted.Leapt.Contains(role);
                overrides.Sword[role] = role == wanted.FirstSword ? DsrP2Sword.First : role == wanted.SecondSword ? DsrP2Sword.Second : DsrP2Sword.None;
                overrides.Prey[role] = wanted.Prey.Contains(role);
                overrides.Quadrant[role] = wanted.Towers.Count(tower => tower.Quadrant == at[role]) == 2 ? DsrP2QuadrantTowers.Two : DsrP2QuadrantTowers.One;
            }
            Assert.That(overrides.Validate().Problems, Is.Empty);
            var state = Roll(seed, overrides);
            Assert.That(state.Leapt, Is.EquivalentTo(wanted.Leapt));
            Assert.That((state.AdelphelTether, state.JanlenouxTether), Is.EqualTo((wanted.AdelphelTether, wanted.JanlenouxTether)));
            Assert.That((state.FirstSword, state.SecondSword), Is.EqualTo((wanted.FirstSword, wanted.SecondSword)));
            Assert.That(state.Prey, Is.EquivalentTo(wanted.Prey));
            for (var quadrant = 0; quadrant < 4; quadrant++)
                Assert.That(state.Towers.Count(tower => tower.Quadrant == quadrant), Is.EqualTo(wanted.Towers.Count(tower => tower.Quadrant == quadrant)));
        }
    }

    // Neither Prey nor its group is picked, and only some pairs give every seat what it asks for.
    [Test]
    public void SeveralSeatsQuadrantsAreDealtTogether([Values] bool northsPairSplits)
    {
        PerRole.ForceSeats = true;
        var dealt = new HashSet<string>();
        foreach (var seed in Enumerable.Range(0, 120))
        {
            var overrides = new DsrP2KingThordanStateOverrides();
            if (northsPairSplits) (overrides.Quadrant[MainTank], overrides.Quadrant[PhysRangedDps]) = (DsrP2QuadrantTowers.Two, DsrP2QuadrantTowers.One);
            else (overrides.Quadrant[ShieldHealer], overrides.Quadrant[MeleeDpsB], overrides.Quadrant[RegenHealer]) = (DsrP2QuadrantTowers.One, DsrP2QuadrantTowers.Two, DsrP2QuadrantTowers.Two);
            Assert.That(overrides.Validate().Problems, Is.Empty);
            var state = Roll(seed, overrides);
            var at = DsrP2KingThordanState.CardinalsFor(state.Prey);
            foreach (var role in PerRole.All)
                if (overrides.Quadrant[role] is { } wants)
                    Assert.That(state.Towers.Count(tower => tower.Quadrant == at[role]), Is.EqualTo(wants == DsrP2QuadrantTowers.Two ? 2 : 1), $"{role} with Prey on {string.Join(" ", state.Prey)}");
            dealt.Add(string.Join(" ", state.Prey.Order()));
        }
        Assert.That(dealt, Has.Count.GreaterThan(2), "whichever pairs allow it");
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("a tank marked for a leap", o => o.Leap[MainTank] = true),
        Case("four leaps", o => o.Leap[RegenHealer] = o.Leap[ShieldHealer] = o.Leap[MeleeDpsA] = o.Leap[MeleeDpsB] = true),
        Case("four who refuse a leap", o => o.Leap[RegenHealer] = o.Leap[ShieldHealer] = o.Leap[MeleeDpsA] = o.Leap[MeleeDpsB] = false),
        Case("a tether on a tank", o => o.AdelphelTether = OffTank),
        Case("both tethers on one player", o => o.AdelphelTether = o.JanlenouxTether = CasterDps),
        Case("a tether and a leap", o =>
        {
            o.JanlenouxTether = CasterDps;
            o.Leap[CasterDps] = true;
        }),
        Case("two refusing a leap beside two tethers", o =>
        {
            (o.AdelphelTether, o.JanlenouxTether) = (MeleeDpsA, MeleeDpsB);
            o.Leap[RegenHealer] = o.Leap[ShieldHealer] = false;
        }),
        Case("two first swords", o => o.Sword[MainTank] = o.Sword[CasterDps] = DsrP2Sword.First),
        Case("seven without a sword", o =>
        {
            foreach (var role in PerRole.All.Take(7)) o.Sword[role] = DsrP2Sword.None;
        }),
        Case("Prey on a tank and a DPS", o => o.Prey[MainTank] = o.Prey[CasterDps] = true),
        Case("Prey on the DPS and a tank", o =>
        {
            o.PreyOn = DsrP2PreyOn.Dps;
            o.Prey[MainTank] = true;
        }),
        Case("three Preys", o => o.Prey[MainTank] = o.Prey[OffTank] = o.Prey[RegenHealer] = true),
        Case("Prey on the supports and three refusing it", o =>
        {
            o.PreyOn = DsrP2PreyOn.Supports;
            o.Prey[MainTank] = o.Prey[OffTank] = o.Prey[RegenHealer] = false;
        }),
        Case("two towers in every quadrant", o =>
        {
            foreach (var role in PerRole.All) o.Quadrant[role] = DsrP2QuadrantTowers.Two;
        }),
    ];

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReportedAndLeftOut(Action<DsrP2KingThordanStateOverrides> pick)
    {
        PerRole.ForceSeats = true;
        var overrides = new DsrP2KingThordanStateOverrides();
        pick(overrides);

        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        foreach (var seed in Enumerable.Range(0, 40))
        {
            var state = Roll(seed, overrides);
            Assert.That(state.Leapt, Has.Count.EqualTo(3).And.No.AnyOf(MainTank, OffTank));
            Assert.That(state.Leapt.Append(state.AdelphelTether).Append(state.JanlenouxTether).Distinct().Count(), Is.EqualTo(5));
            Assert.That(state.FirstSword, Is.Not.EqualTo(state.SecondSword));
            Assert.That(state.Prey.Select(role => Supports.Contains(role)).Distinct().Count(), Is.EqualTo(1));
            Assert.That(state.Towers, Has.Count.EqualTo(8).And.Unique);
        }
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        PerRole.ForceSeats = true;
        var overrides = new DsrP2KingThordanStateOverrides
        {
            StartFrom = DsrP2KingThordanPart.PreyAndComets, SafeLine = DsrP2Line.EastWest, HeavyImpact = DsrP2Cardinal.South, LeapSide = DsrP2Direction.Northwest,
            AdelphelTether = CasterDps, JanlenouxTether = RegenHealer, Bladedance = DsrP2Bladedance.Short, GazeSide = DsrP2Direction.West, Eye = DsrP2Eye.FiveEighths,
            Zephirin = DsrP2Corner.Northwest, Blades = DsrP2Turn.CounterClockwise, PreyOn = DsrP2PreyOn.Dps, Towers = DsrP2Towers.FiveAndThree,
            FirstSwing = DsrP2Swing.LeftFirst, SecondSwing = DsrP2Swing.RightFirst,
        };
        overrides.Leap[MeleeDpsA] = true;
        overrides.Sword[MainTank] = DsrP2Sword.Second;
        overrides.Prey[MeleeDpsB] = false;
        overrides.Quadrant[OffTank] = DsrP2QuadrantTowers.Two;
        var back = JsonSerializer.Deserialize<DsrP2KingThordanStateOverrides>(JsonSerializer.Serialize(overrides))!;

        Assert.That(JsonSerializer.Serialize(back), Is.EqualTo(JsonSerializer.Serialize(overrides)));
        Assert.That((back.StartFrom, back.Eye, back.Leap[MeleeDpsA], back.Sword[MainTank], back.Prey[MeleeDpsB], back.Quadrant[OffTank]),
            Is.EqualTo(((DsrP2KingThordanPart?)DsrP2KingThordanPart.PreyAndComets, (DsrP2Eye?)DsrP2Eye.FiveEighths, (bool?)true, (DsrP2Sword?)DsrP2Sword.Second,
                (bool?)false, (DsrP2QuadrantTowers?)DsrP2QuadrantTowers.Two)));
    }

    private static TestCaseData Case(string name, Action<DsrP2KingThordanStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
