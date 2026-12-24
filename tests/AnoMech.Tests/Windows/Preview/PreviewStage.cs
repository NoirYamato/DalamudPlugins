using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Multiplayer;
using AnoMech.Windows;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Style;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Utility;

namespace AnoMech.Tests;

// The plugin's own windows, run headless on Dalamud's ImGui and drawn to PNGs over a backdrop, with a mouse the scene
// moves. `folder` holds what tools/ui-preview.sh gathers: ImGui's library, fonts and the duties' art.
internal sealed unsafe class PreviewStage : IDisposable
{
    private readonly string folder;
    private readonly float scale;
    private readonly List<PreviewImage> textures = [];
    private readonly Dictionary<uint, IDalamudTextureWrap> icons = [];
    private readonly WindowSystem windows = new("Preview");
    private readonly ImGuiContextPtr context;
    private readonly PreviewImage backdrop;
    private readonly AssertCallback onAssert;
    private PreviewImage last;

    // Where a session of the stage's goes.
    public TestRelay Relay { get; } = new(1, _ => TestRelay.Perfect);
    public FakeGame Fake { get; }
    public Plugin Plugin { get; }
    public Vector2 Size { get; }
    public List<string> Asserts { get; } = [];
    public ConfigWindow Config { get; set; } = null!;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void AssertCallback(void* expression, void* file, int line);

    [DllImport("cimgui", CallingConvention = CallingConvention.Cdecl)]
    private static extern void igCustom_SetAssertCallback(void* callback);

    public PreviewStage(string folder, int width, int height, float scale = 1f)
    {
        this.folder = folder;
        this.scale = scale;
        Size = new Vector2(width, height);
        // The bindings look for it beside themselves. Never written over: it may be loaded already.
        var library = Path.Combine(AppContext.BaseDirectory, "cimgui.so");
        if (!File.Exists(library)) File.Copy(Path.Combine(folder, "cimgui.so"), library);

        typeof(ThreadSafety).GetMethod("MarkMainThread", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, null);
        ProvideServiceContainer();
        context = ImGui.CreateContext();
        ImGui.SetCurrentContext(context);
        onAssert = (expression, file, line) => Asserts.Add($"{Marshal.PtrToStringUTF8((nint)expression)} at {Marshal.PtrToStringUTF8((nint)file)}:{line}");
        igCustom_SetAssertCallback((void*)Marshal.GetFunctionPointerForDelegate(onAssert));
        var io = ImGui.GetIO();
        io.DisplaySize = Size;
        io.FontGlobalScale = scale;
        io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
        io.Handle->IniFilename = null;
        var style = StyleModelV1.DalamudStandard;
        style.Apply();
        ImGui.GetStyle().ScaleAllSizes(scale);

        backdrop = Backdrop();
        last = backdrop;
        textures.Add(new PreviewImage(1, 1, [255, 255, 255, 255]));

        Fake = FakeGame.Install();
        Plugin = Services();
        var atlas = (PreviewFontAtlas)Plugin.PluginInterface.UiBuilder.FontAtlas;
        Atlas = atlas;
    }

    private PreviewFontAtlas Atlas { get; }

    // WindowSystem asks for Dalamud's configuration, and the first ask of any service waits for this one.
    private static void ProvideServiceContainer()
    {
        var dalamud = typeof(WindowSystem).Assembly;
        var container = dalamud.GetType("Dalamud.IoC.Internal.ServiceContainer", throwOnError: true)!;
        var service = dalamud.GetType("Dalamud.Service`1", throwOnError: true)!.MakeGenericType(container);
        var given = (Task)service.GetMethod("GetAsync")!.Invoke(null, null)!;
        if (given.IsCompleted) return;
        service.GetMethod("Provide")!.Invoke(null, [Activator.CreateInstance(container, nonPublic: true)]);
    }

    public T Add<T>(T window) where T : Window
    {
        windows.AddWindow(window);
        return window;
    }

    // Every window made; the fonts they asked for go in the atlas now.
    public void Open()
    {
        foreach (var page in Atlas.Build())
        {
            ImGui.GetIO().Fonts.SetTexID(page.Index, new ImTextureID((nint)textures.Count));
            textures.Add(page.Image);
        }
    }

    private Plugin Services()
    {
        var fonts = new PreviewFontAtlas(Path.Combine(folder, "fonts"), scale);
        var ui = DispatchProxy.Create<IUiBuilder, Answers>();
        ((Answers)(object)ui).With("get_FontAtlas", _ => fonts);
        var plugins = DispatchProxy.Create<IDalamudPluginInterface, Answers>();
        ((Answers)(object)plugins).With("get_UiBuilder", _ => ui)
            .With("GetPluginConfigDirectory", _ => Directory.CreateTempSubdirectory("noirmech-preview").FullName);
        DalamudServices.Install(nameof(global::AnoMech.Plugin.PluginInterface), plugins);
        var provider = DispatchProxy.Create<ITextureProvider, Answers>();
        ((Answers)(object)provider).With("GetFromGameIcon", arguments => new Shared(Icon(((GameIconLookup)arguments![0]!).IconId)));
        DalamudServices.Install(nameof(global::AnoMech.Plugin.TextureProvider), provider);
        DalamudServices.Install(nameof(global::AnoMech.Plugin.ObjectTable), DispatchProxy.Create<IObjectTable, DalamudServices.NullService>());
        DalamudServices.Install(nameof(global::AnoMech.Plugin.ClientState), DispatchProxy.Create<IClientState, DalamudServices.NullService>());
        DalamudServices.Install(nameof(global::AnoMech.Plugin.DataManager), DispatchProxy.Create<IDataManager, DalamudServices.NullService>());
        DalamudServices.Install(nameof(global::AnoMech.Plugin.Condition), DispatchProxy.Create<ICondition, DalamudServices.NullService>());
        DalamudServices.Install(nameof(global::AnoMech.Plugin.Config), new Configuration { NoirMechVersion = Configuration.CurrentNoirMechVersion });
        var game = new Game();
        DalamudServices.Install(nameof(global::AnoMech.Plugin.Game), game);
        DalamudServices.Install(nameof(global::AnoMech.Plugin.Practice), new PracticeLoop(game));
        var multiplayer = new MultiplayerManager { RelayFactory = Relay.Connect, Time = Relay.Time };
        DalamudServices.Install(nameof(global::AnoMech.Plugin.Multiplayer), multiplayer);
        var plugin = (Plugin)RuntimeHelpers.GetUninitializedObject(typeof(Plugin));
        typeof(Plugin).GetProperty(nameof(Plugin.Runs), BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(plugin, new RunController(game, multiplayer));
        return plugin;
    }

    private IDalamudTextureWrap? Icon(uint id)
    {
        if (icons.TryGetValue(id, out var known)) return known;
        var path = Path.Combine(folder, "art", $"{id}.png");
        if (!File.Exists(path)) return null;
        var image = PreviewImage.Load(path);
        textures.Add(image);
        return icons[id] = new Wrap((nint)(textures.Count - 1), image.Width, image.Height);
    }

    private PreviewImage Backdrop()
    {
        var scene = PreviewImage.Load(Path.Combine(folder, "art", "backdrop.png"));
        var image = new PreviewImage((int)Size.X, (int)Size.Y);
        var ratio = MathF.Min(scene.Width / Size.X, scene.Height / Size.Y);
        for (var y = 0; y < image.Height; y++)
            for (var x = 0; x < image.Width; x++)
                scene.Rgba.AsSpan(((int)(y * ratio) * scene.Width + (int)(x * ratio)) * 4, 4).CopyTo(image.Rgba.AsSpan((y * image.Width + x) * 4));
        return image;
    }

    // Nothing keeps a start back: the static gate reads a stay as already up.
    public void AllowStarts()
    {
        var stay = (ZoneControl)RuntimeHelpers.GetUninitializedObject(typeof(ZoneControl));
        typeof(ZoneControl).GetProperty(nameof(ZoneControl.IsActive))!.GetSetMethod(true)!.Invoke(stay, [true]);
        typeof(ZoneControl).GetProperty(nameof(ZoneControl.Current), BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!.GetSetMethod(true)!.Invoke(null, [stay]);
    }

    // The sim alone, frame by frame.
    public void Play(float seconds)
    {
        for (var at = 0f; at < seconds; at += ScenarioRun.FrameSeconds)
            Fake.Frame(ScenarioRun.FrameSeconds, delta =>
            {
                Plugin.Runs.Tick();
                global::AnoMech.Plugin.Game.Tick(delta);
                global::AnoMech.Plugin.Practice.Rolls.Tick(delta);
            });
    }

    // `count` frames at 60 a second, the last of them kept for Shot.
    public void Frames(int count = 1, Action? before = null)
    {
        for (var i = 0; i < count; i++)
        {
            var io = ImGui.GetIO();
            io.DeltaTime = 1f / 60f;
            typeof(ImGuiHelpers).GetMethod("NewFrame", BindingFlags.NonPublic | BindingFlags.Static)?.Invoke(null, null);
            ImGui.NewFrame();
            typeof(ImGuiHelpers).GetProperty("MainViewport")!.GetSetMethod(true)!.Invoke(null, [ImGui.GetMainViewport()]);
            before?.Invoke();
            windows.Draw();
            ImGui.Render();
            foreach (var host in (System.Collections.IEnumerable)typeof(WindowSystem).GetField("windowHosts", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(windows)!)
                if (host.GetType().GetField("lastError", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(host) is Exception error)
                    throw new InvalidOperationException("A window threw", error);
            if (Asserts.Count > 0) throw new InvalidOperationException($"ImGui asserted: {string.Join("; ", Asserts)}");
            foreach (var spill in PreviewRasterizer.BlursPastTheirWindow(ImGui.GetDrawData())) throw new InvalidOperationException(spill);
            if (i == count - 1)
            {
                last = backdrop with { Rgba = (byte[])backdrop.Rgba.Clone() };
                new PreviewRasterizer(last, textures).Draw(ImGui.GetDrawData());
            }
        }
    }

    public void Point(float x, float y)
    {
        ImGui.GetIO().AddMousePosEvent(x * scale, y * scale);
        Frames(2);
    }

    public void Click(float x, float y)
    {
        Point(x, y);
        ImGui.GetIO().AddMouseButtonEvent(0, true);
        Frames(2);
        ImGui.GetIO().AddMouseButtonEvent(0, false);
        Frames(2);
    }

    public void Scroll(float notches)
    {
        ImGui.GetIO().AddMouseWheelEvent(0f, notches);
        Frames(2);
    }

    public void Shot(string name)
    {
        Directory.CreateDirectory(Path.Combine(folder, "out"));
        last.Save(Path.Combine(folder, "out", $"{name}.png"));
    }

    public void Dispose()
    {
        igCustom_SetAssertCallback(null);
        ImGui.DestroyContext(context);
    }

    // A service that answers the members a scene names and nothing else.
    public class Answers : DalamudServices.NullService
    {
        private readonly Dictionary<string, Func<object?[]?, object?>> answers = [];

        public Answers With(string member, Func<object?[]?, object?> answer)
        {
            answers[member] = answer;
            return this;
        }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method is not null && answers.TryGetValue(method.Name, out var answer) ? answer(args) : base.Invoke(method, args);
    }

    private sealed record Wrap(nint Id, int Width, int Height) : IDalamudTextureWrap
    {
        public ImTextureID Handle => new(Id);
        public void Dispose() { }
    }

    private sealed class Shared(IDalamudTextureWrap? wrap) : ISharedImmediateTexture
    {
        public IDalamudTextureWrap GetWrapOrEmpty() => wrap ?? new Wrap(0, 1, 1);
        public IDalamudTextureWrap? GetWrapOrDefault(IDalamudTextureWrap? defaultWrap = null) => wrap ?? defaultWrap;
        public bool TryGetWrap([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out IDalamudTextureWrap? texture, out Exception? exception)
        {
            (texture, exception) = (wrap, null);
            return wrap is not null;
        }
        public Task<IDalamudTextureWrap> RentAsync(CancellationToken cancellationToken = default) => Task.FromResult(GetWrapOrEmpty());
    }
}
