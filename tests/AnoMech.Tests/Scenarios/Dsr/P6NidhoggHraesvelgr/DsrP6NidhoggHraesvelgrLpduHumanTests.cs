using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.DsrP6NidhoggHraesvelgrHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat (DsrP6NidhoggHraesvelgrHuman has how it plays).
public class DsrP6NidhoggHraesvelgrLpduHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 4);

    private static readonly float[] Lates = [0f, 0.25f, 0.5f];
    private static readonly PartyRole[] Tanks = [MainTank, OffTank];
    private static readonly PartyRole[] Healers = [RegenHealer, ShieldHealer];

    [Test]
    public void AHumanPlayingThePhaseLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
        => Sweep(HumanSeeds, (late, k) => new DsrP6HumanPlay(seat, late, k % 2, 90f * k + 45f * (k / 2)));

    // The first Mortal Vow on the human, who passes it on a few yalms off the spot.
    [Test]
    public void AHumanTheFirstVowLandsOnLosesNobody([Values(MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps)] PartyRole seat)
        => Sweep(HumanSeeds, (late, k) => new DsrP6HumanPlay(seat, late, PassOff: new Vector2(k % 2 == 0 ? 0f : -2.5f, k % 2 == 0 ? 0f : -1.5f)), o =>
        {
            o.FirstMortalVow = seat;
            o.Parts = (DsrP6NidhoggHraesvelgrPart.Wyrmsbreath, DsrP6NidhoggHraesvelgrPart.AkhAfahAndHallowedWings);
        });

    // Whoever holds it next does the same, the last pass at the north wall.
    [Test]
    public void AHumanPassingTheVowOffTheSpotLosesNobody([Values(MainTank, OffTank, MeleeDpsB)] PartyRole seat)
        => Sweep(HumanSeeds, (late, k) => new DsrP6HumanPlay(seat, late, PassOff: new Vector2(k % 2 == 0 ? 3f : -2.5f, 1.5f)), o => o.FirstMortalVow = MeleeDpsA);

    // The bots in the line move up one, and elsewhere the one whose place it is takes the human's. (Half a second late and
    // walking, a player doesn't get out of the first fire.)
    [Test]
    public void AHumanInAnothersPlaceLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
        => Sweep(HumanSeeds, (late, k) => new DsrP6HumanPlay(seat, late, InAnothersPlace: true, NeverSprints: k % 2 == 1 && late < 0.5f),
            o => o.StartFrom = DsrP6NidhoggHraesvelgrPart.WrothFlames);

    // Walking all the way to the line's far end, which takes until a second before the flames.
    [TestCase(1055449, OffTank, 0.1f)]
    [TestCase(1174234, OffTank, 0.47f)]
    [TestCase(3095050, ShieldHealer, 0.05f)]
    public void AHumanWalkingToAnothersPlaceInTheLineLosesNobody(int seed, PartyRole seat, float late)
    {
        var (run, human) = Play(new DsrP6HumanPlay(seat, late, InAnothersPlace: true, NeverSprints: true), seed);
        Assert.That(run.Passed, run.ToString);
        Assert.That(human.Problems, Is.Empty);
    }

    // One the strat has nobody take from, whose Mortal Atonement is none: the bot whose turn it was stays out.
    [Test]
    public void AHumanTakingTheVowOutOfTurnLosesNobody([Values(ShieldHealer, PhysRangedDps, RegenHealer)] PartyRole seat, [Values(0, 1, 2, 3)] int pass)
        => Sweep(HumanSeeds / 2, (late, _) => new DsrP6HumanPlay(seat, late, StandsInAt: pass), o => o.FirstMortalVow = MeleeDpsA);

    // The tank who takes the plume the other one would, whichever way both Hallowed Wings come.
    [Test]
    public void AHumanTankTakingTheOtherPlumeLosesNobody([ValueSource(nameof(Tanks))] PartyRole seat, [Values] DsrP6Half wing, [Values] DsrP6Plumes plumes,
        [Values] bool other)
        => Sweep(HumanSeeds, (late, k) => new DsrP6HumanPlay(seat, late, k % 2, 90f * k + 45f, TakesTheOtherPlume: other), o =>
        {
            o.FirstWing = o.SecondWing = wing;
            o.FirstPlumes = o.SecondPlumes = plumes;
            o.StartFrom = DsrP6NidhoggHraesvelgrPart.AkhAfahAndHallowedWings;
        });

    // Of the two pairs that got the same breath twice, a human who should trade and doesn't: its partner trades instead.
    [Test]
    public void AHumanWhoStaysWithItsPairLosesNobody([Values(ShieldHealer, CasterDps, MeleeDpsB)] PartyRole seat)
    {
        var partner = seat switch { ShieldHealer => RegenHealer, CasterDps => PhysRangedDps, _ => MeleeDpsA };
        var others = seat == MeleeDpsB ? Healers : [MeleeDpsA, MeleeDpsB];
        Sweep(HumanSeeds, (late, k) => new DsrP6HumanPlay(seat, late, k % 2, 90f * k, KeepsItsPair: true), o =>
        {
            foreach (var role in new[] { seat, partner }) o.FirstTether[role] = DsrP6Breath.Fire;
            foreach (var role in others) o.FirstTether[role] = DsrP6Breath.Ice;
            o.Parts = (DsrP6NidhoggHraesvelgrPart.Wyrmsbreath, DsrP6NidhoggHraesvelgrPart.Wyrmsbreath);
        });
    }

    // Under both glowing mouths the tanks share the middle, near where such a melee stands: no tank takes its breath. M2, who
    // may have to trade pairs, can't wait as long.
    [Test]
    public void AMeleeWhoWaitsInTheMiddleForItsBreathLosesNobody([Values(MeleeDpsA, MeleeDpsB)] PartyRole seat, [Values] DsrP6Breath breath)
        => Sweep(HumanSeeds, (late, _) => new DsrP6HumanPlay(seat, late, Dawdles: (seat == MeleeDpsA ? 5.3f : 3.5f, 3.4f)), o =>
        {
            o.FirstGlow = o.SecondGlow = DsrP6Glow.Both;
            o.FirstTether[seat] = o.SecondTether[seat] = breath;
        });

    // The stacks don't trade sides for a healer who has yet to leave its spot for the Vow.
    [Test]
    public void AHealerStillOnItsSpotForTheVowMovesNobody()
    {
        var stood = new HashSet<Vector2>();
        var run = ScenarioRun.Execute(typeof(DsrP6NidhoggHraesvelgrScenario), LpduStrat, 41, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false, PlayerRole = RegenHealer, StopAt = 34.4f + 3.5f,
            Overrides = o => DsrP6Runs.Pin((DsrP6NidhoggHraesvelgrStateOverrides)o),
            Takeovers = [new Takeover(26f + 3.5f, new Vector2(-0.5f, 5.2f))],
            Probe = p =>
            {
                if (p.Time > 30f + 3.5f) stood.Add(DsrP6Runs.Flat(p.Member(MainTank)!.Position));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(stood, Has.Count.EqualTo(1));
        Assert.That(stood.Single().Y, Is.LessThan(-3f));
    }

    [Test]
    public void AHumanHealerComingLateToAkhAfahLosesNobody([ValueSource(nameof(Healers))] PartyRole seat, [Values(4.5f, 3.2f, 2.6f)] float before)
        => Sweep(HumanSeeds / 2, (late, _) => new DsrP6HumanPlay(seat, late, StacksFor: before),
            o => o.Parts = (DsrP6NidhoggHraesvelgrPart.Wyrmsbreath, DsrP6NidhoggHraesvelgrPart.AkhAfahAndHallowedWings));

    // Akh Afah follows a human healer who holds the stack off its spot.
    [Test]
    public void AHumanHealerStackingElsewhereLosesNobody([ValueSource(nameof(Healers))] PartyRole seat, [Values(-3.5f, 0f, 3.5f)] float x, [Values(-3f, 3f)] float z)
        => Sweep(HumanSeeds / 2, (late, _) => new DsrP6HumanPlay(seat, late, StackOff: new Vector2(x, z)),
            o => o.StartFrom = DsrP6NidhoggHraesvelgrPart.AkhAfahAndHallowedWings);

    private static void Sweep(int seeds, Func<float, int, DsrP6HumanPlay> play, Action<DsrP6NidhoggHraesvelgrStateOverrides>? pin = null)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in Lates)
        foreach (var k in Enumerable.Range(0, Math.Max(1, seeds)))
        {
            var seed = 101 * k + 17;
            var plays = play(late, k);
            var (run, human) = Play(plays, seed, pin);
            runs.Add($"seed {seed}, {plays}", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }
}
