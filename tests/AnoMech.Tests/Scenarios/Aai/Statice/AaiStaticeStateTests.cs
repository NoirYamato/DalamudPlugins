using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aai.Statice;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Tests;

public class AaiStaticeStateTests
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
        var run = ScenarioRun.Execute(typeof(AaiStaticeScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p => result = read(p.World.Party),
        });
        Assert.That(run.Passed, run.ToString);
        return result;
    }

    private static List<AaiStaticeState> Roll(int count, AaiStaticeStateOverrides? overrides = null, PartyRole player = MainTank, bool solo = false)
        => InARun(player, party =>
        {
            PerRole.ForceSeats = !solo;
            var rolled = Enumerable.Range(0, count).Select(seed => new AaiStaticeState(new Rng(seed), party, overrides ?? new AaiStaticeStateOverrides())).ToList();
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
                Assert.That((state.FirstDarts.Count, state.LastDarts.Count), Is.EqualTo((3, 2)));
                Assert.That(state.RingSteps, Is.InRange(3, 4));
                Assert.That(state.LastTimers.Values.Count(timer => timer == AaiTimer.Short), Is.EqualTo(2));
                Assert.That(state.LastBombs.Holds(AaiBombs.North));
                Assert.That(state.PresentsBombs.Holds(AaiBombs.Middle));
                foreach (var (chained, pairOn) in new[] { (state.FirstChained, state.FirstPairOn), (state.LastChained, state.LastPairOn) })
                {
                    Assert.That((chained.Count, chained.Count(AaiStaticeState.Supports.Contains)), Is.EqualTo((2, 1)), "one support and one DPS");
                    Assert.That(chained, Has.No.Member(pairOn));
                }
                Assert.That(state.Chases.Select(chase => chase.Player).Order(), Is.EqualTo(Seats.Order()));
                foreach (var with in Enum.GetValues<AaiChaser>())
                    Assert.That(state.Chases.Where(chase => chase.With == with).Select(AaiStaticeState.Unwrapped).Aggregate((sum, spot) => sum + spot).Length(), Is.LessThan(0.01f), "across from each other");
                for (var which = 0; which < AaiStaticeState.Traps; which++) Assert.That(state.StackGoesAt(which).Order(), Is.EqualTo(Seats.Order()));
            }
            Assert.That(rolled.Select(s => string.Join(" ", s.FirstBombs.Lit)).Distinct().Count(), Is.EqualTo(20));
            Assert.That(rolled.Select(s => string.Join(" ", s.TurningBombs.Lit)).Distinct().Count(), Is.EqualTo(20));
            Assert.That(rolled.Select(s => string.Join(" ", s.PresentsBombs.Lit)).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => string.Join(" ", s.LastBombs.Lit)).Distinct().Count(), Is.EqualTo(10));
            foreach (var ring in new Func<AaiStaticeState, AaiBombs>[] { s => s.FirstBombs, s => s.TurningBombs, s => s.PresentsBombs, s => s.LastBombs })
                foreach (var one in Enumerable.Range(0, 3))
                    Assert.That(rolled.Select(ring).Count(bombs => bombs.Lit[one] == bombs.Glows), Is.InRange(140, 260), "any of the three that go off may be the one that glows");
            foreach (var gun in Enumerable.Range(0, 3)) Assert.That(rolled.Select(s => s.Guns[gun]).Distinct().Count(), Is.EqualTo(12));
            Assert.That(rolled.Select(s => s.Arms).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => s.Forbidden).Distinct().Count(), Is.EqualTo(3));
        });
    }

    // How a player reads it: the first round is the first Trapshooting's and the last the last one's, a miss a stack, and the miss in between
    // names the safe slice by the round before it.
    [Test]
    public void AGunMisloadsOneTrapAndOneSlice()
    {
        foreach (var gun in Enum.GetValues<AaiTrap>().SelectMany(first => Enum.GetValues<AaiSlice>().Select(blank => new AaiGun(first, blank))))
        {
            var misses = Enumerable.Range(1, AaiGun.Rounds).Where(gun.Misloads).ToList();
            Assert.That(misses, Has.Count.EqualTo(2), $"{gun}");
            Assert.That((misses.Contains(1), misses.Contains(AaiGun.Rounds)), Is.EqualTo((gun.FirstTrap == AaiTrap.Stack, gun.LastTrap == AaiTrap.Stack)), $"{gun}");
            Assert.That(misses.Single(round => round is not 1 and not AaiGun.Rounds) - 1, Is.EqualTo((int)gun.Blank + 1), $"{gun}");
        }
    }

    [Test]
    public void EveryDealIsAsLikelyAnyones()
    {
        var rolled = Roll(6000);
        Even(rolled.Select(s => string.Join(" ", s.FirstDarts)), 4);
        Even(rolled.Select(s => string.Join(" ", s.LastDarts)), 6);
        Even(rolled.Select(s => string.Join(" ", s.FirstChained)), 4);
        Even(rolled.Select(s => string.Join(" ", s.LastChained)), 4);
        Even(rolled.Select(s => string.Join(" ", s.LastTimers.OrderBy(one => one.Key).Select(one => one.Value))), 6);
        Even(rolled.Select(s => $"{s.FirstPairOn}"), 4);
        Even(rolled.Select(s => $"{s.LastPairOn}"), 4);
        Even(rolled.Select(s => $"{s.StackGoesAt(0)[0]}"), 4);
        foreach (var seat in Seats) Even(rolled.Select(s => $"{s.FirstMarches[seat]}"), 4);
        Even(rolled.Select(s => $"{s.LastMarches[AaiTimer.Short]} {s.LastMarches[AaiTimer.Long]}"), 16);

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
        var overrides = new AaiStaticeStateOverrides
        {
            FirstGunFirst = AaiTrap.Spread, FirstGunBlank = AaiSlice.Six, SecondGunFirst = AaiTrap.Stack, FirstPop = AaiPop.East, Presents = AaiPattern.Apart,
            Forbidden = AaiColour.Red, ArmsTurn = AaiTurn.Counterclockwise, LastGunBlank = AaiSlice.One, ShortMarch = AaiMarch.Left, LongMarch = AaiMarch.Right,
        };
        overrides.FirstDarts[RegenHealer] = AaiDart.No;
        overrides.FirstMarch[MeleeDpsA] = AaiMarch.Back;
        overrides.Chasers[MainTank] = AaiChaser.Claw;
        overrides.LastDarts[MainTank] = AaiDart.Yes;
        overrides.LastFireworks[PhysRangedDps] = AaiFirework.Chain;
        overrides.LastTimers[RegenHealer] = AaiTimer.Long;

        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
        {
            Assert.That(picked.Guns[0], Is.EqualTo(new AaiGun(AaiTrap.Spread, AaiSlice.Six)));
            Assert.That((picked.Guns[1].FirstTrap, picked.Guns[2].Blank), Is.EqualTo((AaiTrap.Stack, AaiSlice.One)));
            Assert.That((picked.WestPopsFirst, picked.PresentsBombs.OuterTwoAreNeighbours), Is.EqualTo((false, false)));
            Assert.That((picked.Forbidden, picked.Arms.Turn), Is.EqualTo((AaiColour.Red, AaiTurn.Counterclockwise)));
            Assert.That((picked.LastMarches[AaiTimer.Short], picked.LastMarches[AaiTimer.Long]), Is.EqualTo((AaiMarch.Left, AaiMarch.Right)));
            Assert.That(picked.FirstDarts, Has.No.Member(RegenHealer));
            Assert.That(picked.LastDarts, Has.Member(MainTank));
            Assert.That(picked.FirstMarches[MeleeDpsA], Is.EqualTo(AaiMarch.Back));
            Assert.That(picked.FirstChained[0], Is.EqualTo(RegenHealer));
            Assert.That(picked.LastChained[1], Is.EqualTo(PhysRangedDps));
            Assert.That(picked.LastTimers[RegenHealer], Is.EqualTo(AaiTimer.Long));

            Assert.That((picked.Guns[1].Blank, picked.Guns[2].FirstTrap), Is.EqualTo((free.Guns[1].Blank, free.Guns[2].FirstTrap)));
            foreach (var bombs in new Func<AaiStaticeState, AaiBombs>[] { s => s.FirstBombs, s => s.TurningBombs, s => s.LastBombs })
            {
                    Assert.That(bombs(picked).Lit, Is.EqualTo(bombs(free).Lit));
                Assert.That(bombs(picked).Glows, Is.EqualTo(bombs(free).Glows));
            }
            Assert.That((picked.RingSteps, picked.Arms.FirstLine), Is.EqualTo((free.RingSteps, free.Arms.FirstLine)));
            Assert.That(picked.FirstChained[1], Is.EqualTo(free.FirstChained[1]));
            Assert.That(picked.LastChained[0], Is.EqualTo(free.LastChained[0]));
            foreach (var seat in Seats.Where(seat => seat != MeleeDpsA)) Assert.That(picked.FirstMarches[seat], Is.EqualTo(free.FirstMarches[seat]));
        }
    }

    [Test]
    public void ASoloPlayersPicksReachItsOwnSeat([ValueSource(nameof(Seats))] PartyRole seat, [Values] bool first)
    {
        var overrides = new AaiStaticeStateOverrides();
        overrides.FirstDarts.Mine = overrides.LastDarts.Mine = first ? AaiDart.Yes : AaiDart.No;
        overrides.FirstMarch.Mine = first ? AaiMarch.Forward : AaiMarch.Right;
        overrides.Chasers.Mine = first ? AaiChaser.Missile : AaiChaser.Claw;
        overrides.LastFireworks.Mine = first ? AaiFirework.Chain : AaiFirework.Pair;
        overrides.LastTimers.Mine = first ? AaiTimer.Short : AaiTimer.Long;
        foreach (var state in Roll(10, overrides, seat, solo: true))
        {
            Assert.That((state.FirstDarts.Contains(seat), state.LastDarts.Contains(seat)), Is.EqualTo((first, first)));
            Assert.That(state.FirstMarches[seat], Is.EqualTo(first ? AaiMarch.Forward : AaiMarch.Right));
            Assert.That((state.FirstChained.Contains(seat), state.LastChained.Contains(seat)), Is.EqualTo((first, first)));
            Assert.That(state.LastTimers[seat], Is.EqualTo(first ? AaiTimer.Short : AaiTimer.Long));
        }
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("four darts at the first dartboard", o => Pick(o.FirstDarts, AaiDart.Yes, Seats)),
        Case("two without one at the first dartboard", o => Pick(o.FirstDarts, AaiDart.No, MainTank, RegenHealer)),
        Case("three darts at the second", o => Pick(o.LastDarts, AaiDart.Yes, MainTank, RegenHealer, MeleeDpsA)),
        Case("three without one at the second", o => Pick(o.LastDarts, AaiDart.No, MainTank, RegenHealer, MeleeDpsA)),
        Case("a missile after both supports", o => Pick(o.Chasers, AaiChaser.Missile, MainTank, RegenHealer)),
        Case("a claw after both DPS", o => Pick(o.Chasers, AaiChaser.Claw, MeleeDpsA, PhysRangedDps)),
        Case("a chain on both DPS", o => Pick(o.LastFireworks, AaiFirework.Chain, MeleeDpsA, PhysRangedDps)),
        Case("a stack on both supports", o => Pick(o.LastFireworks, AaiFirework.Pair, MainTank, RegenHealer)),
        Case("three of the short march", o => Pick(o.LastTimers, AaiTimer.Short, MainTank, RegenHealer, MeleeDpsA)),
        Case("three of the long march", o => Pick(o.LastTimers, AaiTimer.Long, MainTank, RegenHealer, MeleeDpsA)),
    ];

    private static void Pick<T>(PerRoleSetting<T> setting, T value, params PartyRole[] roles) where T : struct, Enum
    {
        foreach (var role in roles) setting[role] = value;
    }

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReported(Action<AaiStaticeStateOverrides> pick)
    {
        var overrides = new AaiStaticeStateOverrides();
        pick(overrides);
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        Assert.That(() => Roll(20, overrides), Throws.Nothing);
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new AaiStaticeStateOverrides
        {
            StartFrom = AaiStaticePart.LastPresents, FirstGunFirst = AaiTrap.Stack, SecondGunBlank = AaiSlice.Four, FirstPop = AaiPop.East, Presents = AaiPattern.Apart,
            Forbidden = AaiColour.Blue, ArmsTurn = AaiTurn.Counterclockwise, LongMarch = AaiMarch.Left,
        };
        overrides.FirstDarts[RegenHealer] = AaiDart.No;
        overrides.Chasers[MainTank] = AaiChaser.Claw;
        overrides.LastTimers.Mine = AaiTimer.Long;
        var json = JsonSerializer.Serialize(overrides);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AaiStaticeStateOverrides>(json)!), Is.EqualTo(json));
    }

    private static TestCaseData Case(string name, Action<AaiStaticeStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
