using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top.P6Gauntlet;
using Dalamud.Plugin.Internal.Types.Manifest;

namespace AnoMech.Tests;

// The main window's Start, refused with its reason as the button's tooltip.
public class RunControllerTests
{
    // Settings the scenario can't run with refuse Start before anything zones in: the P6 Gauntlet with "Resolve your own
    // actions" off. ScenarioSession would refuse the run only once the party stood in the arena.
    [Test]
    public void StartIsRefusedWhileTheScenariosSettingsConflict()
    {
        var fake = FakeGame.Install();
        fake.UserActions.Enabled = false;
        var debugDriver = DebugBotControl.Enabled;
        DebugBotControl.Enabled = false;
        try
        {
            var selection = new ScenarioSelection(new TopP6GauntletScenario(), 0, 0, null, null);

            Assert.That(new RunController(null!, null!).StartRefusal(selection, solo: false), Is.EqualTo(TopP6GauntletScenario.ResolveYourOwnActionsIsOff));
        }
        finally
        {
            DebugBotControl.Enabled = debugDriver;
        }
    }

    // AnoMech's reason comes first, whatever else is in the way: it is the one to fix before anything else matters.
    [Test]
    public void StartIsRefusedWhileAnoMechIsLoaded()
    {
        FakeGame.Install();
        var presence = new AnoMechPresence();
        presence.Update([new InstalledPlugin("AnoMech", true)]);
        DalamudServices.Install(nameof(Plugin.AnoMechPresence), presence);
        try
        {
            var selection = new ScenarioSelection(new TopP6GauntletScenario(), 0, 0, null, null);

            Assert.That(new RunController(null!, null!).StartRefusal(selection, solo: false), Is.EqualTo(AnoMechPresence.LoadedRefusal));
            Assert.That(new RunController(null!, null!).StartRefusal(null, solo: false), Is.EqualTo(AnoMechPresence.LoadedRefusal));
        }
        finally
        {
            DalamudServices.Install(nameof(Plugin.AnoMechPresence), new AnoMechPresence());
        }
    }

    // An install from elsewhere than NoirMech's repository is refused ahead of every reason but AnoMech's.
    [Test]
    public void StartIsRefusedFromAnInstallOfAnotherAddressAfterAnoMech()
    {
        var fake = FakeGame.Install();
        fake.UserActions.Enabled = false;
        var debugDriver = DebugBotControl.Enabled;
        DebugBotControl.Enabled = false;
        try
        {
            var selection = new ScenarioSelection(new TopP6GauntletScenario(), 0, 0, null, null);
            string? Refusal() => new RunController(null!, null!).StartRefusal(selection, solo: false);

            Assert.That(Refusal(), Is.EqualTo(TopP6GauntletScenario.ResolveYourOwnActionsIsOff));

            DalamudServices.Install(nameof(Plugin.InstallSource), new InstallSource("https://example.com/repo.json"));

            Assert.That(Refusal(), Is.EqualTo(InstallSource.MovedRefusal));
            Assert.That(new RunController(null!, null!).StartRefusal(null, solo: false), Is.EqualTo(InstallSource.MovedRefusal));

            var presence = new AnoMechPresence();
            presence.Update([new InstalledPlugin("AnoMech", true)]);
            DalamudServices.Install(nameof(Plugin.AnoMechPresence), presence);

            Assert.That(Refusal(), Is.EqualTo(AnoMechPresence.LoadedRefusal));
        }
        finally
        {
            DebugBotControl.Enabled = debugDriver;
            DalamudServices.Install(nameof(Plugin.InstallSource), InstallSource.Unread);
            DalamudServices.Install(nameof(Plugin.AnoMechPresence), new AnoMechPresence());
        }
    }

    // A dev build, the test harness's, or an install from the current address: Start goes on to its own reasons.
    [TestCase(SpecialPluginSource.DevPlugin)]
    [TestCase(InstallSource.CurrentRepository)]
    public void StartFromTheCurrentAddressGoesOnToItsOwnReasons(string source)
    {
        FakeGame.Install();
        DalamudServices.Install(nameof(Plugin.InstallSource), new InstallSource(source));
        try
        {
            Assert.That(new RunController(null!, null!).StartRefusal(null, solo: false), Is.EqualTo("No scenario selected."));
        }
        finally
        {
            DalamudServices.Install(nameof(Plugin.InstallSource), InstallSource.Unread);
        }
    }
}
