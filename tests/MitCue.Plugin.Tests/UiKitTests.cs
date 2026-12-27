using System.Numerics;
using System.Reflection;
using MitCue.UI.Kit;

namespace MitCue.PluginTests;

/// <summary>The parts of the UI kit that need no ImGui: tokens, icons, text metrics and number formats (docs/UI.md).</summary>
public class UiKitTests
{
    // Everything smaller than 24 px (18.66 px semibold) needs 4.5:1; the edge of a control needs 3:1 (WCAG 1.4.3, 1.4.11).
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TextAndControlsHaveEnoughContrast(bool light)
    {
        var c = light ? Palette.Light : Palette.Dark;
        Assert.Equal(light, c.IsLight);
        (string Name, Vector4 Ink, Vector4 Behind)[] texts =
        [
            ("ink on background", c.Ink, c.Background),
            ("ink on surface", c.Ink, c.Surface),
            ("ink on sunken", c.Ink, c.SurfaceSunken),
            ("ink on accent tint", c.Ink, c.AccentTint),
            ("ink on success tint", c.Ink, c.SuccessTint),
            ("ink on warning tint", c.Ink, c.WarningTint),
            ("ink on danger tint", c.Ink, c.DangerTint),
            ("secondary on background", c.InkSecondary, c.Background),
            ("secondary on surface", c.InkSecondary, c.Surface),
            ("secondary on sunken", c.InkSecondary, c.SurfaceSunken),
            ("secondary on accent tint", c.InkSecondary, c.AccentTint),
            ("accent on background", c.Accent, c.Background),
            ("accent on surface", c.Accent, c.Surface),
            ("accent on accent tint", c.Accent, c.AccentTint),
            ("on accent", c.OnAccent, c.Accent),
            ("on accent, hovered", c.OnAccent, c.AccentHover),
            ("on danger", c.OnDanger, c.Danger),
            ("danger on surface", c.Danger, c.Surface),
            ("danger on background", c.Danger, c.Background),
            ("warning on surface", c.Warning, c.Surface),
            ("success on surface", c.Success, c.Surface),
        ];
        Assert.All(texts, t => Assert.True(Palette.Contrast(t.Ink, t.Behind) >= 4.5f, $"{t.Name}: {Palette.Contrast(t.Ink, t.Behind):0.00}"));
        Assert.All(new[] { c.Background, c.Surface }, b => Assert.True(Palette.Contrast(c.BorderControl, b) >= 3f));
    }

    [Fact]
    public void ContrastIsWcags()
    {
        Assert.Equal(21f, Palette.Contrast(Vector4.One, new Vector4(0, 0, 0, 1)), 3);
        Assert.Equal(1f, Palette.Contrast(Vector4.One, Vector4.One), 3);
        Assert.Equal(4.54f, Palette.Contrast(Vector4.One, new Vector4(new Vector3(0x76 / 255f), 1)), 2); // #767676, WCAG's own example
    }

    [Fact]
    public void ThemeFollowsTheDalamudStyle()
    {
        Assert.Same(Palette.Dark, Palette.For(new Vector4(0.06f, 0.06f, 0.06f, 0.87f))); // Dalamud's standard style
        Assert.Same(Palette.Dark, Palette.For(new Vector4(0.2f, 0.1f, 0.3f, 1)));
        Assert.Same(Palette.Light, Palette.For(new Vector4(0.94f, 0.94f, 0.94f, 1))); // ImGui's light style
    }

    [Theory]
    [InlineData(599, 0, 16, 16)]
    [InlineData(600, 1, 24, 24)]
    [InlineData(839, 1, 24, 24)]
    [InlineData(840, 2, 32, 24)]
    [InlineData(1199, 2, 32, 24)]
    [InlineData(1200, 3, 32, 24)]
    public void WindowClassesFollowTheWidth(float width, int expected, float margin, float gutter)
    {
        var actual = WindowClasses.Of(width);
        Assert.Equal((WindowClass)expected, actual);
        Assert.Equal(margin, actual.Margin());
        Assert.Equal(gutter, actual.Gutter());
    }

    [Fact]
    public void TextStylesKeepTheSpacingGrid()
    {
        foreach (var style in Enum.GetValues<TextStyle>())
        {
            var spec = TypeSpec.Of(style);
            Assert.True(spec.Size >= 13, $"{style} is smaller than the spec's smallest text");
            Assert.True(spec.Line >= spec.Size && spec.Line % 4 == 0, $"{style}: line height {spec.Line}");
        }

        // The styles that show names from sheets and the game; a title made of kanji would show boxes.
        Assert.Equal(
            [TextStyle.Body, TextStyle.Label, TextStyle.Subhead, TextStyle.Caption],
            Enum.GetValues<TextStyle>().Where(s => TypeSpec.Of(s).Any));
    }

    [Theory]
    [InlineData(1f, 1f)]
    [InlineData(1f, 1.25f)]
    [InlineData(1f, 2f)]
    [InlineData(1.5f, 1f)]
    [InlineData(0.75f, 1.5f)]
    public void TextMovesByWholePixelsAndStaysInItsLine(float scale, float atlasScale)
    {
        (float Ascent, float Descent)[] fonts = [(2210f / 2048f, 514f / 2048f), (1.160f, 0.288f)];
        foreach (var style in Enum.GetValues<TextStyle>())
        {
            var spec = TypeSpec.Of(style);
            foreach (var font in fonts)
            {
                var shift = UiFonts.GlyphShift(spec, scale, atlasScale, font) * atlasScale;
                Assert.Equal(MathF.Round(shift), shift, 3);

                // As much room above the ascender as below the descender, to a pixel's rounding.
                var em = spec.Size * scale * atlasScale;
                var line = MathF.Round(spec.Line * scale * atlasScale);
                var above = shift + MathF.Ceiling(font.Ascent * em) - (font.Ascent * em);
                var below = line - shift - MathF.Ceiling(font.Ascent * em) - (font.Descent * em);
                Assert.InRange(above - below, -2.1f, 2.1f);
            }
        }
    }

    [Theory]
    [InlineData("%.1f s", "{0:F1} s")]
    [InlineData("%.0f%%", "{0:F0}%")]
    [InlineData("%d rows", "{0:F0} rows")]
    [InlineData("x%.2f", "x{0:F2}")]
    [InlineData("%", "%")]
    [InlineData("no number", "no number")]
    public void NumberFormatsBecomeNets(string format, string expected) => Assert.Equal(expected, Ui.ToNet(format));

    public static TheoryData<string> Icons()
    {
        var names = new TheoryData<string>();
        foreach (var field in IconFields())
            names.Add(field.Name);
        return names;
    }

    [Theory]
    [MemberData(nameof(Icons))]
    public void EveryIconStaysInsideItsGrid(string name)
    {
        var icon = (Icon)IconFields().Single(f => f.Name == name).GetValue(null)!;
        Assert.NotEmpty(icon.Strokes);
        const float room = 24 - (1.75f / 2);
        Assert.All(icon.Strokes.SelectMany(s => s.Points), p =>
        {
            Assert.InRange(p.X, 1.75f / 2, room);
            Assert.InRange(p.Y, 1.75f / 2, room);
        });
    }

    [Fact]
    public void PathsAreReadAsSvgWritesThem()
    {
        // Points after a move are lines, relative ones when the move was; numbers may touch.
        var check = Assert.Single(Icon.Parse("m5 12.5 4.5 4.5L19 7.5"));
        Assert.False(check.Closed);
        Assert.Equal([new(5, 12.5f), new(9.5f, 17), new(19, 7.5f)], check.Points);

        var box = Assert.Single(Icon.Parse("M2 3H8v4h-6z"));
        Assert.True(box.Closed);
        Assert.Equal([new(2, 3), new(8, 3), new(8, 7), new(2, 7)], box.Points);

        var bare = Assert.Single(Icon.Parse("M1-2l.5.5"));
        Assert.Equal([new(1, -2), new(1.5f, -1.5f)], bare.Points);

        // After closing, the pen is back at the start.
        var two = Icon.Parse("M1 1h2v2zl4 4");
        Assert.Equal(2, two.Count);
        Assert.Equal([new(1, 1), new(5, 5)], two[1].Points);
    }

    [Fact]
    public void ArcsAreRound()
    {
        // A circle drawn as two half turns.
        var circle = Assert.Single(Icon.Parse("M9 12a3 3 0 1 0 6 0a3 3 0 1 0-6 0z"));
        Assert.True(circle.Closed);
        Assert.All(circle.Points, p => Assert.Equal(3f, Vector2.Distance(p, new Vector2(12, 12)), 3));
        Assert.Contains(circle.Points, p => p.Y > 14.9f);
        Assert.Contains(circle.Points, p => p.Y < 9.1f);

        // A quarter turn clockwise on screen bulges to the outside.
        var corner = Assert.Single(Icon.Parse("M19 5a1.5 1.5 0 0 1 1.5 1.5"));
        Assert.Equal(new Vector2(20.5f, 6.5f), corner.Points[^1]);
        Assert.All(corner.Points, p => Assert.Equal(1.5f, Vector2.Distance(p, new Vector2(19, 6.5f)), 3));
    }

    [Theory]
    [InlineData("M1 1c1 1 2 2 3 3")]
    [InlineData("M1 1a2 3 0 0 1 4 4")]
    public void OtherPathCommandsAreRefused(string path) => Assert.Throws<FormatException>(() => Icon.Parse(path));

    private static IEnumerable<FieldInfo> IconFields() =>
        typeof(Icon).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(Icon));
}
