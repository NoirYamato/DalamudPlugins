using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios.Tea;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Tests.TeaP1LimitCutScenarioTests;
using Stage = AnoMech.Tests.TeaP1LimitCutStage;

namespace AnoMech.Tests;

// Cruise Chaser's knockbacks on the strat-free stage (TeaP1LimitCutStage), first blasters west and east. The player
// is a human from the start, one that presses its own buttons, and still stands where the stage puts it until just
// before its hit: M1 is #1, cleaved at 15.4 on the north spot, and R1 is #2, charged there at 16.9. Cruise Chaser
// stands 3 y counter-clockwise of #1, so the cleave pushes on clockwise and the charge throws back counter-clockwise,
// out of the arena unless the human faces him, holds it off or stands with 20 y of floor behind it. The stage turns
// #2 along the rim, which faces him, so a test that has the charge throw it turns it away first.
public class TeaP1LimitCutKnockbackTests
{
    private const float Rim = P1Geometry.ArenaRadius;

    private static Stage HumanNumberOne => new() { HumanUntil = 15.0f };
    private static Stage HumanNumberTwo => new() { HumanUntil = 16.5f };

    // #2 turned from him as the stage lets it go, on its own spot or at `to`.
    private static Takeover TurnedFromHim(Stage stage, Vector2? to = null)
        => new(16.5f, to, Facing: stage.FacingOffHim(to ?? stage.HitSpot(2), 1, 180f));

    // From #2's own spot the rim is 13.5 y on, and the charge throws 20: the arena has no wall.
    [Test]
    public void TheChargeThrowsAHumanThatFacesAwayFromHimOnItsOwnSpotOutOfTheArena()
    {
        var stage = HumanNumberTwo;
        var from = stage.HitSpot(2);
        var away = Vector2.Normalize(from - stage.CruiseChaserBehind(1));

        var run = stage.Run(PhysRangedDps, takeovers: TurnedFromHim(stage));

        Assert.That(ToTheRim(from, away), Is.EqualTo(13.5f).Within(0.3f));
        AssertThrownOut(run, PhysRangedDps);
    }

    // Charged toward the south-east from just inside the north spot, #2 has 25 y of floor ahead.
    [Test]
    public void AThrowWithRoomGoesTwentyYalms()
    {
        var stage = HumanNumberTwo;
        var from = new Vector2(0f, -11f);
        var away = Vector2.Normalize(from - stage.CruiseChaserBehind(1));

        var landed = WhereThePlayerIs(stage, PhysRangedDps, at: 17.6f, stopAt: 17.8f, TurnedFromHim(stage, from));

        Assert.That(ToTheRim(from, away), Is.GreaterThan(20f));
        Assert.That(Vector2.Distance(landed, from + 20f * away), Is.LessThan(0.05f), $"landed at {landed}");
    }

    // Half a yalm inside the rim, with the rest of group A behind Cruise Chaser.
    [Test]
    public void AThrowFromBesideTheRimGoesStraightOverIt()
    {
        var stage = HumanNumberTwo;
        var from = Stage.OnRing(300f, Rim - 0.5f);
        var away = Vector2.Normalize(from - stage.CruiseChaserBehind(1));

        var run = stage.Run(PhysRangedDps, takeovers: TurnedFromHim(stage, from));

        Assert.That(ToTheRim(from, away), Is.InRange(0.5f, 1f));
        AssertThrownOut(run, PhysRangedDps);
    }

    // No press: with his centre ahead of it, or 30 degrees off either way, #2 stays on its own spot.
    [Test]
    public void TheChargeSparesAHumanThatFacesHim([Values(0f, 30f, -30f)] float degreesOff)
    {
        var stage = HumanNumberTwo;

        var landed = WhereThePlayerIs(stage, PhysRangedDps, at: 17.6f, stopAt: 17.8f,
            new Takeover(16.5f, null, Facing: stage.FacingOffHim(stage.HitSpot(2), 1, degreesOff)));

        Assert.That(Vector2.Distance(landed, stage.HitSpot(2)), Is.LessThan(0.05f), $"landed at {landed}");
    }

    // A degree either side of the edge, either way round.
    [TestCase(44f, false)]
    [TestCase(-44f, false)]
    [TestCase(46f, true)]
    [TestCase(-46f, true)]
    public void TheChargeSparesWhoeverFacesHimWithinFortyFiveDegrees(float degreesOff, bool thrown)
    {
        var stage = HumanNumberTwo;
        var facing = new Takeover(16.5f, null, Facing: stage.FacingOffHim(stage.HitSpot(2), 1, degreesOff));

        if (thrown)
            AssertThrownOut(stage.Run(PhysRangedDps, stopAt: 17.8f, takeovers: facing), PhysRangedDps);
        else
            Assert.That(Vector2.Distance(WhereThePlayerIs(stage, PhysRangedDps, at: 17.6f, stopAt: 17.8f, facing), stage.HitSpot(2)), Is.LessThan(0.05f));
    }

    // He turns to #2 at 16.8 and charges at 16.9; #2 turns round between the two.
    [TestCase(true, TestName = "{m}(turned away from him)")]
    [TestCase(false, TestName = "{m}(turned to him)")]
    public void TheChargeReadsTheFacingAsItGoesOff(bool turnsAway)
    {
        var stage = HumanNumberTwo;
        var spot = stage.HitSpot(2);
        var (before, after) = turnsAway ? (0f, 180f) : (180f, 0f);
        Takeover[] turns =
        [
            new(16.5f, null, Facing: stage.FacingOffHim(spot, 1, before)),
            new(16.85f, null, Facing: stage.FacingOffHim(spot, 1, after)),
        ];

        if (turnsAway)
            AssertThrownOut(stage.Run(PhysRangedDps, stopAt: 17.8f, takeovers: turns), PhysRangedDps);
        else
            Assert.That(Vector2.Distance(WhereThePlayerIs(stage, PhysRangedDps, at: 17.6f, stopAt: 17.8f, turns), spot), Is.LessThan(0.05f));
    }

    // MT, #3, not yet hit, steps into #2's charge 3 y on from #2: whoever the line catches is spared the throw while it
    // faces him. R1, #2, is a bot here.
    [TestCase(false, TestName = "{m}(facing him)")]
    [TestCase(true, TestName = "{m}(facing away)")]
    public void TheChargeSparesABystanderThatFacesHim(bool facesAway)
    {
        var stage = new Stage { HumanUntil = 16.5f };
        var stands = stage.HitSpot(2) + 3f * Vector2.Normalize(stage.HitSpot(2) - stage.CruiseChaserBehind(1));
        var vulnerable = false;
        Vector2? at = null;

        var run = stage.Run(MainTank, stopAt: 18f, probe: p =>
        {
            if (!p.Crossed(17.5f)) return;
            vulnerable = p.Member(MainTank)!.HasStatus(P1StatusId.PhysicalVulnerabilityUp);
            at = Flat(p.Member(MainTank)!.Position);
        }, takeovers: new Takeover(16.5f, stands, Facing: stage.FacingOffHim(stands, 1, facesAway ? 180f : 0f)));

        if (facesAway)
        {
            AssertThrownOut(run, MainTank);
            return;
        }
        Assert.That(run.Passed, run.ToString);
        Assert.That(vulnerable, Is.True, "the charge hit it");
        Assert.That(Vector2.Distance(at!.Value, stands), Is.LessThan(0.05f), $"at {at}");
    }

    [Test]
    public void TheCleavePushesAHumanFiveYalmsOnAlongItsFacing()
    {
        var stage = HumanNumberOne;
        var from = stage.HitSpot(1);

        var landed = WhereThePlayerIs(stage, MeleeDpsA, at: 16.2f, stopAt: 16.5f);

        Assert.That(Vector2.Distance(landed, from + 5f * Stage.Facing(Stage.ClockwiseAlongTheRim(from))), Is.LessThan(0.05f), $"landed at {landed}");
    }

    // #1 turns round to face him once he has landed behind it (14.23): the facing spares only the charge's throw, and
    // the cleave still pushes it 5 y straight away from him.
    [Test]
    public void TheCleavePushesAnOddNumberThatFacesHimAllTheSame()
    {
        var stage = HumanNumberOne;
        var from = stage.HitSpot(1);

        var landed = WhereThePlayerIs(stage, MeleeDpsA, at: 16.2f, stopAt: 16.5f, new Takeover(14.4f, null, Facing: stage.FacingOffHim(from, 1, 0f)));

        Assert.That(Vector2.Distance(landed, from + 5f * Vector2.Normalize(from - stage.CruiseChaserBehind(1))), Is.LessThan(0.05f), $"landed at {landed}");
    }

    [TestCase(P1PlayerActionId.ArmsLength)]
    [TestCase(P1PlayerActionId.Surecast)]
    [TestCase(P1PlayerActionId.InnerRelease)]
    [TestCase(P1PlayerActionId.Berserk)]
    public void AnAntiKnockbackPressedBeforeTheChargeHoldsTheHumanInPlace(uint press)
    {
        var stage = HumanNumberTwo;

        var landed = WhereThePlayerIs(stage, PhysRangedDps, 17.6f, 17.8f, 14.0f, press, TurnedFromHim(stage));

        Assert.That(Vector2.Distance(landed, stage.HitSpot(2)), Is.LessThan(0.05f), $"landed at {landed}");
    }

    [TestCase(P1PlayerActionId.ArmsLength)]
    [TestCase(P1PlayerActionId.Surecast)]
    [TestCase(P1PlayerActionId.InnerRelease)]
    [TestCase(P1PlayerActionId.Berserk)]
    public void AnAntiKnockbackPressedBeforeTheCleaveHoldsTheHumanInPlace(uint press)
    {
        var stage = HumanNumberOne;

        var landed = WhereThePlayerIs(stage, MeleeDpsA, at: 16.2f, stopAt: 16.5f, pressAt: 14.0f, press: press);

        Assert.That(Vector2.Distance(landed, stage.HitSpot(1)), Is.LessThan(0.05f), $"landed at {landed}");
    }

    // Arm's Length and Surecast last 6 s and a warrior's Inner Strength 15; the charge lands at 16.9. A button placed as
    // Berserk reports Inner Release at level 80, so the Berserk cases hold the arm left over for P2 to drop.
    [TestCase(P1PlayerActionId.ArmsLength, 11.1f, false)]
    [TestCase(P1PlayerActionId.ArmsLength, 10.7f, true)]
    [TestCase(P1PlayerActionId.Surecast, 11.1f, false)]
    [TestCase(P1PlayerActionId.Surecast, 10.7f, true)]
    [TestCase(P1PlayerActionId.InnerRelease, 2.1f, false)]
    [TestCase(P1PlayerActionId.InnerRelease, 1.7f, true)]
    [TestCase(P1PlayerActionId.Berserk, 2.1f, false)]
    [TestCase(P1PlayerActionId.Berserk, 1.7f, true)]
    public void AnAntiKnockbackHoldsForAsLongAsItsEffectLasts(uint press, float pressAt, bool thrown)
    {
        var run = Pressing(HumanNumberTwo, PhysRangedDps, stopAt: 17.8f, pressAt, press);

        if (thrown) AssertThrownOut(run, PhysRangedDps);
        else Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void AnAntiKnockbackPressedAfterTheHitIsTooLate()
        => AssertThrownOut(Pressing(HumanNumberTwo, PhysRangedDps, stopAt: 17.8f, pressAt: 17.0f, P1PlayerActionId.Surecast), PhysRangedDps);

    // The stage moves #1 on at 15.5 and #2 at 17.0.
    [Test]
    public void BotsHoldTheirSpotsThroughBothHits()
    {
        var stage = new Stage();
        Vector2? cleaved = null;
        Vector2? charged = null;
        var run = stage.Run(MainTank, stopAt: 17.5f, probe: p =>
        {
            if (p.Crossed(15.45f)) cleaved = Flat(p.Member(MeleeDpsA)!.Position);
            if (p.Crossed(16.95f)) charged = Flat(p.Member(PhysRangedDps)!.Position);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(Vector2.Distance(cleaved!.Value, stage.HitSpot(1)), Is.LessThan(0.05f), $"#1 at {cleaved}");
        Assert.That(Vector2.Distance(charged!.Value, stage.HitSpot(2)), Is.LessThan(0.05f), $"#2 at {charged}");
    }

    // A headless run drives the player's seat as a bot until a test takes it over: it presses nothing and is not thrown.
    [TestCase(MeleeDpsA, 1, 15.45f)]
    [TestCase(PhysRangedDps, 2, 16.95f)]
    public void ThePlayersSeatDrivenAsABotIsNotThrown(PartyRole player, int number, float justAfterItsHit)
    {
        var stage = new Stage();
        Vector2? stands = null;
        var run = stage.Run(player, probe: p =>
        {
            if (p.Crossed(justAfterItsHit)) stands = Flat(p.Member(player)!.Position);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(Vector2.Distance(stands!.Value, stage.HitSpot(number)), Is.LessThan(0.05f), $"#{number} at {stands}");
    }

    // The human dies of the rim within a second of its hit, and nobody else dies.
    private static void AssertThrownOut(ScenarioRun run, PartyRole human)
    {
        Assert.That(run.Deaths.Select(d => d.Role), Is.EqualTo(new[] { human }), run.ToString);
        Assert.That(run.Deaths[0].Cause, Does.Contain(TeaZone.WentPastTheRim), run.ToString);
    }

    // #2 turned from him, pressing `press` at `pressAt`.
    private static ScenarioRun Pressing(Stage stage, PartyRole player, float stopAt, float pressAt, uint press)
        => stage.Run(player, stopAt, probe: p =>
        {
            if (p.Crossed(pressAt)) p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, press, 0));
        }, TurnedFromHim(stage));

    private static Vector2 WhereThePlayerIs(Stage stage, PartyRole player, float at, float stopAt, params Takeover[] takeovers)
        => WhereThePlayerIs(stage, player, at, stopAt, null, 0, takeovers);

    // Where the human stands at `at`, having pressed `press` at `pressAt` if given. Nobody may have died by `stopAt`.
    private static Vector2 WhereThePlayerIs(Stage stage, PartyRole player, float at, float stopAt, float? pressAt, uint press, params Takeover[] takeovers)
    {
        Vector2? stands = null;
        var run = stage.Run(player, stopAt, takeovers: takeovers, probe: p =>
        {
            if (pressAt is { } time && p.Crossed(time))
                p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, press, 0));
            if (p.Crossed(at)) stands = Flat(p.Member(player)!.Position);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(stands, Is.Not.Null, "the run reached the reading");
        return stands!.Value;
    }

    // How far `from` can go along `direction` before it reaches the rim.
    private static float ToTheRim(Vector2 from, Vector2 direction)
    {
        var along = Vector2.Dot(from, direction);
        return MathF.Sqrt(along * along - from.LengthSquared() + Rim * Rim) - along;
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
