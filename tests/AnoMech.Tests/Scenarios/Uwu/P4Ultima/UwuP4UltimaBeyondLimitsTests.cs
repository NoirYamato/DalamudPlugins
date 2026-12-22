using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.P4Ultima;
using NUnit.Framework;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaScenario;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The limit breaks alone, the human's seat pressing its own. Freefire goes off 3 s in; the caster's Meteor is due at
// 3.94, Blight at 17.2 (Doom runs out at 25.16), the healer's limit break at 21.2, Dark IV at 26.23 (it goes off at
// 42.93), the melee's at 34.68, Ultima's Ultima at 46.05 (it lands at 50.75) and the main tank's at 46.17.
public class UwuP4UltimaBeyondLimitsTests
{
    private const float Freefire = FreefireAfterStart;

    private static void OwnPresses(UwuP4UltimaStateOverrides o)
    {
        o.Parts = (UwuP4Part.BeyondLimits, UwuP4Part.BeyondLimits);
        o.PlayerPressesItsOwnLimitBreaks = true;
    }

    private static NegativeRun<UwuP4UltimaScenario> Limits(PartyRole player)
        => Negative<UwuP4UltimaScenario>(player).Overrides<UwuP4UltimaStateOverrides>(OwnPresses);

    private static uint LimitBreak3(PartyRole seat) => LimitBreakHandler.ActionId(PartyPresets.Standard[(int)seat].ClassJob, 3);

    [Test]
    public void LahabreaAndUltimaTakeTheirFormsAndFlagsOnTheLogsTimes()
    {
        IReadOnlyList<Dictionary<string, string>>? rows = null;
        var run = ScenarioRun.Execute(typeof(UwuP4UltimaScenario), 0, 7, new ScenarioRunOptions
        {
            Probe = p => rows ??= p.Fake.Timeline.Rows,
        });
        Assert.That(run.Passed, run.ToString);
        static float Time(Dictionary<string, string> row) => float.Parse(row["t"], System.Globalization.CultureInfo.InvariantCulture);
        float[] Sent(string actor, string id, string p)
            => rows!.Where(r => r["kind"] == "ac" && r["actor_name"] == actor && r["id"] == id && r["p"] == p).Select(Time).ToArray();
        const string ultima = "the Ultima Weapon";
        var rises = Sent("Lahabrea", "0x197", "0x1927");
        var stirs = Sent(ultima, "0x3E", "0x1,0x1");
        var afterTheRoulette = rows!.Where(r => r["kind"] == "ability" && r["id"] == $"{ActionId.UltimaAfterRoulette}").Select(Time).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(rises, Has.Length.EqualTo(1));
            Assert.That(Sent("Lahabrea", "0x3F", "0x5"), Is.EqualTo(rises.Select(at => at + 1.07f)).Within(0.05f));
            Assert.That(stirs, Has.Length.EqualTo(1));
            Assert.That(Sent(ultima, "0x31", "0x11"), Is.EqualTo(stirs.Select(at => at + 16.0f)).Within(0.05f));
            Assert.That(afterTheRoulette, Has.Length.EqualTo(1));
            Assert.That(Sent(ultima, "0x3F", "0x5"), Is.EqualTo(afterTheRoulette.Select(at => at + 1.56f)).Within(0.05f));
        });
    }

    [Test]
    public void StandingNearAPillarDiesToFreefire()
        => Negative<UwuP4UltimaScenario>(MeleeDpsA)
            .Overrides<UwuP4UltimaStateOverrides>(o => o.Parts = (UwuP4Part.BeyondLimits, UwuP4Part.BeyondLimits))
            .TeleportAt(Freefire - 1f, to: new(0f, -9f))
            .ShouldKill(ActionId.FreefireUltima, MeleeDpsA)
            .ShouldKillNoOneElse();

    [Test]
    public void LeavingMeteorUnpressedWipesToSelfDetonate()
        => Limits(CasterDps)
            .ShouldKill(ActionId.SelfDetonate, PerRole.All);

    [Test]
    public void AMeteorDroppedAwayFromTheBitsLeavesThemToGoOff()
        => Limits(CasterDps)
            .At(Freefire + CasterPress, p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(CasterDps), groundPoint: new Vector3(0f, 0f, -20f)))
            .ShouldKill(ActionId.SelfDetonate, PerRole.All);

    [Test]
    public void LeavingTheHealersLimitBreakUnpressedDiesOfDoom()
        => Limits(RegenHealer)
            .ShouldKill(ActionId.Blight, PerRole.All);

    [Test]
    public void LeavingTheMeleeLimitBreakUnpressedWipesToDarkIV()
        => Limits(MeleeDpsA)
            .ShouldKill(ActionId.DarkIV, PerRole.All);

    [Test]
    public void AMeleeLimitBreakOnSomethingElseWipesToDarkIV()
        => Limits(MeleeDpsA)
            .At(Freefire + MeleePress, p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MeleeDpsA), () => p.Member(MainTank)))
            .ShouldKill(ActionId.DarkIV, PerRole.All);

    [Test]
    public void LeavingTheTankLimitBreakUnpressedWipesToUltima()
        => Limits(MainTank)
            .ShouldKill(ActionId.Ultima, PerRole.All);

    [Test]
    public void AHumanPressingTheCastersMeteorOnTimeLosesNobody()
        => AssertNobodyLost(CasterDps, Freefire + CasterPress, p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(CasterDps), groundPoint: Vector3.Zero));

    [Test]
    public void AHumanPressingTheHealersLimitBreakOnTimeLosesNobody()
        => AssertNobodyLost(RegenHealer, Freefire + HealerPress + 0.4f, p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(RegenHealer)));

    [Test]
    public void AHumanPressingTheMeleeLimitBreakOnLahabreaLosesNobody()
        => AssertNobodyLost(MeleeDpsA, Freefire + MeleePress, p =>
        {
            var lahabrea = ((UwuP4UltimaScenario)p.Game.ActiveScenario!).State!.Lahabrea;
            TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MeleeDpsA), () => lahabrea);
        });

    [Test]
    public void AHumanPressingTheTankLimitBreakOnTimeLosesNobody()
        => AssertNobodyLost(MainTank, Freefire + TankPress, p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MainTank)));

    [Test]
    public void TheMeteorBreaksEveryBitAndTheMeleeLimitBreakBringsLahabreaDown()
    {
        var bitsAlive = -1;
        var lahabreaStillUp = true;
        var run = ScenarioRun.Execute(typeof(UwuP4UltimaScenario), 0, 7, new ScenarioRunOptions
        {
            Overrides = o => ((UwuP4UltimaStateOverrides)o).Parts = (UwuP4Part.BeyondLimits, UwuP4Part.BeyondLimits),
            Probe = p =>
            {
                var scenario = (UwuP4UltimaScenario)p.Game.ActiveScenario!;
                if (p.Crossed(Freefire + BitsCast + SelfDetonateDecides - 0.5f)) bitsAlive = scenario.Bits.Count(bit => bit.IsAlive());
                if (p.Crossed(Freefire + MeleePress + 4.5f + MeleeLimitBreakLandsAfter + 0.5f))
                    lahabreaStillUp = scenario.State!.Lahabrea is not { } boss || boss.Targetable || boss.Casting.IsCasting;
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(bitsAlive, Is.Zero, "bits left standing before Self-detonate");
            Assert.That(lahabreaStillUp, Is.False, "Lahabrea still targetable or casting Dark IV after the melee limit break");
        });
    }

    private static void AssertNobodyLost(PartyRole seat, float at, Action<ScenarioProbe> press)
    {
        var run = ScenarioRun.Execute(typeof(UwuP4UltimaScenario), 0, 11 + (int)seat, new ScenarioRunOptions
        {
            PlayerRole = seat,
            Overrides = o => OwnPresses((UwuP4UltimaStateOverrides)o),
            Probe = p =>
            {
                if (p.Crossed(at)) press(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
    }
}
