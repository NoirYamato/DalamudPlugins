using System.Globalization;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P3OmegaReconfigured;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopP3Constants;

namespace AnoMech.Tests;

// The whole of P3 as one run: the intermission, then Hello World 36.45 s in, as the clears cast it 36.49 to 36.62 s after
// the phase's start, then the Monitors 105.45 s after that, as Hello World's Critical Error is cast. One Omega plays it,
// and a later start rolls its part as a whole run does.
public class TopP3OmegaReconfiguredTests
{
    private const float HelloWorldStarts = 36.45f;
    private const float MonitorsStart = HelloWorldStarts + 105.45f;

    // The clears' swings: Hello World's first four on its bar, the Monitors' three on Critical Error's; none before.
    private static readonly float[] HelloWorldOpening = [8.17f, 11.20f, 14.22f, 17.26f];
    private static readonly float[] MonitorsSwings = [9.54f, 12.57f, 15.60f];

    [Test]
    public void OneOmegaCastsEachPartsOpeningAtItsTime()
    {
        var run = Play(null, Random.Shared.Next());

        Assert.Multiple(() =>
        {
            Assert.That(run.Rows.Count(r => r["kind"] == "spawn" && r["id"] == $"{OmegaP3}"), Is.EqualTo(1), "Omegas spawned");
            Assert.That(CastsAt(run, P3ActionId.HelloWorld), Is.EqualTo(new[] { HelloWorldStarts + 0.1f }).Within(0.05f));
            Assert.That(CastsAt(run, P3ActionId.CriticalError), Is.EqualTo(new[] { HelloWorldStarts + 105.55f }).Within(0.05f));
            Assert.That(CastsAt(run, P3ActionId.OversampledWaveCannonEast).Concat(CastsAt(run, P3ActionId.OversampledWaveCannonWest)),
                Is.EqualTo(new[] { MonitorsStart + 19.4f }).Within(0.05f));
        });
    }

    // East is his right and west his left only then; six clears cast it so.
    [TestCase(null)]
    [TestCase(TopP3OmegaReconfiguredPart.HelloWorld)]
    [TestCase(TopP3OmegaReconfiguredPart.Monitors)]
    public void HeFacesNorthForHisMonitors(TopP3OmegaReconfiguredPart? part)
    {
        var casts = Play(part, Random.Shared.Next()).Rows
            .Where(r => r["kind"] == "cast" && r["id"] is var id && (id == $"{P3ActionId.OversampledWaveCannonEast}" || id == $"{P3ActionId.OversampledWaveCannonWest}")).ToList();

        Assert.That(casts, Has.Count.EqualTo(1));
        Assert.That(MathF.Cos(float.Parse(casts[0]["rot"], CultureInfo.InvariantCulture)), Is.EqualTo(-1f).Within(0.001f));
    }

    [Test]
    public void HeSwingsAtTheMainTankAsTheClearsDoAcrossBothHandovers()
    {
        var run = Play(null, Random.Shared.Next());
        var rows = run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{P3ActionId.AutoAttack}").ToList();
        var swings = rows.Select(Time).ToArray();
        var shown = string.Join(", ", swings.Select(s => s.ToString("F2", CultureInfo.InvariantCulture)));

        Assert.Multiple(() =>
        {
            Assert.That(swings.Take(HelloWorldOpening.Length), Is.EqualTo(HelloWorldOpening.Select(s => HelloWorldStarts + s)).Within(0.1f), shown);
            Assert.That(swings.Where(s => s > MonitorsStart), Is.EqualTo(MonitorsSwings.Select(s => MonitorsStart + s)).Within(0.1f), shown);
            Assert.That(rows.Select(r => r["target"]), Has.All.EqualTo(run.MainTank));
        });
    }

    [TestCase(TopP3OmegaReconfiguredPart.HelloWorld, HelloWorldStarts, 5.0f, 6.5f)]
    [TestCase(TopP3OmegaReconfiguredPart.Monitors, MonitorsStart, 19.3f, 19.6f)]
    public void ALaterStartRollsItsPartAsAWholeRunDoes(TopP3OmegaReconfiguredPart part, float partStarts, float from, float until)
    {
        var seed = Random.Shared.Next();
        var whole = Play(null, seed);
        var later = Play(part, seed);

        Assert.That(Gained(later, from, until), Is.Not.Empty);
        Assert.That(Gained(later, from, until), Is.EquivalentTo(Gained(whole, partStarts + from, partStarts + until)), $"seed {seed}");
    }

    [TestCase(TopP3OmegaReconfiguredPart.HelloWorld)]
    [TestCase(TopP3OmegaReconfiguredPart.Monitors)]
    public void ALaterStartSpawnsItsOwnOmega(TopP3OmegaReconfiguredPart part)
    {
        var run = Play(part, Random.Shared.Next());

        Assert.Multiple(() =>
        {
            Assert.That(run.Rows.Count(r => r["kind"] == "spawn" && r["id"] == $"{OmegaP3}"), Is.EqualTo(1));
            Assert.That(CastsAt(run, part == TopP3OmegaReconfiguredPart.HelloWorld ? P3ActionId.HelloWorld : P3ActionId.CriticalError),
                Is.EqualTo(new[] { 0.1f }).Within(0.05f));
            Assert.That(CastsAt(run, P3ActionId.WaveRepeater), Is.Empty);
        });
    }

    // The purple beams stand from just after Hello World hits until just after Critical Error does.
    [TestCase(null, HelloWorldStarts)]
    [TestCase(TopP3OmegaReconfiguredPart.HelloWorld, 0f)]
    public void TheArenaTurnsForHelloWorldAndBackAfterCriticalError(TopP3OmegaReconfiguredPart? part, float helloWorldStarts)
    {
        var turns = Weathers(Play(part, Random.Shared.Next()));

        Assert.That(turns.Select(t => t.Id), Is.EqualTo(new[] { $"{Weather}", $"{HelloWorldWeather}", $"{Weather}" }));
        Assert.Multiple(() =>
        {
            Assert.That(turns[1].At - (helloWorldStarts + 5.1f), Is.InRange(3.4f, 4f), "after Hello World hits");
            Assert.That(turns[2].At - (helloWorldStarts + 113.55f), Is.InRange(1f, 2.5f), "after Critical Error hits");
        });
    }

    [Test]
    public void AStartFromTheMonitorsKeepsTheOpeningsArena()
        => Assert.That(Weathers(Play(TopP3OmegaReconfiguredPart.Monitors, Random.Shared.Next())).Select(t => t.Id), Is.EqualTo(new[] { $"{Weather}" }));

    // The intermission's helpers leave as Hello World begins, so as many helpers stand then as in a run from Hello World.
    [Test]
    public void TheIntermissionsHelpersLeaveAsHelloWorldBegins()
    {
        var seed = Random.Shared.Next();

        Assert.That(HelpersStanding(Play(null, seed), HelloWorldStarts + 0.5f),
            Is.EqualTo(HelpersStanding(Play(TopP3OmegaReconfiguredPart.HelloWorld, seed), 0.5f)));
    }

    private sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, string MainTank);

    private static Played Play(TopP3OmegaReconfiguredPart? part, int seed)
    {
        SimTimeline? timeline = null;
        var mainTank = "";
        var run = ScenarioRun.Execute(typeof(TopP3OmegaReconfiguredScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = overrides => ((TopP3OmegaReconfiguredStateOverrides)overrides).StartFrom = part,
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                if (mainTank.Length == 0 && p.World.Party.Get(MainTank) is { } tank) mainTank = $"{(ulong)tank.GameObjectId:X8}";
            },
        });
        Assert.That(run.Passed, run.ToString);
        return new Played(timeline!.Rows, mainTank);
    }

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float[] CastsAt(Played run, uint action)
        => run.Rows.Where(r => r["kind"] == "cast" && r["id"] == $"{action}").Select(Time).ToArray();

    private static List<(string Id, float At)> Weathers(Played run)
        => run.Rows.Where(r => r["kind"] == "weather").Select(r => (r["id"], Time(r))).ToList();

    private static string[] Gained(Played run, float from, float until)
        => run.Rows.Where(r => r["kind"] == "status_gain" && Time(r) >= from && Time(r) < until)
            .Select(r => $"{r["actor_name"]}: {r["id"]}").ToArray();

    private static int HelpersStanding(Played run, float at)
    {
        var helpers = run.Rows.Where(r => r["kind"] == "spawn" && r["id"] == $"{OmegaHelper}" && Time(r) <= at).Select(r => r["actor"]).ToHashSet();
        helpers.ExceptWith(run.Rows.Where(r => r["kind"] == "despawn" && Time(r) <= at).Select(r => r["actor"]));
        return helpers.Count;
    }
}
