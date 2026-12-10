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

// The LPDU strat through Temporal Stasis and the first Heat, bots alone: every seat on its spot, each cone on the seat it
// is meant for, and the main tank's invulnerability for the Heat and its spears.
public class TeaP3AlexanderPrimeStasisLpduAiTests
{
    private const int Lpdu = 0;
    private const float TheJitter = 0.3f;
    private const float Exactly = 0.01f;
    // A bot arrives exactly; the debug-driven player's seat stops up to a frame's step short.
    private const float AFramesStep = 0.15f;
    private const float TimeStandsStill = 11.09f;
    private const float TheUptimeLayoutIsTaken = 24.0f;

    [Test]
    public void TheStratIsLpdusLightPartyStratInTheEuGroupAndTheDefault()
    {
        var strats = new TeaP3AlexanderPrimeScenario().AiStrats;

        Assert.That(strats.Select(strat => (strat.Name, strat.Group)), Is.EqualTo(new[] { ("[LPDU] Light PF", (string?)"EU") }));
    }

    [Test]
    public void EveryDealingOnEitherSideStandsOnItsStasisSpotsAsTimeStandsStillAndNobodyDies([Range(0, 7)] int rotation, [Values] bool bruteJusticeWest)
    {
        var deal = Stage.Rotation(rotation);
        var stood = new Dictionary<PartyRole, Vector2>();
        var player = (PartyRole)rotation;
        var run = Run(7_200 + rotation * 2 + (bruteJusticeWest ? 1 : 0), player, deal, bruteJusticeWest, p =>
        {
            if (!p.Crossed(TimeStandsStill - 0.05f)) return;
            foreach (var seat in PerRole.All) stood[seat] = Stage.Flat(p.Member(seat)!.Position);
        });

        Assert.That(run.Passed, run.ToString);
        foreach (var seat in PerRole.All)
            Assert.That(Vector2.Distance(stood[seat], TeaP3AlexanderPrimePlan.StasisSpot(deal[seat], seat.IsDps(), bruteJusticeWest)),
                Is.LessThanOrEqualTo(Within(seat, player)), seat.ToString());
    }

    [Test]
    public void EachConeGoesAtTheSeatThePlanMeansItFor([Range(0, 7)] int rotation, [Values] bool bruteJusticeWest)
    {
        var deal = Stage.Rotation(rotation);
        var slashed = new List<PartyRole>();
        var burnt = new List<PartyRole>();
        var run = Run(7_300 + rotation * 2 + (bruteJusticeWest ? 1 : 0), MainTank, deal, bruteJusticeWest, p =>
        {
            var stasis = Stage.Scenario(p).Fight!.Stasis;
            if (stasis.Slashed.Count > slashed.Count) slashed.Add(SeatOf(p, stasis.Slashed.Last()));
            if (stasis.Burnt.Count > burnt.Count) burnt.Add(SeatOf(p, stasis.Burnt.Last()));
        });

        Assert.That(run.Passed, run.ToString);
        PartyRole Seat(TeaP3StasisDebuff debuff, bool damageDealer) => deal.Single(pair => pair.Value == debuff && pair.Key.IsDps() == damageDealer).Key;
        var houseArrest = new[] { Seat(TeaP3StasisDebuff.HouseArrest, false), Seat(TeaP3StasisDebuff.HouseArrest, true) };
        var nothing = new[] { Seat(TeaP3StasisDebuff.Nothing, false), Seat(TeaP3StasisDebuff.Nothing, true) };
        var thirdSword = Seat(TeaP3StasisDebuff.RestrainingOrder, damageDealer: !bruteJusticeWest);
        Assert.That(slashed, Is.EquivalentTo((bruteJusticeWest ? houseArrest : nothing).Append(thirdSword)));
        Assert.That(burnt, Is.EquivalentTo(bruteJusticeWest ? nothing : houseArrest));
    }

    [Test]
    public void OnceTimeMovesAgainEveryoneTakesTheUptimeLayoutAndTheMainTankTakesTheHeatAndSpearsUnderItsInvulnerability([Range(0, 7)] int player)
    {
        var stood = new Dictionary<PartyRole, Vector2>();
        var invulnerableThroughTheSpears = true;
        var run = Run(7_400 + player, (PartyRole)player, Stage.Rotation(player), player % 2 == 0, p =>
        {
            if (p.Crossed(TheUptimeLayoutIsTaken))
                foreach (var seat in PerRole.All) stood[seat] = Stage.Flat(p.Member(seat)!.Position);
            if (p.Time is > 31.0f and < 39.0f && !TeaParty.Invulnerable(p.Member(MainTank)!)) invulnerableThroughTheSpears = false;
        });

        Assert.That(run.Passed, run.ToString);
        foreach (var seat in PerRole.All)
            Assert.That(Vector2.Distance(stood[seat], TeaP3AlexanderPrimePlan.UptimeSpot(seat)), Is.LessThanOrEqualTo(Within(seat, (PartyRole)player)), seat.ToString());
        Assert.That(invulnerableThroughTheSpears, Is.True);
    }

    // Seeds the State rolls, the strat's jitter with them.
    [Test]
    public void BotsAlonePlayTheRolledStasisWithNobodyDead([Range(0, 19)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), Lpdu, 7_100 + seed, new ScenarioRunOptions { PlayerRole = (PartyRole)(seed % 8), WriteArtifactsOnFailure = false });

        Assert.That(run.Passed, run.ToString);
    }

    private static float Within(PartyRole seat, PartyRole player) => TheJitter + Exactly + (seat == player ? AFramesStep : 0f);

    private static ScenarioRun Run(int seed, PartyRole player, IReadOnlyDictionary<PartyRole, TeaP3StasisDebuff> deal, bool bruteJusticeWest,
        Action<ScenarioProbe> probe)
        => ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), Lpdu, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            Overrides = o => new Stage { StasisDeal = deal, BruteJusticeWest = bruteJusticeWest }.Pin((TeaP3AlexanderPrimeStateOverrides)o),
            Probe = probe,
        });

    private static PartyRole SeatOf(ScenarioProbe p, SimCharacter member) => PerRole.All.Single(seat => ReferenceEquals(p.Member(seat), member));
}
