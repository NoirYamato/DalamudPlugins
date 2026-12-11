using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ucob;
using AnoMech.Scenarios.Ucob.P1Twintania;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Ucob.P1Twintania.UcobP1TwintaniaScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned: the same four take each twister set, the second melee each Fireball, the first melee the first
// hatch and the shield healer the chased Liquid Hell.
//
//    0     the pull; she is dragged to A          12.56 twisters drop (armed 0.75 s later)
//   15.81 the first Fireball, five-man           26.93 neurolink 1; she is dragged to B
//   N1+8.57 Liquid Hell x5 on the rim (the first puddle at (-6.5, 17.85), the rim 20 degrees west of south)
//   N1+14.14 the first oviform (homes 1.1 s after Generate's bar, hatches on the first melee in neurolink A ~N1+21.5)
//   N2+36.84 Death Sentence on the main tank    N2+37.3 the off tank's Provoke    N2+40.01 Plummet
public class UcobP1TwintaniaScenarioTests
{
    private static readonly IReadOnlyList<PartyRole> TwisterFour = [MeleeDpsA, MeleeDpsB, CasterDps, ShieldHealer];
    private static readonly Vector2 FirstPuddle = new(-6.5f, 17.85f);

    private static void Pin(UcobP1TwintaniaStateOverrides o)
    {
        o.Twisters = [TwisterFour, TwisterFour, TwisterFour];
        o.FirstFireball = MeleeDpsB;
        o.LateFireball = MeleeDpsB;
        o.Hatches = [[MeleeDpsA], [PhysRangedDps], [MeleeDpsB, CasterDps], [MeleeDpsA, PhysRangedDps], [MeleeDpsB, CasterDps]];
        o.TargetedLiquidHell = ShieldHealer;
    }

    private static NegativeRun<UcobP1TwintaniaScenario> Twintania(PartyRole player, Action<UcobP1TwintaniaStateOverrides>? set = null)
        => Negative<UcobP1TwintaniaScenario>(player)
            .Overrides<UcobP1TwintaniaStateOverrides>(o => { Pin(o); set?.Invoke(o); });

    // ---- Twisters

    [Test]
    public void StayingOnYourTwisterSetsItOff()
        => Twintania(RegenHealer, o => o.Twisters = [[RegenHealer, MeleeDpsA, MeleeDpsB, CasterDps], TwisterFour, TwisterFour])
            .FreezeAt(12.0f)
            .ShouldKill(ActionId.TwisterSetOff, RegenHealer)
            .ShouldKillNoOneElse();

    // ---- Liquid Hell

    [Test]
    public void StandingInALiquidHellPuddleBurnsToDeath()
        => Twintania(RegenHealer)
            .TeleportAt(Neurolink1 + 10.2f, to: FirstPuddle)
            .ShouldDieOfStatus(StatusId.Burns, RegenHealer);

    // ---- Fireball

    // The first melee leaves the five-man stack: the four left die.
    [Test]
    public void OneShortOfTheFirstFireballKillsTheStack()
        => Twintania(MeleeDpsA)
            .TeleportAt(13.5f, to: new(-14f, 5f))
            .ShouldKill(ActionId.Fireball, ShieldHealer, MeleeDpsB, PhysRangedDps, CasterDps);

    // ---- Hatches

    // The first hatch's player stays in the ring at B: the oviform goes off outside a neurolink.
    [Test]
    public void AnOviformSetOffOutsideANeurolinkWipesTheParty()
        => Twintania(MeleeDpsA)
            .TeleportAt(Neurolink1 + 15f, to: new(5.8f, 2.1f))
            .ShouldKill(ActionId.DeepHatch, PerRole.All.ToArray());

    // Five yalms south of neurolink A as the first melee's hatch goes off in it.
    [Test]
    public void ABystanderCaughtByAHatchOutsideANeurolinkDies()
        => Twintania(RegenHealer)
            .TeleportAt(Neurolink1 + 18f, to: new(-7.4f, 1.0f))
            .ShouldKill(ActionId.Hatch, RegenHealer)
            .ShouldKillNoOneElse();

    // ---- Death Sentence and Plummet

    // The off tank never provokes after the third Death Sentence: Plummet lands on the main tank's slashing vulnerability.
    [Test]
    public void APlummetOnTheDeathSentencedTankKillsIt()
        => Twintania(OffTank)
            .FreezeAt(Neurolink2 + 37.0f)
            .ShouldKill(ActionId.Plummet, MainTank);

    // ---- The whole phase

    [TestCase(MainTank)]
    [TestCase(OffTank)]
    [TestCase(RegenHealer)]
    [TestCase(ShieldHealer)]
    [TestCase(MeleeDpsA)]
    [TestCase(MeleeDpsB)]
    [TestCase(PhysRangedDps)]
    [TestCase(CasterDps)]
    public void ThePhasePlaysOutWithTheBotsInEverySeat(PartyRole player)
    {
        for (var i = 0; i < 25; i++)
        {
            var seed = Random.Shared.Next();
            var run = ScenarioRun.Execute(typeof(UcobP1TwintaniaScenario), 0, seed, new ScenarioRunOptions
            {
                PlayerRole = player,
                WriteArtifactsOnFailure = false,
            });
            Assert.That(run.Passed, $"seed {seed}: {run}");
            Assert.That(run.Elapsed, Is.GreaterThan(SheLeaves), $"seed {seed}: {run}");
        }
    }

    // The healer the settings send out of the first Fireball stands clear of it, the other in it.
    [TestCase(RegenHealer, ShieldHealer)]
    [TestCase(ShieldHealer, RegenHealer)]
    public void EitherHealerCanTakeTheFirstFireballOut(PartyRole outHealer, PartyRole inHealer)
    {
        float outFromIt = 0f, inFromIt = float.MaxValue;
        var run = ScenarioRun.Execute(typeof(UcobP1TwintaniaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            StopAt = Neurolink1,
            Overrides = o =>
            {
                var overrides = (UcobP1TwintaniaStateOverrides)o;
                Pin(overrides);
                overrides.FirstFireballOut = outHealer;
            },
            Probe = p =>
            {
                if (!p.Crossed(15.7f)) return;
                var target = p.World.Party.Get(MeleeDpsB)!.Position;
                outFromIt = Vector3.Distance(p.World.Party.Get(outHealer)!.Position, target);
                inFromIt = Vector3.Distance(p.World.Party.Get(inHealer)!.Position, target);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(outFromIt, Is.GreaterThan(4f), "the out healer from the Fireball's target at 15.7 s");
        Assert.That(inFromIt, Is.LessThan(2f), "the other healer from the Fireball's target at 15.7 s");
    }
}
