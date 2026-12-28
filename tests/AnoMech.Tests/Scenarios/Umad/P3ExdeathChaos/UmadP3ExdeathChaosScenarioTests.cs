using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P3ExdeathChaos;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadP3Constants;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Umad.UmadConstants.ActionId;
using Fight = AnoMech.Scenarios.Umad.P3ExdeathChaos.UmadP3ExdeathChaosScenario;
using StatusId = AnoMech.Scenarios.Umad.UmadConstants.StatusId;

namespace AnoMech.Tests;

// Limit Cut and Black Hole are pinned as their own tests pin them, so the wind crystal is in the north-east, and the fire
// one to its right. MT has Exdeath until the trade.
//
//   3.17 the first Decisive Battle   41.67 Stray Flames on RH (-14,-7) and R (12,10)   41.77 the circle, Exdeath in the middle
//  42.70 the fire crystal (9.9,9.9) on R and C   50.99 Thunder III on MT, 54.02 on OT, by Exdeath in the middle
//  64.55 Chaos's front and back, 66.55 his sides, from the wind crystal   68.67 Stray Spray on OT and M1 at the wind crystal
//  69.70 the water crystal (-9.9,-9.9) on RH (-9.8,-11.5) and SH (-2.5,-3.1)
// 277.85 Knock Down on the stacks in the middle   286.70 the freeze   288.04 Big Bang where they were
public class UmadP3ExdeathChaosScenarioTests
{
    private const uint Holmgang = 43;
    private const int Lpdu = 0;
    private const int Buddies = 1;

    internal static void Pin(UmadP3ExdeathChaosStateOverrides o)
    {
        UmadP3LimitCutScenarioTests.Pin(o.LimitCutPin);
        UmadP3BlackHoleScenarioTests.Pin(o.BlackHolePin);
        o.ExdeathTank = UmadP3Tank.MainTank;
        o.FireOnTheRight = true;
        o.FirstElement = UmadP3Element.Fire;
        o.FireHolders = (RegenHealer, PhysRangedDps);
        o.WaterHolders = (OffTank, MeleeDpsA);
        o.Implosion = UmadP3Implosion.FrontAndBack;
    }

    private static NegativeRun<UmadP3ExdeathChaosScenario> Exdeath(PartyRole player, Action<UmadP3ExdeathChaosStateOverrides>? set = null)
        => Negative<UmadP3ExdeathChaosScenario>(player)
            .Overrides<UmadP3ExdeathChaosStateOverrides>(o => { Pin(o); set?.Invoke(o); });

    private static NegativeRun<UmadP3ExdeathChaosScenario> From(UmadP3ExdeathChaosPart part, PartyRole player,
        Action<UmadP3ExdeathChaosStateOverrides>? set = null)
        => Exdeath(player, o => { o.StartFrom = part; set?.Invoke(o); });

    // A time on the phase's clock, on the clock of a run that starts at `part`.
    private static float At(UmadP3ExdeathChaosPart part, float time) => time - UmadP3ExdeathChaosParts.FightClock(part);

    private static UmadP3ExdeathChaosState State(ScenarioProbe p) => ((UmadP3ExdeathChaosScenario)p.Game.ActiveScenario!).State!;

    // Kefka is spawned once the phase before's stand-ins have landed, after his first line is due.
    [Test]
    public void HisFirstLineIsSaidHoweverLateTheSpawnsLand([Values(0, 2, 6, 15)] int spawnFrames)
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(typeof(Fight), Lpdu, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            StopAt = 5f,
            SpawnFrames = (spawnFrames, spawnFrames),
            Probe = p => timeline ??= p.Fake.Timeline,
        });
        Assert.That(run.Passed, run.ToString);

        var said = timeline!.Rows.Where(row => row["kind"] == "director" && row["id"] == "0x80000027").ToList();
        Assert.That(said.Select(row => row["detail"].Split(['=', ','])[1]),
            Is.EqualTo(new[] { P3Line.NothingICantDo, P3Line.OtherToys }.Select(line => SimTimeline.Params(line))));
    }

    // ---- Decisive Battle

    [Test]
    public void TheFourNearestChaosFightHimAndTheRestExdeath()
    {
        var played = UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(Random.Shared.Next(), Pin, stopAt: 5f);

        var epic = played.Gains(StatusId.EpicHero).Select(row => row["actor_name"]).ToList();
        var fated = played.Gains(StatusId.FatedHero).Select(row => row["actor_name"]).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(epic, Has.Count.EqualTo(4));
            Assert.That(fated, Has.Count.EqualTo(4));
            Assert.That(epic.Concat(fated), Is.Unique);
        });
    }

    // ---- the elements and their crystals

    private const uint FireCrystal = 2015290;
    private const uint WaterCrystal = 2015291;
    private const uint WindCrystal = 2015292;

    [Test]
    public void EachCrystalHasItsCornersPlacement([Values(1, 3, 5, 7)] int bossSpot, [Values] bool fireOnTheRight)
    {
        var played = UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(Random.Shared.Next(), o =>
        {
            Pin(o);
            o.LimitCutPin.BossSpot = bossSpot;
            o.FireOnTheRight = fireOnTheRight;
        }, stopAt: 24f);

        Assert.Multiple(() =>
        {
            foreach (var (crystal, arg2) in new[] { (FireCrystal, 0x410003u), (WaterCrystal, 0x420003u), (WindCrystal, 0x430003u) })
            {
                var props = played.Props(crystal);
                Assert.That(props, Has.Count.EqualTo(1), $"{crystal}");
                if (props.Count != 1) continue;
                Assert.That(UmadPlayed.Time(props[0]), Is.EqualTo(22.83f).Within(0.05f), $"{crystal}");
                Assert.That(props[0]["detail"], Does.Contain($"layout=0x{LayoutAt(props[0]):X} event=0x800375D2 ").And.Contain("targetable=5 ")
                    .And.Contain("timeline_state=0 ").And.EndsWith($"arg2=0x{arg2:X}"), $"{crystal}");
            }
        });
    }

    [Test]
    public void TheElementsAndTheWindsAreGivenAtOnce()
    {
        var played = UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(Random.Shared.Next(), Pin, stopAt: 24f);

        var given = new[] { P3StatusId.Entropy, P3StatusId.DynamicFluid, StatusId.Headwind, StatusId.Tailwind }.SelectMany(played.Gains).ToList();

        Assert.That(given, Has.Count.EqualTo(12));
        Assert.That(given.Select(UmadPlayed.Time), Is.All.EqualTo(Fight.ElementsAt).Within(0.05f));
    }

    [Test]
    public void ARunFromLimitCutLaysTheWindCrystalAWholeRunDoes()
    {
        var seed = Random.Shared.Next();
        var whole = UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(seed, stopAt: 24f).Props(WindCrystal);
        var later = UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(seed,
            o => o.StartFrom = UmadP3ExdeathChaosPart.LimitCut, stopAt: 1f).Props(WindCrystal);

        Assert.That(later.Select(Look), Is.EqualTo(whole.Select(Look)).And.Not.Empty);

        static (string, string, string) Look(Dictionary<string, string> prop) => (prop["x"], prop["z"], prop["detail"]);
    }

    // The game's own placement for the corner a crystal was laid on.
    private static uint LayoutAt(Dictionary<string, string> prop)
        => (float.Parse(prop["x"], CultureInfo.InvariantCulture) > 100f, float.Parse(prop["z"], CultureInfo.InvariantCulture) > 100f) switch
        {
            (true, false) => 0xBC1865,
            (true, true) => 0xBC1866,
            (false, true) => 0xBC1867,
            _ => 0xBC1868,
        };

    [Test]
    public void TwoPlayersApartAtTheFireCrystalKillEachOther()
        => Exdeath(CasterDps)
            .TeleportAt(42.2f, to: new(9.9f, 4.4f))
            .ShouldKill(P3ActionId.Inferno, PhysRangedDps, CasterDps);

    [Test]
    public void TheTwoFireHoldersTogetherKillEachOther()
        => Exdeath(PhysRangedDps)
            .TeleportAt(41.3f, to: new(-14f, -5.5f))
            .ShouldKill(P3ActionId.StrayFlames, PhysRangedDps, RegenHealer);

    [Test]
    public void TwoPlayersTogetherAtTheWaterCrystalKillEachOther()
        => Exdeath(ShieldHealer)
            .TeleportAt(69f, to: new(-9.8f, -10.5f))
            .ShouldKill(P3ActionId.Tsunami, RegenHealer, ShieldHealer);

    [Test]
    public void APlayerInBothStraySpraysDies()
        => Exdeath(MeleeDpsB)
            .TeleportAt(68.2f, to: new(5f, -5f))
            .ShouldKill(P3ActionId.StraySpray, MeleeDpsB);

    // ---- Thunder III

    [Test]
    public void StandingInsideTheCircleDies()
        => Exdeath(CasterDps)
            .TeleportAt(41.2f, to: new(9f, 9f))
            .ShouldKill(P3ActionId.ThunderIIICircle, CasterDps);

    [Test]
    public void ADpsNearestExdeathTakesThunderIII()
        => Exdeath(CasterDps)
            .At(50.8f, p => p.World.Party.Get(CasterDps)!.SetPosition(State(p).Exdeath!.Placement()))
            .FreezeAt(50.8f)
            .ShouldKill(ActionId.ThunderIII_Resolve, CasterDps);

    [Test]
    public void ATankWhoStaysForTheSecondHitDies()
        => Exdeath(MainTank)
            .WithMitigationChecks()
            .FreezeAt(51.4f)
            .ShouldKill(ActionId.ThunderIII_Resolve, MainTank);

    [Test]
    public void AHumanTankWithNothingUpDiesToThunderIII()
        => Exdeath(MainTank)
            .WithMitigationChecks()
            .FreezeAt(50f)
            .ShouldKill(ActionId.ThunderIII_Resolve, MainTank);

    [Test]
    public void ATankUnderItsInvulnerabilityLivesThroughBothHits()
    {
        var run = ScenarioRun.Execute(typeof(UmadP3ExdeathChaosScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = At(UmadP3ExdeathChaosPart.LimitCut, 114f),
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = true,
            Overrides = o =>
            {
                Pin((UmadP3ExdeathChaosStateOverrides)o);
                ((UmadP3ExdeathChaosStateOverrides)o).StartFrom = UmadP3ExdeathChaosPart.LimitCut;
            },
            Probe = p => { if (p.Crossed(At(UmadP3ExdeathChaosPart.LimitCut, 108.4f))) TopP6HumanMitigation.PressNow(p.World, [Holmgang]); },
            Takeovers = [new Takeover(At(UmadP3ExdeathChaosPart.LimitCut, 109.2f), null)],
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void EveryThunderIIIHitsWhoeverThePlanSays([Values] UmadP3Tank exdeathTank, [Values] ThunderIIIAssignment plan)
    {
        UmadP3ExdeathChaosState? state = null;
        var played = UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(Random.Shared.Next(), o =>
        {
            o.ExdeathTank = exdeathTank;
            o.LimitCutThunder = o.FirstBlackHoleThunder = o.SecondBlackHoleThunder = plan;
        }, stopAt: 215f, probe: p => state ??= State(p));
        var tanks = played.Abilities(ActionId.ThunderIII_Resolve).Select(row => row["target_name"]).ToList();
        var first = tanks[0];
        var expected = state!.Thunders.SelectMany(pair => new[] { pair.First, pair.Second }).ToList();

        Assert.That(expected.Take(2), Is.EqualTo(new[] { state.ExdeathTank, state.ChaosTank }));
        Assert.That(tanks.Select(tank => tank == first), Is.EqualTo(expected.Select(seat => seat == state.ExdeathTank)));
    }

    // ---- the tanks

    [Test]
    public void TheBossesSwingAtTheOtherTankAfterTheTrade()
    {
        var played = UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(Random.Shared.Next(), Pin, stopAt: 165f);
        var exdeath = Swings(played, ActionId.AutoAttack2);
        var chaos = Swings(played, ActionId.AutoAttack1);

        Assert.Multiple(() =>
        {
            Assert.That(exdeath.Before, Has.Count.EqualTo(1));
            Assert.That(chaos.Before, Has.Count.EqualTo(1));
            Assert.That(exdeath.After, Is.EqualTo(chaos.Before));
            Assert.That(chaos.After, Is.EqualTo(exdeath.Before));
        });
    }

    private static (List<string> Before, List<string> After) Swings(UmadPlayed played, uint action)
    {
        var swings = played.Abilities(action);
        return (On(swings.Where(row => UmadPlayed.Time(row) < 112f)), On(swings.Where(row => UmadPlayed.Time(row) > 117.6f)));

        static List<string> On(IEnumerable<Dictionary<string, string>> rows) => rows.Select(row => row["target_name"]).Distinct().ToList();
    }

    [Test]
    public void TheTanksKeepBothBossesInReachOfEverySwing()
    {
        var played = UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(Random.Shared.Next());

        Assert.Multiple(() =>
        {
            Assert.That(played.Abilities(ActionId.AutoAttack2).Select(UmadPlayed.Time), Is.EqualTo(Fight.ExdeathSwingsAt).Within(0.05f));
            Assert.That(played.Abilities(ActionId.AutoAttack1).Select(UmadPlayed.Time), Is.EqualTo(Fight.ChaosSwingsAt).Within(0.05f));
        });
    }

    [TestCase(JobId.Paladin, OffTank)]
    [TestCase(JobId.Warrior, MainTank)]
    [TestCase(JobId.Gunbreaker, MainTank)]
    public void APaladinInTheMainTanksSeatStartsOnChaos(JobId job, PartyRole exdeathTank)
    {
        UmadP3ExdeathChaosState? state = null;
        UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(Random.Shared.Next(),
            _ => ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job, MainTank, stopAt: 1f, probe: p => state ??= State(p));

        Assert.That(state!.ExdeathTank, Is.EqualTo(exdeathTank));
    }

    // ---- Longitudinal and Latitudinal Implosion

    // `turned` is how far round from where Chaos faces, in quarter turns.
    [TestCase(UmadP3Implosion.FrontAndBack, 0, 0)]
    [TestCase(UmadP3Implosion.FrontAndBack, 0, 2)]
    [TestCase(UmadP3Implosion.FrontAndBack, 1, 1)]
    [TestCase(UmadP3Implosion.Sides, 0, 3)]
    [TestCase(UmadP3Implosion.Sides, 1, 0)]
    public void StandingInImplosionsConesDies(UmadP3Implosion implosion, int wave, int turned)
    {
        var from = new Placement();
        Exdeath(CasterDps, o => o.Implosion = implosion)
            .At(Fight.ImplosionAt, p => from = State(p).Chaos!.Placement())
            .At(Fight.ShockwavesAt[wave] - 0.1f, p =>
            {
                var facing = from.Rotation + turned * MathF.PI / 2f;
                p.World.Party.Get(CasterDps)!.SetPosition(new Placement(from.Position + new Vector3(MathF.Sin(facing), 0f, MathF.Cos(facing)) * 4f, 0f));
            })
            .FreezeAt(Fight.ShockwavesAt[wave] - 0.1f)
            .ShouldKill(ActionId.Shockwave, CasterDps);
    }

    [Test]
    public void TheSpotBetweenTheConesIsClearOfBothPairs([Values] bool frontFirst, [Values(0, 1)] int wave)
    {
        var chaos = new Vector2(3f, -2f);
        for (var turn = 0; turn < 32; turn++)
        {
            var facing = turn * MathF.PI / 16f;
            foreach (var towards in new Vector2[] { new(12f, 4f), new(-9f, 1f), new(2f, 14f) })
            {
                var spot = UmadP3LpduSpots.BetweenTheCones(chaos, facing, frontFirst, wave, towards, 8f) - chaos;
                var off = MathF.Atan2(spot.X, spot.Y) - facing - (frontFirst == (wave == 0) ? 0f : MathF.PI / 2f);

                Assert.That(MathF.Abs(MathF.Cos(off)), Is.LessThan(MathF.Cos(MathF.PI / 4f)), $"facing {facing:F2}, towards {towards}");
            }
        }
    }

    // ---- the parts the two drills had

    [Test]
    public void ACycloneTakenAloneKills()
        => From(UmadP3ExdeathChaosPart.LimitCut, CasterDps)
            .TeleportAt(At(UmadP3ExdeathChaosPart.LimitCut, 90.2f), to: new(-14f, 10f))
            .ShouldKill(ActionId.Cyclone, CasterDps, PhysRangedDps);

    [Test]
    public void StandingOnTheSlappedSideDies()
        => From(UmadP3ExdeathChaosPart.BlackHole, CasterDps)
            .TeleportAt(At(UmadP3ExdeathChaosPart.BlackHole, Fight.BlackHoleClock + 22f), to: new(10f, 10f))
            .ShouldKill(ActionId.SlapHappy_Slap, CasterDps);

    // ---- Stomp-a-Mole

    // West as whoever faces Kefka has it.
    [TestCase(Lpdu, MainTank, OffTank, MeleeDpsA, MeleeDpsB)]
    [TestCase(Buddies, MainTank, RegenHealer, MeleeDpsA, PhysRangedDps)]
    public void TheTowersInTheWestAreTakenBy(int strat, params PartyRole[] expected)
    {
        var west = new HashSet<PartyRole>();
        var east = new HashSet<PartyRole>();
        UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(Random.Shared.Next(), o => o.StartFrom = UmadP3ExdeathChaosPart.StompAMole,
            stopAt: 19f, strat: strat, probe: p =>
            {
                if (p.Time is not (> 11.5f and < 12f or > 18f)) return;
                var kefka = State(p).BlackHole.KefkaPosition[4];
                foreach (var seat in PerRole.All)
                    if (Vector3.Dot(p.Member(seat)!.Position, kefka.Apply(-Vector3.UnitX)) is var out1 && MathF.Abs(out1) > 8f) (out1 > 0f ? west : east).Add(seat);
            });

        Assert.Multiple(() =>
        {
            Assert.That(west, Is.EquivalentTo(expected));
            Assert.That(east, Is.EquivalentTo(PerRole.All.Except(expected)));
        });
    }

    // ---- the end

    [Test]
    public void StandingStillForBlizzardIIIFreezes()
        => From(UmadP3ExdeathChaosPart.StompAMole, CasterDps)
            .FreezeAt(At(UmadP3ExdeathChaosPart.StompAMole, Fight.FreezeAt - 0.5f))
            .ShouldFail();

    [Test]
    public void BigBangGoesOffWhereKnockDownWasTaken()
        => From(UmadP3ExdeathChaosPart.StompAMole, CasterDps)
            .TeleportAt(At(UmadP3ExdeathChaosPart.StompAMole, Fight.BigBangAt - 0.2f), to: new(1f, 0f))
            .ShouldKill(ActionId.BigBang, CasterDps);

    // ---- the rolls

    [Test]
    public void ThePickedElementIsThePlayersInEverySeat([Values] PartyRole player, [Values] UmadP3OwnElement element)
    {
        UmadP3ExdeathChaosState? state = null;
        UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(Random.Shared.Next(),
            o => o.OwnElement = element, player, stopAt: 0.5f, probe: p => state ??= State(p));

        Assert.Multiple(() =>
        {
            Assert.That(state!.FireHolders.Contains(player), Is.EqualTo(element == UmadP3OwnElement.Fire));
            Assert.That(state.WaterHolders.Contains(player), Is.EqualTo(element == UmadP3OwnElement.Water));
            Assert.That(state.FireHolders.Concat(state.WaterHolders), Is.Unique);
            foreach (var holders in new[] { state.FireHolders, state.WaterHolders })
                Assert.That(holders.Select(seat => seat.IsDps()), Is.EqualTo(new[] { false, true }));
        });
    }

    [TestCase(new[] { 0, 1, 2 }, new[] { 1, 0, -1 }, new[] { 1, 0, 2 })]
    [TestCase(new[] { 0, 1, 2 }, new[] { 1, 2, 0 }, new[] { 1, 2, 0 })]
    [TestCase(new[] { 0, 1, 2 }, new[] { 1, -1, -1 }, new[] { 0, 1, 2 })]
    [TestCase(new[] { 0, 1, 2 }, new[] { 0, 1, 2 }, new[] { 0, 1, 2 })]
    public void CarriersWhoStartOnEachOthersTethersKeepThem(int[] tetherOfLine, int[] held, int[] settled)
        => Assert.That(UmadP3LpduSpots.KeepWhatTheyStartWith(tetherOfLine, held.Select(line => line < 0 ? (int?)null : line).ToArray()), Is.EqualTo(settled));

    // ---- the whole phase

    [Test]
    public void ThePhasePlaysOutWithTheBotsInEverySeat([Values] PartyRole player, [Values(Lpdu, Buddies)] int strat)
        => UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(Random.Shared.Next(), player: player, strat: strat);

    [Test]
    public void ALaterStartPlaysAsAWholeRunDoes(
        [Values(UmadP3ExdeathChaosPart.Crystals, UmadP3ExdeathChaosPart.LimitCut, UmadP3ExdeathChaosPart.BlackHole, UmadP3ExdeathChaosPart.StompAMole)]
        UmadP3ExdeathChaosPart part,
        [Values(Lpdu, Buddies)] int strat)
    {
        var seed = Random.Shared.Next();
        var whole = UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(seed, player: MainTank, strat: strat);
        var later = UmadPlayed.Of<UmadP3ExdeathChaosScenario, UmadP3ExdeathChaosStateOverrides>(seed, o => o.StartFrom = part, MainTank, strat: strat);

        UmadPlayed.SameFrom(whole, later, UmadP3ExdeathChaosParts.FightClock(part), besides: ActionId.KefkaRest);
    }
}
