using System.Numerics;
using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace MitCue.UI.Kit;

/// <summary>The spec's text styles (docs/UI.md).</summary>
internal enum TextStyle
{
    /// <summary>The page's title, one per page.</summary>
    Title1,

    /// <summary>Section and dialog titles.</summary>
    Title2,

    /// <summary>Card titles.</summary>
    Headline,

    /// <summary>Running text and field text.</summary>
    Body,

    /// <summary>Buttons, field labels, table headers, selected tabs.</summary>
    Label,

    /// <summary>Table cells and supporting text.</summary>
    Subhead,

    /// <summary>Hints, errors and statuses: the smallest text.</summary>
    Caption,

    /// <summary>The selected item of the navigation rail.</summary>
    CaptionStrong,
}

/// <summary>Size, line height and weight of a text style, in pixels at 100%.</summary>
/// <param name="Size">Font size (the em square, as CSS counts it).</param>
/// <param name="Line">Line height.</param>
/// <param name="Semibold">Weight 600 instead of 400.</param>
/// <param name="Any">
/// The style shows text from the player's sheets and the game, so it also needs Japanese characters. The other styles
/// only show MitCue's own words; leaving the kanji out keeps the font texture small.
/// </param>
internal readonly record struct TypeSpec(float Size, float Line, bool Semibold, bool Any)
{
    /// <summary>The spec's values for <paramref name="style"/>.</summary>
    public static TypeSpec Of(TextStyle style) => style switch
    {
        TextStyle.Title1 => new(28, 36, true, false),
        TextStyle.Title2 => new(22, 28, true, false),
        TextStyle.Headline => new(17, 24, true, false),
        TextStyle.Body => new(17, 24, false, true),
        TextStyle.Label => new(15, 20, true, true),
        TextStyle.Subhead => new(15, 20, false, true),
        TextStyle.CaptionStrong => new(13, 20, true, false),
        _ => new(13, 20, false, true),
    };
}

/// <summary>
/// The fonts behind <see cref="TextStyle"/>: Segoe UI from Windows, as the spec asks, with Dalamud's Noto Sans for
/// Japanese text and for computers without Segoe UI (Wine, macOS). Dalamud builds them in the background and again when
/// the player changes its global scale; until they are ready, text is drawn in Dalamud's own font. The overlay has its
/// own size setting, so its styles are built a second time at that size instead of being stretched.
/// </summary>
internal sealed class UiFonts : IDisposable
{
    /// <summary>Segoe UI's own ascent and descent, in em (hhea table). ImGui sizes a font by their sum.</summary>
    private static readonly (float Ascent, float Descent) Segoe = (2210f / 2048f, 514f / 2048f);

    /// <summary>The same for Noto Sans CJK.</summary>
    private static readonly (float Ascent, float Descent) Noto = (1.160f, 0.288f);

    /// <summary>What Segoe UI is asked for: Latin, Greek, Cyrillic, punctuation, currency, arrows, mathematics and shapes.</summary>
    private static readonly ushort[] LatinRanges =
    [
        0x0020, 0x024F, 0x0370, 0x03FF, 0x0400, 0x052F, 0x1E00, 0x1EFF, 0x2000, 0x206F, 0x2070, 0x209F, 0x20A0, 0x20CF,
        0x2100, 0x214F, 0x2150, 0x218F, 0x2190, 0x21FF, 0x2200, 0x22FF, 0x25A0, 0x25FF, 0xFFFD, 0xFFFD, 0,
    ];

    /// <summary>The same for the styles that only show MitCue's own words.</summary>
    private static readonly ushort[] TitleRanges = [0x0020, 0x024F, 0x2000, 0x206F, 0x2190, 0x2193, 0xFFFD, 0xFFFD, 0];

    private static readonly TextStyle[] OverlayStyles = [TextStyle.Label, TextStyle.Subhead, TextStyle.Caption];

    private readonly IUiBuilder builder;
    private readonly string? regularPath;
    private readonly string? semiboldPath;
    private readonly Dictionary<TextStyle, IFontHandle> window = [];
    private readonly Dictionary<TextStyle, IFontHandle> overlay = [];
    private float overlayScale = 1f;
    private bool overlayReady;

    /// <summary>Asks Dalamud for the fonts (they arrive some frames later).</summary>
    /// <param name="builder">The plugin's UI builder.</param>
    /// <param name="fontFolder">The Windows fonts folder.</param>
    public UiFonts(IUiBuilder builder, string fontFolder)
    {
        this.builder = builder;
        this.regularPath = Existing(fontFolder, "segoeui.ttf");
        this.semiboldPath = Existing(fontFolder, "seguisb.ttf");
        foreach (var style in Enum.GetValues<TextStyle>())
            this.window[style] = this.Create(style, 1f);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var handle in this.window.Values)
            handle.Dispose();
        this.window.Clear();
        this.DropOverlay();
    }

    /// <summary>Uses <paramref name="style"/> until the result is disposed.</summary>
    public IDisposable Push(TextStyle style) => this.window[style].Push();

    /// <summary>Uses <paramref name="style"/> for the overlay until the result is disposed: see <see cref="PrepareOverlay"/>.</summary>
    public IDisposable PushOverlay(TextStyle style) => this.overlayReady ? this.overlay[style].Push() : this.Push(style);

    /// <summary>
    /// Asks for the overlay's fonts at <paramref name="scale"/> times the normal size. Called once per frame, before
    /// <see cref="PushOverlay"/>.
    /// </summary>
    /// <param name="scale">The overlay's size setting.</param>
    /// <param name="settled">False while the player still drags that setting: the fonts are not built for every step.</param>
    /// <returns>What to stretch the pushed fonts by this frame: 1 once they have the asked size.</returns>
    public float PrepareOverlay(float scale, bool settled)
    {
        if (settled && Math.Abs(scale - this.overlayScale) > 0.001f)
        {
            this.DropOverlay();
            this.overlayScale = scale;
            if (Math.Abs(scale - 1f) > 0.001f)
            {
                foreach (var style in OverlayStyles)
                    this.overlay[style] = this.Create(style, scale);
            }
        }

        this.overlayReady = this.overlay.Count > 0 && this.overlay.Values.All(h => h.Available);
        return this.overlayReady ? scale / this.overlayScale : scale;
    }

    private static string? Existing(string folder, string file)
    {
        var path = Path.Combine(folder, file);
        return folder.Length > 0 && File.Exists(path) ? path : null;
    }

    private void DropOverlay()
    {
        foreach (var handle in this.overlay.Values)
            handle.Dispose();
        this.overlay.Clear();
        this.overlayReady = false;
    }

    private IFontHandle Create(TextStyle style, float scale)
    {
        var spec = TypeSpec.Of(style);
        var path = spec.Semibold ? this.semiboldPath : this.regularPath;
        var noto = spec.Semibold ? DalamudAsset.NotoSansCjkMedium : DalamudAsset.NotoSansCjkRegular;
        return this.builder.FontAtlas.NewDelegateFontHandle(step => step
            .OnPreBuild(tk => tk.Font = Add(tk, spec, scale, path, noto))
            .OnPostBuild(tk => SetLine(tk, spec.Line * scale)));
    }

    private static ImFontPtr Add(IFontAtlasBuildToolkitPreBuild tk, TypeSpec spec, float scale, string? path, DalamudAsset noto)
    {
        tk.RegisterPostBuild(() => FreeFiles(tk.NewImAtlas));
        ImFontPtr font = default;
        if (path != null)
        {
            try
            {
                font = tk.AddFontFromFile(path, new SafeFontConfig
                {
                    SizePx = spec.Size * (Segoe.Ascent + Segoe.Descent) * scale,
                    GlyphOffset = new Vector2(0, GlyphShift(spec, scale, tk.Scale, Segoe)),
                    GlyphRanges = spec.Any ? LatinRanges : TitleRanges,
                });
            }
            catch (Exception)
            {
                // Not a font Dalamud can read: Noto Sans below.
            }
        }

        var found = !font.IsNull;
        if (!found || spec.Any)
        {
            var config = new SafeFontConfig
            {
                SizePx = spec.Size * (Noto.Ascent + Noto.Descent) * scale,
                GlyphOffset = new Vector2(0, GlyphShift(spec, scale, tk.Scale, found ? Segoe : Noto)),
                GlyphRanges = spec.Any ? GlyphRangesJapanese.GlyphRanges : TitleRanges,
            };
            if (found)
                config.MergeFont = font; // only fills in the characters Segoe UI does not have
            var added = tk.AddDalamudAssetFont(noto, config);
            if (!found)
                font = added;

            // Chinese and Korean, for players who use Dalamud in those languages.
            if (spec.Any)
                tk.AttachExtraGlyphsForDalamudLanguage(new SafeFontConfig { SizePx = config.SizePx, GlyphOffset = config.GlyphOffset, MergeFont = font });
        }

        return font;
    }

    /// <summary>
    /// Frees the font files once their characters are drawn into the texture. The atlas would keep a copy of each file for
    /// as long as it lives, 19 MB of Noto Sans per text style, but only reads them while it is built; Dalamud makes a new
    /// atlas for every build.
    /// </summary>
    private static unsafe void FreeFiles(ImFontAtlasPtr atlas)
    {
        ref var configs = ref atlas.Handle->ConfigData;
        for (var i = 0; i < configs.Size; i++)
        {
            ref var config = ref configs.Data[i];
            if (config.FontData == null || config.FontDataOwnedByAtlas == 0)
                continue;
            ImGui.MemFree(config.FontData);
            config.FontData = null;
            config.FontDataSize = 0;
        }
    }

    /// <summary>
    /// How far to move glyphs down so that the text's middle is the line's, as CSS places it. Whole pixels at the scale the
    /// atlas is built at, or the text would blur.
    /// </summary>
    /// <param name="spec">The text style.</param>
    /// <param name="scale">Size of this copy of the style (the overlay's setting).</param>
    /// <param name="atlasScale">Pixels per unit the atlas is built at.</param>
    /// <param name="first">Metrics of the style's first font: ImGui puts the baseline of merged fonts on its.</param>
    internal static float GlyphShift(TypeSpec spec, float scale, float atlasScale, (float Ascent, float Descent) first)
    {
        var em = spec.Size * scale * atlasScale;
        var line = MathF.Round(spec.Line * scale * atlasScale);
        var (ascent, descent) = (MathF.Round(first.Ascent * em), MathF.Round(first.Descent * em));
        var baseline = MathF.Floor((line - ascent - descent) / 2f) + ascent;
        return (baseline - MathF.Ceiling(first.Ascent * em)) / atlasScale; // ImGui rounds a font's ascent up
    }

    /// <summary>Gives the finished font the spec's line height; ImGui lays out text, fields and wrapped lines by it.</summary>
    private static void SetLine(IFontAtlasBuildToolkitPostBuild tk, float line)
    {
        var font = tk.Font;
        font.FontSize = MathF.Round(line * tk.Scale) / tk.Scale;
        font.Descent = font.FontSize - font.Ascent;
    }
}
