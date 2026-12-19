using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P5RunDynamis;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Tests;

// The whole of P5 as one run, on the phase's clock from Omega-M's arrival: Delta, Sigma and Omega on one Omega, with the
// Solar Rays and swings between them. A run from the start begins at 13.38 on that clock, so a time below is the
// phase's less 13.38 for a whole run, and less the part's FightClock for a later start.
//
//   phase  run    the strat and the fight
//   19.59   6.21  Solar Ray 1 on the main tank (both tanks either side of the party's line)
//   25.0   11.62  the off tank's Provoke, for the second hit (27.73)
//   34.18  20.80  Delta
//  100.5   87.12  the off tank under Solar Ray 2 (101.48), its invulnerability at 103.5 for both hits
//  114.28 100.90  Sigma
//  187.3  173.92  the main tank's Provoke, its invulnerability at 192.5 for Solar Ray 3 (190.85)
//  206.32 192.94  Omega
//  274.07 260.69  Solar Ray 4 on the main tank, the off tank's Provoke at 279.5 for the second hit (282.21)
public class TopP5RunDynamisTests
{
    private const float WholeRunStarts = 13.38f;
    private const uint SolarRayFirst = ActionId.SolarRay;
    private const uint SolarRaySecond = ActionId.SolarRay_81AD;
    private const uint HallowedGround = 30;
    private const uint Holmgang = 43;

    private static readonly Vector2 OffTankForTheFirstRay = new(4.5f, -4f);
    private static readonly Vector2 OffTankUnderTheSecondRay = new(0f, -5.7f);

    private static float Run(float phase) => phase - WholeRunStarts;

    [Test]
    public void OneOmegaPlaysTheWholePhase()
    {
        var run = Play(null, Random.Shared.Next());

        Assert.That(run.Rows.Count(r => r["kind"] == "spawn" && r["id"] == $"{BNpcBaseId.OmegaMDynamis}"), Is.EqualTo(1));
    }

    // The first hit leaves its tank vulnerable, so the second goes at the other tank unless the first takes both under
    // its invulnerability: the off tank both of the second, the main tank both of the third. Each finds its tank alone.
    [Test]
    public void EachSolarRayGoesAtTheTanksTheStratHandsOmegaTo()
    {
        var run = Play(null, Random.Shared.Next());
        var hits = run.Rows.Where(r => r["kind"] == "ability" && (r["id"] == $"{SolarRayFirst}" || r["id"] == $"{SolarRaySecond}"))
            .OrderBy(Time).ToList();
        var shown = string.Join(", ", hits.Select(h => $"{h["id"]}@{Time(h):F2} -> {Seat(run, h["target"])} {h["detail"]}"));

        Assert.Multiple(() =>
        {
            Assert.That(hits.Select(h => Seat(run, h["target"])),
                Is.EqualTo(new[] { MainTank, OffTank, OffTank, OffTank, MainTank, MainTank, MainTank, OffTank }), shown);
            Assert.That(hits.Where(h => h["id"] == $"{SolarRaySecond}").Select(Time),
                Is.EqualTo(TopP5RunDynamisScenario.SolarRays.Select(r => Run(r + TopP5RunDynamisScenario.SecondRayAfter))).Within(0.05f), shown);
            Assert.That(hits.Select(h => h["detail"]), Has.All.StartWith("hits=1 "), shown);
        });
    }

    // Sigma deals its Dynamis to the six Delta left one on, and Omega its second stacks to the four Sigma left two on, so
    // neither hands out a stack the fight wouldn't.
    [Test]
    public void EachPartCarriesOnTheDynamisThePartBeforeLeft()
    {
        var run = Play(null, Random.Shared.Next());
        var beforeSigma = run.Stacks[Run(114.2f)];
        var afterSigma = run.Stacks[Run(114.4f)];
        var beforeOmega = run.Stacks[Run(206.2f)];
        var afterOmega = run.Stacks[Run(206.4f)];

        Assert.Multiple(() =>
        {
            Assert.That(beforeSigma.Values.Count(s => s >= 1), Is.EqualTo(6), Show(beforeSigma));
            Assert.That(afterSigma, Is.EquivalentTo(beforeSigma), Show(afterSigma));
            Assert.That(beforeOmega.Values.Count(s => s == 2), Is.EqualTo(4), Show(beforeOmega));
            Assert.That(afterOmega.Where(s => s.Value == 2).Select(s => s.Key), Is.EquivalentTo(beforeOmega.Where(s => s.Value == 2).Select(s => s.Key)), Show(afterOmega));
            Assert.That(afterOmega.Values, Has.All.GreaterThanOrEqualTo(1), Show(afterOmega));
        });
    }

    // Given the Dynamis the part before left, a later start deals its part as a whole run does.
    [TestCase(TopP5RunDynamisPart.Sigma, 114.28f, 114.2f)]
    [TestCase(TopP5RunDynamisPart.Omega, 206.32f, 206.2f)]
    public void ALaterStartRollsItsPartAsAWholeRunDoes(TopP5RunDynamisPart part, float pieceStarts, float carriedAt)
    {
        var seed = Random.Shared.Next();
        var whole = Play(null, seed);
        var carried = whole.Stacks[Run(carriedAt)];
        var later = Play(part, seed, o =>
        {
            if (part == TopP5RunDynamisPart.Sigma) o.DynamisPin = carried.Where(s => s.Value >= 1).Select(s => s.Key).ToList();
            else o.DoubleDynamisPin = carried.Where(s => s.Value == 2).Select(s => s.Key).ToList();
        });
        var laterStarts = TopP5RunDynamisParts.FightClock(part);

        var dealt = Gained(later, pieceStarts - laterStarts, pieceStarts - laterStarts + 20f);
        Assert.That(dealt, Is.Not.Empty);
        Assert.That(dealt, Is.EquivalentTo(Gained(whole, Run(pieceStarts), Run(pieceStarts) + 20f)), $"seed {seed}");
    }

    // A later start opens on the tank the next ray goes at: Omega-M on the off tank for Sigma, Omega-F on the main tank
    // for Omega, its first Solar Ray 2 s in.
    [TestCase(TopP5RunDynamisPart.Sigma, OffTank)]
    [TestCase(TopP5RunDynamisPart.Omega, MainTank)]
    public void ALaterStartOpensOnTheTankTheNextRayGoesAt(TopP5RunDynamisPart part, PartyRole tank)
    {
        var run = Play(part, Random.Shared.Next());
        var rays = run.Rows.Where(r => r["kind"] == "cast" && r["id"] == $"{SolarRayFirst}").ToList();

        Assert.Multiple(() =>
        {
            Assert.That(run.Rows.Count(r => r["kind"] == "spawn" && r["id"] == $"{BNpcBaseId.OmegaMDynamis}"), Is.EqualTo(1));
            Assert.That(rays.Select(Time).First(), Is.EqualTo(2.0f).Within(0.05f));
            Assert.That(Seat(run, rays[0]["target"]), Is.EqualTo(tank));
        });
    }

    // ---- what the rays punish

    // An off tank that holds its spot but never Provokes leaves the second hit on the main tank, still vulnerable.
    [Test]
    public void AnOffTankThatNeverProvokesLeavesTheSecondHitOnTheVulnerableMainTank()
        => NegativeRun.Negative<TopP5RunDynamisScenario>(OffTank)
            .TeleportAt(Run(23.0f), to: OffTankForTheFirstRay)
            .ShouldKill(SolarRaySecond, MainTank);

    [Test]
    public void AnOffTankWithoutItsInvulnerabilityDiesToTheSecondRaysSecondHit()
        => NegativeRun.Negative<TopP5RunDynamisScenario>(OffTank)
            .TeleportAt(Run(100.0f), to: OffTankUnderTheSecondRay)
            .ShouldKill(SolarRaySecond, OffTank);

    [Test]
    public void ANonTankInASolarRayDies()
        => NegativeRun.Negative<TopP5RunDynamisScenario>(RegenHealer)
            .TeleportAt(Run(100.0f), to: OffTankUnderTheSecondRay + new Vector2(0f, 0.8f))
            .ShouldKill(SolarRayFirst, RegenHealer);

    // The human's own invulnerability counts with "Resolve your own actions" on, through its JobActions row, and off,
    // heard as it is pressed.
    [TestCase(false)]
    [TestCase(true)]
    public void AnOffTankThatPressesItsInvulnerabilityTakesBothHits(bool resolveOwnActions)
    {
        var run = ScenarioRun.Execute(typeof(TopP5RunDynamisScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            StopAt = Run(113.0f),
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = resolveOwnActions,
            Takeovers = [new Takeover(Run(100.0f), OffTankUnderTheSecondRay)],
            Probe = p => { if (p.Crossed(Run(103.5f))) TopP6HumanMitigation.PressNow(p.World, [HallowedGround]); },
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void AMainTankThatPressesItsInvulnerabilityTakesTheThirdRay()
    {
        var run = ScenarioRun.Execute(typeof(TopP5RunDynamisScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 14.0f,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((TopP5RunDynamisStateOverrides)o).StartFrom = TopP5RunDynamisPart.Omega,
            Takeovers = [new Takeover(1.0f, new Vector2(-2.1f, -5.08f))],
            Probe = p => { if (p.Crossed(3.0f)) TopP6HumanMitigation.PressNow(p.World, [Holmgang]); },
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void AMainTankWithoutItsInvulnerabilityDiesToTheThirdRaysSecondHit()
        => NegativeRun.Negative<TopP5RunDynamisScenario>(MainTank)
            .Overrides<TopP5RunDynamisStateOverrides>(o => o.StartFrom = TopP5RunDynamisPart.Omega)
            .TeleportAt(1.0f, to: new Vector2(-2.1f, -5.08f))
            .ShouldKill(SolarRaySecond, MainTank);

    private sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats,
        SortedDictionary<float, Dictionary<PartyRole, int>> Stacks);

    // The Dynamis every seat carries, read at each of `StackReads` the run passes.
    private static readonly float[] StackReads = [Run(114.2f), Run(114.4f), Run(206.2f), Run(206.4f)];

    private static Played Play(TopP5RunDynamisPart? part, int seed, Action<TopP5RunDynamisStateOverrides>? set = null)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var stacks = new SortedDictionary<float, Dictionary<PartyRole, int>>();
        var run = ScenarioRun.Execute(typeof(TopP5RunDynamisScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = overrides =>
            {
                var o = (TopP5RunDynamisStateOverrides)overrides;
                o.StartFrom = part;
                set?.Invoke(o);
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                foreach (var role in PerRole.All)
                    if (p.World.Party.Get(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                if (part is not null) return;
                foreach (var at in StackReads.Where(p.Crossed))
                    stacks[at] = PerRole.All.ToDictionary(role => role, role => p.World.Party.Get(role) is { } m ? TopDynamis.Of(m) : 0);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return new Played(timeline!.Rows, seats, stacks);
    }

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static PartyRole? Seat(Played run, string target) => run.Seats.TryGetValue(target, out var role) ? role : null;

    private static string Show(Dictionary<PartyRole, int> stacks) => string.Join(", ", stacks.Select(s => $"{s.Key} {s.Value}"));

    private static string[] Gained(Played run, float from, float until)
        => run.Rows.Where(r => r["kind"] == "status_gain" && Time(r) >= from && Time(r) < until && r["id"] != $"{StatusId.QuickeningDynamis}")
            .Select(r => $"{r["actor_name"]}: {r["id"]}").ToArray();
}
