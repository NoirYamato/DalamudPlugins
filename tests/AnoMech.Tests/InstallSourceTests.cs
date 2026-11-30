using System.Reflection;
using Dalamud.Plugin.Internal.Types.Manifest;
using Dalamud.Plugin.Services;

namespace AnoMech.Tests;

// Where Dalamud installed NoirMech from: its repository's current address, on any branch or file, or a dev build plays,
// and anything else is moved.
public class InstallSourceTests
{
    [TestCase(InstallSource.CurrentRepository)]
    [TestCase("https://raw.githubusercontent.com/noiryamato/dalamudplugins/main/repo.json")]
    [TestCase("HTTPS://RAW.GITHUBUSERCONTENT.COM/NOIRYAMATO/DALAMUDPLUGINS/MAIN/REPO.JSON")]
    [TestCase("https://raw.githubusercontent.com/NoirYamato/DalamudPlugins/testing/repo.json")]
    [TestCase("https://raw.githubusercontent.com/NoirYamato/DalamudPlugins/refs/heads/main/repo.json")]
    [TestCase("https://raw.githubusercontent.com/NoirYamato/DalamudPlugins/main/plugins/NoirMech/repo.json")]
    [TestCase("http://raw.githubusercontent.com/NoirYamato/DalamudPlugins/main/repo.json")]
    [TestCase("https://github.com/NoirYamato/DalamudPlugins/raw/main/repo.json")]
    [TestCase("https://github.com/NoirYamato/DalamudPlugins/blob/main/repo.json?raw=true")]
    [TestCase("https://github.com/noiryamato/DALAMUDPLUGINS/raw/refs/heads/main/repo.json")]
    [TestCase(SpecialPluginSource.DevPlugin)]
    public void TheCurrentRepositoryAndADevBuildPlay(string source)
    {
        var install = new InstallSource(source);

        Assert.That(install.Moved, Is.False);
        Assert.That(install.Refusal, Is.Null);
        Assert.That(install.StartBlock, Is.Null);
    }

    [TestCase(SpecialPluginSource.MainRepo)]
    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("raw.githubusercontent.com/NoirYamato/DalamudPlugins/main/repo.json")]
    [TestCase("ftp://raw.githubusercontent.com/NoirYamato/DalamudPlugins/main/repo.json")]
    [TestCase("https://example.com/NoirYamato/DalamudPlugins/main/repo.json")]
    [TestCase("https://gitlab.com/NoirYamato/DalamudPlugins/-/raw/main/repo.json")]
    [TestCase("https://raw.githubusercontent.com.example.com/NoirYamato/DalamudPlugins/main/repo.json")]
    [TestCase("https://example.com/raw.githubusercontent.com/NoirYamato/DalamudPlugins/main/repo.json")]
    [TestCase("https://raw.githubusercontent.com/SomeoneElse/DalamudPlugins/main/repo.json")]
    [TestCase("https://github.com/SomeoneElse/DalamudPlugins/raw/main/repo.json")]
    [TestCase("https://raw.githubusercontent.com/NoirYamatoX/DalamudPlugins/main/repo.json")]
    [TestCase("https://raw.githubusercontent.com/XNoirYamato/DalamudPlugins/main/repo.json")]
    [TestCase("https://raw.githubusercontent.com/NoirYamato/DalamudPluginsX/main/repo.json")]
    [TestCase("https://raw.githubusercontent.com/NoirYamato/OtherPlugins/main/repo.json")]
    [TestCase("https://raw.githubusercontent.com/NoirYamato/DalamudPlugins/../SomeoneElse/main/repo.json")]
    [TestCase("https://github.com/NoirYamato/DalamudPlugins")]
    public void AnythingElseIsMoved(string? source)
    {
        var install = new InstallSource(source);

        Assert.That(install.Moved, Is.True);
        Assert.That(install.Refusal, Is.EqualTo(InstallSource.MovedRefusal));
        Assert.That(install.StartBlock, Is.EqualTo(InstallSource.MovedStartBlock));
    }

    // Plugin reads it once, as it loads: a moved install hears why in chat then, and a refused Start says nothing more.
    [Test]
    public void AnInstallOfAnotherAddressSaysWhyInChatOnceAsItLoads()
    {
        var chat = ChatLog.Create();
        DalamudServices.Install(nameof(Plugin.ChatGui), chat);
        try
        {
            DalamudServices.Install(nameof(Plugin.InstallSource), InstallSource.ReadAtLoad("https://example.com/repo.json"));
            var runs = new RunController(null!, null!);
            for (var press = 0; press < 3; press++) runs.Start(null, solo: false);

            Assert.That(Plugin.InstallSource.Moved, Is.True);
            Assert.That(chat.Lines, Is.EqualTo(new[] { $"[{Plugin.DisplayName}] {InstallSource.MovedRefusal}" }));
        }
        finally
        {
            DalamudServices.Install(nameof(Plugin.InstallSource), InstallSource.Unread);
            DalamudServices.Install(nameof(Plugin.ChatGui), DispatchProxy.Create<IChatGui, DalamudServices.NullService>());
        }
    }

    [Test]
    public void TheCurrentAddressAndADevBuildSayNothingAsTheyLoad()
    {
        var chat = ChatLog.Create();
        DalamudServices.Install(nameof(Plugin.ChatGui), chat);
        try
        {
            Assert.That(InstallSource.ReadAtLoad(InstallSource.CurrentRepository).Moved, Is.False);
            Assert.That(InstallSource.ReadAtLoad(SpecialPluginSource.DevPlugin).Moved, Is.False);
            Assert.That(chat.Lines, Is.Empty);
        }
        finally
        {
            DalamudServices.Install(nameof(Plugin.ChatGui), DispatchProxy.Create<IChatGui, DalamudServices.NullService>());
        }
    }

    // No test loads Plugin, so every test plays as a dev build does and none has to say where it was installed from.
    [Test]
    public void TheTestHarnessReadsAsAnAllowedInstall()
    {
        Assert.That(InstallSource.Unread.Moved, Is.False);
        Assert.That(Plugin.InstallSource.Moved, Is.False);
        Assert.That(Plugin.InstallSource.Refusal, Is.Null);
        Assert.That(Plugin.InstallSource.StartBlock, Is.Null);
    }

    // Both name the address README.md gives, and the refusal names each step of the move.
    [Test]
    public void TheReasonsNameTheCurrentAddressAndWhatToDo()
    {
        var readme = File.ReadAllText(Path.Combine(PluginDisplayNameTests.RepoRoot(), "README.md"));

        Assert.That(readme, Does.Contain($"`{InstallSource.CurrentRepository}`"));
        Assert.That(InstallSource.MovedStartBlock, Does.Contain(InstallSource.CurrentRepository));
        Assert.That(InstallSource.MovedRefusal, Does.Contain($"Remove {Plugin.DisplayName} in /xlplugins")
            .And.Contain("remove the old repository address from /xlsettings > Experimental > Custom Plugin Repositories")
            .And.Contain("restart the game")
            .And.Contain($"add {InstallSource.CurrentRepository} there and install {Plugin.DisplayName} again."));
    }
}
