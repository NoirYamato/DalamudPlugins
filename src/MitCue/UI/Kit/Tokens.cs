using System.Numerics;

namespace MitCue.UI.Kit;

/// <summary>The spacing steps of the Unified UI spec, in pixels at 100%. No other distance is used (docs/UI.md).</summary>
internal static class Space
{
    /// <summary>Title to subtitle, icon to word in a status.</summary>
    public const float X050 = 4;

    /// <summary>Icon to label, label to field, field to hint.</summary>
    public const float X100 = 8;

    /// <summary>Between buttons, inside fields and table cells.</summary>
    public const float X150 = 12;

    /// <summary>Inside buttons, page margin of a compact window.</summary>
    public const float X200 = 16;

    /// <summary>Between form fields, inside cards, page margin of a medium window.</summary>
    public const float X300 = 24;

    /// <summary>Between groups, page margin of an expanded window.</summary>
    public const float X400 = 32;

    /// <summary>Between the sections of a page.</summary>
    public const float X600 = 48;

    /// <summary>Around an empty state.</summary>
    public const float X800 = 64;
}

/// <summary>Corner radii.</summary>
internal static class Radius
{
    /// <summary>Checkboxes and tracks.</summary>
    public const float X050 = 4;

    /// <summary>Buttons, fields, menu items and banners.</summary>
    public const float X100 = 8;

    /// <summary>Cards, dialogs and windows.</summary>
    public const float X200 = 16;
}

/// <summary>Fixed sizes.</summary>
internal static class Sizes
{
    /// <summary>Height of a control.</summary>
    public const float Control = 44;

    /// <summary>Height of a control in a dense table or toolbar used with a mouse.</summary>
    public const float ControlCompact = 32;

    /// <summary>An icon next to a caption (statuses).</summary>
    public const float IconSmall = 16;

    /// <summary>An icon next to body text.</summary>
    public const float Icon = 20;

    /// <summary>An icon on its own; also the box of a checkbox or radio button.</summary>
    public const float IconLarge = 24;

    /// <summary>Width of the navigation rail.</summary>
    public const float Rail = 80;

    /// <summary>Width of the navigation sidebar.</summary>
    public const float Sidebar = 256;

    /// <summary>Widest page content.</summary>
    public const float Content = 1280;

    /// <summary>Widest running text and form.</summary>
    public const float Measure = 640;

    /// <summary>Widest dialog.</summary>
    public const float Dialog = 480;
}

/// <summary>The spec's window classes, by the width of the window's content at 100%.</summary>
internal enum WindowClass
{
    /// <summary>Under 600: one column, navigation at the bottom.</summary>
    Compact,

    /// <summary>From 600: navigation rail.</summary>
    Medium,

    /// <summary>From 840: wider margin, up to two panes.</summary>
    Expanded,

    /// <summary>From 1200: navigation sidebar.</summary>
    Large,
}

/// <summary>Layout values that follow the window class.</summary>
internal static class WindowClasses
{
    /// <summary>The class of a window whose content is <paramref name="width"/> pixels wide at 100%.</summary>
    public static WindowClass Of(float width) =>
        width >= 1200 ? WindowClass.Large
        : width >= 840 ? WindowClass.Expanded
        : width >= 600 ? WindowClass.Medium
        : WindowClass.Compact;

    /// <summary>Space between the window's edge and the page's content.</summary>
    public static float Margin(this WindowClass c) => c switch
    {
        WindowClass.Compact => Space.X200,
        WindowClass.Medium => Space.X300,
        _ => Space.X400,
    };

    /// <summary>Space inside a card, and between cards.</summary>
    public static float Gutter(this WindowClass c) => c == WindowClass.Compact ? Space.X200 : Space.X300;
}

/// <summary>The colours of one theme, named by what they are for.</summary>
internal sealed record Palette
{
    /// <summary>The light theme.</summary>
    public static readonly Palette Light = new()
    {
        IsLight = true,
        Background = Hex(0xf4f5f6),
        Surface = Hex(0xffffff),
        SurfaceSunken = Hex(0xe9ecef),
        Ink = Hex(0x16191d),
        InkSecondary = Hex(0x4a525c),
        Separator = Hex(0xd9dde1),
        BorderControl = Hex(0x747d88),
        Accent = Hex(0x0a5a9c),
        AccentHover = Hex(0x08477c),
        OnAccent = Hex(0xffffff),
        AccentTint = Hex(0xe1edf8),
        Success = Hex(0x00695f),
        SuccessTint = Hex(0xdcf1ee),
        Warning = Hex(0x744b00),
        WarningTint = Hex(0xfbeed3),
        Danger = Hex(0xa5310a),
        DangerTint = Hex(0xfbe5dd),
        OnDanger = Hex(0xffffff),
        Shadow = Hex(0x10141a) with { W = 0.24f },
    };

    /// <summary>The dark theme.</summary>
    public static readonly Palette Dark = new()
    {
        IsLight = false,
        Background = Hex(0x101214),
        Surface = Hex(0x1a1d21),
        SurfaceSunken = Hex(0x0a0b0d),
        Ink = Hex(0xf1f3f5),
        InkSecondary = Hex(0xb1b9c2),
        Separator = Hex(0x32383f),
        BorderControl = Hex(0x7f8893),
        Accent = Hex(0x7fbcf0),
        AccentHover = Hex(0xa5d1f6),
        OnAccent = Hex(0x06233d),
        AccentTint = Hex(0x152f49),
        Success = Hex(0x6fd0c2),
        SuccessTint = Hex(0x10322e),
        Warning = Hex(0xf0c061),
        WarningTint = Hex(0x392a0a),
        Danger = Hex(0xff9e7a),
        DangerTint = Hex(0x43190b),
        OnDanger = Hex(0x3a1203),
        Shadow = new Vector4(0, 0, 0, 0.64f),
    };

    public required bool IsLight { get; init; }

    /// <summary>The page behind everything.</summary>
    public required Vector4 Background { get; init; }

    /// <summary>Cards, fields, bars and menus.</summary>
    public required Vector4 Surface { get; init; }

    /// <summary>Table headers, tracks, neutral statuses and hover fills.</summary>
    public required Vector4 SurfaceSunken { get; init; }

    /// <summary>Text and icons.</summary>
    public required Vector4 Ink { get; init; }

    /// <summary>Supporting text.</summary>
    public required Vector4 InkSecondary { get; init; }

    /// <summary>Hairlines between and around groups.</summary>
    public required Vector4 Separator { get; init; }

    /// <summary>The edge that shows where a control is.</summary>
    public required Vector4 BorderControl { get; init; }

    /// <summary>The main action, selection and focus.</summary>
    public required Vector4 Accent { get; init; }

    /// <summary>The accent under the mouse.</summary>
    public required Vector4 AccentHover { get; init; }

    /// <summary>Text on the accent.</summary>
    public required Vector4 OnAccent { get; init; }

    /// <summary>Selected rows and informative banners.</summary>
    public required Vector4 AccentTint { get; init; }

    public required Vector4 Success { get; init; }

    public required Vector4 SuccessTint { get; init; }

    public required Vector4 Warning { get; init; }

    public required Vector4 WarningTint { get; init; }

    public required Vector4 Danger { get; init; }

    public required Vector4 DangerTint { get; init; }

    /// <summary>Text on the danger colour.</summary>
    public required Vector4 OnDanger { get; init; }

    /// <summary>Under menus and dialogs only.</summary>
    public required Vector4 Shadow { get; init; }

    /// <summary>
    /// The theme that fits the player's Dalamud style: light when that style's window background is light, else dark.
    /// </summary>
    public static Palette For(Vector4 windowBackground) => Luminance(windowBackground) > 0.5f ? Light : Dark;

    /// <summary>WCAG contrast ratio of two opaque colours (1 to 21).</summary>
    public static float Contrast(Vector4 a, Vector4 b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05f) / (Math.Min(la, lb) + 0.05f);
    }

    /// <summary>WCAG relative luminance.</summary>
    private static float Luminance(Vector4 c)
    {
        static float Linear(float v) => v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
        return (0.2126f * Linear(c.X)) + (0.7152f * Linear(c.Y)) + (0.0722f * Linear(c.Z));
    }

    private static Vector4 Hex(uint rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
}
