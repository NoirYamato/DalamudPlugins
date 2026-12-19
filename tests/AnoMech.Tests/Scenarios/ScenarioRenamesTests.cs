using AnoMech.Scenarios;

namespace AnoMech.Tests;

public class ScenarioRenamesTests
{
    private static readonly HashSet<string> OnTheMenu = ScenarioCatalog.Create().Scenarios.Select(s => s.FullName()).ToHashSet();

    [Test]
    public void EveryOldNameNowNamesAnEntryOnTheMenuAndIsNoLongerOneItself()
    {
        Assert.Multiple(() =>
        {
            foreach (var (from, to) in ScenarioRenames.Renamed.Concat(ScenarioRenames.FoldedInto))
            {
                Assert.That(OnTheMenu, Does.Contain(to), from);
                Assert.That(OnTheMenu, Does.Not.Contain(from), from);
            }
        });
    }

    [Test]
    public void APickOnTheMenuAndAnEmptyOneAreLeftAlone()
    {
        Assert.Multiple(() =>
        {
            foreach (var name in OnTheMenu) Assert.That(ScenarioRenames.Pick(name), Is.EqualTo(name));
            Assert.That(ScenarioRenames.Pick(""), Is.Empty);
        });
    }

    [Test]
    public void OnlyARenamedEntrysSetupMoves()
    {
        var kept = new Dictionary<string, int>
        {
            ["The Omega Protocol — P6 Gauntlet"] = 1,
            ["The Omega Protocol — P3 Hello World"] = 2,
        };

        Assert.That(ScenarioRenames.MoveKeptSetups(kept), Is.True);
        Assert.That(kept, Is.EquivalentTo(new Dictionary<string, int>
        {
            ["The Omega Protocol — P6 Alpha Omega"] = 1,
            ["The Omega Protocol — P3 Hello World"] = 2,
        }));
        Assert.That(ScenarioRenames.MoveKeptSetups(kept), Is.False);
    }
}
