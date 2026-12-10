using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;

namespace AnoMech.Tests;

// The LPDU strat through Inception and the second Heat, bots alone, from a start at Inception: each orb goes off on its own
// player with no burst, the True Heart shatters all four crystals and turns gold, each cone and Super Jump goes at the seat
// the plan means it for, the off tank takes him and the second Heat's spears under its invulnerability, and nobody dies.
public class TeaP3AlexanderPrimeInceptionLpduAiTests
{
    private const int Lpdu = 0;
    private const float TheSpearsFrom = 80.0f;
    private const float TheSpearsUntil = 88.8f;

    [Test]
    public void BotsAloneMeetEveryMechanicAsThePlanMeansIt([Range(0, 31)] int roll)
    {
        var burnt = new List<PartyRole>();
        var slashed = new List<PartyRole>();
        var offTankInvulnerableThroughTheSpears = true;
        PartyRole? jumpedOn = null, hisTarget = null;
        TeaP3AlexanderPrimeState? state = null;
        TeaP3AlexanderPrime? fight = null;
        var run = Run(7_600 + roll, (PartyRole)(roll % 8), north: roll % 2 == 0, sacramentSpot: roll / 2 % 8, p =>
        {
            state ??= Stage.Scenario(p).State;
            fight ??= Stage.Fight(p);
            if (fight.Inception.Burnt.Count > burnt.Count) burnt.Add(SeatOf(p, fight.Inception.Burnt.Except(burnt.Select(seat => p.Member(seat)!)).Single()));
            if (fight.Inception.Slashed.Count > slashed.Count) slashed.Add(SeatOf(p, fight.Inception.Slashed.Except(slashed.Select(seat => p.Member(seat)!)).Single()));
            if (p.Time is > TheSpearsFrom and < TheSpearsUntil && !TeaParty.Invulnerable(p.Member(OffTank)!)) offTankInvulnerableThroughTheSpears = false;
            if (fight.Inception.SuperJumpsTarget is { } target) jumpedOn = SeatOf(p, target);
            if (fight.Alexander.Target is { } his) hisTarget = SeatOf(p, his);
        });

        Assert.That(run.Passed, run.ToString);
        var orbs = fight!.Plasmaspheres;
        Assert.That(orbs.Blasts.Select(blast => blast.SetOffBy), Is.EquivalentTo(orbs.Holders), "each orb on its own player");
        Assert.That(orbs.ElectromagneticBurstWentOff, Is.False);
        Assert.That((fight.TrueHeart.Shattered, fight.TrueHeart.Gold, fight.TrueHeart.ReachedHim), Is.EqualTo((4, true, false)));
        var firstFlame = TeaP3AlexanderPrimePlan.TakesTheFirstFlame(state!.OrbHolders, state.CrystalHolders);
        Assert.That(burnt.Take(2), Is.EqualTo(new[] { firstFlame, firstFlame == MainTank ? OffTank : MainTank }));
        Assert.That(burnt, Has.Count.EqualTo(3));
        Assert.That(burnt[2].IsTank(), Is.False);
        Assert.That(slashed, Is.EqualTo(new[] { RegenHealer, ShieldHealer, state.RestrainingOrderDps }));
        Assert.That(jumpedOn, Is.EqualTo(OffTank));
        Assert.That(hisTarget, Is.EqualTo(OffTank));
        Assert.That(offTankInvulnerableThroughTheSpears, Is.True);
    }

    private static ScenarioRun Run(int seed, PartyRole player, bool north, int sacramentSpot, Action<ScenarioProbe> probe)
        => ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), Lpdu, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                var overrides = (TeaP3AlexanderPrimeStateOverrides)o;
                overrides.Parts = (Inception, Inception);
                overrides.AlexanderPrimeForInception = north ? TeaP3InceptionSide.North : TeaP3InceptionSide.South;
                overrides.SacramentSpotPin = sacramentSpot;
            },
            Probe = probe,
        });

    private static PartyRole SeatOf(ScenarioProbe p, SimCharacter member) => PerRole.All.Single(seat => ReferenceEquals(p.Member(seat), member));
}
