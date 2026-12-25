using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Look;
using AnoMech.Multiplayer;
using AnoMech.Scenarios;
using AnoMech.Windows;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Tests;

// The windows drawn to PNGs to look at, not a test of anything but that ImGui raises no assert and no window throws.
// Skipped without the folder tools/ui-preview.sh prepares.
[Explicit]
[Category("UiPreview")]
public sealed class WindowPreviews
{
    private static string Folder => Environment.GetEnvironmentVariable("NOIRMECH_UI_PREVIEW") is { Length: > 0 } folder
        ? folder
        : throw new IgnoreException("NOIRMECH_UI_PREVIEW names no folder; run tools/ui-preview.sh");

    private static float Scale => float.TryParse(Environment.GetEnvironmentVariable("NOIRMECH_UI_SCALE"), out var scale) ? scale : 1f;

    private static (PreviewStage Stage, MainWindow Main) Open(int width, int height, string scenario)
    {
        var stage = new PreviewStage(Folder, (int)(width * Scale), (int)(height * Scale), Scale);
        stage.AllowStarts();
        Plugin.Config.LastSelectedScenario = Plugin.Game.Catalog.Scenarios.First(s => s.FullName().Contains(scenario)).FullName();
        Fonts.Load(Plugin.PluginInterface.UiBuilder.FontAtlas);
        stage.Fake.BattleCharas.Player.ClassJob = (byte)JobId.Warrior;
        var main = stage.Add(new MainWindow(stage.Plugin));
        stage.Add(main.RunBar);
        stage.Config = stage.Add(new ConfigWindow(stage.Plugin));
        stage.Add(new FailureBanner());
        main.IsOpen = true;
        main.Position = new System.Numerics.Vector2(60f, 50f) * Scale;
        main.PositionCondition = ImGuiCond.FirstUseEver;
        stage.Open();
        return (stage, main);
    }

    // Text to pick a scenario by, and what the picture is called.
    [TestCase("P5 Run: Dynamis", "top")]
    [TestCase("P1 Adelphel", "dsr")]
    [TestCase("P1 Kefka", "dmu")]
    [TestCase("P3 Nidhogg", "dsr3")]
    [TestCase("Gladiator", "ass")]
    public void Main(string scenario, string name)
    {
        var (stage, _) = Open(940, 770, scenario);
        using (stage)
        {
            stage.Frames(40);
            stage.Shot($"main-{name}");
        }
    }

    // The duties going away and coming back, a picture every few frames.
    [Test]
    public void Sidebar()
    {
        var (stage, main) = Open(940, 770, "P1 Living Liquid");
        using (stage)
        {
            stage.Frames(30);
            foreach (var way in new[] { "away", "back" })
            {
                main.ShowSidebar = way == "back";
                for (var frame = 0; frame < 24; frame += 2)
                {
                    stage.Frames(2);
                    stage.Shot($"sidebar-{way}-{frame:00}");
                }
            }
        }
    }

    // As small as the window goes.
    [Test]
    public void Small()
    {
        var (stage, main) = Open(800, 540, "P6 Nidhogg");
        using (stage)
        {
            main.Size = new System.Numerics.Vector2(1f, 1f);
            stage.Frames(40);
            stage.Shot("small");
            main.ShowSidebar = false;
            stage.Frames(60);
            stage.Shot("small-alone");
        }
    }

    [Test]
    public void Run()
    {
        var (stage, main) = Open(940, 770, "P5 Run: Dynamis");
        using (stage)
        {
            Plugin.Config.AutoCollapseWhileRunning = false;
            stage.Frames(30);
            stage.Plugin.Runs.Start(main.Selection, solo: false);
            stage.Play(3f);
            stage.Frames(40);
            stage.Shot("run-whole");
            Plugin.Config.AutoCollapseWhileRunning = true;
            main.OnAutoCollapseToggled();
            stage.Frames(30);
            stage.Shot("run-bar");
        }
    }

    // Every scenario's settings, open.
    [Test]
    public void Settings()
    {
        var (stage, main) = Open(700, 1900, "P5 Run: Dynamis");
        using (stage)
        {
            main.Position = System.Numerics.Vector2.Zero;
            main.Size = new System.Numerics.Vector2(620f, 1880f);
            main.PositionCondition = main.SizeCondition = ImGuiCond.Always;
            main.ShowSidebar = false;
            main.ShowSettings = true;
            foreach (var scenario in Plugin.Game.Catalog.Scenarios)
            {
                main.SelectScenario(scenario);
                stage.Frames(20);
                stage.Shot($"settings-{string.Concat(scenario.FullName().Where(char.IsLetterOrDigit))}");
            }
        }
    }

    // The row of phases: a click picks the one under the mouse, and a controller steps on from there.
    [Test]
    public void Phases()
    {
        var (stage, main) = Open(940, 770, "P3 Nidhogg");
        using (stage)
        {
            void Press(params ImGuiKey[] keys)
            {
                foreach (var key in keys)
                {
                    ImGui.GetIO().AddKeyEvent(key, true);
                    stage.Frames(2);
                    ImGui.GetIO().AddKeyEvent(key, false);
                    stage.Frames(2);
                }
            }
            string Phase() => main.Selection!.Scenario.FullName();
            stage.Frames(40);
            stage.Click(558f, 250f);
            Assert.That(Phase(), Does.Contain("P4"), "a click");

            ImGui.GetIO().ConfigFlags |= ImGuiConfigFlags.NavEnableGamepad;
            ImGui.GetIO().BackendFlags |= ImGuiBackendFlags.HasGamepad;
            Press(ImGuiKey.GamepadDpadRight);
            stage.Frames(20);
            stage.Shot("phases-stepped");
            Press(ImGuiKey.GamepadFaceDown);
            Assert.That(Phase(), Does.Contain("Rewind"), "one to the right");
            Press(ImGuiKey.GamepadDpadLeft, ImGuiKey.GamepadDpadLeft, ImGuiKey.GamepadFaceDown);
            Assert.That(Phase(), Does.Contain("P3"), "two to the left");
        }
    }

    // A page scrolled to its settings, with a menu open, then a tooltip.
    [Test]
    public void Menu()
    {
        var (stage, main) = Open(940, 770, "P6 Nidhogg");
        using (stage)
        {
            main.ShowSettings = true;
            Plugin.Game.GodMode = true;
            stage.Frames(30);
            stage.Point(600f, 500f);
            stage.Scroll(-4f);
            stage.Frames(30);
            stage.Shot("scrolled");
            stage.Scroll(20f);
            stage.Frames(10);
            stage.Click(805f, 446f);
            stage.Frames(20);
            stage.Shot("menu");
            stage.Click(500f, 700f);
            stage.Point(390f, 404f);
            stage.Frames(40);
            stage.Shot("tooltip");
        }
    }

    [Test]
    public void Config()
    {
        var (stage, main) = Open(700, 760, "P5 Run: Dynamis");
        using (stage)
        {
            main.IsOpen = false;
            stage.Config.IsOpen = true;
            stage.Frames(30);
            stage.Shot("config");
            stage.Point(300f, 500f);
            stage.Scroll(-20f);
            stage.Frames(30);
            stage.Shot("config-end");
        }
    }

    [Test]
    public void Multiplayer()
    {
        var (stage, main) = Open(940, 770, "P3 Nidhogg");
        using (stage)
        {
            main.OpenMultiplayer();
            stage.Frames(30);
            stage.Shot("multiplayer");
        }
    }

    [Test]
    public void Failure()
    {
        var (stage, main) = Open(940, 770, "P5 Run: Dynamis");
        using (stage)
        {
            main.IsOpen = false;
            stage.Frames(2);
            stage.Plugin.Runs.Start(main.Selection, solo: false);
            stage.Play(3f);
            Plugin.Game.World.Fail("Blaster went off on two players without a tether");
            stage.Play(0.2f);
            stage.Frames(30);
            stage.Shot("failure");
        }
    }

    // A window that throws in the middle of a card leaves nothing of it open.
    [Test]
    public void Throwing()
    {
        var (stage, _) = Open(400, 300, "P5 Run: Dynamis");
        using (stage)
        {
            var broken = stage.Add(new Broken { IsOpen = true });
            var alpha = ImGui.GetStyle().Alpha;
            Assert.That(() => stage.Frames(1), Throws.InvalidOperationException.With.InnerException.Message.EqualTo("Broken"));
            Assert.That(stage.Asserts, Is.Empty);
            Assert.That(ImGui.GetStyle().Alpha, Is.EqualTo(alpha));
            broken.IsOpen = false;
        }
    }

    private sealed class Broken() : GlassWindow("Broken", 20f, System.Numerics.Vector2.Zero)
    {
        protected override void DrawContent()
        {
            ImGui.BeginChild("child");
            Rows.Begin("card");
            ImGui.BeginDisabled();
            Rows.Row("Row");
            Rows.Custom(10f, _ => throw new InvalidOperationException("Broken"));
            Rows.Row("Next");
        }
    }

    // A lobby this player hosts, with one more in it and one yet to take a seat.
    [Test]
    public void Lobby()
    {
        var (stage, main) = Open(940, 1500, "P3 Nidhogg");
        using (stage)
        {
            main.Size = new System.Numerics.Vector2(810f, 1400f);
            main.ShowSettings = true;
            var relay = stage.Relay;
            var host = Plugin.Multiplayer;
            host.DisplayName = "Warrior Of-light";
            host.HostSession(TestRelay.Address);
            // Each joins under an identity of its own, which its configuration holds.
            var mine = Plugin.Config;
            var peers = new[] { "Krile Baldesion", "Estinien Varlineau" }.Select(name => (Config: new Configuration(),
                Client: new MultiplayerManager { RelayFactory = relay.Connect, Time = relay.Time, DisplayName = name })).ToList();
            void Do(Configuration config, Action act)
            {
                DalamudServices.Install(nameof(Plugin.Config), config);
                act();
                DalamudServices.Install(nameof(Plugin.Config), mine);
            }
            foreach (var (config, peer) in peers) Do(config, () => peer.JoinSession(TestRelay.Address, host.SessionCode!));
            for (var at = 0.0; at < 3.0; at += 0.05)
            {
                relay.AdvanceTo(at);
                host.Tick(0.05f);
                foreach (var (config, peer) in peers) Do(config, () => peer.Tick(0.05f));
                if (at is < 1.0 or > 1.06) continue;
                host.ClaimRole(PartyRole.MainTank);
                Do(peers[0].Config, () => peers[0].Client.ClaimRole(PartyRole.CasterDps));
            }
            stage.Frames(30);
            stage.Shot("lobby");
            foreach (var (config, peer) in peers) Do(config, peer.LeaveSession);
            host.LeaveSession();
        }
    }
}
