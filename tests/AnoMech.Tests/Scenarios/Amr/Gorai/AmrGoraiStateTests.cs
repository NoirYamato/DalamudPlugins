using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amr.Gorai;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AmrGoraiStateTests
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
        var run = ScenarioRun.Execute(typeof(AmrGoraiScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p => result = read(p.World.Party),
        });
        Assert.That(run.Passed, run.ToString);
        return result;
    }

    private static List<AmrGoraiState> Roll(int count, AmrGoraiStateOverrides? overrides = null, PartyRole player = MainTank, bool solo = false)
        => InARun(player, party =>
        {
            PerRole.ForceSeats = !solo;
            var rolled = Enumerable.Range(0, count).Select(seed => new AmrGoraiState(new Rng(seed), party, overrides ?? new AmrGoraiStateOverrides())).ToList();
            PerRole.ForceSeats = true;
            return rolled;
        });

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(600);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.LastSeal.Rocks, Is.Not.EqualTo(state.FirstSeal.Rocks));
                Assert.That(state.LastSeal.Ballad, Is.Not.EqualTo(state.FirstSeal.Ballad));
                foreach (var stacks in new[] { state.FirstSeal.Stacks, state.LaterStacks, state.LastSeal.Stacks, state.FirstTethers })
                    Assert.That((stacks.Count, stacks.Distinct().Count()), Is.EqualTo((2, 2)));
                foreach (var seal in new[] { state.FirstSeal, state.LastSeal })
                    Assert.That((seal.RockSpots.Count, seal.Lines.Count), Is.EqualTo((6, seal.Ballad == AmrBallad.Red ? 4 : 8)));
                Assert.That(state.FirstHands.Values.Distinct().Count(), Is.EqualTo(4));
                Assert.That(state.Numbers.Values.Distinct().Count(), Is.EqualTo(4));
            }
            Assert.That(rolled.Select(s => s.FirstSeal.Rocks).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => s.Bolts).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => s.Flicker).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => s.ToTheOrangeHalf).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => s.LoneBall).Distinct().Count(), Is.EqualTo(4));
        });
    }

    [Test]
    public void EitherBalladsPickDecidesTheOthersColour([Values] AmrBallad ballad)
    {
        Assert.That(Roll(20, new() { FirstBallad = ballad }).Select(s => (s.FirstSeal.Ballad, s.LastSeal.Ballad == ballad)), Has.All.EqualTo((ballad, false)));
        Assert.That(Roll(20, new() { LastBallad = ballad }).Select(s => (s.FirstSeal.Ballad == ballad, s.LastSeal.Ballad)), Has.All.EqualTo((false, ballad)));
    }

    // Two of them are laid twice over, which nobody lives through.
    [Test]
    public void TheBlueLinesComeFromTheNorthAndTheWest()
    {
        var lines = new AmrSeal(AmrRocks.First, AmrBallad.Blue, []).Lines;
        Assert.That(lines.Where(line => line.Rotation == AmrGoraiConstants.Geometry.South).Select(line => (line.Position.X, line.Position.Z)),
            Is.EqualTo(new[] { (-12.5f, -23f), (-2.5f, -23f), (2.5f, -23f), (12.5f, -23f), (12.5f, -23f) }));
        Assert.That(lines.Where(line => line.Rotation == AmrGoraiConstants.Geometry.East).Select(line => (line.Position.X, line.Position.Z)),
            Is.EqualTo(new[] { (-23f, -12.5f), (-23f, -12.5f), (-23f, 2.5f) }));
    }

    // The healer's own is the one with no other near it, so that shrinking it leaves room beside it.
    [Test]
    public void OnlyTheLoneBallHasNoneNearIt()
    {
        foreach (var state in Roll(60))
        {
            var balls = state.BallsOfLevin;
            var alone = balls.Where(ball => balls.All(other => other == ball || Vector2.Distance(other, ball) > 25f)).ToList();
            Assert.That(alone, Is.EqualTo(new[] { AmrGoraiState.Way(state.LoneBall) * 15f }));
        }
    }

    // Every wave has a tower of each colour, and over the four each colour has each of its places once.
    [Test]
    public void TheFirstTowersComeAsTheFightPutsThem()
    {
        var rolled = Roll(600);
        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
                foreach (var colour in Enum.GetValues<AmrColour>())
                {
                    var its = state.FirstTowers.Where(tower => tower.Takes.Colour == colour).ToList();
                    Assert.That(its.Select(tower => tower.Takes.Wave), Is.EqualTo(new[] { 0, 1, 2, 3 }));
                    Assert.That(its.Select(tower => tower.Spot).Distinct().Count(), Is.EqualTo(4));
                    Assert.That(its.Select(tower => tower.Spot.Length()), Has.All.EqualTo(11f).Within(0.01f));
                    Assert.That(its.Select(tower => tower.Spot.X * tower.Spot.Y == 0f), Has.All.EqualTo(colour == AmrColour.Blue), "orange in the corners, blue on the sides");
                }
            Assert.That(rolled.Select(s => Vector2.Dot(s.FirstTowers[0].Spot, s.FirstTowers[1].Spot)), Has.All.Negative, "the first two are not side by side");
        });
    }

    // Everyone's first two hands are of one colour, and what it drops is never of its third's.
    [Test]
    public void TheLastHandsAreOneOfTwoMixes()
    {
        var rolled = Roll(600);
        Assert.That(rolled.Select(s => string.Join(" ", s.LastHands.Values.Order())).Distinct(), Is.EquivalentTo(new[]
        {
            "OrangeOrangeBlue OrangeOrangeBlue BlueBlueOrange BlueBlueOrange", "OrangeOrangeBlue OrangeOrangeOrange BlueBlueBlue BlueBlueOrange",
        }));
        foreach (var hand in Enum.GetValues<AmrLastHand>())
        {
            var hands = AmrGoraiState.Hands(hand);
            Assert.That(hands[0], Is.EqualTo(hands[1]));
            Assert.That(AmrGoraiState.Prayer(hand), Is.Not.EqualTo(hands[2]));
        }
    }

    // Wherever a third tower falls, the second lines leave what the first burnt: every cell is crossed by one set at the least.
    [Test]
    public void TheSecondLinesBurnWhatTheFirstLeave()
    {
        foreach (var flicker in new[] { true, false }.SelectMany(with => new[] { true, false }.Select(first => new AmrFlicker(with, first))))
        {
            Assert.That(flicker.FirstLines.Concat(flicker.SecondLines).Select(Middle).Order(), Is.EqualTo(
                new[] { "x", "z" }.SelectMany(axis => Enumerable.Range(0, 8).Select(row => $"{axis} {-17.5f + 5f * row}")).Order()));
        }

        static string Middle(Placement line) => MathF.Abs(MathF.Cos(line.Rotation)) > 0.5f ? $"x {line.Position.X}" : $"z {line.Position.Z}";
    }

    [Test]
    public void EveryDealIsAsLikelyAnyones()
    {
        var rolled = Roll(6000);
        Even(rolled.Select(s => string.Join(" ", s.FirstHands.OrderBy(one => one.Key).Select(one => one.Value))), 24);
        Even(rolled.Select(s => string.Join(" ", s.Numbers.OrderBy(one => one.Key).Select(one => one.Value))), 24);
        foreach (var stacks in new Func<AmrGoraiState, IReadOnlyList<PartyRole>>[] { s => s.FirstSeal.Stacks, s => s.LaterStacks, s => s.LastSeal.Stacks, s => s.FirstTethers })
            Even(rolled.Select(s => string.Join(" ", stacks(s).Order())), 6);
        foreach (var seat in Seats) Even(rolled.Select(s => $"{s.LastHands[seat] is AmrLastHand.OrangeOrangeBlue or AmrLastHand.OrangeOrangeOrange}"), 2);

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
        var overrides = new AmrGoraiStateOverrides
        {
            FirstBallad = AmrBallad.Blue, LoneBall = AmrCorner.SouthEast, Lanes = AmrLanes.NorthAndSouth, FirstToGoOff = AmrFirstSparks.Stacks,
            OrangeHalf = AmrSide.West, LastHandsMix = AmrHandsMix.Half, LastBallad = AmrBallad.Red, LastRocks = AmrRocks.Second, LanesMirrored = true,
        };
        overrides.FirstSparks[RegenHealer] = AmrSpark.Stack;
        overrides.FirstHands[MeleeDpsA] = AmrFirstHand.BlueTwoOrangeFour;
        overrides.LaterSparks[MainTank] = AmrSpark.None;
        overrides.Numbers[PhysRangedDps] = AmrNumber.First;

        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
        {
            Assert.That((picked.FirstSeal.Ballad, picked.LastSeal.Ballad, picked.LastSeal.Rocks), Is.EqualTo((AmrBallad.Blue, AmrBallad.Red, AmrRocks.Second)));
            Assert.That((picked.LoneBall, picked.Bolts, picked.SpreadsGoOffFirst), Is.EqualTo((AmrCorner.SouthEast, new AmrBolts(AmrLanes.NorthAndSouth, true), false)));
            Assert.That((picked.ToTheOrangeHalf, picked.LastHands.Values.Distinct().Count()), Is.EqualTo((new Vector2(-1f, 0f), 4)));
            Assert.That(picked.FirstSeal.Stacks, Has.Member(RegenHealer));
            Assert.That(picked.LaterStacks, Has.No.Member(MainTank));
            Assert.That((picked.FirstHands[MeleeDpsA], picked.Numbers[PhysRangedDps]), Is.EqualTo((AmrFirstHand.BlueTwoOrangeFour, AmrNumber.First)));

            Assert.That(picked.FirstSeal.Rocks, Is.EqualTo(free.FirstSeal.Rocks));
            Assert.That(picked.FirstTowers, Is.EqualTo(free.FirstTowers));
            Assert.That(picked.FirstTethers, Is.EqualTo(free.FirstTethers));
            Assert.That(picked.Flicker, Is.EqualTo(free.Flicker));
            Assert.That(picked.LastSeal.Stacks, Is.EqualTo(free.LastSeal.Stacks));
        }
    }

    [Test]
    public void ASoloPlayersPicksReachItsOwnSeat([ValueSource(nameof(Seats))] PartyRole seat)
    {
        for (var pick = 0; pick < 4; pick++)
        {
            var (spark, hands, number, last) = ((AmrSpark)(pick % 2), (AmrFirstHand)pick, (AmrNumber)pick, (AmrLastHand)pick);
            var overrides = new AmrGoraiStateOverrides();
            overrides.FirstSparks.Mine = overrides.LaterSparks.Mine = overrides.LastSparks.Mine = spark;
            (overrides.FirstHands.Mine, overrides.Numbers.Mine, overrides.LastHands.Mine) = (hands, number, last);
            foreach (var state in Roll(6, overrides, seat, solo: true))
            {
                Assert.That((state.FirstHands[seat], state.Numbers[seat], state.LastHands[seat]), Is.EqualTo((hands, number, last)));
                foreach (var stacks in new[] { state.FirstSeal.Stacks, state.LaterStacks, state.LastSeal.Stacks })
                    Assert.That(stacks.Contains(seat), Is.EqualTo(spark == AmrSpark.Stack));
            }
        }
    }

    // Two of one hand come under the full mix alone, whichever the seed rolls.
    [Test]
    public void ThePicksChooseTheMixThatDealsThem()
    {
        var overrides = new AmrGoraiStateOverrides();
        overrides.LastHands[MainTank] = overrides.LastHands[MeleeDpsA] = AmrLastHand.BlueBlueOrange;
        Assert.That(overrides.Validate().Problems, Is.Empty);
        foreach (var state in Roll(40, overrides))
            Assert.That((state.LastHands[MainTank], state.LastHands[MeleeDpsA]), Is.EqualTo((AmrLastHand.BlueBlueOrange, AmrLastHand.BlueBlueOrange)));
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("three stacks at the first seal", o => o.FirstSparks[MainTank] = o.FirstSparks[RegenHealer] = o.FirstSparks[MeleeDpsA] = AmrSpark.Stack),
        Case("three without one at the last", o => o.LastSparks[MainTank] = o.LastSparks[RegenHealer] = o.LastSparks[MeleeDpsA] = AmrSpark.None),
        Case("both ballads of one colour", o => o.FirstBallad = o.LastBallad = AmrBallad.Blue),
        Case("two with the same first hands", o => o.FirstHands[MainTank] = o.FirstHands[RegenHealer] = AmrFirstHand.OrangeOneBlueThree),
        Case("two with one number", o => o.Numbers[MainTank] = o.Numbers[RegenHealer] = AmrNumber.Third),
        Case("two all of one colour", o => o.LastHands[MainTank] = o.LastHands[RegenHealer] = AmrLastHand.BlueBlueBlue),
        Case("hands of both mixes", o =>
        {
            o.LastHands[MainTank] = o.LastHands[RegenHealer] = AmrLastHand.BlueBlueOrange;
            o.LastHands[MeleeDpsA] = AmrLastHand.OrangeOrangeOrange;
        }),
        Case("a hand the picked mix never deals", o => (o.LastHandsMix, o.LastHands[MainTank]) = (AmrHandsMix.Full, AmrLastHand.BlueBlueBlue)),
    ];

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReported(Action<AmrGoraiStateOverrides> pick)
    {
        var overrides = new AmrGoraiStateOverrides();
        pick(overrides);
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        Assert.That(() => Roll(20, overrides), Throws.Nothing);
    }

    [Test]
    public void ASoloPlayersHandThatThePickedMixNeverDealsIsReported()
    {
        PerRole.ForceSeats = false;
        var overrides = new AmrGoraiStateOverrides { LastHandsMix = AmrHandsMix.Full };
        overrides.LastHands.Mine = AmrLastHand.OrangeOrangeOrange;
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        overrides.LastHandsMix = null;
        Assert.That(overrides.Validate().Problems, Is.Empty);
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new AmrGoraiStateOverrides
        {
            StartFrom = AmrGoraiPart.LastReincarnation, FirstBallad = AmrBallad.Blue, LoneBall = AmrCorner.NorthEast, Lanes = AmrLanes.NorthAndSouth,
            FirstToGoOff = AmrFirstSparks.Stacks, OrangeHalf = AmrSide.South, LastHandsMix = AmrHandsMix.Half, LastBallad = AmrBallad.Blue,
        };
        overrides.FirstHands[RegenHealer] = AmrFirstHand.OrangeTwoBlueFour;
        overrides.LastHands[MainTank] = AmrLastHand.BlueBlueBlue;
        overrides.LaterSparks.Mine = AmrSpark.None;
        var json = JsonSerializer.Serialize(overrides);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AmrGoraiStateOverrides>(json)!), Is.EqualTo(json));
    }

    private static TestCaseData Case(string name, Action<AmrGoraiStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
