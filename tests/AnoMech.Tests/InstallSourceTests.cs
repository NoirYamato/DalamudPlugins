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

    private static readonly string SaysWhy = $"[{Plugin.DisplayName}] {InstallSource.MovedRefusal}";

    [TearDown]
    public void Restore()
    {
        DalamudServices.Install(nameof(Plugin.InstallSource), InstallSource.Unread);
        DalamudServices.Install(nameof(Plugin.ClientState), null!);
        DalamudServices.Install(nameof(Plugin.ChatGui), DispatchProxy.Create<IChatGui, DalamudServices.NullService>());
    }

    private static ChatLog Chat()
    {
        var chat = ChatLog.Create();
        DalamudServices.Install(nameof(Plugin.ChatGui), chat);
        return chat;
    }

    // Plugin reads it once, as it loads: a moved install that a logged-in player loads hears why in chat then, and
    // neither a refused Start nor a later login says it again.
    [Test]
    public void AnInstallOfAnotherAddressSaysWhyInChatOnceAsItLoads()
    {
        var chat = Chat();
        var client = ClientStateStandIn.Install(loggedIn: true);

        DalamudServices.Install(nameof(Plugin.InstallSource), InstallSource.ReadAtLoad("https://example.com/repo.json"));
        var runs = new RunController(null!, null!);
        for (var press = 0; press < 3; press++) runs.Start(null, solo: false);
        client.LogOut();
        client.LogIn();

        Assert.That(Plugin.InstallSource.Moved, Is.True);
        Assert.That(chat.Lines, Is.EqualTo(new[] { SaysWhy }));
        Assert.That(client.LoginHandlers, Is.Zero);
    }

    // Loaded with the game, before anyone logs in: the line waits for the first login, while every run is refused
    // already, and comes once.
    [Test]
    public void LoadedBeforeLoginAnInstallOfAnotherAddressSaysWhyAtTheFirstLogin()
    {
        var chat = Chat();
        var client = ClientStateStandIn.Install(loggedIn: false);

        DalamudServices.Install(nameof(Plugin.InstallSource), InstallSource.ReadAtLoad("https://example.com/repo.json"));
        new RunController(null!, null!).Start(null, solo: false);

        Assert.That(Plugin.InstallSource.Moved, Is.True);
        Assert.That(chat.Lines, Is.Empty);

        client.LogIn();
        client.LogOut();
        client.LogIn();

        Assert.That(chat.Lines, Is.EqualTo(new[] { SaysWhy }));
        Assert.That(client.LoginHandlers, Is.Zero);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TheCurrentAddressAndADevBuildSayNothingAsTheyLoad(bool loggedIn)
    {
        var chat = Chat();
        var client = ClientStateStandIn.Install(loggedIn);

        Assert.That(InstallSource.ReadAtLoad(InstallSource.CurrentRepository).Moved, Is.False);
        Assert.That(InstallSource.ReadAtLoad(SpecialPluginSource.DevPlugin).Moved, Is.False);
        Assert.That(client.LoginHandlers, Is.Zero);
        client.LogOut();
        client.LogIn();

        Assert.That(chat.Lines, Is.Empty);
    }

    // Nothing else turns the check on in the game, and no test loads Plugin: without this line Plugin keeps Unread, and
    // an install from the old address plays.
    [Test]
    public void PluginReadsItsInstallSourceAsItLoads()
    {
        var plugin = File.ReadAllText(Path.Combine(PluginDisplayNameTests.RepoRoot(), "AnoMech", "Plugin.cs"));
        var constructor = plugin.IndexOf("public Plugin()", StringComparison.Ordinal);
        var constructed = plugin.IndexOf("public Task LoadAsync(", StringComparison.Ordinal);
        Assert.That(constructor, Is.GreaterThanOrEqualTo(0).And.LessThan(constructed), "Plugin's constructor, ahead of LoadAsync");

        Assert.That(plugin[constructor..constructed],
            Does.Match(@"(?m)^\s*InstallSource = InstallSource\.ReadAtLoad\(PluginInterface\.SourceRepository\);\s*$"));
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

    // Dalamud's client state, down to whether a character is logged in and its Login event.
    public class ClientStateStandIn : DispatchProxy
    {
        private Action? login;

        private bool LoggedIn { get; set; }

        public int LoginHandlers => login?.GetInvocationList().Length ?? 0;

        public static ClientStateStandIn Install(bool loggedIn)
        {
            var clientState = DispatchProxy.Create<IClientState, ClientStateStandIn>();
            DalamudServices.Install(nameof(Plugin.ClientState), clientState);
            var standIn = (ClientStateStandIn)(object)clientState;
            standIn.LoggedIn = loggedIn;
            return standIn;
        }

        public void LogIn()
        {
            LoggedIn = true;
            login?.Invoke();
        }

        public void LogOut() => LoggedIn = false;

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method?.Name)
            {
                case "get_" + nameof(IClientState.IsLoggedIn):
                    return LoggedIn;
                case "add_" + nameof(IClientState.Login):
                    login += (Action)args![0]!;
                    return null;
                case "remove_" + nameof(IClientState.Login):
                    login -= (Action)args![0]!;
                    return null;
            }
            return method is { ReturnType.IsValueType: true } && method.ReturnType != typeof(void) ? Activator.CreateInstance(method.ReturnType) : null;
        }
    }
}
