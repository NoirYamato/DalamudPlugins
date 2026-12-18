using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P1LimitCut;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Tests.TeaP1LivingLiquidLpduAiTests;

namespace AnoMech.Tests;

// Limit Cut is the phase's last part: a run from the pull plays it after the Living Liquid's fall, on its own clock from
// 121.7 (2.8 s before the fall), to J Kick at its 34.05; a start at Limit Cut plays it alone, with no boss up and the
// party on the 1 y ring in the middle. Its rolls come from a fork of their own, the same wherever the run starts. Its
// rules and the bots' spots are held by Limit Cut's own tests, on the piece both scenarios play.
public class TeaP1LivingLiquidLimitCutTests
{
    private const float LimitCutStarts = 121.7f;
    private const float TheLiquidFalls = 124.5f;
    private const float FirstBlasterOnItsClock = 8.0f;
    private const float JKickOnItsClock = 34.05f;

    // Multiplayer fixtures leave their hosting session installed, which would make every seat real here too.
    private AnoMech.Multiplayer.MultiplayerManager? leftInstalled;

    [SetUp]
    public void Solo()
    {
        leftInstalled = Plugin.Multiplayer;
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
    }

    [TearDown]
    public void PutBackWhatWasInstalled() => DalamudServices.Install(nameof(Plugin.Multiplayer), leftInstalled!);

    [Test]
    public void ARunFromThePullPlaysOnThroughLimitCutToJKickWithNobodyDead()
    {
        for (var i = 0; i < 4; i++)
        {
            var seed = Random.Shared.Next();
            var player = PerRole.All[(i * 3) % 8];
            FakeGame? fake = null;
            var run = Run(seed, player, new TeaP1LivingLiquidStateOverrides(), p => fake ??= p.Fake);
            var context = $"player {player}, seed {seed}";

            Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
            var rows = fake!.Timeline.Rows;
            Assert.Multiple(() =>
            {
                Assert.That(Times(rows, "spawn", P1BNpcBaseId.CruiseChaser), Has.Count.EqualTo(1), context);
                Assert.That(Times(rows, "spawn", P1BNpcBaseId.CruiseChaser)[0], Is.EqualTo(TheLiquidFalls).Within(0.05f), $"Cruise Chaser comes with the fall ({context})");
                Assert.That(Times(rows, "ability", P1ActionId.HawkBlaster)[0], Is.EqualTo(LimitCutStarts + FirstBlasterOnItsClock).Within(0.05f), context);
                Assert.That(Times(rows, "ability", P1ActionId.AlphaSword), Has.Count.EqualTo(4), context);
                Assert.That(Times(rows, "ability", P1ActionId.SuperBlasstyCharge), Has.Count.EqualTo(4), context);
                Assert.That(Times(rows, "ability", P1ActionId.JKick), Is.EqualTo(new[] { LimitCutStarts + JKickOnItsClock }).Within(0.05f), context);
                Assert.That(run.Elapsed, Is.InRange(LimitCutStarts + 35.5f, LimitCutStarts + 37f), $"the run ends by itself after J Kick ({context})");
            });
        }
    }

    [Test]
    public void AStartAtLimitCutPlaysItWithNoBossUpAndThePartyInTheMiddle()
    {
        for (var i = 0; i < 4; i++)
        {
            var seed = Random.Shared.Next();
            var player = PerRole.All[(i * 3 + 1) % 8];
            FakeGame? fake = null;
            var furthestOut = 0f;
            var run = Run(seed, player, new TeaP1LivingLiquidStateOverrides { StartFrom = TeaP1LivingLiquidPart.LimitCut }, p =>
            {
                fake ??= p.Fake;
                if (p.Crossed(0.1f))
                    furthestOut = PerRole.All.Max(seat => Flat(p.Member(seat)!.Position).Length());
            });
            var context = $"player {player}, seed {seed}";

            Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
            var rows = fake!.Timeline.Rows;
            Assert.Multiple(() =>
            {
                Assert.That(Times(rows, "spawn", P1BNpcBaseId.LivingLiquid).Concat(Times(rows, "spawn", P1BNpcBaseId.LiquidHand)), Is.Empty, $"no boss of the Liquid's ({context})");
                Assert.That(furthestOut, Is.LessThan(1.05f), $"everyone on the ring in the middle ({context})");
                Assert.That(Times(rows, "ability", P1ActionId.HawkBlaster)[0], Is.EqualTo(FirstBlasterOnItsClock).Within(0.05f), context);
                Assert.That(Times(rows, "ability", P1ActionId.JKick), Is.EqualTo(new[] { JKickOnItsClock }).Within(0.05f), context);
                Assert.That(run.Elapsed, Is.InRange(35.5f, 37f), $"the run ends by itself after J Kick ({context})");
            });
        }
    }

    [Test]
    public void ASeedRollsLimitCutTheSameFromThePullAndFromLimitCut()
    {
        for (var seed = 1; seed <= 40; seed++)
        {
            var whole = Roll(seed, new TeaP1LivingLiquidStateOverrides());
            var later = Roll(seed, new TeaP1LivingLiquidStateOverrides { StartFrom = TeaP1LivingLiquidPart.LimitCut });

            Assert.That((later.LimitCut.FirstBlasters, later.LimitCut.Numbers), Is.EqualTo((whole.LimitCut.FirstBlasters, whole.LimitCut.Numbers)), $"seed {seed}");
        }
    }

    // Its rolls come from their own fork: every roll before them reads as it did before Limit Cut joined the phase.
    [Test]
    public void LimitCutsRollsLeaveTheLiquidsAsTheSeedHadThem()
    {
        var pinned = new TeaP1LivingLiquidStateOverrides { FirstBlasters = TeaP1FirstBlasters.NortheastSouthwest };
        pinned.LimitCutNumber.Mine = 6;
        for (var seed = 1; seed <= 40; seed++)
        {
            var free = Roll(seed, new TeaP1LivingLiquidStateOverrides());
            var forced = Roll(seed, pinned);

            Assert.That(Describe(forced), Is.EqualTo(Describe(free)), $"seed {seed}");
        }
    }

    [Test]
    public void TheLimitCutRowsReachItsRolls([Values] TeaP1FirstBlasters axis, [Values(1, 4, 8)] int number)
    {
        var overrides = new TeaP1LivingLiquidStateOverrides { FirstBlasters = axis };
        overrides.LimitCutNumber.Mine = number;

        for (var seed = 1; seed <= 10; seed++)
        {
            var state = Roll(seed, overrides);
            Assert.That((state.LimitCut.FirstBlasters, state.LimitCut.Numbers[number - 1]), Is.EqualTo((axis, PartyRole.MainTank)), $"seed {seed}");
            Assert.That(state.LimitCut.Numbers, Is.EquivalentTo(PerRole.All), $"seed {seed}");
        }
    }

    [Test]
    public void TwoSeatsOnOneLimitCutNumberConflictWhenHosting()
    {
        var overrides = new TeaP1LivingLiquidStateOverrides();
        overrides.LimitCutNumber[OffTank] = 3;
        overrides.LimitCutNumber[MeleeDpsB] = 3;

        Assert.That(overrides.Validate().Problems, Is.Empty, "solo");
        PerRole.ForceSeats = true;
        try
        {
            Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1).And.Some.Contains("Limit Cut number 3"));
        }
        finally
        {
            PerRole.ForceSeats = false;
        }
    }

    // The Limit Cut rows travel and are kept as every row is; its pin does not.
    [Test]
    public void TheLimitCutRowsTravelAndItsPinDoesNot()
    {
        var host = new TeaP1LivingLiquidStateOverrides
        {
            FirstBlasters = TeaP1FirstBlasters.NorthSouth,
            LimitCutNumbersPin = PerRole.All,
            CruiseChaserLandsBehind = 3f,
        };
        host.LimitCutNumber.Mine = 7;
        var json = ScenarioSettingsSync.Serialize(host)!;
        var peer = new TeaP1LivingLiquidStateOverrides();

        Assert.That(ScenarioSettingsSync.Apply(peer, json), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(peer.FirstBlasters, Is.EqualTo(TeaP1FirstBlasters.NorthSouth));
            Assert.That(peer.LimitCutNumber.Mine, Is.EqualTo(7));
            Assert.That(peer.LimitCutNumbersPin, Is.Null);
            Assert.That(peer.CruiseChaserLandsBehind, Is.Null);
        });
    }

    private static ScenarioRun Run(int seed, PartyRole player, TeaP1LivingLiquidStateOverrides settings, Action<ScenarioProbe> probe)
        => ScenarioRun.Execute(typeof(TeaP1LivingLiquidScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o =>
            {
                var overrides = (TeaP1LivingLiquidStateOverrides)o;
                overrides.StartFrom = settings.StartFrom;
            },
            Probe = probe,
        });

    private static TeaP1LivingLiquidState Roll(int seed, TeaP1LivingLiquidStateOverrides overrides)
        => new(new Rng(seed), new AnoMech.Core.SimObjects.SimParty(), overrides);

    private static string[] Describe(TeaP1LivingLiquidState state) =>
    [
        $"{state.Tornadoes1.Open} {state.Tornadoes2.Open}",
        string.Join(",", state.Drainage.Select(roll => $"{roll.From}>{roll.FirstTarget}")),
        string.Join(",", state.Throttled.List.Order()),
        string.Join(",", state.Emboli.Select(roll => $"{roll.From}>{roll.AimsAt}")),
        string.Join(",", state.FirstEmboli.Select(roll => $"{roll.From}>{roll.AimsAt}")),
    ];

    private static IReadOnlyList<float> Times(IEnumerable<Dictionary<string, string>> rows, string kind, uint id)
        => rows.Where(row => row["kind"] == kind && row["id"] == id.ToString(CultureInfo.InvariantCulture))
               .Select(row => float.Parse(row["t"], CultureInfo.InvariantCulture))
               .ToList();

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
