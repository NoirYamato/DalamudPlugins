using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amr.Moko;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AmrMokoStateTests
{
    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];

    // Seats as a host's or a headless run's picks go, unless a test plays solo.
    [SetUp]
    public void SeatTheParty()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = true;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    private static T InARun<T>(PartyRole player, Func<SimParty, T> read)
    {
        T result = default!;
        var run = ScenarioRun.Execute(typeof(AmrMokoScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p => result = read(p.World.Party),
        });
        Assert.That(run.Passed, run.ToString);
        return result;
    }

    private static List<AmrMokoState> Roll(int count, AmrMokoStateOverrides? overrides = null, PartyRole player = MainTank, bool solo = false)
        => InARun(player, party =>
        {
            PerRole.ForceSeats = !solo;
            var rolled = Enumerable.Range(0, count).Select(seed => new AmrMokoState(new Rng(seed), party, overrides ?? new AmrMokoStateOverrides())).ToList();
            PerRole.ForceSeats = true;
            return rolled;
        });

    // Whether a spot is in one of the lines' 15 y to either side.
    private static bool Explodes(IEnumerable<AmrLine> lines, Vector2 at) => lines.Any(line => line switch
    {
        AmrLine.NorthRow => MathF.Abs(at.Y + 10f) <= 15f,
        AmrLine.SouthRow => MathF.Abs(at.Y - 10f) <= 15f,
        AmrLine.Falling => MathF.Abs(at.X - at.Y) / MathF.Sqrt(2f) <= 15f,
        _ => MathF.Abs(at.X + at.Y) / MathF.Sqrt(2f) <= 15f,
    });

    private static Vector2 In(AmrCorner corner) => corner switch
    {
        AmrCorner.NorthWest => new(-17f, -17f),
        AmrCorner.NorthEast => new(17f, -17f),
        AmrCorner.SouthWest => new(-17f, 17f),
        _ => new(17f, 17f),
    };

    // Each pair of explosions leaves one corner, the second straight across north to south from the first.
    [Test]
    public void EachPairOfExplosionsLeavesOneCorner([Values] AmrCorner first)
    {
        var across = first switch
        {
            AmrCorner.NorthWest => AmrCorner.SouthWest, AmrCorner.SouthWest => AmrCorner.NorthWest,
            AmrCorner.NorthEast => AmrCorner.SouthEast, _ => AmrCorner.NorthEast,
        };
        var state = Roll(1, new AmrMokoStateOverrides { FirstCorner = first }).Single();

        Assert.That(Enum.GetValues<AmrCorner>().Where(corner => !Explodes(state.Explosions[0], In(corner))), Is.EqualTo(new[] { first }));
        Assert.That(Enum.GetValues<AmrCorner>().Where(corner => !Explodes(state.Explosions[1], In(corner))), Is.EqualTo(new[] { across }));
        Assert.That(state.Explosions.SelectMany(pair => pair), Is.EquivalentTo(Enum.GetValues<AmrLine>()), "each line once");
    }

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(800);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.Triples.Select(triple => triple.Count), Is.EqualTo(new[] { 3, 3, 3, 3 }));
                Assert.That(state.FleetingBlade, Is.Not.EqualTo(AmrBlade.Back));
                Assert.That(state.Pyres.Select(role => role is MainTank or RegenHealer), Is.EquivalentTo(new[] { true, false }), "one Pyre a half");
                Assert.That(state.Twins.SelectMany(set => set.Shadows).Select(twin => twin.On), Is.EquivalentTo(Seats), "each tethered once");
                Assert.That(state.Twins.SelectMany(set => set.Shadows).Select(twin => twin.Stands.X), Is.EqualTo(new[] { -8f, 8f, -8f, 8f }));
                Assert.That(state.Twins.SelectMany(set => set.Shadows).Select(twin => twin.SecondBlade), Has.None.EqualTo(AmrBlade.Front));
                Assert.That(state.Upwells, Is.EquivalentTo(Enum.GetValues<AmrLine>()));
                Assert.That(state.Soldiers.Select(twin => twin.On), Is.EquivalentTo(Seats));
                Assert.That(state.Soldiers.Select(twin => twin.Stands), Is.EquivalentTo(new Vector2[] { new(-8f, 0f), new(8f, 0f), new(0f, -8f), new(0f, 8f) }));
                foreach (var half in new[] { new[] { MainTank, RegenHealer }, [MeleeDpsA, PhysRangedDps] })
                    Assert.That(state.Soldiers.Where(twin => half.Contains(twin.On)).Select(twin => twin.SecondBlade), Is.EquivalentTo(new[] { AmrBlade.Right, AmrBlade.Left }));
            }
            Assert.That(rolled.SelectMany(s => s.Triples).SelectMany(triple => triple).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => (s.FirstCorner, s.FirstDebuff, s.FleetingBlade)).Distinct().Count(), Is.EqualTo(24));
            Assert.That(rolled.SelectMany(s => s.Twins).Select(set => (set.Claws, set.Edge)).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => string.Join(" ", s.Upwells)).Distinct().Count(), Is.EqualTo(24));
        });
    }

    // Which three cuts a Triple Kasumi-giri can be made of.
    [Test]
    public void EveryTripleIsOneTheFightCanMake()
    {
        var rolled = Roll(3000);
        var (early, late) = (rolled.SelectMany(s => s.Triples.Take(2)).ToList(), rolled.SelectMany(s => s.Triples.Skip(2)).ToList());

        Assert.Multiple(() =>
        {
            Assert.That(early.Concat(late).Select(Forms).Distinct(), Is.EquivalentTo(new[] { "OOB", "OBO", "BOO", "OBB", "BOB", "BBO" }));
            Assert.That(early.Concat(late).CountBy(Forms).Select(one => one.Value), Has.All.EqualTo(2000).Within(10).Percent);
            Assert.That(early.Select(Blades).Distinct().Count(), Is.EqualTo(24), "three different blades, in any order");
            Assert.That(early, Has.All.Matches<IReadOnlyList<AmrCut>>(triple => triple.DistinctBy(cut => cut.Blade).Count() == 3));
            Assert.That(late.Select(Blades).Distinct().Count(), Is.EqualTo(48), "never the first one again, and then any");
            Assert.That(late, Has.All.Matches<IReadOnlyList<AmrCut>>(triple => triple[0].Blade != triple[1].Blade));
            Assert.That(late.CountBy(Blades).Select(one => one.Value), Has.All.EqualTo(125).Within(45).Percent);
        });

        static string Forms(IReadOnlyList<AmrCut> triple) => string.Concat(triple.Select(cut => $"{cut.Form}"[0]));
        static string Blades(IReadOnlyList<AmrCut> triple) => string.Join(" ", triple.Select(cut => cut.Blade));
    }

    // One in the middle, always orange, and one in each corner, the one blue: an archer by the east or the west wall shoots the far
    // corner on its own row, one by the north or the south wall the corner it stands beside.
    [Test]
    public void FiveArchersShootTheMiddleAndTheCorners()
    {
        var rolled = Roll(200);

        Assert.Multiple(() =>
        {
            foreach (var archers in rolled.Select(state => state.Archers))
            {
                Assert.That(archers.Select(archer => archer.Shoots), Is.EquivalentTo(new Vector2[] { new(0f, 0f), new(13f, 13f), new(-13f, 13f), new(13f, -13f), new(-13f, -13f) }));
                Assert.That(archers.Count(archer => archer.Form == AmrForm.Blue), Is.EqualTo(1));
                Assert.That(archers.Single(archer => archer.Shoots == Vector2.Zero).Form, Is.EqualTo(AmrForm.Orange));
                foreach (var archer in archers.Where(archer => archer.Shoots != Vector2.Zero))
                    if (MathF.Abs(archer.Stands.X) > 20f) Assert.That(archer.Shoots, Is.EqualTo(new Vector2(-MathF.Sign(archer.Stands.X) * 13f, archer.Stands.Y)));
                    else Assert.That(archer.Shoots, Is.EqualTo(new Vector2(archer.Stands.X, MathF.Sign(archer.Stands.Y) * 13f)));
            }
            Assert.That(rolled.Select(s => (s.Archers.Single(archer => archer.Form == AmrForm.Blue).Shoots, s.Archers[2].Stands.Y > 0f)).Distinct().Count(), Is.EqualTo(8));
        });
    }

    // Each player is as likely on any of them.
    [Test]
    public void EveryDealIsAsLikelyAnyones()
    {
        var rolled = Roll(4800);
        Even(rolled.Select(s => $"{s.FleetingAt}"), 4);
        Even(rolled.Select(s => string.Join(" ", s.Pyres)), 4);
        Even(rolled.Select(s => string.Join(" ", s.Twins.SelectMany(set => set.Shadows).Select(twin => twin.On))), 24);
        Even(rolled.Select(s => string.Join(" ", s.Soldiers.OrderBy(twin => twin.On).Select(twin => twin.SecondBlade))), 4);
        Even(rolled.Select(s => string.Join(" ", s.Soldiers.OrderBy(twin => twin.On).Select(twin => twin.Stands))), 24);

        void Even(IEnumerable<string> deals, int ways)
        {
            var counted = deals.CountBy(deal => deal).ToList();
            Assert.That(counted, Has.Count.EqualTo(ways));
            Assert.That(counted.Select(deal => deal.Value), Has.All.EqualTo(rolled.Count / ways).Within(30).Percent);
        }
    }

    // One pick leaves every other roll of the seed as it was.
    [Test]
    public void APickMovesNoOtherRoll()
    {
        var overrides = new AmrMokoStateOverrides
        {
            FleetingAt = RegenHealer, FleetingBlade = AmrBlade.Left, FirstCorner = AmrCorner.SouthEast, FirstDebuff = AmrDebuff.Pyre,
            FirstEdge = AmrEdge.Far, FirstClaws = AmrClaws.NorthAndSouth, BlueCorner = AmrCorner.NorthEast,
        };
        overrides.Debuffs[PhysRangedDps] = AmrDebuff.Pyre;
        overrides.TwinBlades[MainTank] = AmrBlade.Back;
        overrides.SoldierBlades[RegenHealer] = AmrBlade.Right;

        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
        {
            Assert.That((picked.FleetingAt, picked.FleetingBlade, picked.FirstCorner, picked.FirstDebuff), Is.EqualTo((RegenHealer, AmrBlade.Left, AmrCorner.SouthEast, AmrDebuff.Pyre)));
            Assert.That(picked.Pyres, Is.EqualTo(new[] { free.Pyres[0], PhysRangedDps }));
            Assert.That((picked.Twins[0].Edge, picked.Twins[0].Claws), Is.EqualTo((AmrEdge.Far, AmrClaws.NorthAndSouth)));
            Assert.That((picked.Twins[1].Edge, picked.Twins[1].Claws), Is.EqualTo((free.Twins[1].Edge, free.Twins[1].Claws)));
            Assert.That(picked.Twins.SelectMany(set => set.Shadows).Select(twin => twin.On), Is.EqualTo(free.Twins.SelectMany(set => set.Shadows).Select(twin => twin.On)));
            Assert.That(picked.Twins.SelectMany(set => set.Shadows).Single(twin => twin.On == MainTank).SecondBlade, Is.EqualTo(AmrBlade.Back));
            Assert.That(picked.Twins.SelectMany(set => set.Shadows).Where(twin => twin.On != MainTank), Is.EqualTo(free.Twins.SelectMany(set => set.Shadows).Where(twin => twin.On != MainTank)));
            Assert.That(picked.Triples, Is.EqualTo(free.Triples));
            Assert.That(picked.Upwells, Is.EqualTo(free.Upwells));
            Assert.That(picked.Archers.Single(archer => archer.Form == AmrForm.Blue).Shoots, Is.EqualTo(new Vector2(13f, -13f)));
            Assert.That(picked.Archers.Select(archer => archer.Stands), Is.EqualTo(free.Archers.Select(archer => archer.Stands)));
            Assert.That(picked.Soldiers.Select(twin => (twin.On, twin.Stands)), Is.EqualTo(free.Soldiers.Select(twin => (twin.On, twin.Stands))));
            Assert.That(picked.Soldiers.Single(twin => twin.On == MainTank).SecondBlade, Is.EqualTo(AmrBlade.Left));
        }
    }

    [Test]
    public void ASoloPlayersPicksReachItsOwnSeat([ValueSource(nameof(Seats))] PartyRole seat)
    {
        foreach (var place in Enum.GetValues<AmrTwinPlace>())
        foreach (var debuff in Enum.GetValues<AmrDebuff>())
        foreach (var soldier in AmrMokoState.SoldiersBlades)
        {
            var overrides = new AmrMokoStateOverrides { FleetingAt = seat };
            (overrides.Twins.Mine, overrides.TwinBlades.Mine, overrides.Debuffs.Mine, overrides.SoldierBlades.Mine) = (place, AmrBlade.Back, debuff, soldier);
            foreach (var state in Roll(3, overrides, seat, solo: true))
            {
                Assert.That(state.FleetingAt, Is.EqualTo(seat));
                Assert.That(state.Pyres.Contains(seat), Is.EqualTo(debuff == AmrDebuff.Pyre));
                var shadows = state.Twins.SelectMany(set => set.Shadows).ToList();
                Assert.That((shadows[(int)place].On, shadows[(int)place].SecondBlade), Is.EqualTo((seat, AmrBlade.Back)));
                Assert.That(state.Soldiers.Single(twin => twin.On == seat).SecondBlade, Is.EqualTo(soldier));
            }
        }
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("two Pyres on the supports", o => o.Debuffs[MainTank] = o.Debuffs[RegenHealer] = AmrDebuff.Pyre),
        Case("two lone Flames on the DPS", o => o.Debuffs[MeleeDpsA] = o.Debuffs[PhysRangedDps] = AmrDebuff.Flame),
        Case("two on one shadow", o => o.Twins[MainTank] = o.Twins[PhysRangedDps] = AmrTwinPlace.SecondWest),
        Case("two of a half on one blade at Soldiers of Death", o => o.SoldierBlades[MeleeDpsA] = o.SoldierBlades[PhysRangedDps] = AmrBlade.Left),
    ];

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReported(Action<AmrMokoStateOverrides> pick)
    {
        var overrides = new AmrMokoStateOverrides();
        pick(overrides);
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        Assert.That(() => Roll(20, overrides), Throws.Nothing);
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new AmrMokoStateOverrides
        {
            StartFrom = AmrMokoPart.Azure, FleetingAt = MeleeDpsA, FleetingBlade = AmrBlade.Right, FirstCorner = AmrCorner.SouthWest, FirstDebuff = AmrDebuff.Flame,
            FirstEdge = AmrEdge.Near, FirstClaws = AmrClaws.EastAndWest, SecondEdge = AmrEdge.Far, SecondClaws = AmrClaws.NorthAndSouth, BlueCorner = AmrCorner.NorthWest,
        };
        overrides.Debuffs[MainTank] = AmrDebuff.Pyre;
        overrides.Twins[RegenHealer] = AmrTwinPlace.SecondEast;
        overrides.TwinBlades[MeleeDpsA] = AmrBlade.Left;
        overrides.SoldierBlades[PhysRangedDps] = AmrBlade.Right;
        var json = JsonSerializer.Serialize(overrides);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AmrMokoStateOverrides>(json)!), Is.EqualTo(json));
    }

    private static TestCaseData Case(string name, Action<AmrMokoStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
