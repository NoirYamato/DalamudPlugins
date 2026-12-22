using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Exaflares;
using AnoMech.Scenarios.Umad.P5UltimaKefka;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using static AnoMech.Tests.TopP6HumanMitigation;
using ActionId = AnoMech.Scenarios.Umad.UmadConstants.ActionId;
using Fight = AnoMech.Scenarios.Umad.P5UltimaKefka.UmadP5UltimaKefkaScenario;
using P5ActionId = AnoMech.Scenarios.Umad.UmadP5Constants.P5ActionId;
using P5MapEffect = AnoMech.Scenarios.Umad.UmadP5Constants.P5MapEffect;
using P5StatusId = AnoMech.Scenarios.Umad.UmadP5Constants.P5StatusId;
using StatusId = AnoMech.Scenarios.Umad.UmadConstants.StatusId;

namespace AnoMech.Tests;

// Flood's, Celestriad's and the exaflares' own rules are their scenarios' tests'. Celestriad is pinned as in
// UmadP5CelestriadScenarioTests, so MT SH are on Lightning at (0,10) for its first set.
//
//  13.07 Fell Forces, tanks at (0,-8), healers at (-7,4), DPS at (6,4)   38.72 Holies and Flares, tanks at (+-4,-10.4)
//  41.88 the tanks together at (0,-10.3), the three without a Holy 6.6 y from Kefka
//  45.36 MT under Holy at (0,-7.8), OT under Flare at (0,-18.3), the rest at (0,12.5)
// 159.94 the stack goes from (0,9.8) to (-7,7), then clockwise a corner a round
public class UmadP5UltimaKefkaScenarioTests
{
    private static readonly float[] BothOrchestras = [.. Fight.OrchestrasAt];

    private static NegativeRun<Fight> Ultima(PartyRole player, Action<UmadP5UltimaKefkaStateOverrides>? set = null)
        => Negative<Fight>(player).Overrides<UmadP5UltimaKefkaStateOverrides>(o =>
        {
            UmadP5CelestriadScenarioTests.Pin(o.CelestriadPin);
            set?.Invoke(o);
        });

    private static UmadPlayed Played(Action<UmadP5UltimaKefkaStateOverrides>? set = null, PartyRole? player = null, float? stopAt = null,
        Action<ScenarioProbe>? probe = null)
        => UmadPlayed.Of<Fight, UmadP5UltimaKefkaStateOverrides>(Random.Shared.Next(), set, player, stopAt, probe);

    private static UmadP5UltimaKefkaState StateOf(ScenarioProbe p) => ((Fight)p.Game.ActiveScenario!).State!;

    // ---- what catches a player out of place

    [Test]
    public void ATankAloneForFellForcesDies()
        => Ultima(MainTank)
            .TeleportAt(Fight.FellForcesAt[2] - 0.6f, to: new(10f, -8f))
            .ShouldKill(P5ActionId.FellForcesTanks, OffTank)
            .ShouldKillNoOneElse();

    [Test]
    public void ADpsAloneForFellForcesDies()
        => Ultima(CasterDps, o => o.Struck = CasterDps)
            .TeleportAt(Fight.FellForcesAt[1] - 0.6f, to: new(0f, 12f))
            .ShouldKill(P5ActionId.FellForcesDps, CasterDps)
            .ShouldKillNoOneElse();

    [Test]
    public void AHealerAloneForFellForcesLives()
        => Played(o => o.Struck = RegenHealer, MainTank, stopAt: 16f, probe: p =>
        {
            if (p.Crossed(12f)) p.Member(ShieldHealer)!.SetPosition(new Vector3(0f, 0f, 14f));
        });

    [Test]
    public void StandingByATankForFellForcesDies()
        => Ultima(MeleeDpsA, o => o.Struck = PhysRangedDps)
            .TeleportAt(Fight.FellForcesAt[1] - 0.6f, to: new(0f, -7f))
            .ShouldKill(P5ActionId.FellForcesTanks, MeleeDpsA);

    [Test]
    public void StandingByATankForAnOrchestraDies()
        => Ultima(CasterDps, o => o.OwnFirstOrchestra = UmadP5OwnHoly.Second)
            .TeleportAt(BothOrchestras[0] + Fight.FirstHoliesAfter - 0.6f, to: new(7f, -9f))
            .ShouldKill(P5ActionId.Flare, CasterDps);

    [Test]
    public void ASecondHolyKills([Values(0, 1)] int nth)
        => Ultima(MeleeDpsA, o =>
            {
                o.StartFrom = nth == 0 ? UmadP5UltimaKefkaPart.FirstOrchestra : UmadP5UltimaKefkaPart.SecondOrchestra;
                o.OwnFirstOrchestra = o.OwnSecondOrchestra = UmadP5OwnHoly.First;
            })
            .TeleportAt(BothOrchestras[nth] + Fight.SecondHoliesAfter - 0.6f
                - UmadP5UltimaKefkaParts.FightClock(nth == 0 ? UmadP5UltimaKefkaPart.FirstOrchestra : UmadP5UltimaKefkaPart.SecondOrchestra), to: new(0f, 0.5f))
            .ShouldKill(P5ActionId.Holy, MeleeDpsA);

    [Test]
    public void TakingChaoticFlareAloneKillsTheTankKefkaIsOn()
        => Ultima(OffTank)
            .TeleportAt(BothOrchestras[0] + Fight.SecondHoliesAfter - 0.6f, to: new(10f, -13f))
            .ShouldKill(P5ActionId.ChaoticFlare, MainTank)
            .ShouldKillNoOneElse();

    [Test]
    public void StandingWithin25YalmsOfTheSurpriseFlareDies()
        => Ultima(MeleeDpsA)
            .TeleportAt(BothOrchestras[0] + Fight.SurprisesAfter - 0.6f, to: new(3f, 5f))
            .ShouldKill(P5ActionId.FlareDiffusion, MeleeDpsA)
            .ShouldKillNoOneElse();

    [Test]
    public void ATankWithoutItsInvulnerabilityDiesToTheSurpriseHoly()
        => Ultima(MainTank)
            .FreezeAt(BothOrchestras[0] + Fight.SurprisesAfter - 1.5f)
            .ShouldKill(P5ActionId.ChaoticHoly, MainTank);

    [Test]
    public void AHumanTanksOwnInvulnerabilityTakesTheSurpriseHolyAndTheTwoSwingsAfterIt([Values] bool resolvesItsOwnActions)
    {
        var run = ScenarioRun.Execute(typeof(Fight), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 55f,
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = resolvesItsOwnActions,
            Probe = p => { if (p.Crossed(44.3f)) PressNow(p.World, [Holmgang]); },
            Takeovers = [new Takeover(43.8f, new(0f, -7.8f))],
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void LeavingATowerKillsWhoeverSharesIt()
        => Ultima(MainTank)
            .TeleportAt(68f, to: new(-4.1f, 11.3f))
            .ShouldKill(ActionId.CelestriadThunderIII, ShieldHealer);

    [Test]
    public void TheMarkedPlayerAwayFromTheStackDies()
        => Ultima(CasterDps, o => (o.StartFrom, o.Struck) = (UmadP5UltimaKefkaPart.Forsaken, CasterDps))
            .TeleportAt(FromForsaken(Fight.BondsAt[0]) - 0.6f, to: new(7f, -7f))
            .ShouldKill(P5ActionId.ForsakenBonds, CasterDps)
            .ShouldKillNoOneElse();

    [Test]
    public void StandingInForsakenGroundDies()
        => Ultima(CasterDps, o => o.StartFrom = UmadP5UltimaKefkaPart.Forsaken)
            .TeleportAt(FromForsaken(Fight.BondsAt[0]) - 0.6f, to: new(3f, -4f))
            .ShouldKill(P5ActionId.ForsakenGround, CasterDps);

    [Test]
    public void StayingWhereTheCircleWasAimedDies()
        => Ultima(CasterDps, o => o.StartFrom = UmadP5UltimaKefkaPart.Forsaken)
            .FreezeAt(FromForsaken(Fight.CirclesAt[0]))
            .ShouldKill(P5ActionId.ForsakenPuddle, CasterDps);

    [Test]
    public void WalkingIntoAHoleDies()
        => Ultima(CasterDps, o => o.StartFrom = UmadP5UltimaKefkaPart.Forsaken)
            .TeleportAt(FromForsaken(Fight.HolesAt[0]) + 1f, to: new(4f, 4f))
            .ShouldKill(TheEnvironment, CasterDps)
            .ShouldKillNoOneElse();

    private static float FromForsaken(float time) => time - UmadP5UltimaKefkaParts.FightClock(UmadP5UltimaKefkaPart.Forsaken);

    // ---- Kefka and his tanks

    [Test]
    public void EachOrchestrasSwapHandsHimToTheOtherTank()
    {
        var seats = new Dictionary<string, PartyRole>();
        var played = Played(player: MeleeDpsA, probe: p =>
        {
            foreach (var seat in PerRole.All) seats.TryAdd(p.Member(seat)!.GameObjectId.ObjectId.ToString("X8"), seat);
        });

        Assert.Multiple(() =>
        {
            Assert.That(On(played.Abilities(P5ActionId.FellForcesTanks)),
                Is.EqualTo(Enumerable.Repeat(OffTank, 3).Concat(Enumerable.Repeat(MainTank, 4)).Concat(Enumerable.Repeat(OffTank, 3))));
            Assert.That(On(played.Gains(P5StatusId.SurpriseFlare), "actor"), Is.EqualTo(new[] { OffTank, MainTank }));
            Assert.That(On(played.Gains(P5StatusId.SurpriseHoly), "actor"), Is.EqualTo(new[] { MainTank, OffTank }));
            Assert.That(On(played.Abilities(P5ActionId.ChaoticFlare)), Is.EqualTo(new[] { MainTank, OffTank }));
            Assert.That(On(played.Abilities(P5ActionId.FlareDiffusion)), Is.EqualTo(new[] { OffTank, MainTank }));
            Assert.That(On(played.Abilities(P5ActionId.ChaoticHoly)), Is.EqualTo(new[] { MainTank, OffTank }));
        });

        IEnumerable<PartyRole> On(List<Dictionary<string, string>> rows, string column = "target") => rows.Select(row => seats[row[column]]);
    }

    [Test]
    public void AnOrchestrasTwoSetsOfHolyFallOnTheSixWhoAreNotTanks()
    {
        var hits = Played().Abilities(P5ActionId.Holy).Chunk(6).ToList();

        Assert.That(hits, Has.Count.EqualTo(2));
        foreach (var orchestra in hits) Assert.That(orchestra.Select(row => row["target"]).Distinct().Count(), Is.EqualTo(6));
    }

    [Test]
    public void KefkaFacesNorthThroughCelestriadAndTheExaflaresAndHisTargetOtherwise()
        => Played(player: MeleeDpsA, probe: p =>
        {
            foreach (var (at, north) in new[] { (12f, false), (60f, true), (79f, true), (110f, true), (174f, false) })
            {
                if (!p.Crossed(at)) continue;
                var kefka = StateOf(p).Kefka!;
                var facing = new Vector2(MathF.Sin(kefka.Rotation), MathF.Cos(kefka.Rotation));
                var to = north ? -Vector2.UnitY : Vector2.Normalize(new(kefka.Target!.Position.X, kefka.Target.Position.Z));
                Assert.That(Vector2.Dot(facing, to), Is.GreaterThan(0.99f), $"at {at}");
            }
        });

    // ---- Forsaken's floor

    [Test]
    public void TheFloorOpensTwiceARoundAndLeavesOneEdge()
    {
        var corners = new[] { 5, 6, 7, 8 };
        var edges = new[] { 1, 2, 3, 4 };
        for (var seed = 0; seed < 200; seed++)
        {
            var ground = new UmadP5ForsakenGround(new Rng(seed), new());
            var pairs = Enumerable.Range(0, 4).Select(round => ground.Pair(round, new(-7f, -7f))).Select(pair => new[] { pair.First, pair.Second }).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(pairs[0][0], Is.EqualTo(0));
                Assert.That(pairs[0][1], Is.AnyOf(5, 8), "a corner in the south");
                Assert.That(pairs[1], Is.SubsetOf(corners));
                Assert.That(pairs[2][0], Is.AnyOf(5, 6, 7, 8));
                Assert.That(pairs[2][1], Is.AnyOf(2, 3), "the north or the west edge, beside the party");
                Assert.That(pairs[3], Is.SubsetOf(edges));
                Assert.That(pairs.SelectMany(pair => pair).Distinct().Count(), Is.EqualTo(8));
            });
        }
    }

    [Test]
    public void EveryPickOfTheFloorIsKeptAndClears([Values] bool southEastFirst, [Values] UmadP5Corner third, [Values] bool clockwise)
    {
        UmadP5UltimaKefkaState? state = null;
        var played = Played(o =>
        {
            o.StartFrom = UmadP5UltimaKefkaPart.Forsaken;
            (o.FirstCornerIsSouthEast, o.ThirdCorner, o.ThirdEdgeIsClockwise) = (southEastFirst, third, clockwise);
        }, probe: p => state ??= StateOf(p));
        var first = southEastFirst ? 5 : 8;
        var wanted = third switch { UmadP5Corner.NorthEast => 6, UmadP5Corner.SouthEast => 5, UmadP5Corner.SouthWest => 8, _ => 7 };

        Assert.Multiple(() =>
        {
            Assert.That(state!.Ground.Pair(0, default).Second, Is.EqualTo(first));
            if (wanted != first) Assert.That(state.Ground.Pair(2, default).First, Is.EqualTo(wanted));
            Assert.That(state.Ground.Pair(2, default).Second, Is.EqualTo(clockwise ? 2 : 3), "the stack is in the north-west");
            Assert.That(played.MapEffects(P5MapEffect.Shows).Where(slot => slot is >= P5MapEffect.FirstHole and < P5MapEffect.FirstRound).Distinct().Count(), Is.EqualTo(8));
        });
    }

    // The player draws the third circles to the east edge, which the stack's last step would cross.
    [Test]
    public void TheBotsTurnBackFromAnEdgeThatIsGone()
        => Ultima(CasterDps, o =>
            {
                (o.StartFrom, o.Struck) = (UmadP5UltimaKefkaPart.Forsaken, CasterDps);
                (o.FirstCornerIsSouthEast, o.ThirdCorner, o.ThirdEdgeIsClockwise) = (false, UmadP5Corner.SouthEast, false);
            })
            .TeleportAt(FromForsaken(Fight.CirclesAt[2]) - 0.3f, to: new(17f, 6f))
            .ShouldKill(P5ActionId.ForsakenGround, CasterDps)
            .ShouldKillNoOneElse();

    // The player draws the third round's baited circle to the corner the stack steps to next.
    [Test]
    public void TheBotsStepTheOtherWayFromACircleOnTheirNextCorner()
        => Ultima(CasterDps, o => (o.StartFrom, o.Struck, o.ThirdCorner) = (UmadP5UltimaKefkaPart.Forsaken, CasterDps, UmadP5Corner.SouthEast))
            .TeleportAt(FromForsaken(Fight.CirclesAt[2]) - 0.3f, to: new(7.5f, -5.6f))
            .ShouldKill(P5ActionId.ForsakenPuddle, CasterDps)
            .ShouldKillNoOneElse();

    // ---- the rolls

    [Test]
    public void EveryFloodClears([Values(0, 1, 2, 3)] int safe, [Values] bool clockwise)
    {
        UmadP5UltimaKefkaState? state = null;
        Played(o => (o.FloodSafeSide, o.FloodTurnsClockwise) = (safe, clockwise), stopAt: 31f, probe: p => state ??= StateOf(p));

        Assert.That((state!.Flood.StartQuadrant, state.Flood.RotationClockwise), Is.EqualTo((safe, clockwise)));
    }

    [Test]
    public void EveryOrderOfExaflaresClears([Values(1, 2, 3, 4, 5, 6)] int left, [Values(1, 2, 3, 4, 5, 6)] int right)
        => Played(o => (o.StartFrom, o.LeftOrder, o.RightOrder) = (UmadP5UltimaKefkaPart.Exaflares, (ExaFlareOrder)left, (ExaFlareOrder)right), stopAt: 24.5f);

    [Test]
    public void ThePickedHolyIsThePlayersInEverySeat([Values(RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps)] PartyRole player,
        [Values] UmadP5OwnHoly first, [Values] UmadP5OwnHoly second)
    {
        var own = "";
        var played = Played(o => (o.OwnFirstOrchestra, o.OwnSecondOrchestra) = (first, second), player, stopAt: 136f,
            probe: p => own = p.Member(player)!.GameObjectId.ObjectId.ToString("X8"));
        var hits = played.Abilities(P5ActionId.Holy).Where(row => row["target"] == own).Select(UmadPlayed.Time);

        Assert.That(hits, Is.EqualTo(new[] { After(0, first), After(1, second) }).Within(0.05f));

        static float After(int nth, UmadP5OwnHoly own)
            => BothOrchestras[nth] + (own == UmadP5OwnHoly.First ? Fight.FirstHoliesAfter : Fight.SecondHoliesAfter);
    }

    [Test]
    public void ThePickedDebuffIsThePlayersInEverySeat([Values] PartyRole player, [Values] CelestriadDebuff debuff)
    {
        var own = "";
        var played = Played(o => (o.StartFrom, o.OwnDebuff) = (UmadP5UltimaKefkaPart.Celestriad, debuff), player, stopAt: 10f,
            probe: p => own = p.Member(player)!.GameObjectId.ObjectId.ToString("X8"));
        var held = new[] { StatusId.FireResistanceDownII, StatusId.IceResistanceDownII, StatusId.LightningResistanceDownII }
            .Where(status => played.Gains(status).Any(row => row["actor"] == own)).ToList();

        Assert.That(held, Is.EqualTo(debuff switch
        {
            CelestriadDebuff.Fire => [StatusId.FireResistanceDownII],
            CelestriadDebuff.Ice => [StatusId.IceResistanceDownII],
            CelestriadDebuff.Lightning => [StatusId.LightningResistanceDownII],
            _ => Array.Empty<ushort>(),
        }));
    }

    // ---- the whole phase

    [Test]
    public void ThePhasePlaysOutWithTheBotsInEverySeat([Values] PartyRole player)
    {
        var played = Played(player: player);

        Assert.That(played.Casts(P5ActionId.ForsakenNull).Select(UmadPlayed.Time), Is.EqualTo(new[] { Fight.ForsakenNullAt }).Within(0.1f));
    }

    [Test]
    public void ALaterStartPlaysAsAWholeRunDoes([ValueSource(nameof(LaterParts))] UmadP5UltimaKefkaPart part)
    {
        var seed = Random.Shared.Next();
        var whole = UmadPlayed.Of<Fight, UmadP5UltimaKefkaStateOverrides>(seed, player: MainTank);
        var later = UmadPlayed.Of<Fight, UmadP5UltimaKefkaStateOverrides>(seed, o => o.StartFrom = part, MainTank);

        UmadPlayed.SameFrom(whole, later, UmadP5UltimaKefkaParts.FightClock(part));
    }

    private static IEnumerable<UmadP5UltimaKefkaPart> LaterParts => UmadP5UltimaKefkaParts.All.Skip(1);
}
