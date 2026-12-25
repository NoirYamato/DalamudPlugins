using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace AnoMech.Look;

// Inter (SIL Open Font License, Fonts/OFL.txt) cut down to Latin, in the few sizes the windows use, and the icons.
// Dalamud builds them at its global scale and again whenever that changes.
internal static class Fonts
{
    private static readonly ushort[] Icons =
    [
        .. Icon.All.Select(icon => (ushort)icon.ToIconChar()).Distinct().Order().SelectMany(code => new[] { code, code }), 0,
    ];

    public static IFontHandle Body { get; private set; } = null!;
    public static IFontHandle Caption { get; private set; } = null!;
    public static IFontHandle Strong { get; private set; } = null!;
    public static IFontHandle StrongCaption { get; private set; } = null!;
    public static IFontHandle Title { get; private set; } = null!;
    public static IFontHandle Glyphs { get; private set; } = null!;

    public static void Load(IFontAtlas atlas)
    {
        Body = Face(atlas, "Inter-Regular", 15f);
        Caption = Face(atlas, "Inter-Regular", 13f);
        Strong = Face(atlas, "Inter-SemiBold", 15f);
        StrongCaption = Face(atlas, "Inter-SemiBold", 13f);
        Title = Face(atlas, "InterDisplay-Bold", 29f);
        Glyphs = atlas.NewDelegateFontHandle(step => step.OnPreBuild(kit =>
            kit.AddFontAwesomeIconFont(new SafeFontConfig { SizePx = 16f, GlyphRanges = Icons, OversampleH = 2, OversampleV = 2 })));
    }

    public static void Dispose()
    {
        foreach (var handle in new[] { Body, Caption, Strong, StrongCaption, Title, Glyphs }) handle?.Dispose();
    }

    private static IFontHandle Face(IFontAtlas atlas, string name, float size) => atlas.NewDelegateFontHandle(step => step.OnPreBuild(kit =>
    {
        var config = new SafeFontConfig
        {
            SizePx = size,
            OversampleH = 3,
            PixelSnapH = false,
            GlyphRanges = [' ', LastLatin, FirstSign, LastSign, 0],
        };
        var font = kit.AddFontFromStream(typeof(Fonts).Assembly.GetManifestResourceStream($"{name}.ttf")!, config, leaveOpen: false, name);
        kit.AttachExtraGlyphsForDalamudLanguage(new SafeFontConfig { SizePx = size, MergeFont = font });
        kit.Font = font;
    }));

    private const char LastLatin = '\u017F', FirstSign = '\u2010', LastSign = '\u22FF';

    internal static bool Has(string text) => text.All(c => c is <= LastLatin or >= FirstSign and <= LastSign);

    // `font`, or Dalamud's own where the text holds what Inter lacks: the game's names on a Japanese client.
    public static IFontHandle For(string text, IFontHandle font) => Has(text) ? font : Plugin.PluginInterface.UiBuilder.DefaultFontHandle;

    public static Vector2 Measure(this IFontHandle font, string text)
    {
        using (font.Push()) return ImGui.CalcTextSize(text);
    }
}

// The icons the windows draw; one not listed here isn't in the font.
internal static class Icon
{
    public const FontAwesomeIcon Settings = FontAwesomeIcon.Cog;
    public const FontAwesomeIcon Close = FontAwesomeIcon.Times;
    public const FontAwesomeIcon Sidebar = FontAwesomeIcon.Bars;
    public const FontAwesomeIcon Play = FontAwesomeIcon.Play;
    public const FontAwesomeIcon Restart = FontAwesomeIcon.RedoAlt;
    public const FontAwesomeIcon Retry = FontAwesomeIcon.Dice;
    public const FontAwesomeIcon Stop = FontAwesomeIcon.Stop;
    public const FontAwesomeIcon Pause = FontAwesomeIcon.Pause;
    public const FontAwesomeIcon Leave = FontAwesomeIcon.SignOutAlt;
    public const FontAwesomeIcon Party = FontAwesomeIcon.UserFriends;
    public const FontAwesomeIcon Solo = FontAwesomeIcon.User;
    public const FontAwesomeIcon GodMode = FontAwesomeIcon.ShieldAlt;
    public const FontAwesomeIcon AutoRestart = FontAwesomeIcon.SyncAlt;
    public const FontAwesomeIcon Drill = FontAwesomeIcon.Bullseye;
    public const FontAwesomeIcon Check = FontAwesomeIcon.Check;
    public const FontAwesomeIcon Down = FontAwesomeIcon.ChevronDown;
    public const FontAwesomeIcon Up = FontAwesomeIcon.ChevronUp;
    public const FontAwesomeIcon Right = FontAwesomeIcon.ChevronRight;
    public const FontAwesomeIcon Left = FontAwesomeIcon.ChevronLeft;
    public const FontAwesomeIcon Info = FontAwesomeIcon.InfoCircle;
    public const FontAwesomeIcon Warning = FontAwesomeIcon.ExclamationTriangle;
    public const FontAwesomeIcon Copy = FontAwesomeIcon.Copy;
    public const FontAwesomeIcon More = FontAwesomeIcon.EllipsisH;
    public const FontAwesomeIcon Expand = FontAwesomeIcon.ExpandAlt;
    public const FontAwesomeIcon Compress = FontAwesomeIcon.CompressAlt;
    public const FontAwesomeIcon External = FontAwesomeIcon.ExternalLinkAlt;
    public const FontAwesomeIcon Folder = FontAwesomeIcon.FolderOpen;
    public const FontAwesomeIcon Streak = FontAwesomeIcon.Fire;
    public const FontAwesomeIcon Minus = FontAwesomeIcon.Minus;
    public const FontAwesomeIcon Plus = FontAwesomeIcon.Plus;

    public static readonly FontAwesomeIcon[] All =
    [
        Settings, Close, Sidebar, Play, Restart, Retry, Stop, Pause, Leave, Party, Solo, GodMode, AutoRestart, Drill, Check, Down, Up,
        Right, Left, Info, Warning, Copy, More, Expand, Compress, External, Folder, Streak, Minus, Plus,
    ];
}
