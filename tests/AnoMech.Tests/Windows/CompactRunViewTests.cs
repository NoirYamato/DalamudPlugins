using System.Numerics;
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

    private static readonly Vector2 WholeSpot = new(400f, 300f);
    private static readonly Vector2 RowSpot = new(900f, 60f);

    [Test]
    public void TheRowGoesToItsOwnSpotAndTheWholeWindowBackToItsOwn()
    {
        var view = new CompactRunView(RowSpot);
        view.Seen(WholeSpot);
        Assert.That(view.TakeMove(), Is.Null);

        view.Track(runActive: true, runJustActive: true, run: firstRun, autoCollapse: true);
        Assert.That(view.TakeMove(), Is.EqualTo(RowSpot));
        Assert.That(view.TakeMove(), Is.Null, "once");
        view.Seen(RowSpot);
        var dragged = new Vector2(950f, 80f);
        view.Seen(dragged);

        view.Track(runActive: false, runJustActive: false, run: firstRun, autoCollapse: true);
        Assert.That(view.TakeMove(), Is.EqualTo(WholeSpot));
        Assert.That(view.RowSpot, Is.EqualTo(dragged));

        view.Seen(WholeSpot);
        view.Track(runActive: true, runJustActive: true, run: secondRun, autoCollapse: true);
        Assert.That(view.TakeMove(), Is.EqualTo(dragged));
    }

    [Test]
    public void TheFirstRowStandsWhereTheWholeWindowStood()
    {
        var view = new CompactRunView();
        view.Seen(WholeSpot);
        view.Track(runActive: true, runJustActive: true, run: firstRun, autoCollapse: true);
        Assert.That(view.TakeMove(), Is.Null);

        view.Seen(WholeSpot);
        Assert.That(view.RowSpot, Is.EqualTo(WholeSpot));
        view.Seen(RowSpot);
        view.Track(runActive: false, runJustActive: false, run: firstRun, autoCollapse: true);
        Assert.That(view.TakeMove(), Is.EqualTo(WholeSpot));
        Assert.That(view.RowSpot, Is.EqualTo(RowSpot));
    }

    [Test]
    public void TheChevronAndTheTitleBarToggleMoveTheWindowToo()
    {
        var view = new CompactRunView(RowSpot);
        view.Seen(WholeSpot);
        view.Track(runActive: true, runJustActive: true, run: firstRun, autoCollapse: true);
        view.TakeMove();
        view.Seen(RowSpot);

        view.Toggle();
        Assert.That(view.TakeMove(), Is.EqualTo(WholeSpot));
        view.Seen(WholeSpot);
        view.Toggle();
        Assert.That(view.TakeMove(), Is.EqualTo(RowSpot));
        view.Seen(RowSpot);

        view.SettingChanged(autoCollapse: false, runActive: true);
        Assert.That(view.TakeMove(), Is.EqualTo(WholeSpot));
        view.SettingChanged(autoCollapse: false, runActive: true);
        Assert.That(view.TakeMove(), Is.Null, "no change, no move");
    }
}
