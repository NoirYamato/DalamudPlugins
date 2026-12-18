using AnoMech.Windows;

namespace AnoMech.Tests.Windows;

public class CompactRunViewTests
{
    private readonly object firstRun = new();
    private readonly object secondRun = new();

    [Test]
    public void ARunStartedWithAutoCollapseShowsOnlyTheButtonsUntilItStops()
    {
        var view = new CompactRunView();
        view.Track(runActive: false, runJustActive: false, run: null, autoCollapse: true);
        Assert.That(view.On, Is.False);

        view.Track(runActive: true, runJustActive: true, run: firstRun, autoCollapse: true);
        Assert.That(view.On, Is.True);
        view.Track(runActive: true, runJustActive: false, run: firstRun, autoCollapse: true);
        Assert.That(view.On, Is.True, "a frozen or cleared run still stands");

        view.Track(runActive: false, runJustActive: false, run: firstRun, autoCollapse: true);
        Assert.That(view.On, Is.False, "stopped or left");
    }

    [Test]
    public void WithAutoCollapseOffTheWholeWindowStays()
    {
        var view = new CompactRunView();
        view.Track(runActive: true, runJustActive: true, run: firstRun, autoCollapse: false);
        view.Track(runActive: true, runJustActive: false, run: secondRun, autoCollapse: false);
        Assert.That(view.On, Is.False);
    }

    [Test]
    public void ARestartOfAStandingRunShowsOnlyTheButtonsAgain()
    {
        var view = new CompactRunView();
        view.Track(runActive: true, runJustActive: true, run: firstRun, autoCollapse: true);
        view.Toggle();
        view.Track(runActive: true, runJustActive: false, run: firstRun, autoCollapse: true);
        Assert.That(view.On, Is.False, "the whole window, asked for mid-run");

        view.Track(runActive: true, runJustActive: false, run: secondRun, autoCollapse: true);
        Assert.That(view.On, Is.True);
    }

    [Test]
    public void ASessionsRunCountsFromTheHandshakeBeforeTheGameHasOne()
    {
        var view = new CompactRunView();
        view.Track(runActive: false, runJustActive: false, run: firstRun, autoCollapse: true);
        view.Track(runActive: true, runJustActive: true, run: firstRun, autoCollapse: true);
        Assert.That(view.On, Is.True);
    }

    [Test]
    public void TheTitleBarToggleAppliesAtOnceToAStandingRunOnly()
    {
        var view = new CompactRunView();
        view.SettingChanged(autoCollapse: true, runActive: false);
        Assert.That(view.On, Is.False);

        view.Track(runActive: true, runJustActive: true, run: firstRun, autoCollapse: false);
        view.SettingChanged(autoCollapse: true, runActive: true);
        Assert.That(view.On, Is.True);
        view.SettingChanged(autoCollapse: false, runActive: true);
        Assert.That(view.On, Is.False);
    }
}
