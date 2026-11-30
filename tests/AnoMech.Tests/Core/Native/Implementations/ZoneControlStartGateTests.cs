using System.Reflection;
using AnoMech.Core.Native.Implementations;
using Dalamud.Plugin.Services;

namespace AnoMech.Tests;

// ZoneControl's start gate, which every zone-in and start asks, and the debug send hold's: NoirMech's own reasons come
// first, AnoMech's ahead of an install from elsewhere than NoirMech's repository. Past them both read the game, which
// headless says nobody is logged in.
public class ZoneControlStartGateTests
{
    [SetUp]
    public void LogOut() => DalamudServices.Install(nameof(Plugin.ClientState), DispatchProxy.Create<IClientState, DalamudServices.NullService>());

    [TearDown]
    public void Restore()
    {
        DalamudServices.Install(nameof(Plugin.ClientState), null!);
        DalamudServices.Install(nameof(Plugin.AnoMechPresence), new AnoMechPresence());
        DalamudServices.Install(nameof(Plugin.InstallSource), InstallSource.Unread);
    }

    private static string? HoldBlockedReason()
        => (string?)typeof(ZoneControl).GetMethod("HoldBlockedReason", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, null);

    private static void InstallFromElsewhere()
        => DalamudServices.Install(nameof(Plugin.InstallSource), new InstallSource("https://example.com/repo.json"));

    private static void LoadAnoMech()
    {
        var presence = new AnoMechPresence();
        presence.Update([new InstalledPlugin("AnoMech", true)]);
        DalamudServices.Install(nameof(Plugin.AnoMechPresence), presence);
    }

    [Test]
    public void AnInstallOfAnotherAddressBarsEveryStartAndTheHold()
    {
        InstallFromElsewhere();

        Assert.That(ZoneControl.StartBlockedReason(out var settling), Is.EqualTo(InstallSource.MovedStartBlock));
        Assert.That(settling, Is.Null, "nothing to wait out");
        Assert.That(HoldBlockedReason(), Is.EqualTo(InstallSource.MovedStartBlock));
    }

    [Test]
    public void AnoMechBarsEveryStartAndTheHold()
    {
        LoadAnoMech();

        Assert.That(ZoneControl.StartBlockedReason(out var settling), Is.EqualTo(AnoMechPresence.LoadedStartBlock));
        Assert.That(settling, Is.Null, "nothing to wait out");
        Assert.That(HoldBlockedReason(), Is.EqualTo(AnoMechPresence.LoadedStartBlock));
    }

    [Test]
    public void AnoMechsReasonComesFirst()
    {
        InstallFromElsewhere();
        LoadAnoMech();

        Assert.That(ZoneControl.StartBlockedReason(out _), Is.EqualTo(AnoMechPresence.LoadedStartBlock));
        Assert.That(HoldBlockedReason(), Is.EqualTo(AnoMechPresence.LoadedStartBlock));
    }

    // The test harness's install, a dev build's, and one from the current address.
    [Test]
    public void WithNeitherBothGoOnToTheGame()
    {
        Assert.That(ZoneControl.StartBlockedReason(out _), Is.EqualTo("not logged in"));
        Assert.That(HoldBlockedReason(), Is.EqualTo("no local player"));

        DalamudServices.Install(nameof(Plugin.InstallSource), new InstallSource(InstallSource.CurrentRepository));

        Assert.That(ZoneControl.StartBlockedReason(out _), Is.EqualTo("not logged in"));
        Assert.That(HoldBlockedReason(), Is.EqualTo("no local player"));
    }
}
