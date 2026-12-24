using System.Globalization;
using System.Runtime.InteropServices;
using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.FontIdentifier;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;

namespace AnoMech.Tests;

// Dalamud's font atlas for the window previews: every handle's fonts go in ImGui's own atlas, at the preview's scale.
internal sealed unsafe class PreviewFontAtlas(string fonts, float scale) : IFontAtlas, IFontAtlasBuildToolkitPreBuild
{
    private readonly List<PreviewFontHandle> handles = [];

    public event FontAtlasBuildStepDelegate? BuildStepChange { add { } remove { } }
    public event Action? RebuildRecommend { add { } remove { } }

    public string Name => "preview";
    public FontAtlasAutoRebuildMode AutoRebuildMode => FontAtlasAutoRebuildMode.Disable;
    public ImFontAtlasPtr ImAtlas => ImGui.GetIO().Fonts;
    public Task BuildTask => Task.CompletedTask;
    public bool HasBuiltAtlas => true;
    public bool IsGlobalScaled => true;
    public IDisposable SuppressAutoRebuild() => this;

    public IFontHandle NewGameFontHandle(GameFontStyle style) => NewDelegateFontHandle(step => step.OnPreBuild(kit => kit.AddDalamudDefaultFont(style.SizePx)));

    public IFontHandle NewDelegateFontHandle(FontAtlasBuildStepDelegate build)
    {
        var handle = new PreviewFontHandle(build);
        handles.Add(handle);
        return handle;
    }

    // Every handle's fonts, then the texture. The default font comes first, as Dalamud's is what a window opens on.
    public IReadOnlyList<(int Index, PreviewImage Image)> Build()
    {
        AddDalamudDefaultFont(17f);
        foreach (var handle in handles)
        {
            Font = default;
            handle.Build(this);
            if (!Font.IsNull) handle.Font = Font;
        }
        foreach (ref var font in new Span<ImFontPtr>(ImAtlas.Fonts.Data, ImAtlas.Fonts.Size)) font.Scale = 1f / scale;
        ImAtlas.Build();
        var pages = new List<(int, PreviewImage)>();
        for (var i = 0; i < ImAtlas.Textures.Size; i++)
        {
            byte* pixels;
            int width, height;
            ImAtlas.GetTexDataAsRGBA32(i, &pixels, &width, &height);
            pages.Add((i, new PreviewImage(width, height, new Span<byte>(pixels, width * height * 4).ToArray())));
        }
        return pages;
    }

    public ImFontPtr Font { get; set; }
    public float Scale => scale;
    public bool IsAsyncBuildOperation => false;
    public FontAtlasBuildStep BuildStep => FontAtlasBuildStep.PreBuild;
    public ImFontAtlasPtr NewImAtlas => ImAtlas;
    public ImVectorWrapper<ImFontPtr> Fonts => throw new NotSupportedException();

    public ImFontPtr AddFontFromMemory(ReadOnlySpan<byte> span, in SafeFontConfig fontConfig, string debugTag)
    {
        var data = ImGui.MemAlloc((nuint)span.Length);
        span.CopyTo(new Span<byte>(data, span.Length));
        return AddFontFromImGuiHeapAllocatedMemory(data, span.Length, fontConfig, true, debugTag);
    }

    public ImFontPtr AddFontFromImGuiHeapAllocatedMemory(void* dataPointer, int dataSize, in SafeFontConfig fontConfig, bool freeOnException, string debugTag)
    {
        var config = fontConfig.Raw;
        config.FontData = dataPointer;
        config.FontDataSize = dataSize;
        config.FontDataOwnedByAtlas = true;
        config.SizePixels *= scale;
        config.GlyphExtraSpacing *= scale;
        config.GlyphOffset *= scale;
        config.GlyphMinAdvanceX *= scale;
        config.GlyphMaxAdvanceX = MathF.Min(config.GlyphMaxAdvanceX * scale, float.MaxValue);
        if (fontConfig.GlyphRanges is { } ranges)
            config.GlyphRanges = (ushort*)GCHandle.Alloc(ranges, GCHandleType.Pinned).AddrOfPinnedObject();
        var font = ImAtlas.AddFont(config);
        if (!config.MergeMode) Font = font;
        return font;
    }

    public ImFontPtr AddFontFromFile(string path, in SafeFontConfig fontConfig) => AddFontFromMemory(File.ReadAllBytes(path), fontConfig, path);

    public ImFontPtr AddFontFromStream(Stream stream, in SafeFontConfig fontConfig, bool leaveOpen, string debugTag)
    {
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        if (!leaveOpen) stream.Dispose();
        return AddFontFromMemory(copy.ToArray(), fontConfig, debugTag);
    }

    // Dalamud's default is Noto Sans with the game's symbols; any text face stands in for it.
    public ImFontPtr AddDalamudDefaultFont(float sizePx, ushort[]? glyphRanges = null)
        => AddFontFromFile(Path.Combine(fonts, "default.ttf"), new SafeFontConfig { SizePx = sizePx, GlyphRanges = glyphRanges ?? [0x20, 0x24FF, 0] });

    public ImFontPtr AddFontAwesomeIconFont(in SafeFontConfig fontConfig)
        => AddFontFromFile(Path.Combine(fonts, "FontAwesome.otf"), fontConfig with { GlyphRanges = fontConfig.GlyphRanges ?? [0xE000, 0xF8FF, 0] });

    public T DisposeWithAtlas<T>(T disposable) where T : IDisposable => disposable;
    public GCHandle DisposeWithAtlas(GCHandle gcHandle) => gcHandle;
    public void DisposeWithAtlas(Action action) { }
    public ImFontPtr GetFont(IFontHandle fontHandle) => ((PreviewFontHandle)fontHandle).Font;
    public T DisposeAfterBuild<T>(T disposable) where T : IDisposable => disposable;
    public GCHandle DisposeAfterBuild(GCHandle gcHandle) => gcHandle;
    public void DisposeAfterBuild(Action action) { }
    public ImFontPtr SetFontScaleMode(ImFontPtr fontPtr, FontScaleMode mode) => fontPtr;
    public FontScaleMode GetFontScaleMode(ImFontPtr fontPtr) => FontScaleMode.Default;
    public void RegisterPostBuild(Action action) { }
    public ImFontPtr AddDalamudAssetFont(DalamudAsset asset, in SafeFontConfig fontConfig) => throw new NotSupportedException();
    public ImFontPtr AddGameSymbol(in SafeFontConfig fontConfig) => throw new NotSupportedException();
    public ImFontPtr AddGameGlyphs(GameFontStyle gameFontStyle, ushort[]? glyphRanges, ImFontPtr mergeFont) => mergeFont;
    public void AttachWindowsDefaultFont(CultureInfo cultureInfo, in SafeFontConfig fontConfig, int weight = 400, int stretch = 5, int style = 0) { }
    public void AttachExtraGlyphsForDalamudLanguage(in SafeFontConfig fontConfig) { }

    public void BuildFontsOnNextFrame() { }
    public void BuildFontsImmediately() { }
    public Task BuildFontsAsync() => Task.CompletedTask;
    public void Dispose() { }
}

internal sealed class PreviewFontHandle(FontAtlasBuildStepDelegate build) : IFontHandle
{
    public ImFontPtr Font { get; set; }

    public event IFontHandle.ImFontChangedDelegate ImFontChanged { add { } remove { } }

    public Exception? LoadException => null;
    public bool Available => !Font.IsNull;

    public void Build(IFontAtlasBuildToolkitPreBuild kit) => build(kit);

    public IDisposable Push()
    {
        ImGui.PushFont(Font);
        return new Pushed(this);
    }

    public void Pop() => ImGui.PopFont();

    public ILockedImFont? TryLock(out string? errorMessage) => throw new NotSupportedException();
    public ILockedImFont Lock() => throw new NotSupportedException();
    public Task<IFontHandle> WaitAsync() => Task.FromResult<IFontHandle>(this);
    public Task<IFontHandle> WaitAsync(CancellationToken cancellationToken) => WaitAsync();
    public void Dispose() { }

    private sealed class Pushed(PreviewFontHandle handle) : IDisposable
    {
        public void Dispose() => handle.Pop();
    }
}
