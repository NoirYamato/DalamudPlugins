using MitCue.Core.Reminders;
using MitCue.Runtime;
using MitCue.UI;
using MitCue.UI.Kit;

namespace MitCue.PluginTests;

/// <summary>The words the overlay shows for a row; what is shown when is OverlayModelTests' and Core's business.</summary>
public class OverlayTextTests
{
    private static OverlayRow Row(ReminderState state = ReminderState.Upcoming, double seconds = 5, double? readyIn = null, bool missing = false, bool other = false, bool early = false, string? resource = null) => new()
    {
        Labels = new ReminderLabels { Name = "Temperance", Mechanic = "Cosmo Memory", TargetAndNote = "on MT", Tag = "H2", Resource = resource },
        State = state,
        Seconds = seconds,
        ReadyIn = readyIn,
        MissingResources = missing,
        IsOther = other,
        UsedEarly = early,
    };

    [Theory]
    [InlineData(4.24, "4.2 s")]
    [InlineData(0, "0.0 s")]
    [InlineData(-3, "0.0 s")]
    [InlineData(12.4, "12 s")]
    public void CountsDownInTenthsAtTheEnd(double seconds, string expected) => Assert.Equal(expected, OverlayWindow.Countdown(Row(seconds: seconds)));

    [Fact]
    public void SaysNowWhenDue() => Assert.Equal("Now", OverlayWindow.Countdown(Row(ReminderState.Due, 1.2)));

    [Fact]
    public void EveryEndHasItsOwnWord()
    {
        Assert.Equal((Tone.Success, "Done", Icon.Check), OverlayWindow.Outcome(Row(ReminderState.Done)));
        Assert.Equal((Tone.Success, "Done early", Icon.Check), OverlayWindow.Outcome(Row(ReminderState.Done, early: true)));
        Assert.Equal((Tone.Danger, "Missed", Icon.Alert), OverlayWindow.Outcome(Row(ReminderState.Missed)));
        Assert.Equal((Tone.Neutral, "Skipped", Icon.Dash), OverlayWindow.Outcome(Row(ReminderState.Skipped)));
        Assert.Equal((Tone.Neutral, "Passed", Icon.Dash), OverlayWindow.Outcome(Row(ReminderState.Passed)));
    }

    [Fact]
    public void WarnsOnlyAboutOwnCallsThatAreStillToCome()
    {
        var cfg = new Configuration();
        Assert.Null(OverlayWindow.WarningText(cfg, Row()));
        Assert.Equal("Ready in 4 s", OverlayWindow.WarningText(cfg, Row(readyIn: 3.2)));
        Assert.Equal("Ready in 4 s", OverlayWindow.WarningText(cfg, Row(ReminderState.Due, readyIn: 3.2)));
        Assert.Equal("No Lily", OverlayWindow.WarningText(cfg, Row(missing: true, resource: "Lily")));
        Assert.Equal("No resource", OverlayWindow.WarningText(cfg, Row(missing: true)));
        Assert.Null(OverlayWindow.WarningText(cfg, Row(ReminderState.Done, readyIn: 3.2)));
        Assert.Null(OverlayWindow.WarningText(cfg, Row(readyIn: 3.2, other: true)));
        Assert.Null(OverlayWindow.WarningText(new Configuration { ShowCooldownWarnings = false }, Row(readyIn: 3.2)));
    }

    [Fact]
    public void TheSecondLineFollowsTheColumns()
    {
        var labels = Row().Labels;
        Assert.Equal("Cosmo Memory · on MT", OverlayWindow.DetailText(new Configuration(), labels));
        Assert.Equal("Cosmo Memory", OverlayWindow.DetailText(new Configuration { ShowTargetAndNotes = false }, labels));
        Assert.Equal("on MT", OverlayWindow.DetailText(new Configuration { ShowMechanic = false }, labels));
        Assert.Null(OverlayWindow.DetailText(new Configuration { ShowMechanic = false, ShowTargetAndNotes = false }, labels));
    }

    [Fact]
    public void SomeoneElsesCallNamesTheirColumn()
    {
        Assert.Equal("H2 · Temperance", OverlayWindow.NameText(Row(other: true)));
        Assert.Equal("Temperance", OverlayWindow.NameText(Row()));
    }

    /// <summary>
    /// A position saved with the lower rows of 0.1.0.10: moved up only as far as the overlay needs, and not at all when it
    /// fits.
    /// </summary>
    [Theory]
    [InlineData(300, 300)]      // fits
    [InlineData(792, 792)]      // ends at the bottom edge
    [InlineData(900, 792)]
    [InlineData(1079, 792)]
    [InlineData(1200, 792)]     // saved on a larger screen
    [InlineData(-20, -20)]      // its edge is above the screen, its last row is not below it
    public void FitTop_KeepsTheLastRowOnTheScreen(float top, float expected) =>
        Assert.Equal(expected, OverlayWindow.FitTop(top, 288, 1080));

    [Fact]
    public void FitTop_StartsAtTheTopWhenTheScreenIsTooLow() =>
        Assert.Equal(0, OverlayWindow.FitTop(100, 700, 600));
}
